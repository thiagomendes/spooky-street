using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Crowd;
using SpookyStreet.Core.LivingStreet;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// Crowd kit v2 (docs/living-street-crowd-art.md "Kit v2"; living-street §7 Targets, §3.4 rule 6, §9 phase 2): the
    /// older-child body, about 24 costume combinations on three bodies made from swappable parts, the named future-case
    /// residents kept apart from the generic crowd, and the families the street draws from them, lap by lap.
    /// </summary>
    public class CrowdKitV2Tests
    {
        private static readonly string[] V2Models = { CrowdKit.ChildV2Model, CrowdKit.OlderModel, CrowdKit.AdultV2Model };

        private static IEnumerable<CrowdWalkerRecipe> AllV2 => CrowdKit.WalkersV2.Concat(CrowdKit.Residents);

        [Test]
        public void AboutTwentyFourCombinationsOnThreeBodies()
        {
            Assert.That(CrowdKit.WalkersV2.Length, Is.InRange(22, 28), "living-street §9: crowd kit v2 with 24 combinations");
            foreach (string model in V2Models)
            {
                Assert.GreaterOrEqual(CrowdKit.WalkersV2.Count(w => w.Model == model), 6, model + " carries its share");
            }

            // with the slice's nine, at least 24 combinations on three bodies are used on the street (§7 Targets)
            var used = new HashSet<string>(CrowdCasting.AllRecipes());
            int generic = CrowdKit.Walkers.Concat(CrowdKit.WalkersV2).Count(w => used.Contains(w.Id));
            Assert.GreaterOrEqual(generic, 24);
            var bodies = new HashSet<string>(CrowdKit.Walkers.Concat(CrowdKit.WalkersV2).Where(w => used.Contains(w.Id))
                .Select(w => CrowdKit.BaseBody(w.Model)));
            CollectionAssert.AreEquivalent(new[] { CrowdKit.ChildModel, CrowdKit.OlderModel, CrowdKit.AdultModel }, bodies);
        }

        [Test]
        public void EveryV2RecipeIsOnePartPerSlotOfItsOwnFile()
        {
            var ids = new HashSet<string>(CrowdKit.Walkers.Select(w => w.Id).Concat(CrowdKit.Neighbours.Select(n => n.Id))
                .Concat(CrowdKit.WestPeople.Select(n => n.Id)));
            foreach (var w in AllV2)
            {
                Assert.IsTrue(ids.Add(w.Id), "duplicate recipe id " + w.Id);
                CollectionAssert.Contains(V2Models, w.Model, w.Id);
                Assert.AreSame(w, CrowdKit.Find(w.Id), w.Id + " is found");
                var slots = new HashSet<string>();
                foreach (string part in w.Parts)
                {
                    string slot = CrowdKit.SlotOf(w.Model, part);
                    Assert.IsNotNull(slot, $"{w.Id}: {part} is not a part of {w.Model}");
                    Assert.IsTrue(slots.Add(slot), $"{w.Id}: two parts in slot {slot}");
                }

                foreach (var required in new[] { CrowdKit.SlotBody, CrowdKit.SlotHands, CrowdKit.SlotShoes })
                {
                    Assert.IsTrue(slots.Contains(required), $"{w.Id} has no {required}");
                }

                Assert.IsTrue(slots.Contains(CrowdKit.SlotHead) || slots.Contains(CrowdKit.SlotCostume), w.Id + ": a head");
            }

            foreach (string model in V2Models)
            {
                var names = new HashSet<string>();
                foreach (var p in CrowdKit.PartsOf(model))
                {
                    Assert.IsTrue(names.Add(p.Name), model + ": duplicate part " + p.Name);
                    StringAssert.DoesNotContain("_LOD", p.Name.ToUpperInvariant());
                }
            }
        }

        [Test]
        public void NoTwoWalkersAreTheSame()
        {
            var seen = new HashSet<string>();
            foreach (var w in CrowdKit.Walkers.Concat(AllV2))
            {
                var sorted = new List<string>(w.Parts);
                sorted.Sort(StringComparer.Ordinal);
                Assert.IsTrue(seen.Add(w.Model + ":" + string.Join(",", sorted)), w.Id + " repeats another walker");
            }
        }

        [Test]
        public void GenericWalkersWearNoReservedLookAndResidentsOnlyTheirOwn()
        {
            foreach (var w in CrowdKit.WalkersV2)
            {
                foreach (string part in w.Parts)
                {
                    foreach (string word in CrowdKit.ReservedWords)
                    {
                        StringAssert.DoesNotContain(word, part, $"{w.Id}: living-street §3.4 rule 6");
                    }
                }

                Assert.IsTrue(CrowdLooks.IsAllowed(w.Id), w.Id);
                Assert.IsNull(CrowdKit.ResidentTheme(w.Id));
            }

            // a resident's own theme on its own parts, nothing else reserved, and no generic walker wears those parts
            var genericParts = new HashSet<string>(CrowdKit.Walkers.Concat(CrowdKit.WalkersV2).SelectMany(w => w.Parts.Select(p => w.Model + "/" + p)));
            foreach (var r in CrowdKit.Residents)
            {
                Assert.IsTrue(CrowdLooks.IsAllowed(r.Id), r.Id + " may wear its own look");
                string own = CrowdKit.ResidentTheme(r.Id);
                foreach (string part in r.Parts)
                {
                    foreach (string word in CrowdKit.ReservedWords.Where(x => x != own))
                    {
                        StringAssert.DoesNotContain(word, part, $"{r.Id}: only its own theme");
                    }

                    if (own != null && part.Contains(own))
                    {
                        Assert.IsFalse(genericParts.Contains(r.Model + "/" + part), $"{part} is {r.Id}'s own");
                    }
                }
            }

            Assert.AreEqual("Scarecrow", CrowdKit.ResidentTheme("CoachAmara"));
            Assert.AreEqual("Dragon", CrowdKit.ResidentTheme("Theo"));
            Assert.IsTrue(CrowdKit.Find("CoachAmara").Parts.Any(p => p.Contains("Scarecrow")), "Amara is the scarecrow");
            Assert.IsTrue(CrowdKit.Find("Theo").Parts.Any(p => p.Contains("Dragon")), "Theo is the dragon");
            Assert.IsFalse(CrowdKit.Find("Theo").Parts.Any(p => p.Contains("Wing") || p.Contains("Cape")), "no wings");
        }

        [Test]
        public void EachNamedLookIsDistinctFromTheGenericCrowd()
        {
            var generic = CrowdKit.Walkers.Concat(CrowdKit.WalkersV2).ToList();
            // The Penns: matching striped scarves (theirs alone), matching shoes and pails; the twins are older children,
            // while every generic skeleton and sheet ghost is a small child or a grown-up.
            var twins = new[] { CrowdKit.Find("PennTwinSkeleton"), CrowdKit.Find("PennTwinGhost") };
            var mum = CrowdKit.Find("PennMum");
            foreach (var r in twins.Append(mum))
            {
                Assert.IsTrue(r.Parts.Any(p => p.StartsWith("Penn_", StringComparison.Ordinal) && p.Contains("Scarf")), r.Id + "'s scarf");
            }

            Assert.AreEqual(twins[0].Parts.Single(p => p.StartsWith("Shoes_")), twins[1].Parts.Single(p => p.StartsWith("Shoes_")));
            Assert.AreEqual(twins[0].Parts.Single(p => p.StartsWith("Pail_")), twins[1].Parts.Single(p => p.StartsWith("Pail_")));
            Assert.IsTrue(twins.All(t => t.Model == CrowdKit.OlderModel));
            Assert.IsTrue(twins[0].Parts.Contains("Body_Skeleton") && twins[1].Parts.Contains("Penn_Sheet"));
            foreach (var w in generic)
            {
                Assert.IsFalse(w.Parts.Any(p => p.StartsWith("Penn_", StringComparison.Ordinal)), w.Id + " wears a Penn piece");
                bool skeletonOrGhost = w.Parts.Contains("Body_Skeleton") || w.Parts.Any(p => p.Contains("Sheet"));
                Assert.IsFalse(skeletonOrGhost && w.Model == CrowdKit.OlderModel, w.Id + ": only the Penns are older skeletons and ghosts");
            }

            // Theo's dad's spiked beanie and Amara's whole look are theirs alone; the residents' heads are their own faces.
            foreach (var r in CrowdKit.Residents)
            {
                string head = r.Parts.FirstOrDefault(p => p.StartsWith("Head_", StringComparison.Ordinal));
                if (head != null)
                {
                    Assert.IsFalse(generic.Any(w => w.Model == r.Model && w.Parts.Contains(head)), r.Id + "'s face is its own");
                }
            }

            Assert.IsFalse(generic.Any(w => w.Parts.Contains("Beanie_Spikes")));
        }

        [Test]
        public void TheOlderChildWalksAtTheGroupsPaceWithItsOwnTransitions()
        {
            Assert.AreEqual(CrowdKit.WalkSpeed(CrowdKit.ChildModel), CrowdKit.WalkSpeed(CrowdKit.OlderModel), 1e-4f,
                "a big and a small sibling walk at the group's pace");
            Assert.AreEqual(CrowdKit.WalkSpeed(CrowdKit.ChildModel), CrowdKit.WalkSpeed(CrowdKit.ChildV2Model), 1e-4f);
            Assert.AreEqual(CrowdKit.WalkSpeed(CrowdKit.AdultModel), CrowdKit.WalkSpeed(CrowdKit.AdultV2Model), 1e-4f);
            Assert.That(CrowdKit.OlderHeight, Is.InRange(1.3f, 1.45f), "about 10-12, between Bea and June");
            Assert.Less(CrowdKit.ChildHeight, CrowdKit.Height(CrowdKit.OlderModel));
            Assert.Less(CrowdKit.Height(CrowdKit.OlderModel), CrowdKit.Height(CrowdKit.AdultV2Model));
            // the older child's legs are longer, so its first and last steps travel further than the small child's
            foreach (string clip in new[] { CrowdClipTimings.WalkStart, CrowdClipTimings.WalkStop })
            {
                float small = CrowdClipTimings.WalkTransitionDistance(clip, CrowdKit.ChildModel);
                float older = CrowdClipTimings.WalkTransitionDistance(clip, CrowdKit.OlderModel);
                float grown = CrowdClipTimings.WalkTransitionDistance(clip, CrowdKit.AdultModel);
                Assert.Greater(older, small, clip);
                Assert.Less(older, grown, clip);
                Assert.AreEqual(small, CrowdClipTimings.WalkTransitionDistance(clip, CrowdKit.ChildV2Model), 1e-6f);
                Assert.AreEqual(grown, CrowdClipTimings.WalkTransitionDistance(clip, CrowdKit.AdultV2Model), 1e-6f);
                Assert.AreEqual(older, CrowdClipTimings.RootTravel(clip, CrowdKit.OlderModel, 1f), 1e-5f);
            }

            Assert.AreEqual(26f / 31f, CrowdClipTimings.WalkStartEndPhase(CrowdKit.OlderModel), 1e-6f);
            CollectionAssert.AreEqual(CrowdClipTimings.Child, CrowdClipTimings.For(CrowdKit.OlderModel), "every child clip");
            CollectionAssert.AreEqual(CrowdClipTimings.Child, CrowdClipTimings.For(CrowdKit.ChildV2Model));
            CollectionAssert.AreEqual(CrowdClipTimings.GrownUp, CrowdClipTimings.For(CrowdKit.AdultV2Model));
        }

        [Test]
        public void EveryV2ChildReceivesInAPailABagOrItsFreeHand()
        {
            foreach (var w in AllV2.Where(w => !w.IsGrownUp))
            {
                bool container = w.Parts.Any(p => Array.IndexOf(CrowdKit.TreatContainers, p) >= 0);
                bool lantern = w.Parts.Contains("Lantern_Paper");
                Assert.IsTrue(container ^ lantern, w.Id + ": a pail or bag, or a lantern and a free hand");
                Assert.AreEqual(lantern, CrowdKit.TakesTreatInHand(w), w.Id);
            }

            Assert.IsFalse(new WalkerLook("PennTwinGhost").Body == CrowdBodyKind.GrownUp, "older children are children");
            Assert.AreEqual(CrowdKit.OlderModel, new WalkerLook("PennTwinGhost").Model);
        }
    }
}
