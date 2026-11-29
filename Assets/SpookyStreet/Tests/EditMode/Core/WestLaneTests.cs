using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Crowd;
using SpookyStreet.Core.Keepsakes;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// The west lane and its bend (docs/living-street.md §2.2, §2.3, §8, §9 phase 2 "Scale A";
    /// docs/living-street-west-lane.md): the heart's west hedge opens over z -3…+3 and nothing else of the case block
    /// changes; three porch houses with trick-or-treat doors, clear of the case and of the side alley's mouth; the lane
    /// climbs gently and bends north to stone steps closed by the cider table, with Bramble Row's roofs beyond, all
    /// inside the walls and the sky; a family walks the west lane's door round clear of every hedge, wall and house and
    /// never in the heart; and each view draws the heart plus at most one end.
    /// </summary>
    public class WestLaneTests
    {
        // ------------------------------------------------------------------------------------------------- doors

        [Test]
        public void TheWestDoorsStandOnTheWestLaneClearOfTheCase()
        {
            Assert.AreEqual(3, LivingStreetLayout.WestDoors.Count);
            Assert.AreEqual(LivingStreetLayout.EastDoors.Count + LivingStreetLayout.WestDoors.Count, LivingStreetLayout.Doors.Count);
            CollectionAssert.AreEqual(LaneHouseArt.WestHouses, LivingStreetLayout.WestDoors.Select(d => d.Id).ToArray());
            foreach (var door in LivingStreetLayout.WestDoors)
            {
                Assert.AreSame(door, LivingStreetLayout.Door(door.Id));
                Assert.IsTrue(LivingStreetLayout.IsWest(door));
                Assert.IsTrue(LivingStreetLayout.InWestLane(door.StandX, door.StandZ), door + ": stand on the west lane");
                Assert.IsFalse(LivingStreetLayout.InHeart(door.DoorX, door.DoorZ), door + " is not in the case block");
                Assert.Greater(LivingStreetRules.ClueDistance(door.StandX, door.StandZ, out _), 10f);
                StringAssert.StartsWith("street.free.door.", door.StableId, "free-world memory IDs (§6 rule 8)");
                Assert.IsTrue(CollisionRules.InsideWalls(door.StandX, door.StandZ, 0.5f), door + ": Pip can reach its steps");
                Assert.IsNotNull(LivingStreetLayout.ComingLine(door), door + ": calls through the door before it opens");
                Assert.AreEqual(door.Gag.Figures, LivingStreetLayout.NeighboursAt(door).Count, door + ": one figure per neighbour");

                double yaw = door.StandFacingYaw * Math.PI / 180.0;
                float toDoorX = door.DoorX - door.StandX;
                float toDoorZ = door.DoorZ - door.StandZ;
                Assert.Greater(toDoorX * Math.Sin(yaw) + toDoorZ * Math.Cos(yaw), 1.4, door + ": the stand faces the door");
                Assert.AreEqual(door, LivingStreetLayout.DoorInReach(door.StandX, door.StandZ), door + ": its bell is in reach at its stand");
            }

            Assert.AreEqual(LivingStreetLayout.Doors.Count, LivingStreetLayout.Doors.Select(d => d.Gag.OpenDegrees).Distinct().Count(),
                "each house answers its own way");
            Assert.AreEqual(LivingStreetLayout.Doors.Count, LivingStreetLayout.Doors.Select(d => d.Id).Distinct().Count());
            Assert.AreEqual(LivingStreetLayout.Doors.Count, LivingStreetLayout.Doors.Select(d => d.SpeakerKey).Distinct().Count());
        }

        [Test]
        public void TheHalloransPartyHouseFacesTheLaneOnTheNorthSideWithItsPorchLight()
        {
            var party = LivingStreetLayout.Door(LivingStreetLayout.Hallorans);
            Assert.AreEqual(0f, party.Yaw, "north side, front toward the lane (south, away from the moon)");
            Assert.Greater(party.Z, LivingStreetLayout.NorthLineZ);
            Assert.AreEqual(2, party.Gag.Figures, "the two Hallorans come to the door together");
            Assert.AreEqual(1.95f, DoorStoops.DeckDepth(party), 1e-4f, "their long porch, like Nana Pearl's");
            Assert.IsTrue(LivingStreetLayout.HasPorchLight(party), "its front faces away from the moon");
            foreach (string id in new[] { LivingStreetLayout.Saltbox, LivingStreetLayout.Cedar })
            {
                var door = LivingStreetLayout.Door(id);
                Assert.AreEqual(180f, door.Yaw, id + ": south side, facing the lane and the moon");
                Assert.IsFalse(LivingStreetLayout.HasPorchLight(door), id + ": lit by the moon, no porch light");
                Assert.AreEqual(0.5f, DoorStoops.DeckDepth(door), 1e-4f, id);
            }
        }

        [Test]
        public void EachWestDoorHasALitWindowBesideItForTheHallLightAndTheShadow()
        {
            foreach (var door in LivingStreetLayout.WestDoors)
            {
                DoorStoops.HallWindow(door, out float centre, out float bottom, out float top, out float width, out float wall, out float toward);
                Assert.AreEqual(door.WallLocalZ, wall, 1e-4f, door + ": the window is in the front wall");
                Assert.Greater(Math.Abs(centre - door.DoorLocalX) - width * 0.5f - LaneHouseArt.OpeningWidth * 0.5f, 0.2f, door + ": beside the door");
                Assert.AreEqual(Math.Sign(door.DoorLocalX - centre), toward, door + ": the shadow walks toward the door");
                Assert.Greater(top - bottom, 1f);
                LaneHouseArt.Footprint(door.Id, out float fw, out _);
                Assert.Less(Math.Abs(centre) + width * 0.5f, fw * 0.5f, door + ": inside the front");
                Assert.IsTrue(DoorStoops.SilhouetteBand(door, 0.5f, DoorStoops.SilhouetteBands - 3, out _, out _, out _, out _),
                    door + ": the head crosses mid-window");
            }
        }

        // ------------------------------------------------------------------------------------------------- map

        [Test]
        public void TheWestHousesFitTheLaneTheAlleysMouthAndTheSky()
        {
            foreach (var house in LivingStreetLayout.WestHouses)
            {
                EnvironmentLayout.Size(house.Model, out float w, out float d);
                EnvironmentLayout.Footprint(w, d, house.Yaw, out float hx, out float hz);
                Assert.AreEqual(hx, house.HalfX, 1e-4f);
                Assert.LessOrEqual(house.X + hx, -EnvironmentLayout.BlockHalfX - 1f, house.Model + " stays west of the heart");
                Assert.GreaterOrEqual(house.X - hx, WestLaneLayout.WestHedgeX + 0.4f, house.Model + " stays inside the west end");
                Assert.LessOrEqual(house.Z + hz, EnvironmentLayout.HedgeLineZ - 0.4f, house.Model + " north edge");
                Assert.GreaterOrEqual(house.Z - hz, WestLaneLayout.WestSouthHedgeZ + 0.4f, house.Model + " south edge");
                Assert.IsTrue(SkyModel.InsideDome(house.X - hx, 13.5f, house.Z + Math.Sign(house.Z) * hz), house.Model + " inside the sky dome");
                if (house.Z < 0f)
                {
                    bool inAlley = house.X + hx > WestLaneLayout.AlleyMinX && house.X - hx < WestLaneLayout.AlleyMaxX;
                    Assert.IsFalse(inAlley, house.Model + " keeps the side alley's mouth free (a later build)");
                }

                // Clear of the bend's ramp, steps and landing.
                Assert.IsTrue(house.X + hx < WestLaneLayout.StepsX - WestLaneLayout.LandingHalfWidth ||
                              house.X - hx > WestLaneLayout.StepsX + WestLaneLayout.LandingHalfWidth ||
                              house.Z + hz < WestLaneLayout.RampStartZ, house.Model + " clear of the bend");
            }

            // The alley's mouth is 2.4 m and more between the two south houses.
            Assert.GreaterOrEqual(WestLaneLayout.AlleyMaxX - WestLaneLayout.AlleyMinX, 2.4f + 0.8f - 1e-4f);

            // The lane's walking lines stay clear of every house and prop.
            foreach (var p in LivingStreetLayout.WestHouses.Concat(WestLaneLayout.Props))
            {
                for (float x = -45f; x < -22.5f; x += 0.25f)
                {
                    foreach (float z in new[] { LivingStreetLayout.NorthLineZ, LivingStreetLayout.SouthLineZ, 0.4f, -0.4f })
                    {
                        bool inside = Math.Abs(x - p.X) < p.HalfX + 0.3f && Math.Abs(z - p.Z) < p.HalfZ + 0.3f;
                        Assert.IsFalse(inside, $"{p.Model} at ({p.X}, {p.Z}) stands on a walking line at ({x}, {z})");
                    }
                }
            }
        }

        [Test]
        public void TheWestGapOpensTheHeartAndTheWallsHoldTheWestLane()
        {
            Assert.IsTrue(CollisionRules.InsideWalls(-30f, 0f, 0.3f), "the lane is open");
            Assert.IsTrue(CollisionRules.InsideWalls(-21.9f, 0f, 0.3f), "the gap is open");
            Assert.IsTrue(CollisionRules.InsideWalls(-37f, 13.4f, 0.3f), "the landing in front of the cider table");
            Assert.IsFalse(CollisionRules.InsideWalls(-37f, 15.5f, 0.3f), "behind the cider table: closed");
            Assert.IsFalse(CollisionRules.InsideWalls(-30f, -15f, 0.3f), "past the lane's south edge");
            Assert.IsFalse(CollisionRules.InsideWalls(-46.5f, 0f, 0.3f), "past the lane's west end");
            Assert.IsFalse(CollisionRules.InsideWalls(-23f, -16f, 0.3f), "the heart's south-west corner stays closed");
            Assert.IsFalse(CollisionRules.InsideWalls(-30f, 18.5f, 0.3f), "the north stays closed");
            Assert.IsTrue(CollisionRules.InsideWalls(-17f, 0f, 0.3f), "the heart is unchanged");

            AssertInsideAnyWall(CollisionRules.WallInnerWestX - 0.5f, 0f);
            AssertInsideAnyWall(-34f, CollisionRules.WallInnerWestLaneSouthZ - 0.5f);
            AssertInsideAnyWall(-34f, CollisionRules.WallInnerHalfZ + 0.5f);
            AssertInsideAnyWall(-CollisionRules.WallInnerHalfX - 0.5f, -16f);
            AssertInsideAnyWall(-CollisionRules.WallInnerHalfX - 0.5f, -18.5f);
            AssertInsideAnyWall(WestLaneLayout.StepsX, WestLaneLayout.TableWallZ + 0.5f);
            AssertInsideAnyWall(WestLaneLayout.SlotWestX + 0.5f, 16.5f);
            AssertInsideAnyWall(WestLaneLayout.SlotEastX - 0.5f, 16.5f);

            // Hedge modules butt along the lane's edges with no hole, except the steps' slot in the north row.
            var north = WestLaneLayout.Hedges.Where(h => Math.Abs(h.Z - EnvironmentLayout.HedgeLineZ) < 1e-3f).Select(h => h.X).OrderBy(x => x).ToList();
            var south = WestLaneLayout.Hedges.Where(h => Math.Abs(h.Z - WestLaneLayout.WestSouthHedgeZ) < 0.2f).Select(h => h.X).OrderBy(x => x).ToList();
            var west = WestLaneLayout.Hedges.Where(h => h.X <= WestLaneLayout.WestHedgeX + 1e-3f).Select(h => h.Z).OrderBy(z => z).ToList();
            // The south row opens only where the side alley goes through to the backyards (its garden arch stands there).
            AssertRun(south.Where(x => x > BackyardsLayout.AlleyGapMaxX).Select(x => -x).OrderBy(x => x).ToList(), EnvironmentLayout.BlockHalfX,
                -BackyardsLayout.AlleyGapMaxX, "south (east of the alley)");
            AssertRun(south.Where(x => x < BackyardsLayout.AlleyGapMinX).Select(x => -x).OrderBy(x => x).ToList(), -BackyardsLayout.AlleyGapMinX,
                -WestLaneLayout.WestEndX - 0.5f, "south (west of the alley)");
            foreach (float x in south)
            {
                Assert.IsTrue(x + EnvironmentLayout.HedgeLength * 0.5f <= BackyardsLayout.AlleyGapMinX + 1e-3f ||
                              x - EnvironmentLayout.HedgeLength * 0.5f >= BackyardsLayout.AlleyGapMaxX - 1e-3f, $"a hedge at x = {x} fills the alley");
            }
            AssertRun(west, WestLaneLayout.WestSouthZ, EnvironmentLayout.BlockHalfZ, "west");
            AssertRun(north.Where(x => x > WestLaneLayout.SlotEastX - 1f).Select(x => -x).OrderBy(x => x).ToList(),
                EnvironmentLayout.BlockHalfX, -(WestLaneLayout.SlotEastX - 1f), "north (east of the slot)");
            AssertRun(north.Where(x => x < WestLaneLayout.SlotWestX + 1f).Select(x => -x).OrderBy(x => x).ToList(),
                -(WestLaneLayout.SlotWestX + 1f), -WestLaneLayout.WestEndX - 0.5f, "north (west of the slot)");
            foreach (float x in north)
            {
                Assert.IsTrue(x + EnvironmentLayout.HedgeLength * 0.5f <= WestLaneLayout.SlotWestX + 1f + 1e-3f ||
                              x - EnvironmentLayout.HedgeLength * 0.5f >= WestLaneLayout.SlotEastX - 1f - 1e-3f, $"a hedge at x = {x} fills the slot");
            }

            // The heart: its north hedge stays closed, and only the two lane gaps open its sides.
            Assert.AreEqual(7, EnvironmentLayout.BoundaryHedges.Count(h => Math.Abs(h.Z - EnvironmentLayout.HedgeLineZ) < 1e-3f), "the north row is whole");
            Assert.AreEqual(-3f, EnvironmentLayout.WestGapMinZ);
            Assert.AreEqual(3f, EnvironmentLayout.WestGapMaxZ);
        }

        [Test]
        public void NothingOfTheCaseBlockMovedNoBatSitsInTheGapAndTheGroundCoversTheLane()
        {
            // No keepsake bat perches on the west hedge or in the gap's air (the 30 stay as tested).
            Assert.AreEqual(30, PaperBatLayout.All.Count);
            foreach (var spot in PaperBatLayout.All)
            {
                bool westEdge = spot.X < -EnvironmentLayout.HedgeLineX + 1.5f;
                Assert.IsFalse(westEdge && spot.Z > EnvironmentLayout.WestGapMinZ - 1f && spot.Z < EnvironmentLayout.WestGapMaxZ + 1f,
                    $"bat {spot.Number} sits where the west gap opened");
            }

            // The lawn grid and the ground ring run on under the whole west lane and its bend.
            Assert.LessOrEqual(EnvironmentLayout.LawnMinX, WestLaneLayout.WestEndX - 1f);
            for (float x = WestLaneLayout.WestEndX + 0.25f; x < -EnvironmentLayout.BlockHalfX; x += 0.5f)
            {
                for (float z = WestLaneLayout.WestSouthZ + 0.25f; z < EnvironmentLayout.BlockHalfZ; z += 0.5f)
                {
                    Assert.IsTrue(CollisionRules.GroundRing.Any(g => Math.Abs(x - g.AX) < g.BX * 0.5f && Math.Abs(z - g.AZ) < g.BZ * 0.5f && g.Top >= -1e-4f),
                        $"ground under ({x}, {z})");
                }
            }
        }

        // ------------------------------------------------------------------------------------------------- the bend

        [Test]
        public void TheLaneClimbsGentlyToALandingClosedByTheCiderTable()
        {
            float pitch = (float)(Math.Atan2(WestLaneLayout.RampTop, WestLaneLayout.RampEndZ - WestLaneLayout.RampStartZ) * 180.0 / Math.PI);
            Assert.Less(pitch, 6f, "a gentle climb");
            float last = 0f;
            for (float z = 2f; z < WestLaneLayout.TableWallZ; z += 0.05f)
            {
                float y = WestLaneLayout.GroundY(WestLaneLayout.StepsX, z);
                Assert.GreaterOrEqual(y, last - 1e-4f, $"the way up never drops (z {z:F2})");
                Assert.LessOrEqual(y - last, WestLaneLayout.StepRise + 0.03f, $"no riser taller than a step (z {z:F2})");
                last = y;
            }

            Assert.AreEqual(WestLaneLayout.LandingY, last, 1e-4f, "the landing");
            Assert.AreEqual(1.5f, WestLaneLayout.LandingY, 1e-4f);
            Assert.AreEqual(0f, WestLaneLayout.GroundY(-30f, 0f), "the lane itself stays level (the doors and walkers stand on it)");

            // The table stands across the landing, in front of the wall, wider than the steps: it closes the way.
            Assert.Less(WestLaneLayout.TableZ + WestLaneLayout.TableHalfDepth, WestLaneLayout.TableWallZ + 1e-3f);
            Assert.Greater(WestLaneLayout.TableHalfWidth * 2f, WestLaneLayout.StepsHalfWidth * 1.4f);
            Assert.IsTrue(CollisionRules.InsideWalls(WestLaneLayout.TableViewX, WestLaneLayout.TableViewZ, 0.3f), "the child reaches the table's front");
            foreach (var (x, z, _, recipe) in WestLaneLayout.Chatters)
            {
                Assert.IsFalse(CollisionRules.InsideWalls(x, z, 0f), recipe + " stands beyond the wall, out of reach");
                Assert.Greater(z, WestLaneLayout.TableZ, recipe + " behind the table");
                var r = CrowdKit.Find(recipe);
                Assert.IsNotNull(r, recipe);
                Assert.IsTrue(r.IsGrownUp, recipe);
                Assert.IsTrue(CrowdLooks.IsAllowed(recipe), recipe);
            }

            // Every collider's top is standable and under the walls' reach; their names give stone footsteps.
            foreach (var part in WestLaneLayout.Colliders)
            {
                Assert.LessOrEqual(part.Top, CollisionRules.HighestStandableTop, part.Name);
                bool table = part.Name.IndexOf("Table", StringComparison.Ordinal) >= 0;
                StringAssert.Contains(table ? "Table" : "Stone", part.Name);
                if (part.Name == "BendStonePaving")
                {
                    Assert.Less(part.Pitch, 0f, "the ramp's front (toward the lane) tips down");
                }
            }
        }

        [Test]
        public void TheBendAndBrambleRowStayInsideTheSkyAndBeyondTheNorthWall()
        {
            foreach (var p in WestLaneLayout.Bend)
            {
                Assert.IsTrue(SkyModel.InsideDome(p.X, p.Y + 3f, p.Z), p.Model + " inside the sky dome");
            }

            // Bramble Row's skyline: tall narrow roofs (up to 12 m over its bank, chimneys included) beyond the north wall,
            // inside the sky.
            float baseY = WestLaneLayout.SkylineBaseY;
            Assert.Greater(WestLaneLayout.SkylineZ, CollisionRules.WallInnerHalfZ + CollisionRules.WallThickness, "beyond the walls");
            foreach (float dx in new[] { -7.4f, 7.4f })
            {
                foreach (float dz in new[] { 0f, 4.2f })
                {
                    Assert.IsTrue(SkyModel.InsideDome(WestLaneLayout.SkylineX + dx, baseY + 12f, WestLaneLayout.SkylineZ + dz),
                        $"the skyline's corner ({dx}, {dz}) inside the sky dome");
                }
            }

            // From the heart's gap the steps and the cider table sit behind the Hallorans' house (around the bend).
            var party = LivingStreetLayout.WestHouses.First(h => h.Model == EnvironmentLayout.WestLotHallorans);
            for (float z = EnvironmentLayout.WestGapMinZ + 0.5f; z <= EnvironmentLayout.WestGapMaxZ - 0.5f; z += 0.5f)
            {
                Assert.IsTrue(Crosses(-EnvironmentLayout.BlockHalfX + 0.5f, z, WestLaneLayout.TableX, WestLaneLayout.TableZ, party),
                    $"from the gap at z {z} the cider table shows past the party house");
            }
        }

        private static bool Crosses(float ax, float az, float bx, float bz, Placement box)
        {
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                float x = ax + (bx - ax) * t;
                float z = az + (bz - az) * t;
                if (Math.Abs(x - box.X) < box.HalfX && Math.Abs(z - box.Z) < box.HalfZ)
                {
                    return true;
                }
            }

            return false;
        }

        // ------------------------------------------------------------------------------------------------- crowd

        [Test]
        public void TheWestFamilyWalksItsDoorRoundClearOfEverythingAndNeverInTheHeart()
        {
            var route = CrowdRoutes.West.Single();
            Assert.IsNull(route.PorchExcursion, "the west family never crosses the heart");
            Assert.AreEqual(route.Plain[0].X, route.Plain[route.Plain.Length - 1].X, 1e-4f, "closes its loop");
            Assert.AreEqual(route.Plain[0].Z, route.Plain[route.Plain.Length - 1].Z, 1e-4f, "closes its loop");
            CollectionAssert.AreEquivalent(LivingStreetLayout.WestDoors.Select(d => d.Id),
                route.Lap(false).Where(n => n.Kind == RouteNodeKind.Door).Select(n => n.DoorId), "every west door on its round");
            Assert.AreEqual(1, route.Members.Count(m => m.Look.Body == CrowdBodyKind.GrownUp));
            Assert.GreaterOrEqual(route.Members.Count(m => m.Look.Body == CrowdBodyKind.SmallChild), 1);
            foreach (var m in route.Members)
            {
                Assert.IsTrue(CrowdLooks.IsAllowed(m.Look.Recipe), m.Look.Recipe);
                Assert.AreEqual(CrowdKit.WalkSpeed(m.Look.Model), CrowdKit.WalkSpeed(m.Look.Body == CrowdBodyKind.GrownUp ? CrowdKit.AdultModel : CrowdKit.ChildModel), 1e-4f);
            }

            var all = CrowdRoutes.Street.SelectMany(r => r.Members).Select(m => m.Look.Recipe).ToList();
            Assert.AreEqual(all.Count, all.Distinct().Count(), "every walker on the street wears its own recipe");

            // 15 simulated minutes of the west lane alone (no other family to queue behind): every pose inside the walls,
            // on the west lane, out of every obstacle, far from every clue; every west door rung.
            var crowd = new CrowdClock(CrowdRoutes.West);
            var rings = LivingStreetLayout.WestDoors.ToDictionary(d => d.Id, d => 0);
            var events = new List<CrowdEvent>();
            float closest = float.MaxValue;
            string where = null;
            for (int frame = 0; frame < 60 * 60 * 15; frame++)
            {
                events.Clear();
                crowd.Advance(1f / 60f, new CrowdInputs { PipX = 0f, PipZ = -40f, PipOutside = true, CaseOpen = true }, events);
                foreach (var e in events.Where(e => e.Kind == CrowdEventKind.DoorRung && e.Ring == 1))
                {
                    rings[e.DoorId]++;
                }

                if (frame % 6 != 0)
                {
                    continue;
                }

                Assert.AreEqual(0, crowd.WalkersInHeart, "never in the case block");
                for (int w = 0; w < crowd.WalkerCount; w++)
                {
                    var p = crowd.Poses[w];
                    Assert.IsTrue(CollisionRules.InsideWalls(p.X, p.Z, 0.3f), $"walker {w} at ({p.X:F2}, {p.Z:F2}) leaves the street");
                    Assert.IsTrue(LivingStreetLayout.InWestLane(p.X, p.Z), $"walker {w} at ({p.X:F2}, {p.Z:F2}) leaves the west lane");
                    Assert.Greater(LivingStreetRules.ClueDistance(p.X, p.Z, out _), 10f);
                    float o = StreetObstacles.Clearance(p.X, p.Z, out string what);
                    if (o < closest)
                    {
                        closest = o;
                        where = $"walker {w} at ({p.X:F2}, {p.Z:F2}) by {what}";
                    }
                }
            }

            TestContext.WriteLine($"west doors rung: {string.Join(", ", rings)}; closest to an obstacle {closest:F2} m ({where})");
            Assert.IsTrue(rings.Values.All(v => v >= 2), "every west door is visited, lap after lap");
            Assert.Greater(closest, 0f, where);
        }

        [Test]
        public void TheWestPathsKeepClearOfHedgesWallsHousesAndProps()
        {
            // As TrickOrTreatTests proves the slice's: every member's slot along the rounded path.
            foreach (var route in CrowdRoutes.West)
            {
                var lap = route.Lap(false).ToList();
                lap.Add(lap[1]);
                var path = CrowdPath.Build(null, lap);
                float worst = float.MaxValue;
                string where = null;
                for (float s = 0f; s < path.Length; s += 0.05f)
                {
                    foreach (var member in route.Members)
                    {
                        path.At(s - member.Back, out float x, out float z, out float hx, out float hz);
                        float px = x + hz * member.Lateral;
                        float pz = z - hx * member.Lateral;
                        float c = StreetObstacles.Clearance(px, pz, out string what);
                        if (c < worst)
                        {
                            worst = c;
                            where = $"{route.Id} {member.Look} at ({px:F2}, {pz:F2}) by {what}";
                        }

                        Assert.IsFalse(LivingStreetLayout.InHeart(px, pz), $"{route.Id} at ({px:F2}, {pz:F2}) is in the heart");
                    }
                }

                TestContext.WriteLine($"{route.Id}: closest to an obstacle {worst:F2} m ({where})");
                Assert.GreaterOrEqual(worst, StreetObstacles.WalkerClearance, where);
            }
        }

        // ------------------------------------------------------------------------------------------------- people

        [Test]
        public void TheWestLanePeopleAreGrownUpsInTheirOwnClothesOnePartPerSlot()
        {
            var ids = LivingStreetLayout.WestDoors.SelectMany(LivingStreetLayout.NeighboursAt).ToList();
            CollectionAssert.AreEquivalent(ids, CrowdKit.NeighboursWest.Select(n => n.Id), "one recipe for every neighbour in a doorway");
            var seen = new HashSet<string>();
            foreach (var n in CrowdKit.WestPeople)
            {
                Assert.AreSame(n, CrowdKit.Find(n.Id), n.Id);
                Assert.AreEqual(CrowdKit.NeighbourWestModel, n.Model, n.Id + ": the west lane's own file and atlas");
                Assert.IsTrue(n.IsGrownUp, n.Id);
                Assert.IsTrue(CrowdLooks.IsAllowed(n.Id), n.Id);
                var slots = new HashSet<string>();
                foreach (string part in n.Parts)
                {
                    string slot = CrowdKit.SlotOf(n.Model, part);
                    Assert.IsNotNull(slot, $"{n.Id}: {part} is a west lane part");
                    Assert.IsTrue(slots.Add(slot), $"{n.Id}: two parts in {slot}");
                }

                foreach (string required in new[] { CrowdKit.SlotBody, CrowdKit.SlotHands, CrowdKit.SlotShoes, CrowdKit.SlotHead, CrowdKit.SlotHair })
                {
                    Assert.IsTrue(slots.Contains(required), n.Id + " has no " + required);
                }

                var sorted = n.Parts.OrderBy(p => p, StringComparer.Ordinal);
                Assert.IsTrue(seen.Add(string.Join(",", sorted)), n.Id + " repeats another look");
            }

            var names = new HashSet<string>();
            foreach (var p in CrowdKit.NeighbourWestParts)
            {
                Assert.IsTrue(names.Add(p.Name), "duplicate part " + p.Name);
                StringAssert.DoesNotContain("_LOD", p.Name.ToUpperInvariant());
                foreach (var word in CrowdKit.ReservedWords)
                {
                    StringAssert.DoesNotContain(word, p.Name, "living-street §3.4 rule 6: reserved look");
                }
            }

            Assert.AreSame(CrowdKit.NeighbourWestParts, CrowdKit.PartsOf(CrowdKit.NeighbourWestModel));
            Assert.AreEqual(CrowdKit.WalkSpeed(CrowdKit.AdultModel), CrowdKit.WalkSpeed(CrowdKit.NeighbourWestModel), "the grown-up body's clips");
            CollectionAssert.AreEquivalent(Names(CrowdClipTimings.For(CrowdKit.AdultModel)), Names(CrowdClipTimings.For(CrowdKit.NeighbourWestModel)));
            Assert.IsNull(CrowdKit.SlotOf(CrowdKit.NeighbourModel, "Body_HalloranA"), "the east lane's neighbours' file is unchanged");
        }

        private static IEnumerable<string> Names(IReadOnlyList<CrowdClipTiming> t) => t.Select(c => c.Name);

        // ------------------------------------------------------------------------------------------------- sectors

        [Test]
        public void EachViewDrawsTheHeartAndAtMostOneEnd()
        {
            // The west lane culls the east lane from its bend on (backyards build: just through the gap the camera looks back
            // east over the heart, and the east lane's houses stay drawn there).
            var viewer = StreetSector.Heart;
            for (float x = 0f; x > -46f; x -= 0.1f)
            {
                viewer = StreetSectors.ViewerSector(x, viewer);
                if (x > StreetSectors.WestCullX - StreetSectors.Hysteresis + 1e-3f)
                {
                    Assert.AreEqual(StreetSector.Heart, viewer, $"x {x:F1}: short of the bend both lanes may draw");
                }

                if (x < StreetSectors.WestCullX - StreetSectors.Hysteresis - 1e-3f)
                {
                    Assert.AreEqual(StreetSector.WestLane, viewer, $"x {x:F1}");
                    Assert.AreEqual(1, StreetSectors.EndsDrawn(viewer), "the west lane and the heart only");
                    Assert.IsFalse(StreetSectors.Renders(StreetSector.EastLane, viewer));
                }
            }

            for (float x = -46f; x < 46f; x += 0.1f)
            {
                viewer = StreetSectors.ViewerSector(x, viewer);
                if (x > EnvironmentLayout.BlockHalfX + StreetSectors.Hysteresis + 1e-3f)
                {
                    Assert.AreEqual(StreetSector.EastLane, viewer, $"x {x:F1}");
                    Assert.IsFalse(StreetSectors.Renders(StreetSector.WestLane, viewer));
                }
            }

            Assert.IsTrue(StreetSectors.Renders(StreetSector.Heart, StreetSector.WestLane));
            Assert.IsTrue(StreetSectors.Renders(StreetSector.Heart, StreetSector.EastLane));

            // No flicker on an edge: a camera swaying a few centimetres across a line keeps its sector.
            viewer = StreetSectors.ViewerSector(StreetSectors.WestCullX - 2f, StreetSector.Heart);
            Assert.AreEqual(StreetSector.WestLane, viewer);
            int changes = 0;
            for (int i = 0; i < 200; i++)
            {
                var next = StreetSectors.ViewerSector(StreetSectors.WestCullX - 0.1f + 0.3f * (float)Math.Sin(i * 0.7), viewer);
                changes += next != viewer ? 1 : 0;
                viewer = next;
            }

            Assert.AreEqual(0, changes, "the hysteresis holds at the bend");
            viewer = StreetSectors.ViewerSector(24f, StreetSector.Heart);
            Assert.AreEqual(StreetSector.EastLane, viewer);
            for (int i = 0; i < 200; i++)
            {
                var next = StreetSectors.ViewerSector(22.1f + 0.3f * (float)Math.Sin(i * 0.7), viewer);
                changes += next != viewer ? 1 : 0;
                viewer = next;
            }

            Assert.AreEqual(0, changes, "and at the east gap");

            // Every west lane house, door, prop and the bend lies in the west sector, every east one in the east.
            foreach (var p in LivingStreetLayout.WestHouses.Concat(WestLaneLayout.Props).Concat(WestLaneLayout.Bend))
            {
                Assert.AreEqual(StreetSector.WestLane, StreetSectors.SectorOf(p.X), p.Model);
            }

            foreach (var p in LivingStreetLayout.Houses.Concat(LivingStreetLayout.Props))
            {
                Assert.AreEqual(StreetSector.EastLane, StreetSectors.SectorOf(p.X), p.Model);
            }
        }

        // ------------------------------------------------------------------------------------------------- helpers

        private static void AssertRun(List<float> centres, float from, float to, string edge)
        {
            float reach = from;
            foreach (float c in centres)
            {
                Assert.LessOrEqual(c - EnvironmentLayout.HedgeLength * 0.5f, reach + 1e-3f, $"gap in the west lane's {edge} hedge before {c}");
                reach = Math.Max(reach, c + EnvironmentLayout.HedgeLength * 0.5f);
            }

            Assert.GreaterOrEqual(reach, to - 1e-3f, $"the west lane's {edge} hedge stops short");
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
    }
}
