using System;

namespace SpookyStreet.Core.World
{
    /// <summary>
    /// The season's street art kit (docs/progression-plan.md P3, §3.3, §3.4; docs/progression-art.md): June's magnifier
    /// (held and close-shot), her star-sticker parcel and the ribbon it leaves on the porch rail, the lantern string's later
    /// segments, June's wave at the round window, and Pip's "look closer" clip. Made by
    /// <c>tools/blender/env/season.py</c> (exported by <c>env_export_season.py</c>) and
    /// <c>tools/blender/export/season_anims.py</c>; the eight magnifier finds are <see cref="LensSpotsArt"/>.
    /// <para>Placements are Unity world (x right, y up, z forward; yaw in degrees about +y, 0 = the model's front toward
    /// −z, as every street model). They are proposals measured against the committed street and case 01's shots; the
    /// world package (P4) wires them.</para>
    /// </summary>
    public static class SeasonArt
    {
        /// <summary><c>Resources</c> folder of every model here: <c>new ModelKit(materials, Folder) { FallbackAtlas = … }</c>.</summary>
        public const string Folder = "Models/Season";

        /// <summary>The atlas of the props below (1024²: <c>SeasonProps_BaseColor/_Normal/_Emission</c>).</summary>
        public const string PropsAtlas = "SeasonProps";

        /// <summary>The atlas of the eight finds (<see cref="LensSpotsArt"/>).</summary>
        public const string FindsAtlas = "LensFinds";

        public const int AtlasSize = 1024;

        public const string Magnifier = "PipMagnifier";
        public const string MagnifierLens = "MagnifierLens";
        public const string StarParcel = "StarParcel";
        public const string ParcelRailRibbon = "ParcelRailRibbon";
        public const string LanternSegment = "LanternSegment";
        public const string JuneWindowWave = "JuneWindowWave";

        /// <summary>Models on <see cref="PropsAtlas"/>.</summary>
        public static readonly string[] PropsModels =
        {
            Magnifier, MagnifierLens, StarParcel, ParcelRailRibbon, LanternSegment, JuneWindowWave,
        };

        // ---- The magnifier ---------------------------------------------------------------------------------------------

        /// <summary>The bone <see cref="Magnifier"/> rides. It is authored in Pip's model space on her bind pose (origin at
        /// her feet, like <c>Pip.fbx</c>): attach it as <c>PipCostume.AttachPiece</c> attaches the pail and hat. Her left
        /// hand; her right carries the pail.</summary>
        public const string MagnifierSocket = "Hand_L";

        /// <summary>The held lens: the glass's radius and the brass rim's outer radius (m). About 12 cm across.</summary>
        public const float LensInnerRadius = 0.046f;
        public const float LensOuterRadius = 0.058f;

        /// <summary>The lens centre on the bind pose, in Pip's frame from her root on the ground (m): ahead of her, to her
        /// left, above the ground. The handle lies in her left fist and points forward; the glass faces down.</summary>
        public const float LensRestForward = 0.141f;
        public const float LensRestLeft = 0.165f;
        public const float LensRestHeight = 0.4385f;

        /// <summary><see cref="MagnifierLens"/>: the close-shot magnifier, the same rim drawn larger (no glass, a glint on its
        /// upper left, the handle hanging below). Origin at the ring's centre, its front toward −z; inner radius (m).</summary>
        public const float LensCloseInnerRadius = 0.184f;

        /// <summary>The ring's inner edge sits at this fraction of the close shot's half height (the reviewed framing).</summary>
        public const float LensCloseFill = 0.86f;

        /// <summary>How far in front of a camera of vertical field <paramref name="verticalFovDegrees"/> to put
        /// <see cref="MagnifierLens"/> at scale 1 so its glass fills <paramref name="fill"/> of the half height. The close
        /// shot looks at its find from about 0.2 m, nearer than this: draw the lens with an overlay camera, or scale it by
        /// k and put it k times this distance away (it looks the same) with the camera's near clip in front of it.</summary>
        public static float LensDistance(float verticalFovDegrees, float fill = LensCloseFill)
        {
            double half = verticalFovDegrees * Math.PI / 360.0;
            return (float)(LensCloseInnerRadius / (fill * Math.Tan(half)));
        }

        // ---- June's parcel ----------------------------------------------------------------------------------------------

        /// <summary><see cref="StarParcel"/>'s children: the lid on, the lid off (lying on the mat beside the box), the ribbon
        /// round box and lid with its bow, the magnifier on violet tissue inside. Closed: lid and ribbon shown, lid-off
        /// hidden. Opened: lid and ribbon hidden, lid-off shown; then hide the magnifier once it is in Pip's hand.</summary>
        public const string ParcelLid = "ParcelLid";
        public const string ParcelLidOff = "ParcelLidOff";
        public const string ParcelRibbon = "ParcelRibbon";
        public const string ParcelMagnifier = "ParcelMagnifier";

        public static readonly string[] ParcelParts = { ParcelLid, ParcelLidOff, ParcelRibbon, ParcelMagnifier };

        /// <summary>The box (m): across, deep, high (without the lid's lip; the lid adds <see cref="ParcelLidHeight"/>).</summary>
        public const float ParcelWidth = 0.36f;
        public const float ParcelDepth = 0.26f;
        public const float ParcelHeight = 0.14f;
        public const float ParcelLidHeight = 0.035f;

        /// <summary>Proposed: on Pip's doormat, its sticker toward the path. The origin is the ground under the box.</summary>
        public const float ParcelX = -0.12f;
        public const float ParcelY = 0.635f;
        public const float ParcelZ = -17.85f;
        public const float ParcelYaw = 180f;

        /// <summary>D43: the parcel on the doormat, and the ribbon on the rail, are inside case 01's bench and window-view
        /// frames (the house front is what those shots look at). They exist only after case 01's stamp, so a first play
        /// never shows them there; a Replay of case 01 would, unless its shots hide them (P4).</summary>
        public const bool ParcelInCaseOneShots = true;

        /// <summary>Proposed: <see cref="ParcelRailRibbon"/> on the west porch rail's cap (origin: the cap top's middle at
        /// the bow; the rail runs along the model's z, so yaw 0 keeps it on that rail).</summary>
        public const float RailRibbonX = -1.95f;
        public const float RailRibbonY = 1.45f;
        public const float RailRibbonZ = -17.45f;
        public const float RailRibbonYaw = 0f;

        // ---- The lantern string's later segments ------------------------------------------------------------------------

        /// <summary><see cref="LanternSegment"/>: two ink crook stakes ("fence hooks") <see cref="SegmentSpan"/> apart, a
        /// cord between their tips at <see cref="SegmentCordHeight"/>, and four of case 01's string lanterns (lantern
        /// <see cref="SegmentBigLantern"/> is the big one). Children <c>StringLantern1..4</c> (pivot at the hang point) with
        /// their lit paper nested, <c>PaperLanternString1..4_Glow</c> (as <see cref="Case01Art.StringLantern"/>); hide a
        /// lantern no question owns, hide a glow for an unlit lantern. <see cref="SegmentNearStake"/> is the near end's stake,
        /// shown only on the first later segment: each other segment hangs from the stake its neighbour left.</summary>
        public const string SegmentNearStake = "SegmentNearStake";

        public const int SegmentLanterns = 4;
        public const int SegmentBigLantern = 3;
        public const float SegmentSpan = 1.6f;
        public const float SegmentCordHeight = 1.55f;

        public static string SegmentLantern(int n) => Case01Art.StringLantern(n);

        public static string SegmentGlow(int n) => Case01Art.StringGlow(n);

        /// <summary>The first night with a later segment (night 1 is case 01's porch string) and the last (D38).</summary>
        public const int FirstSegmentNight = 2;
        public const int LastSegmentNight = 8;

        /// <summary>The run: from the near stake at x <see cref="SegmentStartX"/> westward along the heart's south hedge
        /// (z <see cref="SegmentZ"/>, on the street side of the hedge line), one module per night. Pip's house has no front
        /// fence, and her rails and path lie in the bench shot, so the run takes the hedge (D43; the eave is too short).</summary>
        public const float SegmentStartX = -7.6f;
        public const float SegmentZ = -16.75f;
        public const float SegmentYaw = 180f;

        /// <summary>Where night <paramref name="night"/>'s segment stands (its origin: the ground midway between its
        /// stakes; yaw <see cref="SegmentYaw"/> puts the lanterns' front toward the heart and its near stake east).</summary>
        public static void SegmentPlacement(int night, out float x, out float z)
        {
            if (night < FirstSegmentNight || night > LastSegmentNight)
            {
                throw new ArgumentOutOfRangeException(nameof(night), night, "later segments are nights 2 to 8");
            }

            x = SegmentStartX - SegmentSpan * (night - FirstSegmentNight + 0.5f);
            z = SegmentZ;
        }

        // ---- June at the round window -----------------------------------------------------------------------------------

        /// <summary><see cref="JuneWindowWave"/>: June waving from the owl house's round attic window, a flat silhouette in
        /// <see cref="Case01Art.WindowLampCard"/>'s language, placed where that card is and shown in its place (never with
        /// it). <see cref="WaveArm"/>'s pivot is her shoulder, on the viewer's right of the pane's upright bar: rock it about
        /// the window's normal through that pivot, from its rest (0) to <see cref="WaveSwingDegrees"/> toward the pane's
        /// middle and back, <see cref="WaveBeats"/> beats of <see cref="WaveBeatSeconds"/> each, ending at rest. In Unity:
        /// <c>arm.RotateAround(arm.position, Quaternion.Euler(0, yaw, 0) * Vector3.forward, angle)</c> with angle from 0 to
        /// +<see cref="WaveSwingDegrees"/> (the axis points into the window, away from the street). Not a clip: June's model
        /// has no window pose, and a card reads at that distance.</summary>
        public const string WaveArm = "WaveArm";

        public const float WaveSwingDegrees = 22f;
        public const float WaveBeatSeconds = 0.45f;
        public const int WaveBeats = 4;

        // ---- Pip: LookCloser ------------------------------------------------------------------------------------------

        /// <summary>The clip's length at 30 fps (<see cref="SpookyStreet.Core.Animation.PipClips.LookCloser"/>): it starts
        /// and ends on Idle frame 0 and plays once.</summary>
        public const int LookCloserFrames = 84;

        public const float LookCloserFps = 30f;

        public static float LookCloserSeconds => LookCloserFrames / LookCloserFps;

        /// <summary>Show <see cref="Magnifier"/> in her hand from this normalised time to <see cref="LookCloserHide"/>: her
        /// left fingers are closed round its handle in between (open before and after).</summary>
        public const float LookCloserShow = 6f / LookCloserFrames;
        public const float LookCloserHide = 78f / LookCloserFrames;

        /// <summary>She is bent over and peering through the glass between these times: the close shot can cut in here.</summary>
        public const float LookCloserPeerFrom = 30f / LookCloserFrames;
        public const float LookCloserPeerTo = 62f / LookCloserFrames;

        /// <summary>The spot she peers at, on the ground in her frame: this far ahead of her root, this far to her left.
        /// Stand her this far from a find, facing it.</summary>
        public const float LookCloserSpotAhead = 0.62f;
        public const float LookCloserSpotLeft = 0.04f;

        /// <summary>While peering, the lens centre is this far from her eyes along her look at the spot, its glass square to
        /// that look.</summary>
        public const float LookCloserLensFromEyes = 0.27f;

        /// <summary>Where the lens centre is while she peers (from <see cref="LookCloserPeerFrom"/> to
        /// <see cref="LookCloserPeerTo"/>, within <see cref="LookCloserLensTolerance"/>), in her frame from her root on the
        /// ground: ahead, to her left, above the ground. Over the ground in front of her boots, below her face.</summary>
        public const float LookCloserLensForward = 0.495f;
        public const float LookCloserLensLeft = 0.022f;
        public const float LookCloserLensHeight = 0.41f;
        public const float LookCloserLensTolerance = 0.035f;
    }
}
