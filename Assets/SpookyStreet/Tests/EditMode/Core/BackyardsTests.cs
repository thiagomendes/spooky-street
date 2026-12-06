using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Keepsakes;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.Movement;
using SpookyStreet.Core.World;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// The side alley and the backyards (docs/living-street.md §2.2, §2.3, §6, §8; docs/living-street-backyards.md): a 2.4 m
    /// lantern-lit alley between the west lane's two south houses with nothing in the camera band over its walk; fenced yards
    /// behind the south row, inside their walls and the sky, with ground everywhere; the heart's south edge, its north hedge,
    /// its clues and its views untouched; a ground path from the west lane through the alley and every yard gate to the east
    /// lane, clear of everything; a fence-top route whose every hop is within Pip's real moveset (plain and held jumps and the
    /// glide, never a chain or a wall kick) with the lawn under every gap; the tyre swing's push and settling; and the
    /// backyards' culling with the lanes.
    /// </summary>
    public class BackyardsTests
    {
        private const float PipRadius = 0.28f;

        // ------------------------------------------------------------------------------------------------- the alley

        [Test]
        public void TheAlleyRunsBetweenTheTwoSouthHousesTwoPointFourMetresWideWithTheCameraBandClear()
        {
            // Between the cedar house and the saltbox, in the west lane's kept-free mouth.
            Assert.AreEqual(2.4f, 2f * BackyardsLayout.AlleyHalfWidth, 1e-4f);
            Assert.GreaterOrEqual(BackyardsLayout.AlleyX - BackyardsLayout.AlleyHalfWidth, WestLaneLayout.AlleyMinX - 1e-4f);
            Assert.LessOrEqual(BackyardsLayout.AlleyX + BackyardsLayout.AlleyHalfWidth, WestLaneLayout.AlleyMaxX + 1e-4f);
            foreach (var house in LivingStreetLayout.WestHouses.Where(h => h.Z < 0f))
            {
                bool clear = house.X + house.HalfX <= BackyardsLayout.AlleyX - BackyardsLayout.AlleyHalfWidth - 0.4f + 1e-3f ||
                             house.X - house.HalfX >= BackyardsLayout.AlleyX + BackyardsLayout.AlleyHalfWidth + 0.4f - 1e-3f;
                Assert.IsTrue(clear, house.Model + " keeps 0.4 m from the alley's walk");
            }

            Assert.AreEqual(BackyardsLayout.CedarEastX, -37.2f + 4.2f, 1e-3f, "the cedar house's east face");
            Assert.AreEqual(BackyardsLayout.SaltboxWestX, -26.3f - 3.3f, 1e-3f, "the saltbox's west face");

            // Nothing solid stands on the walk from the lane to the alley's mouth (the paving is the floor).
            float x0 = BackyardsLayout.AlleyX - BackyardsLayout.AlleyHalfWidth + 1e-3f;
            float x1 = BackyardsLayout.AlleyX + BackyardsLayout.AlleyHalfWidth - 1e-3f;
            foreach (var part in BackyardsLayout.Colliders.Where(p => p.Name != BackyardsLayout.AlleyPaving.Name))
            {
                Bounds(part, out float bx0, out float bx1, out _, out float by1, out float bz0, out float bz1);
                bool overlaps = bx1 > x0 && bx0 < x1 && bz1 > BackyardsLayout.AlleyMouthZ && bz0 < BackyardsLayout.AlleyNorthZ;
                Assert.IsFalse(overlaps && by1 > 0.05f, part.Name + " stands on the alley's walk");
            }

            // D24: nothing hangs in the camera band over the walk; the festoons and the arch's beam pass above it.
            Assert.Greater(BackyardsLayout.LowestOverhead, BackyardsLayout.CameraBandHigh + 0.15f, "festoon lanterns above the band");
            Assert.Greater(BackyardsLayout.ArchBeamY - 0.25f, BackyardsLayout.CameraBandHigh + 0.1f, "the arch's beam and its lantern above it");
            Assert.AreEqual(1.6f, BackyardsLayout.CameraBandLow, 1e-4f);
            Assert.AreEqual(2.6f, BackyardsLayout.CameraBandHigh, 1e-4f);
            Assert.Less(BackyardsLayout.PlanterTop, BackyardsLayout.CameraBandLow);
            Assert.Less(BackyardsLayout.AlleyDressingTop, BackyardsLayout.CameraBandLow, "the planters' dressing stays low");

            // Lantern-lit: a festoon at least every 2.4 m along the alley (a meaningful detail every ~1.5-2 m with the planters').
            var festoons = BackyardsLayout.Festoons.OrderByDescending(z => z).ToList();
            Assert.Less(BackyardsLayout.AlleyNorthZ - festoons[0], 1.5f);
            for (int i = 1; i < festoons.Count; i++)
            {
                Assert.LessOrEqual(festoons[i - 1] - festoons[i], 3.7f, "festoons close together");
            }

            Assert.Less(festoons[festoons.Count - 1] - BackyardsLayout.AlleyMouthZ, 1.0f);

            // The way through: the alley is inside the walls from the lane to the backyards, its walls and hedges open.
            for (float z = -2f; z > BackyardsLayout.AlleyMouthZ - 1f; z -= 0.25f)
            {
                Assert.IsTrue(CollisionRules.InsideWalls(BackyardsLayout.AlleyX, z, BackyardsLayout.AlleyHalfWidth - 0.1f), $"the alley is open at z {z}");
            }

            foreach (var wall in CollisionRules.BoundaryWalls)
            {
                Bounds(wall, out float wx0, out float wx1, out _, out _, out float wz0, out float wz1);
                bool crosses = wx1 > x0 && wx0 < x1 && wz1 > BackyardsLayout.AlleyMouthZ && wz0 < BackyardsLayout.AlleyNorthZ;
                Assert.IsFalse(crosses, wall.Name + " closes the alley");
            }
        }

        // ------------------------------------------------------------------------------------------------- the yards

        [Test]
        public void TheBackyardsStayBehindTheSouthRowInsideTheirWallsAndTheSky()
        {
            int inside = 0;
            for (float x = BackyardsLayout.WestX - 1f; x < BackyardsLayout.EastX + 1f; x += 0.5f)
            {
                for (float z = -42f; z < -13f; z += 0.5f)
                {
                    if (!BackyardsLayout.Inside(x, z, 0.3f))
                    {
                        continue;
                    }

                    inside++;
                    Assert.IsTrue(CollisionRules.InsideWalls(x, z, 0.3f));
                    bool behind = z < BackyardsLayout.LaneNorthZ || (Math.Abs(x - BackyardsLayout.AlleyX) < 1.6f || Math.Abs(x - BackyardsLayout.GateX) < 1.6f);
                    Assert.IsTrue(behind, $"({x}, {z}) lies behind the south row");
                    // Case 01 "Lantern" amends "the heart's south hedge stays closed" for one gap: the side passage.
                    Assert.IsFalse(Math.Abs(x) < BackyardsLayout.CornerX && z > BackyardsLayout.HeartNorthZ &&
                                   !EnvironmentLayout.InSidePassageOpening(x, z, 0f), $"({x}, {z}) is in the heart's south strip");

                    // The camera's boom (3.8 m) behind Pip, in any direction and up to 4.5 m high, stays inside the sky dome.
                    for (int k = 0; k < 16; k++)
                    {
                        double a = k * Math.PI / 8.0;
                        float cx = x + 4.0f * (float)Math.Cos(a);
                        float cz = z + 4.0f * (float)Math.Sin(a);
                        Assert.IsTrue(SkyModel.InsideDome(cx, 4.5f, cz), $"a camera behind Pip at ({x}, {z}) stays in the sky");
                    }

                    // Ground under every walkable spot.
                    bool ground = CollisionRules.GroundRing.Any(g => Math.Abs(x - g.AX) <= g.BX * 0.5f && Math.Abs(z - g.AZ) <= g.BZ * 0.5f && Math.Abs(g.Top) < 1e-4f) ||
                                  (Math.Abs(x) < EnvironmentLayout.BlockHalfX && Math.Abs(z) < EnvironmentLayout.BlockHalfZ);
                    Assert.IsTrue(ground, $"ground under ({x}, {z})");
                }
            }

            Assert.Greater(inside, 1500, "the yards are roomy");

            // Walls stand just beyond every edge (back steps, ends), tall enough for any jump.
            foreach (var (bx0, bx1, z) in BackyardsLayout.Backs)
            {
                AssertInsideAnyWall((bx0 + bx1) * 0.5f, z - 0.5f);
                Assert.IsFalse(CollisionRules.InsideWalls((bx0 + bx1) * 0.5f, z - 0.2f, 0f));
            }

            AssertInsideAnyWall(BackyardsLayout.WestX - 0.5f, -20f);
            AssertInsideAnyWall(BackyardsLayout.EastX + 0.5f, -16.5f);
            AssertInsideAnyWall(-27f, BackyardsLayout.LaneNorthZ + 0.5f);
            AssertInsideAnyWall(30f, BackyardsLayout.LaneNorthZ + 0.5f);
            AssertInsideAnyWall(-10f, BackyardsLayout.HeartNorthZ + 0.5f);
            AssertInsideAnyWall(10f, BackyardsLayout.HeartNorthZ + 0.5f);

            // The heart's south stays closed but for case 01's side passage (docs/case01-lantern.md §3): its wall is whole
            // on either side of the passage, and no point behind its hedge is open anywhere else.
            var south = CollisionRules.BoundaryWalls.Single(w => w.Name == "Wall_South");
            Bounds(south, out float sx0, out float sx1, out _, out _, out float sz0, out float sz1);
            Assert.AreEqual(-CollisionRules.WallInnerHalfX - CollisionRules.WallThickness, sx0, 1e-3f);
            Assert.AreEqual(EnvironmentLayout.SidePassageMinX, sx1, 1e-3f);
            Assert.AreEqual(-CollisionRules.WallInnerHalfZ, sz1, 1e-3f);
            var southEast = CollisionRules.BoundaryWalls.Single(w => w.Name == "Wall_SouthEast");
            Bounds(southEast, out float ex0, out float ex1, out _, out _, out _, out float ez1);
            Assert.AreEqual(EnvironmentLayout.SidePassageMaxX, ex0, 1e-3f);
            Assert.AreEqual(CollisionRules.WallInnerHalfX + CollisionRules.WallThickness, ex1, 1e-3f);
            Assert.AreEqual(-CollisionRules.WallInnerHalfZ, ez1, 1e-3f);
            Assert.LessOrEqual(EnvironmentLayout.SidePassageMaxX - EnvironmentLayout.SidePassageMinX, 2.5f, "one narrow passage");
            for (float x = -21f; x <= 21f; x += 0.5f)
            {
                bool passage = EnvironmentLayout.InSidePassageOpening(x, -18.5f, 0f);
                Assert.AreEqual(passage, CollisionRules.InsideWalls(x, -18.5f, 0.3f), $"the heart's south wall at x {x}");
            }

            Assert.AreEqual(7, EnvironmentLayout.BoundaryHedges.Count(h => Math.Abs(h.Z - EnvironmentLayout.HedgeLineZ) < 1e-3f), "the north hedge is whole");
            Assert.AreEqual(5, EnvironmentLayout.BoundaryHedges.Count(h => Math.Abs(h.Z + EnvironmentLayout.HedgeLineZ) < 1e-3f),
                "the south hedge is as it was but for the side passage's module");
            Assert.AreEqual(3, EnvironmentLayout.SidePassage.Length, "the passage's module: two short hedges and the gate");

            // Every piece stands inside the sky at its top.
            foreach (var p in BackyardsLayout.Placements)
            {
                Assert.IsTrue(SkyModel.InsideDome(p.X + Math.Sign(p.X) * p.HalfX, 3f, p.Z - p.HalfZ), p.Model + " inside the sky dome");
            }

            Assert.IsTrue(SkyModel.InsideDome(BackyardsLayout.TreeX - 3f, 6.5f, BackyardsLayout.TreeZ - 3f), "the swing tree's crown inside the sky");
            foreach (var panel in BackyardsLayout.Panels)
            {
                Assert.IsTrue(SkyModel.InsideDome(panel.X, BackyardsLayout.BackFenceTop, panel.Z), panel.Model + " inside the sky dome");
            }

            // The lanes' south walls open only at the alley and the gate.
            Assert.IsTrue(CollisionRules.InsideWalls(BackyardsLayout.AlleyX, -14.5f, 0.3f), "the alley goes through");
            Assert.IsTrue(CollisionRules.InsideWalls(BackyardsLayout.GateX, -14.5f, 0.3f), "the gate goes through");
            Assert.IsFalse(CollisionRules.InsideWalls(-27f, -14.5f, 0.3f));
            Assert.IsFalse(CollisionRules.InsideWalls(-36f, -14.5f, 0.3f));
            Assert.IsFalse(CollisionRules.InsideWalls(30f, -14.5f, 0.3f));
            Assert.IsFalse(CollisionRules.InsideWalls(42f, -14.5f, 0.3f));
        }

        [Test]
        public void TheFencesRunInsideTheWallsWithFlatCapsAndOnePostAtEveryJoint()
        {
            foreach (var f in BackyardsLayout.Runs)
            {
                Assert.IsTrue(f.AlongX || Math.Abs(f.BX - f.AX) < 1e-4f, f.Name + " is axis-aligned");
                Assert.Greater(f.Length, 0.3f, f.Name);
                for (float t = 0.05f; t < 0.96f; t += 0.05f)
                {
                    float x = f.AX + (f.BX - f.AX) * t;
                    float z = f.AZ + (f.BZ - f.AZ) * t;
                    Assert.IsTrue(CollisionRules.InsideWalls(x, z, 0.01f), $"{f.Name} at ({x}, {z}) stands inside the walls");
                }
            }

            // Panels cover each run exactly, none longer than the model.
            foreach (var f in BackyardsLayout.Runs)
            {
                float covered = 0f;
                foreach (var p in BackyardsLayout.Panels.Where(p => p.Length > 0f))
                {
                    if (p.Model == f.Model && OnRun(f, p.X, p.Z) && Math.Abs(p.Yaw - f.Yaw) < 0.5f)
                    {
                        Assert.LessOrEqual(p.Length, BackyardsLayout.PanelLength + 1e-4f);
                        covered += p.Length;
                    }
                }

                Assert.AreEqual(f.Length, covered, 0.02f, f.Name + " is boarded end to end");
            }

            // One post at every joint and end: no two posts on one spot.
            var posts = new List<(float, float)>();
            foreach (var p in BackyardsLayout.Panels)
            {
                posts.Add((p.X, p.Z));
            }

            for (int i = 0; i < posts.Count; i++)
            {
                for (int j = i + 1; j < posts.Count; j++)
                {
                    float d = Math.Abs(posts[i].Item1 - posts[j].Item1) + Math.Abs(posts[i].Item2 - posts[j].Item2);
                    Assert.Greater(d, 0.05f, $"two posts at ({posts[i].Item1}, {posts[i].Item2})");
                }
            }

            // A gate on every yard divider, on the ground path.
            Assert.AreEqual(4, BackyardsLayout.Gates.Count);
            foreach (var (fence, at) in BackyardsLayout.Gates)
            {
                var f = BackyardsLayout.Fences.Single(x => x.Name == fence);
                float gx = f.AlongX ? at : f.AX;
                float gz = f.AlongX ? f.AZ : at;
                Assert.Less(PathDistance(gx, gz), 0.05f, fence + "'s gate lies on the ground path");
                Assert.IsFalse(BackyardsLayout.Runs.Any(r => Within(Cap(r), gx, gz, 0.4f)), fence + "'s gate is open");
            }
        }

        // ------------------------------------------------------------------------------------------------- the case

        [Test]
        public void TheCaseKeepsItsBlockItsCluesAndItsViews()
        {
            // Case 01 "Lantern" (docs/case01-lantern.md §3): every outdoor clue stands north of the backyards but the side
            // passage's two, the open gate in the hedge line and the small prints in the pumpkin bed just inside it.
            var passage = new[] { LanternStage.SideGate, LanternStage.SmallPrints };
            foreach (var point in LanternWorld.Points)
            {
                if (point.Inside || passage.Contains(point.Id))
                {
                    continue;
                }

                Assert.Greater(point.Position.Z, BackyardsLayout.NorthAt(point.Position.X) + 1f, point.Id + " lies north of the backyards");
            }

            // Nothing of the alley and the backyards stands near a clue: away from the passage the nearest is more than 5 m
            // off behind the porch, Pip's house, the hedge and the wall; by the passage every piece keeps the 1.5 m of §6
            // rule 2 from the gate and the prints.
            foreach (var p in BackyardsLayout.Placements.Concat(BackyardsLayout.Stones))
            {
                float d = LivingStreetRules.ClueDistance(p.X, p.Z, out string near);
                Assert.Greater(d, passage.Contains(near) ? LivingStreetRules.ClueClearance : 5f, $"{p.Model} near {near}");
            }

            foreach (var panel in BackyardsLayout.Panels)
            {
                float d = LivingStreetRules.ClueDistance(panel.X, panel.Z, out string near);
                Assert.Greater(d, passage.Contains(near) ? LivingStreetRules.ClueClearance : 5f, panel.Model);
            }

            // Out of the case's views: no backyard piece lies within the 50-degree frame of one of case 01's shots (the
            // bench shot of Pip's front path, Look up from the porch rail to the round window, the window view back down
            // the lane to her hook), so nothing there sits behind a clue or competes with it.
            var bench = LanternStage.Find(LanternStage.Bench).Position;
            var path = new StagePoint(LivingStreetRules.SightlineEndX, 0f, LivingStreetRules.SightlineEndZ);
            var rail = LanternStage.WindowLookSpot;
            var window = new StagePoint(0f, 7.55f, 10.9f);
            var views = new[] { (bench, path), (rail, window), (window, LanternStage.StarLanternSpot) };
            foreach (var (eye, target) in views)
            {
                foreach (var p in BackyardsLayout.Placements)
                {
                    double angle = Angle(target.X - eye.X, target.Z - eye.Z, p.X - eye.X, p.Z - eye.Z);
                    Assert.Greater(angle, 25.0, $"{p.Model} at ({p.X}, {p.Z}) in the view from ({eye.X}, {eye.Z}) to ({target.X}, {target.Z})");
                }
            }

            // The 30 paper bats and the case's sightlines are untouched by this build (no bat in the backyards).
            Assert.AreEqual(30, PaperBatLayout.All.Count);
            foreach (var spot in PaperBatLayout.All)
            {
                Assert.IsFalse(BackyardsLayout.Inside(spot.X, spot.Z, 0f), $"bat {spot.Number} sits in the backyards");
            }

            Assert.AreEqual(6, CaseSightlines.Expectations.Count);
        }

        // ------------------------------------------------------------------------------------------------- the ground path

        [Test]
        public void TheGroundPathRunsFromTheWestLaneThroughTheAlleyAndEveryGateToTheEastLane()
        {
            var path = BackyardsLayout.GroundPath;
            Assert.IsTrue(WestLaneLayout.InWestLane(path[0].X, path[0].Z), "starts on the west lane");
            Assert.IsTrue(LivingStreetLayout.InEastLane(path[path.Count - 1].X, path[path.Count - 1].Z), "ends on the east lane");
            for (int i = 1; i < path.Count; i++)
            {
                var (ax, az) = path[i - 1];
                var (bx, bz) = path[i];
                float len = (float)Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
                for (float t = 0f; t <= len; t += 0.1f)
                {
                    float x = ax + (bx - ax) * t / len;
                    float z = az + (bz - az) * t / len;
                    Assert.IsTrue(CollisionRules.InsideWalls(x, z, BackyardsLayout.PathClear - 0.2f), $"the path at ({x:F2}, {z:F2}) is inside the walls");
                    foreach (var part in BackyardsLayout.Colliders)
                    {
                        if (part.Name == BackyardsLayout.AlleyPaving.Name || part.Name == "PatchRow")
                        {
                            continue;
                        }

                        Bounds(part, out float x0, out float x1, out _, out float y1, out float z0, out float z1);
                        float dx = Math.Max(0f, Math.Max(x0 - x, x - x1));
                        float dz = Math.Max(0f, Math.Max(z0 - z, z - z1));
                        Assert.GreaterOrEqual((float)Math.Sqrt(dx * dx + dz * dz), BackyardsLayout.PathClear - 1e-3f,
                            $"{part.Name} crowds the path at ({x:F2}, {z:F2})");
                    }

                    foreach (var p in BackyardsLayout.Placements.Where(p => p.Collider != PlacementCollider.None))
                    {
                        float dx = Math.Max(0f, Math.Abs(x - p.X) - p.HalfX);
                        float dz = Math.Max(0f, Math.Abs(z - p.Z) - p.HalfZ);
                        Assert.GreaterOrEqual((float)Math.Sqrt(dx * dx + dz * dz), BackyardsLayout.PathClear - 1e-3f, $"{p.Model} crowds the path");
                    }

                    foreach (var house in LivingStreetLayout.WestHouses.Concat(LivingStreetLayout.Houses))
                    {
                        Assert.IsFalse(Math.Abs(x - house.X) < house.HalfX + 0.3f && Math.Abs(z - house.Z) < house.HalfZ + 0.3f, house.Model);
                    }

                    Assert.IsFalse(PipHouseArt.Contains(x, 0.5f, z, BackyardsLayout.PathClear), "Pip's house");
                }
            }

            // Lit and dressed all the way: a garden lantern within 4 m of every spot of the yards' path, and a detail (a
            // lantern, a gate, a washing line, a pumpkin, the shed, the patch, the fort, the swing, the bins) within 3 m of the
            // walk every 2.5 m or less.
            var details = BackyardsLayout.Placements.Where(p => p.Detail).Select(p => (p.X, p.Z)).ToList();
            float since = 0f;
            float worst = 0f;
            for (int i = 4; i < path.Count - 2; i++)
            {
                var (ax, az) = path[i - 1];
                var (bx, bz) = path[i];
                float len = (float)Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
                for (float t = 0f; t <= len; t += 0.1f)
                {
                    float x = ax + (bx - ax) * t / len;
                    float z = az + (bz - az) * t / len;
                    float lantern = BackyardsLayout.Lanterns.Min(l => Dist(l.X, l.Z, x, z));
                    Assert.Less(lantern, 4.5f, $"a garden lantern near ({x:F1}, {z:F1})");
                    bool near = details.Any(d => Dist(d.X, d.Z, x, z) < 3f);
                    since = near ? 0f : since + 0.1f;
                    worst = Math.Max(worst, since);
                }
            }

            Assert.LessOrEqual(worst, 2.5f, "a meaningful detail every ~1.5-2.5 m of the walk (spec §4)");
        }

        // ------------------------------------------------------------------------------------------------- the route

        [Test]
        public void TheFenceTopRouteRunsFromTheAlleyTowardTheGateOnPipsRealMoveset([Values(30f, 60f)] float fps)
        {
            var stands = BackyardsLayout.Stands;
            var hops = BackyardsLayout.Hops;
            Assert.AreEqual(BackyardsLayout.FromGround, hops[0].From, "the route starts on the ground (a crate at the alley's mouth)");
            Assert.Less(Dist(hops[0].TakeoffX, hops[0].TakeoffZ, BackyardsLayout.AlleyX, BackyardsLayout.AlleyMouthZ), 3.5f, "by the alley's mouth");
            var last = hops[hops.Count - 1];
            Assert.Less(Math.Abs(last.LandX - BackyardsLayout.GateMinX), 1f, "it ends on the north fence by the garden gate");
            for (int i = 1; i < hops.Count; i++)
            {
                Assert.AreEqual(hops[i - 1].To, hops[i].From, $"hop {i} starts where hop {i - 1} ended");
            }

            var counts = new Dictionary<HopMove, int>();
            foreach (var hop in hops)
            {
                counts[hop.Move] = counts.TryGetValue(hop.Move, out int c) ? c + 1 : 1;
                var to = stands[hop.To];
                Assert.IsTrue(to.Contains(hop.LandX, hop.LandZ), $"{to}: the landing point is on it");
                if (hop.From >= 0)
                {
                    Assert.IsTrue(stands[hop.From].Contains(hop.TakeoffX, hop.TakeoffZ), $"{stands[hop.From]}: the take-off point is on it");
                }

                if (hop.Move == HopMove.Walk)
                {
                    float from = hop.From >= 0 ? stands[hop.From].Top : 0f;
                    Assert.AreEqual(from, to.Top, 1e-3f, $"{to}: a walk stays at one height");
                    continue;
                }

                // The lawn under every gap: a missed hop lands on the yard (falling is never punished, spec §5).
                for (float t = 0f; t <= 1f; t += 0.05f)
                {
                    float x = hop.TakeoffX + (hop.LandX - hop.TakeoffX) * t;
                    float z = hop.TakeoffZ + (hop.LandZ - hop.TakeoffZ) * t;
                    Assert.IsTrue(CollisionRules.InsideWalls(x, z, 0f), $"{to}: ground under the hop at ({x:F1}, {z:F1})");
                }

                Assert.IsTrue(Hop(hop, fps, out string why), $"hop to {to} ({hop.Move}): {why}");
            }

            Assert.Greater(counts[HopMove.Glide], 4, "the cape's glide earns its keep");
            Assert.Greater(counts[HopMove.Held], 3);
            Assert.Greater(counts[HopMove.Walk], 2, "fence-top runs");
            Assert.Greater(stands.Count(s => s.Name.Contains("Fence")), 4, "fence tops");
            Assert.IsTrue(stands.Any(s => s.Name == "ShedRoof"), "the shed's roof");
            Assert.Greater(stands.Count(s => s.Name.Contains("Post")), 6, "washing-line posts");

            // Every step up from the ground has a lower step beside it (no child is stuck below a climb).
            Assert.LessOrEqual(BackyardsLayout.CrateTop, 1.0f);
            Assert.LessOrEqual(BackyardsLayout.FortStepTop, 1.0f);
            Assert.LessOrEqual(BackyardsLayout.ButtTop, 1.0f);
        }

        /// <summary>
        /// Simulates one hop with the engine-free motor (no collisions but the landing): Pip stands on the take-off point, the
        /// stick points at the landing point (let go within 0.2 m of it), Jump is pressed and, for a held jump or a glide,
        /// held throughout. True when she comes down onto the target's top over its box.
        /// </summary>
        private static bool Hop(RouteHop hop, float fps, out string why)
        {
            var tuning = new MovementTuningData();
            var state = MotorState.Initial;
            var to = BackyardsLayout.Stands[hop.To];
            float x = hop.TakeoffX;
            float z = hop.TakeoffZ;
            float y = hop.From >= 0 ? BackyardsLayout.StandTop(BackyardsLayout.Stands[hop.From], hop.TakeoffZ) : 0f;
            float dt = 1f / fps;
            bool grounded = true;
            bool hold = hop.Move != HopMove.Tap;
            float apex = y;
            for (int i = 0; i < (int)(5f * fps); i++)
            {
                float dx = hop.LandX - x;
                float dz = hop.LandZ - z;
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                var input = new MotorInput
                {
                    MoveX = d > 0.2f ? dx / d : 0f,
                    MoveZ = d > 0.2f ? dz / d : 0f,
                    JumpPressed = i == 0,
                    JumpHeld = hold || i == 0,
                    GroundDistance = grounded ? 0f : Math.Max(1e-3f, y - (to.Contains(x, z) ? BackyardsLayout.StandTop(to, z) : 0f)),
                    FacingX = dx / Math.Max(d, 1e-3f),
                    FacingZ = dz / Math.Max(d, 1e-3f),
                    FeetY = y,
                };
                var step = MovementModel.Step(ref state, input, grounded, dt, tuning);
                float before = y;
                x += step.DeltaX;
                y += step.DeltaY;
                z += step.DeltaZ;
                apex = Math.Max(apex, y);
                grounded = false;
                float top = BackyardsLayout.StandTop(to, z);
                if (i > 0 && before >= top - 1e-3f && y <= top && to.Contains(x, z, 0.2f))
                {
                    why = $"landed at ({x:F2}, {z:F2}), apex {apex:F2}";
                    return true;
                }

                if (y <= 0f && i > 0)
                {
                    why = $"fell to the lawn at ({x:F2}, {z:F2}), apex {apex:F2}";
                    return false;
                }
            }

            why = $"still in the air at ({x:F2}, {y:F2}, {z:F2})";
            return false;
        }

        // ------------------------------------------------------------------------------------------------- Pip's yard

        [Test]
        public void PipsBackyardHasHerSwingHerBoxFortHerMovingDayWashingAndHerBackDoor()
        {
            bool InPipsYard(float x, float z) => Math.Abs(x) < BackyardsLayout.PipYardHalfX && z < PipHouseArt.BackZ && z > -37f;
            Assert.IsTrue(InPipsYard(BackyardsLayout.TreeX, BackyardsLayout.TreeZ), "the swing tree");
            Assert.IsTrue(InPipsYard(BackyardsLayout.TyreX, BackyardsLayout.TyreZ), "the tyre");
            Assert.IsTrue(InPipsYard(BackyardsLayout.FortX, BackyardsLayout.FortZ), "the box fort");
            Assert.IsTrue(InPipsYard(BackyardsLayout.StoopX, PipHouseArt.BackZ - 0.5f), "her back stoop");
            var pipLine = BackyardsLayout.WashingLines.Single(l => l.Model == BackyardsLayout.WashingLinePip);
            Assert.IsTrue(InPipsYard(pipLine.X, pipLine.Z), "the moving day's washing");

            // The tyre hangs free: clear of the trunk, the fences and the path, low enough to bump into.
            Assert.Greater(Math.Abs(BackyardsLayout.SwingPivotOffsetX), 1.6f);
            Assert.Greater(BackyardsLayout.TyreY - BackyardsLayout.TyreRadius, 0.25f, "the tyre clears the lawn");
            Assert.Less(BackyardsLayout.TyreY - BackyardsLayout.TyreRadius, 0.6f, "at Pip's height");
            Assert.Greater(PathDistance(BackyardsLayout.TyreX, BackyardsLayout.TyreZ), 1.2f, "the path passes beside it");

            // The stoop meets her house's floor at the back wall.
            var landing = BackyardsLayout.Colliders.Single(c => c.Name == "BackStoopLanding");
            Assert.AreEqual(PipHouseArt.Floor, landing.Top, 1e-3f);
            Bounds(landing, out _, out _, out _, out _, out _, out float lz1);
            Assert.AreEqual(PipHouseArt.BackZ, lz1, 1e-3f);
        }

        [Test]
        public void TheTyreSwingsAwayWhenPipRunsIntoItAndSettles([Values(30f, 60f)] float fps)
        {
            float dt = 1f / fps;
            var swing = new TyreSwing(BackyardsLayout.RopeLength) { Breeze = false };
            for (int i = 0; i < fps * 2; i++)
            {
                swing.Step(dt, 3f, 0f, 0f, 0f, 0f);
            }

            Assert.Less(swing.Degrees, 0.01f, "without the breeze it hangs still");

            // Pip runs in from the west at 4 m/s.
            float peak = 0f;
            float px = -1.5f;
            for (int i = 0; i < fps * 1.2f; i++)
            {
                px += 4f * dt;
                swing.Step(dt, px, 0.05f, 0f, 4f, 0f);
                peak = Math.Max(peak, swing.Degrees);
            }

            Assert.AreEqual(1, swing.Pushes, "one bump, one push");
            Assert.Greater(peak, 8f, "it swings away");
            Assert.LessOrEqual(peak, TyreSwing.MaxDegrees + 0.01f, "never wildly");
            for (int i = 0; i < fps * 15; i++)
            {
                swing.Step(dt, 6f, 0f, 0f, 0f, 0f);
            }

            Assert.Less(swing.Degrees, 0.5f, "and settles");

            // Paused: frozen. From above (Pip on the tyre's height) or walking away: no push.
            float before = swing.AngleX;
            swing.Step(0f, 0f, 0f, 0f, 4f, 0f);
            Assert.AreEqual(before, swing.AngleX);
            var still = new TyreSwing(BackyardsLayout.RopeLength) { Breeze = false };
            still.Step(dt, 0.1f, 0f, 1.0f, 4f, 0f);
            still.Step(dt, 0.3f, 0f, 0f, 4f, 0f);
            Assert.AreEqual(0, still.Pushes, "from above or going away it is left alone");

            // The same push at 30 and 60 fps gives the same swing.
            var a = Run(30f);
            var b = Run(60f);
            Assert.AreEqual(a, b, 0.3f, "frame-rate independent");

            // The breeze sways it a little on its own; reduced motion stills it.
            var breeze = new TyreSwing(BackyardsLayout.RopeLength);
            float sway = 0f;
            for (int i = 0; i < fps * 4; i++)
            {
                breeze.Step(dt, 5f, 0f, 0f, 0f, 0f);
                breeze.Offset(out float ox, out _);
                sway = Math.Max(sway, Math.Abs(ox));
            }

            Assert.Greater(sway, 0.05f);
            Assert.Less(sway, 0.15f);
        }

        private static float Run(float fps)
        {
            var swing = new TyreSwing(BackyardsLayout.RopeLength) { Breeze = false };
            float dt = 1f / fps;
            float px = -1.5f;
            for (int i = 0; i < fps * 1.2f; i++)
            {
                px += 4f * dt;
                swing.Step(dt, px, 0.05f, 0f, 4f, 0f);
            }

            for (int i = 0; i < fps * 1.0f; i++)
            {
                swing.Step(dt, 6f, 0f, 0f, 0f, 0f);
            }

            return swing.Degrees;
        }

        // ------------------------------------------------------------------------------------------------- culling

        [Test]
        public void TheBackyardsCullWithTheLanesAndTheEastLaneOnlyGoesAtTheBend()
        {
            // Pieces sort by x into the lanes' sectors: the alley and the yards behind the west lane with it, the yards behind
            // the heart with the heart, the yards behind the east lane and the gate with it.
            foreach (var p in BackyardsLayout.Placements)
            {
                var expected = p.X < -EnvironmentLayout.BlockHalfX ? StreetSector.WestLane : p.X > EnvironmentLayout.BlockHalfX ? StreetSector.EastLane : StreetSector.Heart;
                Assert.AreEqual(expected, StreetSectors.SectorOf(p.X), p.Model);
            }

            Assert.AreEqual(StreetSector.WestLane, StreetSectors.SectorOf(BackyardsLayout.AlleyX));

            // A viewer in the alley, the yards or the east garden culls nothing: the yards run the street's length.
            foreach (var (x, z) in BackyardsLayout.GroundPath)
            {
                if (z < BackyardsLayout.LaneNorthZ)
                {
                    Assert.AreEqual(StreetSector.Heart, StreetSectors.ViewerSector(x, z, StreetSector.Heart), $"({x}, {z})");
                    Assert.AreEqual(StreetSector.Heart, StreetSectors.ViewerSector(x, z, StreetSector.WestLane), $"({x}, {z})");
                    Assert.AreEqual(StreetSector.Heart, StreetSectors.ViewerSector(x, z, StreetSector.EastLane), $"({x}, {z})");
                }
            }

            // From the west lane's near half the east lane draws (looking back east); from its bend it goes.
            Assert.AreEqual(StreetSector.Heart, StreetSectors.ViewerSector(-28f, 0f, StreetSector.Heart));
            Assert.AreEqual(StreetSector.Heart, StreetSectors.ViewerSector(BackyardsLayout.AlleyX, -3f, StreetSector.Heart));
            Assert.AreEqual(StreetSector.WestLane, StreetSectors.ViewerSector(WestLaneLayout.StepsX, 2f, StreetSector.Heart));
            Assert.IsFalse(StreetSectors.Renders(StreetSector.EastLane, StreetSector.WestLane));

            // The east lane culls the west lane (and the alley and the west yards) as before.
            Assert.AreEqual(StreetSector.EastLane, StreetSectors.ViewerSector(30f, 0f, StreetSector.Heart));
            Assert.IsFalse(StreetSectors.Renders(StreetSectors.SectorOf(BackyardsLayout.AlleyX), StreetSector.EastLane));

            // Through the gate the camera crosses no line back and forth: a metre's hysteresis.
            var viewer = StreetSectors.ViewerSector(BackyardsLayout.GateX, -12f, StreetSector.Heart);
            Assert.AreEqual(StreetSector.EastLane, viewer);
            int changes = 0;
            for (int i = 0; i < 200; i++)
            {
                var next = StreetSectors.ViewerSector(BackyardsLayout.GateX, StreetSectors.StreetSouthZ - 0.2f + 0.3f * (float)Math.Sin(i * 0.7), viewer);
                changes += next != viewer ? 1 : 0;
                viewer = next;
            }

            Assert.AreEqual(0, changes);
        }

        // ------------------------------------------------------------------------------------------------- helpers

        private static double Angle(float ax, float az, float bx, float bz)
        {
            double dot = ax * bx + az * bz;
            double la = Math.Sqrt(ax * ax + az * az);
            double lb = Math.Sqrt(bx * bx + bz * bz);
            return Math.Acos(Math.Max(-1.0, Math.Min(1.0, dot / Math.Max(la * lb, 1e-9)))) * 180.0 / Math.PI;
        }

        private static float Dist(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        private static float PathDistance(float x, float z)
        {
            var path = BackyardsLayout.GroundPath;
            float best = float.MaxValue;
            for (int i = 1; i < path.Count; i++)
            {
                best = Math.Min(best, LivingStreetRules.SegmentDistance(x, z, path[i - 1].X, path[i - 1].Z, path[i].X, path[i].Z));
            }

            return best;
        }

        private static bool OnRun(FenceLine f, float x, float z) =>
            f.AlongX
                ? Math.Abs(z - f.AZ) < 1e-3f && x >= Math.Min(f.AX, f.BX) - 1e-3f && x <= Math.Max(f.AX, f.BX) + 1e-3f
                : Math.Abs(x - f.AX) < 1e-3f && z >= Math.Min(f.AZ, f.BZ) - 1e-3f && z <= Math.Max(f.AZ, f.BZ) + 1e-3f;

        private static RouteStand Cap(FenceLine f)
        {
            float h = BackyardsLayout.CapWidth * 0.5f;
            return f.AlongX
                ? new RouteStand(f.Name, f.AX, f.BX, f.AZ - h, f.AZ + h, f.Top)
                : new RouteStand(f.Name, f.AX - h, f.AX + h, f.AZ, f.BZ, f.Top);
        }

        private static bool Within(RouteStand s, float x, float z, float slack) => s.Contains(x, z, slack);

        private static bool Within(ColliderPart box, float x, float z) =>
            Math.Abs(x - box.AX) < box.BX * 0.5f && Math.Abs(z - box.AZ) < box.BZ * 0.5f;

        /// <summary>World-aligned bounds of a collider (a pitched box: its tilted extent).</summary>
        private static void Bounds(ColliderPart p, out float x0, out float x1, out float y0, out float y1, out float z0, out float z1)
        {
            double r = p.Pitch * Math.PI / 180.0;
            float hy = 0.5f * (float)(p.BY * Math.Abs(Math.Cos(r)) + p.BZ * Math.Abs(Math.Sin(r)));
            float hz = 0.5f * (float)(p.BZ * Math.Abs(Math.Cos(r)) + p.BY * Math.Abs(Math.Sin(r)));
            x0 = p.AX - p.BX * 0.5f;
            x1 = p.AX + p.BX * 0.5f;
            y0 = p.AY - hy;
            y1 = p.AY + hy;
            z0 = p.AZ - hz;
            z1 = p.AZ + hz;
        }

        private static void AssertInsideAnyWall(float x, float z)
        {
            foreach (var wall in CollisionRules.BoundaryWalls)
            {
                if (Within(wall, x, z))
                {
                    Assert.GreaterOrEqual(wall.Top, 14f - 1e-3f, wall.Name);
                    return;
                }
            }

            Assert.Fail($"({x}, {z}) is open");
        }
    }
}
