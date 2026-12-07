using System;
using System.Collections.Generic;
using SpookyStreet.Core.World;

namespace SpookyStreet.Core.LivingStreet
{
    /// <summary>The least move a route hop needs (the moveset of spec §5: everything on the stick plus Jump).</summary>
    public enum HopMove
    {
        /// <summary>A plain tapped jump (1.0 m apex).</summary>
        Tap,

        /// <summary>A held jump (2.1 m apex).</summary>
        Held,

        /// <summary>A held jump that ends in the bat-cape glide (a long gap).</summary>
        Glide,

        /// <summary>Walking along the same top (a fence run).</summary>
        Walk,
    }

    /// <summary>One standable top of the fence-top route, as a world box (x, z) and its height.</summary>
    public readonly struct RouteStand
    {
        public RouteStand(string name, float x0, float x1, float z0, float z1, float top)
        {
            Name = name;
            X0 = Math.Min(x0, x1);
            X1 = Math.Max(x0, x1);
            Z0 = Math.Min(z0, z1);
            Z1 = Math.Max(z0, z1);
            Top = top;
        }

        public string Name { get; }
        public float X0 { get; }
        public float X1 { get; }
        public float Z0 { get; }
        public float Z1 { get; }

        /// <summary>Height Pip's feet stand at on it.</summary>
        public float Top { get; }

        public float CentreX => (X0 + X1) * 0.5f;
        public float CentreZ => (Z0 + Z1) * 0.5f;

        /// <summary>True when (x, z) lies on the top, grown by <paramref name="slack"/>.</summary>
        public bool Contains(float x, float z, float slack = 0f) =>
            x >= X0 - slack && x <= X1 + slack && z >= Z0 - slack && z <= Z1 + slack;

        public override string ToString() => Name;
    }

    /// <summary>One hop of the route: from a point on one stand to a point on the next, with the least move it needs.</summary>
    public readonly struct RouteHop
    {
        public RouteHop(int from, int to, HopMove move, float takeoffX, float takeoffZ, float landX, float landZ)
        {
            From = from;
            To = to;
            Move = move;
            TakeoffX = takeoffX;
            TakeoffZ = takeoffZ;
            LandX = landX;
            LandZ = landZ;
        }

        /// <summary>Index into <see cref="BackyardsLayout.Stands"/> (-1: the ground).</summary>
        public int From { get; }

        public int To { get; }
        public HopMove Move { get; }
        public float TakeoffX { get; }
        public float TakeoffZ { get; }
        public float LandX { get; }
        public float LandZ { get; }
    }

    /// <summary>A straight, axis-aligned fence run (the panels and its collider follow it; gates are gaps in it).</summary>
    public readonly struct FenceLine
    {
        public FenceLine(string name, string model, float ax, float az, float bx, float bz, float top)
        {
            Name = name;
            Model = model;
            AX = ax;
            AZ = az;
            BX = bx;
            BZ = bz;
            Top = top;
        }

        public string Name { get; }

        /// <summary><see cref="BackyardsLayout.YardFence"/> or <see cref="BackyardsLayout.BackFence"/>.</summary>
        public string Model { get; }

        public float AX { get; }
        public float AZ { get; }
        public float BX { get; }
        public float BZ { get; }

        /// <summary>Height of the flat cap (standable).</summary>
        public float Top { get; }

        public float Length => Math.Abs(BX - AX) + Math.Abs(BZ - AZ);

        public bool AlongX => Math.Abs(BZ - AZ) < 1e-4f;

        /// <summary>Unity yaw that turns the panel's local +X along A → B.</summary>
        public float Yaw => (float)(Math.Atan2(-(BZ - AZ), BX - AX) * 180.0 / Math.PI);
    }

    /// <summary>One fence panel instance: its post at (X, Z), running <see cref="Length"/> along local +X turned by <see cref="Yaw"/>.</summary>
    public readonly struct FencePanel
    {
        public FencePanel(string model, float x, float z, float yaw, float length)
        {
            Model = model;
            X = x;
            Z = z;
            Yaw = yaw;
            Length = length;
        }

        public string Model { get; }
        public float X { get; }
        public float Z { get; }
        public float Yaw { get; }

        /// <summary>Metres along the run (the model is <see cref="BackyardsLayout.PanelLength"/> long; the last panel of a run is shorter).</summary>
        public float Length { get; }
    }

    /// <summary>
    /// The side alley and the backyards in plan (docs/living-street.md §2.2 "Side alley", "Backyards" and the rooftop-and-fence
    /// route, §2.3, §6, §8; docs/living-street-backyards.md). A narrow, lantern-lit flagstone alley runs south between the west
    /// lane's two south houses (the saltbox and the cedar house), under paper-lantern festoons hung above the camera band
    /// (D24: nothing in 1.6–2.6 m over the walk), through a garden arch in the south hedge row and on between two garden fences
    /// into the backyards: a strip of fenced yards behind the south row, from behind the cedar house to a garden gate into
    /// the east lane by the Green's corner. Washing lines, a pumpkin patch and a garden shed stand in them; Pip's own backyard,
    /// behind her new house, has a tyre swing on an old tree, a moving-box fort and the moving day's washing (the curtains not
    /// yet hung), and her back door's stoop.
    /// <para>Two ways along: a ground path of stepping stones through the yard gates, lit by garden lanterns (nobody gets
    /// stuck: every yard is walkable and every step up has a lower step beside it), and an optional fence-top route over the
    /// fence caps, the shed roof, the washing-line posts, the box fort and the compost bins, made of plain and held jumps and
    /// glides (no chain jump or wall kick is needed). A fall lands on the yard's lawn: nothing is lost.</para>
    /// <para>The heart is untouched: its south hedge and wall stay as they are, the backyards lie behind them (south of every
    /// case point, outside every case view), and the only ways in are the alley (west) and the garden gate (east). The sky
    /// dome (<see cref="SkyModel"/>) bounds the south: the yards step back from it so the camera behind Pip always stays
    /// inside the sky (the design's x -44…+46, z -36 strip becomes this stepped crescent, deepest behind Pip's house).</para>
    /// Pure data: Core tests prove the alley's clear width and band, the walls, the dome, the route's reach and the case's
    /// distance; the runtime spawns the models and builds the colliders from here.
    /// </summary>
    public static class BackyardsLayout
    {
        // --- Models (tools/blender/env/backyards.py; one shared atlas) ---------------------------------------------

        /// <summary>The backyards' shared atlas (Backyards_BaseColor...).</summary>
        public const string Atlas = "Backyards";

        public const string SideAlley = "SideAlley";
        public const string GardenArch = "GardenArch";
        public const string YardFence = "YardFence";
        public const string BackFence = "BackFence";
        public const string FencePost = "YardFencePost";
        public const string BackFencePost = "BackFencePost";
        public const string YardGate = "YardGate";
        public const string WashingLineA = "WashingLineA";
        public const string WashingLineB = "WashingLineB";
        public const string WashingLinePip = "WashingLinePip";
        public const string GardenShed = "GardenShed";
        public const string WaterButt = "WaterButt";
        public const string PumpkinPatch = "PumpkinPatch";
        public const string CompostBins = "CompostBins";
        public const string BoxFort = "BoxFort";
        public const string SwingTree = "SwingTree";
        public const string PipBackStoop = "PipBackStoop";
        public const string GardenLantern = "GardenLantern";
        public const string GardenStones = "GardenStones";

        /// <summary>The swing's hinged child in <see cref="SwingTree"/> (pivot where the rope meets the limb).</summary>
        public const string SwingPart = "Swing";

        /// <summary>Every model this layout spawns from the backyards' atlas.</summary>
        public static readonly IReadOnlyList<string> Models = new[]
        {
            SideAlley, GardenArch, YardFence, BackFence, FencePost, BackFencePost, YardGate, WashingLineA, WashingLineB, WashingLinePip,
            GardenShed, WaterButt, PumpkinPatch, CompostBins, BoxFort, SwingTree, PipBackStoop, GardenLantern, GardenStones,
        };

        // --- The side alley ------------------------------------------------------------------------------------------

        /// <summary>The alley's centre line (living-street §2.2: "x -30"), between the saltbox (x ≥ -29.6) and the cedar house (x ≤ -33).</summary>
        public const float AlleyX = -31.2f;

        /// <summary>Half its clear width: 2.4 m between the fences and the house walls' dressing (§2.2).</summary>
        public const float AlleyHalfWidth = 1.2f;

        /// <summary>The flagstones start at the lane, in line with the house fronts' landings.</summary>
        public const float AlleyNorthZ = -4.4f;

        /// <summary>The house walls either side: the cedar house's east face and the saltbox's west face.</summary>
        public const float CedarEastX = -33f;

        public const float SaltboxWestX = -29.6f;

        /// <summary>The houses' backs (both are 7.7 m deep, fronts at z -4.75).</summary>
        public const float HouseBackZ = -12.45f;

        /// <summary>The garden arch in the gap of the west lane's south hedge row (its hedge line).</summary>
        public const float ArchZ = WestLaneLayout.WestSouthHedgeZ;

        /// <summary>The gap in the west lane's south hedge row and wall (the arch's posts stand in it).</summary>
        public const float AlleyGapMinX = -32.7f;

        public const float AlleyGapMaxX = -29.7f;

        /// <summary>The alley's two garden fences run from the hedge's back to here, where it opens into the backyards.</summary>
        public const float AlleyFenceNorthZ = -13.9f;

        public const float AlleyMouthZ = -17.9f;

        public const float AlleyFenceWestX = -32.6f;
        public const float AlleyFenceEastX = -29.8f;

        /// <summary>
        /// Paper-lantern festoons across the alley (z of each): strung wall to wall between the houses and pole to pole beyond
        /// them, at <see cref="FestoonY"/>, sagging <see cref="FestoonSag"/>, each lantern hanging <see cref="LanternDrop"/>. Their
        /// lowest point stays above the camera band (D24: 2.6 m).
        /// </summary>
        public static readonly IReadOnlyList<float> Festoons = new[] { -5.5f, -7.7f, -9.9f, -12.0f, -15.6f, -17.6f };

        public const float FestoonY = 3.35f;
        public const float FestoonSag = 0.28f;
        public const float LanternDrop = 0.24f;

        /// <summary>The lowest point of anything hung over the alley (festoon lanterns and the arch's beam and lantern).</summary>
        public const float LowestOverhead = FestoonY - FestoonSag - LanternDrop;

        /// <summary>The camera band of D24 that stays clear over the walk (art bible §5).</summary>
        public const float CameraBandLow = 1.6f;

        public const float CameraBandHigh = 2.6f;

        /// <summary>The garden arch's beam (and the lantern under it) over the walk.</summary>
        public const float ArchBeamY = 3.0f;

        /// <summary>The lantern poles beyond the houses stand outside the alley's fences (x of each), carrying the last festoons.</summary>
        public const float PoleWestX = -32.95f;

        public const float PoleEastX = -29.45f;

        /// <summary>
        /// Raised planter boxes along both house walls, between the walk and the walls (low pumpkins, felt flowers and little
        /// lanterns in them): x from, x to (they keep the walk exactly 2.4 m wide).
        /// </summary>
        public static readonly IReadOnlyList<(float X0, float X1)> Planters = new[]
        {
            (CedarEastX + 0.05f, AlleyX - AlleyHalfWidth),
            (AlleyX + AlleyHalfWidth, SaltboxWestX - 0.05f),
        };

        public const float PlanterNorthZ = -5.0f;
        public const float PlanterSouthZ = -12.2f;
        public const float PlanterTop = 0.45f;

        /// <summary>Everything in the planters stays lower than this (the dressing never looks like a step or a ledge).</summary>
        public const float AlleyDressingTop = 0.75f;

        /// <summary>True on the alley's clear walk (between the lane and its mouth into the backyards).</summary>
        public static bool InAlley(float x, float z) =>
            Math.Abs(x - AlleyX) <= AlleyHalfWidth && z <= AlleyNorthZ && z >= AlleyMouthZ;

        // --- The backyards' outline -------------------------------------------------------------------------------

        /// <summary>The backyards run from the cedar house's back garden to the east garden by the gate.</summary>
        public const float WestX = -34f;

        public const float EastX = 39.5f;

        /// <summary>The north edge: the lanes' south walls (z -15) and, behind the heart, its south wall (z -19).</summary>
        public const float LaneNorthZ = -15f;

        public const float HeartNorthZ = -19f;

        /// <summary>The heart's corner walls stand at |x| 22..23: north of z -19 the lanes' yards stop at |x| 23.</summary>
        public const float CornerX = 23f;

        /// <summary>
        /// The back edge steps with x so every walkable spot keeps the camera's boom inside the sky dome: (x from, x to, z).
        /// Deepest behind Pip's house (z -37), shallowest by the east gate (z -18).
        /// </summary>
        public static readonly IReadOnlyList<(float X0, float X1, float Z)> Backs = new[]
        {
            (WestX, -30f, -24.5f),
            (-30f, -22.5f, -28f),
            (-22.5f, -12f, -33.5f),
            (-12f, 12f, -37f),
            (12f, 22.5f, -33.5f),
            (22.5f, 30f, -28f),
            (30f, 34f, -24.5f),
            (34f, EastX, -18f),
        };

        /// <summary>The garden gate from the east backyards into the east lane, by the Green's corner (a gap in its hedge and wall).</summary>
        public const float GateMinX = 36.6f;

        public const float GateMaxX = 39.4f;

        public const float GateX = (GateMinX + GateMaxX) * 0.5f;

        /// <summary>The backyards' north edge at x (the wall face Pip stops at).</summary>
        public static float NorthAt(float x) => Math.Abs(x) <= CornerX ? HeartNorthZ : LaneNorthZ;

        /// <summary>The backyards' back edge at x (the wall face; -inf outside the x range).</summary>
        public static float BackAt(float x)
        {
            foreach (var (x0, x1, z) in Backs)
            {
                if (x >= x0 && x < x1)
                {
                    return z;
                }
            }

            return Math.Abs(x - EastX) < 1e-4f ? Backs[Backs.Count - 1].Z : float.PositiveInfinity;
        }

        /// <summary>
        /// True when (x, z) lies in the backyards (or in the alley's or the gate's opening through the south walls), at least
        /// <paramref name="margin"/> from every wall face.
        /// </summary>
        public static bool Inside(float x, float z, float margin)
        {
            const float throughLow = -16.6f;
            const float throughHigh = -12.5f;
            if (z > throughLow && z < throughHigh)
            {
                if ((x > AlleyGapMinX + margin && x < AlleyGapMaxX - margin) || (x > GateMinX + margin && x < GateMaxX - margin))
                {
                    return true;
                }
            }

            // Case 01 "Lantern": the side passage from the heart's side gate down into the east yard.
            if (EnvironmentLayout.InSidePassageOpening(x, z, margin))
            {
                return true;
            }

            if (x <= WestX + margin || x >= EastX - margin)
            {
                return false;
            }

            float north = Math.Min(NorthAt(x - margin), NorthAt(x + margin));
            float back = Math.Max(BackAt(x - margin), BackAt(x + margin));
            return z < north - margin && z > back + margin;
        }

        /// <summary>
        /// The backyards' invisible walls (CollisionRules.BoundaryWalls adds them): the back edge's steps, the west end behind
        /// the cedar house's garden and the east end by the gate. The north edge is the lanes' and the heart's own south walls
        /// (the lanes' split at the alley and the gate).
        /// </summary>
        public static ColliderPart[] Walls(float bottom, float top, float thickness)
        {
            var list = new List<ColliderPart>();
            for (int i = 0; i < Backs.Count; i++)
            {
                var (x0, x1, z) = Backs[i];
                float a = i == 0 ? x0 - thickness : x0;
                float b = i == Backs.Count - 1 ? x1 + thickness : x1;
                list.Add(ColliderPart.Span("Wall_YardsBack" + i, a, bottom, z - thickness, b, top, z));
                if (i > 0)
                {
                    // The step between two bands stands on the shallower band's side, from the deeper back to the shallower.
                    float prev = Backs[i - 1].Z;
                    float deep = Math.Min(prev, z);
                    float shallow = Math.Max(prev, z);
                    float sx0 = prev > z ? x0 - thickness : x0;
                    list.Add(ColliderPart.Span("Wall_YardsStep" + i, sx0, bottom, deep - thickness, sx0 + thickness, top, shallow));
                }
            }

            float lane = LaneNorthZ;
            list.Add(ColliderPart.Span("Wall_YardsWest", WestX - thickness, bottom, Backs[0].Z - thickness, WestX, top, lane));
            list.Add(ColliderPart.Span("Wall_YardsEast", EastX, bottom, Backs[Backs.Count - 1].Z - thickness, EastX + thickness, top, lane));
            return list.ToArray();
        }

        /// <summary>Ground under the backyards south of the lawn ring (top at y = 0, the SafeGround layer; footsteps: grass).</summary>
        public static readonly ColliderPart Ground = ColliderPart.Span("GroundRing_Backyards", WestX - 2f, -0.5f, -40f, EastX + 1.5f, 0f,
            EnvironmentLayout.LawnMinZ);

        /// <summary>The alley's flagstones (a thin stone slab over the lane's ground, so footsteps sound on stone).</summary>
        public static readonly ColliderPart AlleyPaving = ColliderPart.Span("AlleyPaving", AlleyX - AlleyHalfWidth, -0.1f, AlleyMouthZ,
            AlleyX + AlleyHalfWidth, 0.02f, AlleyNorthZ);

        // --- Fences ---------------------------------------------------------------------------------------------------

        /// <summary>Yard fences: boards under a flat cap rail (standable, wide enough to walk), and the tall boundary fence.</summary>
        public const float FenceTop = 1.2f;

        public const float BackFenceTop = 2.0f;

        /// <summary>The caps' width (the colliders' depth): Pip stands on them anywhere within about 0.35 m of the line.</summary>
        public const float CapWidth = 0.3f;

        /// <summary>Every fence model's panel length (the last panel of a run is scaled to fit).</summary>
        public const float PanelLength = 2f;

        /// <summary>Each fence runs this far inside the wall face it follows (half its cap).</summary>
        public const float Inset = 0.15f;

        /// <summary>A gate's opening in its fence (the ground path goes through it).</summary>
        public const float GateWidth = 1.5f;

        /// <summary>Yard gates: (fence name, the opening's centre along the fence).</summary>
        public static readonly IReadOnlyList<(string Fence, float At)> Gates = new[]
        {
            ("Divider_West", -26.2f),
            ("Divider_PipWest", -33.0f),
            ("Divider_PipEast", -34.2f),
            ("Divider_East", -25.8f),
        };

        public static readonly IReadOnlyList<FenceLine> Fences = BuildFences();

        /// <summary>Panels and end posts of every fence (gaps left at the gates).</summary>
        public static readonly IReadOnlyList<FencePanel> Panels = BuildPanels();

        /// <summary>The fence runs as they stand, split at their gates (the colliders and the route follow these).</summary>
        public static readonly IReadOnlyList<FenceLine> Runs = BuildRuns();

        private static FenceLine Fence(string name, float ax, float az, float bx, float bz) =>
            new FenceLine(name, YardFence, ax, az, bx, bz, FenceTop);

        private static FenceLine Back(string name, float ax, float az, float bx, float bz) =>
            new FenceLine(name, BackFence, ax, az, bx, bz, BackFenceTop);

        private static FenceLine[] BuildFences()
        {
            float n = LaneNorthZ - Inset;
            float h = HeartNorthZ - Inset;
            float pipBack = PipHouseArt.BackZ;
            var list = new List<FenceLine>
            {
                // The alley's two garden fences (from the hedge's back to the alley's mouth).
                Fence("Alley_West", AlleyFenceWestX, AlleyFenceNorthZ, AlleyFenceWestX, AlleyMouthZ),
                Fence("Alley_East", AlleyFenceEastX, AlleyFenceNorthZ, AlleyFenceEastX, AlleyMouthZ),
                // The north property line: behind the west lane's houses, round the heart's corner, behind the heart's hedge
                // (the shed stands in it, Pip's house closes the middle), round the east corner and behind the Abbotts' house.
                Fence("North_CedarGarden", AlleyFenceWestX - Inset, n, WestX + Inset, n),
                Fence("North_SaltboxGarden", AlleyFenceEastX + Inset, n, -CornerX - Inset, n),
                Fence("Corner_West", -CornerX - Inset, n, -CornerX - Inset, h),
                Fence("North_PatchWest", -CornerX - Inset, h, ShedRoofX0 - 0.6f, h),
                Fence("North_PatchEast", ShedRoofX1 + 0.15f, h, -PipYardHalfX - 0.1f, h),
                // The east yard's line starts east of the side passage (case 01 "Lantern"), which comes down beside the house.
                Fence("North_EastYard", EnvironmentLayout.SidePassageMaxX, h, CornerX + Inset, h),
                Fence("Corner_East", CornerX + Inset, h, CornerX + Inset, n),
                Fence("North_Abbotts", CornerX + Inset, n, GateMinX - 0.1f, n),
                // The yards' dividers, each with a gate on the ground path; Pip's two start at her house's back corners.
                Fence("Divider_West", -22.5f + Inset, h - Inset, -22.5f + Inset, -28f + Inset),
                Fence("Divider_PipWest", -PipYardHalfX, pipBack, -PipYardHalfX, -37f + 2f * Inset),
                Fence("Divider_PipEast", PipYardHalfX, pipBack, PipYardHalfX, -37f + 2f * Inset),
                Fence("Divider_East", 22.5f - Inset, h - Inset, 22.5f - Inset, -28f + Inset),
            };

            // The tall boundary fence along the west end and every step of the back edge, to the east end.
            var pts = new List<(float X, float Z)> { (WestX + Inset, LaneNorthZ - Inset) };
            for (int i = 0; i < Backs.Count; i++)
            {
                var (x0, x1, z) = Backs[i];
                float zi = z + Inset;
                float xa = i == 0 ? WestX + Inset : StepX(i);
                float xb = i == Backs.Count - 1 ? EastX - Inset : StepX(i + 1);
                pts.Add((xa, zi));
                pts.Add((xb, zi));
            }

            pts.Add((EastX - Inset, LaneNorthZ));
            for (int i = 1; i < pts.Count; i++)
            {
                var a = pts[i - 1];
                var b = pts[i];
                if (Math.Abs(a.X - b.X) + Math.Abs(a.Z - b.Z) > 1e-3f)
                {
                    list.Add(Back("Back" + i, a.X, a.Z, b.X, b.Z));
                }
            }

            return list.ToArray();
        }

        /// <summary>Pip's yard: between the fences that run south from her house's back corners (|x|).</summary>
        public const float PipYardHalfX = 5.2f;

        /// <summary>The x of the back fence's step between band i-1 and band i (inset into the deeper band).</summary>
        private static float StepX(int i)
        {
            float x = Backs[i].X0;
            return Backs[i - 1].Z > Backs[i].Z ? x + Inset : x - Inset;
        }

        private static FenceLine[] BuildRuns()
        {
            var runs = new List<FenceLine>();
            foreach (var f in Fences)
            {
                float lo = f.AlongX ? Math.Min(f.AX, f.BX) : Math.Min(f.AZ, f.BZ);
                float hi = f.AlongX ? Math.Max(f.AX, f.BX) : Math.Max(f.AZ, f.BZ);
                var cuts = new List<(float, float)>();
                foreach (var (fence, at) in Gates)
                {
                    if (fence == f.Name)
                    {
                        cuts.Add((at - GateWidth * 0.5f, at + GateWidth * 0.5f));
                    }
                }

                cuts.Sort();
                float start = lo;
                int k = 0;
                foreach (var (c0, c1) in cuts)
                {
                    runs.Add(Piece(f, start, c0, k++));
                    start = c1;
                }

                runs.Add(Piece(f, start, hi, k));
            }

            return runs.ToArray();
        }

        private static FenceLine Piece(FenceLine f, float lo, float hi, int k)
        {
            // Pieces keep the fence's own direction (its end post is where it meets the next run).
            string name = k == 0 ? f.Name : f.Name + "_" + k;
            bool down = f.AlongX ? f.BX < f.AX : f.BZ < f.AZ;
            float a = down ? hi : lo;
            float b = down ? lo : hi;
            return f.AlongX
                ? new FenceLine(name, f.Model, a, f.AZ, b, f.BZ, f.Top)
                : new FenceLine(name, f.Model, f.AX, a, f.BX, b, f.Top);
        }

        private static FencePanel[] BuildPanels()
        {
            var list = new List<FencePanel>();
            var runs = BuildRuns();
            foreach (var f in runs)
            {
                float len = f.Length;
                float dx = f.AlongX ? Math.Sign(f.BX - f.AX) : 0f;
                float dz = f.AlongX ? 0f : Math.Sign(f.BZ - f.AZ);
                float yaw = f.Yaw;
                float done = 0f;
                while (done < len - 0.05f)
                {
                    float piece = Math.Min(PanelLength, len - done);
                    list.Add(new FencePanel(f.Model, f.AX + dx * done, f.AZ + dz * done, yaw, piece));
                    done += piece;
                }

                // The run's end post, unless another run starts there (its own first post stands in that spot).
                bool shared = false;
                foreach (var g in runs)
                {
                    shared |= Math.Abs(g.AX - f.BX) < 0.05f && Math.Abs(g.AZ - f.BZ) < 0.05f;
                }

                if (!shared)
                {
                    list.Add(new FencePanel(f.Model == BackFence ? BackFencePost : FencePost, f.BX, f.BZ, yaw, 0f));
                }
            }

            return list.ToArray();
        }

        // --- The garden shed, the washing lines, the box fort, the compost bins, the swing, the stoop ----------------

        /// <summary>The shed against the north line behind the pumpkin patch: body, and its pent roof (high at the back).</summary>
        public const float ShedX = -9.65f;

        public const float ShedZ = -20.65f;
        public const float ShedHalfX = 1.35f;
        public const float ShedHalfZ = 1.25f;
        public const float ShedWallTop = 2.2f;
        public const float ShedRoofX0 = -11.15f;
        public const float ShedRoofX1 = -8.15f;
        public const float ShedRoofNorthZ = -19.25f;
        public const float ShedRoofSouthZ = -22.05f;
        public const float ShedRoofNorthY = 2.55f;
        public const float ShedRoofSouthY = 2.25f;

        /// <summary>The roof's height over z (a plane falling from the back to the door's side).</summary>
        public static float ShedRoofY(float z) =>
            ShedRoofSouthY + (ShedRoofNorthY - ShedRoofSouthY) * (z - ShedRoofSouthZ) / (ShedRoofNorthZ - ShedRoofSouthZ);

        /// <summary>Washing-line posts: a stout post with a crossarm and a flat top board Pip can stand on.</summary>
        public const float PostTop = 2.2f;

        public const float PostCapHalf = 0.25f;

        /// <summary>Half the span between a line's two posts.</summary>
        public const float LineHalfSpan = 2.2f;

        /// <summary>The lines hang from the crossarms at this height and sag to about 0.25 m below it.</summary>
        public const float LineY = 2.05f;

        /// <summary>The four washing lines: model, centre, yaw (0: along x, 90: along z).</summary>
        public static readonly IReadOnlyList<(string Model, float X, float Z, float Yaw)> WashingLines = new[]
        {
            (WashingLineA, -26.2f, -19.95f, 0f),
            (WashingLineB, -7.4f, -26.7f, 90f),
            (WashingLinePip, 1.3f, -27.9f, 0f),
            (WashingLineA, 11.5f, -24.8f, 90f),
        };

        /// <summary>The two posts of washing line <paramref name="i"/> (first the one at local -X).</summary>
        public static void LinePosts(int i, out float ax, out float az, out float bx, out float bz)
        {
            var (_, x, z, yaw) = WashingLines[i];
            bool alongX = Math.Abs(yaw) < 1f;
            // Unity yaw 90 turns local +X to world -Z.
            ax = alongX ? x - LineHalfSpan : x;
            az = alongX ? z : z + LineHalfSpan;
            bx = alongX ? x + LineHalfSpan : x;
            bz = alongX ? z : z - LineHalfSpan;
        }

        /// <summary>The moving-box fort in Pip's yard (top at <see cref="FortTop"/>) and its low step box on the south.</summary>
        public const float FortX = -3.1f;

        public const float FortZ = -29.6f;
        public const float FortHalfX = 0.75f;
        public const float FortHalfZ = 0.65f;
        public const float FortTop = 1.15f;
        public const float FortStepTop = 0.5f;

        /// <summary>Two compost bins in the east yard (the lids are standable) and a sack step in front.</summary>
        public const float BinsX = 8.875f;

        public const float BinsZ = -27.7f;
        public const float BinTop = 1.0f;
        public const float BinHalf = 0.5f;
        public const float BinGap = 0.1f;

        /// <summary>The old tree in Pip's yard: its trunk, the limb reaching west and the tyre hanging from it.</summary>
        public const float TreeX = 3.4f;

        public const float TreeZ = -33.2f;

        /// <summary>The rope's top on the limb, relative to the trunk (the swing's pivot), and the rope's length to the tyre's centre.</summary>
        public const float SwingPivotOffsetX = -2.3f;

        public const float SwingPivotY = 3.0f;
        public const float RopeLength = 2.25f;
        public const float TyreRadius = 0.4f;

        public static float TyreX => TreeX + SwingPivotOffsetX;

        public static float TyreZ => TreeZ;

        public static float TyreY => SwingPivotY - RopeLength;

        /// <summary>Pip's back door on her house's back wall, and the stoop's landing (at the house floor) and two steps down.</summary>
        public const float StoopX = -2.4f;

        public const float StoopHalfWidth = 0.7f;
        public const float StoopLandingDepth = 0.9f;
        public const float StoopTread = 0.3f;

        /// <summary>The water butts: one by the shed (a step to its roof), one in the cedar house's garden by the alley.</summary>
        public static readonly IReadOnlyList<(float X, float Z)> Butts = new[] { (-7.75f, -22.55f), (-33.25f, -16.2f) };

        public const float ButtTop = 0.95f;
        public const float ButtHalf = 0.33f;

        /// <summary>The crate at the alley's mouth: the first step up to the alley's east fence.</summary>
        public const float CrateX = -29.15f;

        public const float CrateZ = -18.5f;
        public const float CrateTop = 0.6f;

        /// <summary>The pumpkin patch: the bed, three rows of pumpkins on their vines (low, hop-over rows), a wheelbarrow.</summary>
        public const float PatchX = -16.25f;

        public const float PatchZ = -26.5f;
        public const float PatchHalfX = 3.75f;
        public const float PatchHalfZ = 3.6f;
        public static readonly IReadOnlyList<float> PatchRows = new[] { -24.3f, -26.5f, -28.7f };
        public const float RowHalfZ = 0.42f;
        public const float RowTop = 0.35f;

        /// <summary>Garden lanterns along the ground path (a paper lantern on a short post: the way is lit).</summary>
        public static readonly IReadOnlyList<(float X, float Z)> Lanterns = new[]
        {
            (-29.9f, -21.2f), (-25.6f, -27.0f), (-20.4f, -27.2f), (-17.2f, -32.5f), (-10.6f, -33.3f), (-3.6f, -36.0f),
            (2.0f, -36.3f), (8.6f, -33.7f), (14.6f, -30.9f), (20.0f, -28.4f), (25.4f, -21.9f), (30.0f, -21.9f), (34.6f, -17.3f),
        };

        public const float LanternPostTop = 1.15f;

        // --- The ground path ------------------------------------------------------------------------------------------

        /// <summary>
        /// The safe ground path from the west lane through the alley, the yards' gates and the east garden to the east lane:
        /// stepping stones on the lawn, at least <see cref="PathClear"/> clear of every solid thing either side.
        /// </summary>
        public static readonly IReadOnlyList<(float X, float Z)> GroundPath = new[]
        {
            (AlleyX, -1.6f), (AlleyX, -6.0f), (AlleyX, -13.5f), (AlleyX, -18.6f), (-30.6f, -22.0f), (-27.2f, -25.4f), (-24.0f, -26.2f),
            (-22.35f, -26.2f), (-21.4f, -26.2f), (-20.4f, -30.9f), (-14.0f, -31.6f), (-8.4f, -32.4f), (-6.2f, -33.0f), (-PipYardHalfX, -33.0f),
            (-4.2f, -33.0f), (-2.0f, -35.0f), (3.0f, -35.4f), (4.2f, -34.2f), (PipYardHalfX, -34.2f), (6.2f, -34.2f), (9.0f, -32.4f), (15.5f, -29.6f),
            (20.6f, -27.0f), (21.4f, -25.8f), (22.35f, -25.8f), (23.3f, -25.8f), (26.0f, -23.0f), (30.6f, -20.6f),
            (32.6f, -16.4f), (GateX, -16.4f), (GateX, -13.5f), (GateX, -10.5f),
        };

        /// <summary>Half the ground path's clear width (Pip is 0.56 m wide: the walk never needs precision).</summary>
        public const float PathClear = 0.6f;

        /// <summary>Stepping stones along the path (decoration), every this many metres.</summary>
        public const float StoneSpacing = 1.25f;

        // --- The fence-top route ---------------------------------------------------------------------------------------

        public static readonly IReadOnlyList<RouteStand> Stands = BuildStands();

        /// <summary>
        /// The fence-top route from the alley's mouth toward the east gate: crate, the alley's east fence, the first washing
        /// line, the north fence behind the heart, the shed roof, the second line, the box fort, the moving day's line, the
        /// fence into the east yard, the compost bins, the last line and the north fences on to the gate.
        /// </summary>
        public static readonly IReadOnlyList<RouteHop> Hops = BuildHops();

        /// <summary>The height Pip stands at on <paramref name="stand"/> at z (the shed's roof slopes; every other top is level).</summary>
        public static float StandTop(RouteStand stand, float z) => stand.Name == "ShedRoof" ? ShedRoofY(z) : stand.Top;

        /// <summary>A hop that starts on the yard's lawn.</summary>
        public const int FromGround = -1;

        private static RouteStand Cap(string name, FenceLine f, float from, float to)
        {
            float half = CapWidth * 0.5f;
            return f.AlongX
                ? new RouteStand(name, from, to, f.AZ - half, f.AZ + half, f.Top)
                : new RouteStand(name, f.AX - half, f.AX + half, from, to, f.Top);
        }

        private static FenceLine Run(string name)
        {
            foreach (var f in Runs)
            {
                if (f.Name == name)
                {
                    return f;
                }
            }

            throw new ArgumentException(name);
        }

        private static RouteStand Post(string name, int line, bool second)
        {
            LinePosts(line, out float ax, out float az, out float bx, out float bz);
            float x = second ? bx : ax;
            float z = second ? bz : az;
            return new RouteStand(name, x - PostCapHalf, x + PostCapHalf, z - PostCapHalf, z + PostCapHalf, PostTop);
        }

        private static RouteStand[] BuildStands()
        {
            var alley = Run("Alley_East");
            var patch = Run("North_PatchWest");
            var pipEast = Run("Divider_PipEast_1");
            var east = Run("North_EastYard");
            var corner = Run("Corner_East");
            var abbotts = Run("North_Abbotts");
            return new[]
            {
                new RouteStand("Crate", CrateX - 0.3f, CrateX + 0.3f, CrateZ - 0.3f, CrateZ + 0.3f, CrateTop), // 0
                Cap("AlleyFence", alley, AlleyMouthZ, AlleyFenceNorthZ), // 1
                Post("LineOnePostWest", 0, false), // 2
                Post("LineOnePostEast", 0, true), // 3
                Cap("NorthFencePatch", patch, Math.Min(patch.AX, patch.BX), Math.Max(patch.AX, patch.BX)), // 4
                new RouteStand("ShedRoof", ShedRoofX0, ShedRoofX1, ShedRoofSouthZ, ShedRoofNorthZ, ShedRoofSouthY), // 5
                Post("LineTwoPostNorth", 1, false), // 6
                Post("LineTwoPostSouth", 1, true), // 7
                new RouteStand("BoxFort", FortX - FortHalfX, FortX + FortHalfX, FortZ - FortHalfZ, FortZ + FortHalfZ, FortTop), // 8
                Post("PipLinePostWest", 2, false), // 9
                Post("PipLinePostEast", 2, true), // 10
                Cap("PipEastFence", pipEast, Math.Min(pipEast.AZ, pipEast.BZ), Math.Max(pipEast.AZ, pipEast.BZ)), // 11
                new RouteStand("CompostBinWest", BinsX - BinGap * 0.5f - 2f * BinHalf, BinsX - BinGap * 0.5f, BinsZ - BinHalf, BinsZ + BinHalf, BinTop), // 12
                new RouteStand("CompostBinEast", BinsX + BinGap * 0.5f, BinsX + BinGap * 0.5f + 2f * BinHalf, BinsZ - BinHalf, BinsZ + BinHalf, BinTop), // 13
                Post("LineFourPostSouth", 3, true), // 14
                Post("LineFourPostNorth", 3, false), // 15
                Cap("NorthFenceEast", east, Math.Min(east.AX, east.BX), Math.Max(east.AX, east.BX)), // 16
                Cap("CornerFenceEast", corner, Math.Min(corner.AZ, corner.BZ), Math.Max(corner.AZ, corner.BZ)), // 17
                Cap("NorthFenceAbbotts", abbotts, Math.Min(abbotts.AX, abbotts.BX), Math.Max(abbotts.AX, abbotts.BX)), // 18
            };
        }

        private static RouteHop[] BuildHops()
        {
            float h = HeartNorthZ - Inset;
            LinePosts(0, out float l1ax, out float l1az, out float l1bx, out float l1bz);
            LinePosts(1, out float l2ax, out float l2az, out float l2bx, out float l2bz);
            LinePosts(2, out float l3ax, out float l3az, out float l3bx, out float l3bz);
            LinePosts(3, out float l4ax, out float l4az, out float l4bx, out float l4bz);
            float pipEastX = PipYardHalfX;
            float n = LaneNorthZ - Inset;
            float cx = CornerX + Inset;
            float patchEnd = ShedRoofX0 - 0.6f;
            return new[]
            {
                new RouteHop(FromGround, 0, HopMove.Tap, CrateX + 0.6f, CrateZ - 0.9f, CrateX, CrateZ),
                new RouteHop(0, 1, HopMove.Tap, CrateX, CrateZ, AlleyFenceEastX, AlleyMouthZ + 0.35f),
                new RouteHop(1, 2, HopMove.Held, AlleyFenceEastX, AlleyMouthZ + 0.1f, l1ax, l1az),
                new RouteHop(2, 3, HopMove.Glide, l1ax, l1az, l1bx, l1bz),
                new RouteHop(3, 4, HopMove.Tap, l1bx, l1bz, -CornerX + 0.3f, h),
                new RouteHop(4, 4, HopMove.Walk, -CornerX + 0.3f, h, patchEnd - 0.25f, h),
                new RouteHop(4, 5, HopMove.Held, patchEnd - 0.1f, h, ShedX - 0.5f, -20.2f),
                new RouteHop(5, 6, HopMove.Glide, ShedRoofX1 - 0.35f, ShedRoofSouthZ + 0.35f, l2ax, l2az),
                new RouteHop(6, 7, HopMove.Glide, l2ax, l2az, l2bx, l2bz),
                new RouteHop(7, 8, HopMove.Glide, l2bx, l2bz, FortX, FortZ + 0.15f),
                new RouteHop(8, 9, HopMove.Held, FortX + FortHalfX - 0.2f, FortZ + FortHalfZ - 0.2f, l3ax, l3az),
                new RouteHop(9, 10, HopMove.Glide, l3ax, l3az, l3bx, l3bz),
                new RouteHop(10, 11, HopMove.Tap, l3bx, l3bz, pipEastX, l3bz),
                new RouteHop(11, 12, HopMove.Held, pipEastX, BinsZ, BinsX - BinGap * 0.5f - BinHalf, BinsZ),
                new RouteHop(12, 13, HopMove.Walk, BinsX - BinGap * 0.5f - BinHalf, BinsZ, BinsX + BinGap * 0.5f + BinHalf, BinsZ),
                new RouteHop(13, 14, HopMove.Held, BinsX + BinGap * 0.5f + BinHalf, BinsZ, l4bx, l4bz),
                new RouteHop(14, 15, HopMove.Glide, l4bx, l4bz, l4ax, l4az),
                new RouteHop(15, 16, HopMove.Glide, l4ax, l4az, l4ax, h),
                new RouteHop(16, 17, HopMove.Walk, l4ax, h, cx, h + 0.2f),
                new RouteHop(17, 18, HopMove.Walk, cx, h + 0.2f, cx + 0.1f, n),
                new RouteHop(18, 18, HopMove.Walk, cx + 0.1f, n, GateMinX - 0.5f, n),
            };
        }

        // --- Placements ---------------------------------------------------------------------------------------------

        /// <summary>
        /// Every model of the alley and the backyards (fences apart: <see cref="Panels"/>), their colliders built from
        /// <see cref="Colliders"/> (or, for the street's reused props, their own recipes).
        /// </summary>
        public static readonly Placement[] Placements = BuildPlacements();

        private static Placement[] BuildPlacements()
        {
            var list = new List<Placement>
            {
                new Placement(SideAlley, AlleyX, 0f, 0f, 0f, halfX: 2f, halfZ: 7f, detail: false),
                new Placement(GardenArch, AlleyX, 0f, ArchZ, 0f, halfX: 1.6f, halfZ: 0.3f),
                new Placement(GardenArch, GateX, 0f, ArchZ, 0f, halfX: 1.6f, halfZ: 0.3f),
                new Placement(GardenShed, ShedX, 0f, ShedZ, 0f, halfX: ShedHalfX + 0.2f, halfZ: ShedHalfZ + 0.2f),
                new Placement(PumpkinPatch, PatchX, 0f, PatchZ, 0f, halfX: PatchHalfX + 1.1f, halfZ: PatchHalfZ),
                new Placement(CompostBins, BinsX, 0f, BinsZ, 0f, halfX: 1.1f, halfZ: 0.9f),
                new Placement(BoxFort, FortX, 0f, FortZ, 0f, halfX: FortHalfX, halfZ: FortHalfZ + 0.6f),
                new Placement(SwingTree, TreeX, 0f, TreeZ, 0f, halfX: 2.8f, halfZ: 0.6f),
                new Placement(PipBackStoop, StoopX, 0f, PipHouseArt.BackZ, 0f, halfX: 1.2f, halfZ: 1.0f),
                new Placement(EnvironmentLayout.Crate, CrateX, 0f, CrateZ, 15f, collider: PlacementCollider.Bounds, halfX: 0.4f, halfZ: 0.4f),
            };
            foreach (var (model, x, z, yaw) in WashingLines)
            {
                bool alongX = Math.Abs(yaw) < 1f;
                list.Add(new Placement(model, x, 0f, z, yaw, halfX: alongX ? LineHalfSpan + 0.3f : 0.4f, halfZ: alongX ? 0.4f : LineHalfSpan + 0.3f));
            }

            foreach (var (x, z) in Butts)
            {
                list.Add(new Placement(WaterButt, x, 0f, z, 0f, halfX: ButtHalf, halfZ: ButtHalf));
            }

            foreach (var (x, z) in Lanterns)
            {
                list.Add(new Placement(GardenLantern, x, 0f, z, 0f, halfX: 0.15f, halfZ: 0.15f));
            }

            foreach (var gate in Gates)
            {
                var f = FindFence(gate.Fence);
                float x = f.AlongX ? gate.At : f.AX;
                float z = f.AlongX ? f.AZ : gate.At;
                list.Add(new Placement(YardGate, x, 0f, z, f.AlongX ? 0f : 90f, halfX: f.AlongX ? 0.8f : 0.3f, halfZ: f.AlongX ? 0.3f : 0.8f));
            }

            // Street props reused for the dressing (their own recipes collide): jack-o'-lanterns by the gates, pumpkins
            // by the shed and the fort, leaves under the tree and along the fences.
            list.Add(new Placement(EnvironmentLayout.JackOLantern, 36.6f, 0f, -17.45f, 150f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, 38.8f, 0f, -17.45f, 10f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(new Placement(EnvironmentLayout.JackOLantern, -23.3f, 0f, -24.9f, 120f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, -6.7f, 0f, -23.3f, 40f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, -12.7f, 0f, -21.0f, -30f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(new Placement(EnvironmentLayout.JackOLantern, 6.9f, 0f, -36.0f, 210f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, 17.6f, 0f, -32.4f, 70f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(new Placement(EnvironmentLayout.JackOLantern, 26.6f, 0f, -26.6f, 180f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, 27.4f, 0f, -26.9f, -20f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(new Placement(EnvironmentLayout.Crate, 31.6f, 0f, -23.4f, -10f, collider: PlacementCollider.Bounds, halfX: 0.4f, halfZ: 0.4f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, 31.7f, CrateTop, -23.4f, 25f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, 14.0f, 0f, -32.8f, 30f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(new Placement(EnvironmentLayout.JackOLantern, 24.6f, 0f, -27.2f, 170f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f));
            list.Add(new Placement(EnvironmentLayout.JackOLantern, -15.5f, 0f, -32.75f, 160f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, -11.0f, 0f, -36.3f, 0f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, 4.4f, 0f, -36.2f, 50f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(Leaves(EnvironmentLayout.LeafScatterB, -31.0f, -23.0f, 70f));
            list.Add(Leaves(EnvironmentLayout.LeafScatterA, 1.8f, -32.3f, 40f));
            list.Add(Leaves(EnvironmentLayout.LeafScatterB, 4.2f, -34.6f, -30f));
            list.Add(Leaves(EnvironmentLayout.LeafScatterC, -18.5f, -21.0f, 90f));
            list.Add(Leaves(EnvironmentLayout.LeafScatterA, 18.0f, -22.4f, 200f));
            list.Add(Leaves(EnvironmentLayout.LeafScatterB, -27.0f, -16.6f, 10f));
            list.Add(Leaves(EnvironmentLayout.LeafScatterC, 29.0f, -17.0f, -60f));
            return list.ToArray();
        }

        private static Placement Leaves(string model, float x, float z, float yaw)
        {
            EnvironmentLayout.Size(model, out float w, out float d);
            EnvironmentLayout.Footprint(w, d, yaw, out float hx, out float hz);
            return new Placement(model, x, 0f, z, yaw, halfX: hx, halfZ: hz);
        }

        private static FenceLine FindFence(string name)
        {
            foreach (var f in Fences)
            {
                if (f.Name == name)
                {
                    return f;
                }
            }

            throw new ArgumentException(name);
        }

        /// <summary>Stepping stones along the ground path (decoration; Pip walks over them).</summary>
        public static readonly Placement[] Stones = BuildStones();

        private static Placement[] BuildStones()
        {
            var list = new List<Placement>();
            float carry = StoneSpacing * 0.5f;
            int k = 0;
            for (int i = 3; i < GroundPath.Count - 2; i++) // from the alley's mouth to the east garden (the alley has flagstones)
            {
                var (ax, az) = GroundPath[i];
                var (bx, bz) = GroundPath[i + 1];
                float len = (float)Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
                for (float t = carry; t < len; t += StoneSpacing)
                {
                    float f = t / len;
                    list.Add(new Placement(GardenStones, ax + (bx - ax) * f, 0f, az + (bz - az) * f, (k++ * 137f) % 360f, halfX: 0.45f,
                        halfZ: 0.45f, detail: false));
                    carry = t + StoneSpacing - len;
                }
            }

            return list.ToArray();
        }

        /// <summary>Lawn tiles behind the south row (the street's 4 m grid continued south), wherever the yards or their fence show.</summary>
        public static readonly Placement[] LawnTiles = BuildLawn();

        private static Placement[] BuildLawn()
        {
            var list = new List<Placement>();
            float t = EnvironmentLayout.LawnTile;
            for (float z1 = EnvironmentLayout.LawnMinZ; z1 > -42f; z1 -= t)
            {
                float z0 = z1 - t;
                for (float x0 = EnvironmentLayout.LawnMinX; x0 < EastX + 3f; x0 += t)
                {
                    float x1 = x0 + t;
                    if (x1 < WestX - 3f)
                    {
                        continue;
                    }

                    // Shown where some part of the tile lies within 3 m of the yards (to under the boundary fence and a little past).
                    bool near = false;
                    for (float x = Math.Max(x0, WestX); x <= Math.Min(x1, EastX) && !near; x += 0.5f)
                    {
                        near = z1 > BackAt(Math.Min(x, EastX - 1e-3f)) - 3f;
                    }

                    if (near)
                    {
                        EnvironmentLayout.Size(EnvironmentLayout.Lawn, out float w, out float d);
                        list.Add(new Placement(EnvironmentLayout.Lawn, x0 + t * 0.5f, 0f, z0 + t * 0.5f, EnvironmentLayout.LawnYaw,
                            halfX: w * 0.5f, halfZ: d * 0.5f, detail: false));
                    }
                }
            }

            return list.ToArray();
        }

        // --- Colliders ------------------------------------------------------------------------------------------------

        /// <summary>
        /// The colliders of the alley and the backyards in world space (axis-aligned; the shed roof pitched about x), named so
        /// footsteps sound on wood (boards, timber, roof, crate) or stone (paving): every fence run's cap, the posts and caps of
        /// the washing lines, the shed and its roof, the butts, the fort and its step, the bins and their sack, the patch's rows,
        /// the wheelbarrow, the tree's trunk, Pip's back stoop, the arches' and lanterns' posts and the alley's lantern poles.
        /// </summary>
        public static readonly ColliderPart[] Colliders = BuildColliders();

        private static ColliderPart[] BuildColliders()
        {
            var list = new List<ColliderPart> { AlleyPaving };
            foreach (var (x0, x1) in Planters)
            {
                list.Add(ColliderPart.Span("AlleyPlanterBoards", x0, 0f, PlanterSouthZ, x1, PlanterTop, PlanterNorthZ));
            }

            float half = CapWidth * 0.5f;
            foreach (var f in Runs)
            {
                float x0 = Math.Min(f.AX, f.BX) - (f.AlongX ? 0f : half);
                float x1 = Math.Max(f.AX, f.BX) + (f.AlongX ? 0f : half);
                float z0 = Math.Min(f.AZ, f.BZ) - (f.AlongX ? half : 0f);
                float z1 = Math.Max(f.AZ, f.BZ) + (f.AlongX ? half : 0f);
                list.Add(ColliderPart.Span("FenceBoards_" + f.Name, x0, 0f, z0, x1, f.Top, z1));
            }

            for (int i = 0; i < WashingLines.Count; i++)
            {
                LinePosts(i, out float ax, out float az, out float bx, out float bz);
                foreach (var (x, z) in new[] { (ax, az), (bx, bz) })
                {
                    list.Add(ColliderPart.Span("WashPostTimber" + i, x - 0.1f, 0f, z - 0.1f, x + 0.1f, PostTop - 0.06f, z + 0.1f));
                    list.Add(ColliderPart.Span("WashPostBoard" + i, x - PostCapHalf, PostTop - 0.06f, z - PostCapHalf, x + PostCapHalf, PostTop,
                        z + PostCapHalf));
                }
            }

            list.Add(ColliderPart.Span("ShedBoards", ShedX - ShedHalfX, 0f, ShedZ - ShedHalfZ, ShedX + ShedHalfX, ShedWallTop, ShedZ + ShedHalfZ));
            float run = ShedRoofNorthZ - ShedRoofSouthZ;
            float rise = ShedRoofNorthY - ShedRoofSouthY;
            float pitch = (float)(Math.Atan2(rise, run) * 180.0 / Math.PI);
            const float thick = 0.2f;
            float len = (float)Math.Sqrt(run * run + rise * rise);
            float cy = (ShedRoofNorthY + ShedRoofSouthY) * 0.5f - (float)(thick * 0.5 / Math.Cos(pitch * Math.PI / 180.0));
            list.Add(ColliderPart.Box("ShedRoof", (ShedRoofX0 + ShedRoofX1) * 0.5f, cy, (ShedRoofNorthZ + ShedRoofSouthZ) * 0.5f,
                ShedRoofX1 - ShedRoofX0, thick, len, -pitch));
            foreach (var (x, z) in Butts)
            {
                list.Add(ColliderPart.Span("WaterButtWood", x - ButtHalf, 0f, z - ButtHalf, x + ButtHalf, ButtTop, z + ButtHalf));
            }

            list.Add(ColliderPart.Span("BoxFortBoard", FortX - FortHalfX, 0f, FortZ - FortHalfZ, FortX + FortHalfX, FortTop, FortZ + FortHalfZ));
            list.Add(ColliderPart.Span("BoxFortStepBoard", FortX - 0.3f, 0f, FortZ - FortHalfZ - 0.6f, FortX + 0.3f, FortStepTop, FortZ - FortHalfZ));
            for (int s = -1; s <= 1; s += 2)
            {
                float c = BinsX + s * (BinGap * 0.5f + BinHalf);
                list.Add(ColliderPart.Span("CompostBinBoards" + (s < 0 ? "West" : "East"), c - BinHalf, 0f, BinsZ - BinHalf, c + BinHalf, BinTop,
                    BinsZ + BinHalf));
            }

            list.Add(ColliderPart.Span("CompostSackStep", BinsX - BinGap * 0.5f - 2f * BinHalf + 0.15f, 0f, BinsZ - BinHalf - 0.45f,
                BinsX - BinGap * 0.5f - 0.25f, 0.45f, BinsZ - BinHalf));
            foreach (float rz in PatchRows)
            {
                list.Add(ColliderPart.Span("PatchRow", PatchX - PatchHalfX + 0.4f, 0f, rz - RowHalfZ, PatchX + PatchHalfX - 0.4f, RowTop, rz + RowHalfZ));
            }

            list.Add(ColliderPart.Span("WheelbarrowWood", PatchX + PatchHalfX + 0.35f, 0f, PatchZ - 0.95f, PatchX + PatchHalfX + 1.05f, 0.75f,
                PatchZ + 0.35f));
            list.Add(ColliderPart.Span("SwingTreeTrunk", TreeX - 0.32f, 0f, TreeZ - 0.32f, TreeX + 0.32f, SwingPivotY + 0.2f, TreeZ + 0.32f));
            float wall = PipHouseArt.BackZ;
            float floor = PipHouseArt.Floor;
            list.Add(ColliderPart.Span("BackStoopLanding", StoopX - StoopHalfWidth, 0f, wall - StoopLandingDepth, StoopX + StoopHalfWidth, floor, wall));
            for (int k = 1; k <= 2; k++)
            {
                float zf = wall - StoopLandingDepth - StoopTread * (k - 1);
                list.Add(ColliderPart.Span("BackStoopStep" + k, StoopX - StoopHalfWidth + 0.05f, 0f, zf - StoopTread, StoopX + StoopHalfWidth - 0.05f,
                    floor - 0.2f * k, zf));
            }

            foreach (float ax in new[] { AlleyX - 1.4f, GateX - 1.4f })
            {
                foreach (float s in new[] { 0f, 2.8f })
                {
                    list.Add(ColliderPart.Span("GardenArchTimber", ax + s - 0.08f, 0f, ArchZ - 0.08f, ax + s + 0.08f, ArchBeamY, ArchZ + 0.08f));
                }
            }

            foreach (var (x, z) in Lanterns)
            {
                list.Add(ColliderPart.Span("GardenLanternPost", x - 0.07f, 0f, z - 0.07f, x + 0.07f, LanternPostTop, z + 0.07f));
            }

            foreach (float z in Festoons)
            {
                if (z < HouseBackZ)
                {
                    foreach (float x in new[] { PoleWestX, PoleEastX })
                    {
                        list.Add(ColliderPart.Span("AlleyPoleTimber", x - 0.07f, 0f, z - 0.07f, x + 0.07f, FestoonY + 0.1f, z + 0.07f));
                    }
                }
            }

            return list.ToArray();
        }

        /// <summary>True when (x, z) lies on the walkable footprint of the alley or the backyards (a sector test for the camera).</summary>
        public static bool InBackyards(float x, float z) => Inside(x, z, 0f) && z < LaneNorthZ + 0.5f;
    }
}
