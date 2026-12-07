using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Audio;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Crowd;
using SpookyStreet.Core.Localization;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.Street;
using SpookyStreet.Core.World;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// The Lantern Walk (docs/living-street.md §4.3; docs/living-street-lantern-walk.md): a loop of about two minutes
    /// through the parts of the street that exist, clear of the case; the clock the same at 30 and 60 fps; Pip joining
    /// and stepping out on any lap with no steering test; the end cheer and the saved spot; lanterns from the street's
    /// solved cases (stamp data, never display text); the crowd's sound under the mystery.
    /// </summary>
    public class LanternWalkTests
    {
        private static LanternWalkInputs Away => new LanternWalkInputs { PipX = 0f, PipZ = -40f, PipOutside = true };

        private static LanternWalkInputs At(float x, float z) => new LanternWalkInputs { PipX = x, PipZ = z, PipOutside = true };

        private static LanternWalkInputs Walking(float x, float z, float vx, float vz) =>
            new LanternWalkInputs { PipX = x, PipZ = z, PipOutside = true, PipVX = vx, PipVZ = vz };

        // ------------------------------------------------------------------------------------------- the loop

        [Test]
        public void TheLoopTakesAboutTwoMinutesAndClosesWhereItStarts()
        {
            var route = LanternWalkLayout.Route;
            var clock = new LanternWalkClock();
            TestContext.WriteLine($"loop {route.Length:F1} m, walking {clock.WalkSeconds:F1} s of a {LanternWalkClock.LapSeconds} s lap");
            Assert.AreEqual(120f, LanternWalkClock.LapSeconds, "a loop of about two minutes (§4.3)");
            Assert.That(clock.WalkSeconds, Is.InRange(55f, 100f), "most of the lap is walking");
            Assert.That(LanternWalkClock.LapSeconds - clock.WalkSeconds - LanternWalkClock.CheerSeconds, Is.InRange(10f, 60f),
                "a gathering long enough to join, short enough that the line soon walks again");
            route.At(0f, out float x0, out float z0, out _, out _);
            route.At(route.Length - 1e-3f, out float x1, out float z1, out _, out _);
            Assert.AreEqual(LanternWalkLayout.StartX, x0, 1e-3f);
            Assert.AreEqual(LanternWalkLayout.StartZ, z0, 1e-3f);
            Assert.AreEqual(x0, x1, 0.01f);
            Assert.AreEqual(z0, z1, 0.01f);
            CollectionAssert.AreEquivalent(new[] { LanternWalkLayout.AreaGreen, LanternWalkLayout.AreaEastLane, LanternWalkLayout.AreaHeartEdge },
                route.Sections.Select(s => s.Area).Distinct(), "through the Green, the east lane and the heart's edge");
            Assert.AreEqual(1, route.Stops.Count, "one pause: lanterns high at the heart's edge");
        }

        [Test]
        public void TheLoopKeepsClearOfTheCaseTheHeartAndEveryObstacle()
        {
            float closestClue = float.MaxValue, closestObstacle = float.MaxValue, closestTable = float.MaxValue;
            foreach (var p in LanternWalkLayout.Route.Samples(0.1f))
            {
                Assert.IsFalse(LivingStreetLayout.InHeart(p.X, p.Z), $"({p.X:F2}, {p.Z:F2}) is in the case block (D34's cap)");
                Assert.IsTrue(LivingStreetLayout.InEastLane(p.X, p.Z), $"({p.X:F2}, {p.Z:F2}) is on the east lane or the Green");
                Assert.IsTrue(CollisionRules.InsideWalls(p.X, p.Z, 0.3f), $"({p.X:F2}, {p.Z:F2}) leaves the street");
                // Case 01 "Lantern": the walk passes its lantern table, a clue until the stamp, and Nana Pearl's door on the
                // east lane (1.5 m kept from both, §3.4 rule 3).
                closestClue = Math.Min(closestClue, LanternWorld.ClueDistance(p.X, p.Z, out _, LanternWorld.OnTheLane));
                closestTable = Math.Min(closestTable, LivingStreetRules.ClueDistance(p.X, p.Z, out _));
                float clearance = StreetObstacles.Clearance(p.X, p.Z, out string what);
                Assert.GreaterOrEqual(clearance, 0.45f, $"({p.X:F2}, {p.Z:F2}) passes too close to {what}");
                closestObstacle = Math.Min(closestObstacle, clearance);
                // The line never walks over a door's stoop or the table (while Pip walks in it, Step out is her only prompt).
                foreach (var door in LivingStreetLayout.Doors)
                {
                    float d = (float)Math.Sqrt((door.StandX - p.X) * (door.StandX - p.X) + (door.StandZ - p.Z) * (door.StandZ - p.Z));
                    Assert.Greater(d, 0.9f, $"({p.X:F2}, {p.Z:F2}) walks over {door.Id}'s stoop ({d:F2} m)");
                }

                Assert.IsFalse(LivingStreetLayout.TableInReach(p.X, p.Z), $"({p.X:F2}, {p.Z:F2}) passes the lantern table");
                Assert.IsFalse(LivingStreetLayout.TreatInReach(p.X, p.Z));
            }

            TestContext.WriteLine($"closest a walk comes to a case target {closestClue:F1} m, to an obstacle {closestObstacle:F2} m");
            Assert.Greater(closestClue, 10f, "far from every case target (§3.4 rule 3)");
            Assert.GreaterOrEqual(closestTable, LivingStreetRules.ClueClearance, "clear of the lantern table and Nana Pearl's door");
        }

        [Test]
        public void NoStandingWalkerFacesAHintArea()
        {
            var clock = new LanternWalkClock();
            clock.SetLanterns(LanternWalkLayout.ChildRecipes.Count);
            for (int step = 0; step < 60 * 120; step += 6)
            {
                clock.Advance(0.1f, Away);
                if (clock.Phase == LanternWalkPhase.Walking)
                {
                    continue;
                }

                for (int i = 0; i < clock.WalkerCount; i++)
                {
                    var p = clock.Poses[i];
                    Assert.IsFalse(LivingStreetRules.GazeMeetsHintArea(p.X, p.Z, p.Yaw, LivingStreetRules.GlanceReach, out string area),
                        $"walker {i} standing at ({p.X:F1}, {p.Z:F1}) faces the {area} hint area");
                }
            }
        }

        [Test]
        public void ANewAreaJoinsTheLoopAsData()
        {
            // The west lane (built in parallel) joins as a section after the heart's edge; here a stand-in loop on the lane.
            var extra = new LanternWalkSection("test_extra", "test", new[] { (24.0f, 0.0f), (25.0f, 0.6f) });
            var longer = LanternWalkLayout.Route.With(extra, LanternWalkLayout.HeartEdge);
            Assert.AreEqual(LanternWalkLayout.Route.Sections.Count + 1, longer.Sections.Count);
            Assert.AreEqual("test_extra", longer.Sections[2].Id);
            Assert.Greater(longer.Length, LanternWalkLayout.Route.Length - 1f);
            Assert.DoesNotThrow(() => new LanternWalkClock(longer));
            Assert.Throws<ArgumentException>(() => LanternWalkLayout.Route.With(extra, "nowhere"));
        }

        // ------------------------------------------------------------------------------------------- the clock

        [Test]
        public void TheWalkIsTheSameAtThirtyAndSixtyFramesPerSecond()
        {
            var a = new LanternWalkClock();
            var b = new LanternWalkClock();
            var ea = new List<LanternWalkEvent>();
            var eb = new List<LanternWalkEvent>();
            float pipX = 30f, pipZ = 0f;
            for (int i = 0; i < 30 * 400; i++)
            {
                if (i == 30 * 50)
                {
                    a.Join(ea);
                    b.Join(eb);
                }

                if (i == 30 * 230)
                {
                    a.Leave(ea);
                    b.Leave(eb);
                }

                a.Advance(1f / 30f, At(pipX, pipZ), ea);
                b.Advance(1f / 60f, At(pipX, pipZ), eb);
                b.Advance(1f / 60f, At(pipX, pipZ), eb);
            }

            for (int w = 0; w < a.WalkerCount; w++)
            {
                Assert.AreEqual(a.Poses[w].X, b.Poses[w].X, 1e-3f, "walker " + w);
                Assert.AreEqual(a.Poses[w].Z, b.Poses[w].Z, 1e-3f, "walker " + w);
            }

            CollectionAssert.AreEqual(ea.Select(e => e.ToString()), eb.Select(e => e.ToString()), "the same events in the same order");
            Assert.AreEqual(4, ea.Count(e => e.Kind == LanternWalkEventKind.LapStarted), "laps at 0, 120, 240 and 360 s");

            // Frozen (a cutscene) and paused (dt 0) change nothing.
            var before = a.Poses.Select(p => (p.X, p.Z)).ToArray();
            var frozen = Away;
            frozen.Frozen = true;
            a.Advance(5f, frozen);
            a.Advance(0f, Away);
            CollectionAssert.AreEqual(before, a.Poses.Select(p => (p.X, p.Z)).ToArray());
        }

        [Test]
        public void EachLapWalksOffCheersAndGathersWithNobodyOverlapping()
        {
            var clock = new LanternWalkClock();
            clock.SetLanterns(LanternWalkLayout.ChildRecipes.Count);
            var events = new List<LanternWalkEvent>();
            var phases = new HashSet<LanternWalkPhase>();
            float closest = float.MaxValue, fastest = 0f;
            for (int i = 0; i < 60 * 230; i++)
            {
                clock.Advance(1f / 60f, Away, events);
                phases.Add(clock.Phase);
                fastest = Math.Max(fastest, clock.LeaderSpeed);
                for (int a = 0; a < clock.WalkerCount; a++)
                {
                    for (int b = a + 1; b < clock.WalkerCount; b++)
                    {
                        float d = Dist(clock.Poses[a], clock.Poses[b]);
                        closest = Math.Min(closest, d);
                    }
                }
            }

            TestContext.WriteLine($"closest two walkers {closest:F2} m, fastest {fastest:F2} m/s");
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(LanternWalkPhase)), phases);
            Assert.GreaterOrEqual(closest, 0.85f, "nobody overlaps in the line");
            Assert.LessOrEqual(fastest, LanternWalkClock.Speed + 1e-3f, "nice and slow");
            Assert.AreEqual(2, events.Count(e => e.Kind == LanternWalkEventKind.Cheer));
            Assert.AreEqual(2, events.Count(e => e.Kind == LanternWalkEventKind.LanternsHigh));
            Assert.IsFalse(events.Any(e => e.Kind == LanternWalkEventKind.PipFinishedWalk), "Pip was not in the line");
        }

        [Test]
        public void StartsAndStopsEaseInAndOut()
        {
            var clock = new LanternWalkClock();
            float last = 0f, biggest = 0f;
            for (float t = 0f; t < LanternWalkClock.LapSeconds; t += 1f / 60f)
            {
                clock.Timeline(t, out _, out float speed, out _, out _);
                biggest = Math.Max(biggest, Math.Abs(speed - last));
                last = speed;
            }

            Assert.Less(biggest, LanternWalkClock.Speed / LanternWalkClock.Ramp / 60f + 1e-3f, "no jump in speed: every start and stop is ramped");
        }

        // ------------------------------------------------------------------------------------------- Pip

        /// <summary>Pip as her motor moves her: toward the stick's velocity, at most this acceleration.</summary>
        private sealed class PipSim
        {
            public float X, Z, Vx, Vz;
            public const float MaxSpeed = 4f;
            public const float Accel = 12f;

            public void Step(LanternWalkClock clock, float dt)
            {
                clock.PipSpot(out float sx, out float sz, out _, out float svx, out float svz);
                LanternWalkFollow.Steer(X, Z, sx, sz, svx, svz, MaxSpeed, out float mx, out float mz);
                float tx = mx * MaxSpeed, tz = mz * MaxSpeed;
                float dx = tx - Vx, dz = tz - Vz;
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                float max = Accel * dt;
                if (d > max)
                {
                    dx *= max / d;
                    dz *= max / d;
                }

                Vx += dx;
                Vz += dz;
                X += Vx * dt;
                Z += Vz * dt;
            }

            public float Error(LanternWalkClock clock)
            {
                clock.PipSpot(out float sx, out float sz, out _, out _, out _);
                return (float)Math.Sqrt((sx - X) * (sx - X) + (sz - Z) * (sz - Z));
            }
        }

        [Test]
        public void PipJoinsAndStepsOutOnAnyLapAndKeepsHerPlaceWithoutSteering([Values(30, 60)] int fps)
        {
            float dt = 1f / fps;
            var clock = new LanternWalkClock();
            var events = new List<LanternWalkEvent>();
            // Join at a different moment of each lap (gathering, walking, lanterns high, walking home) and step out later.
            float[] joinAt = { 5f, 130f + 20f, 240f + 50f, 360f + 70f };
            var pip = new PipSim { X = 30f, Z = 0.2f };
            int joined = 0, left = 0;
            float worstCruise = 0f;
            int blocked = 0, inPlace = 0;
            double time = 0;
            for (int i = 0; i < fps * 600; i++)
            {
                time += dt;
                int lap = (int)(time / LanternWalkClock.LapSeconds);
                float inLap = (float)(time - lap * LanternWalkClock.LapSeconds);
                if (lap < joinAt.Length && !clock.PipInLine && Math.Abs(time - joinAt[lap]) < dt * 0.5)
                {
                    Assert.IsTrue(clock.Join(events), "lap " + lap);
                    joined++;
                }

                if (clock.PipInLine && inLap > 112f)
                {
                    Assert.IsTrue(clock.Leave(events));
                    left++;
                    pip.X = 32f; // she walks off the walk's way (and joins from there next lap)
                    pip.Z = -7.5f;
                    pip.Vx = pip.Vz = 0f;
                }

                if (clock.PipInLine)
                {
                    pip.Step(clock, dt);
                }

                clock.Advance(dt, At(pip.X, pip.Z), events);
                // In her place (not while she trots in from afar beside the line), the camera behind her sees her clear.
                if (clock.PipInLine && pip.Error(clock) < 0.5f)
                {
                    inPlace++;
                    blocked += LanternWalkFollow.CameraLineBlocked(clock, pip.X, pip.Z) ? 1 : 0;
                }

                if (clock.PipInLine && clock.Phase == LanternWalkPhase.Walking && clock.LeaderSpeed >= LanternWalkClock.Speed - 1e-3f &&
                    SinceLastJoin(time, joinAt) > 8f)
                {
                    worstCruise = Math.Max(worstCruise, pip.Error(clock));
                }
            }

            TestContext.WriteLine($"{fps} fps: joined {joined}, left {left}, worst gap to her spot while walking {worstCruise:F2} m; " +
                                  $"frames with a walker between the play camera and Pip: {blocked} of {inPlace} in her place");
            Assert.Greater(inPlace, fps * 200, "she walked most of four laps in her place");
            Assert.AreEqual(0, blocked, "nobody walks between the camera behind Pip and her");
            Assert.AreEqual(4, joined, "she can join on every lap, in every phase");
            Assert.AreEqual(4, left, "and step out");
            Assert.Less(worstCruise, 0.35f, "she keeps her place in the line with no steering at all");
            Assert.Greater(events.Count(e => e.Kind == LanternWalkEventKind.PipFinishedWalk), 0);
        }

        private static float SinceLastJoin(double time, float[] joins)
        {
            float best = float.MaxValue;
            foreach (float j in joins)
            {
                if (time >= j)
                {
                    best = Math.Min(best, (float)(time - j));
                }
            }

            return best;
        }

        [Test]
        public void WalkingUpToHerSpotJoinsAndSteppingOutNeedsAWalkAwayFirst()
        {
            var clock = new LanternWalkClock();
            var events = new List<LanternWalkEvent>();
            clock.Advance(1f, Away, events);
            Assert.AreEqual(LanternWalkPhase.Walking, clock.Phase);
            clock.Advance(20f, Away, events); // walking down the lane
            clock.PipSpot(out float sx, out float sz, out _, out _, out _);
            Assert.IsFalse(clock.PipInLine);
            Assert.IsTrue(clock.JoinOffered(sx + 1.5f, sz), "the Join prompt shows near the line");
            Assert.IsFalse(clock.JoinOffered(sx + 8f, sz + 8f));
            clock.Advance(1f / 60f, At(sx + 0.3f, sz), events);
            Assert.IsFalse(clock.PipInLine, "the line passing a Pip who stands still does not pull her in");
            clock.PipSpot(out sx, out sz, out _, out _, out _);
            clock.Advance(1f / 60f, Walking(sx + 0.3f, sz, -1.2f, 0f), events);
            Assert.IsTrue(clock.PipInLine, "walking up to her spot joins her");
            Assert.AreEqual(LanternWalkEventKind.PipJoined, events.Last().Kind);
            Assert.IsFalse(clock.JoinOffered(sx, sz), "no Join prompt while she is in the line");

            Assert.IsTrue(clock.Leave(events));
            clock.PipSpot(out sx, out sz, out _, out _, out _);
            clock.Advance(1f / 60f, Walking(sx, sz, 1f, 0f), events);
            Assert.IsFalse(clock.PipInLine, "walking on her spot right after stepping out does not pull her back in");
            clock.Advance(1f / 60f, At(sx + 5f, sz + 5f), events);
            clock.PipSpot(out sx, out sz, out _, out float svx, out float svz);
            clock.Advance(1f / 60f, Walking(sx - svx * 0.3f, sz - svz * 0.3f, svx * 1.5f, svz * 1.5f), events);
            Assert.IsTrue(clock.PipInLine, "after walking away, walking up behind her spot joins again");

            var indoors = At(sx, sz);
            indoors.PipOutside = false;
            var other = new LanternWalkClock();
            other.Advance(21f, Away);
            other.PipSpot(out sx, out sz, out _, out _, out _);
            indoors.PipX = sx;
            indoors.PipZ = sz;
            other.Advance(1f / 60f, indoors);
            Assert.IsFalse(other.PipInLine, "never from indoors");
        }

        [Test]
        public void InTheLineTheCameraEasesRoundBehindPipAtTheLinesSlowPace()
        {
            // The line walks under the orbit's "moving" speed and stands at the start: without keep-behind the camera
            // would never recenter, and could sit in front of Pip looking through the children ahead of her.
            var tuning = new SpookyStreet.Core.Movement.CameraOrbitTuning();
            var kept = new SpookyStreet.Core.Movement.CameraOrbitModel(tuning, 90f);
            var free = new SpookyStreet.Core.Movement.CameraOrbitModel(tuning, 90f);
            const float heading = 270f; // she walks west; both cameras start in front of her
            foreach (float speed in new[] { LanternWalkClock.Speed, 0f })
            {
                Assert.GreaterOrEqual(kept.RecenterSpeedInput(speed, true), tuning.MovingSpeed);
                Assert.AreEqual(speed, free.RecenterSpeedInput(speed, false));
            }

            for (int i = 0; i < 60 * 6; i++)
            {
                kept.Tick(1f / 60f, kept.RecenterSpeedInput(LanternWalkClock.Speed, true), heading);
                free.Tick(1f / 60f, free.RecenterSpeedInput(LanternWalkClock.Speed, false), heading);
            }

            float keptGap = Math.Abs(SpookyStreet.Core.Movement.CameraOrbitModel.DeltaAngle(kept.Yaw, heading));
            float freeGap = Math.Abs(SpookyStreet.Core.Movement.CameraOrbitModel.DeltaAngle(free.Yaw, heading));
            TestContext.WriteLine($"after 6 s at the line's pace: kept behind {keptGap:F1} deg off, without {freeGap:F1} deg off");
            Assert.LessOrEqual(keptGap, tuning.RecenterDeadZone + 0.5f, "the camera is behind her");
            Assert.Greater(freeGap, 90f, "without it the camera would have stayed in front");
        }

        [Test]
        public void TheStickStepsHerOutOnlyAfterItCameBackToRest()
        {
            var gesture = new StepOutGesture();
            gesture.Reset();
            for (int i = 0; i < 120; i++)
            {
                Assert.IsFalse(gesture.Update(1f, 1f / 60f), "the push she walked up with does not count");
            }

            Assert.IsFalse(gesture.Update(0f, 1f / 60f));
            Assert.IsFalse(gesture.Update(0.4f, 0.5f), "a nudge is not a step out");
            Assert.IsFalse(gesture.Update(0.9f, 0.1f));
            Assert.IsFalse(gesture.Update(0.9f, 0.1f));
            Assert.IsTrue(gesture.Update(0.9f, 0.15f), "a clear push walks her out");
            Assert.IsFalse(gesture.Update(0.9f, 0.5f), "and it re-arms only after the stick rests");
        }

        [Test]
        public void TheEndCheerSavesHerASpotAndTheChildrenWaveAfterwards()
        {
            var clock = new LanternWalkClock();
            var events = new List<LanternWalkEvent>();
            clock.Advance(1f / 60f, Away, events);
            Assert.AreEqual(4 * LanternWalkClock.Spacing, clock.SpotBack, 1e-4f, "before her first walk her spot is the end of the line");
            Assert.IsTrue(clock.Join(events));
            var pip = new PipSim();
            clock.PipSpot(out pip.X, out pip.Z, out _, out _, out _);
            while (clock.Phase != LanternWalkPhase.Gathering || clock.LapTime < 110f)
            {
                pip.Step(clock, 1f / 60f);
                clock.Advance(1f / 60f, At(pip.X, pip.Z), events);
            }

            var finished = events.Single(e => e.Kind == LanternWalkEventKind.PipFinishedWalk);
            Assert.IsTrue(finished.FirstWalk);
            Assert.AreEqual(LanternWalkRules.LineForEvent(LanternWalkEventKind.PipFinishedWalk, true), LocalizationKeys.LanternWalk.YourSpot);
            Assert.IsTrue(clock.HasWalked);
            Assert.AreEqual(4 * LanternWalkClock.Spacing, clock.SpotBack, 1e-4f, "her spot stays the end of the line");
            Assert.IsFalse(events.Any(e => e.Kind == LanternWalkEventKind.Wave), "nobody waves while she walks with them");
            clock.Leave(events);

            // She walks away and comes back to the gathered line: Amara says the spot is saved, the children wave.
            clock.Advance(1f / 60f, Away, events);
            var line = clock.Poses[2];
            for (int i = 0; i < 30; i++)
            {
                clock.Advance(1f / 60f, At(line.X + 3.5f, line.Z + 0.5f), events);
            }

            Assert.AreEqual(1, events.Count(e => e.Kind == LanternWalkEventKind.SpotSaved));
            Assert.Greater(events.Count(e => e.Kind == LanternWalkEventKind.Wave), 0, "the children wave to Pip");
            Assert.IsFalse(events.Any(e => e.Kind == LanternWalkEventKind.Invite), "no plain invitation once she has walked");

            // As the line next walks, nobody takes her spot at the end of the line.
            while (clock.Phase != LanternWalkPhase.Walking)
            {
                clock.Advance(1f / 60f, Away, events);
            }

            for (int i = 0; i < 60 * 30; i++)
            {
                clock.Advance(1f / 60f, Away, events);
            }

            clock.PipSpot(out float sx, out float sz, out _, out _, out _);
            for (int w = 0; w < clock.WalkerCount; w++)
            {
                if (clock.IsActive(w))
                {
                    Assert.Greater(Dist(clock.Poses[w], sx, sz), 0.9f, $"walker {w} stays out of Pip's saved spot");
                }
            }

            var second = new LanternWalkClock();
            second.SetHasWalked(true);
            Assert.IsTrue(second.HasWalked, "the save keeps it");
            Assert.AreEqual(4 * LanternWalkClock.Spacing, second.SpotBack, 1e-4f, "the end of the line is hers");
            second.Join();
            second.Advance(second.WalkSeconds + 0.5f, Away, events);
            Assert.IsFalse(events.Skip(events.Count - 3).Any(e => e.Kind == LanternWalkEventKind.PipFinishedWalk && e.FirstWalk));
        }

        [Test]
        public void WalkersStepRoundPipWhenSheStandsInTheirWay([Values(30, 60)] int fps)
        {
            // Pip stands on the north sidewalk, right on the line's way, for a whole lap.
            var clock = new LanternWalkClock();
            clock.SetLanterns(LanternWalkLayout.ChildRecipes.Count);
            float px = 32f, pz = LanternWalkLayout.NorthZ;
            float closest = float.MaxValue;
            int passed = 0;
            for (int i = 0; i < fps * 120; i++)
            {
                clock.Advance(1f / fps, At(px, pz));
                for (int w = 0; w < clock.WalkerCount; w++)
                {
                    if (!clock.IsActive(w))
                    {
                        continue;
                    }

                    float d = Dist(clock.Poses[w], px, pz);
                    closest = Math.Min(closest, d);
                    passed += d < 1.5f ? 1 : 0;
                }
            }

            TestContext.WriteLine($"{fps} fps: closest a walker came to Pip {closest:F2} m over a whole lap");
            Assert.Greater(passed, 0, "the line came by her");
            Assert.GreaterOrEqual(closest, 0.55f, "nobody walks through Pip: they step round her");
            Assert.IsFalse(clock.PipInLine, "standing still, she is never pulled into the line");
        }

        [Test]
        public void BeforeHerFirstWalkAmaraInvitesHerAndNobodyWaves()
        {
            var clock = new LanternWalkClock();
            var events = new List<LanternWalkEvent>();
            clock.Advance(LanternWalkClock.LapSeconds - 10f, Away, events);
            Assert.AreEqual(LanternWalkPhase.Gathering, clock.Phase);
            var amara = clock.Poses[0];
            for (int i = 0; i < 60; i++)
            {
                clock.Advance(1f / 60f, At(amara.X - 4f, amara.Z - 1.5f), events);
            }

            Assert.AreEqual(1, events.Count(e => e.Kind == LanternWalkEventKind.Invite), "once per visit");
            Assert.IsFalse(events.Any(e => e.Kind == LanternWalkEventKind.Wave));
            Assert.IsFalse(events.Any(e => e.Kind == LanternWalkEventKind.SpotSaved));
        }

        // ------------------------------------------------------------------------------------------- lanterns from progress

        [Test]
        public void TheWalkGainsALanternForEachSolvedCaseFromTheStampData()
        {
            Assert.AreEqual(3, LanternWalkRules.Lanterns(0));
            Assert.AreEqual(4, LanternWalkRules.Lanterns(1));
            Assert.AreEqual(LanternWalkLayout.ChildRecipes.Count, LanternWalkRules.Lanterns(99), "capped at the walk's children");
            Assert.AreEqual(3, LanternWalkRules.Lanterns(-1));

            // The street's own memory of the stamp (StreetState), never display text.
            var street = StreetState.Empty;
            Assert.AreEqual(0, LanternWalkRules.SolvedShown(street.SolvedCases, null));
            var stamped = CaseState.FromFacts(new[] { CaseFact.CaseStamped });
            street = StreetRules.Observe(street, CaseDefinition.CaseId, stamped);
            Assert.AreEqual(1, LanternWalkRules.SolvedShown(street.SolvedCases, null));
            Assert.AreEqual(4, LanternWalkRules.Lanterns(LanternWalkRules.SolvedShown(street.SolvedCases, id => true)));
            Assert.AreEqual(0, LanternWalkRules.SolvedShown(street.SolvedCases, id => false),
                "a replayed case's lantern rests with its other memories until the stamp (D29)");

            // A new lantern joins at the next lap, never mid-walk.
            var clock = new LanternWalkClock();
            clock.SetLanterns(3);
            clock.Advance(30f, Away);
            clock.SetLanterns(4);
            Assert.AreEqual(3, clock.ActiveChildren, "not mid-lap");
            Assert.IsFalse(clock.IsActive(4));
            clock.Advance(LanternWalkClock.LapSeconds - 29f, Away);
            Assert.AreEqual(4, clock.ActiveChildren, "at the next lap");
            Assert.IsTrue(clock.IsActive(4));
        }

        [Test]
        public void EveryWalkerIsAKitLookThatNoRuleReserves()
        {
            var ids = LanternWalkLayout.WalkerIds;
            Assert.AreEqual(LanternWalkLayout.MaxWalkers, ids.Count);
            foreach (string id in ids)
            {
                var recipe = LanternWalkLayout.Recipe(id);
                Assert.IsNotNull(recipe, id);
                Assert.IsTrue(CrowdLooks.IsAllowed(id), id + " wears no reserved look but its own (the scarecrow is Amara's)");
                Assert.IsNotNull(new WalkerLook(id).KitRecipe, id + " resolves for the body factory");
                var slots = new HashSet<string>();
                foreach (string part in recipe.Parts)
                {
                    string slot = CrowdKit.SlotOf(recipe.Model, part);
                    Assert.IsNotNull(slot, id + ": " + part + " is in " + recipe.Model);
                    Assert.IsTrue(slots.Add(slot), id + ": one part per slot (" + slot + ")");
                }

                if (recipe != LanternWalkLayout.AmaraRecipe)
                {
                    CollectionAssert.Contains(recipe.Parts, "Lantern_Paper", id + " carries a lantern");
                }
            }

            // Amara is the scarecrow, and she looks like nobody else on the street: no walker, lantern child, crowd family,
            // other resident or door neighbour shares her body, head, hat or vest (on her body's file, where those parts
            // live), and no part of anybody else is a scarecrow's.
            var amara = LanternWalkLayout.AmaraRecipe;
            Assert.IsNotNull(amara, "the scarecrow is in the crowd kit");
            Assert.AreEqual("CoachAmara", amara.Id);
            Assert.IsTrue(amara.IsGrownUp);
            Assert.AreEqual(CrowdKit.AdultV2Model, amara.Model);
            Assert.AreEqual("Scarecrow", CrowdKit.ResidentTheme(amara.Id));
            string[] hers = { "Body_Amara", "Head_Amara", "Scarecrow_Hat", "Scarecrow_Vest" };
            CollectionAssert.IsSubsetOf(hers, amara.Parts.ToList());
            var others = CrowdKit.Walkers.Concat(CrowdKit.WalkersV2).Concat(CrowdKit.Residents.Where(r => r.Id != amara.Id))
                .Concat(CrowdKit.Neighbours).Concat(CrowdKit.WestPeople).Concat(LanternWalkLayout.ChildRecipes)
                .Concat(CrowdCasting.AllRecipes().Select(CrowdKit.Find)).ToList();
            foreach (var other in others)
            {
                Assert.IsNotNull(other);
                foreach (string part in other.Parts)
                {
                    StringAssert.DoesNotContain("Scarecrow", part, other.Id + " would look like the coach");
                    StringAssert.DoesNotContain("Amara", part, other.Id + " would look like the coach");
                }

                if (other.Model == amara.Model)
                {
                    foreach (string part in hers)
                    {
                        CollectionAssert.DoesNotContain(other.Parts, part, other.Id + " would look like the coach");
                    }
                }
            }

            Assert.IsFalse(amara.Parts.Any(p => p.Contains("CatMum") || p.Contains("Cat_")), "not the cat mum");
            Assert.IsFalse(amara.Parts.Any(p => p.Contains("Abbott")), "not an Abbott any more");
        }

        // ------------------------------------------------------------------------------------------- save

        [Test]
        public void TheNeighbourhoodRemembersTheWalkAndANewGameForgetsIt()
        {
            var fs = new MemorySaveFileSystem();
            var store = new NeighbourhoodStore(fs, "/saves");
            store.Load();
            Assert.IsFalse(store.State.Walked);
            Assert.IsTrue(store.Walk());
            Assert.IsFalse(store.Walk(), "a yes or no, never a count");
            Assert.IsTrue(new NeighbourhoodStore(fs, "/saves").Load().Walked);
            Assert.IsFalse(store.State.IsEmpty);
            store.Replay();
            Assert.IsTrue(store.State.Walked, "Replay keeps the free world (D31)");
            store.Reset();
            Assert.IsFalse(new NeighbourhoodStore(fs, "/saves").Load().Walked, "New game forgets it");

            // A file from before the walk reads as it was; the field is written only once she has walked.
            Assert.IsTrue(NeighbourhoodCodec.TryRead("{\"schemaVersion\":1,\"doorVisits\":[]}", out var old, out _));
            Assert.IsFalse(old.Walked);
            StringAssert.DoesNotContain(NeighbourhoodCodec.WalkedField, NeighbourhoodCodec.Serialize(NeighbourhoodState.Empty));
            var walked = NeighbourhoodState.Empty.WithWalked();
            Assert.IsTrue(NeighbourhoodCodec.TryRead(NeighbourhoodCodec.Serialize(walked), out var back, out _));
            Assert.AreEqual(walked, back);
        }

        // ------------------------------------------------------------------------------------------- strings

        [Test]
        public void AmarasLinesAreKeysWithContextInBothLanguages()
        {
            var english = StringTable.Parse(LocalizationTests.BundledEnglishJson());
            string ptPath = Path.Combine(Path.GetDirectoryName(LocalizationTests.BundledEnglishPath()), "pt-BR.json");
            var portuguese = StringTable.Parse(File.ReadAllText(ptPath));
            foreach (string key in LocalizationKeys.LanternWalk.All)
            {
                Assert.IsTrue(english.TryGetEntry(key, out var en), key);
                Assert.IsTrue(portuguese.TryGetEntry(key, out var pt), key + " in pt-BR");
                Assert.IsFalse(string.IsNullOrWhiteSpace(en.Context), key + " has translator context");
                Assert.AreEqual(en.Context, pt.Context, key + ": the same context in both tables");
                Assert.IsFalse(en.Value.Any(char.IsDigit), key + ": nothing counted in front of the child");
                if (key != LocalizationKeys.LanternWalk.SpeakerAmara)
                {
                    StringAssert.Contains("girl", en.Context, key + ": Pip is a girl (D30)");
                }

                foreach (string word in new[] { "knock", "june", "owl", "blue house", "attic", "kite", "wind" })
                {
                    StringAssert.DoesNotContain(word, en.Value.ToLowerInvariant(), key + ": never the case or Amara's own mystery");
                }

                Assert.LessOrEqual(pt.Value.Length, (int)Math.Ceiling(en.Value.Length * 1.35f) + 4, key + ": Portuguese within +35 %");
            }

            foreach (LanternWalkEventKind kind in Enum.GetValues(typeof(LanternWalkEventKind)))
            {
                string line = LanternWalkRules.LineForEvent(kind, true);
                if (line != null)
                {
                    CollectionAssert.Contains(LocalizationKeys.LanternWalk.All, line);
                }
            }
        }

        // ------------------------------------------------------------------------------------------- crowd audio

        [Test]
        public void TheCrowdIsQuietUnderTheMystery()
        {
            Assert.AreEqual(0f, CrowdAudioMix.Presence(new float[0]));
            Assert.AreEqual(1f, CrowdAudioMix.Presence(Enumerable.Repeat(2f, 10)));
            Assert.AreEqual(0f, CrowdAudioMix.Presence(new[] { 25f, 40f }), "far walkers are not heard");
            Assert.Less(CrowdAudioMix.Presence(new[] { 12f }), CrowdAudioMix.Presence(new[] { 4f }));

            var busy = new CrowdAudioInputs { Presence = 1f };
            var empty = new CrowdAudioInputs { Presence = 0f };
            Assert.AreEqual(CrowdAudioMix.MurmurFullDb, CrowdAudioMix.MurmurDb(busy), 1e-4f);
            Assert.AreEqual(CrowdAudioMix.MurmurFarDb, CrowdAudioMix.MurmurDb(empty), 1e-4f);
            Assert.LessOrEqual(CrowdAudioMix.MurmurDb(busy), 0f, "never above its mastered level");

            var knock = busy;
            knock.ClueSounding = true;
            Assert.LessOrEqual(CrowdAudioMix.MurmurDb(knock), -20f, "ducked deep under every knock cycle");
            var mystery = busy;
            mystery.MysteryOnScreen = true;
            Assert.LessOrEqual(CrowdAudioMix.MurmurDb(mystery), -12f);
            var indoors = busy;
            indoors.Indoors = true;
            Assert.LessOrEqual(CrowdAudioMix.MurmurDb(indoors), -18f);
            Assert.IsTrue(CrowdAudioMix.CheerAllowed(busy));
            Assert.IsFalse(CrowdAudioMix.CheerAllowed(knock), "no cheer over a clue");
            Assert.IsFalse(CrowdAudioMix.CheerAllowed(mystery));
            Assert.IsFalse(CrowdAudioMix.CheerAllowed(indoors));
            Assert.Less(CrowdAudioMix.StepsDbAt(knock, 3f), CrowdAudioMix.StepsDbAt(busy, 3f));
            Assert.AreEqual(AudioMix.MinDb, CrowdAudioMix.StepsDbAt(busy, CrowdAudioMix.StepsHearing + 1f));

            // The duck drops in a quarter second and comes back gently.
            float db = 0f;
            for (int i = 0; i < 15; i++)
            {
                db = CrowdAudioMix.Follow(db, -20f, 1f / 60f);
            }

            Assert.LessOrEqual(db, -19.9f);
            db = CrowdAudioMix.Follow(db, 0f, 1f / 60f);
            Assert.Less(db, -19.5f, "released slowly");
            Assert.IsTrue(CrowdAudioMix.IsClueSound(AudioEvents.ClueKnocksDistant));
            Assert.IsFalse(CrowdAudioMix.IsClueSound(AudioEvents.StreetKidCheer));
        }

        [Test]
        public void TheWalkSoundsOnThePathAndOnTheGrass()
        {
            var surfaces = new HashSet<FootstepSurface>();
            foreach (var p in LanternWalkLayout.Route.Samples(0.5f))
            {
                surfaces.Add(CrowdAudioMix.WalkSurface(p.X, p.Z));
            }

            CollectionAssert.AreEquivalent(new[] { FootstepSurface.Stone, FootstepSurface.Grass }, surfaces);
            Assert.AreEqual(AudioEvents.StreetStepsStone, CrowdAudioMix.StepsEvent(FootstepSurface.Stone));
            Assert.AreEqual(AudioEvents.StreetStepsGrass, CrowdAudioMix.StepsEvent(FootstepSurface.Grass));
            Assert.AreEqual(FootstepSurface.Stone, CrowdAudioMix.WalkSurface(30f, LanternWalkLayout.NorthZ), "the north sidewalk's slabs");
            Assert.AreEqual(FootstepSurface.Grass, CrowdAudioMix.WalkSurface(30f, LanternWalkLayout.SouthZ));
            Assert.AreEqual(EnvironmentLayout.SidewalkTop, LanternWalkLayout.GroundY(30f, LanternWalkLayout.NorthZ), 1e-5f,
                "feet on the slabs, not in them");
        }

        // ------------------------------------------------------------------------------------------- with the crowd

        [Test]
        public void TheLineNeverWalksThroughAFamilyAtADoor()
        {
            var crowd = new CrowdClock();
            var walk = new LanternWalkClock();
            walk.SetLanterns(LanternWalkLayout.ChildRecipes.Count);
            var places = LivingStreetLayout.Doors.ToDictionary(d => d.Id, LanternWalkClock.FamilyPlaces);
            var crossing = new HashSet<string>();
            var blocked = LivingStreetLayout.Doors.ToDictionary(d => d.Id, d => 0);
            var visits = LivingStreetLayout.Doors.ToDictionary(d => d.Id, d => 0);
            var holding = new string[crowd.GroupCount];
            float closestAtDoor = float.MaxValue;
            int framesBrushing = 0, frames = 60 * 60 * 12;
            for (int frame = 0; frame < frames; frame++)
            {
                if (frame % 30 == 0)
                {
                    walk.DoorsCrossedSoon(crossing);
                    foreach (string d in crossing)
                    {
                        blocked[d] += 30;
                    }
                }

                var inputs = new CrowdInputs
                {
                    PipX = 0f, PipZ = -40f, PipOutside = true, CaseOpen = true, WalkCrosses = crossing.Contains,
                };
                crowd.Advance(1f / 60f, inputs);
                walk.Advance(1f / 60f, Away);
                for (int g = 0; g < crowd.GroupCount; g++)
                {
                    string door = crowd.IsQueued(g) ? null : crowd.DoorOf(g);
                    if (door != null && holding[g] != door)
                    {
                        visits[door]++;
                    }

                    holding[g] = door;
                }

                bool brushing = false;
                for (int c = 0; c < crowd.WalkerCount; c++)
                {
                    var cp = crowd.Poses[c];
                    string door = holding[crowd.GroupOf(c)];
                    // A family member standing at its door's places (the arc, the hand-over, its grown-up).
                    bool atDoor = door != null && cp.Speed < 0.05f && places[door].Any(p => Dist(cp, p.X, p.Z) < 0.6f);
                    for (int w = 0; w < walk.WalkerCount; w++)
                    {
                        if (!walk.IsActive(w))
                        {
                            continue;
                        }

                        float d = Dist(cp, walk.Poses[w]);
                        brushing |= d < 0.5f;
                        if (atDoor)
                        {
                            closestAtDoor = Math.Min(closestAtDoor, d);
                        }
                    }
                }

                framesBrushing += brushing ? 1 : 0;
            }

            string doors = string.Join(", ", LivingStreetLayout.Doors.Select(d =>
                $"{d.Id}: {visits[d.Id]} visits, kept for the line {100f * blocked[d.Id] / frames:F0} % of the time"));
            TestContext.WriteLine($"closest the line comes to a family at its door {closestAtDoor:F2} m; walkers pass within 0.5 m of " +
                                  $"each other in {100f * framesBrushing / frames:F2} % of frames; {doors}");
            Assert.GreaterOrEqual(closestAtDoor, LanternWalkClock.DoorClearance - 0.1f, "the line never walks through a family at a door");
            Assert.Less(100f * framesBrushing / frames, 4f, "walkers only brush past each other where paths cross");
            foreach (var door in LivingStreetLayout.Doors)
            {
                Assert.Greater(visits[door.Id], 3, door.Id + " still gets its trick-or-treaters");
            }
        }

        [Test]
        public void NoCrowdStopAndNoFamilyRoundStandsOnTheLinesWay()
        {
            var line = LanternWalkLayout.Route.Samples(0.1f);
            float ToLine(float x, float z) => line.Min(p => (float)Math.Sqrt((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z)));

            // A stop to admire something lasts seconds: whoever stands there must not be where the line walks.
            float closestLook = float.MaxValue;
            foreach (var route in CrowdRoutes.Street)
            {
                foreach (var node in route.Plain.Where(n => n.Kind == RouteNodeKind.Look))
                {
                    float d = ToLine(node.X, node.Z);
                    closestLook = Math.Min(closestLook, d);
                    Assert.GreaterOrEqual(d, 1.3f, $"{route.Id}'s stop at {node} stands on the line's way");
                }
            }

            // The families' round along the sidewalks and round the lane's end stays outside the line's loop: only the
            // door paths cross it (kept free while the line passes) and the gap at the heart's edge.
            float closestRound = float.MaxValue;
            foreach (var route in CrowdRoutes.All.Where(r => r.Detours.Count > 0))
            {
                var nodes = route.Plain;
                for (int i = 0; i < nodes.Length - 1; i++)
                {
                    for (float t = 0f; t <= 1f; t += 0.02f)
                    {
                        float x = nodes[i].X + (nodes[i + 1].X - nodes[i].X) * t;
                        float z = nodes[i].Z + (nodes[i + 1].Z - nodes[i].Z) * t;
                        if (x < 26f)
                        {
                            continue;
                        }

                        float d = ToLine(x, z);
                        closestRound = Math.Min(closestRound, d);
                        Assert.GreaterOrEqual(d, 1.0f, $"{route.Id}'s round at ({x:F2}, {z:F2}) is on the line's way");
                    }
                }
            }

            TestContext.WriteLine($"closest a stop comes to the line {closestLook:F2} m, the families' round {closestRound:F2} m");
        }

        [Test]
        public void AStepRoundPipNeverLandsOnAPostOrAHedge()
        {
            // Pip stands on the line at its Green turn, beside the string-light post, then at other places on the loop.
            float worst = float.MaxValue;
            string where = "";
            foreach (var at in LanternWalkLayout.Route.Samples(3f))
            {
                var walk = new LanternWalkClock();
                walk.SetLanterns(LanternWalkLayout.ChildRecipes.Count);
                var inputs = new LanternWalkInputs { PipX = at.X, PipZ = at.Z, PipOutside = true };
                for (int f = 0; f < 60 * 120; f += 3)
                {
                    walk.Advance(0.05f, inputs);
                    for (int w = 0; w < walk.WalkerCount; w++)
                    {
                        if (!walk.IsActive(w))
                        {
                            continue;
                        }

                        var p = walk.Poses[w];
                        walk.Route.At(walk.LeaderS - walk.BackOf(w), out float lx, out float lz, out _, out _);
                        float onLine = StreetObstacles.Clearance(lx, lz);
                        float c = StreetObstacles.Clearance(p.X, p.Z, out string what);
                        // Never closer than the walker clearance, or than its place on the line already is.
                        float shortfall = Math.Min(StreetObstacles.WalkerClearance, onLine) - c;
                        if (-shortfall < worst)
                        {
                            worst = -shortfall;
                            where = $"walker {w} at ({p.X:F2}, {p.Z:F2}) by {what}, Pip at ({at.X:F1}, {at.Z:F1})";
                        }
                    }
                }
            }

            TestContext.WriteLine($"closest a step round comes to an obstacle, beyond its line's own clearance: {worst:F2} m ({where})");
            Assert.GreaterOrEqual(worst, -0.05f, where);
        }

        [Test]
        public void ADoorIsKeptWhileTheLineCrossesItsPath()
        {
            // Mr. Fogg's path crosses the north stretch: a family must not walk up it while the line goes by.
            var fogg = LivingStreetLayout.Door(LivingStreetLayout.Fogg);
            var path = LanternWalkClock.TripPath(fogg);
            Assert.Greater(path.Count, 10, "the trip from the sidewalk up to the gathering and back");
            var line = LanternWalkLayout.Route.Samples(0.1f);
            Assert.IsTrue(path.Any(p => line.Any(q => Math.Abs(q.X - p.X) < 0.1f && Math.Abs(q.Z - p.Z) < 0.1f)), "it crosses the line");
            var walk = new LanternWalkClock();
            walk.SetLanterns(LanternWalkLayout.ChildRecipes.Count);
            var doors = new HashSet<string>();
            bool keptWhileNear = true;
            int nearFrames = 0;
            for (int frame = 0; frame < 60 * 240; frame += 6)
            {
                walk.Advance(0.1f, Away);
                walk.DoorsCrossedSoon(doors);
                bool near = false;
                for (int w = 0; w < walk.WalkerCount; w++)
                {
                    var p = walk.Poses[w];
                    near |= walk.IsActive(w) && path.Any(q => Math.Abs(q.X - p.X) < 0.6f && Math.Abs(q.Z - p.Z) < 0.6f);
                }

                if (near)
                {
                    nearFrames++;
                    keptWhileNear &= doors.Contains(fogg.Id);
                }
            }

            Assert.Greater(nearFrames, 0, "the line passes the path in four minutes");
            Assert.IsTrue(keptWhileNear, "the door is kept whenever the line is on its path");
        }

        private static float Dist(WalkerPose a, WalkerPose b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

        private static float Dist(WalkerPose a, float x, float z) => (float)Math.Sqrt((a.X - x) * (a.X - x) + (a.Z - z) * (a.Z - z));
    }
}
