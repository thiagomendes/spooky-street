using System;
using SpookyStreet.Core.Localization;
using SpookyStreet.Core.Season;

namespace SpookyStreet.Core.Case
{
    /// <summary>
    /// The detective badge's title steps (D38), in the order the season reaches them. Case 01 gives Junior Detective;
    /// the milestones of D44.4 give the rest (night 2, night 4, the finale). Never shown as a number; the season table
    /// (<see cref="SeasonNights"/>) says which night reaches which step.
    /// </summary>
    public enum BadgeStep
    {
        NewKid,
        JuniorDetective,
        StreetDetective,
        LaneDetective,
        CandlebrookDetective,
    }

    /// <summary>
    /// The lantern string over Pip's porch (D38, §10), derived from the case's facts: one small lantern per solved
    /// question (the extra one included) and the big middle lantern with the stamp. Wordless: the world draws lit and
    /// unlit lanterns, never a count. A replay rests it with the rest of the case (D29) until its own stamp.
    /// </summary>
    public readonly struct LanternString : IEquatable<LanternString>
    {
        /// <summary>Small lanterns on the string that case 01 can light ("who", "way" and the extra "why").</summary>
        public const int SmallSlots = 3;

        private LanternString(bool who, bool way, bool why, bool big)
        {
            WhoLit = who;
            WayLit = way;
            WhyLit = why;
            BigLit = big;
        }

        public bool WhoLit { get; }

        public bool WayLit { get; }

        public bool WhyLit { get; }

        /// <summary>The big middle lantern: the case stamp (shown in the ending's beat 5).</summary>
        public bool BigLit { get; }

        /// <summary>Whether small lantern <paramref name="slot"/> (0 who, 1 way, 2 why) glows.</summary>
        public bool SmallLit(int slot) => slot == 0 ? WhoLit : slot == 1 ? WayLit : slot == 2 && WhyLit;

        /// <summary>Night 1's segment of the season string (<see cref="SeasonProgress.Segment"/>), as the lantern case sees it.</summary>
        public static LanternString For(LanternState state)
        {
            var segment = SeasonProgress.Segment(SeasonNights.Case01, SeasonPlay.FromLantern(state), false, true);
            return new LanternString(segment.SmallLit(LanternNotebook.QuestionWho), segment.SmallLit(LanternNotebook.QuestionWay),
                segment.SmallLit(LanternNotebook.QuestionWhy), segment.BigLit);
        }

        public bool Equals(LanternString other) =>
            WhoLit == other.WhoLit && WayLit == other.WayLit && WhyLit == other.WhyLit && BigLit == other.BigLit;

        public override bool Equals(object obj) => obj is LanternString other && Equals(other);

        public override int GetHashCode() => (WhoLit ? 1 : 0) | (WayLit ? 2 : 0) | (WhyLit ? 4 : 0) | (BigLit ? 8 : 0);
    }

    /// <summary>
    /// What the world shows of the lantern case's progress, derived from facts and the street (pure). The world package
    /// lays it over the scene; nothing here is saved separately.
    /// </summary>
    public static class LanternProgress
    {
        /// <summary>
        /// The badge on Pip's cape (§10): Junior Detective once the street remembers the lantern case or the current save
        /// carries its stamp. A replay keeps the badge (the street keeps it); only a New game takes it away.
        /// </summary>
        public static BadgeStep Badge(bool streetRemembersCase, LanternState current) =>
            SeasonProgress.BadgeFor(SeasonNights.Season,
                streetRemembersCase || (current != null && current.Stamped) ? new[] { LanternCase.CaseId } : Array.Empty<string>());

        /// <summary>The badge's title key (notebook cover, title screen, greetings after the stamp).</summary>
        public static string BadgeTitleKey(BadgeStep step)
        {
            switch (step)
            {
                case BadgeStep.JuniorDetective:
                    return LocalizationKeys.Lantern.BadgeJuniorDetective;
                case BadgeStep.StreetDetective:
                    return SeasonKeyNames.BadgeStreetDetective;
                case BadgeStep.LaneDetective:
                    return SeasonKeyNames.BadgeLaneDetective;
                case BadgeStep.CandlebrookDetective:
                    return SeasonKeyNames.BadgeCandlebrookDetective;
                default:
                    return LocalizationKeys.Lantern.BadgeNewKid;
            }
        }

        /// <summary>
        /// Pip's own lantern (the one she folded in the Lantern Walk) rests "packed in a box" while case 01 is open, so
        /// her porch is dark in the opening; it returns with the stamp, beside June's star (§11).
        /// </summary>
        public static bool PipLanternRests(LanternState state) => state == null || !state.Stamped;

        /// <summary>The star lantern glows on Pip's hook from the intro on (it stays after the stamp).</summary>
        public static bool StarLanternOnHook(LanternState state) => state != null && state.Has(LanternFact.LanternGift);

        /// <summary>
        /// The lantern table examines as the star-scraps clue while the case is open and folds lanterns again from the
        /// stamp (its first fold is the bat lantern for June, in the ending). The scraps stay findable after the stamp.
        /// </summary>
        public static bool TableFolds(LanternState state) => state != null && state.Stamped;

        /// <summary>
        /// June follows Pip down to the porch after a first meeting with a question still open, and waits there (§8);
        /// before any meeting, and after the stamp, she is at her lookout.
        /// </summary>
        public static bool JuneWaitsAtPorch(LanternState state) => state != null && state.Has(LanternFact.JuneMet) && !state.Stamped;

        /// <summary>
        /// True when the save holds something the child did: any fact beyond the intro's star lantern on the hook, which
        /// the game gives by itself. A New game asks before it forgets such a save, never for the intro alone.
        /// </summary>
        public static bool HasProgress(LanternState state) =>
            state != null && state.Count > (state.Has(LanternFact.LanternGift) ? 1 : 0);

        /// <summary>The trick-or-treat groups ring Pip's bell once the star lantern is lit (the opening's last beat on).</summary>
        public static bool GroupsRingPip(LanternState state) => StarLanternOnHook(state);
    }
}
