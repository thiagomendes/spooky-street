using System;

namespace SpookyStreet.Core.World
{
    /// <summary>
    /// Names and measures of Nana Pearl's pumpkin carving art (docs/living-street.md §4.5,
    /// docs/living-street-pumpkin-carving.md), mirroring the Blender builders (tools/blender/env/pumpkin_carving.py) and
    /// their manifest (pumpkin_carving_manifest.json). Art only: when to scoop, draw, cut or light lives in
    /// <c>Core/LivingStreet/PumpkinCarving.cs</c>. Faces are keyed by stable string IDs, never display text.
    /// <para>Frames: Blender builder space (x, y, z up) is Unity (x, z, y) in a model's own frame; models face -Z.</para>
    /// </summary>
    public static class PumpkinCarvingArt
    {
        /// <summary>Resources folder of the models and the shared atlas (load with
        /// <c>new ModelKit(materials, Folder) { FallbackAtlas = Atlas }</c>).</summary>
        public const string Folder = "Models/Environment";

        public const string Atlas = "PumpkinCarving";

        /// <summary>The pumpkin: root = shell and hollow; children below. Origin on the floor under it, face toward -Z.</summary>
        public const string Pumpkin = "CarvingPumpkin";

        public const string Table = "CarvingTable";
        public const string Knife = "CarvingKnife";
        public const string Spoon = "CarvingSpoon";
        public const string Pen = "CarvingPen";

        /// <summary>The cut-off top with its stem; its pivot is the seat, so lifting it is a move of this child.</summary>
        public const string Lid = "Lid";

        /// <summary>The pulp inside the pumpkin, in the table's bowl, and in the spoon's bowl.</summary>
        public const string Pulp = "Pulp";
        public const string BowlPulp = "BowlPulp";
        public const string SpoonPulp = "SpoonPulp";

        /// <summary>Cut-outs per face: 0 left eye, 1 right eye, 2 mouth (as seen from the front).</summary>
        public const int Cuts = 3;

        /// <summary>The marker line Pip draws round cut-out <paramref name="cut"/> of a face: <c>InkHappy0</c>.</summary>
        public static string Ink(string faceId, int cut) => "Ink" + Cap(faceId) + CheckCut(cut);

        /// <summary>Cut-out <paramref name="cut"/> itself, a glow part at the jack-o'-lanterns' level: <c>FaceHappy0_Glow</c>.</summary>
        public static string Hole(string faceId, int cut) => "Face" + Cap(faceId) + CheckCut(cut) + GlowLevels.Suffix;

        /// <summary>A cut not lit yet shows the dark inside (0xRRGGBB).</summary>
        public const int DarkCutRgb = 0x3A1E14;

        /// <summary>The candlelight's colour through the cuts (as the street's jack-o'-lanterns).</summary>
        public const int CandleRgb = 0xFFC64D;

        /// <summary>Pumpkin radius (without lobes) and its height to the top of the stem (metres).</summary>
        public const float Radius = 0.165f;
        public const float Height = 0.30f;

        /// <summary>The pumpkin's centre over its origin (where the candle sits).</summary>
        public const float CentreHeight = 0.128f;

        public const float TableWidth = 1.0f;
        public const float TableDepth = 0.56f;
        public const float TableTopHeight = 0.55f;

        /// <summary>The scooped-pulp bowl on the table (its centre, in the table's own frame: across, up, back).</summary>
        public const float BowlX = 0.36f;
        public const float BowlZ = 0.06f;

        /// <summary>The faces the art has, in the picker's order.</summary>
        public static readonly string[] Faces = { "happy", "surprised", "sleepy", "cheeky" };

        // ---- the picker's pictures: Resources/UI/PumpkinPicker (pumpkin_carving_review.py tiles) ----

        public const string TileAssetFolder = "Assets/SpookyStreet/Content/Resources/UI/PumpkinPicker/";
        public const int TileSize = 256;

        /// <summary>Resources path of a face's picture: the pumpkin lit with that face, ink outline, drawn as it is.</summary>
        public static string FaceTile(string faceId) => "UI/PumpkinPicker/pumpkin_face_" + CheckFace(faceId);

        public static bool IsTileAssetPath(string assetPath) =>
            assetPath != null && assetPath.StartsWith(TileAssetFolder, StringComparison.Ordinal) &&
            assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase);

        public static bool IsFace(string id) => id != null && Array.IndexOf(Faces, id) >= 0;

        private static string Cap(string faceId)
        {
            CheckFace(faceId);
            return char.ToUpperInvariant(faceId[0]) + faceId.Substring(1);
        }

        private static string CheckFace(string id)
        {
            if (!IsFace(id))
            {
                throw new ArgumentException("Not a pumpkin face: " + id, nameof(id));
            }

            return id;
        }

        private static int CheckCut(int cut)
        {
            if (cut < 0 || cut >= Cuts)
            {
                throw new ArgumentOutOfRangeException(nameof(cut));
            }

            return cut;
        }
    }
}
