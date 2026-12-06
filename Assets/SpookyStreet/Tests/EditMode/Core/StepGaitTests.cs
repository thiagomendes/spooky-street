using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.LivingStreet;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// Legs for every move (owner, 2026-11-29: "when Pip walks toward the walkers they seem to slide without moving their
    /// legs; only when she stops do they move their legs"). <see cref="StepGait"/> on its own, and the whole crowd with the
    /// Lantern Walk while Pip walks into walkers and stands among them: whenever a walker's root moves, its pose steps.
    /// The view's own side (detail tiers, the bodies' feet) is measured in PlayMode (<c>CrowdStepsPlayTests</c>).
    /// </summary>
    public class StepGaitTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void AStandingWalkerPushedAsideWalksItFacingTheStepAndTurnsBack()
        {
            var state = new StepGait.State();
            var pose = new WalkerPose { X = 0f, Z = 0f, Yaw = 0f, Clip = WalkerClip.Talk, ClipTime = 1f };
            float lastYaw = 0f, firstSpeed = -1f;
            // Pushed to its right (+x) at 1 m/s for half a second, its routine standing still.
            for (int i = 0; i < 30; i++)
            {
                var next = pose;
                next.X = pose.X + 1f * Dt;
                var shown = StepGait.Apply(next, pose.X, pose.Z, 0f, 0f, ref state, Dt);
                Assert.AreEqual(WalkerClip.Locomotion, shown.Clip, "a push is walked, never glided in Talk");
                Assert.Greater(shown.Speed, StepGait.MovingSpeed);
                Assert.LessOrEqual(Math.Abs(StepGait.Delta(lastYaw, shown.Yaw)), StepGait.TurnRate * Dt + 1e-3f, "turns, never snaps");
                firstSpeed = firstSpeed < 0f ? shown.Speed : firstSpeed;
                lastYaw = shown.Yaw;
                pose = next;
            }

            Assert.AreEqual(90f, lastYaw, 1f, "it faces the way it steps");
            var end = StepGait.Apply(pose, pose.X - Dt, pose.Z, 0f, 0f, ref state, Dt);
            Assert.AreEqual(1f, end.Speed, 0.05f, "the Walk cycle at the ground actually covered");

            // Then it stands: it turns back to its routine's facing on a stepping turn, then plays its own clip again.
            bool turned = false;
            for (int i = 0; i < 90; i++)
            {
                var shown = StepGait.Apply(pose, pose.X, pose.Z, 0f, 0f, ref state, Dt);
                Assert.LessOrEqual(Math.Abs(StepGait.Delta(lastYaw, shown.Yaw)), StepGait.TurnRate * Dt + 1e-3f);
                turned |= shown.Turning;
                lastYaw = shown.Yaw;
            }

            Assert.IsTrue(turned, "the turn back is a stepping turn");
            var still = StepGait.Apply(pose, pose.X, pose.Z, 0f, 0f, ref state, Dt);
            Assert.AreEqual(0f, still.Yaw, 1e-3f);
            Assert.AreEqual(WalkerClip.Talk, still.Clip, "and its own clip once it faces its way again");
        }

        [Test]
        public void ARoutineWalkKeepsItsOwnPaceAndFacing()
        {
            // Walking along its path at the Walk clip's pace, nobody in its way: nothing changes.
            var state = new StepGait.State();
            for (int i = 0; i < 60; i++)
            {
                var pose = new WalkerPose { X = 0f, Z = (i + 1) * 1.17f * Dt, Yaw = 0f, Clip = WalkerClip.Locomotion, Speed = 1.17f };
                var shown = StepGait.Apply(pose, 0f, i * 1.17f * Dt, 0f, 1.17f * Dt, ref state, Dt);
                Assert.AreEqual(1.17f, shown.Speed, 1e-5f);
                Assert.AreEqual(0f, shown.Yaw, 1e-5f);
                Assert.IsFalse(shown.Turning);
            }
        }

        [Test]
        public void AWalkerOnTheMoveIsNeverAGlidingStandeeUnderAnyBudget()
        {
            // The low tier animates four walkers in view; the fifth one walking at 6 m (CI run 47595396683, the Low
            // budget's play test: the candy-corn grandchild glided at 1.17 m/s as a standee) must step at 15 Hz instead.
            var distances = new[] { 2f, 3f, 4f, 5f, 6f, 7f, 14f, 25f };
            var view = Enumerable.Repeat(true, 8).ToArray();
            var stepping = new[] { true, true, false, true, true, false, true, true };
            var result = new WalkerDetail[8];
            var order = new int[8];
            foreach (var tier in new[] { CrowdTier.Low, CrowdTier.Medium, CrowdTier.High })
            {
                CrowdBudget.For(tier).Decide(distances, view, result, order, stepping);
                for (int i = 0; i < 8; i++)
                {
                    if (stepping[i] && distances[i] <= CrowdBudget.StandeeDistance)
                    {
                        Assert.That(result[i], Is.EqualTo(WalkerDetail.Full).Or.EqualTo(WalkerDetail.Reduced),
                            $"{tier}: the walker at {distances[i]} m moves, so it animates");
                    }
                }

                if (tier == CrowdTier.Low)
                {
                    Assert.AreEqual(WalkerDetail.Standee, result[5], "a standing walker past the cap is still a standee");
                    Assert.AreEqual(WalkerDetail.Reduced, result[4], "the fifth walker, moving, steps at 15 Hz");
                }

                Assert.AreEqual(WalkerDetail.Standee, result[7], $"{tier}: beyond 18 m a walker is a standee, moving or not");
                int full = result.Count(r => r == WalkerDetail.Full);
                Assert.LessOrEqual(full, CrowdBudget.For(tier).AnimatedInView, "every-frame animation stays within the tier's cap");
            }

            // Without the stepping list the budget is the one it always was.
            CrowdBudget.For(CrowdTier.Low).Decide(distances, view, result, order);
            Assert.AreEqual(WalkerDetail.Standee, result[4]);
        }

        /// <summary>One window of a walker's shown poses: where it went and what its legs did.</summary>
        private sealed class Track
        {
            public float Root, Time, Speed, AwayFor;
            public int Frames, NotStepping, Walking;
            public WalkerPose Last;
            public bool Started;
            public System.Text.StringBuilder Log = new System.Text.StringBuilder();
        }

        [Test]
        public void WalkersStepWheneverTheyMoveWhilePipWalksIntoThemAndStands()
        {
            var crowd = new CrowdClock();
            var walk = new LanternWalkClock();
            walk.SetLanterns(LanternWalkLayout.ChildRecipes.Count);
            var crossing = new HashSet<string>();
            int n = crowd.WalkerCount + walk.WalkerCount;
            var tracks = Enumerable.Range(0, n).Select(_ => new Track()).ToArray();
            var rng = new Random(7);
            float px = 30f, pz = -3f, hold = 0f;
            int target = -1, windows = 0, moving = 0, faced = 0, facedWindows = 0;
            var sliding = new List<string>();
            WalkerPose PoseOf(int i) => i < crowd.WalkerCount ? crowd.ShownPoses[i] : walk.Poses[i - crowd.WalkerCount];
            for (int frame = 0; frame < 60 * 60 * 8; frame++)
            {
                if (frame % 30 == 0)
                {
                    walk.DoorsCrossedSoon(crossing);
                }

                // Pip picks a walker, walks into it at a child's pace, stands a while beside it, and picks another.
                if (target < 0 || hold > 2f)
                {
                    hold = 0f;
                    do
                    {
                        target = rng.Next(n);
                    }
                    while (target >= crowd.WalkerCount && !walk.IsActive(target - crowd.WalkerCount));
                }

                var tp = PoseOf(target);
                float dx = tp.X - px, dz = tp.Z - pz, d = (float)Math.Sqrt(dx * dx + dz * dz);
                bool walking = d > 0.55f && d < 30f;
                float hx = walking ? dx / d : 0f, hz = walking ? dz / d : 0f;
                if (walking)
                {
                    float step = Math.Min(2.2f * Dt, d - 0.55f);
                    px += hx * step;
                    pz += hz * step;
                }
                else
                {
                    hold += Dt;
                    target = d >= 30f ? -1 : target;
                }

                crowd.Advance(Dt, new CrowdInputs
                {
                    PipX = px, PipZ = pz, PipOutside = true, CaseOpen = true, WalkCrosses = crossing.Contains,
                    PipHeadingX = hx, PipHeadingZ = hz, PipWalking = walking,
                });
                walk.Advance(Dt, new LanternWalkInputs { PipX = px, PipZ = pz, PipOutside = true, PipVX = hx * 2.2f, PipVZ = hz * 2.2f });
                for (int i = 0; i < n; i++)
                {
                    if (i >= crowd.WalkerCount && !walk.IsActive(i - crowd.WalkerCount))
                    {
                        continue;
                    }

                    var p = PoseOf(i);
                    var t = tracks[i];
                    if (t.Started)
                    {
                        t.Root += (float)Math.Sqrt((p.X - t.Last.X) * (p.X - t.Last.X) + (p.Z - t.Last.Z) * (p.Z - t.Last.Z));
                        t.Time += Dt;
                        t.Frames++;
                        // A frame whose root moves while neither it nor the frame before steps (the shown position trails the
                        // fixed step by up to one frame, the clip does not).
                        float frameSpeed = (float)Math.Sqrt((p.X - t.Last.X) * (p.X - t.Last.X) + (p.Z - t.Last.Z) * (p.Z - t.Last.Z)) / Dt;
                        t.NotStepping += frameSpeed > 0.2f && !StepGait.Steps(p) && !StepGait.Steps(t.Last) ? 1 : 0;
                        t.Speed += p.Clip == WalkerClip.Locomotion ? p.Speed : 0f;
                        t.Walking += p.Clip == WalkerClip.Locomotion ? 1 : 0;
                        t.Log.Append($" {Math.Sqrt((p.X - t.Last.X) * (p.X - t.Last.X) + (p.Z - t.Last.Z) * (p.Z - t.Last.Z)) / Dt:F2}{p.Clip.ToString()[0]}{p.Speed:F2}");
                    }

                    // A step aside held for a moment (the turn toward it takes a fifth of a second) faces the way it goes.
                    float away = i < crowd.WalkerCount ? crowd.GivingWay(i) : walk.GivingWay(i - crowd.WalkerCount);
                    t.AwayFor = away > 0.6f ? t.AwayFor + Dt : 0f;
                    if (t.Started && t.AwayFor > 0.3f)
                    {
                        float vx = p.X - t.Last.X, vz = p.Z - t.Last.Z;
                        if (vx * vx + vz * vz > (0.6f * Dt) * (0.6f * Dt))
                        {
                            facedWindows++;
                            float heading = (float)(Math.Atan2(vx, vz) * 180.0 / Math.PI);
                            faced += Math.Abs(StepGait.Delta(p.Yaw, heading)) < 60f ? 1 : 0;
                        }
                    }

                    t.Last = p;
                    t.Started = true;
                    if (t.Time >= 0.25f - 1e-4f)
                    {
                        windows++;
                        float speed = t.Root / t.Time;
                        if (speed > 0.2f)
                        {
                            moving++;
                            float legs = t.Speed / Math.Max(1, t.Walking);
                            if (t.NotStepping > 0 || (t.Walking == t.Frames && legs < 0.5f * speed))
                            {
                                sliding.Add($"walker {i} at ({p.X:F1}, {p.Z:F1}): root {speed:F2} m/s, {t.NotStepping} of {t.Frames} frames not stepping, " +
                                            $"clip {p.Clip}, speed {p.Speed:F2}:" + t.Log);
                            }
                        }

                        t.Root = t.Time = t.Speed = 0f;
                        t.Frames = t.NotStepping = t.Walking = 0;
                        t.Log.Clear();
                    }
                }
            }

            TestContext.WriteLine($"{windows} windows of 0.25 s, {moving} moving, {sliding.Count} sliding; a step aside faced its way in " +
                                  $"{faced} of {facedWindows} frames");
            foreach (string s in sliding.Take(20))
            {
                TestContext.WriteLine(s);
            }

            Assert.Greater(moving, 1000, "Pip met plenty of moving walkers");
            Assert.Greater(facedWindows, 100, "and plenty of them stepped aside for her");
            Assert.IsEmpty(sliding, "a walker's root moves while its pose does not step");
            // (Measured 90 %: the rest are pushes that change direction faster than a child turns.)
            Assert.Greater(faced, 0.85f * facedWindows, "a step aside faces where it goes");
        }
    }
}
