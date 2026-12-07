using System;
using System.Collections.Generic;

namespace SpookyStreet.Core.LivingStreet
{
    /// <summary>One neighbour's shadow in the hall window this frame: where it stands and which part of the atlas it shows.</summary>
    public struct ShadowQuad
    {
        /// <summary>Left and right edge (house x) and bottom and top (over the ground), clipped to the window.</summary>
        public float Left, Right, Bottom, Top;

        /// <summary>The atlas UVs at <see cref="Left"/>/<see cref="Right"/> and <see cref="Bottom"/>/<see cref="Top"/> (U mirrored for a walk toward -x).</summary>
        public float ULeft, URight, VBottom, VTop;
    }

    /// <summary>
    /// The neighbour's shadow seen through the lit, frosted hall window between rings (owner, 2026-12-07: the old banded
    /// head-and-shoulders read as "muito primitiva"; docs/living-street-door-shadow.md). The shadow is the real neighbour
    /// of that house by outline: a soft walk-cycle silhouette atlas baked from the neighbours' own exported meshes and Walk
    /// clip (tools/blender/env/door_shadows.py), one row per neighbour, <see cref="Frames"/> frames of one cycle, the
    /// figure in profile walking toward +x (mirrored for a walk toward -x). It crosses the window toward the door over
    /// <see cref="NeighbourDoors.SilhouetteSeconds"/> (the timing and the three-ring beat are unchanged), its arms swinging
    /// and its head bobbing with the clip; two neighbours of a house (the Abbotts, the Hallorans) come one behind the other.
    /// Under it a warm frosted pane (<see cref="FrostDepth"/>) evens out the lit room, as frosted glass does.
    /// The banded <see cref="DoorStoops.SilhouetteBand"/> stays as the drawing when the atlas or its shader is missing.
    /// </summary>
    public static class DoorShadows
    {
        /// <summary>The atlas (Resources path) and its asset path; white RGB, the shadow in alpha (a linear <c>_Mask</c>).</summary>
        public const string ResourcePath = "Models/Environment/DoorShadows_Mask";

        public const string AssetPath = "Assets/SpookyStreet/Content/Resources/" + ResourcePath + ".png";

        public const int Frames = 8;
        public const int TileWidth = 128;
        public const int TileHeight = 256;
        public const int AtlasWidth = Frames * TileWidth;

        /// <summary>The metres one tile covers: 0.9 m wide, 1.6 m tall from <see cref="TileFloor"/> over the hall floor.</summary>
        public const float TileMetresWide = 0.9f;

        public const float TileMetresTall = 1.6f;

        public const float TileFloor = 0.45f;

        /// <summary>The tile's centre stands this far ahead of the neighbour's root, in the walk's direction.</summary>
        public const float TileAhead = 0.06f;

        /// <summary>How far the visible upper body reaches from the root either way (the arms' swing): the figure starts and ends just out of the window.</summary>
        public const float Reach = 0.3f;

        /// <summary>The Walk clip of the grown-up bodies: 41 frames at 30 fps (CrowdClipTimings.Fps).</summary>
        public const float WalkCycleSeconds = 41f / 30f;

        /// <summary>A second neighbour follows the first this far behind, as a share of the walk across the window.</summary>
        public const float FollowLag = 0.38f;

        /// <summary>The frame shown under reduced motion: one still pose glides across (the sign stays, the limbs do not swing).</summary>
        public const int StillFrame = 0;

        /// <summary>
        /// The frosted pane stands in front of the room card and the paper cut-outs on the glass
        /// (<see cref="DoorStoops.CutoutNearest"/>) and behind the shadow (<see cref="DoorStoops.SilhouetteDepth"/>): it
        /// evens the busy, over-bright lit room into warm frosted glass, and the neighbour's soft shadow falls on it. (The
        /// room card glows above 1, so a shadow under the frost or straight on the card let the card show through it.)
        /// </summary>
        public const float FrostDepth = -0.0245f;

        /// <summary>The frost's opacity once the hall light is fully on (it comes and goes with the light).</summary>
        public const float FrostOpacity = 0.6f;

        /// <summary>The neighbours of the atlas, top row first (tools/blender/env/door_shadows.py ROWS).</summary>
        public static readonly IReadOnlyList<string> Rows = new[]
        {
            "Neighbour_Fogg", "Neighbour_Pearl", "Neighbour_AbbottA", "Neighbour_AbbottB",
            "Neighbour_HalloranA", "Neighbour_HalloranB", "Neighbour_Saltbox", "Neighbour_Cedar",
        };

        public static int AtlasHeight => Rows.Count * TileHeight;

        /// <summary>The atlas row of a neighbour (-1 when it has none).</summary>
        public static int Row(string neighbourId)
        {
            for (int i = 0; i < Rows.Count; i++)
            {
                if (string.Equals(Rows[i], neighbourId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>How many shadows cross a door's window: everyone who answers it, or only the first on <paramref name="oneFigure"/> (the Low tier).</summary>
        public static int FigureCount(NeighbourDoor door, bool oneFigure)
        {
            int n = LivingStreetLayout.NeighboursAt(door).Count;
            return oneFigure ? Math.Min(1, n) : n;
        }

        /// <summary>
        /// Figure <paramref name="index"/>'s own way across the window (0 its front just entering at the far edge, 1 its
        /// back just gone past the near edge) when the crossing is at <paramref name="progress"/>: the first leads, the
        /// second follows <see cref="FollowLag"/> behind, and both have gone by 1.
        /// </summary>
        public static float FigureProgress(float progress, int index, int count)
        {
            int n = Math.Max(1, count);
            return progress * (1f + (n - 1) * FollowLag) - index * FollowLag;
        }

        /// <summary>The walk frame at <paramref name="progress"/>: the clip's own cadence over the crossing's seconds, the second figure half a cycle apart.</summary>
        public static int Frame(float progress, int index, bool reducedMotion)
        {
            if (reducedMotion)
            {
                return StillFrame;
            }

            float t = Clamp01(progress) * NeighbourDoors.SilhouetteSeconds;
            int f = (int)Math.Floor(t / WalkCycleSeconds * Frames) + index * (Frames / 2);
            return ((f % Frames) + Frames) % Frames;
        }

        /// <summary>
        /// Where a figure's root (its feet, the middle of its body) stands across the window (house x) at its own
        /// <paramref name="figureProgress"/>: <see cref="Reach"/> outside the far edge at 0, outside the near edge at 1.
        /// </summary>
        public static float Root(NeighbourDoor door, float figureProgress)
        {
            DoorStoops.HallWindow(door, out float centre, out _, out _, out float width, out _, out float toward);
            float span = width + 2f * Reach;
            return centre - toward * (width * 0.5f + Reach) + toward * span * figureProgress;
        }

        /// <summary>The middle of a neighbour's head over the hall floor (the atlas's grown-ups: 1.55 to 1.8 m tall with hair).</summary>
        public const float HeadHeight = 1.6f;

        /// <summary>
        /// Figure <paramref name="index"/> of <paramref name="count"/> at the crossing's <paramref name="progress"/> (0..1,
        /// <see cref="NeighbourDoors.Silhouette"/>): its tile placed on the hall floor (the sill), clipped to the window
        /// and mapped onto its atlas tile. False when that figure is not in the window (before it enters, after it has
        /// gone, or no tile for that neighbour).
        /// </summary>
        public static bool Figure(NeighbourDoor door, float progress, int index, int count, bool reducedMotion, out ShadowQuad quad)
        {
            quad = default;
            var ids = LivingStreetLayout.NeighboursAt(door);
            if (door == null || progress < 0f || index < 0 || index >= ids.Count || index >= count)
            {
                return false;
            }

            int row = Row(ids[index]);
            float q = FigureProgress(progress, index, count);
            if (row < 0 || q <= 0f || q >= 1f)
            {
                return false;
            }

            DoorStoops.HallWindow(door, out float centre, out float winBottom, out float winTop, out float width, out _, out float toward);
            float winLeft = centre - width * 0.5f;
            float winRight = centre + width * 0.5f;
            float root = Root(door, q);
            float mid = root + toward * TileAhead;
            float tileLeft = mid - TileMetresWide * 0.5f;
            float tileBottom = DoorStoops.Sill + TileFloor;
            float tileTop = tileBottom + TileMetresTall;

            float left = Math.Max(tileLeft, winLeft);
            float right = Math.Min(tileLeft + TileMetresWide, winRight);
            float bottom = Math.Max(tileBottom, winBottom);
            float top = Math.Min(tileTop, winTop);
            if (right <= left || top <= bottom)
            {
                return false;
            }

            // The tile's own 0..1 coordinates at the clipped edges; a walk toward -x reads the tile mirrored.
            float a = (left - tileLeft) / TileMetresWide;
            float b = (right - tileLeft) / TileMetresWide;
            if (toward < 0f)
            {
                a = 1f - a;
                b = 1f - b;
            }

            int frame = Frame(progress, index, reducedMotion);
            float u0 = (float)(frame * TileWidth) / AtlasWidth;
            float du = (float)TileWidth / AtlasWidth;
            // Row 0 is the top of the PNG; UV v = 0 is its bottom.
            float v0 = 1f - (float)((row + 1) * TileHeight) / AtlasHeight;
            float dv = (float)TileHeight / AtlasHeight;
            quad.Left = left;
            quad.Right = right;
            quad.Bottom = bottom;
            quad.Top = top;
            quad.ULeft = u0 + du * a;
            quad.URight = u0 + du * b;
            quad.VBottom = v0 + dv * ((bottom - tileBottom) / TileMetresTall);
            quad.VTop = v0 + dv * ((top - tileBottom) / TileMetresTall);
            return true;
        }

        /// <summary>The frosted pane's opacity for the hall light's level (0 off, 1 on): it comes and goes with the light, never a pop.</summary>
        public static float Frost(float hallLight) => FrostOpacity * Clamp01(hallLight);

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
