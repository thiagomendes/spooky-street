using System;
using System.Collections.Generic;
using SpookyStreet.Core.World;

namespace SpookyStreet.Core.LivingStreet
{
    /// <summary>
    /// The west lane and its bend in plan (docs/living-street.md §2.2, §2.3, §9 phase 2 "Scale A";
    /// docs/living-street-west-lane.md). The heart's west hedge opens over z <see cref="GapMinZ"/>…<see cref="GapMaxZ"/> (the
    /// north hedge stays closed), and Lantern Lane runs on west between three porch houses: the Hallorans' party house on
    /// the north side, the sage saltbox and the cedar Dutch colonial on the south side with the side alley's mouth kept free
    /// between them (a later build). Past the Hallorans the lane bends north and climbs gently: a stone-edged ramp, five
    /// stone steps and a landing toward Bramble Row, closed by a cider table where two Bramble Row grown-ups chat; Bramble
    /// Row's tall narrow roofs and washing lines stand on the skyline beyond (no light moves on them: that is case 02's
    /// intro). From the heart's gap the bend's steps sit behind the Hallorans' corner, so each view holds the heart and at
    /// most one end (<see cref="StreetSectors"/>). Pure data: Core tests prove the doors, the walkers and the bend stay
    /// clear of the case, inside the walls and inside the sky.
    /// </summary>
    public static class WestLaneLayout
    {
        // --- The lane and its edges ------------------------------------------------------------------------

        public const float GapMinZ = EnvironmentLayout.WestGapMinZ;
        public const float GapMaxZ = EnvironmentLayout.WestGapMaxZ;

        /// <summary>The west lane runs from the heart's edge to this x (its end hedge's inner face, inside the sky dome).</summary>
        public const float WestEndX = -46f;

        /// <summary>The west lane's south edge (its hedge's inner face); the north edge continues the heart's.</summary>
        public const float WestSouthZ = -14f;

        /// <summary>Hedge lines of the west lane (the boundary hedge model is 6 m long, 0.8 m deep).</summary>
        public const float WestHedgeX = -45.5f;
        public const float WestSouthHedgeZ = -13.5f;

        /// <summary>
        /// The side alley's mouth (living-street §2.2: "x -30, z -4…-22, 2.4 m wide, between two south houses"), kept free for
        /// its later build: 2.4 m plus 0.4 m either side between the saltbox and the cedar house.
        /// </summary>
        public const float AlleyMinX = -32.8f;
        public const float AlleyMaxX = -29.6f;

        /// <summary>True on the west lane (west of the heart, inside its edges, short of the wall behind the cider table).</summary>
        public static bool InWestLane(float x, float z) =>
            x <= -EnvironmentLayout.BlockHalfX && x > WestEndX && z > WestSouthZ && z < EnvironmentLayout.BlockHalfZ &&
            !(x > SlotWestX && x < SlotEastX && z > TableWallZ);

        // --- The bend: a ramp, five stone steps and a landing, closed by the cider table --------------------------

        /// <summary>The bend's centre line (the ramp, the steps, the landing and the table, from south to north).</summary>
        public const float StepsX = -37f;

        /// <summary>The ramp from the lane up to the steps' foot: 5 m wide, 0.5 m of climb over 6.4 m (about 4.5 degrees).</summary>
        public const float RampHalfWidth = 2.5f;
        public const float RampStartZ = 4.6f;
        public const float RampEndZ = 11.0f;
        public const float RampTop = 0.5f;

        /// <summary>Five stone steps (0.2 m rise, 0.38 m tread), 3.2 m wide, up to the landing.</summary>
        public const int StepCount = 5;
        public const float StepRise = 0.2f;
        public const float StepTread = 0.38f;
        public const float StepsHalfWidth = 1.6f;
        public const float StepsEndZ = RampEndZ + StepCount * StepTread;

        /// <summary>The landing in front of the cider table (and the stone cheeks either side of the steps), at this height.</summary>
        public const float LandingY = RampTop + StepCount * StepRise;
        public const float LandingHalfWidth = 2.5f;

        /// <summary>The invisible wall behind the cider table (its south face), across the steps' slot in the north hedge.</summary>
        public const float TableWallZ = 14.9f;

        /// <summary>The slot in the north hedge row where the steps go on toward Bramble Row (the side walls' outer faces).</summary>
        public const float SlotWestX = -41f;
        public const float SlotEastX = -33f;

        /// <summary>The cider table across the landing (its front, model -Z, toward the lane).</summary>
        public const float TableX = StepsX;
        public const float TableZ = 14.4f;
        public const float TableYaw = 0f;
        public const float TableHalfWidth = 1.2f;
        public const float TableHalfDepth = 0.4f;
        public const float TableTop = LandingY + 0.8f;

        /// <summary>Where Pip stands to see the table: on the landing in front of it.</summary>
        public const float TableViewX = StepsX;
        public const float TableViewZ = 13.4f;

        /// <summary>
        /// The two Bramble Row grown-ups chatting behind the table (beyond the wall, out of reach), turned a little toward
        /// each other and the lane: (x, z, Unity yaw) of each, and the recipe each wears.
        /// </summary>
        public static readonly IReadOnlyList<(float X, float Z, float Yaw, string Recipe)> Chatters = new[]
        {
            (StepsX - 0.75f, 15.35f, 150f, "Bramble_A"),
            (StepsX + 0.7f, 15.45f, 215f, "Bramble_B"),
        };

        /// <summary>Bramble Row's skyline (tall narrow roofs and washing lines) on the bank beyond the steps.</summary>
        public const float SkylineX = -37f;
        public const float SkylineZ = 22.5f;
        public const float SkylineBaseY = 2.6f;

        /// <summary>The bend's models (docs/living-street-west-lane.md; tools/blender/env/west_bend.py).</summary>
        public const string BendSteps = "BendSteps";
        public const string CiderTable = "CiderTable";
        public const string BrambleRowSkyline = "BrambleRowSkyline";

        /// <summary>The bend's shared atlas (WestBend_BaseColor...).</summary>
        public const string BendAtlas = "WestBend";

        /// <summary>The bend's pieces as placements (the steps model carries the ramp, the steps, the landing and the cheeks).</summary>
        public static readonly Placement[] Bend =
        {
            new Placement(BendSteps, StepsX, 0f, 0f, 0f, detail: false),
            new Placement(CiderTable, TableX, LandingY, TableZ, TableYaw, collider: PlacementCollider.Bounds,
                halfX: TableHalfWidth, halfZ: TableHalfDepth),
            new Placement(BrambleRowSkyline, SkylineX, SkylineBaseY, SkylineZ, 0f, detail: false),
        };

        /// <summary>
        /// The bend's colliders in world space (the models' own frame is the world's: placed at yaw 0), named so Pip's
        /// footsteps sound on stone (Core Footsteps: "stone", "paving") and on wood at the table: the ramp's pitched
        /// slab, five stacked steps, the landing, the stone cheeks either side of the steps, the landing's parapets and the
        /// table. The ramp's top passes through (z <see cref="RampStartZ"/>, 0) and (<see cref="RampEndZ"/>, <see cref="RampTop"/>).
        /// </summary>
        public static readonly ColliderPart[] Colliders = BuildColliders();

        /// <summary>Height of the walkable surface at (x, z): the ramp, the steps, the landing; 0 elsewhere on the lane.</summary>
        public static float GroundY(float x, float z)
        {
            float dx = Math.Abs(x - StepsX);
            if (dx <= RampHalfWidth && z >= RampStartZ && z < RampEndZ)
            {
                return RampTop * (z - RampStartZ) / (RampEndZ - RampStartZ);
            }

            if (dx <= StepsHalfWidth && z >= RampEndZ && z < StepsEndZ)
            {
                int step = (int)Math.Floor((z - RampEndZ) / StepTread) + 1;
                return RampTop + StepRise * Math.Min(step, StepCount);
            }

            if (dx <= LandingHalfWidth && z >= RampEndZ && z <= TableWallZ + 1f)
            {
                return LandingY;
            }

            return 0f;
        }

        private static ColliderPart[] BuildColliders()
        {
            float run = RampEndZ - RampStartZ;
            float pitch = (float)(Math.Atan2(RampTop, run) * 180.0 / Math.PI);
            const float thick = 0.6f;
            float len = (float)Math.Sqrt(run * run + RampTop * RampTop) + 0.6f;
            double r = pitch * Math.PI / 180.0;
            float cy = RampTop * 0.5f - (float)(thick * 0.5 / Math.Cos(r));
            var list = new List<ColliderPart>
            {
                ColliderPart.Box("BendStonePaving", StepsX, cy, (RampStartZ + RampEndZ) * 0.5f, RampHalfWidth * 2f, thick, len, -pitch),
            };
            for (int i = 1; i <= StepCount; i++)
            {
                list.Add(ColliderPart.Span("BendStoneRise" + i, StepsX - StepsHalfWidth, 0f, RampEndZ + StepTread * (i - 1),
                    StepsX + StepsHalfWidth, RampTop + StepRise * i, TableWallZ + 1f));
            }

            list.Add(ColliderPart.Span("BendStoneTerrace", StepsX - LandingHalfWidth, 0f, StepsEndZ, StepsX + LandingHalfWidth, LandingY,
                TableWallZ + 1f));
            list.Add(ColliderPart.Span("BendStoneCheekWest", StepsX - LandingHalfWidth, 0f, RampEndZ, StepsX - StepsHalfWidth, LandingY,
                StepsEndZ));
            list.Add(ColliderPart.Span("BendStoneCheekEast", StepsX + StepsHalfWidth, 0f, RampEndZ, StepsX + LandingHalfWidth, LandingY,
                StepsEndZ));
            list.Add(ColliderPart.Span("BendStoneParapetWest", StepsX - LandingHalfWidth, LandingY, RampEndZ,
                StepsX - LandingHalfWidth + 0.35f, LandingY + 0.5f, TableWallZ));
            list.Add(ColliderPart.Span("BendStoneParapetEast", StepsX + LandingHalfWidth - 0.35f, LandingY, RampEndZ,
                StepsX + LandingHalfWidth, LandingY + 0.5f, TableWallZ));
            list.Add(ColliderPart.Span("BendCiderTable", TableX - TableHalfWidth, LandingY, TableZ - TableHalfDepth,
                TableX + TableHalfWidth, TableTop, TableZ + TableHalfDepth));
            return list.ToArray();
        }

        // --- The lane's dressing --------------------------------------------------------------------------------

        /// <summary>The west lane's hedges: the north row (with the steps' slot), the south row and the west end.</summary>
        public static readonly Placement[] Hedges = BuildHedges();

        /// <summary>The sidewalk continues west along the north side of the lane, past the ramp's foot.</summary>
        public static readonly Placement[] SidewalkTiles = BuildSidewalk();

        /// <summary>Street lamps, pumpkins by the stoops, a maple at the bend and fallen leaves (off the walkers' lines).</summary>
        public static readonly Placement[] Props =
        {
            new Placement(EnvironmentLayout.StreetLamp, -25.4f, 0f, 4.9f, 0f, collider: PlacementCollider.Pole, halfX: 0.2f, halfZ: 0.2f),
            new Placement(EnvironmentLayout.StreetLamp, -33.9f, 0f, 4.9f, 0f, collider: PlacementCollider.Pole, halfX: 0.2f, halfZ: 0.2f),
            new Placement(EnvironmentLayout.StreetLamp, -28.8f, 0f, -4.5f, 180f, collider: PlacementCollider.Pole, halfX: 0.2f, halfZ: 0.2f),
            new Placement(EnvironmentLayout.StreetLamp, -43.2f, 0f, -3.8f, 180f, collider: PlacementCollider.Pole, halfX: 0.2f, halfZ: 0.2f),
            new Placement(EnvironmentLayout.StreetLamp, -44.0f, 0f, 5.4f, 90f, collider: PlacementCollider.Pole, halfX: 0.2f, halfZ: 0.2f),
            new Placement(EnvironmentLayout.Maple, -43.4f, 0f, 11.6f, 40f, collider: PlacementCollider.Trunk, halfX: 0.4f, halfZ: 0.4f),
            new Placement(EnvironmentLayout.JackOLantern, -26.7f, 0f, 5.7f, 15f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f),
            new Placement(EnvironmentLayout.Pumpkin, -31.9f, 0f, 5.6f, -30f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f),
            new Placement(EnvironmentLayout.JackOLantern, -24.4f, 0f, -5.0f, 170f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f),
            new Placement(EnvironmentLayout.Pumpkin, -35.0f, 0f, -5.1f, 200f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f),
            new Placement(EnvironmentLayout.JackOLantern, -40.3f, 0f, -5.0f, 190f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f),
            new Placement(EnvironmentLayout.Pumpkin, -41.6f, 0f, 4.9f, 60f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f),
            new Placement(EnvironmentLayout.JackOLantern, -40.4f, 0f, 5.2f, -20f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f),
        };

        /// <summary>Fallen maple leaves on the lane and under the bend's maple (decoration: Pip and the walkers pass over them).</summary>
        public static readonly Placement[] Leaves =
        {
            LeavesAt(EnvironmentLayout.LeafScatterA, -24.6f, 0f, -2.4f, 30f),
            LeavesAt(EnvironmentLayout.LeafScatterC, -30.8f, EnvironmentLayout.LeafOnSidewalkY, 3.4f, 80f),
            LeavesAt(EnvironmentLayout.LeafScatterB, -36.1f, 0f, -1.1f, -40f),
            LeavesAt(EnvironmentLayout.LeafScatterA, -42.6f, 0f, 9.6f, 120f),
            LeavesAt(EnvironmentLayout.LeafScatterB, -44.4f, 0f, 13.8f, 15f),
            LeavesAt(EnvironmentLayout.LeafScatterC, -41.2f, 0f, 1.2f, 200f),
        };

        private static Placement LeavesAt(string model, float x, float y, float z, float yaw)
        {
            EnvironmentLayout.Size(model, out float w, out float d);
            EnvironmentLayout.Footprint(w, d, yaw, out float hx, out float hz);
            return new Placement(model, x, y, z, yaw, halfX: hx, halfZ: hz, detail: false);
        }

        private static Placement Hedge(float x, float z, float yaw)
        {
            EnvironmentLayout.Size(EnvironmentLayout.BoundaryHedgeLong, out float w, out float d);
            EnvironmentLayout.Footprint(w, d, yaw, out float hx, out float hz);
            return new Placement(EnvironmentLayout.BoundaryHedgeLong, x, 0f, z, yaw, halfX: hx, halfZ: hz, detail: false);
        }

        private static Placement[] BuildHedges()
        {
            var list = new List<Placement>();
            float l = EnvironmentLayout.HedgeLength;
            // North row behind the Hallorans and beyond the slot; south row from the heart's edge to the west end.
            for (float x = -EnvironmentLayout.BlockHalfX - l * 0.5f; x + l * 0.5f > WestEndX + 0.5f; x -= l)
            {
                bool slot = x - l * 0.5f < SlotEastX - 1f - 1e-3f && x + l * 0.5f > SlotWestX + 1f + 1e-3f;
                if (!slot)
                {
                    list.Add(Hedge(x, EnvironmentLayout.HedgeLineZ, 0f));
                }
            }

            // South row, either side of the side alley's gap (BackyardsLayout: the garden arch stands in it).
            HedgeRun(list, -EnvironmentLayout.BlockHalfX, BackyardsLayout.AlleyGapMaxX, WestSouthHedgeZ);
            HedgeRun(list, BackyardsLayout.AlleyGapMinX, WestEndX, WestSouthHedgeZ);

            // West end: 6 m modules from the south row up; the last one overlaps and steps out so it never z-fights.
            float top = EnvironmentLayout.BlockHalfZ;
            for (float z = WestSouthZ + l * 0.5f; ; z += l)
            {
                if (z + l * 0.5f > top + 1e-3f)
                {
                    list.Add(Hedge(WestHedgeX - LivingStreetLayout.OverlapNudge, top - l * 0.5f, -90f));
                    break;
                }

                list.Add(Hedge(WestHedgeX, z, -90f));
                if (z + l * 0.5f >= top - 1e-3f)
                {
                    break;
                }
            }

            return list.ToArray();
        }

        /// <summary>
        /// A south-row run of 6 m modules (fronts toward the lane) butted from <paramref name="from"/> to <paramref name="to"/>
        /// (either direction): the last one sits flush at <paramref name="to"/> and steps out (south) where it overlaps its
        /// neighbour, so the two never z-fight.
        /// </summary>
        internal static void HedgeRun(List<Placement> list, float from, float to, float z)
        {
            float l = EnvironmentLayout.HedgeLength;
            float dir = Math.Sign(to - from);
            float at = from;
            while (Math.Abs(to - at) > 1e-3f)
            {
                if (Math.Abs(to - at) >= l - 1e-3f)
                {
                    list.Add(Hedge(at + dir * l * 0.5f, z, 180f));
                    at += dir * l;
                }
                else
                {
                    list.Add(Hedge(to - dir * l * 0.5f, z - LivingStreetLayout.OverlapNudge, 180f));
                    at = to;
                }
            }
        }

        private static Placement[] BuildSidewalk()
        {
            float tile = EnvironmentLayout.SidewalkTile;
            var list = new List<Placement>();
            for (float x1 = -EnvironmentLayout.SidewalkHalfX; x1 - tile >= WestEndX + 1f - 1e-3f; x1 -= tile)
            {
                EnvironmentLayout.Footprint(tile, tile, 0f, out float hx, out float hz);
                list.Add(new Placement(EnvironmentLayout.Sidewalk, x1 - tile * 0.5f, EnvironmentLayout.SidewalkLift,
                    EnvironmentLayout.SidewalkZ, EnvironmentLayout.SidewalkYaw, halfX: hx, halfZ: hz, detail: false));
            }

            return list.ToArray();
        }
    }
}
