using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.LivingStreet;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// The neighbours' own soft shadows behind the frosted hall windows (<see cref="DoorShadows"/>, owner 2026-12-07: the
    /// banded shadow read as "muito primitiva"): the atlas holds every neighbour who answers a door, each shadow stays in
    /// its window and on its own tile, walks toward the door and is gone at the end, two neighbours come one behind the
    /// other, the arms swing at the Walk clip's cadence (still under reduced motion), and the layers stand in order.
    /// </summary>
    public class DoorShadowTests
    {
        private const float Eps = 1e-4f;

        [Test]
        public void TheAtlasHasATileRowForEveryNeighbourWhoAnswersADoor()
        {
            Assert.AreEqual(1024, DoorShadows.AtlasWidth);
            Assert.AreEqual(2048, DoorShadows.AtlasHeight, "eight rows of 256");
            Assert.AreEqual(DoorShadows.Rows.Count, DoorShadows.Rows.Distinct().Count(), "one row each");
            foreach (var door in LivingStreetLayout.Doors)
            {
                foreach (string id in LivingStreetLayout.NeighboursAt(door))
                {
                    Assert.GreaterOrEqual(DoorShadows.Row(id), 0, $"{door.Id}: {id} has a shadow");
                }
            }

            Assert.AreEqual(-1, DoorShadows.Row("Pip"));
        }

        [Test]
        public void EveryShadowStaysInsideItsWindowAndOnItsOwnTile()
        {
            foreach (var door in LivingStreetLayout.Doors)
            {
                DoorStoops.HallWindow(door, out float centre, out float bottom, out float top, out float width, out _, out float toward);
                var ids = LivingStreetLayout.NeighboursAt(door);
                foreach (bool one in new[] { false, true })
                {
                    int count = DoorShadows.FigureCount(door, one);
                    int shown = 0;
                    for (float p = 0f; p <= 1f; p += 0.01f)
                    {
                        for (int i = 0; i < count; i++)
                        {
                            if (!DoorShadows.Figure(door, p, i, count, false, out var q))
                            {
                                continue;
                            }

                            shown++;
                            string at = $"{door.Id} figure {i} at {p:F2}";
                            Assert.GreaterOrEqual(q.Left, centre - width * 0.5f - Eps, at);
                            Assert.LessOrEqual(q.Right, centre + width * 0.5f + Eps, at);
                            Assert.GreaterOrEqual(q.Bottom, bottom - Eps, at);
                            Assert.LessOrEqual(q.Top, top + Eps, at);
                            Assert.Greater(q.Right, q.Left, at);
                            Assert.Greater(q.Top, q.Bottom, at);

                            // On the tile of this neighbour's row and this frame, mirrored for a walk toward -x.
                            int frame = DoorShadows.Frame(p, i, false);
                            float u0 = (float)frame / DoorShadows.Frames;
                            float u1 = (float)(frame + 1) / DoorShadows.Frames;
                            int row = DoorShadows.Row(ids[i]);
                            float v1 = 1f - (float)row / DoorShadows.Rows.Count;
                            float v0 = 1f - (float)(row + 1) / DoorShadows.Rows.Count;
                            foreach (float u in new[] { q.ULeft, q.URight })
                            {
                                Assert.That(u, Is.InRange(u0 - Eps, u1 + Eps), at + " u");
                            }

                            foreach (float v in new[] { q.VBottom, q.VTop })
                            {
                                Assert.That(v, Is.InRange(v0 - Eps, v1 + Eps), at + " v");
                            }

                            Assert.AreEqual(toward > 0f, q.URight > q.ULeft, at + ": mirrored when walking toward -x");
                            // metres per texel the same across and up (the tile is 0.9 m by 1.6 m in 128 by 256)
                            float uScale = Math.Abs(q.URight - q.ULeft) * DoorShadows.AtlasWidth / (q.Right - q.Left);
                            float vScale = (q.VTop - q.VBottom) * DoorShadows.AtlasHeight / (q.Top - q.Bottom);
                            Assert.AreEqual(DoorShadows.TileWidth / DoorShadows.TileMetresWide, uScale, 0.05f, at);
                            Assert.AreEqual(DoorShadows.TileHeight / DoorShadows.TileMetresTall, vScale, 0.05f, at);
                        }
                    }

                    Assert.Greater(shown, 40, door.Id + ": the shadow shows in its window");
                }
            }
        }

        [Test]
        public void TheShadowWalksTowardTheDoorAndIsGoneAtTheEnd()
        {
            foreach (var door in LivingStreetLayout.Doors)
            {
                DoorStoops.HallWindow(door, out float centre, out float bottom, out float top, out float width, out _, out float toward);
                Assert.AreEqual(Math.Sign(door.DoorLocalX - centre), toward, door.Id);
                int count = DoorShadows.FigureCount(door, false);
                float last = float.NegativeInfinity;
                for (float q = 0f; q <= 1f; q += 0.05f)
                {
                    float along = DoorShadows.Root(door, q) * toward;
                    Assert.Greater(along, last, door.Id + ": one way, toward the door");
                    last = along;
                }

                Assert.LessOrEqual(DoorShadows.Root(door, 0f) * toward + DoorShadows.Reach, (centre - toward * width * 0.5f) * toward + Eps,
                    door.Id + ": enters from outside the window");
                Assert.GreaterOrEqual(DoorShadows.Root(door, 1f) * toward - DoorShadows.Reach, (centre + toward * width * 0.5f) * toward - Eps,
                    door.Id + ": leaves past the near edge");
                for (int i = 0; i < count; i++)
                {
                    Assert.IsFalse(DoorShadows.Figure(door, 0f, i, count, false, out _), door.Id + ": nobody before it starts");
                    Assert.IsFalse(DoorShadows.Figure(door, 1f, i, count, false, out _), door.Id + ": gone past the window at the end");
                    Assert.IsFalse(DoorShadows.Figure(door, -1f, i, count, false, out _), door.Id + ": not crossing");
                }

                // The lead neighbour's head crosses mid-window, inside the glass.
                Assert.IsTrue(DoorShadows.Figure(door, 0.5f / (1f + (count - 1) * DoorShadows.FollowLag), 0, count, false, out var mid), door.Id);
                float head = DoorStoops.Sill + DoorShadows.HeadHeight;
                Assert.That(head, Is.InRange(mid.Bottom + 0.1f, mid.Top - 0.1f), door.Id + ": the head is in the window");
                // The tile's soft bottom (the hips) is always below the sill, so the window never shows its fade.
                Assert.LessOrEqual(DoorStoops.Sill + DoorShadows.TileFloor + 0.12f, bottom, door.Id);
            }
        }

        [Test]
        public void TwoNeighboursComeOneBehindTheOtherAndTheLowTierShowsOne()
        {
            foreach (var door in LivingStreetLayout.Doors.Where(d => LivingStreetLayout.NeighboursAt(d).Count == 2))
            {
                DoorStoops.HallWindow(door, out _, out _, out _, out _, out _, out float toward);
                Assert.AreEqual(2, DoorShadows.FigureCount(door, false), door.Id);
                Assert.AreEqual(1, DoorShadows.FigureCount(door, true), door.Id + ": Low tier");
                bool both = false;
                for (float p = 0.01f; p < 1f; p += 0.01f)
                {
                    float lead = DoorShadows.FigureProgress(p, 0, 2);
                    float follow = DoorShadows.FigureProgress(p, 1, 2);
                    Assert.AreEqual(DoorShadows.FollowLag, lead - follow, Eps, door.Id + ": the second follows the first");
                    Assert.Greater(DoorShadows.Root(door, lead) * toward, DoorShadows.Root(door, follow) * toward, door.Id);
                    both |= DoorShadows.Figure(door, p, 0, 2, false, out _) && DoorShadows.Figure(door, p, 1, 2, false, out _);
                }

                Assert.IsTrue(both, door.Id + ": both are in the window together for a moment");
                Assert.AreEqual(1f, DoorShadows.FigureProgress(1f, 1, 2), Eps, door.Id + ": the second has gone at the end too");
            }

            Assert.AreEqual(1, DoorShadows.FigureCount(LivingStreetLayout.Door(LivingStreetLayout.Fogg), false));
        }

        [Test]
        public void TheArmsSwingAtTheWalkClipsCadenceAndHoldStillUnderReducedMotion()
        {
            var frames = new HashSet<int>();
            int last = DoorShadows.Frame(0f, 0, false);
            int steps = 0;
            const float dt = 1f / 60f;
            for (float t = 0f; t <= NeighbourDoors.SilhouetteSeconds; t += dt)
            {
                float p = t / NeighbourDoors.SilhouetteSeconds;
                int f = DoorShadows.Frame(p, 0, false);
                Assert.That(f, Is.InRange(0, DoorShadows.Frames - 1));
                Assert.That((f - last + DoorShadows.Frames) % DoorShadows.Frames, Is.InRange(0, 1), "never skips a frame at 60 fps");
                steps += f != last ? 1 : 0;
                last = f;
                frames.Add(f);
                Assert.AreEqual(DoorShadows.StillFrame, DoorShadows.Frame(p, 0, true), "reduced motion: one still pose");
                Assert.AreEqual(DoorShadows.StillFrame, DoorShadows.Frame(p, 1, true));
            }

            Assert.AreEqual(DoorShadows.Frames, frames.Count, "a whole cycle shows during the crossing");
            float cycles = NeighbourDoors.SilhouetteSeconds / DoorShadows.WalkCycleSeconds;
            Assert.AreEqual(cycles * DoorShadows.Frames, steps, 1.01f, "the clip's own cadence (41 frames at 30 fps)");
            Assert.AreNotEqual(DoorShadows.Frame(0.3f, 0, false), DoorShadows.Frame(0.3f, 1, false), "two neighbours out of step");
        }

        [Test]
        public void TheFrostComesAndGoesWithTheHallLight()
        {
            Assert.AreEqual(0f, DoorShadows.Frost(0f));
            Assert.AreEqual(0f, DoorShadows.Frost(-1f));
            Assert.AreEqual(DoorShadows.FrostOpacity, DoorShadows.Frost(1f), Eps);
            Assert.AreEqual(DoorShadows.FrostOpacity, DoorShadows.Frost(2f), Eps);
            float previous = 0f;
            for (float h = 0f; h <= 1f; h += 0.05f)
            {
                Assert.GreaterOrEqual(DoorShadows.Frost(h), previous, "fades in with the light, never a pop");
                previous = DoorShadows.Frost(h);
            }

            Assert.That(DoorShadows.FrostOpacity, Is.InRange(0.4f, 0.8f), "the lit room still glows through the frost");
        }

        [Test]
        public void TheFrostCoversTheRoomAndItsCutOutsAndTheShadowFallsOnIt()
        {
            // Measured on the exported houses: the room card reaches 2.1 cm out, the paper cut-outs on the glass 2.28 cm.
            Assert.Less(DoorStoops.CutoutNearest, DoorStoops.RoomCardNearest);
            Assert.Less(DoorShadows.FrostDepth, DoorStoops.CutoutNearest - 0.0015f, "the frost at least 1.5 mm in front of the cut-outs");
            Assert.Less(DoorStoops.SilhouetteDepth, DoorShadows.FrostDepth - 0.002f, "the shadow at least 2 mm in front of the frost");
            Assert.Greater(DoorStoops.SilhouetteDepth, DoorStoops.SashBarFront + 0.002f, "and behind the sash bars");
        }
    }
}
