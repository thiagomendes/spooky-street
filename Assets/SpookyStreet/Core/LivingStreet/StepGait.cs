using System;

namespace SpookyStreet.Core.LivingStreet
{
    /// <summary>
    /// Legs for every move (owner, 2026-11-29, from the phone: "when Pip walks toward the walkers they seem to slide
    /// without moving their legs; only when she stops do they move their legs"). A walker's root can move for reasons its
    /// routine does not animate: it gives way to Pip (<see cref="GiveWay"/>: a standing walker keeps its room, a family
    /// parts), a walking group steps aside or slows for her, two walkers keep their spacing. This layer looks at how the
    /// shown root actually moves each step and makes the body walk it:
    /// <list type="bullet">
    /// <item>a root moving faster than <see cref="MovingSpeed"/> always plays real steps: the Walk cycle at the root's own
    /// ground speed (so the feet match it), or the clips' own WalkStart / WalkStop, whose travel the routine already
    /// moves; a standing clip (Idle, Talk, Wave, HoldPail...) never glides;</item>
    /// <item>a step the routine did not ask for (giving way) faster than <see cref="FaceSpeed"/> turns the walker toward
    /// where it is going, at <see cref="TurnRate"/>, and back to its routine's facing once it stands again (turning in
    /// place on a stepping turn, never a snap).</item>
    /// </list>
    /// It changes only what is shown (clip, speed, facing), never where anyone is, so the crowd's rules (spacing, doors,
    /// room for Pip) are untouched. Engine-free, one call per walker per fixed step.
    /// </summary>
    public static class StepGait
    {
        /// <summary>A root moving faster than this (m/s) must be stepping: a slow shuffle is still a step.</summary>
        public const float MovingSpeed = 0.12f;

        /// <summary>A give-way step faster than this (m/s) turns the walker toward it.</summary>
        public const float FaceSpeed = 0.3f;

        /// <summary>How fast a walker turns toward a step aside and back (degrees a second).</summary>
        public const float TurnRate = 420f;

        /// <summary>The Walk cycle never plays faster than this ground speed (a brisk step aside).</summary>
        public const float MaxStepSpeed = 2f;

        /// <summary>The facing offset still left that counts as a turn in place (degrees).</summary>
        public const float TurningLeft = 2f;

        /// <summary>True when the pose's clip moves the feet (the Walk cycle at a speed, or the start and stop clips).</summary>
        public static bool Steps(in WalkerPose pose) =>
            (pose.Clip == WalkerClip.Locomotion && pose.Speed > 0.05f) || pose.Clip == WalkerClip.WalkStart ||
            pose.Clip == WalkerClip.WalkStop;

        /// <summary>A walker's gait between steps: its facing offset and its smoothed motion.</summary>
        public struct State
        {
            /// <summary>Facing offset from the routine's own facing (degrees).</summary>
            public float Face;

            /// <summary>The root's ground velocity, smoothed over <see cref="Smoothing"/> (m/s).</summary>
            public float VX, VZ;

            /// <summary>The part of it the routine did not ask for (giving way), smoothed alike (m/s).</summary>
            public float EX, EZ;

            public float Pace => (float)Math.Sqrt(VX * VX + VZ * VZ);

            public float Extra => (float)Math.Sqrt(EX * EX + EZ * EZ);
        }

        /// <summary>
        /// Motion is smoothed over about this long (seconds): give-way pushes jitter from step to step, and the Walk
        /// cycle should follow the ground covered, not flicker between a stride and a stand.
        /// </summary>
        public const float Smoothing = 0.12f;

        /// <summary>
        /// The shown pose for one fixed step of <paramref name="dt"/>: <paramref name="pose"/> is where the walker is now
        /// (with its routine's clip and facing), (<paramref name="prevX"/>, <paramref name="prevZ"/>) where it was a step
        /// ago, and (<paramref name="routineX"/>, <paramref name="routineZ"/>) how far its routine alone moved it in that
        /// step (its walk along its path, its stride at a door). <paramref name="state"/> is kept between steps.
        /// </summary>
        public static WalkerPose Apply(WalkerPose pose, float prevX, float prevZ, float routineX, float routineZ,
            ref State state, float dt)
        {
            if (!(dt > 0f))
            {
                pose.Yaw = Wrap(pose.Yaw + state.Face);
                return pose;
            }

            float mx = pose.X - prevX, mz = pose.Z - prevZ;
            if (mx * mx + mz * mz > 0.25f)
            {
                // Half a metre in one step is a placement (a group set on its loop), not a step.
                mx = mz = routineX = routineZ = 0f;
            }

            float k = Math.Min(1f, dt / Smoothing);
            state.VX += (mx / dt - state.VX) * k;
            state.VZ += (mz / dt - state.VZ) * k;
            state.EX += ((mx - routineX) / dt - state.EX) * k;
            state.EZ += ((mz - routineZ) / dt - state.EZ) * k;
            float speed = Math.Max(state.Pace, (float)Math.Sqrt(mx * mx + mz * mz) / dt);
            float extra = state.Extra;
            bool moving = speed > MovingSpeed;
            if (moving)
            {
                bool startOrStop = pose.Clip == WalkerClip.WalkStart || pose.Clip == WalkerClip.WalkStop;
                if (!Steps(pose) || (startOrStop && extra > FaceSpeed))
                {
                    // A standing clip (or a start or stop clip pushed off its own travel): walk it.
                    pose.Clip = WalkerClip.Locomotion;
                    pose.ClipTime = 0f;
                    pose.Speed = Math.Min(speed, MaxStepSpeed);
                }
                else if (pose.Clip == WalkerClip.Locomotion && extra > MovingSpeed)
                {
                    // Walking and giving way at once: the cycle follows the ground actually covered.
                    pose.Speed = Math.Min(speed, MaxStepSpeed);
                }

                pose.Turning = false;
            }

            // Facing: toward a give-way step, back to the routine's own facing after.
            float target = 0f;
            if (moving && extra > FaceSpeed && state.Pace > FaceSpeed)
            {
                float heading = (float)(Math.Atan2(state.VX, state.VZ) * 180.0 / Math.PI);
                target = Delta(pose.Yaw, heading);
            }

            float turn = TurnRate * dt;
            float d = Delta(state.Face, target);
            state.Face = Math.Abs(d) <= turn ? target : state.Face + Math.Sign(d) * turn;
            if (!moving && Math.Abs(state.Face) > TurningLeft)
            {
                // A stepping turn back to its facing (the body walks it on the spot), then its own clip again.
                pose.Clip = WalkerClip.Locomotion;
                pose.ClipTime = 0f;
                pose.Speed = 0f;
                pose.Turning = true;
            }

            pose.Yaw = Wrap(pose.Yaw + state.Face);
            return pose;
        }

        /// <summary>Signed smallest angle from <paramref name="from"/> to <paramref name="to"/> (degrees, -180 to 180).</summary>
        public static float Delta(float from, float to)
        {
            float d = (to - from) % 360f;
            if (d > 180f)
            {
                d -= 360f;
            }
            else if (d < -180f)
            {
                d += 360f;
            }

            return d;
        }

        private static float Wrap(float yaw)
        {
            yaw %= 360f;
            return yaw < 0f ? yaw + 360f : yaw;
        }
    }
}
