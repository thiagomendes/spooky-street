using System;
using System.Collections.Generic;
using SpookyStreet.Core.World;

namespace SpookyStreet.Core.Case
{
    /// <summary>
    /// One of case 01's held shots: an eye, the point it looks at, and its horizontal half-angle. The width is held on
    /// every screen (the vertical angle follows the screen's aspect), so a wider phone never widens what the shot shows. A
    /// shot may also cap its height (<see cref="MaxVerticalDegrees"/>): a tall screen then shows less width instead of
    /// more sky, so it never sees over what hides the yards.
    /// </summary>
    public readonly struct LanternShot
    {
        public LanternShot(string name, StagePoint eye, StagePoint lookAt, float halfWidthDegrees, float maxVerticalDegrees = 0f)
        {
            Name = name;
            Eye = eye;
            LookAt = lookAt;
            HalfWidthDegrees = halfWidthDegrees;
            MaxVerticalDegrees = maxVerticalDegrees;
        }

        /// <summary>The most vertical angle the shot shows on any screen, in degrees; 0 for no cap.</summary>
        public float MaxVerticalDegrees { get; }

        public string Name { get; }
        public StagePoint Eye { get; }
        public StagePoint LookAt { get; }

        /// <summary>Half the horizontal angle of view, in degrees (the same on every aspect).</summary>
        public float HalfWidthDegrees { get; }

        /// <summary>The vertical field of view (degrees, the camera lens's own) on a screen of <paramref name="aspect"/> (width / height).</summary>
        public float VerticalFov(float aspect)
        {
            double half = Math.Atan(Math.Tan(HalfWidthDegrees * Math.PI / 180.0) / Math.Max(0.1f, aspect));
            float full = (float)(2.0 * half * 180.0 / Math.PI);
            return MaxVerticalDegrees > 0f ? Math.Min(full, MaxVerticalDegrees) : full;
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
            float tanHalfHeight = (float)Math.Tan(VerticalFov(aspect) * 0.5 * Math.PI / 180.0);
            float tanHalfWidth = Math.Min((float)Math.Tan(HalfWidthDegrees * Math.PI / 180.0), tanHalfHeight * Math.Max(0.1f, aspect));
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
        /// (and so of the west lane's alley). It is where the bench view comes to rest (<see cref="BenchAt"/>).
        /// </summary>
        public static readonly LanternShot Bench = BuildBench();

        /// <summary>
        /// Where the bench view starts: the near end of Pip's front path, where it leaves the sidewalk. From the seat the
        /// whole path spans about 75 degrees, far more than a telephoto holds, so the view pans along it (Mr. Vale's watch:
        /// "nobody came up your path") from here to <see cref="Bench"/>'s porch steps and door.
        /// </summary>
        public static readonly StagePoint BenchPanStart = new StagePoint(0f, 0f, EnvironmentLayout.SidewalkFrontZ - 0.5f);

        /// <summary>
        /// The pan's tilt below the horizon until the lift (degrees): with the bench shots' capped height, the frame's top
        /// stays under the far lane and the yards west of Pip's house, the path stays in the frame, and the frame's bottom
        /// passes over Mr. Vale's head beside the seat and the party table between the bench and the path.
        /// </summary>
        public const float PanTiltDegrees = 9.2f;

        /// <summary>
        /// The bench pan's eye height (metres) until the lift: Pip stands up on the seat to look, so the view goes over
        /// Mr. Vale beside her and the party table instead of through them (a seated eye sees the path behind them). She
        /// sits back down before the view lifts onto her porch (both are well to the side of it by then), so the hedge south
        /// of her house still hides the yards behind it.
        /// </summary>
        public const float BenchStandEyeHeight = 1.7f;

        /// <summary>The bench shots' height cap (degrees): about a 19.5:9 phone's, so a 4:3 screen shows no more sky.</summary>
        public const float BenchMaxVertical = 9.5f;

        /// <summary>A cap above any screen's own vertical angle for this width: the rest shot (<see cref="Bench"/>) has none.</summary>
        private const float UncappedVertical = 40f;

        /// <summary>
        /// The bench view <paramref name="t"/> of the way along its pan (0 the path's sidewalk end, 1 <see cref="Bench"/>):
        /// the same width from the same spot, Pip standing on the seat (she sits down near the end), the look moving along the path. It stays tipped down (the far lane and the yards west of
        /// Pip's house stay under the frame's top) until Pip's house is behind the path, then lifts to the porch and door.
        /// </summary>
        public static LanternShot BenchAt(float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            var a = BenchPanStart;
            var b = Bench.LookAt;
            float x = a.X + (b.X - a.X) * t, z = a.Z + (b.Z - a.Z) * t;
            float lift = t <= PanLiftFrom ? 0f : (t - PanLiftFrom) / (1f - PanLiftFrom);
            float sit = Math.Max(0f, Math.Min(1f, (t - PanSitFrom) / (PanLiftFrom - PanSitFrom)));
            var eye = new StagePoint(Bench.Eye.X, BenchStandEyeHeight + (Bench.Eye.Y - BenchStandEyeHeight) * sit, Bench.Eye.Z);
            float distance = (float)Math.Sqrt((x - eye.X) * (x - eye.X) + (z - eye.Z) * (z - eye.Z));
            float tipped = eye.Y - distance * (float)Math.Tan(PanTiltDegrees * Math.PI / 180.0);
            float y = tipped + (b.Y - tipped) * lift;
            return new LanternShot(Bench.Name, eye, new StagePoint(x, y, z), Bench.HalfWidthDegrees,
                BenchMaxVertical + (UncappedVertical - BenchMaxVertical) * lift);
        }

        /// <summary>How far along the pan Pip starts to sit back down (her eye is seated again by the lift).</summary>
        public const float PanSitFrom = 0.75f;

        /// <summary>How far along the pan the look starts to lift from the path to the porch.</summary>
        public const float PanLiftFrom = 0.9f;

        /// <summary>The bench pan sampled finely enough that every frame it passes through lies between two samples.</summary>
        public static IReadOnlyList<LanternShot> BenchPan { get; } = BuildPan(41);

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

        /// <summary>
        /// Mr. Vale's memory replay (the nonverbal layer): from the bench at a seated eye, on the owl house's front door. Its
        /// width is held at what a 4:3 screen shows through its old 45-degree lens, so a wide phone no longer sees west down
        /// to the side alley's mouth.
        /// </summary>
        public static readonly LanternShot ValeMemory = BuildValeMemory();

        /// <summary>
        /// Every held camera of the case the backyards must stay out of: the bench pan at each sample, Look up, the window
        /// view and Mr. Vale's memory replay.
        /// </summary>
        public static readonly IReadOnlyList<LanternShot> Checked = BuildChecked();

        private static IReadOnlyList<LanternShot> BuildPan(int samples)
        {
            var list = new List<LanternShot>(samples);
            for (int i = 0; i < samples; i++)
            {
                list.Add(BenchAt(i / (float)(samples - 1)));
            }

            return list;
        }

        private static IReadOnlyList<LanternShot> BuildChecked()
        {
            var list = new List<LanternShot>(BenchPan) { LookUp, WindowView, ValeMemory };
            return list;
        }

        private static LanternShot BuildValeMemory()
        {
            var seat = CaseStage.Find(CaseStage.PointBench).Position;
            var door = CaseStage.FrontDoor;
            return new LanternShot("vale_memory", new StagePoint(seat.X, CaseStage.BenchEyeHeight + 0.1f, seat.Z),
                new StagePoint(door.X, door.Y + 1.05f, door.Z - 0.12f), 29f);
        }

        private static LanternShot BuildBench()
        {
            var seat = LanternStage.Find(LanternStage.Bench).Position;
            return new LanternShot("bench", new StagePoint(seat.X, CaseStage.BenchEyeHeight, seat.Z),
                new StagePoint(1.3f, 0.55f, -14.2f), 9f);
        }
    }
}
