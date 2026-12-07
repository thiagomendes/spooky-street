using System;
using System.Collections.Generic;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;

namespace SpookyStreet.Core.Case
{
    /// <summary>One Use target of the lantern case: where it is and the action it sends (§3).</summary>
    public sealed class LanternTarget
    {
        internal LanternTarget(string id, LanternAction action, StagePoint position)
        {
            Id = id;
            Action = action;
            Position = position;
        }

        /// <summary>Stable name (logs, tests and the world's marker names; never saved).</summary>
        public string Id { get; }

        public LanternAction Action { get; }

        public StagePoint Position { get; }

        public override string ToString() => Id + " " + Position;
    }

    /// <summary>
    /// Where the lantern case's clues and witnesses are (§3, metres, north +Z, origin at the plaza). Bench, Vale and Bea
    /// keep their places from <see cref="CaseStage"/>; the new spots are the design's proposals, held to the 1.5 m rules by
    /// tests (no paper bat on a clue, hint areas clear of every clue). The world package (WP4) wires a Use target at each
    /// and may settle a spot against its own tests; these values are the contract it starts from.
    /// </summary>
    public static class LanternStage
    {
        public const string StarLantern = "lantern.star_lantern";
        public const string WindowLook = "lantern.window_look";
        public const string OrangeScrap = "lantern.orange_scrap";
        public const string Bench = "lantern.bench";
        public const string Vale = "lantern.vale";
        public const string Bea = "lantern.bea";
        public const string SideGate = "lantern.side_gate";
        public const string SmallPrints = "lantern.small_prints";
        public const string NanaDoor = "lantern.nana_door";
        public const string LanternTable = "lantern.table";
        public const string JuneLookout = "lantern.june_lookout";
        public const string WindowView = "lantern.window_view";

        private const float Ifz = CaseRouteLayout.InteriorFrontZ;

        /// <summary>The star lantern hangs from Pip's porch hook (<see cref="LanternArt"/>'s suggested place).</summary>
        public static readonly StagePoint StarLanternSpot = new StagePoint(LanternArt.PorchHookX, LanternArt.PorchHookY, LanternArt.PorchHookZ);

        /// <summary>
        /// "Look up": on Pip's porch deck west of the door's line, facing up the lane to the round window. Settled by the
        /// world package (WP4): off the middle of the steps, where the trick-or-treat groups stand to ring her bell
        /// (<c>LivingStreetLayout.PorchStand*</c>), so no group ever stands within 1.5 m of it, ≥ 1.5 m from bats 01 and 02, and
        /// out of reach of the dress-up trunk's spot, so the trunk keeps its own Use target.
        /// </summary>
        public static readonly StagePoint WindowLookSpot = new StagePoint(-1.0f, 0.9f, -13.6f);

        /// <summary>
        /// The decoy on the lawn beside Pip's front path, ≥ 1.5 m from bat 04 and from the groups walking up the path to
        /// her steps (settled by WP4).
        /// </summary>
        public static readonly StagePoint OrangeScrapSpot = new StagePoint(-2.25f, 0.05f, -9.4f);

        /// <summary>
        /// The new picket gate in the heart's south hedge line east of Pip's house (latch up, open): where the art kit
        /// reviewed it (<c>Case01Art.GateX</c>/<c>GateZ</c>, WP2), in the middle of the hedge module at x 3..9.
        /// </summary>
        public static readonly StagePoint SideGateSpot = new StagePoint(6f, 0f, -17.5f);

        /// <summary>
        /// The soft soil of the pumpkin bed inside the side gate, beside the house's east wall: the bed's level patch,
        /// south of the yards' north fence so the passage beside it stays clear (settled by WP4; the art kit's bed is
        /// placed here by the world).
        /// </summary>
        public static readonly StagePoint SmallPrintsSpot = new StagePoint(Case01Art.PrintsX, Case01Art.PrintsY, Case01Art.PrintsZ);

        /// <summary>Nana Pearl's door, facing the garden gate across the east lane.</summary>
        public static readonly StagePoint NanaDoorSpot = new StagePoint(39.2f, 0f, 8.7f);

        /// <summary>The lantern table's top (star offcuts and glitter while the case is open).</summary>
        public static readonly StagePoint TableSpot = new StagePoint(LivingStreetLayout.TableX, LanternArt.TableTopHeight, LivingStreetLayout.TableZ);

        /// <summary>
        /// June's lookout in the attic loft, east of the round window in the front gable, by the craft corner: settled
        /// by the world package (WP4) on the loft's walkable floor, ≥ 1.5 m from bat 09 (which sits over the floor in
        /// front of the window), from the window view and from the dormer's arrival point (Pip never lands on June), and
        /// far enough from the east knee wall that the roof leaves room for Pip over June's head, and north of the craft
        /// table, so a child who lands on her head slides off onto the floor rather than onto the table.
        /// </summary>
        public static readonly StagePoint JuneLookoutSpot = new StagePoint(1.5f, CaseRouteLayout.LoftY, Ifz + 4.2f);

        /// <summary>At the round window in the loft's front gable, looking down the lane to Pip's porch (settled by WP4).</summary>
        public static readonly StagePoint WindowViewSpot = new StagePoint(-0.4f, CaseRouteLayout.LoftY, Ifz + 0.45f);

        /// <summary>Every Use target of the case.</summary>
        public static readonly IReadOnlyList<LanternTarget> Targets = Build();

        public static LanternTarget Find(string id)
        {
            foreach (var target in Targets)
            {
                if (target.Id == id)
                {
                    return target;
                }
            }

            return null;
        }

        /// <summary>The side passage: along the east wall of Pip's house from her yard to the side gate (plan box).</summary>
        public static bool InSidePassage(float x, float z) =>
            x >= PipHouseArt.HalfWidth - 0.2f && x <= SideGateSpot.X + 1.6f &&
            z >= PipHouseArt.BackZ && z <= SideGateSpot.Z + 0.3f;

        /// <summary>Horizontal distance between two points (metres).</summary>
        public static float PlanDistance(StagePoint a, StagePoint b)
        {
            float dx = a.X - b.X, dz = a.Z - b.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        private static LanternTarget[] Build()
        {
            StagePoint At(string caseStagePoint) => CaseStage.Find(caseStagePoint).Position;
            return new[]
            {
                new LanternTarget(StarLantern, LanternAction.Of(LanternActionKind.LookAtLantern), StarLanternSpot),
                new LanternTarget(WindowLook, LanternAction.Of(LanternActionKind.LookUp), WindowLookSpot),
                new LanternTarget(OrangeScrap, LanternAction.Of(LanternActionKind.LookAtScrap), OrangeScrapSpot),
                new LanternTarget(Bench, LanternAction.Of(LanternActionKind.SitOnBench), At(CaseStage.PointBench)),
                new LanternTarget(Vale, LanternAction.Talk(LanternWitness.Vale), At(CaseStage.PointVale)),
                new LanternTarget(Bea, LanternAction.Talk(LanternWitness.Bea), At(CaseStage.PointBea)),
                new LanternTarget(SideGate, LanternAction.Of(LanternActionKind.LookAtGate), SideGateSpot),
                new LanternTarget(SmallPrints, LanternAction.Of(LanternActionKind.LookAtPrints), SmallPrintsSpot),
                new LanternTarget(NanaDoor, LanternAction.Talk(LanternWitness.Nana), NanaDoorSpot),
                new LanternTarget(LanternTable, LanternAction.Of(LanternActionKind.LookAtTable), TableSpot),
                new LanternTarget(JuneLookout, LanternAction.Talk(LanternWitness.June), JuneLookoutSpot),
                new LanternTarget(WindowView, LanternAction.Of(LanternActionKind.LookOutWindow), WindowViewSpot),
            };
        }
    }

    /// <summary>One authored hint area of the lantern case: a place a hint leads to, never the object in it.</summary>
    public sealed class LanternHintArea
    {
        internal LanternHintArea(string id, StagePoint centre, float radius)
        {
            Id = id;
            Centre = centre;
            Radius = radius;
        }

        public string Id { get; }

        public StagePoint Centre { get; }

        public float Radius { get; }

        public override string ToString() => Id + " " + Centre;
    }

    /// <summary>
    /// The hint areas of the lantern case (§7). Each centre is ≥ <see cref="HintAreas.MinClearance"/> from every Use
    /// target and each radius ≥ <see cref="HintAreas.MinRadius"/>, so a glow or a bat trail covers a place, never picks
    /// out a clue.
    /// </summary>
    public static class LanternHintAreas
    {
        public const string Porch = "porch";
        public const string PorchRail = "porch_rail";
        public const string Green = "green";
        public const string NanaPorch = "nana_porch";
        public const string Bench = "bench";
        public const string SidePassage = "side_passage";
        public const string TreehouseWay = "treehouse_way";

        public static readonly IReadOnlyList<LanternHintArea> All = new[]
        {
            // The lawn west of the porch, where the lantern hangs out over the grass.
            new LanternHintArea(Porch, new StagePoint(-3.2f, 0.1f, -11.0f), 2.4f),
            // The path east of the porch steps, looking at the rail and up the lane.
            new LanternHintArea(PorchRail, new StagePoint(1.6f, 0.1f, -10.6f), 2.4f),
            // The lane in front of the lantern table.
            new LanternHintArea(Green, new StagePoint(LivingStreetLayout.TableX + 2.6f, 0.1f, LivingStreetLayout.TableZ + 1.2f), 2.4f),
            // The sidewalk in front of Nana Pearl's porch.
            new LanternHintArea(NanaPorch, new StagePoint(39.2f, 0.1f, 6.0f), 2.4f),
            // The plaza's east corner in front of Mr. Vale's bench (as the knocks case's bench area).
            new LanternHintArea(Bench, new StagePoint(5.4f, 0.1f, 1.6f), 2.6f),
            // In front of the gap east of Pip's house, where the side gate creaks.
            new LanternHintArea(SidePassage, new StagePoint(5.6f, 0.1f, -14.4f), 2.2f),
            // The side yard at the foot of the treehouse ramp (the way up to June).
            new LanternHintArea(TreehouseWay, new StagePoint(-11.2f, 0.1f, 5.6f), 3f),
        };

        public static LanternHintArea Get(string id)
        {
            foreach (var area in All)
            {
                if (area.Id == id)
                {
                    return area;
                }
            }

            return null;
        }

        /// <summary>3D distance from an area's centre to the nearest Use target of the lantern case.</summary>
        public static float Clearance(LanternHintArea area, out string nearest)
        {
            if (area == null)
            {
                throw new ArgumentNullException(nameof(area));
            }

            float best = float.MaxValue;
            nearest = null;
            foreach (var target in LanternStage.Targets)
            {
                float dx = target.Position.X - area.Centre.X;
                float dy = target.Position.Y - area.Centre.Y;
                float dz = target.Position.Z - area.Centre.Z;
                float d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (d < best)
                {
                    best = d;
                    nearest = target.Id;
                }
            }

            return best;
        }
    }
}
