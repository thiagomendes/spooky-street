using System.Collections.Generic;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Season;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// A five-night fixture season (plan P1: multi-night layouts proved before case 02 exists): case 01's real row, then
    /// four fixture nights covering every row shape: a title or none, a gift or none, a place or none, a tool given
    /// directly or in a parcel, extras and spare lanterns. Never shown in a build.
    /// </summary>
    public static class SeasonFixtures
    {
        public const string N2 = "fx02";
        public const string N3 = "fx03";
        public const string N4 = "fx04";
        public const string N5 = "fx05";
        public const string Torch = "tool.fx_torch";
        public const string Steps = "place.fx_steps";
        public const string Parade = "place.fx_parade";

        public static readonly SeasonTool TorchTool = new SeasonTool(Torch, "ui.verb.fx_shine", "ui.parent.fx_torch",
            new[] { new SeasonSpot("fx_glow", "lens.find.fx_glow"), new SeasonSpot("fx_shadow", "lens.find.fx_shadow") });

        public static readonly SeasonNight Night2 = new SeasonNight(N2, "bea", "BadgeStar2", BadgeStep.StreetDetective,
            Questions(N2, "who", "how"), 0, "gift.fx02", new SeasonPlace(Steps, "kit", "fx.line.steps", "ui.parent.fx_steps"),
            null, null, Album(N2, true, true));

        public static readonly SeasonNight Night3 = new SeasonNight(N3, "theo", "BadgeRibbon", null,
            Questions(N3, "who", "how", "why"), 1, "gift.fx03", null, TorchTool, null, Album(N3, true, false));

        public static readonly SeasonNight Night4 = new SeasonNight(N4, "ortega", "BadgeStar3", BadgeStep.LaneDetective,
            Questions(N4, "who", "where"), 0, null, null, null, null, Album(N4, false, false));

        public static readonly SeasonNight Night5 = new SeasonNight(N5, "vale", "BadgeRim", BadgeStep.CandlebrookDetective,
            Questions(N5, "who", "how", "why", "when"), 2, "gift.fx05",
            new SeasonPlace(Parade, "june", "fx.line.parade", "ui.parent.fx_parade"), null, null, Album(N5, true, true));

        public static readonly SeasonTable Table = new SeasonTable(new[] { SeasonNights.Case01, Night2, Night3, Night4, Night5 });

        public static IReadOnlyList<SeasonNight> Nights => Table.Nights;

        /// <summary>A night's save with the given questions solved (all of them when null).</summary>
        public static SeasonPlay Play(SeasonNight night, bool stamped, IEnumerable<string> solved = null)
        {
            var questions = new List<string>(solved ?? night.Questions);
            var comics = new List<SeasonComic>();
            foreach (string q in questions)
            {
                comics.Add(new SeasonComic(q, new[] { "st." + q + ".a", "st." + q + ".b" }));
            }

            return new SeasonPlay(night.CaseId, stamped, questions, comics);
        }

        /// <summary>A finished night that skipped its last question when it has more than two (an extra).</summary>
        public static SeasonPlay Finished(SeasonNight night)
        {
            var solved = new List<string>(night.Questions);
            if (solved.Count > 2)
            {
                solved.RemoveAt(solved.Count - 1);
            }

            return Play(night, true, solved);
        }

        private static string[] Questions(string caseId, params string[] names)
        {
            var ids = new string[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                ids[i] = caseId + ".note.q_" + names[i];
            }

            return ids;
        }

        private static SeasonAlbumKeys Album(string caseId, bool gift, bool place) =>
            new SeasonAlbumKeys("season." + caseId + ".album.title", "season." + caseId + ".album.porch",
                "season." + caseId + ".album.friend", "season." + caseId + ".album.badge",
                gift ? "season." + caseId + ".album.gift" : null, place ? "season." + caseId + ".album.place" : null);
    }
}
