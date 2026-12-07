using System;
using System.Collections.Generic;
using SpookyStreet.Core.Localization;
using HintKeys = SpookyStreet.Core.Localization.LocalizationKeys.Hints;

namespace SpookyStreet.Core.Case
{
    /// <summary>
    /// Where the radio points in the lantern case (§7): an authored area holding an unfound clue of the earliest open
    /// question, or the way to June. Derived from facts only; never saved.
    /// </summary>
    public enum LanternObjective
    {
        /// <summary>"Who", nothing found yet: Pip's porch, where the lantern glows.</summary>
        Porch,

        /// <summary>"Who", the someone-seen idea uncovered: the porch rail (the round window flickers up the lane).</summary>
        PorchRail,

        /// <summary>"Who", the sign idea uncovered: the Green, where the lantern table is.</summary>
        Green,

        /// <summary>"Who", the child idea uncovered: Nana Pearl's porch.</summary>
        NanaPorch,

        /// <summary>"Way" not raised yet, or its not-the-front idea uncovered: Mr. Vale's bench.</summary>
        Bench,

        /// <summary>"Way", the side idea uncovered: the side passage and its gate.</summary>
        SidePassage,

        /// <summary>Every needed clue is out of the world but June is not met: the side yard and the treehouse way.</summary>
        MeetJune,

        /// <summary>Clues found and June met, a deduction still open: the radio points to the notebook, never to a pairing.</summary>
        Notebook,

        /// <summary>Stamped: free roam.</summary>
        FreeRoam,
    }

    /// <summary>
    /// The hint ladder of the lantern case (§7). Tier 1 is a sensory line about the area, tier 2 the trail to it, tier
    /// 3 only a move demonstration where a move blocks the way (two pips elsewhere). Hints answer "where can I look?",
    /// never "what does it mean?": the objective comes from which idea of the earliest open question the found stickers
    /// cannot cover, and only its area is named.
    /// </summary>
    public static class LanternHints
    {
        private static readonly Dictionary<LanternObjective, string[]> Table = new Dictionary<LanternObjective, string[]>
        {
            { LanternObjective.Porch, new[] { LocalizationKeys.Lantern.HintPorchObserve, LocalizationKeys.Lantern.HintPorchLocate } },
            { LanternObjective.PorchRail, new[] { LocalizationKeys.Lantern.HintPorchRailObserve, LocalizationKeys.Lantern.HintPorchRailLocate } },
            { LanternObjective.Green, new[] { LocalizationKeys.Lantern.HintGreenObserve, LocalizationKeys.Lantern.HintGreenLocate } },
            { LanternObjective.NanaPorch, new[] { LocalizationKeys.Lantern.HintNanaPorchObserve, LocalizationKeys.Lantern.HintNanaPorchLocate } },
            { LanternObjective.Bench, new[] { LocalizationKeys.Lantern.HintBenchObserve, LocalizationKeys.Lantern.HintBenchLocate } },
            { LanternObjective.SidePassage, new[] { LocalizationKeys.Lantern.HintSidePassageObserve, LocalizationKeys.Lantern.HintSidePassageLocate } },
            { LanternObjective.MeetJune, new[] { LocalizationKeys.Lantern.HintTreehouseObserve, LocalizationKeys.Lantern.HintTreehouseLocate } },
            { LanternObjective.Notebook, new[] { LocalizationKeys.Lantern.HintNotebookObserve, LocalizationKeys.Lantern.HintNotebookLocate } },
            { LanternObjective.FreeRoam, new[] { HintKeys.FreeRoamObserve, HintKeys.FreeRoamLocate } },
        };

        /// <summary>Areas per idea of "who" (someone seen, her sign, a child) and of "way" (not the front, the side).</summary>
        private static readonly LanternObjective[] WhoIdeaAreas =
        {
            LanternObjective.PorchRail, LanternObjective.Green, LanternObjective.NanaPorch,
        };

        private static readonly LanternObjective[] WayIdeaAreas = { LanternObjective.Bench, LanternObjective.SidePassage };

        public static LanternObjective ObjectiveFor(LanternState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (state.Stamped)
            {
                return LanternObjective.FreeRoam;
            }

            var found = LanternNotebook.FoundIds(state);
            var who = LanternNotebook.Question(LanternNotebook.QuestionWho);
            if (!who.IsSolved(state))
            {
                bool anyFound = found.Count > 0;
                int idea = who.FirstUncoveredIdea(found);
                if (!anyFound)
                {
                    return LanternObjective.Porch;
                }

                if (idea >= 0)
                {
                    return WhoIdeaAreas[idea];
                }
            }

            var way = LanternNotebook.Question(LanternNotebook.QuestionWay);
            if (!way.IsSolved(state))
            {
                // Not asked yet: Vale's seat is where the world asks it (his line, or the gate beyond the path).
                int idea = way.IsRaised(state) ? way.FirstUncoveredIdea(found) : 0;
                if (idea >= 0)
                {
                    return WayIdeaAreas[idea];
                }
            }

            return state.Has(LanternFact.JuneMet) ? LanternObjective.Notebook : LanternObjective.MeetJune;
        }

        /// <summary>The area the objective's hints point to (null for the notebook and free roam).</summary>
        public static LanternHintArea AreaFor(LanternObjective objective)
        {
            switch (objective)
            {
                case LanternObjective.Porch:
                    return LanternHintAreas.Get(LanternHintAreas.Porch);
                case LanternObjective.PorchRail:
                    return LanternHintAreas.Get(LanternHintAreas.PorchRail);
                case LanternObjective.Green:
                    return LanternHintAreas.Get(LanternHintAreas.Green);
                case LanternObjective.NanaPorch:
                    return LanternHintAreas.Get(LanternHintAreas.NanaPorch);
                case LanternObjective.Bench:
                    return LanternHintAreas.Get(LanternHintAreas.Bench);
                case LanternObjective.SidePassage:
                    return LanternHintAreas.Get(LanternHintAreas.SidePassage);
                case LanternObjective.MeetJune:
                    return LanternHintAreas.Get(LanternHintAreas.TreehouseWay);
                default:
                    return null;
            }
        }

        /// <summary>The place badge a stuck child's musing may light for an unfound clue (§7), as a hint objective.</summary>
        public static LanternObjective ObjectiveForPlace(string placeAnchor)
        {
            switch (placeAnchor)
            {
                case LanternAnchors.Porch:
                    return LanternObjective.Porch;
                case LanternAnchors.Bench:
                    return LanternObjective.Bench;
                case LanternAnchors.SideGate:
                    return LanternObjective.SidePassage;
                case LanternAnchors.Green:
                    return LanternObjective.Green;
                case LanternAnchors.NanaPorch:
                    return LanternObjective.NanaPorch;
                case LanternAnchors.Loft:
                    return LanternObjective.MeetJune;
                default:
                    return LanternObjective.FreeRoam;
            }
        }

        /// <summary>The line for a tier: tier 3 names a move (<paramref name="move"/>) or, without one, the trail line stands.</summary>
        public static string HintFor(LanternObjective objective, HintTier tier, HintMove move = HintMove.None)
        {
            int index = (int)tier;
            if (index < 0 || index > 2)
            {
                throw new ArgumentOutOfRangeException(nameof(tier), tier, "unknown hint tier");
            }

            if (tier == HintTier.Action)
            {
                return HintMoves.LineKey(move) ?? Table[objective][(int)HintTier.Location];
            }

            return Table[objective][index];
        }

        /// <summary>Every hint key the lantern case can show (for the strings package's checks).</summary>
        public static IEnumerable<string> AllKeys()
        {
            foreach (var row in Table.Values)
            {
                foreach (string key in row)
                {
                    yield return key;
                }
            }
        }
    }

    /// <summary>
    /// Escalation of radio hints for the current lantern objective: each request gives the next tier, a new objective
    /// starts again from tier 1, tier 3 exists only where a move blocks the way. In memory only, never saved, no count.
    /// </summary>
    public sealed class LanternHintSession
    {
        private LanternObjective? _objective;
        private int _given;

        /// <summary>The move that blocks Pip where she stands now (None: no tier 3).</summary>
        public Func<LanternObjective, HintMove> MoveAt { get; set; }

        /// <summary>The tier the next request gives (Observation for a new objective).</summary>
        public HintTier NextTier(LanternState state)
        {
            var objective = LanternHints.ObjectiveFor(state);
            if (_objective != objective)
            {
                return HintTier.Observation;
            }

            var move = MoveAt != null ? MoveAt(objective) : HintMove.None;
            return (HintTier)Math.Min(_given, move == HintMove.None ? (int)HintTier.Location : (int)HintTier.Action);
        }

        public string Request(LanternState state)
        {
            var objective = LanternHints.ObjectiveFor(state);
            if (_objective != objective)
            {
                _objective = objective;
                _given = 0;
            }

            var move = MoveAt != null ? MoveAt(objective) : HintMove.None;
            var tier = (HintTier)Math.Min(_given, move == HintMove.None ? (int)HintTier.Location : (int)HintTier.Action);
            _given = Math.Min(_given + 1, (int)HintTier.Action);
            return LanternHints.HintFor(objective, tier, move);
        }
    }
}
