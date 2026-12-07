using System;
using System.Collections.Generic;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Localization;

namespace SpookyStreet.Core.Save
{
    /// <summary>
    /// The lantern case's save (docs/case01-lantern.md §11): "case-c01-lantern.json", schema 1, with the same atomic
    /// write, previous copy and recovery as every slot. Fields: schema version, case ID (<see cref="LanternCase.CaseId"/>,
    /// so a knocks save, whose case ID is "c01", is foreign here), facts as stable IDs in acquisition order, the last safe
    /// anchor, the discovered notebook entries and the child's own right sets. Display text never enters it.
    /// </summary>
    public sealed class LanternSaveData
    {
        public const int CurrentSchemaVersion = 1;

        public LanternSaveData(IReadOnlyList<string> facts, string anchorId, IReadOnlyList<string> notebookEntries,
            IReadOnlyList<string> answers)
        {
            Facts = facts ?? Array.Empty<string>();
            AnchorId = anchorId;
            NotebookEntries = notebookEntries ?? Array.Empty<string>();
            Answers = answers ?? Array.Empty<string>();
        }

        public int SchemaVersion => CurrentSchemaVersion;

        public string CaseId => LanternCase.CaseId;

        public IReadOnlyList<string> Facts { get; }

        public string AnchorId { get; }

        public IReadOnlyList<string> NotebookEntries { get; }

        public IReadOnlyList<string> Answers { get; }

        /// <summary>A new or replayed case: no facts, at Pip's porch.</summary>
        public static LanternSaveData Fresh() => FromState(LanternState.Empty, LanternAnchors.Start, null);

        public static LanternSaveData FromState(LanternState state, string anchorId, LanternAnswers answers)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var facts = new List<string>(state.Count);
            foreach (var fact in state.Facts)
            {
                facts.Add(LanternCase.StableId(fact));
            }

            var checkedAnswers = LanternAnswers.FromSaveStrings(answers?.ToSaveStrings(), state, null);
            return new LanternSaveData(facts, LanternAnchors.Resolve(anchorId), LanternNotebook.DiscoveredEntryIds(state),
                checkedAnswers.ToSaveStrings());
        }

        public LanternState ToState()
        {
            var facts = new List<LanternFact>(Facts.Count);
            foreach (string id in Facts)
            {
                if (LanternCase.TryParse(id, out var fact))
                {
                    facts.Add(fact);
                }
            }

            return LanternState.FromFacts(facts);
        }

        public LanternAnswers ToAnswers() => LanternAnswers.FromSaveStrings(Answers, ToState(), null);
    }

    public sealed class LanternSaveRead
    {
        internal LanternSaveRead(CaseSaveStatus status, LanternSaveData data, int foundSchema, IReadOnlyList<string> issues)
        {
            Status = status;
            Data = data;
            FoundSchemaVersion = foundSchema;
            Issues = issues;
        }

        public CaseSaveStatus Status { get; }

        public LanternSaveData Data { get; }

        public int FoundSchemaVersion { get; }

        public IReadOnlyList<string> Issues { get; }
    }

    /// <summary>JSON form of <see cref="LanternSaveData"/>, with validation (and, from schema 2 on, migrations).</summary>
    public static class LanternSaveCodec
    {
        /// <summary>Migration steps keyed by the version they upgrade FROM. None yet: schema 1 is the first.</summary>
        public static readonly Dictionary<int, Func<Dictionary<string, object>, Dictionary<string, object>>> Migrations =
            new Dictionary<int, Func<Dictionary<string, object>, Dictionary<string, object>>>();

        public static string Serialize(LanternSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            return new SaveJsonWriter()
                .Number("schemaVersion", data.SchemaVersion)
                .String("caseId", data.CaseId)
                .Strings("facts", data.Facts)
                .String("anchorId", data.AnchorId)
                .Strings("notebook", data.NotebookEntries)
                .Strings("answers", data.Answers)
                .ToString();
        }

        public static LanternSaveRead Read(string json)
        {
            var issues = new List<string>();
            var root = SaveJsonReader.ParseObject(json);
            if (root == null)
            {
                return Corrupt(0, "not a JSON object");
            }

            if (!SaveJsonReader.TryInt(root, "schemaVersion", out int version) || version < 1)
            {
                return Corrupt(0, "missing or invalid schemaVersion");
            }

            // Another case's file (a knocks save says "c01", at schema 1 or 2) is foreign whatever its schema: it is never
            // mistaken for a newer lantern save to preserve, nor read as lantern progress.
            if (SaveJsonReader.TryString(root, "caseId", out string foreign) && foreign != LanternCase.CaseId)
            {
                return Corrupt(version, "foreign caseId " + foreign);
            }

            if (version > LanternSaveData.CurrentSchemaVersion)
            {
                return new LanternSaveRead(CaseSaveStatus.NewerSchema, null, version, issues);
            }

            for (int v = version; v < LanternSaveData.CurrentSchemaVersion; v++)
            {
                if (!Migrations.TryGetValue(v, out var step) || (root = step(root)) == null)
                {
                    return Corrupt(version, "no migration from schema " + v);
                }

                issues.Add("migrated schema " + v + " to " + (v + 1));
            }

            // A knocks save ("c01") or any other case is foreign: it is never read as lantern progress.
            if (!SaveJsonReader.TryString(root, "caseId", out string caseId) || caseId != LanternCase.CaseId)
            {
                return Corrupt(version, "missing or foreign caseId");
            }

            if (!SaveJsonReader.TryStrings(root, "facts", out var rawFacts))
            {
                return Corrupt(version, "missing facts");
            }

            if (!SaveJsonReader.TryString(root, "anchorId", out string anchor))
            {
                anchor = null;
                issues.Add("missing anchorId");
            }

            if (!SaveJsonReader.TryStrings(root, "notebook", out var rawNotebook))
            {
                rawNotebook = new List<string>();
                issues.Add("missing notebook");
            }

            var facts = new List<LanternFact>(rawFacts.Count);
            foreach (string id in rawFacts)
            {
                if (LanternCase.TryParse(id, out var fact))
                {
                    facts.Add(fact);
                }
                else
                {
                    issues.Add("dropped unknown fact " + id);
                }
            }

            var state = LanternState.FromFacts(facts);
            if (state.Count != rawFacts.Count)
            {
                issues.Add("fact set normalised");
            }

            string resolved = LanternAnchors.Resolve(anchor);
            if (resolved != anchor)
            {
                issues.Add("anchor " + (anchor ?? "null") + " → " + resolved);
            }

            var notebook = LanternNotebook.DiscoveredEntryIds(state);
            if (!new HashSet<string>(notebook, StringComparer.Ordinal).SetEquals(rawNotebook))
            {
                issues.Add("notebook rebuilt from facts");
            }

            if (!SaveJsonReader.TryStrings(root, "answers", out var rawAnswers))
            {
                rawAnswers = new List<string>();
                issues.Add("missing answers");
            }

            var answers = LanternAnswers.FromSaveStrings(rawAnswers, state, issues);
            return new LanternSaveRead(CaseSaveStatus.Ok, LanternSaveData.FromState(state, resolved, answers), version, issues);
        }

        public static SaveCheck Check(string json)
        {
            switch (Read(json).Status)
            {
                case CaseSaveStatus.Ok:
                    return SaveCheck.Valid;
                case CaseSaveStatus.NewerSchema:
                    return SaveCheck.Newer;
                default:
                    return SaveCheck.Invalid;
            }
        }

        private static LanternSaveRead Corrupt(int version, string why) =>
            new LanternSaveRead(CaseSaveStatus.Corrupt, null, version, new[] { why });
    }

    /// <summary>What resuming the lantern case found.</summary>
    public sealed class LanternResume
    {
        internal LanternResume(SaveLoadStatus status, LanternSaveData data, IReadOnlyList<string> issues)
        {
            Status = status;
            Data = data;
            Issues = issues;
        }

        public SaveLoadStatus Status { get; }

        public LanternSaveData Data { get; }

        public IReadOnlyList<string> Issues { get; }

        public bool CanContinue => Data != null;

        public LanternState State => Data != null ? Data.ToState() : LanternState.Empty;

        public LanternAnswers Answers => Data != null ? Data.ToAnswers() : LanternAnswers.Empty;

        public string AnchorId => Data != null ? Data.AnchorId : LanternAnchors.Start;

        /// <summary>The notice must offer an explicit "Start fresh" (and "Back").</summary>
        public bool OffersFreshStart => Status == SaveLoadStatus.Newer || Status == SaveLoadStatus.Unreadable;

        /// <summary>The notice card's heading for this load (newer or unreadable save), or null.</summary>
        public string NoticeHeadingKey =>
            Status == SaveLoadStatus.Newer ? LocalizationKeys.Save.NewerHeading
            : Status == SaveLoadStatus.Unreadable ? LocalizationKeys.Save.UnreadableHeading
            : null;

        /// <summary>The notice card's body for this load (newer, unreadable or recovered save), or null for none.</summary>
        public string NoticeBodyKey =>
            Status == SaveLoadStatus.Newer ? LocalizationKeys.Save.NewerBody
            : Status == SaveLoadStatus.Unreadable ? LocalizationKeys.Save.UnreadableBody
            : Status == SaveLoadStatus.Recovered ? LocalizationKeys.Save.Recovered
            : null;
    }

    /// <summary>The lantern case's save slot: resume with recovery, autosave, explicit fresh start and replay.</summary>
    public sealed class LanternSaveStore
    {
        /// <summary>The slot's file name without extension.</summary>
        public const string SlotName = "case-c01-lantern";

        private readonly SaveSlotStore _slot;

        public LanternSaveStore(ISaveFileSystem fs, string directory)
        {
            _slot = new SaveSlotStore(fs, PathsFor(directory), LanternSaveCodec.Check);
        }

        public static SaveSlotPaths PathsFor(string directory) => new SaveSlotPaths(directory, SlotName);

        public SaveSlotPaths Paths => _slot.Paths;

        public bool WritesBlocked => _slot.WritesBlocked;

        public LanternResume Load()
        {
            var load = _slot.Load();
            if (!load.HasContents)
            {
                return new LanternResume(load.Status, null, Array.Empty<string>());
            }

            var read = LanternSaveCodec.Read(load.Contents);
            return new LanternResume(load.Status, read.Data, read.Issues);
        }

        /// <summary>Autosave on a fact change; false (nothing written) while a newer save is being preserved.</summary>
        public bool Save(LanternState state, string anchorId, LanternAnswers answers = null)
        {
            if (_slot.WritesBlocked)
            {
                return false;
            }

            _slot.Write(LanternSaveCodec.Serialize(LanternSaveData.FromState(state, anchorId, answers)));
            return true;
        }

        /// <summary>The player chose to start fresh (or Continue on the new-mystery card). A newer file is kept aside.</summary>
        public LanternSaveData StartFresh()
        {
            if (_slot.WritesBlocked)
            {
                _slot.PreserveLatestAndUnblock();
            }

            var fresh = LanternSaveData.Fresh();
            _slot.Write(LanternSaveCodec.Serialize(fresh));
            return fresh;
        }

        /// <summary>Confirmed "Replay case": resets only this case's data (facts, notebook, anchor).</summary>
        public LanternSaveData Replay() => StartFresh();
    }
}
