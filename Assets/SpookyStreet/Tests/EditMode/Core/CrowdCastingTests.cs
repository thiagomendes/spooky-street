using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Crowd;
using SpookyStreet.Core.LivingStreet;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// The families the crowd draws lap by lap (<see cref="CrowdCasting"/>, crowd kit v2): lap 0 is each route's own
    /// members, every family fits its route's places body for body (so the clock's walk numbers hold), no family and no
    /// walker can be on the street twice at once, and the kit's combinations and the named residents all walk.
    /// </summary>
    public class CrowdCastingTests
    {
        [Test]
        public void LapZeroIsEachRoutesOwnMembers()
        {
            foreach (var route in CrowdRoutes.Street)
            {
                var first = CrowdCasting.FamiliesOf(route)[0];
                CollectionAssert.AreEqual(route.Members.Select(m => m.Look.Recipe), first, route.Id);
                Assert.AreEqual(0, CrowdCasting.FamilyIndex(route, 0));
            }
        }

        [Test]
        public void EveryFamilyFitsItsRoutesPlacesBodyForBody()
        {
            foreach (var route in CrowdRoutes.Street)
            {
                var families = CrowdCasting.FamiliesOf(route);
                Assert.GreaterOrEqual(families.Length, 3, route.Id + " draws from several families");
                for (int f = 0; f < families.Length; f++)
                {
                    var family = families[f];
                    Assert.AreEqual(route.Size, family.Length, $"{route.Id} family {f}");
                    Assert.AreEqual(family.Length, family.Distinct().Count(), $"{route.Id} family {f}: each a different costume");
                    int grownUps = 0;
                    for (int m = 0; m < family.Length; m++)
                    {
                        var look = CrowdCasting.Look(route, f, m);
                        Assert.IsNotNull(look.KitRecipe, family[m] + " is a kit recipe");
                        Assert.IsTrue(CrowdLooks.IsAllowed(family[m]), family[m]);
                        var place = route.Members[m].Look;
                        Assert.IsTrue(CrowdCasting.SameBody(place.Model, look.Model),
                            $"{route.Id} family {f}: {family[m]} takes a {CrowdKit.BaseBody(place.Model)} place");
                        // the clock was built with the place's numbers: they are this look's too
                        Assert.AreEqual(CrowdKit.WalkSpeed(place.Model), CrowdKit.WalkSpeed(look.Model), 1e-5f);
                        Assert.AreEqual(CrowdClipTimings.WalkStartEndPhase(place.Model), CrowdClipTimings.WalkStartEndPhase(look.Model), 1e-6f);
                        foreach (string clip in new[] { CrowdClipTimings.WalkStart, CrowdClipTimings.WalkStop })
                        {
                            Assert.AreEqual(CrowdClipTimings.WalkTransitionDistance(clip, place.Model),
                                CrowdClipTimings.WalkTransitionDistance(clip, look.Model), 1e-6f);
                        }

                        Assert.AreEqual(place.Body, look.Body);
                        grownUps += look.Body == CrowdBodyKind.GrownUp ? 1 : 0;
                    }

                    Assert.AreEqual(1, grownUps, $"{route.Id} family {f}: one grown-up with the children");
                }
            }
        }

        [Test]
        public void NoFamilyAndNoWalkerCanBeOnTheStreetTwiceAtOnce()
        {
            // every route draws only its own families, and no recipe is in two routes' lists: whatever lap each group is
            // on, the families in view are all different, and so are the walkers
            var owner = new Dictionary<string, string>();
            var familyKeys = new HashSet<string>();
            foreach (var route in CrowdRoutes.Street)
            {
                foreach (var family in CrowdCasting.FamiliesOf(route))
                {
                    Assert.IsTrue(familyKeys.Add(string.Join(",", family.OrderBy(x => x))), "a family repeats");
                    foreach (string id in family)
                    {
                        if (owner.TryGetValue(id, out string other))
                        {
                            Assert.AreEqual(route.Id, other, $"{id} walks on both {other} and {route.Id}");
                        }

                        owner[id] = route.Id;
                    }
                }

                var all = CrowdCasting.FamiliesOf(route).SelectMany(f => f).ToList();
                Assert.AreEqual(all.Count, all.Distinct().Count(), route.Id + ": a walker in two of its families");
            }

            // any combination of laps: the street's walkers are all different
            var routes = CrowdRoutes.Street.ToList();
            for (int lap = 0; lap < 24; lap++)
            {
                var shown = new List<string>();
                for (int g = 0; g < routes.Count; g++)
                {
                    int f = CrowdCasting.FamilyIndex(routes[g], lap * (g + 1) + g);
                    shown.AddRange(CrowdCasting.FamiliesOf(routes[g])[f]);
                }

                Assert.AreEqual(shown.Count, shown.Distinct().Count(), "laps " + lap);
            }
        }

        [Test]
        public void TheKitsCombinationsAndTheNamedResidentsAllWalk()
        {
            var used = new HashSet<string>(CrowdCasting.AllRecipes());
            foreach (var w in CrowdKit.Walkers.Concat(CrowdKit.WalkersV2))
            {
                Assert.IsTrue(used.Contains(w.Id), w.Id + " never walks the street");
            }

            foreach (string id in new[] { "PennTwinSkeleton", "PennTwinGhost", "PennMum", "Theo", "TheoDad" })
            {
                Assert.IsTrue(used.Contains(id), id);
            }

            Assert.IsFalse(used.Contains("CoachAmara"), "Amara leads the Lantern Walk, not a family");
            // the Penns walk together with their mum, Theo with his dad
            var families = CrowdRoutes.Street.SelectMany(r => CrowdCasting.FamiliesOf(r)).ToList();
            Assert.IsTrue(families.Any(f => f.Contains("PennTwinSkeleton") && f.Contains("PennTwinGhost") && f.Contains("PennMum")));
            Assert.IsTrue(families.Any(f => f.Length == 2 && f.Contains("Theo") && f.Contains("TheoDad")));
            // the older child walks: a family of two older children with a grown-up
            Assert.IsTrue(families.Any(f => f.Count(id => CrowdKit.Find(id).Model == CrowdKit.OlderModel) == 2));
        }

        [Test]
        public void NoFamilyWearsTheCoachsOrTheDoorNeighboursClothes()
        {
            // Coach Amara leads the Lantern Walk in her own scarecrow look, and the Abbotts (and every door neighbour)
            // answer their doors in their own house clothes: no family walking the street wears any of those parts.
            // (the door neighbours' clothes live only in their own files, CrowdNeighbours and CrowdNeighboursWest; the one
            // walker on the west file is the uncle, who walks the west lane's round in his own jumper)
            var amara = CrowdKit.Find("CoachAmara");
            foreach (string id in CrowdCasting.AllRecipes())
            {
                var w = CrowdKit.Find(id);
                Assert.AreNotEqual(CrowdKit.NeighbourModel, w.Model, id + " walks in the door neighbours' file");
                Assert.IsTrue(w.Model != CrowdKit.NeighbourWestModel || id == CrowdKit.UncleWalker.Id,
                    id + " walks in the west lane neighbours' file");
                foreach (string part in w.Parts)
                {
                    StringAssert.DoesNotContain("Abbott", part, id);
                    StringAssert.DoesNotContain("Amara", part, id);
                    StringAssert.DoesNotContain("Scarecrow", part, id);
                    if (w.Model == amara.Model && amara.Parts.Contains(part))
                    {
                        // only the plain pieces anybody may share (hands, shoes): never her body, face, hair, hat or vest
                        CollectionAssert.Contains(new[] { CrowdKit.SlotHands, CrowdKit.SlotShoes }, CrowdKit.SlotOf(w.Model, part),
                            $"{id} wears Amara's {part}");
                    }
                }
            }
        }

        [Test]
        public void TheLapPicksTheNextFamilyAndComesRound()
        {
            var route = CrowdRoutes.All[0];
            int n = CrowdCasting.FamiliesOf(route).Length;
            for (int lap = 0; lap < 3 * n; lap++)
            {
                Assert.AreEqual(lap % n, CrowdCasting.FamilyIndex(route, lap));
            }

            Assert.AreEqual(n - 1, CrowdCasting.FamilyIndex(route, -1));
            // a route with no list of its own walks its own members every lap
            var plain = new CrowdRoute("plain", route.Speed, route.Plain, null, route.Members, 0f);
            Assert.AreEqual(1, CrowdCasting.FamiliesOf(plain).Length);
            Assert.AreEqual(0, CrowdCasting.FamilyIndex(plain, 5));
        }
    }
}
