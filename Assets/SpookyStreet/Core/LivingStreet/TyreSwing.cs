using System;

namespace SpookyStreet.Core.LivingStreet
{
    /// <summary>
    /// The tyre swing in Pip's backyard (docs/living-street-backyards.md): a damped pendulum about its rope's top, tilting
    /// in any direction (two small angles, about world x and z). It sways a little on its own in the night breeze, and when Pip
    /// runs into the tyre it swings away along her way and settles again: a response to the child, never a task. The tyre has
    /// no collider of its own (Pip is never carried or blocked by a moving thing); it moves out of her way.
    /// Deterministic and frame-rate independent (fixed sub-steps), frozen by a paused clock (dt 0), and pure, so Core tests
    /// prove the push, the cap and the settling; the runtime only turns the swing's pivot.
    /// </summary>
    public sealed class TyreSwing
    {
        /// <summary>Gravity over the rope (rad/s² per rad): the natural period is about 3 s.</summary>
        public const float Gravity = 9.81f;

        /// <summary>The swing settles: its amplitude halves in this many seconds.</summary>
        public const float HalfLife = 2.2f;

        /// <summary>The breeze's own sway (degrees) and its period (seconds); off with reduced motion.</summary>
        public const float BreezeDegrees = 2.5f;

        public const float BreezePeriod = 3.4f;

        /// <summary>Pip pushes the tyre when her centre comes this close to it (horizontal metres) below its top.</summary>
        public const float PushReach = 0.65f;

        /// <summary>The highest swing a push gives (degrees): the tyre never flies up.</summary>
        public const float MaxDegrees = 20f;

        /// <summary>A push adds this share of Pip's speed to the tyre's own (m/s per m/s).</summary>
        public const float PushShare = 0.55f;

        /// <summary>Seconds after a push before the next one counts (one bump is one push).</summary>
        public const float PushCooldown = 0.6f;

        private const float SubStep = 1f / 120f;

        private readonly float _length;
        private float _clock;
        private float _cooldown;
        private float _carry;

        public TyreSwing(float ropeLength)
        {
            _length = Math.Max(0.5f, ropeLength);
        }

        /// <summary>Tilt toward world +x (radians): the tyre moves +x by about Length × this.</summary>
        public float AngleX { get; private set; }

        /// <summary>Tilt toward world +z (radians).</summary>
        public float AngleZ { get; private set; }

        public float SpeedX { get; private set; }

        public float SpeedZ { get; private set; }

        /// <summary>Pushes taken so far (tests).</summary>
        public int Pushes { get; private set; }

        /// <summary>The breeze's sway is on (off for reduced motion).</summary>
        public bool Breeze { get; set; } = true;

        /// <summary>The swing's tilt in degrees from hanging straight (the pendulum's own plus the breeze's).</summary>
        public float Degrees => (float)(Math.Sqrt(AngleX * AngleX + AngleZ * AngleZ) * 180.0 / Math.PI);

        /// <summary>The breeze's tilt toward +x now (radians).</summary>
        public float BreezeAngle => Breeze ? (float)(BreezeDegrees * Math.PI / 180.0 * Math.Sin(2.0 * Math.PI * _clock / BreezePeriod)) : 0f;

        /// <summary>The tyre's centre offset from hanging straight (world metres, plan).</summary>
        public void Offset(out float dx, out float dz)
        {
            dx = (float)Math.Sin(AngleX + BreezeAngle) * _length;
            dz = (float)Math.Sin(AngleZ) * _length;
        }

        /// <summary>
        /// Advances by <paramref name="dt"/> (0 while paused). <paramref name="pipDx"/>, <paramref name="pipDz"/> is Pip's centre
        /// relative to the tyre's hanging centre, <paramref name="pipHeight"/> her feet relative to the tyre's top, and
        /// (<paramref name="pipVx"/>, <paramref name="pipVz"/>) her plan velocity: moving into the tyre within reach pushes it.
        /// </summary>
        public void Step(float dt, float pipDx, float pipDz, float pipHeight, float pipVx, float pipVz)
        {
            if (dt <= 0f)
            {
                return;
            }

            _cooldown = Math.Max(0f, _cooldown - dt);
            Offset(out float ox, out float oz);
            float rx = pipDx - ox;
            float rz = pipDz - oz;
            float d = (float)Math.Sqrt(rx * rx + rz * rz);
            float speed = (float)Math.Sqrt(pipVx * pipVx + pipVz * pipVz);
            bool toward = d > 1e-4f ? -(rx * pipVx + rz * pipVz) / d > 0.3f * speed : speed > 0.5f;
            if (_cooldown <= 0f && d < PushReach && pipHeight < 0.2f && speed > 0.8f && toward)
            {
                SpeedX += pipVx * PushShare / _length;
                SpeedZ += pipVz * PushShare / _length;
                _cooldown = PushCooldown;
                Pushes++;
            }

            _carry += dt;
            float damping = (float)(Math.Log(2.0) / HalfLife);
            while (_carry >= SubStep)
            {
                _carry -= SubStep;
                _clock += SubStep;
                float w2 = Gravity / _length;
                SpeedX += (-w2 * (float)Math.Sin(AngleX) - 2f * damping * SpeedX) * SubStep;
                SpeedZ += (-w2 * (float)Math.Sin(AngleZ) - 2f * damping * SpeedZ) * SubStep;
                AngleX += SpeedX * SubStep;
                AngleZ += SpeedZ * SubStep;
                Cap();
            }
        }

        private void Cap()
        {
            float max = (float)(MaxDegrees * Math.PI / 180.0);
            float a = (float)Math.Sqrt(AngleX * AngleX + AngleZ * AngleZ);
            if (a > max)
            {
                // At the cap the tyre stops climbing: the outward part of its speed goes.
                float ux = AngleX / a;
                float uz = AngleZ / a;
                AngleX = ux * max;
                AngleZ = uz * max;
                float outward = SpeedX * ux + SpeedZ * uz;
                if (outward > 0f)
                {
                    SpeedX -= outward * ux;
                    SpeedZ -= outward * uz;
                }
            }
        }
    }
}
