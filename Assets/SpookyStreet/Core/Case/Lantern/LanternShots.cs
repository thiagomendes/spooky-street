using System;
using System.Collections.Generic;
using SpookyStreet.Core.World;

namespace SpookyStreet.Core.Case
{
    /// <summary>
    /// One of case 01's held shots: an eye, the point it looks at, and its horizontal half-angle. The width is held on
    /// every screen (the vertical angle follows the screen's aspect), so a wider phone never widens what the shot shows.
    /// </summary>
    public readonly struct LanternShot
    {
        public LanternShot(string name, StagePoint eye, StagePoint lookAt, float halfWidthDegrees)
        {
            Name = name;
            Eye = eye;
            LookAt = lookAt;
            HalfWidthDegrees = halfWidthDegrees;
        }

        public string Name { get; }
        public StagePoint Eye { get; }
        public StagePoint LookAt { get; }

        /// <summary>Half the horizontal angle of view, in degrees (the same on every aspect).</summary>
        public float HalfWidthDegrees { get; }

        /// <summary>The vertical field of view (degrees, the camera lens's own) on a screen of <paramref name="aspect"/> (width / height).</summary>
        public float VerticalFov(float aspect)
        {
            double half = Math.Atan(Math.Tan(HalfWidthDegrees * Math.PI / 180.0) / Math.Max(0.1f, aspect));
            return (float)(2.0 * half * 180.0 / Math.PI);
        }

        /// <summary>
        /// True when the point lies inside this shot's frame on a screen of <paramref name="aspect"/> (the camera looks at
        /// <see cref="LookAt"/> with world up, as Unity's LookRotation does).
        /// </summary>
        public bool InFrame(float aspect, float x, float y, float z)
        {
            float fx = LookAt.X - Eye.X, fy = LookAt.Y - Eye.Y, fz = LookAt.Z - Eye.Z;
            float fl = (float)Math.Sqrt(fx * fx + fy * fy + fz * fz);
            fx /= fl;
            fy /= fl;
            fz /= fl;

            // Right = up x forward (left-handed, as Unity), then the camera's own up = forward x right.
            float rx = fz, rz = -fx;
            float rl = (float)Math.Sqrt(rx * rx + rz * rz);
            rx /= rl;
            rz /= rl;
            float ux = fy * rz, uy = fz * rx - fx * rz, uz = -fy * rx;

            float dx = x - Eye.X, dy = y - Eye.Y, dz = z - Eye.Z;
            float depth = dx * fx + dy * fy + dz * fz;
            if (depth <= 0f)
            {
                return false;
            }

            float across = dx * rx + dz * rz;
            float up = dx * ux + dy * uy + dz * uz;
            float tanHalfWidth = (float)Math.Tan(HalfWidthDegrees * Math.PI / 180.0);
            float tanHalfHeight = (float)Math.Tan(VerticalFov(aspect) * 0.5 * Math.PI / 180.0);
            return Math.Abs(across / depth) <= tanHalfWidth && Math.Abs(up / depth) <= tanHalfHeight;
        }
    }

    /// <summary>
    /// Case 01's held shots (docs/case01-lantern.md §5, §8): the bench view of Pip's front path, Look up from the porch
    /// rail to the round window, and the loft's telephoto back down the lane to Pip's dark porch. One source for the game's
    /// cameras and for the tests that keep the backyards out of them (D-line in docs/decisions.md).
    /// </summary>
    public static class LanternShots
    {
        /// <summary>The narrowest screen the game supports (4:3 iPad).</summary>
        public const float NarrowestAspect = 4f / 3f;

        /// <summary>The widest screen the game supports (19.5:9 phones, docs/portability.md).</summary>
        public const float WidestAspect = 19.5f / 9f;

        /// <summary>The round window in the owl house's gable (the loft where June keeps watch).</summary>
        public static readonly StagePoint RoundWindow =
            new StagePoint(EnvironmentLayout.HouseX, 4.3f, EnvironmentLayout.HouseZ - 2f);

        /// <summary>
        /// The bench: from the free end of the seat, low along the last stretch of Pip's front path to her porch steps, the
        /// deck and her door, with Pip's house filling the background; its left edge stays east of the shed west of the house
        /// (and so of the west lane's alley).
        /// </summary>
        public static readonly LanternShot Bench = BuildBench();

        /// <summary>Look up: Pip's eye at the porch rail, a telephoto up to the round window.</summary>
        public static readonly LanternShot LookUp = new LanternShot("look_up",
            new StagePoint(LanternStage.WindowLookSpot.X, 1.65f, LanternStage.WindowLookSpot.Z), RoundWindow, 10.6f);

        /// <summary>
        /// The window view: just outside the round window's glass, a tight telephoto of Pip's porch (the hook, the door and
        /// the dark lamp fill the frame), narrow enough that Pip's house hides every yard behind it.
        /// </summary>
        public static readonly LanternShot WindowView = new LanternShot("window_view",
            new StagePoint(RoundWindow.X, RoundWindow.Y + 0.15f, RoundWindow.Z - 0.7f), new StagePoint(-0.15f, 1.6f, -14f), 6.3f);

        public static readonly IReadOnlyList<LanternShot> All = new[] { Bench, LookUp, WindowView };

        private static LanternShot BuildBench()
        {
            var seat = LanternStage.Find(LanternStage.Bench).Position;
            return new LanternShot("bench", new StagePoint(seat.X, CaseStage.BenchEyeHeight, seat.Z),
                new StagePoint(1.3f, 0.55f, -14.2f), 9f);
        }
    }
}
