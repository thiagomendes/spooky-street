using System;
using System.Collections.Generic;

namespace SpookyStreet.Core.World
{
    /// <summary>
    /// Names, measures, states and proposed placements of case 01's new objects ("The Lantern on Pip's Porch",
    /// docs/case01-lantern.md §3, §5, §10, §13; build plan WP2; evidence docs/case01-lantern-art.md). Art only: the
    /// case logic, the clues and the world wiring live elsewhere and read these numbers. They mirror the Blender
    /// builders (tools/blender/env/case01.py) and their manifest (case01_manifest.json).
    /// <para>Frames: Blender builder space (x, y, z up) is Unity (x, z, y) in a model's own frame; models face -Z. An
    /// imported root carries the Z-up to Y-up turn, so a child's local axes are still the builder's: a turn about the
    /// builder's up is <c>AngleAxis(deg, Vector3.forward)</c> on the child (KeepsakeArt's wings; proved for the gate
    /// by Case01ArtImportTests).</para>
    /// <para>Every lit part is a <c>*_Glow</c> child under a prefix whose <see cref="GlowLevels"/> level is under 1, so
    /// nothing reaches the bloom threshold: the star and the string are paper lanterns, the old drawing is crest
    /// paint.</para>
    /// <para>Placements marked "proposed" are where the art was reviewed (case01_review.py); the world wiring owns
    /// them and may move them.</para>
    /// </summary>
    public static class Case01Art
    {
        /// <summary>Resources folder of the models and both atlases (load with
        /// <c>new ModelKit(materials, Folder) { FallbackAtlas = PropsAtlas }</c>, or <see cref="YardAtlas"/>).</summary>
        public const string Folder = "Models/Environment";

        /// <summary>Atlas of the small props (star, scraps, string, badge, June's papers, the window card).</summary>
        public const string PropsAtlas = "Case01Props";

        /// <summary>Atlas of the side passage (gate, hedge module, pumpkin bed, prints).</summary>
        public const string YardAtlas = "Case01Yard";

        public const int AtlasSize = 1024;

        // ---- models ----

        public const string StarLantern = "StarLantern";
        public const string OrangeScrap = "OrangeScrap";
        public const string TableStarScraps = "LanternTableStarScraps";
        public const string LanternString = "LanternString";
        public const string DetectiveBadge = "DetectiveBadge";
        public const string JuneStarPaper = "JuneStarPaper";
        public const string JuneOldDrawing = "JuneOldDrawing";
        public const string WindowLampCard = "WindowLampCard";
        public const string SideGate = "SideGate";
        public const string SidePassageHedge = "SidePassageHedge";
        public const string PumpkinBed = "PumpkinBed";
        public const string PointyPrints = "PointyPrints";
        public const string PipBootPrint = "PipBootPrint";

        /// <summary>Models on <see cref="PropsAtlas"/>.</summary>
        public static readonly IReadOnlyList<string> PropsModels = new[]
        {
            StarLantern, OrangeScrap, TableStarScraps, LanternString, DetectiveBadge, JuneStarPaper, JuneOldDrawing,
            WindowLampCard,
        };

        /// <summary>Models on <see cref="YardAtlas"/>.</summary>
        public static readonly IReadOnlyList<string> YardModels = new[] { SideGate, SidePassageHedge, PumpkinBed, PointyPrints, PipBootPrint };

        public static string AtlasOf(string model)
        {
            foreach (var m in PropsModels)
            {
                if (m == model)
                {
                    return PropsAtlas;
                }
            }

            foreach (var m in YardModels)
            {
                if (m == model)
                {
                    return YardAtlas;
                }
            }

            throw new ArgumentException("Not a case 01 model: " + model, nameof(model));
        }

        // ---- the star lantern (June's gift on Pip's hook) ----

        /// <summary>Everything lit on the star (blue and warm paper, glitter): one child, a paper lantern's level.</summary>
        public const string StarGlow = "PaperLanternStar" + GlowLevels.Suffix;

        /// <summary>From the star's origin (the top of its hang ring: hang it at <see cref="LanternArt.HookHang"/>) down to
        /// its middle, where its light is (metres, the model's -Y).</summary>
        public const float StarDropToCentre = 0.245f;

        /// <summary>Tip to tip (0.34 m: a little larger than Pip's figure lanterns).</summary>
        public const float StarWidth = 0.34f;

        /// <summary>Suggested idle motion: a slow pendulum turn about the hang ring's vertical, at most this far each way
        /// (edge-on the star still reads by its vellum band; a full spin would show it edge-on too long).</summary>
        public const float StarSwayDegrees = 40f;

        // ---- the decoy and the table dressing ----

        /// <summary>The orange scrap lies flat; origin the ground under its middle (about 0.2 x 0.14 m).</summary>
        public const float ScrapLength = 0.2f;

        /// <summary><see cref="TableStarScraps"/> sits on the shipped <see cref="LanternArt.Table"/>: same position and yaw,
        /// raised by <see cref="LanternArt.TableTopHeight"/> (its origin is the table top's centre).</summary>
        public const float TableScrapsLift = LanternArt.TableTopHeight;

        // ---- the lantern string (D38's progress bar) ----

        public const int StringLanternCount = 5;

        /// <summary>The big lantern in the middle (1-based), lit by the case stamp; the others are small.</summary>
        public const int StringBigLantern = 3;

        /// <summary>Child holding lantern <paramref name="n"/> (1..5, left to right seen from the street): its caps, loop and
        /// unlit paper, pivot at its hang point on the cord (it may sway about it).</summary>
        public static string StringLantern(int n) => "StringLantern" + CheckLantern(n);

        /// <summary>Lantern <paramref name="n"/>'s lit paper, a hair larger than the unlit one and nested under
        /// <see cref="StringLantern"/>: active = lit, inactive = unlit (the string is exported all lit).</summary>
        public static string StringGlow(int n) => "PaperLanternString" + CheckLantern(n) + GlowLevels.Suffix;

        /// <summary>The hooks are at x = ±this from the origin (the origin is midway between them, at their height).</summary>
        public const float StringHalfSpan = 2.1f;

        /// <summary>How far the cord sags at its middle.</summary>
        public const float StringSag = 0.03f;

        /// <summary>The lowest point of the string (the big lantern's tassel) under its origin.</summary>
        public const float StringLowest = 0.28f;

        /// <summary>Proposed: along the front of Pip's porch roof, just in front of its striped valance (the lanterns hang
        /// over the stripes), facing the street. High enough that the play camera on the porch never sees it.</summary>
        public const float StringX = 0f;
        public const float StringY = 2.86f;
        public const float StringZ = -16.34f;
        public const float StringYaw = 180f;

        // ---- the detective badge ----

        /// <summary>Steps of the badge (D38), each a child shown when earned: case 01 shows the first only. Its felt
        /// disc, stitched lantern and pin are always on.</summary>
        public static readonly IReadOnlyList<string> BadgeSteps = new[] { "BadgeStar1", "BadgeStar2", "BadgeRibbon", "BadgeStar3", "BadgeRim" };

        public const float BadgeDiameter = 0.09f;

        /// <summary>
        /// The game shows the badge this much bigger than the art (about 12.6 cm across), so it reads on Pip's cape from
        /// the play camera 4 to 5 m behind her and in Aunt Kit's hand; the model itself is unchanged.
        /// </summary>
        public const float BadgeShownScale = 1.4f;

        /// <summary>Pip's cape bone the badge rides on (the cape's back, upper middle: what the play camera behind her
        /// sees).</summary>
        public const string BadgeMountBone = "Cape_M1";

        /// <summary>
        /// Where it is pinned, measured on Pip.fbx in her Idle pose (frame 0): its centre this high over her soles, on the
        /// cape's back surface this far behind her root (along her -forward); the badge's origin is its back face and its
        /// front looks along the model's -Z, so spawn it with Pip's own yaw. Pin it in that pose and parent it to
        /// <see cref="BadgeMountBone"/> keeping its world placement, so it follows the cape.
        /// </summary>
        public const float BadgeHeight = 0.80f;
        public const float BadgeBehind = 0.128f;

        // ---- June's papers ----

        public const float StarPaperWidth = 0.21f;
        public const float StarPaperHeight = 0.15f;

        /// <summary>The old drawing's drawn face: crest paint (lit a little so the seed shot reads at night).</summary>
        public const string DrawingGlow = "CrestSignDrawing" + GlowLevels.Suffix;

        public const float DrawingWidth = 0.30f;
        public const float DrawingHeight = 0.22f;

        // ---- the round window's lamp card ----

        /// <summary>The paper-shade lamp on the sill: the game flickers it (a paper lantern's level at most).</summary>
        public const string WindowLampGlow = "PaperLanternWindowLamp" + GlowLevels.Suffix;

        /// <summary>June's pointy hat behind the sill. Ducked: moved down by <see cref="WindowHatDuck"/> along the model's
        /// up (it is then wholly under the sill's top edge, out of sight).</summary>
        public const string WindowHat = "WindowHat";

        public const float WindowHatDuck = 0.36f;

        /// <summary>The sill's top edge, under the card's origin (the round window's centre).</summary>
        public const float WindowSillTop = 0.27f;

        /// <summary>
        /// Placement: the owl house's round attic window, on its front wall plane (the house model's origin is 2 m behind
        /// that wall), turned like the house. The card sits between the window's lit pane and its muntins.
        /// </summary>
        public const float WindowCardX = EnvironmentLayout.HouseX;
        public const float WindowCardY = 4.3f;
        public const float WindowCardZ = EnvironmentLayout.HouseZ - 2f;
        public const float WindowCardYaw = EnvironmentLayout.HouseYaw;

        // ---- the side passage ----

        /// <summary>The swinging leaf, pivot on the hinge axis (on the +X post's inner face, the model's own frame).</summary>
        public const string GateLeaf = "SideGateLeaf";

        /// <summary>The thumb latch down in its keeper (shut). Nested under the leaf.</summary>
        public const string GateLatch = "SideGateLatch";

        /// <summary>The same latch lifted (shown instead of <see cref="GateLatch"/>: "the latch is up"). Nested under the
        /// leaf.</summary>
        public const string GateLatchUp = "SideGateLatchUp";

        /// <summary>The leaf's hinge, from the model's origin along its +X.</summary>
        public const float GateHingeX = 0.488f;

        /// <summary>Open: <c>rest * AngleAxis(GateOpenDegrees, Vector3.forward)</c> on <see cref="GateLeaf"/>: the leaf
        /// swings into the yard (the model's +Z), away from the street.</summary>
        public const float GateOpenDegrees = -72f;

        /// <summary>Between the posts' inner faces.</summary>
        public const float GateOpening = 1.0f;

        /// <summary>Over both posts.</summary>
        public const float GateWidth = 1.26f;

        public const float GatePostHeight = 1.16f;

        /// <summary>Proposed: in the heart's south hedge line, replacing its 6 m module at x 3..9 east of Pip's house; the
        /// front (-Z) toward the street.</summary>
        public const float GateX = 6f;
        public const float GateZ = -EnvironmentLayout.HedgeLineZ;
        public const float GateYaw = 180f;

        /// <summary>The hedge module: <see cref="SidePassageHedge"/>, rounded at both ends, clipped front -Z.</summary>
        public const float HedgeLength = 2.37f;
        public const float HedgeDepth = 0.8f;
        public const float HedgeHeight = 1.05f;

        /// <summary>Proposed: one module either side of the gate, filling the 6 m gap with it.</summary>
        public static readonly IReadOnlyList<float> HedgeXs = new[] { GateX - (GateWidth + HedgeLength) * 0.5f, GateX + (GateWidth + HedgeLength) * 0.5f };

        public const float HedgeZ = GateZ;
        public const float HedgeYaw = 180f;

        /// <summary>The pumpkin bed: timber edging, soft soil, pumpkins at the back half, a level patch at the front half
        /// (the model's -Z half) for the prints and Pip's boot.</summary>
        public const float BedWidth = 1.7f;
        public const float BedDepth = 1.1f;
        public const float BedEdgeHeight = 0.085f;

        /// <summary>The soil's top in the level patch, over the bed's origin: the prints sit on it.</summary>
        public const float SoilTop = 0.045f;

        /// <summary>Proposed: along the house's east wall just past the east yard's north fence (BackyardsLayout
        /// "North_EastYard", z -19.15, which the passage must open at x 5.0..6.4), its long side along the passage and its
        /// patch toward the house (yaw 90: the model's -Z looks west); clear of the open leaf's sweep.</summary>
        public const float BedX = 5.6f;
        public const float BedZ = -20.35f;
        public const float BedYaw = 90f;

        /// <summary>Three small pointy prints (left, right, left) walking along the model's +Z, origin the middle one's
        /// ground; pressed geometry (rim, wall, pale floor), no alpha.</summary>
        public const float PointyLength = 0.152f;
        public const float PointyWidth = 0.058f;
        public const float PrintStep = 0.27f;

        /// <summary>Pip's boot print: her real sole, measured on Pip.fbx (June's sole, 0.215 m, is longer than Pip's: the
        /// prints are not June's shoe as modelled, they are drawn to read as "small and pointy").</summary>
        public const float BootLength = 0.203f;
        public const float BootWidth = 0.092f;

        /// <summary>On the bed's level patch, near its north end: the trail walks the way June went, from the back yards
        /// toward the side gate (yaw 15 points at the gate), so a child following the toes finds the gate. Pip measures them
        /// from the bed's north edge, clear of the pumpkins (east half) and the house wall (x 5), with her pail hand
        /// toward the wall (<see cref="SpookyStreet.Core.Case.LanternPoseStaging.MeasureStand"/>).</summary>
        public const float PrintsX = 5.48f;
        public const float PrintsY = SoilTop;
        public const float PrintsZ = -19.92f;
        public const float PrintsYaw = 15f;

        // ---- every lit part ----

        public static IEnumerable<string> GlowParts()
        {
            yield return StarGlow;
            for (int n = 1; n <= StringLanternCount; n++)
            {
                yield return StringGlow(n);
            }

            yield return DrawingGlow;
            yield return WindowLampGlow;
        }

        private static int CheckLantern(int n)
        {
            if (n < 1 || n > StringLanternCount)
            {
                throw new ArgumentOutOfRangeException(nameof(n), n, "String lanterns are 1.." + StringLanternCount);
            }

            return n;
        }
    }
}
