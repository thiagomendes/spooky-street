using System;
using System.Collections.Generic;
using SpookyStreet.Core.World;

namespace SpookyStreet.Core.LivingStreet
{
    /// <summary>One festoon of string lights between two posts (world plan metres; the posts' tops at <see cref="GreenLayout.LightsY"/>).</summary>
    public readonly struct LightSpan
    {
        public LightSpan(int from, int to, float sag)
        {
            From = from;
            To = to;
            Sag = sag;
        }

        /// <summary>Indexes into <see cref="GreenLayout.LightPosts"/>.</summary>
        public int From { get; }

        public int To { get; }

        /// <summary>How far the festoon hangs below its ends at its middle.</summary>
        public float Sag { get; }
    }

    /// <summary>
    /// The Green, the corner pocket park at the east end of Lantern Lane (docs/living-street.md §2.2 and §2.3, phase 2 "Scale A";
    /// docs/living-street-green.md): the lane runs on east into it between the east lane's hedge corners, along a flagstone path
    /// with a little round plaza under string lights, to the closed iron gate of Hollow Park on the lane's axis, a lantern on
    /// its post and the park's dark hill and one tree beyond. On the north side the painted photo board (face holes, a lantern
    /// parade) stands in front of a low stone wall to sit on; on the south side the apple tub stands on its trestle. Hedges
    /// close its north and south edges, the park's railings its east edge; the treelines and the hill close every view. Both
    /// activities are later (§4.4, §4.6): this layout gives their props and hook points only (<see cref="PhotoStand"/>,
    /// <see cref="TubStand"/>, <see cref="BobPoint"/>). Nothing here is near a case target; the Green culls with the east lane.
    /// Pure data, so Core tests prove the walls, the sky, the camera band and the clearances.
    /// </summary>
    public static class GreenLayout
    {
        /// <summary>The Green's own atlas, and the photo board's own textures (its painted face needs its own texels).</summary>
        public const string Atlas = "Green";

        public const string GreenPath = "GreenPath";
        public const string PhotoBoard = "PhotoBoard";
        public const string AppleTub = "AppleTub";
        public const string GreenWall = "GreenWall";
        public const string ParkGate = "ParkGate";
        public const string ParkRailing = "ParkRailing";
        public const string ParkRailingPost = "ParkRailingPost";
        public const string HollowPark = "HollowPark";
        public const string GreenLights = "GreenLights";

        /// <summary>The apples floating in the tub: separate children pivoted at their centres, so the later activity can bob them.</summary>
        public const string ApplePrefix = "Apple_";

        public const int Apples = 6;

        /// <summary>The photo board's lit painted face (lit paint under the bloom threshold, GlowLevels.PhotoPaint).</summary>
        public const string PhotoPaintPart = "PhotoPaint_Glow";

        /// <summary>The Green's models (their atlas is <see cref="Atlas"/>, the photo board's its own).</summary>
        public static readonly IReadOnlyList<string> Models = new[]
        {
            GreenPath, PhotoBoard, AppleTub, GreenWall, ParkGate, ParkRailing, ParkRailingPost, HollowPark, GreenLights,
        };

        // --- Edges ---------------------------------------------------------------------------------------------------

        /// <summary>The Green starts where the east lane ends (its east hedge stays only at the two corners).</summary>
        public const float WestX = LivingStreetLayout.EastEndX;

        /// <summary>The park's railings and gate (their line), and the inner face of the wall just behind them.</summary>
        public const float RailingX = 64f;

        public const float EastWallX = 64.4f;

        /// <summary>The walkable edges north and south: the inner faces of the Green's hedges.</summary>
        public const float NorthZ = 14.1f;

        public const float SouthZ = -10.1f;

        /// <summary>The hedge lines (a 0.8 m deep hedge centred on them) and the walls' inner faces just behind the hedges.</summary>
        public const float NorthHedgeZ = 14.5f;

        public const float SouthHedgeZ = -10.5f;
        public const float NorthWallZ = 15f;
        public const float SouthWallZ = -11f;

        /// <summary>The east lane's east hedge keeps a module at each corner (beside the Green's hedges, stepping past them).</summary>
        public const float NorthStubZ = NorthHedgeZ + 0.4f + 3f;

        public const float SouthStubZ = SouthHedgeZ - 0.4f - 3f;

        /// <summary>True on the Green (inside its walls with <paramref name="margin"/> to spare; it opens west into the east lane).</summary>
        public static bool Inside(float x, float z, float margin) =>
            x >= WestX - margin && x < EastWallX - margin && z > SouthWallZ + margin && z < NorthWallZ - margin;

        /// <summary>True on the Green's walkable lawn and path (inside its hedges and railings).</summary>
        public static bool OnGreen(float x, float z) => x >= WestX && x < RailingX - 0.2f && z > SouthZ && z < NorthZ;

        // --- The path and the plaza ------------------------------------------------------------------------------------

        /// <summary>The flagstone path on the lane's axis from the lane's end to the gate, and the round plaza on it.</summary>
        public const float PathZ = 0f;

        public const float PathHalfWidth = 1.3f;
        public const float PathStartX = 45.6f;
        public const float PathEndX = 63.6f;
        public const float PlazaX = 55f;
        public const float PlazaRadius = 3.2f;

        /// <summary>The path model's origin (it is built in the Green's own frame: x from here, z as the world's).</summary>
        public const float OriginX = PlazaX;

        // --- The gate and the railings --------------------------------------------------------------------------------

        /// <summary>The park gate on the lane's axis: two stone pillars, a closed pair of iron leaves, a lantern on the north pillar.</summary>
        public const float GateZ = PathZ;

        public const float GateHalfWidth = 1.5f;
        public const float PillarHalf = 0.3f;
        public const float PillarTop = 2.55f;
        public const float GateLeafTop = 2.1f;

        /// <summary>The pillars' centres (north and south of the gate).</summary>
        public const float PillarOffset = GateHalfWidth + PillarHalf;

        /// <summary>The railings: iron bars on a low stone plinth, too tall and spiked to look climbable.</summary>
        public const float RailingTop = 1.8f;

        public const float RailingPanel = 2f;

        /// <summary>The lantern on the north pillar's cap (its glass: <c>Lamp_Glow</c>).</summary>
        public const float GateLanternY = 2.95f;

        /// <summary>The railing runs: from the hedges to the pillars (each runs along -z from its start, panels of <see cref="RailingPanel"/>).</summary>
        public static readonly IReadOnlyList<(float StartZ, float EndZ)> RailingRuns = new[]
        {
            (NorthHedgeZ, GateZ + PillarOffset + PillarHalf),
            (GateZ - PillarOffset - PillarHalf, SouthHedgeZ),
        };

        /// <summary>One railing panel or end post: where it starts (its post), and its length (0: a post).</summary>
        public static readonly IReadOnlyList<(string Model, float Z, float Length)> RailingPieces = BuildRailing();

        // --- The photo board (§4.6, the activity later) ---------------------------------------------------------------

        /// <summary>
        /// The painted cut-out board with three face holes, on the north side facing the path (its front south). Two A-frame legs
        /// at its ends brace it from behind, leaving room between them for one to three children to stand behind the holes.
        /// </summary>
        public const float BoardX = 53f;

        public const float BoardZ = 7.6f;
        public const float BoardYaw = 0f;
        public const float BoardHalfWidth = 1.4f;
        public const float BoardHeight = 2.0f;
        public const float BoardThickness = 0.05f;

        /// <summary>The legs' braces reach this far behind the board (Unity +z) at its two ends.</summary>
        public const float BoardLegDepth = 0.75f;

        public const float BoardLegHalf = 0.06f;

        /// <summary>The face holes: across the board (from its centre, toward +x) and the hole's centre height, and its radius.</summary>
        public static readonly IReadOnlyList<(float Across, float Height)> FaceHoles = new[] { (-0.78f, 1.04f), (0f, 1.32f), (0.78f, 1.04f) };

        public const float FaceHoleRadius = 0.13f;

        /// <summary>Where a child stands behind a face hole (her face in it), facing the path (Unity yaw 180).</summary>
        public static void PhotoStand(int hole, out float x, out float z)
        {
            x = BoardX + FaceHoles[hole].Across;
            z = BoardZ + BoardThickness * 0.5f + 0.3f;
        }

        public const float PhotoStandYaw = 180f;

        /// <summary>Where the photo is taken from: on the path in front of the board, facing it (Unity yaw 0).</summary>
        public const float PhotoCameraX = BoardX;

        public const float PhotoCameraZ = 3.0f;
        public const float PhotoCameraHeight = 1.0f;

        /// <summary>Pip within this of the middle stand can use the board (the activity's hook; nothing asks for it yet).</summary>
        public const float PhotoReach = 1.4f;

        public static bool PhotoBoardInReach(float x, float z)
        {
            PhotoStand(1, out float sx, out float sz);
            return (x - sx) * (x - sx) + (z - sz) * (z - sz) <= PhotoReach * PhotoReach;
        }

        // --- The apple tub (§4.4, the activity later) ----------------------------------------------------------------

        /// <summary>The wooden tub of water with apples on its little trestle, on the south side facing the path (its front north).</summary>
        public const float TubX = 56.6f;

        public const float TubZ = -6.3f;
        public const float TubYaw = 180f;
        public const float TubRadius = 0.45f;

        /// <summary>The tub's rim and the water's surface (where the apples bob).</summary>
        public const float TubRimY = 0.84f;

        public const float WaterY = 0.76f;

        /// <summary>The trestle, the towel rail and the crate of spare apples beside it (model frame: the crate to the tub's left).</summary>
        public const float TubStandHalf = 0.55f;

        /// <summary>The water's centre: where Pip leans in for an apple (the activity's hook).</summary>
        public static void BobPoint(out float x, out float y, out float z)
        {
            x = TubX;
            y = WaterY;
            z = TubZ;
        }

        /// <summary>Where Pip stands to bob, on the path side, facing the tub (Unity yaw 180).</summary>
        public static void TubStand(out float x, out float z)
        {
            x = TubX;
            z = TubZ + TubStandHalf + 0.45f;
        }

        public const float TubStandYaw = 180f;
        public const float TubReach = 1.2f;

        public static bool TubInReach(float x, float z)
        {
            TubStand(out float sx, out float sz);
            return (x - sx) * (x - sx) + (z - sz) * (z - sz) <= TubReach * TubReach;
        }

        /// <summary>The crate of spare apples beside the tub (world, a step up to nothing: it is low).</summary>
        public const float CrateX = TubX - 1.05f;

        public const float CrateZ = TubZ + 0.1f;
        public const float CrateTop = 0.42f;

        // --- The low wall ---------------------------------------------------------------------------------------------

        /// <summary>A low fieldstone wall with a flat slab cap along the north side, to sit on (a flower bed behind it).</summary>
        public const float WallWestX = 47.4f;

        public const float WallEastX = 62.6f;
        public const float WallZ = 12.9f;
        public const float WallHalfDepth = 0.25f;
        public const float WallTop = 0.55f;

        // --- The string lights ----------------------------------------------------------------------------------------

        /// <summary>The posts' tops; every festoon hangs from here, its lowest bulb above the camera band.</summary>
        public const float LightsY = 3.6f;

        /// <summary>
        /// The light posts: the Green's first corner by the lantern table (the slice's three, kept where they were) and the
        /// Green's six round the plaza.
        /// </summary>
        public static readonly IReadOnlyList<(float X, float Z)> LightPosts = new[]
        {
            (39.4f, -7.6f), (44.4f, -7.9f), (44.6f, -1.0f),
            (47.8f, 11.7f), (55.0f, 11.7f), (62.4f, 11.7f), (47.8f, -8.6f), (55.0f, -8.6f), (62.4f, -8.6f),
        };

        /// <summary>The festoons: round the table's corner, out to the Green's corners, along both sides, and across the plaza.</summary>
        public static readonly IReadOnlyList<LightSpan> LightSpans = new[]
        {
            new LightSpan(0, 1, 0.3f), new LightSpan(1, 2, 0.35f), new LightSpan(2, 0, 0.4f),
            new LightSpan(2, 3, 0.5f), new LightSpan(2, 6, 0.4f), new LightSpan(1, 6, 0.25f),
            new LightSpan(3, 4, 0.35f), new LightSpan(4, 5, 0.35f), new LightSpan(6, 7, 0.35f), new LightSpan(7, 8, 0.35f),
            new LightSpan(3, 8, 0.55f), new LightSpan(6, 5, 0.55f), new LightSpan(4, 7, 0.5f),
        };

        public const float LightPostHalf = 0.08f;

        /// <summary>A bulb every this many metres along a festoon (each hangs this far under its cable).</summary>
        public const float BulbSpacing = 0.6f;

        public const float BulbDrop = 0.14f;

        /// <summary>The lowest point of a festoon's bulbs (its sag below its posts' tops, and the bulb's drop).</summary>
        public static float LowestBulb(LightSpan span) => LightsY - span.Sag - BulbDrop;

        // --- Hollow Park beyond the gate ------------------------------------------------------------------------------

        /// <summary>
        /// The hill's height above the ground at (x, z): a long dark curve rising from the railings to a crest at
        /// <see cref="HillCrestX"/> and falling away behind it, lower toward its ends north and south. The HollowPark model is
        /// built on this (tools/blender/env/green.py mirrors it).
        /// </summary>
        public static float HillHeight(float x, float z)
        {
            if (x <= HillFootX)
            {
                return 0f;
            }

            double across = Math.Max(0.0, 1.0 - Math.Pow(Math.Abs(z - HillCrestZ) / HillHalfLength, 2.0));
            double front = x < HillCrestX
                ? 0.5 - 0.5 * Math.Cos(Math.PI * (x - HillFootX) / (HillCrestX - HillFootX))
                : Math.Max(0.0, 1.0 - Math.Pow((x - HillCrestX) / (HillBackX - HillCrestX), 2.0));
            // It sinks to the ground toward the edge of its footprint, a circle inside the sky's bulge.
            double reach = Math.Sqrt((x - HillCentreX) * (x - HillCentreX) + z * z);
            double edge = Math.Max(0.0, Math.Min(1.0, (HillReach - reach) / 6.0));
            edge = edge * edge * (3.0 - 2.0 * edge);
            return (float)(HillTop * front * (0.55 + 0.45 * across) * edge);
        }

        /// <summary>The hill's footprint: a circle about (<see cref="HillCentreX"/>, 0) inside the sky's bulge.</summary>
        public const float HillCentreX = SkyModel.BulgeCentreX;

        public const float HillReach = 27f;

        /// <summary>How far the hill's footprint reaches north and south of z 0 at <paramref name="x"/> (0 beyond its reach).</summary>
        public static float HillHalfWidth(float x)
        {
            double d = x - HillCentreX;
            return (float)Math.Sqrt(Math.Max(0.0, HillReach * HillReach - d * d));
        }

        public const float HillFootX = 66f;
        public const float HillCrestX = 80f;
        public const float HillBackX = 95f;
        public const float HillCrestZ = 3f;
        public const float HillHalfLength = 24f;
        public const float HillTop = 7.5f;

        /// <summary>The one old tree on the hill (left of the gate seen from the lane), and its crown's top.</summary>
        public const float TreeX = 78.5f;

        public const float TreeZ = 7.5f;
        public const float TreeTop = 18.5f;
        public const float TreeCrownRadius = 4.8f;

        /// <summary>
        /// Rows of cut-paper trees beyond the Green's hedges, north and south (the park's edge), closing the views over the
        /// hedges; they stay inside the sky (the south row is kept low where it nears the dome by the east lane's corner).
        /// </summary>
        public static readonly IReadOnlyList<(float X0, float X1, float Z, float Top)> Treelines = new[]
        {
            (44.5f, 67f, 19.8f, 7.2f),
            (44.5f, 50f, -15.0f, 5.8f),
            (50f, 67f, -15.4f, 7.2f),
        };

        // --- Placements -----------------------------------------------------------------------------------------------

        /// <summary>The backyards' garden lanterns lining the path (a paper lantern on a short iron post).</summary>
        public static readonly IReadOnlyList<(float X, float Z)> Lanterns = new[]
        {
            (48.6f, 1.75f), (48.6f, -1.75f), (61.2f, 1.75f), (61.2f, -1.75f),
        };

        /// <summary>The street lamps of the Green (one each side of the path, between the plaza and the ends).</summary>
        public static readonly IReadOnlyList<(float X, float Z, float Yaw)> Lamps = new[] { (50.6f, 2.5f, 0f), (59.4f, -2.5f, 180f) };

        /// <summary>
        /// Every model on the Green and beyond it (the railings apart: <see cref="RailingPieces"/>): the Green's own (path,
        /// board, tub, wall, gate, lights, Hollow Park) and the street's reused props (lamps, jack-o'-lanterns, pumpkins, leaves)
        /// and the backyards' garden lanterns along the path.
        /// </summary>
        public static readonly Placement[] Placements = BuildPlacements();

        private static Placement[] BuildPlacements()
        {
            var list = new List<Placement>
            {
                new Placement(GreenPath, OriginX, 0f, 0f, 0f, halfX: (PathEndX - PathStartX) * 0.5f, halfZ: PlazaRadius, detail: false),
                new Placement(PhotoBoard, BoardX, 0f, BoardZ, BoardYaw, halfX: BoardHalfWidth, halfZ: 0.45f),
                new Placement(AppleTub, TubX, 0f, TubZ, TubYaw, halfX: 1.6f, halfZ: TubStandHalf),
                new Placement(GreenWall, (WallWestX + WallEastX) * 0.5f, 0f, WallZ, 0f, halfX: (WallEastX - WallWestX) * 0.5f,
                    halfZ: WallHalfDepth),
                new Placement(ParkGate, RailingX, 0f, GateZ, 90f, halfX: PillarHalf, halfZ: PillarOffset + PillarHalf),
                new Placement(GreenLights, OriginX, 0f, 0f, 0f, halfX: 12f, halfZ: 10f, detail: false),
                new Placement(HollowPark, RailingX, 0f, 0f, 0f, halfX: 16f, halfZ: 20f, detail: false),
            };
            foreach (var (x, z, yaw) in Lamps)
            {
                list.Add(new Placement(EnvironmentLayout.StreetLamp, x, 0f, z, yaw, collider: PlacementCollider.Pole, halfX: 0.2f, halfZ: 0.2f));
            }

            foreach (var (x, z) in Lanterns)
            {
                list.Add(new Placement(BackyardsLayout.GardenLantern, x, 0f, z, z > 0f ? 0f : 180f, halfX: 0.15f, halfZ: 0.15f));
            }

            // Pumpkins by the board and the tub, jack-o'-lanterns at the gate's pillars and on the wall's ends, leaves.
            list.Add(new Placement(EnvironmentLayout.JackOLantern, 51.2f, 0f, 7.0f, 200f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, 54.95f, 0f, 7.05f, 30f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, 55.3f, 0f, 7.45f, -40f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(new Placement(EnvironmentLayout.JackOLantern, 63.0f, 0f, 2.75f, 250f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f));
            list.Add(new Placement(EnvironmentLayout.JackOLantern, 63.0f, 0f, -2.75f, 290f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, 58.1f, 0f, -7.3f, 10f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, 54.0f, 0f, -3.4f, 60f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(new Placement(EnvironmentLayout.Pumpkin, 56.2f, 0f, 3.4f, -20f, collider: PlacementCollider.Bounds, halfX: 0.2f, halfZ: 0.2f));
            list.Add(new Placement(EnvironmentLayout.JackOLantern, 57.7f, 0f, 3.5f, 150f, collider: PlacementCollider.Bounds, halfX: 0.35f, halfZ: 0.35f));
            list.Add(new Placement(EnvironmentLayout.JackOLantern, WallWestX + 0.35f, WallTop, WallZ, 170f, collider: PlacementCollider.Bounds,
                halfX: 0.35f, halfZ: 0.35f));
            list.Add(new Placement(EnvironmentLayout.JackOLantern, WallEastX - 0.35f, WallTop, WallZ, 190f, collider: PlacementCollider.Bounds,
                halfX: 0.35f, halfZ: 0.35f));
            list.Add(Leaves(EnvironmentLayout.LeafScatterA, 49.4f, -5.6f, 30f));
            list.Add(Leaves(EnvironmentLayout.LeafScatterB, 58.8f, 5.6f, -70f));
            list.Add(Leaves(EnvironmentLayout.LeafScatterC, 61.6f, -7.6f, 110f));
            list.Add(Leaves(EnvironmentLayout.LeafScatterA, 52.6f, 10.6f, 160f));
            return list.ToArray();
        }

        private static Placement Leaves(string model, float x, float z, float yaw)
        {
            EnvironmentLayout.Size(model, out float w, out float d);
            EnvironmentLayout.Footprint(w, d, yaw, out float hx, out float hz);
            return new Placement(model, x, 0f, z, yaw, halfX: hx, halfZ: hz);
        }

        private static (string, float, float)[] BuildRailing()
        {
            var list = new List<(string, float, float)>();
            foreach (var (start, end) in RailingRuns)
            {
                float length = start - end;
                int n = Math.Max(1, (int)Math.Round(length / RailingPanel));
                float each = length / n;
                for (int i = 0; i < n; i++)
                {
                    list.Add((ParkRailing, start - i * each, each));
                }

                list.Add((ParkRailingPost, end, 0f));
            }

            return list.ToArray();
        }

        /// <summary>The Green's own hedges (north and south rows) and the east lane's two corner modules.</summary>
        public static readonly Placement[] Hedges = BuildHedges();

        private static Placement[] BuildHedges()
        {
            var list = new List<Placement>();
            float l = EnvironmentLayout.HedgeLength;
            for (float x = WestX + l * 0.5f; x - l * 0.5f < RailingX - 1e-3f; x += l)
            {
                list.Add(Hedge(x, NorthHedgeZ, 0f));
                list.Add(Hedge(x, SouthHedgeZ, 180f));
            }

            list.Add(Hedge(LivingStreetLayout.EastHedgeX, NorthStubZ, 90f));
            list.Add(Hedge(LivingStreetLayout.EastHedgeX, SouthStubZ, 90f));
            return list.ToArray();
        }

        private static Placement Hedge(float x, float z, float yaw)
        {
            EnvironmentLayout.Size(EnvironmentLayout.BoundaryHedgeLong, out float w, out float d);
            EnvironmentLayout.Footprint(w, d, yaw, out float hx, out float hz);
            return new Placement(EnvironmentLayout.BoundaryHedgeLong, x, 0f, z, yaw, halfX: hx, halfZ: hz, detail: false);
        }

        /// <summary>Lawn under the Green and beyond its hedges and railings (the street's 4 m grid continued east).</summary>
        public static readonly Placement[] LawnTiles = BuildLawn();

        public const float LawnEastX = 70f;

        private static Placement[] BuildLawn()
        {
            var list = new List<Placement>();
            float t = EnvironmentLayout.LawnTile;
            EnvironmentLayout.Size(EnvironmentLayout.Lawn, out float w, out float d);
            for (float x0 = EnvironmentLayout.LawnMaxX; x0 < LawnEastX - 1e-3f; x0 += t)
            {
                for (float z0 = -18f; z0 < 22f - 1e-3f; z0 += t)
                {
                    list.Add(new Placement(EnvironmentLayout.Lawn, x0 + t * 0.5f, 0f, z0 + t * 0.5f, EnvironmentLayout.LawnYaw, halfX: w * 0.5f,
                        halfZ: d * 0.5f, detail: false));
                }
            }

            return list.ToArray();
        }

        // --- Colliders and walls --------------------------------------------------------------------------------------

        /// <summary>Ground under the Green and beyond it to the hill's foot (top at y = 0, the SafeGround layer; footsteps: grass).</summary>
        public static readonly ColliderPart Ground = ColliderPart.Span("GroundRing_Green", EnvironmentLayout.LawnMaxX, -0.5f, -18f,
            LawnEastX, 0f, 22f);

        /// <summary>
        /// The Green's walls: north and south just behind its hedges, east just behind the railings and the gate (camera and
        /// ground probes ignore them, like every boundary wall).
        /// </summary>
        public static ColliderPart[] Walls(float bottom, float top, float thickness) => new[]
        {
            ColliderPart.Span("Wall_GreenNorth", WestX, bottom, NorthWallZ, EastWallX + thickness, top, NorthWallZ + thickness),
            ColliderPart.Span("Wall_GreenSouth", WestX, bottom, SouthWallZ - thickness, EastWallX + thickness, top, SouthWallZ),
            ColliderPart.Span("Wall_GreenEast", EastWallX, bottom, SouthWallZ - thickness, EastWallX + thickness, top, NorthWallZ + thickness),
        };

        /// <summary>
        /// The Green's colliders (world, axis-aligned), named for their footsteps: the path's slabs (stone), the low wall (stone,
        /// standable), the board's panel and legs (timber), the tub and the crate (wood), the gate's pillars (stone) and iron
        /// leaves, the railings, the light posts.
        /// </summary>
        public static readonly ColliderPart[] Colliders = BuildColliders();

        private static ColliderPart[] BuildColliders()
        {
            var list = new List<ColliderPart>
            {
                ColliderPart.Span("GreenPathStone", PathStartX, -0.1f, PathZ - PathHalfWidth, PathEndX, 0.02f, PathZ + PathHalfWidth),
                ColliderPart.Span("GreenPlazaStone", PlazaX - PlazaRadius, -0.1f, PathZ - PlazaRadius, PlazaX + PlazaRadius, 0.02f, PathZ + PlazaRadius),
                ColliderPart.Span("GreenWallStone", WallWestX, 0f, WallZ - WallHalfDepth, WallEastX, WallTop, WallZ + WallHalfDepth),
                ColliderPart.Span("PhotoBoardTimber", BoardX - BoardHalfWidth, 0f, BoardZ - BoardThickness * 0.5f - 0.02f, BoardX + BoardHalfWidth,
                    BoardHeight, BoardZ + BoardThickness * 0.5f + 0.02f),
                ColliderPart.Span("AppleTubWood", TubX - TubStandHalf, 0f, TubZ - TubStandHalf, TubX + TubStandHalf, TubRimY, TubZ + TubStandHalf),
                ColliderPart.Span("AppleCrateWood", CrateX - 0.3f, 0f, CrateZ - 0.24f, CrateX + 0.3f, CrateTop, CrateZ + 0.24f),
            };
            foreach (float s in new[] { -1f, 1f })
            {
                float lx = BoardX + s * (BoardHalfWidth - BoardLegHalf - 0.04f);
                list.Add(ColliderPart.Span("PhotoBoardLegTimber", lx - BoardLegHalf, 0f, BoardZ, lx + BoardLegHalf, 1.3f, BoardZ + BoardLegDepth));
                float pz = GateZ + s * PillarOffset;
                list.Add(ColliderPart.Span("ParkGatePillarStone", RailingX - PillarHalf, 0f, pz - PillarHalf, RailingX + PillarHalf, PillarTop,
                    pz + PillarHalf));
            }

            list.Add(ColliderPart.Span("ParkGateIron", RailingX - 0.08f, 0f, GateZ - GateHalfWidth, RailingX + 0.08f, GateLeafTop,
                GateZ + GateHalfWidth));
            foreach (var (start, end) in RailingRuns)
            {
                list.Add(ColliderPart.Span("ParkIronFence", RailingX - 0.12f, 0f, Math.Min(start, end), RailingX + 0.12f, RailingTop,
                    Math.Max(start, end)));
            }

            for (int i = 3; i < LightPosts.Count; i++)
            {
                var (x, z) = LightPosts[i];
                list.Add(ColliderPart.Span("LightPostTimber", x - LightPostHalf, 0f, z - LightPostHalf, x + LightPostHalf, LightsY, z + LightPostHalf));
            }

            return list.ToArray();
        }

        // --- The crowd ------------------------------------------------------------------------------------------------

        /// <summary>Where strollers stop on the path to admire the apple tub (facing it) and the photo board (facing it).</summary>
        public const float AdmireTubX = TubX;

        public const float AdmireTubZ = -1.6f;
        public const float AdmireBoardX = BoardX;
        public const float AdmireBoardZ = 1.6f;
    }
}
