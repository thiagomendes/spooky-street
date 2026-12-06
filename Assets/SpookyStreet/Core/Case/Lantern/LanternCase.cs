using System;
using System.Collections.Generic;

namespace SpookyStreet.Core.Case
{
    /// <summary>
    /// Persistent facts of case 01 "The Lantern on Pip's Porch" (docs/case01-lantern.md §8, D36). Code uses this enum;
    /// saves use <see cref="LanternFactDefinition.StableId"/> only, so the enum may be reordered freely. Never key
    /// progress off display text.
    /// </summary>
    public enum LanternFact
    {
        /// <summary>The intro: the star lantern is lit on Pip's hook (raises "Who hung the lantern?").</summary>
        LanternGift,

        /// <summary>Pip looked at the lantern on the hook (the star-lantern sticker).</summary>
        LanternSeen,

        /// <summary>"Look up" at the porch rail: a pointy hat ducks at the round window (the window-girl sticker).</summary>
        WindowGirl,

        /// <summary>The orange scrap on the path (the honest decoy).</summary>
        ScrapExamined,

        /// <summary>Mr. Vale's testimony: nobody came up the front path (raises "Which way did they come?").</summary>
        ValeSpoke,

        /// <summary>Sitting on the bench: the whole front path is in view.</summary>
        ViewChecked,

        /// <summary>The side gate: open, latch up (raises "Which way did they come?").</summary>
        GateExamined,

        /// <summary>The small pointy prints in the soft soil (looked at, §14: looking is enough).</summary>
        PrintsMeasured,

        /// <summary>Measure: Pip's boot beside a print. Adds the comparison to the prints' memory; never needed.</summary>
        BootCompared,

        /// <summary>Nana Pearl's testimony: a little someone in a pointy hat at the garden gate (raises the way question).</summary>
        NanaSpoke,

        /// <summary>Star offcuts and silver glitter on the lantern table.</summary>
        ScrapsExamined,

        /// <summary>Bea's testimony: the porch was dark, the groups went past.</summary>
        BeaSpoke,

        /// <summary>Pip met June in the loft (before or after the deductions; the stamp needs it).</summary>
        JuneMet,

        /// <summary>From the round window: the whole lane, and Pip's porch.</summary>
        ViewExamined,

        // The child's own deductions (a right set of stickers on a question), then the case stamp.
        SolvedWho,
        SolvedWay,
        SolvedWhy,
        CaseStamped,
    }

    /// <summary>One row of the lantern case's fact table.</summary>
    public sealed class LanternFactDefinition
    {
        internal LanternFactDefinition(LanternFact fact, string stableId, FactRole role, params LanternFact[] implies)
        {
            Fact = fact;
            StableId = stableId;
            Role = role;
            Implies = implies ?? Array.Empty<LanternFact>();
        }

        public LanternFact Fact { get; }

        /// <summary>Saved ID, e.g. "c01.side.gate_examined". Never change a shipped ID; add a migration instead.</summary>
        public string StableId { get; }

        /// <summary>Required facts gate the stamp; Route facts are on the main line; Optional facts never block anything.</summary>
        public FactRole Role { get; }

        /// <summary>Facts physically implied (looking at the lantern means it was there; measuring means the prints were seen).</summary>
        public IReadOnlyList<LanternFact> Implies { get; }
    }

    /// <summary>
    /// The ONE definition table of the lantern case 01 (D36, docs/case01-lantern.md §8). It replaces the knocks case
    /// (D42), whose IDs live on only in its retirement (<c>Save/KnocksCaseRetirement</c>). The case keeps the number
    /// "c01" in its fact IDs; its save and its street record carry <see cref="CaseId"/>, so a knocks save can never be
    /// read as lantern progress.
    /// </summary>
    public static class LanternCase
    {
        /// <summary>The case's ID in its save ("caseId"), the street's solved cases and its street memories.</summary>
        public const string CaseId = "c01-lantern";

        public static readonly IReadOnlyList<LanternFactDefinition> Facts = new[]
        {
            new LanternFactDefinition(LanternFact.LanternGift, "c01.case.lantern_gift", FactRole.Route),
            new LanternFactDefinition(LanternFact.LanternSeen, "c01.porch.lantern_seen", FactRole.Optional, LanternFact.LanternGift),
            new LanternFactDefinition(LanternFact.WindowGirl, "c01.porch.window_girl", FactRole.Optional),
            new LanternFactDefinition(LanternFact.ScrapExamined, "c01.porch.scrap_examined", FactRole.Optional),
            new LanternFactDefinition(LanternFact.ValeSpoke, "c01.bench.vale_spoke", FactRole.Optional),
            new LanternFactDefinition(LanternFact.ViewChecked, "c01.bench.view_checked", FactRole.Optional),
            new LanternFactDefinition(LanternFact.GateExamined, "c01.side.gate_examined", FactRole.Optional),
            new LanternFactDefinition(LanternFact.PrintsMeasured, "c01.side.prints_measured", FactRole.Optional),
            new LanternFactDefinition(LanternFact.BootCompared, "c01.side.boot_compared", FactRole.Optional, LanternFact.PrintsMeasured),
            new LanternFactDefinition(LanternFact.NanaSpoke, "c01.east.nana_spoke", FactRole.Optional),
            new LanternFactDefinition(LanternFact.ScrapsExamined, "c01.green.scraps_examined", FactRole.Optional),
            new LanternFactDefinition(LanternFact.BeaSpoke, "c01.plaza.bea_spoke", FactRole.Optional),
            new LanternFactDefinition(LanternFact.JuneMet, "c01.loft.june_met", FactRole.Required),
            new LanternFactDefinition(LanternFact.ViewExamined, "c01.loft.view_examined", FactRole.Optional),
            new LanternFactDefinition(LanternFact.SolvedWho, "c01.solved.who", FactRole.Required),
            new LanternFactDefinition(LanternFact.SolvedWay, "c01.solved.way", FactRole.Required),
            new LanternFactDefinition(LanternFact.SolvedWhy, "c01.solved.why", FactRole.Optional),
            new LanternFactDefinition(LanternFact.CaseStamped, "c01.case.stamped", FactRole.Route),
        };

        /// <summary>
        /// The stamp (§8): both deductions and meeting June, in any order; whichever lands last stamps the case and plays
        /// the reveal. "Why did she do it?" is the detective's extra and is never needed.
        /// </summary>
        public static readonly IReadOnlyList<LanternFact> StampRequires = new[]
        {
            LanternFact.SolvedWho, LanternFact.SolvedWay, LanternFact.JuneMet,
        };

        private static readonly Dictionary<string, LanternFact> ByStableId = BuildIndex();

        public static LanternFactDefinition Get(LanternFact fact)
        {
            foreach (var definition in Facts)
            {
                if (definition.Fact == fact)
                {
                    return definition;
                }
            }

            throw new ArgumentOutOfRangeException(nameof(fact), fact, "fact has no definition");
        }

        public static string StableId(LanternFact fact) => Get(fact).StableId;

        public static bool TryParse(string stableId, out LanternFact fact)
        {
            if (stableId != null && ByStableId.TryGetValue(stableId, out fact))
            {
                return true;
            }

            fact = default;
            return false;
        }

        private static Dictionary<string, LanternFact> BuildIndex()
        {
            var index = new Dictionary<string, LanternFact>(StringComparer.Ordinal);
            foreach (var definition in Facts)
            {
                index.Add(definition.StableId, definition.Fact);
            }

            return index;
        }
    }

    /// <summary>
    /// Stable safe-anchor and place IDs of the lantern case (§3). Saves store these strings; the world maps them to
    /// marker transforms; the notebook's "?" outline shows the place badge of an unfound clue (§7).
    /// </summary>
    public static class LanternAnchors
    {
        /// <summary>Pip's porch: the hook, the window-look rail and the path with the scrap. Where the case starts.</summary>
        public const string Porch = "c01.anchor.pip_porch";
        public const string Plaza = "c01.anchor.plaza";
        public const string BeaCorner = "c01.anchor.bicycle_corner";
        public const string Bench = "c01.anchor.bench";
        public const string SideGate = "c01.anchor.side_gate";
        public const string NanaPorch = "c01.anchor.nana_porch";
        public const string Green = "c01.anchor.green";
        public const string SideYard = "c01.anchor.side_yard";
        public const string Treehouse = "c01.anchor.treehouse";
        public const string Loft = "c01.anchor.loft";

        public const string Start = Porch;

        /// <summary>Unknown anchors restore here.</summary>
        public const string Fallback = Plaza;

        public static readonly IReadOnlyList<string> All = new[]
        {
            Porch, Plaza, BeaCorner, Bench, SideGate, NanaPorch, Green, SideYard, Treehouse, Loft,
        };

        public static bool IsKnown(string anchorId)
        {
            foreach (string id in All)
            {
                if (string.Equals(id, anchorId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A saved anchor, or the plaza for an unknown one. Every place is open from the start (no gate in this case).</summary>
        public static string Resolve(string anchorId) => IsKnown(anchorId) ? anchorId : Fallback;
    }
}
