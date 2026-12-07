using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// The Green (docs/living-street-green.md; living-street §2.2, §4.4, §4.6, §8): the lane runs on into it, its hedges,
    /// railings and gate close it, everything on it and beyond it sits inside the closed sky, its string lights hang above the
    /// camera band, the photo board and the apple tub give their later activities a stand and a hook, the low wall is a seat
    /// Pip can climb, the gate is shut, nothing is near the case, and it culls with the east lane.
    /// </summary>
    public class GreenTests
    {
        private static IEnumerable<(float X, float Z)> Walkable(float step)
        {
            for (float x = GreenLayout.WestX; x < GreenLayout.RailingX; x += step)
            {
                for (float z = GreenLayout.SouthZ; z <= GreenLayout.NorthZ; z += step)
                {
                    if (GreenLayout.OnGreen(x, z))
                    {
                        yield return (x, z);
                    }
                }
            }
        }

        private static void AssertInsideAnyWall(float x, float z)
        {
            foreach (var wall in CollisionRules.BoundaryWalls)
            {
                if (Math.Abs(x - wall.AX) < wall.BX * 0.5f && Math.Abs(z - wall.AZ) < wall.BZ * 0.5f)
                {
                    Assert.GreaterOrEqual(wall.Top, 14f - 1e-3f, wall.Name);
                    return;
                }
            }

            Assert.Fail($"({x}, {z}) is open");
        }

        private static bool InCollider(float x, float z, float margin, out string name)
        {
            foreach (var part in GreenLayout.Colliders)
            {
                if (part.Top < 0.1f)
                {
                    continue; // the path's slabs are ground
                }

                if (Math.Abs(x - part.AX) < part.BX * 0.5f + margin && Math.Abs(z - part.AZ) < part.BZ * 0.5f + margin)
                {
                    name = part.Name;
                    return true;
                }
            }

            name = null;
            return false;
        }

        [Test]
        public void TheLaneRunsOnIntoTheGreenAndItsWallsHoldIt()
        {
            int spots = 0;
            foreach (var (x, z) in Walkable(0.5f))
            {
                spots++;
                Assert.IsTrue(CollisionRules.InsideWalls(x, z, 0.3f) || z > GreenLayout.NorthZ - 0.5f || z < GreenLayout.SouthZ + 0.5f,
                    $"({x}, {z}) on the Green is inside the walls");
                Assert.IsTrue(LivingStreetLayout.Walkable(x, z), $"({x}, {z}) is walkable");
                bool ground = CollisionRules.GroundRing.Any(g => Math.Abs(x - g.AX) <= g.BX * 0.5f && Math.Abs(z - g.AZ) <= g.BZ * 0.5f && Math.Abs(g.Top) < 1e-4f);
                Assert.IsTrue(ground, $"ground under ({x}, {z})");
            }

            Assert.Greater(spots, 1500, "the Green is roomy (18 x 24 m)");

            // Open from the lane across the Green's whole width (z -10 to 14), and closed just past its edges.
            for (float z = GreenLayout.SouthZ + 0.4f; z < GreenLayout.NorthZ - 0.4f; z += 0.5f)
            {
                Assert.IsTrue(CollisionRules.InsideWalls(GreenLayout.WestX, z, 0.3f), $"the lane opens into the Green at z {z}");
            }

            Assert.IsFalse(CollisionRules.InsideWalls(55f, GreenLayout.NorthWallZ + 0.1f, 0f), "north of the Green's hedge");
            Assert.IsFalse(CollisionRules.InsideWalls(55f, GreenLayout.SouthWallZ - 0.1f, 0f), "south of the Green's hedge");
            Assert.IsFalse(CollisionRules.InsideWalls(GreenLayout.EastWallX + 0.1f, 0f, 0f), "past the park's gate");
            AssertInsideAnyWall(55f, GreenLayout.NorthWallZ + 0.5f);
            AssertInsideAnyWall(55f, GreenLayout.SouthWallZ - 0.5f);
            AssertInsideAnyWall(GreenLayout.EastWallX + 0.5f, 0f);
            AssertInsideAnyWall(GreenLayout.EastWallX + 0.5f, 12f);

            // Hedges along both edges from the lane to the railings, with no hole.
            foreach (float line in new[] { GreenLayout.NorthHedgeZ, GreenLayout.SouthHedgeZ })
            {
                var xs = GreenLayout.Hedges.Where(h => Math.Abs(h.Z - line) < 1e-3f).Select(h => h.X).OrderBy(x => x).ToList();
                float reach = GreenLayout.WestX;
                foreach (float c in xs)
                {
                    Assert.LessOrEqual(c - EnvironmentLayout.HedgeLength * 0.5f, reach + 1e-3f, $"a hole in the Green's hedge at z {line}");
                    reach = Math.Max(reach, c + EnvironmentLayout.HedgeLength * 0.5f);
                }

                Assert.GreaterOrEqual(reach, GreenLayout.RailingX - 1e-3f, $"the Green's hedge at z {line} reaches the railings");
            }
        }

        [Test]
        public void TheGateIsShutAndTheRailingsCloseTheEastEdgeWithNoGap()
        {
            // Along the railings' line every z from hedge to hedge is solid to at least 1.8 m: railings, pillars, the iron leaves.
            for (float z = GreenLayout.SouthHedgeZ; z <= GreenLayout.NorthHedgeZ; z += 0.05f)
            {
                float top = 0f;
                foreach (var part in GreenLayout.Colliders)
                {
                    if (Math.Abs(GreenLayout.RailingX - part.AX) < part.BX * 0.5f && Math.Abs(z - part.AZ) <= part.BZ * 0.5f + 1e-3f)
                    {
                        top = Math.Max(top, part.Top);
                    }
                }

                Assert.GreaterOrEqual(top, GreenLayout.RailingTop - 1e-3f, $"the park's edge is solid at z {z}");
            }

            Assert.GreaterOrEqual(GreenLayout.GateLeafTop, 2f, "the shut gate is taller than Pip's jump reach to a ledge");
            Assert.AreEqual(0f, GreenLayout.GateZ, 1e-4f, "the gate stands on the lane's axis, the end of the vista from the heart");
            Assert.Greater(GreenLayout.GateLanternY, GreenLayout.PillarTop, "the lantern sits on its post");
            Assert.AreEqual(GreenLayout.RailingRuns.Count + GreenLayout.RailingRuns.Sum(r => (int)Math.Round((r.StartZ - r.EndZ) / GreenLayout.RailingPanel)),
                GreenLayout.RailingPieces.Count, "panels plus a closing post per run");
        }

        [Test]
        public void EverythingOnTheGreenAndBeyondItSitsInsideTheSky()
        {
            // The camera's boom (up to 4 m behind Pip, 4.5 m high) from every walkable spot.
            foreach (var (x, z) in Walkable(0.5f))
            {
                for (int k = 0; k < 16; k++)
                {
                    double a = k * Math.PI / 8.0;
                    float cx = x + 4f * (float)Math.Cos(a);
                    float cz = z + 4f * (float)Math.Sin(a);
                    Assert.IsTrue(SkyModel.InsideSky(cx, 4.5f, cz), $"a camera behind Pip at ({x}, {z}) stays in the sky");
                }
            }

            // Hollow Park's hill (its whole model), its tree, the treelines, the gate's lantern and the light posts.
            for (float x = 65.4f; x <= 95.4f; x += 1.25f)
            {
                float half = GreenLayout.HillHalfWidth(x);
                for (float z = -half; z <= half; z += 1.5f)
                {
                    Assert.IsTrue(SkyModel.InsideSky(x, GreenLayout.HillHeight(x, z) + 0.3f, z), $"the hill at ({x}, {z}) is inside the sky");
                }
            }

            Assert.AreEqual(0f, GreenLayout.HillHeight(GreenLayout.HillCentreX + GreenLayout.HillReach - 0.01f, 0f), 1e-3f, "the hill sinks to the ground at its reach");
            float treeBase = GreenLayout.HillHeight(GreenLayout.TreeX, GreenLayout.TreeZ);
            Assert.Greater(GreenLayout.TreeTop - treeBase, 6f, "a tall old tree");
            foreach (float dx in new[] { -1f, 0f, 1f })
            {
                foreach (float dz in new[] { -1f, 0f, 1f })
                {
                    Assert.IsTrue(SkyModel.InsideSky(GreenLayout.TreeX + dx * GreenLayout.TreeCrownRadius, GreenLayout.TreeTop + 0.5f,
                        GreenLayout.TreeZ + dz * GreenLayout.TreeCrownRadius), "the tree's crown is inside the sky");
                }
            }

            foreach (var (x0, x1, z, top) in GreenLayout.Treelines)
            {
                for (float x = x0; x <= x1; x += 0.5f)
                {
                    foreach (float dz in new[] { -0.7f, 0.7f })
                    {
                        Assert.IsTrue(SkyModel.InsideSky(x, top + 0.3f, z + dz), $"the treeline at ({x}, {z}) is inside the sky");
                    }
                }
            }

            Assert.IsTrue(SkyModel.InsideSky(GreenLayout.RailingX, GreenLayout.GateLanternY + 0.6f, GreenLayout.GateZ - GreenLayout.PillarOffset));
            foreach (var (x, z) in GreenLayout.LightPosts)
            {
                Assert.IsTrue(SkyModel.InsideSky(x, GreenLayout.LightsY + 0.3f, z), $"the light post at ({x}, {z})");
            }

            foreach (var p in GreenLayout.Placements.Concat(GreenLayout.Hedges))
            {
                foreach (float sx in new[] { -1f, 1f })
                {
                    foreach (float sz in new[] { -1f, 1f })
                    {
                        Assert.IsTrue(SkyModel.InsideSky(p.X + sx * p.HalfX, p.Y + 2.5f, p.Z + sz * p.HalfZ), $"{p.Model} at ({p.X}, {p.Z}) inside the sky");
                    }
                }
            }
        }

        [Test]
        public void TheStringLightsHangAboveTheCameraBandAndThePostsStandOffThePath()
        {
            Assert.AreEqual(GreenLayout.LightsY, LivingStreetLayout.StringLightHeight, 1e-4f, "one height for every festoon");
            Assert.AreEqual(GreenLayout.LightPosts.Count, LivingStreetLayout.StringLightPosts.Length);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(new[] { 39.4f, 44.4f, 44.6f }[i], GreenLayout.LightPosts[i].X, 1e-4f, "the first corner's posts stay where they were");
            }

            foreach (var span in GreenLayout.LightSpans)
            {
                Assert.Greater(GreenLayout.LowestBulb(span), BackyardsLayout.CameraBandHigh + 0.25f, "every bulb is above the camera band");
                Assert.That(span.From, Is.InRange(0, GreenLayout.LightPosts.Count - 1));
                Assert.That(span.To, Is.InRange(0, GreenLayout.LightPosts.Count - 1));
                Assert.AreNotEqual(span.From, span.To);
            }

            Assert.GreaterOrEqual(GreenLayout.LightSpans.Count(s => GreenLayout.LightPosts[s.From].X > GreenLayout.WestX ||
                                                                     GreenLayout.LightPosts[s.To].X > GreenLayout.WestX), 8, "the lights reach across the Green");
            foreach (var (x, z) in GreenLayout.LightPosts.Skip(3))
            {
                Assert.Greater(Math.Abs(z - GreenLayout.PathZ), GreenLayout.PlazaRadius + 2f, "posts stand off the path and the plaza");
                Assert.IsTrue(GreenLayout.OnGreen(x, z));
            }
        }

        [Test]
        public void ThePhotoBoardHasThreeFaceHolesAndRoomBehindThemForTheLaterActivity()
        {
            Assert.AreEqual(3, GreenLayout.FaceHoles.Count);
            // Pip's face (her exported mesh, Idle) spans 0.94 to 1.16 m: two holes take a child of her size, one a taller one.
            Assert.AreEqual(2, GreenLayout.FaceHoles.Count(h => h.Height - GreenLayout.FaceHoleRadius < 0.95f && h.Height + GreenLayout.FaceHoleRadius > 1.15f),
                "two holes at Pip's face height");
            Assert.AreEqual(1, GreenLayout.FaceHoles.Count(h => h.Height > 1.25f), "one taller (an older child like June)");
            foreach (var (across, height) in GreenLayout.FaceHoles)
            {
                Assert.Less(Math.Abs(across) + GreenLayout.FaceHoleRadius, GreenLayout.BoardHalfWidth - 0.3f, "the hole is on the board");
                Assert.Less(height + GreenLayout.FaceHoleRadius, GreenLayout.BoardHeight - 0.4f);
            }

            for (int i = 0; i < 3; i++)
            {
                GreenLayout.PhotoStand(i, out float x, out float z);
                Assert.IsFalse(InCollider(x, z, 0.28f, out string hit), $"a child behind hole {i} stands clear ({hit})");
                Assert.IsTrue(CollisionRules.InsideWalls(x, z, 0.3f) && GreenLayout.OnGreen(x, z), $"hole {i}'s stand is on the Green");
                Assert.Greater(z, GreenLayout.BoardZ, "behind the board (its face toward the path)");
                // Between the board's two legs.
                Assert.Less(Math.Abs(x - GreenLayout.BoardX), GreenLayout.BoardHalfWidth - GreenLayout.BoardLegHalf * 2f - 0.3f);
                // The photo is taken from the path, and nothing solid stands between the camera and the face.
                for (float t = 0.05f; t < 0.95f; t += 0.02f)
                {
                    float px = GreenLayout.PhotoCameraX + (x - GreenLayout.PhotoCameraX) * t;
                    float pz = GreenLayout.PhotoCameraZ + (GreenLayout.BoardZ - GreenLayout.PhotoCameraZ) * t;
                    Assert.IsFalse(InCollider(px, pz, 0.05f, out string block), $"the view of hole {i} is open ({block})");
                }
            }

            Assert.IsTrue(GreenLayout.PhotoBoardInReach(GreenLayout.BoardX, GreenLayout.BoardZ + 0.33f), "the hook answers behind the board");
            Assert.IsFalse(GreenLayout.PhotoBoardInReach(GreenLayout.PhotoCameraX, GreenLayout.PhotoCameraZ), "but not from the path");
            Assert.Less(Math.Abs(GreenLayout.PhotoCameraZ - GreenLayout.PathZ), GreenLayout.PlazaRadius, "the camera's spot is on the path's plaza side");
            Assert.AreEqual(GreenLayout.PhotoPaintPart, "PhotoPaint" + GlowLevels.Suffix, "the painted face is lit paint");
            Assert.Less(GlowLevels.IntensityFor(GreenLayout.PhotoPaintPart), GlowLevels.Lamp, "lit paint stays under the lamps");
        }

        [Test]
        public void TheAppleTubHasItsApplesAndAStandOnThePathSideForTheLaterActivity()
        {
            GreenLayout.TubStand(out float sx, out float sz);
            Assert.IsFalse(InCollider(sx, sz, 0.28f, out string hit), $"the bobbing stand is clear ({hit})");
            Assert.IsTrue(GreenLayout.OnGreen(sx, sz));
            Assert.Greater(sz, GreenLayout.TubZ, "the stand is on the path's side of the tub");
            Assert.IsTrue(GreenLayout.TubInReach(sx, sz));
            Assert.IsFalse(GreenLayout.TubInReach(GreenLayout.TubX, GreenLayout.PathZ));
            GreenLayout.BobPoint(out float bx, out float by, out float bz);
            Assert.Less(Math.Sqrt((bx - GreenLayout.TubX) * (bx - GreenLayout.TubX) + (bz - GreenLayout.TubZ) * (bz - GreenLayout.TubZ)), GreenLayout.TubRadius);
            Assert.That(by, Is.InRange(0.6f, GreenLayout.TubRimY), "the water's surface is under the rim, at a child's leaning height");
            Assert.AreEqual(6, GreenLayout.Apples);
            Assert.IsTrue(InCollider(GreenLayout.CrateX, GreenLayout.CrateZ, 0f, out _), "the crate of spare apples is solid");
        }

        [Test]
        public void TheLowWallIsASeatPipCanClimbWithAFlowerBedBehind()
        {
            Assert.That(GreenLayout.WallTop, Is.InRange(0.4f, BackyardsLayout.CrateTop), "a seat's height, no higher than the crate a tap jump climbs");
            Assert.IsTrue(InCollider((GreenLayout.WallWestX + GreenLayout.WallEastX) * 0.5f, GreenLayout.WallZ, 0f, out string name));
            StringAssert.Contains("Stone", name, "footsteps sound on stone");
            Assert.Greater(GreenLayout.WallEastX - GreenLayout.WallWestX, 12f, "room for a row of children to sit");
            Assert.Greater(GreenLayout.NorthZ - (GreenLayout.WallZ + GreenLayout.WallHalfDepth), 0.7f, "a flower bed between the wall and the hedge");
            foreach (var span in GreenLayout.LightSpans)
            {
                Assert.Greater(GreenLayout.LowestBulb(span) - GreenLayout.WallTop, 2.2f, "standing on the wall, Pip stays under the lights");
            }
        }

        [Test]
        public void ThePathRunsClearFromTheLaneToTheGateWithADetailEveryFewMetres()
        {
            for (float x = GreenLayout.WestX; x < GreenLayout.RailingX - 0.8f; x += 0.25f)
            {
                foreach (float z in new[] { -0.9f, 0f, 0.9f })
                {
                    Assert.IsFalse(InCollider(x, z, 0.3f, out string hit), $"the path at ({x}, {z}) is clear ({hit})");
                    foreach (var p in GreenLayout.Placements.Where(p => p.Solid))
                    {
                        Assert.IsFalse(Math.Abs(x - p.X) < p.HalfX + 0.3f && Math.Abs(z - p.Z) < p.HalfZ + 0.3f, $"{p.Model} stands on the path at ({x}, {z})");
                    }
                }
            }

            // Spec §4 density: along the path, a meaningful detail (a prop, a lamp, a lantern, a post or the lights overhead)
            // within 3.5 m of every point.
            var details = GreenLayout.Placements.Where(p => p.Detail).Select(p => (p.X, p.Z)).Concat(GreenLayout.LightPosts).ToList();
            foreach (var span in GreenLayout.LightSpans)
            {
                // The festoons overhead count too (a string of lit bulbs every few metres), sampled every 2 m.
                var (ax, az) = GreenLayout.LightPosts[span.From];
                var (bx, bz) = GreenLayout.LightPosts[span.To];
                float len = (float)Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
                for (float t = 0f; t <= len; t += 2f)
                {
                    details.Add((ax + (bx - ax) * t / len, az + (bz - az) * t / len));
                }
            }

            for (float x = GreenLayout.WestX; x < GreenLayout.RailingX; x += 0.5f)
            {
                float nearest = details.Min(d => (float)Math.Sqrt((d.Item1 - x) * (d.Item1 - x) + d.Item2 * d.Item2));
                Assert.Less(nearest, 3.5f, $"a detail near the path at x {x}");
            }
        }

        [Test]
        public void TheGreenIsFarFromTheCaseCullsWithTheEastLaneAndWearsNoReservedLook()
        {
            foreach (var p in GreenLayout.Placements)
            {
                // Case 01 "Lantern": the lantern table on the Green is a clue until the stamp and Nana Pearl testifies at her
                // door on the east lane; the Green's pieces keep the crowd's 1.5 m from both and stay far from every other clue.
                Assert.Greater(LanternWorld.ClueDistance(p.X, p.Z, out _, LanternWorld.OnTheLane), 25f, p.Model + " is far from every clue");
                Assert.GreaterOrEqual(LivingStreetRules.ClueDistance(p.X, p.Z, out _), LivingStreetRules.ClueClearance, p.Model + " clears the table");
                Assert.AreEqual(StreetSector.EastLane, StreetSectors.SectorOf(p.X), p.Model + " culls with the east lane");
            }

            foreach (var part in GreenLayout.Colliders)
            {
                Assert.AreEqual(StreetSector.EastLane, StreetSectors.SectorOf(part.AX), part.Name);
            }

            Assert.IsFalse(StreetSectors.Renders(StreetSectors.SectorOf(GreenLayout.PlazaX), StreetSector.WestLane), "the Green is culled from the west lane's bend");
            Assert.IsTrue(StreetSectors.Renders(StreetSectors.SectorOf(GreenLayout.PlazaX), StreetSector.Heart), "and seen from the heart");

            // Hollow Park shows a hill and a tree, never case 03's kites or bandstand wind wheel; no Player motif anywhere.
            foreach (string name in GreenLayout.Models.Concat(GreenLayout.Placements.Select(p => p.Model)))
            {
                foreach (string word in new[] { "Kite", "Wheel", "Bandstand", "Owl", "Fox", "Moth", "Moon", "Star", "Bell", "Bat" })
                {
                    StringAssert.DoesNotContain(word, name, name + " wears a reserved look");
                }
            }
        }
    }
}
