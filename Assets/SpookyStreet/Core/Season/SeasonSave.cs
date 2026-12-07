using System;
using System.Collections.Generic;
using SpookyStreet.Core.Save;

namespace SpookyStreet.Core.Season
{
    /// <summary>A comic the child placed for a solved question: its stickers in the child's order (the album's page).</summary>
    public sealed class SeasonComic : IEquatable<SeasonComic>
    {
        public SeasonComic(string questionId, IEnumerable<string> stickers)
        {
            if (string.IsNullOrEmpty(questionId))
            {
                throw new ArgumentException("A comic belongs to a question.", nameof(questionId));
            }

            QuestionId = questionId;
            Stickers = new List<string>(stickers ?? Array.Empty<string>()).ToArray();
        }

        public string QuestionId { get; }

        public IReadOnlyList<string> Stickers { get; }

        public bool Equals(SeasonComic other)
        {
            if (other == null || other.QuestionId != QuestionId || other.Stickers.Count != Stickers.Count)
            {
                return false;
            }

            for (int i = 0; i < Stickers.Count; i++)
            {
                if (!string.Equals(Stickers[i], other.Stickers[i], StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj) => Equals(obj as SeasonComic);

        public override int GetHashCode() => QuestionId.GetHashCode();

        public override string ToString() => QuestionId + "=" + string.Join("+", Stickers);
    }

    /// <summary>
    /// What the season cannot derive from the other saves (plan §3.4): the magnifier finds (each with the night whose
    /// spread it was pasted on), the parcels opened, the places already announced, and each finished night's comics
    /// kept for the album so a Replay never takes a page away (§3.1). Immutable; only stable IDs, never display text,
    /// and no counter of any kind.
    /// </summary>
    public sealed class SeasonSaveData : IEquatable<SeasonSaveData>
    {
        public const int CurrentSchemaVersion = 1;

        internal const char FindSeparator = '@';
        internal const char PageSeparator = '|';

        public static readonly SeasonSaveData Empty = new SeasonSaveData(
            Array.Empty<SeasonFind>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<SeasonPage>());

        private readonly SeasonFind[] _finds;
        private readonly string[] _parcels;
        private readonly string[] _places;
        private readonly SeasonPage[] _pages;

        private SeasonSaveData(SeasonFind[] finds, string[] parcels, string[] places, SeasonPage[] pages)
        {
            _finds = finds;
            _parcels = parcels;
            _places = places;
            _pages = pages;
        }

        /// <summary>The finds in the order the child made them.</summary>
        public IReadOnlyList<SeasonFind> Finds => _finds;

        public IReadOnlyList<string> OpenedParcels => _parcels;

        public IReadOnlyList<string> AnnouncedPlaces => _places;

        public IReadOnlyList<SeasonPage> Pages => _pages;

        public bool Found(string spotId) => FindOf(spotId) != null;

        public SeasonFind FindOf(string spotId)
        {
            foreach (var find in _finds)
            {
                if (string.Equals(find.SpotId, spotId, StringComparison.Ordinal))
                {
                    return find;
                }
            }

            return null;
        }

        public bool ParcelOpened(string parcelId) => Array.IndexOf(_parcels, parcelId) >= 0;

        public bool PlaceAnnounced(string placeId) => Array.IndexOf(_places, placeId) >= 0;

        /// <summary>The kept comics of <paramref name="caseId"/>'s night, or null when none were kept.</summary>
        public SeasonPage Page(string caseId)
        {
            foreach (var page in _pages)
            {
                if (string.Equals(page.CaseId, caseId, StringComparison.Ordinal))
                {
                    return page;
                }
            }

            return null;
        }

        /// <summary>A spot found for the first time is pasted on <paramref name="caseId"/>'s spread; a spot stays where it was first pasted.</summary>
        public SeasonSaveData WithFind(string spotId, string caseId)
        {
            if (Found(spotId))
            {
                return this;
            }

            var finds = new List<SeasonFind>(_finds) { new SeasonFind(spotId, caseId) };
            return new SeasonSaveData(finds.ToArray(), _parcels, _places, _pages);
        }

        public SeasonSaveData WithParcelOpened(string parcelId)
        {
            SeasonSpot.RequireId(parcelId, nameof(parcelId));
            return ParcelOpened(parcelId) ? this : new SeasonSaveData(_finds, Append(_parcels, parcelId), _places, _pages);
        }

        public SeasonSaveData WithPlaceAnnounced(string placeId)
        {
            SeasonSpot.RequireId(placeId, nameof(placeId));
            return PlaceAnnounced(placeId) ? this : new SeasonSaveData(_finds, _parcels, Append(_places, placeId), _pages);
        }

        /// <summary>
        /// Keeps a finished night's comics for its album page, merged per question: a new comic replaces that question's
        /// old one, and a question the new comics do not cover keeps its old comic, so a later replay stamped with fewer
        /// questions never takes a comic away.
        /// </summary>
        public SeasonSaveData WithPage(string caseId, IEnumerable<SeasonComic> comics)
        {
            var old = Page(caseId);
            var page = SeasonPage.Merge(caseId, comics, old?.Comics);
            if (page.Equals(old))
            {
                return this;
            }

            var pages = new List<SeasonPage>(_pages.Length + 1);
            bool replaced = false;
            foreach (var existing in _pages)
            {
                if (existing.CaseId == caseId)
                {
                    pages.Add(page);
                    replaced = true;
                }
                else
                {
                    pages.Add(existing);
                }
            }

            if (!replaced)
            {
                pages.Add(page);
            }

            return new SeasonSaveData(_finds, _parcels, _places, pages.ToArray());
        }

        /// <summary>Builds data from parts (duplicates dropped, first kept).</summary>
        public static SeasonSaveData From(IEnumerable<SeasonFind> finds, IEnumerable<string> openedParcels,
            IEnumerable<string> announcedPlaces, IEnumerable<SeasonPage> pages)
        {
            var data = Empty;
            foreach (var find in finds ?? Array.Empty<SeasonFind>())
            {
                data = data.WithFind(find.SpotId, find.CaseId);
            }

            foreach (string parcel in openedParcels ?? Array.Empty<string>())
            {
                data = data.WithParcelOpened(parcel);
            }

            foreach (string place in announcedPlaces ?? Array.Empty<string>())
            {
                data = data.WithPlaceAnnounced(place);
            }

            foreach (var page in pages ?? Array.Empty<SeasonPage>())
            {
                if (data.Page(page.CaseId) == null)
                {
                    data = data.WithPage(page.CaseId, page.Comics);
                }
            }

            return data;
        }

        public bool Equals(SeasonSaveData other)
        {
            return other != null && SameItems(_finds, other._finds) && SameItems(_parcels, other._parcels) &&
                   SameItems(_places, other._places) && SameItems(_pages, other._pages);
        }

        public override bool Equals(object obj) => Equals(obj as SeasonSaveData);

        public override int GetHashCode() => _finds.Length * 31 + _parcels.Length * 7 + _places.Length * 3 + _pages.Length;

        public override string ToString() =>
            "SeasonSave[finds " + string.Join(", ", (object[])_finds) + " | parcels " + string.Join(", ", _parcels) +
            " | places " + string.Join(", ", _places) + " | pages " + string.Join(", ", (object[])_pages) + "]";

        private static string[] Append(string[] items, string item)
        {
            var list = new List<string>(items) { item };
            return list.ToArray();
        }

        private static bool SameItems<T>(T[] a, T[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; i++)
            {
                if (!Equals(a[i], b[i]))
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>A magnifier (or later tool) find: the spot and the night whose album spread it is pasted on.</summary>
    public sealed class SeasonFind : IEquatable<SeasonFind>
    {
        public SeasonFind(string spotId, string caseId)
        {
            SpotId = SeasonSpot.RequireId(spotId, nameof(spotId));
            CaseId = SeasonSpot.RequireId(caseId, nameof(caseId));
        }

        public string SpotId { get; }

        public string CaseId { get; }

        public bool Equals(SeasonFind other) => other != null && other.SpotId == SpotId && other.CaseId == CaseId;

        public override bool Equals(object obj) => Equals(obj as SeasonFind);

        public override int GetHashCode() => SpotId.GetHashCode();

        public override string ToString() => SpotId + SeasonSaveData.FindSeparator + CaseId;
    }

    /// <summary>A finished night's comics, kept for its album page.</summary>
    public sealed class SeasonPage : IEquatable<SeasonPage>
    {
        public SeasonPage(string caseId, IEnumerable<SeasonComic> comics)
        {
            CaseId = SeasonSpot.RequireId(caseId, nameof(caseId));
            var list = new List<SeasonComic>();
            var questions = new HashSet<string>(StringComparer.Ordinal);
            foreach (var comic in comics ?? Array.Empty<SeasonComic>())
            {
                if (comic != null && questions.Add(comic.QuestionId))
                {
                    list.Add(comic);
                }
            }

            Comics = list.ToArray();
        }

        public string CaseId { get; }

        public IReadOnlyList<SeasonComic> Comics { get; }

        /// <summary>
        /// Per question, the newer comic wins and the older one stays where the newer has none. The older order is
        /// kept (a newer comic takes its question's place), and new questions follow it, so merging is stable.
        /// </summary>
        public static SeasonPage Merge(string caseId, IEnumerable<SeasonComic> newer, IEnumerable<SeasonComic> older)
        {
            var list = new List<SeasonComic>(new SeasonPage(caseId, older).Comics);
            foreach (var comic in new SeasonPage(caseId, newer).Comics)
            {
                int at = list.FindIndex(c => c.QuestionId == comic.QuestionId);
                if (at >= 0)
                {
                    list[at] = comic;
                }
                else
                {
                    list.Add(comic);
                }
            }

            return new SeasonPage(caseId, list);
        }

        public bool Equals(SeasonPage other)
        {
            if (other == null || other.CaseId != CaseId || other.Comics.Count != Comics.Count)
            {
                return false;
            }

            for (int i = 0; i < Comics.Count; i++)
            {
                if (!Comics[i].Equals(other.Comics[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj) => Equals(obj as SeasonPage);

        public override int GetHashCode() => CaseId.GetHashCode();

        public override string ToString() => CaseId + "{" + string.Join("; ", (object[])Comics) + "}";
    }

    /// <summary>
    /// JSON form of <see cref="SeasonSaveData"/> ("season.json", schema 1, beside the other slots). Finds are
    /// "spot@case", pages "case|question=sticker+sticker". The codec does not judge IDs against the season table (the
    /// view ignores what the table does not know), so a find is never dropped by a build that lacks its row.
    /// </summary>
    public static class SeasonCodec
    {
        private const char Equal = '=';
        private const char Plus = '+';

        public static string Serialize(SeasonSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            var finds = new List<string>(data.Finds.Count);
            foreach (var find in data.Finds)
            {
                finds.Add(find.ToString());
            }

            var pages = new List<string>();
            foreach (var page in data.Pages)
            {
                if (page.Comics.Count == 0)
                {
                    pages.Add(page.CaseId + SeasonSaveData.PageSeparator);
                }

                foreach (var comic in page.Comics)
                {
                    pages.Add(page.CaseId + SeasonSaveData.PageSeparator + comic.QuestionId + Equal +
                              string.Join(Plus.ToString(), comic.Stickers));
                }
            }

            return new SaveJsonWriter()
                .Number("schemaVersion", SeasonSaveData.CurrentSchemaVersion)
                .Strings("lensFinds", finds)
                .Strings("openedParcels", data.OpenedParcels)
                .Strings("announcedPlaces", data.AnnouncedPlaces)
                .Strings("albumPages", pages)
                .ToString();
        }

        /// <summary>False for a broken or newer file (<paramref name="newerSchema"/> tells the last apart).</summary>
        public static bool TryRead(string json, out SeasonSaveData data, out bool newerSchema)
        {
            data = SeasonSaveData.Empty;
            newerSchema = false;
            var root = SaveJsonReader.ParseObject(json);
            if (root == null || !SaveJsonReader.TryInt(root, "schemaVersion", out int version) || version < 1)
            {
                return false;
            }

            if (version > SeasonSaveData.CurrentSchemaVersion)
            {
                newerSchema = true;
                return false;
            }

            if (!SaveJsonReader.TryStrings(root, "lensFinds", out var rawFinds) ||
                !SaveJsonReader.TryStrings(root, "openedParcels", out var parcels) ||
                !SaveJsonReader.TryStrings(root, "announcedPlaces", out var places) ||
                !SaveJsonReader.TryStrings(root, "albumPages", out var rawPages))
            {
                return false;
            }

            var finds = new List<SeasonFind>(rawFinds.Count);
            foreach (string raw in rawFinds)
            {
                int at = raw.IndexOf(SeasonSaveData.FindSeparator);
                if (at > 0 && IsId(raw.Substring(0, at)) && IsId(raw.Substring(at + 1)))
                {
                    finds.Add(new SeasonFind(raw.Substring(0, at), raw.Substring(at + 1)));
                }
            }

            var pageOrder = new List<string>();
            var comics = new Dictionary<string, List<SeasonComic>>(StringComparer.Ordinal);
            foreach (string raw in rawPages)
            {
                int bar = raw.IndexOf(SeasonSaveData.PageSeparator);
                if (bar <= 0 || !IsId(raw.Substring(0, bar)))
                {
                    continue;
                }

                string caseId = raw.Substring(0, bar);
                string rest = raw.Substring(bar + 1);
                if (!comics.TryGetValue(caseId, out var list))
                {
                    list = new List<SeasonComic>();
                    comics[caseId] = list;
                    pageOrder.Add(caseId);
                }

                int eq = rest.IndexOf(Equal);
                if (eq > 0 && eq < rest.Length - 1)
                {
                    list.Add(new SeasonComic(rest.Substring(0, eq), rest.Substring(eq + 1).Split(Plus)));
                }
            }

            var pages = new List<SeasonPage>(pageOrder.Count);
            foreach (string caseId in pageOrder)
            {
                pages.Add(new SeasonPage(caseId, comics[caseId]));
            }

            data = SeasonSaveData.From(finds, Valid(parcels), Valid(places), pages);
            return true;
        }

        public static SaveCheck Check(string json)
        {
            if (TryRead(json, out _, out bool newer))
            {
                return SaveCheck.Valid;
            }

            return newer ? SaveCheck.Newer : SaveCheck.Invalid;
        }

        private static bool IsId(string id) =>
            !string.IsNullOrEmpty(id) && id.IndexOf(SeasonSaveData.FindSeparator) < 0 &&
            id.IndexOf(SeasonSaveData.PageSeparator) < 0;

        private static IEnumerable<string> Valid(IEnumerable<string> ids)
        {
            foreach (string id in ids)
            {
                if (IsId(id))
                {
                    yield return id;
                }
            }
        }
    }

    /// <summary>
    /// The season file ("season.json") with the atomic write, previous copy and recovery of every save slot
    /// (<see cref="SaveSlotStore"/>). Calls must be serialized (main thread). An absent file means nothing found yet;
    /// a file from a newer build is kept untouched (nothing written over it) until an explicit New game sets it aside.
    /// Each change writes only when something new was recorded.
    /// </summary>
    public sealed class SeasonStore
    {
        /// <summary>The slot's file name without extension.</summary>
        public const string SlotName = "season";

        private readonly SaveSlotStore _slot;

        public SeasonStore(ISaveFileSystem fs, string directory)
        {
            _slot = new SaveSlotStore(fs, PathsFor(directory), SeasonCodec.Check);
        }

        public static SaveSlotPaths PathsFor(string directory) => new SaveSlotPaths(directory, SlotName);

        public SaveSlotPaths Paths => _slot.Paths;

        /// <summary>As last loaded or recorded.</summary>
        public SeasonSaveData Data { get; private set; } = SeasonSaveData.Empty;

        public SaveLoadStatus LoadStatus { get; private set; } = SaveLoadStatus.Empty;

        /// <summary>True while a newer build's season file is being preserved (nothing is written over it).</summary>
        public bool WritesBlocked => _slot.WritesBlocked;

        public SeasonSaveData Load()
        {
            var load = _slot.Load();
            LoadStatus = load.Status;
            Data = load.HasContents && SeasonCodec.TryRead(load.Contents, out var read, out _) ? read : SeasonSaveData.Empty;
            return Data;
        }

        /// <summary>The child looked closer at <paramref name="spotId"/>; it is pasted on <paramref name="caseId"/>'s spread.</summary>
        public bool RecordFind(string spotId, string caseId) => Set(Data.WithFind(spotId, caseId));

        public bool OpenParcel(string parcelId) => Set(Data.WithParcelOpened(parcelId));

        public bool AnnouncePlace(string placeId) => Set(Data.WithPlaceAnnounced(placeId));

        /// <summary>
        /// Keeps a stamped night's comics for its album page (call after the stamp, and on load for a stamped save from
        /// before this file existed). Ignored for a night that is not stamped.
        /// </summary>
        public bool KeepPage(SeasonPlay play) =>
            play != null && play.Stamped && Set(Data.WithPage(play.CaseId, play.Comics));

        /// <summary>
        /// Confirmed "Replay case": the season keeps everything (plan §3.1). Pass the night's save as it is just before
        /// the reset: when stamped, its comics are kept for the album first (a child who finished before this file
        /// existed has no page yet), so the replay never takes a page away.
        /// </summary>
        public SeasonSaveData Replay(SeasonPlay beforeReset)
        {
            KeepPage(beforeReset);
            return Data;
        }

        /// <summary>Confirmed New game (D31): the season forgets (a newer build's file is set aside first, never overwritten).</summary>
        public void Reset()
        {
            if (_slot.WritesBlocked)
            {
                _slot.PreserveLatestAndUnblock();
            }

            Data = SeasonSaveData.Empty;
            _slot.Write(SeasonCodec.Serialize(Data));
        }

        private bool Set(SeasonSaveData next)
        {
            if (next.Equals(Data))
            {
                return false;
            }

            Data = next;
            if (!_slot.WritesBlocked)
            {
                _slot.Write(SeasonCodec.Serialize(Data));
            }

            return true;
        }
    }
}
