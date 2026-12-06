using System;
using System.Collections.Generic;
using System.IO;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Localization;
using SpookyStreet.Core.Street;

namespace SpookyStreet.Core.Save
{
    /// <summary>What one run of the knocks case's retirement did.</summary>
    public sealed class KnocksRetirementResult
    {
        internal KnocksRetirementResult(bool ran, bool streetChanged, IReadOnlyList<string> steps)
        {
            Ran = ran;
            StreetChanged = streetChanged;
            Steps = steps;
        }

        /// <summary>A knocks save was found and retired by this run.</summary>
        public bool Ran { get; }

        /// <summary>The street lost the knocks case's memories in this run.</summary>
        public bool StreetChanged { get; }

        /// <summary>The file operations done, for logs.</summary>
        public IReadOnlyList<string> Steps { get; }
    }

    /// <summary>
    /// Retires the "Three Knocks on Lantern Lane" save (D42, docs/case01-lantern.md §11) on first load of a build with the
    /// lantern case. The knocks case's file names and IDs live on only here.
    /// <list type="number">
    /// <item>The street forgets the knocks case: its five <c>street.c01.*</c> memories and its "c01" solved entry go;
    /// memories of free-street items stay (<see cref="StreetRules.WithoutKnocksCase"/>).</item>
    /// <item>The knocks case's cutscene seen set (<c>case-c01-cutscenes</c>) is deleted, so the new opening plays.</item>
    /// <item>Last, the commit: <c>case-c01.json</c> (or, if only its previous copy survived, that copy) is renamed to
    /// <c>case-c01.retired.json</c>, kept and never read again; the slot's temp and previous copies are deleted.</item>
    /// </list>
    /// Keepsakes (<c>keepsakes.json</c>) and the neighbourhood (<c>neighbourhood.json</c>: doors, the Lantern Walk, the
    /// street page) are not touched. The retirement is pending while any file of the knocks slot (latest, temp or
    /// previous) exists, and every step is idempotent, so a crash at any file step is finished by the next load. It
    /// never runs again once committed, so the lantern case's own street entries and seen set are never at risk.
    /// </summary>
    public static class KnocksCaseRetirement
    {
        /// <summary>The knocks case's save slot (file names without extension).</summary>
        public const string KnocksSlot = "case-c01";

        /// <summary>The knocks case's cutscene seen set.</summary>
        public const string KnocksCutsceneSlot = "case-c01-cutscenes";

        /// <summary>Where the knocks save is kept, never read again.</summary>
        public const string RetiredFileName = "case-c01.retired.json";

        public static SaveSlotPaths KnocksPaths(string directory) => new SaveSlotPaths(directory, KnocksSlot);

        public static string RetiredPath(string directory) => Path.Combine(directory ?? string.Empty, RetiredFileName);

        /// <summary>A knocks save (any of its slot's files) is still in place.</summary>
        public static bool Pending(ISaveFileSystem fs, string directory)
        {
            if (fs == null)
            {
                throw new ArgumentNullException(nameof(fs));
            }

            var paths = KnocksPaths(directory);
            return fs.Exists(paths.Latest) || fs.Exists(paths.Temp) || fs.Exists(paths.Previous);
        }

        /// <summary>
        /// The title's gentle card (§11, "A new mystery is waiting on Lantern Lane!"): a knocks save was retired and the
        /// lantern case has not been started yet. Continue then starts it (<see cref="LanternSaveStore.StartFresh"/>).
        /// </summary>
        public static bool NewMysteryWaiting(ISaveFileSystem fs, string directory)
        {
            if (fs == null)
            {
                throw new ArgumentNullException(nameof(fs));
            }

            var lantern = LanternSaveStore.PathsFor(directory);
            bool lanternStarted = fs.Exists(lantern.Latest) || fs.Exists(lantern.Temp) || fs.Exists(lantern.Previous);
            return !lanternStarted && (fs.Exists(RetiredPath(directory)) || Pending(fs, directory));
        }

        /// <summary>The Continue card's text key while <see cref="NewMysteryWaiting"/>.</summary>
        public static string NewMysteryCardKey => LocalizationKeys.Lantern.ContinueNewMystery;

        /// <summary>Runs the retirement if a knocks save is in place; otherwise does nothing.</summary>
        public static KnocksRetirementResult Run(ISaveFileSystem fs, string directory)
        {
            if (!Pending(fs, directory))
            {
                return new KnocksRetirementResult(false, false, Array.Empty<string>());
            }

            var steps = new List<string>();

            // 1. The street forgets the knocks case (idempotent: removes only its own IDs).
            bool streetChanged = new StreetStore(fs, directory).RetireKnocksCase();
            if (streetChanged)
            {
                steps.Add("street: knocks memories dropped");
            }

            // 2. The knocks case's seen set goes, so the new opening plays.
            var seen = new SaveSlotPaths(directory, KnocksCutsceneSlot);
            DeleteIfPresent(fs, seen.Latest, steps);
            DeleteIfPresent(fs, seen.Temp, steps);
            DeleteIfPresent(fs, seen.Previous, steps);

            // 3. The commit: keep the save as retired, then clear the slot. The latest copy wins over an older retired
            // file (a crash between this delete and the move is finished on the next run, which finds the latest still
            // there); the previous copy is kept only when no latest survived.
            var paths = KnocksPaths(directory);
            string retired = RetiredPath(directory);
            if (fs.Exists(paths.Latest))
            {
                DeleteIfPresent(fs, retired, steps);
                fs.Move(paths.Latest, retired);
                steps.Add("moved " + paths.Latest + " → " + retired);
            }
            else if (!fs.Exists(retired) && fs.Exists(paths.Previous))
            {
                fs.Move(paths.Previous, retired);
                steps.Add("moved " + paths.Previous + " → " + retired);
            }

            DeleteIfPresent(fs, paths.Temp, steps);
            DeleteIfPresent(fs, paths.Previous, steps);
            return new KnocksRetirementResult(true, streetChanged, steps);
        }

        private static void DeleteIfPresent(ISaveFileSystem fs, string path, List<string> steps)
        {
            if (fs.Exists(path))
            {
                fs.Delete(path);
                steps.Add("deleted " + path);
            }
        }
    }
}
