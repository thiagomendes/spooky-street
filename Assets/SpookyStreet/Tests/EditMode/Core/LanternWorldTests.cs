using System;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Keepsakes;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using VerbKeys = SpookyStreet.Core.Localization.LocalizationKeys.Verbs;
using LanternKeys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// Case 01 "Lantern" in the world (docs/case01-lantern.md §3, §5, §8; build plan WP4): where the targets stand, when
    /// they are offered and with which verb, the safe anchors, the side passage through the hedge and the clearances.
    /// </summary>
    public class LanternWorldTests
    {
        private static LanternState With(params LanternFact[] facts) => LanternState.FromFacts(facts);

        [Test]
        public void EveryCaseTargetIsInTheWorldOnceAndJuneHasAPorchMark()
        {
            foreach (var target in LanternStage.Targets)
            {
                var point = LanternWorld.Find(target.Id);
                Assert.IsNotNull(point, target.Id);
                Assert.AreEqual(target.Position.X, point.Position.X, 1e-4f, target.Id);
                Assert.AreEqual(target.Position.Z, point.Position.Z, 1e-4f, target.Id);
                Assert.Greater(point.Reach, 0.8f, target.Id);
            }

            Assert.AreEqual(LanternWorld.Points.Count, LanternWorld.Points.Select(p => p.Id).Distinct().Count());
            Assert.AreEqual(LanternStage.Targets.Count + 1, LanternWorld.Points.Count);
            Assert.IsNotNull(LanternWorld.Find(LanternWorld.JunePorch));
            Assert.IsTrue(LanternWorld.Find(LanternStage.JuneLookout).Inside, "June's lookout is in the loft");
            Assert.IsTrue(LanternWorld.Find(LanternStage.WindowView).Inside, "the window view is in the loft");
            Assert.IsFalse(LanternWorld.Find(LanternStage.SideGate).Inside);
        }

        [Test]
        public void TargetsAreOfferedOnTheirSideOfTheShellAndJuneStandsInOnePlace()
        {
            var empty = LanternState.Empty;
            Assert.IsTrue(LanternWorld.IsOffered(LanternStage.StarLantern, empty, false));
            Assert.IsFalse(LanternWorld.IsOffered(LanternStage.StarLantern, empty, true), "outdoor targets are not offered from the loft");
            Assert.IsTrue(LanternWorld.IsOffered(LanternStage.JuneLookout, empty, true));
            Assert.IsFalse(LanternWorld.IsOffered(LanternStage.JuneLookout, empty, false));
            Assert.IsFalse(LanternWorld.IsOffered(LanternWorld.JunePorch, empty, false));

            // Met June with a question open: she follows Pip down and waits by the porch, not in the loft.
            var met = With(LanternFact.LanternSeen, LanternFact.JuneMet);
            Assert.IsTrue(LanternProgress.JuneWaitsAtPorch(met));
            Assert.IsTrue(LanternWorld.IsOffered(LanternWorld.JunePorch, met, false));
            Assert.IsFalse(LanternWorld.IsOffered(LanternStage.JuneLookout, met, true));
            Assert.IsTrue(LanternWorld.IsOffered(LanternStage.WindowView, met, true), "the window view stays a clue");

            Assert.IsFalse(LanternWorld.IsOffered("c01.point.attic_window", empty, false), "no knocks target is offered");
            Assert.IsFalse(LanternWorld.IsOffered(null, empty, false));
            Assert.IsFalse(LanternWorld.IsOffered(LanternStage.NanaDoor, empty, false), "Nana Pearl answers the street's own bell");
        }

        [Test]
        public void TheTableIsAClueUntilTheStampOnceItsScrapsWereFound()
        {
            Assert.IsTrue(LanternWorld.IsOffered(LanternStage.LanternTable, LanternState.Empty, false));
            Assert.IsTrue(LanternWorld.IsOffered(LanternStage.LanternTable, With(LanternFact.ScrapsExamined), false),
                "before the stamp the scraps stay findable again");
            var solved = LanternPlay.Canonical().State;
            Assert.IsTrue(solved.Stamped);
            if (solved.Has(LanternFact.ScrapsExamined))
            {
                Assert.IsFalse(LanternWorld.IsOffered(LanternStage.LanternTable, solved, false),
                    "after the stamp with the scraps found the table folds lanterns again");
            }
        }

        [Test]
        public void ThePrintsAreLookedAtThenMeasuredOnce()
        {
            Assert.AreEqual(LanternActionKind.LookAtPrints, LanternWorld.ActionFor(LanternStage.SmallPrints, LanternState.Empty).Kind);
            var looked = LanternState.Empty.Apply(LanternAction.Of(LanternActionKind.LookAtPrints)).State;
            Assert.IsTrue(looked.Has(LanternFact.PrintsMeasured));
            Assert.AreEqual(LanternActionKind.MeasurePrints, LanternWorld.ActionFor(LanternStage.SmallPrints, looked).Kind);
            Assert.AreEqual(VerbKeys.Measure, LanternWorld.VerbKey(LanternStage.SmallPrints, looked));
            var measured = looked.Apply(LanternAction.Of(LanternActionKind.MeasurePrints)).State;
            Assert.IsTrue(measured.Has(LanternFact.BootCompared));
            Assert.AreEqual(LanternActionKind.LookAtPrints, LanternWorld.ActionFor(LanternStage.SmallPrints, measured).Kind);
        }

        [Test]
        public void EachTargetShowsItsVerbAndTheCaseNeverKnocks()
        {
            var empty = LanternState.Empty;
            Assert.AreEqual(VerbKeys.Look, LanternWorld.VerbKey(LanternStage.StarLantern, empty));
            Assert.AreEqual(VerbKeys.LookUp, LanternWorld.VerbKey(LanternStage.WindowLook, empty));
            Assert.AreEqual(VerbKeys.Sit, LanternWorld.VerbKey(LanternStage.Bench, empty));
            Assert.AreEqual(VerbKeys.Talk, LanternWorld.VerbKey(LanternStage.Vale, empty));
            Assert.AreEqual(VerbKeys.Talk, LanternWorld.VerbKey(LanternStage.Bea, empty));
            Assert.AreEqual(VerbKeys.Ring, LanternWorld.VerbKey(LanternStage.NanaDoor, empty), "Pip rings Nana Pearl's bell");
            Assert.AreEqual(VerbKeys.Talk, LanternWorld.VerbKey(LanternWorld.JunePorch, empty));
            foreach (var point in LanternWorld.Points)
            {
                Assert.AreNotEqual(VerbKeys.Knock, LanternWorld.VerbKey(point.Id, empty), point.Id);
                string verb = LanternWorld.VerbKey(point.Id, empty);
                Assert.IsTrue(VerbKeys.All.Contains(verb) || verb == VerbKeys.Ring, point.Id);
            }
        }

        [Test]
        public void EveryAnchorRestoresWhereItStandsAndAnUnknownOneOnThePlaza()
        {
            foreach (string id in LanternAnchors.All)
            {
                Assert.IsTrue(LanternWorld.TryGetAnchor(id, out var point), id);
                var restored = LanternWorld.RestorePoint(id, out string resolved);
                Assert.AreEqual(id, resolved);
                Assert.AreEqual(point.X, restored.X, 1e-4f);
                Assert.AreEqual(id, LanternWorld.NearestAnchor(point.X, point.Y, point.Z), id + " is its own nearest anchor");
                if (LanternWorld.IsInside(id))
                {
                    Assert.IsTrue(InteriorWalkMap.CanStand(point.X, point.Y - 0.05f, point.Z, false, 0.1f), id + " has room for Pip");
                }
                else
                {
                    Assert.IsTrue(CollisionRules.InsideWalls(point.X, point.Z, 0.3f), id + " is inside the street's walls");
                }
            }

            Assert.IsTrue(LanternWorld.IsInside(LanternAnchors.Loft));
            LanternWorld.RestorePoint("c01.anchor.workshop", out string fallback);
            Assert.AreEqual(LanternAnchors.Fallback, fallback, "a knocks anchor restores on the plaza");
            Assert.AreEqual(LanternAnchors.SideGate, LanternWorld.NearestAnchor(6f, 0.1f, -18.6f), "a save in the passage");
            Assert.AreEqual(LanternAnchors.Loft, LanternWorld.NearestAnchor(2f, CaseRouteLayout.LoftY, CaseRouteLayout.InteriorFrontZ + 4f));
        }

        [Test]
        public void TheLoftSpotsHaveRoomForPipAndClearTheBatsAndTheDormer()
        {
            var dormer = new StagePoint(-1.7f, CaseRouteLayout.LoftY, CaseRouteLayout.InteriorFrontZ + 1.5f);
            var spots = new[] { LanternStage.JuneLookoutSpot, LanternStage.WindowViewSpot };
            Assert.IsTrue(InteriorWalkMap.CanStand(spots[0].X, spots[0].Y, spots[0].Z, false, 0.1f), "June's lookout has room for her");

            // The window view is the round window itself: Pip reaches it from the loft floor in front of it.
            bool reachable = false;
            var view = LanternWorld.Find(LanternStage.WindowView);
            for (float dx = -1.4f; dx <= 1.4f && !reachable; dx += 0.1f)
            {
                for (float dz = 0f; dz <= 1.4f && !reachable; dz += 0.1f)
                {
                    reachable = Math.Sqrt(dx * dx + dz * dz) < view.Reach - 0.3f &&
                                InteriorWalkMap.CanStand(spots[1].X + dx, spots[1].Y, spots[1].Z + dz, false, 0.1f);
                }
            }

            Assert.IsTrue(reachable, "Pip can stand within reach of the round window");
            foreach (var spot in spots)
            {
                Assert.GreaterOrEqual(LanternStage.PlanDistance(spot, dormer), PaperBatLayout.ClueClearance, spot + " clears the dormer's arrival");
            }

            Assert.GreaterOrEqual(LanternStage.PlanDistance(spots[0], spots[1]), PaperBatLayout.ClueClearance, "June and the window view apart");
            Assert.AreEqual(LanternStage.JuneLookoutSpot.X, LanternWorld.JuneLookout.Position.X, 1e-4f);
        }

        [Test]
        public void TheSidePassageRunsFromTheLaneThroughTheGateIntoTheYards()
        {
            Assert.AreEqual(-EnvironmentLayout.HedgeLineZ, EnvironmentLayout.SideGateZ, 1e-4f);
            Assert.AreEqual(LanternStage.SideGateSpot.X, EnvironmentLayout.SideGateX, 1e-4f, "the gate target is the gate");
            Assert.GreaterOrEqual(EnvironmentLayout.SideGateOpening, 2f * 0.28f + 0.3f, "Pip (0.28 m radius) fits through with room");

            // The walk: from the street side of the gate, through it, past the house's east wall, to the pumpkin bed.
            for (float z = -15.9f; z >= -19.9f; z -= 0.1f)
            {
                float x = EnvironmentLayout.SideGateX;
                bool open = CollisionRules.InsideWalls(x, z, 0.28f) || BackyardsLayout.Inside(x, z, 0.28f);
                Assert.IsTrue(open, $"({x}, {z:F1}) is open ground on the side passage");
            }

            Assert.IsTrue(EnvironmentLayout.InSidePassageOpening(EnvironmentLayout.SideGateX, EnvironmentLayout.SideGateZ, 0.28f));
            Assert.IsFalse(EnvironmentLayout.InSidePassageOpening(EnvironmentLayout.SideGateX + 1.2f, EnvironmentLayout.SideGateZ, 0f),
                "the short hedges close the rest of the module");
            Assert.IsFalse(EnvironmentLayout.InSidePassageOpening(PipHouseArt.HalfWidth - 0.3f, -18.6f, 0f), "not through the house");
            Assert.IsTrue(BackyardsLayout.Inside(LanternStage.SmallPrintsSpot.X, LanternStage.SmallPrintsSpot.Z, 0.28f),
                "the prints are in the soil inside the yards");
        }

        [Test]
        public void TheCrowdKeepsClearOfEveryOutdoorClueAndJunesPorchMarkIsClear()
        {
            foreach (var point in LanternWorld.Points)
            {
                if (point.Inside)
                {
                    continue;
                }

                float d = LivingStreetRules.ClueDistance(point.Position.X, point.Position.Z, out string nearest);
                Assert.AreEqual(0f, d, 1e-4f, point.Id + " counts for the crowd's clearance");
            }

            float stand = LivingStreetRules.ClueDistance(0.35f, -11.5f, out string near);
            Assert.GreaterOrEqual(stand, LivingStreetRules.ClueClearance, "the groups' stand at Pip's steps is clear of " + near);
            var june = LanternWorld.JunePorchSpot;
            foreach (var point in LanternWorld.Points)
            {
                if (point.Inside || point.Id == LanternWorld.JunePorch)
                {
                    continue;
                }

                float dx = point.Position.X - june.Position.X;
                float dz = point.Position.Z - june.Position.Z;
                Assert.GreaterOrEqual((float)Math.Sqrt(dx * dx + dz * dz), 1.5f, "June's porch mark clears " + point.Id);
            }
        }

        [Test]
        public void GroupsPassNanaPearlsDoorByWhileTheRadioPointsAtHerPorch()
        {
            // Her door stop stands inside the nana_porch hint area (LivingStreetTests); the street gives the crowd
            // LivingStreetRules.DoorOpen through WalkCrosses, so no group rings there while a hint points at her porch.
            foreach (string area in new[] { LanternHintAreas.NanaPorch, LanternHintAreas.Green })
            {
                var crowd = new CrowdClock();
                var holding = new string[crowd.GroupCount];
                int pearl = 0;
                for (int frame = 0; frame < 60 * 60 * 10; frame++)
                {
                    var inputs = new CrowdInputs
                    {
                        PipX = 0f, PipZ = -40f, PipOutside = true, CaseOpen = true,
                        WalkCrosses = id => !LivingStreetRules.DoorOpen(id, area),
                    };
                    crowd.Advance(1f / 60f, inputs);
                    for (int g = 0; g < crowd.GroupCount; g++)
                    {
                        string door = crowd.IsQueued(g) ? null : crowd.DoorOf(g);
                        if (door != null && holding[g] != door && door == LivingStreetLayout.Pearl)
                        {
                            pearl++;
                        }

                        holding[g] = door;
                    }
                }

                if (area == LanternHintAreas.NanaPorch)
                {
                    Assert.AreEqual(0, pearl, "no group at Nana Pearl's door while a hint points at her porch");
                }
                else
                {
                    Assert.Greater(pearl, 0, "groups ring Nana Pearl's bell otherwise");
                }
            }
        }

        [Test]
        public void TheSpeechCardNamesNanaPearlAndHidesJunesNameUntilSheIsMet()
        {
            var shy = new LanternLine(LanternVoice.June, LanternKeys.JuneShy);
            Assert.AreEqual(string.Empty, LanternWorld.NameKeyOverride(shy));
            var nana = new LanternLine(LanternVoice.Nana, LanternKeys.NanaHat);
            Assert.AreEqual(SpookyStreet.Core.Localization.LocalizationKeys.LivingStreet.SpeakerPearl, LanternWorld.NameKeyOverride(nana));
            Assert.IsNull(LanternWorld.NameKeyOverride(new LanternLine(LanternVoice.Vale, LanternKeys.ValeWatch)));
            Assert.IsTrue(LanternWorld.IsCaption(new LanternLine(LanternVoice.Caption, LanternKeys.ExamineStarLantern)));
        }

        [Test]
        public void EveryMusingPictureHasACaption()
        {
            foreach (var question in LanternNotebook.Questions)
            {
                Assert.IsNotEmpty(question.MusingParts, question.Id);
                foreach (string part in question.MusingParts.Where(p => p.StartsWith("pg.", StringComparison.Ordinal)))
                {
                    Assert.IsNotNull(LanternWorld.MusingCaptionKey(part), part);
                }
            }
        }

        [Test]
        public void GroupsRingPipOnlyOnceTheStarLanternIsLitAndNotWhileTheRadioPointsAtThePorch()
        {
            Assert.IsFalse(LanternWorld.PorchOpen(LanternState.Empty));
            Assert.IsFalse(LivingStreetRules.PorchOpen(true, LanternHintAreas.Porch));
            Assert.IsFalse(LivingStreetRules.PorchOpen(true, LanternHintAreas.PorchRail));
            Assert.IsTrue(LivingStreetRules.PorchOpen(true, LanternHintAreas.Green));
            Assert.IsFalse(LivingStreetRules.PorchOpen(false, null));
            Assert.IsTrue(LivingStreetRules.CaseOpen(LanternState.Empty));
            Assert.IsFalse(LivingStreetRules.CaseOpen(LanternPlay.Canonical().State));
        }
    
        [Test]
        public void TheDressUpTrunkKeepsItsOwnUseTargetOnThePorch()
        {
            // Standing at the trunk to dress up, no case target is in reach (Look up stands west of the door's line), so the
            // Use disc offers the trunk, whatever the case state.
            var spot = KeepsakePorch.DressingSpot;
            foreach (var point in LanternWorld.Points)
            {
                float d = (float)Math.Sqrt((point.Position.X - spot.X) * (point.Position.X - spot.X) +
                                           (point.Position.Z - spot.Z) * (point.Position.Z - spot.Z));
                bool reachable = d <= point.Reach && Math.Abs(point.Position.Y - spot.Y) <= LanternWorld.MaxHeightDifference;
                Assert.IsFalse(reachable, point.Id + " is in reach of the dress-up trunk's spot (" + d.ToString("F2") + " m)");
            }

            Assert.AreEqual(-1, LanternWorld.Pick(spot.X, spot.Y, spot.Z, 0f, -1f, LanternWorld.Points));
        }

        [Test]
        public void JunesLookoutLeavesRoomUnderTheRoofForPipOverHerHead()
        {
            // A child who lands on June's head (a jump from the trunk) slides off onto the loft floor: the roof leaves room
            // for Pip standing over June there, so the safety net never has to move her.
            var june = LanternStage.JuneLookoutSpot;
            float feet = june.Y + InteriorRescue.CharacterHeight + 0.05f;
            foreach (float dx in new[] { -0.3f, 0f, 0.3f })
            {
                Assert.IsTrue(InteriorSafety.InsideShell(june.X + dx, feet + 1.1f, june.Z), "Pip's head under the roof at dx " + dx);
            }
        }

        [Test]
        public void ANewGameAsksFirstOnlyWhenTheChildHasDoneSomething()
        {
            Assert.IsFalse(LanternProgress.HasProgress(null));
            Assert.IsFalse(LanternProgress.HasProgress(LanternState.Empty));
            var intro = LanternState.Empty.Apply(LanternAction.Of(LanternActionKind.Intro)).State;
            Assert.IsTrue(intro.Has(LanternFact.LanternGift));
            Assert.IsFalse(LanternProgress.HasProgress(intro), "the intro's star lantern is the game's, not the child's");
            var looked = intro.Apply(LanternAction.Of(LanternActionKind.LookAtLantern)).State;
            Assert.IsTrue(LanternProgress.HasProgress(looked));
        }
    }
}
