using System.Collections.Generic;
using SpookyStreet.Core.Animation;

namespace SpookyStreet.Core.World
{
    /// <summary>One case 01 clip: on which model, its name, length at <see cref="Case01PoseArt.Fps"/>, whether it loops,
    /// and the clip whose frame 0 it starts and ends on.</summary>
    public readonly struct Case01Pose
    {
        public Case01Pose(string model, string name, int frames, bool loops, string rest)
        {
            Model = model;
            Name = name;
            Frames = frames;
            Loops = loops;
            Rest = rest;
        }

        /// <summary>The character model ("Pip", "June", "Kit"; <c>NpcAvatar.PathFor</c> / <c>PipAvatar.ModelPath</c>).</summary>
        public string Model { get; }

        public string Name { get; }

        /// <summary>Length in frames at 30 fps; the clip's last key is frame <see cref="Frames"/>.</summary>
        public int Frames { get; }

        public float Seconds => Frames / Case01PoseArt.Fps;

        public bool Loops { get; }

        /// <summary>The clip whose frame 0 this one starts and ends on (a loop: its own frame 0).</summary>
        public string Rest { get; }
    }

    /// <summary>
    /// The new poses of case 01, "The Lantern on Pip's Porch" (docs/case01-lantern-poses.md; made by
    /// tools/blender/export/case01_anims.py and added to the shipped Pip.fbx, June.fbx and Kit.fbx without touching their
    /// meshes or shipped clips). The cutscenes swap them in by name. Every clip is in place at 30 fps and starts and
    /// ends on its <see cref="Case01Pose.Rest"/> frame 0.
    /// <para>Points are in the character's own frame, from its root on the ground: metres ahead ("Forward"), to its
    /// left ("Left"; negative is to its right) and above the ground ("Height"). Markers are normalised clip times
    /// (0..1).</para>
    /// <para>D26: none of them gives an answer away. Measure compares a boot and a print and never concludes; the shy
    /// hello has no prop and no direction; the star paper is the answer to "who" and belongs to the reveal only.</para>
    /// </summary>
    public static class Case01PoseArt
    {
        public const float Fps = 30f;

        public const string PipModel = "Pip";
        public const string JuneModel = "June";
        public const string KitModel = "Kit";

        // ---- Pip: Measure -------------------------------------------------------------------------------------------

        public const int MeasureFrames = 96;

        /// <summary>Her left boot is planted, still, from this time ...</summary>
        public const float MeasurePlanted = 26f / MeasureFrames;

        /// <summary>... to this one (it rolls on it by a few millimetres; then it lifts and steps back home).</summary>
        public const float MeasureLifted = 68f / MeasureFrames;

        /// <summary>Her left ankle (the <c>Foot_L</c> bone) while the boot is planted.</summary>
        public const float MeasureAnkleForward = 0.28f;
        public const float MeasureAnkleLeft = 0.085f;

        /// <summary>Where the review stages the <see cref="Case01Art.PointyPrints"/> (origin, turned
        /// <see cref="MeasurePrintsYaw"/> degrees from her facing) so its middle print lies beside the planted boot:
        /// place Pip from the print's spot with these.</summary>
        public const float MeasurePrintsForward = 0.333f;
        public const float MeasurePrintsLeft = 0.255f;
        public const float MeasurePrintsYaw = 180f;

        // ---- Pip: FoldLantern ---------------------------------------------------------------------------------------

        public const int FoldFrames = 132;

        /// <summary>The front edge of the lantern table (<see cref="LanternArt.Table"/>, top 0.62 m) is this far ahead of
        /// her root; its origin (the floor under the table's centre) is <see cref="FoldTableForward"/> ahead, the table
        /// turned to face her (its front toward Pip).</summary>
        public const float FoldTableEdgeForward = 0.30f;
        public const float FoldTableForward = 0.612f;
        public const float FoldTableTop = 0.62f;

        /// <summary>Her pail stands on the table from this time (her hand lets go of it) ...</summary>
        public const float FoldPailOn = 18f / FoldFrames;

        /// <summary>... until this one (picked up again). Meanwhile its grip (the <c>Pail</c> bone) is at the point
        /// below: the clip keys the bone there, upright, whatever the hand does.</summary>
        public const float FoldPailOff = 112f / FoldFrames;

        public const float FoldPailGripForward = 0.42f;
        public const float FoldPailGripLeft = -0.27f;
        public const float FoldPailGripHeight = 0.831f;

        /// <summary>The middle of the paper she folds, flat on the table top.</summary>
        public const float FoldPaperForward = 0.47f;
        public const float FoldPaperLeft = 0.02f;

        /// <summary>The finished bat lantern (<c>PaperLanternBat</c>, ring at its origin) hangs from her left hand from
        /// this time: its ring <see cref="FoldRingAlongFingers"/> metres along the <c>Fingers_L</c> bone from its head ...</summary>
        public const float FoldShow = 88f / FoldFrames;

        /// <summary>... until this one, when it lies on the table on its back at the point below.</summary>
        public const float FoldSetDown = 104f / FoldFrames;

        public const float FoldRingAlongFingers = 0.03f;
        public const float FoldLaidForward = 0.47f;
        public const float FoldLaidLeft = 0.33f;

        // ---- June ---------------------------------------------------------------------------------------------------

        public const int ShyHelloFrames = 72;

        /// <summary>StarPaper is a SEATED loop on the same seat as KneeTap: its top 0.30 m above the ground, its centre
        /// 0.03 m behind her root.</summary>
        public const int StarPaperFrames = 120;

        public const float JuneSeatHeight = 0.30f;
        public const float JuneSeatBehind = 0.03f;

        /// <summary>The star paper (<see cref="Case01Art.JuneStarPaper"/>) at StarPaper frame 0: its middle here, its
        /// long side across her lap (along her left), its face tilted up toward her (up 0.78, back 0.62). Parent it to
        /// her <c>Hand_L</c> keeping that placement: it rides her left hand through StarPaper and StarPaperLookUp.</summary>
        public const float StarPaperForward = 0.27f;
        public const float StarPaperLeft = -0.02f;
        public const float StarPaperHeight = 0.62f;

        /// <summary>She lifts the paper to her face over this part of the loop (the star shows to the front).</summary>
        public const float StarPaperLiftFrom = 62f / StarPaperFrames;
        public const float StarPaperLiftTo = 108f / StarPaperFrames;

        public const int StarPaperLookUpFrames = 75;

        public const int HangLanternFrames = 108;

        /// <summary>The bat lantern hangs from her right hand from this time (show it here) ...</summary>
        public const float HangShow = 14f / HangLanternFrames;

        /// <summary>... until this one, when its ring is on the hook at the point below and she lets go; it stays there.
        /// While she holds it the ring hangs plumb <see cref="HangRingDrop"/> metres under her <c>Fingers_R</c> head.</summary>
        public const float HangRelease = 54f / HangLanternFrames;

        public const float HangHookForward = 0.25f;
        public const float HangHookLeft = -0.30f;
        public const float HangHookHeight = 1.43f;
        public const float HangRingDrop = 0.03f;

        // ---- Aunt Kit -----------------------------------------------------------------------------------------------

        public const int PinBadgeFrames = 150;

        /// <summary>Kit stands this far behind Pip's root and this far to Pip's right, facing the way Pip faces; Pip
        /// plays Idle in front of her. The badge sits on Pip's cape where <see cref="Case01Art.BadgeHeight"/> and
        /// <see cref="Case01Art.BadgeBehind"/> say.</summary>
        public const float KitBehindPip = 0.62f;
        public const float KitRightOfPip = 0.12f;

        /// <summary>The press: the badge meets the cape. Before it the badge rides Kit's <c>Hand_L</c> (keep the placement
        /// it has relative to the hand at this time); from it, Pip's <see cref="Case01Art.BadgeMountBone"/>.</summary>
        public const float PinAt = 76f / PinBadgeFrames;

        /// <summary>The two pats on the badge.</summary>
        public const float PinPat1 = 84f / PinBadgeFrames;
        public const float PinPat2 = 92f / PinBadgeFrames;

        /// <summary>She is down on her knees (both) between these times; she shows the badge high from
        /// <see cref="PinShow"/> until shortly before the press.</summary>
        public const float PinKneeling = 42f / PinBadgeFrames;
        public const float PinRising = 102f / PinBadgeFrames;
        public const float PinShow = 50f / PinBadgeFrames;

        public static readonly Case01Pose Measure =
            new Case01Pose(PipModel, PipClips.Measure, MeasureFrames, false, PipClips.Idle);

        public static readonly Case01Pose FoldLantern =
            new Case01Pose(PipModel, PipClips.FoldLantern, FoldFrames, false, PipClips.Idle);

        public static readonly Case01Pose ShyHello =
            new Case01Pose(JuneModel, CharacterClips.ShyHello, ShyHelloFrames, false, CharacterClips.Idle);

        public static readonly Case01Pose StarPaper =
            new Case01Pose(JuneModel, CharacterClips.StarPaper, StarPaperFrames, true, CharacterClips.StarPaper);

        public static readonly Case01Pose StarPaperLookUp =
            new Case01Pose(JuneModel, CharacterClips.StarPaperLookUp, StarPaperLookUpFrames, false, CharacterClips.StarPaper);

        public static readonly Case01Pose HangLantern =
            new Case01Pose(JuneModel, CharacterClips.HangLantern, HangLanternFrames, false, CharacterClips.Idle);

        public static readonly Case01Pose PinBadge =
            new Case01Pose(KitModel, CharacterClips.PinBadge, PinBadgeFrames, false, CharacterClips.Idle);

        /// <summary>Every case 01 clip, Pip's first.</summary>
        public static readonly IReadOnlyList<Case01Pose> All = new[]
        {
            Measure, FoldLantern, ShyHello, StarPaper, StarPaperLookUp, HangLantern, PinBadge,
        };

        /// <summary>The case 01 clips of one model, in <see cref="All"/>'s order.</summary>
        public static IReadOnlyList<Case01Pose> Of(string model)
        {
            var list = new List<Case01Pose>();
            foreach (var pose in All)
            {
                if (pose.Model == model)
                {
                    list.Add(pose);
                }
            }

            return list;
        }
    }
}
