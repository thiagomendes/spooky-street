using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Localization;
using N = SpookyStreet.Core.Case.LanternNotebook;

namespace SpookyStreet.Tests.Core
{
    /// <summary>Drives the lantern case reducer for tests.</summary>
    public sealed class LanternPlay
    {
        public LanternState State { get; private set; } = LanternState.Empty;

        public List<LanternStep> Steps { get; } = new List<LanternStep>();

        public LanternStep Do(LanternAction action)
        {
            var step = State.Apply(action);
            State = step.State;
            Steps.Add(step);
            return step;
        }

        public LanternStep Do(LanternActionKind kind) => Do(LanternAction.Of(kind));

        public LanternStep Talk(LanternWitness witness) => Do(LanternAction.Talk(witness));

        public LanternStep Solve(string question, params string[] stickers) => Do(LanternAction.Solve(question, stickers));

        /// <summary>Every sticker-earning world action, in case order.</summary>
        public static readonly LanternAction[] ClueActions =
        {
            LanternAction.Of(LanternActionKind.LookAtLantern),
            LanternAction.Of(LanternActionKind.LookUp),
            LanternAction.Of(LanternActionKind.LookAtScrap),
            LanternAction.Talk(LanternWitness.Vale),
            LanternAction.Of(LanternActionKind.SitOnBench),
            LanternAction.Of(LanternActionKind.LookAtGate),
            LanternAction.Of(LanternActionKind.LookAtPrints),
            LanternAction.Talk(LanternWitness.Nana),
            LanternAction.Of(LanternActionKind.LookAtTable),
            LanternAction.Talk(LanternWitness.Bea),
            LanternAction.Of(LanternActionKind.LookOutWindow),
        };

        /// <summary>Every action the world can send, deductions excluded.</summary>
        public static IEnumerable<LanternAction> WorldActions()
        {
            foreach (LanternActionKind kind in Enum.GetValues(typeof(LanternActionKind)))
            {
                if (kind != LanternActionKind.Talk && kind != LanternActionKind.Solve)
                {
                    yield return LanternAction.Of(kind);
                }
            }

            foreach (LanternWitness witness in Enum.GetValues(typeof(LanternWitness)))
            {
                yield return LanternAction.Talk(witness);
            }
        }

        public static readonly LanternAction SolveWho = LanternAction.Solve(N.QuestionWho, new[] { N.WindowGirl, N.StarLantern, N.SmallPrints });
        public static readonly LanternAction SolveWay = LanternAction.Solve(N.QuestionWay, new[] { N.ValeWatch, N.SmallPrints });
        public static readonly LanternAction SolveWhy = LanternAction.Solve(N.QuestionWhy, new[] { N.DarkPorch, N.WindowView });

        /// <summary>The design's walk (§2, §8): intro, porch, Vale, side gate, prints, deductions, June last.</summary>
        public static LanternPlay Canonical()
        {
            var play = new LanternPlay();
            play.Do(LanternActionKind.Intro);
            play.Do(LanternActionKind.LookAtLantern);
            play.Talk(LanternWitness.Vale);
            play.Do(LanternActionKind.LookAtGate);
            play.Do(LanternActionKind.LookAtPrints);
            play.Do(LanternActionKind.MeasurePrints);
            play.Talk(LanternWitness.Nana);
            play.Do(LanternActionKind.LookUp);
            play.Do(SolveWay);
            play.Do(SolveWho);
            play.Talk(LanternWitness.June);
            return play;
        }
    }

    public class LanternFactTableTests
    {
        /// <summary>Every fact ID of the retired knocks case (D42), as shipped.</summary>
        private static readonly string[] KnocksIds =
        {
            "c01.arrival.knocks_heard", "c01.plaza.bea_spoke", "c01.plaza.vale_spoke", "c01.bench.view_checked",
            "c01.bicycle.streamer_examined", "c01.treehouse.cloth_examined", "c01.attic.entered", "c01.attic.entered_first",
            "c01.attic.sill_examined", "c01.attic.june_found", "c01.foyer.front_open", "c01.workshop.cam_seen",
            "c01.workshop.linked", "c01.workshop.owl_tested", "c01.porch.case_closed", "c01.bench.sweet_found",
            "c01.porch.door_tried", "c01.foyer.floor_hum", "c01.workshop.owl_panel", "c01.workshop.arm_loose",
            "c01.porch.owl_seen", "c01.solved.source", "c01.solved.entry", "c01.solved.moved", "c01.case.stamped",
        };

        [Test]
        public void EveryFactHasOneStableIdThatRoundTrips()
        {
            var ids = new HashSet<string>();
            foreach (LanternFact fact in Enum.GetValues(typeof(LanternFact)))
            {
                string id = LanternCase.StableId(fact);
                StringAssert.StartsWith("c01.", id);
                Assert.IsTrue(ids.Add(id), "duplicate " + id);
                Assert.IsTrue(LanternCase.TryParse(id, out var parsed));
                Assert.AreEqual(fact, parsed);
            }

            Assert.AreEqual(LanternCase.Facts.Count, ids.Count);
            Assert.IsFalse(LanternCase.TryParse("c01.attic.entered", out _), "knocks IDs mean nothing to the lantern case");
        }

        [Test]
        public void NoKnocksIdIsReusedWithANewMeaning()
        {
            // §8: the only shared IDs keep their meaning (Bea spoke, the bench view, the stamp); the save's case ID keeps
            // the two files apart anyway (LanternSaveTests).
            var shared = LanternCase.Facts.Select(f => f.StableId).Intersect(KnocksIds).OrderBy(s => s).ToArray();
            CollectionAssert.AreEqual(new[] { "c01.bench.view_checked", "c01.case.stamped", "c01.plaza.bea_spoke" }, shared);
            Assert.AreEqual("c01.bench.view_checked", LanternCase.StableId(LanternFact.ViewChecked));
            Assert.AreEqual("c01.plaza.bea_spoke", LanternCase.StableId(LanternFact.BeaSpoke));
            Assert.AreEqual("c01.case.stamped", LanternCase.StableId(LanternFact.CaseStamped));
        }

        [Test]
        public void TheDesignsFactIdsAreAllThere()
        {
            string[] design =
            {
                "c01.porch.lantern_seen", "c01.porch.window_girl", "c01.porch.scrap_examined", "c01.bench.vale_spoke",
                "c01.bench.view_checked", "c01.side.gate_examined", "c01.side.prints_measured", "c01.east.nana_spoke",
                "c01.green.scraps_examined", "c01.plaza.bea_spoke", "c01.loft.june_met", "c01.loft.view_examined",
                "c01.solved.who", "c01.solved.way", "c01.solved.why", "c01.case.stamped", "c01.case.lantern_gift",
            };
            foreach (string id in design)
            {
                Assert.IsTrue(LanternCase.TryParse(id, out _), id);
            }
        }

        [Test]
        public void ElevenStickersEachEarnedByOneFactWithAPlaceAndKeys()
        {
            Assert.AreEqual(11, N.Stickers.Count);
            var facts = new HashSet<LanternFact>();
            foreach (var sticker in N.Stickers)
            {
                StringAssert.StartsWith("c01.sticker.", sticker.Id);
                Assert.IsTrue(facts.Add(sticker.Fact), sticker.Id + " shares its fact");
                Assert.IsTrue(LanternAnchors.IsKnown(sticker.PlaceAnchor), sticker.Id);
                StringAssert.StartsWith("c01.notebook.note_", sticker.NoteKey);
                StringAssert.StartsWith("c01.notebook.tag_", sticker.TagKey);
                Assert.AreSame(sticker, N.StickerFor(sticker.Fact));
            }

            // §7: the place badges a stuck child can see.
            Assert.AreEqual(LanternAnchors.Porch, N.Sticker(N.WindowGirl).PlaceAnchor);
            Assert.AreEqual(LanternAnchors.Bench, N.Sticker(N.ValeWatch).PlaceAnchor);
            Assert.AreEqual(LanternAnchors.SideGate, N.Sticker(N.SmallPrints).PlaceAnchor);
            Assert.AreEqual(LanternAnchors.Green, N.Sticker(N.StarScraps).PlaceAnchor);
            Assert.AreEqual(LanternAnchors.NanaPorch, N.Sticker(N.NanaHat).PlaceAnchor);
        }
    }

    public class LanternDeductionTests
    {
        private static readonly string[] All = N.Stickers.Select(s => s.Id).ToArray();

        /// <summary>The design's accepted sets (§4), as unordered sets.</summary>
        private static readonly Dictionary<string, string[][]> Accepted = new Dictionary<string, string[][]>
        {
            {
                N.QuestionWho, new[]
                {
                    new[] { N.WindowGirl, N.StarLantern, N.SmallPrints },
                    new[] { N.WindowGirl, N.StarLantern, N.NanaHat },
                    new[] { N.WindowGirl, N.StarScraps, N.SmallPrints },
                    new[] { N.WindowGirl, N.StarScraps, N.NanaHat },
                }
            },
            {
                N.QuestionWay, new[]
                {
                    new[] { N.ValeWatch, N.SideGate },
                    new[] { N.ValeWatch, N.SmallPrints },
                    new[] { N.BenchView, N.SideGate },
                    new[] { N.BenchView, N.SmallPrints },
                }
            },
            { N.QuestionWhy, new[] { new[] { N.DarkPorch, N.WindowView } } },
        };

        private static IEnumerable<string[]> Arrangements(string[] pool, int k)
        {
            if (k == 0)
            {
                yield return new string[0];
                yield break;
            }

            for (int i = 0; i < pool.Length; i++)
            {
                var rest = pool.Where((_, j) => j != i).ToArray();
                foreach (var tail in Arrangements(rest, k - 1))
                {
                    yield return new[] { pool[i] }.Concat(tail).ToArray();
                }
            }
        }

        private static bool IsAccepted(string question, string[] set) =>
            Accepted[question].Any(a => new HashSet<string>(a).SetEquals(set));

        [Test]
        public void EveryArrangementOfEveryStickerIsRightExactlyForTheDesignsSets()
        {
            foreach (var question in N.Questions)
            {
                int right = 0;
                foreach (var set in Arrangements(All, question.SlotCount))
                {
                    bool expected = IsAccepted(question.Id, set);
                    Assert.AreEqual(expected, CaseDeduction.IsCorrect(question, set),
                        question.Id + ": " + string.Join(", ", set));
                    right += expected ? 1 : 0;
                }

                // Every accepted set is accepted in every slot order.
                int orders = question.SlotCount == 3 ? 6 : 2;
                Assert.AreEqual(Accepted[question.Id].Length * orders, right, question.Id);
            }
        }

        [Test]
        public void TheDecoyNeverCompletesASetAndOnlyTemptsWhoAndWay()
        {
            foreach (var question in N.Questions)
            {
                Assert.IsFalse(question.Fits(N.OrangeScrap), question.Id);
                foreach (var set in Arrangements(All, question.SlotCount).Where(s => s.Contains(N.OrangeScrap)))
                {
                    Assert.IsFalse(CaseDeduction.IsCorrect(question, set), string.Join(", ", set));
                }
            }

            Assert.IsTrue(N.Question(N.QuestionWho).IsDecoy(N.OrangeScrap));
            Assert.IsTrue(N.Question(N.QuestionWay).IsDecoy(N.OrangeScrap));
            Assert.IsFalse(N.Question(N.QuestionWhy).IsDecoy(N.OrangeScrap));
        }

        [Test]
        public void AGrownUpsFaceIsWrongForSomeoneSeen()
        {
            var who = N.Question(N.QuestionWho);
            foreach (string face in new[] { N.ValeWatch, N.NanaHat, N.DarkPorch })
            {
                Assert.IsFalse(CaseDeduction.IsCorrect(who, new[] { face, N.StarLantern, N.SmallPrints }), face);
            }
        }

        [Test]
        public void NoPlacementOrderDeadlocksTheBoard()
        {
            // Every clue found: from any full board in any order, the scaffold (all home on tries 1–2, fitting stickers
            // stay from try 3, the decoy set aside after try 5) always lets a right set be placed and accepted.
            var found = new HashSet<string>(All);
            foreach (var question in N.Questions)
            {
                var right = Accepted[question.Id][0];
                foreach (var wrong in Arrangements(All, question.SlotCount).Where(s => !IsAccepted(question.Id, s)))
                {
                    var board = new DeductionBoard(question);
                    for (int attempt = 1; attempt <= 6; attempt++)
                    {
                        for (int slot = 0; slot < wrong.Length; slot++)
                        {
                            if (!board.IsKept(slot))
                            {
                                board.Place(slot, wrong[slot], found);
                            }
                        }

                        if (!board.IsFull)
                        {
                            break; // the decoy was set aside: it cannot be placed again
                        }

                        var check = board.Check(found);
                        Assert.AreEqual(DeductionVerdict.Wrong, check.Verdict);
                        foreach (int kept in check.KeptSlots)
                        {
                            Assert.IsTrue(question.Fits(board.Slots[kept]), "only fitting stickers stay");
                        }
                    }

                    // Now the child places a right set in whatever slots are left: it is always accepted.
                    var pending = new List<string>(right);
                    for (int slot = 0; slot < board.SlotCount; slot++)
                    {
                        if (board.IsKept(slot))
                        {
                            board.Remove(slot);
                        }
                    }

                    for (int slot = 0; slot < board.SlotCount; slot++)
                    {
                        Assert.IsTrue(board.Place(slot, pending[slot], found), "a needed sticker is never refused");
                    }

                    Assert.AreEqual(DeductionVerdict.Right, board.Check(found).Verdict, string.Join(", ", wrong));
                }
            }
        }

        [Test]
        public void TheDecoyIsSetAsideAfterFiveTriesOnlyWhenTheQuestionCanBeSolved()
        {
            var who = N.Question(N.QuestionWho);
            var some = new HashSet<string> { N.OrangeScrap, N.StarLantern, N.SmallPrints, N.ValeWatch };
            var board = new DeductionBoard(who);
            for (int i = 0; i < 6; i++)
            {
                board.Place(0, N.OrangeScrap, some);
                board.Place(1, N.ValeWatch, some);
                board.Place(2, N.StarLantern, some);
                board.Check(some);
            }

            Assert.IsFalse(board.DecoyAside, "the window girl is still out in the world");

            var all = new HashSet<string>(All);
            board = new DeductionBoard(who);
            DeductionCheck last = null;
            for (int i = 0; i < 5; i++)
            {
                board.Clear();
                board.Place(0, N.OrangeScrap, all);
                board.Place(1, N.ValeWatch, all);
                board.Place(2, N.DarkPorch, all);
                last = board.Check(all);
            }

            Assert.IsTrue(last.DecoySetAside);
            Assert.IsFalse(board.Place(0, N.OrangeScrap, all));
        }

        [Test]
        public void ASolveNeedsARaisedQuestionFoundStickersAndARightSet()
        {
            var play = new LanternPlay();
            Assert.AreEqual(LanternOutcome.NotYet, play.Do(LanternPlay.SolveWay).Outcome, "way is not asked yet");
            play.Do(LanternActionKind.Intro);
            Assert.AreEqual(LanternOutcome.WrongSet, play.Do(LanternPlay.SolveWho).Outcome, "stickers not found");
            play.Do(LanternActionKind.LookUp);
            play.Do(LanternActionKind.LookAtLantern);
            play.Do(LanternActionKind.LookAtPrints);
            Assert.AreEqual(LanternOutcome.WrongSet,
                play.Solve(N.QuestionWho, N.WindowGirl, N.StarLantern, N.WindowGirl).Outcome, "the same sticker twice");
            var step = play.Do(LanternPlay.SolveWho);
            Assert.AreEqual(LanternOutcome.Progressed, step.Outcome);
            Assert.IsTrue(step.LitLantern, "a small lantern lights on the string");
            Assert.AreEqual(LanternOutcome.Repeated, play.Do(LanternPlay.SolveWho).Outcome);
            Assert.IsTrue(N.Question(N.QuestionWhy).IsRaised(play.State), "why is raised by who");
        }

        [Test]
        public void MusingPointsToAPlaceNeverToAPairing()
        {
            var play = new LanternPlay();
            play.Do(LanternActionKind.Intro);
            play.Do(LanternActionKind.LookAtLantern);
            var who = N.Question(N.QuestionWho);
            var musing = N.Musing(who, play.State);
            CollectionAssert.AreEqual(new[] { "pg.face_question", "pg.print_boot" }, musing.Parts);
            Assert.AreEqual(N.WindowGirl, musing.MissingStickerId);
            Assert.AreEqual(LanternAnchors.Porch, musing.MissingPlaceAnchor);

            play.Do(LanternActionKind.LookUp);
            Assert.AreEqual(LanternAnchors.SideGate, N.Musing(who, play.State).MissingPlaceAnchor, "a child: the prints first");
            play.Talk(LanternWitness.Nana);
            Assert.IsFalse(N.Musing(who, play.State).PointsToPlace, "every needed clue is in the tray");
            foreach (var question in N.Questions)
            {
                Assert.AreEqual(2, question.MusingParts.Count);
                foreach (string part in question.MusingParts)
                {
                    StringAssert.StartsWith("pg.", part);
                    Assert.IsNull(N.Sticker(part), "a musing picture is never a sticker");
                }
            }
        }
    }

    public class LanternReducerTests
    {
        [Test]
        public void TheCanonicalWalkStampsTheCaseWithTheRevealInTheLoft()
        {
            var play = LanternPlay.Canonical();
            var last = play.Steps.Last();
            Assert.IsTrue(last.StampedCase);
            Assert.AreEqual(RevealStage.Loft, last.Reveal);
            Assert.IsEmpty(last.Lines, "the reveal cutscene speaks June's lines");
            Assert.IsTrue(play.State.Stamped);
            Assert.AreEqual(1, play.Steps.Count(s => s.StampedCase), "stamped once");
            CollectionAssert.AreEqual(new[] { LocalizationKeys.Lantern.JuneDark, LocalizationKeys.Lantern.JuneWelcome },
                LanternReducer.RevealLines.Select(l => l.Key).ToArray());
        }

        [Test]
        public void MeetingJuneFirstIsAShyHelloAndTheRevealComesFromTheNotebook()
        {
            var play = new LanternPlay();
            play.Do(LanternActionKind.Intro);
            var hello = play.Talk(LanternWitness.June);
            Assert.AreEqual(LocalizationKeys.Lantern.JuneShy, hello.Lines.Single().Key);
            Assert.IsFalse(hello.PlayReveal);
            Assert.IsTrue(LanternProgress.JuneWaitsAtPorch(play.State), "she follows Pip to the porch");
            foreach (var action in LanternPlay.ClueActions)
            {
                play.Do(action);
            }

            Assert.IsFalse(play.Do(LanternPlay.SolveWho).PlayReveal);
            var second = play.Do(LanternPlay.SolveWay);
            Assert.IsTrue(second.StampedCase);
            Assert.AreEqual(RevealStage.Notebook, second.Reveal);
            Assert.IsFalse(LanternProgress.JuneWaitsAtPorch(play.State));
        }

        [Test]
        public void TheStampNeedsWhoWayAndJuneInEveryOrderOfActions()
        {
            // Every order of the key actions (5040): stickers, both deductions (tried whenever they come, so early tries
            // fail and change nothing) and meeting June. The stamp lands exactly when the last of who, way and June lands.
            var actions = new[]
            {
                LanternAction.Talk(LanternWitness.June), LanternPlay.SolveWho, LanternPlay.SolveWay,
                LanternAction.Of(LanternActionKind.LookUp), LanternAction.Of(LanternActionKind.LookAtLantern),
                LanternAction.Of(LanternActionKind.LookAtPrints), LanternAction.Talk(LanternWitness.Vale),
            };
            int orders = 0;
            foreach (var order in Permutations(actions.Length))
            {
                orders++;
                var play = new LanternPlay();
                play.Do(LanternActionKind.Intro);
                foreach (int i in order)
                {
                    var before = play.State;
                    var step = play.Do(actions[i]);
                    bool ready = step.State.Has(LanternFact.SolvedWho) && step.State.Has(LanternFact.SolvedWay) &&
                                 step.State.Has(LanternFact.JuneMet);
                    Assert.AreEqual(ready, step.State.Stamped);
                    Assert.AreEqual(ready && !before.Stamped, step.StampedCase);
                    if (step.StampedCase)
                    {
                        Assert.AreEqual(actions[i].Kind == LanternActionKind.Talk ? RevealStage.Loft : RevealStage.Notebook,
                            step.Reveal);
                    }
                }

                // A deduction tried too early is simply tried again later: never a deadlock.
                play.Do(LanternPlay.SolveWho);
                play.Do(LanternPlay.SolveWay);
                Assert.IsTrue(play.State.Stamped, string.Join(" ", order));
                Assert.AreEqual(1, play.Steps.Count(s => s.StampedCase));
            }

            Assert.AreEqual(5040, orders);
        }

        [Test]
        public void ShuffledFullPlaysWithRepeatsAlwaysEndStamped()
        {
            var rng = new Random(20261206);
            var pool = LanternPlay.WorldActions()
                .Concat(new[] { LanternPlay.SolveWho, LanternPlay.SolveWay, LanternPlay.SolveWhy })
                .Concat(new[] { LanternAction.Of(LanternActionKind.MeasurePrints) }).ToList();
            for (int run = 0; run < 400; run++)
            {
                var play = new LanternPlay();
                foreach (var action in pool.Concat(pool).OrderBy(_ => rng.Next()))
                {
                    var before = play.State;
                    var step = play.Do(action);
                    foreach (var fact in before.Facts)
                    {
                        Assert.IsTrue(step.State.Has(fact), "facts never go away");
                    }
                }

                play.Do(LanternPlay.SolveWho);
                play.Do(LanternPlay.SolveWay);
                play.Do(LanternPlay.SolveWhy);
                Assert.IsTrue(play.State.Stamped);
                Assert.IsTrue(play.State.Has(LanternFact.SolvedWhy));
                Assert.LessOrEqual(play.Steps.Count(s => s.StampedCase), 1);
            }
        }

        [Test]
        public void RepeatingAnyActionChangesNothingTwice()
        {
            foreach (var start in new[] { new LanternPlay(), LanternPlay.Canonical() })
            {
                foreach (var action in LanternPlay.WorldActions().Concat(new[] { LanternPlay.SolveWho, LanternPlay.SolveWay }))
                {
                    var once = start.State.Apply(action);
                    var twice = once.State.Apply(action);
                    Assert.IsEmpty(twice.Gained, action.ToString());
                    Assert.AreSame(once.State, twice.State, action.ToString());
                    Assert.IsFalse(twice.ShouldAutosave);
                    Assert.IsFalse(twice.PlayReveal);
                }
            }
        }

        [Test]
        public void EveryClueStaysFindableAfterTheStamp()
        {
            var play = LanternPlay.Canonical();
            foreach (var action in LanternPlay.ClueActions)
            {
                play.Do(action);
            }

            Assert.IsEmpty(N.Outstanding(play.State));
            Assert.AreEqual(LanternOutcome.Progressed, play.Do(LanternPlay.SolveWhy).Outcome, "the extra, after the stamp");
        }

        [Test]
        public void TestimoniesComeFromStatedPositionsAndChangeAfterTheStamp()
        {
            var play = new LanternPlay();
            Assert.AreEqual(LocalizationKeys.Lantern.ValeWatch, play.Talk(LanternWitness.Vale).Lines.Single().Key);
            Assert.AreEqual(LocalizationKeys.Lantern.ValeRepeat, play.Talk(LanternWitness.Vale).Lines.Single().Key);
            Assert.AreEqual(LocalizationKeys.Lantern.NanaHat, play.Talk(LanternWitness.Nana).Lines.Single().Key);
            Assert.AreEqual(LocalizationKeys.Lantern.NanaRepeat, play.Talk(LanternWitness.Nana).Lines.Single().Key);
            Assert.AreEqual(LocalizationKeys.Lantern.BeaDarkPorch, play.Talk(LanternWitness.Bea).Lines.Single().Key);
            Assert.AreEqual(LocalizationKeys.Lantern.BeaLantern, play.Talk(LanternWitness.Bea).Lines.Single().Key);
            var kit = play.Talk(LanternWitness.Kit);
            Assert.AreEqual(LocalizationKeys.Lantern.KitAsk, kit.Lines.Single().Key);
            Assert.IsEmpty(kit.Gained);

            var done = LanternPlay.Canonical();
            Assert.AreEqual(LocalizationKeys.Lantern.ValeAfter, done.Talk(LanternWitness.Vale).Lines.Single().Key);
            Assert.AreEqual(LocalizationKeys.Lantern.KitBadge, done.Talk(LanternWitness.Kit).Lines.Single().Key);
            Assert.AreEqual(LocalizationKeys.Lantern.JuneWelcome, done.Talk(LanternWitness.June).Lines.Single().Key);
        }

        [Test]
        public void TheWayQuestionIsRaisedByValeNanaOrTheGateAndWhoByTheIntro()
        {
            Assert.IsFalse(N.Question(N.QuestionWho).IsRaised(LanternState.Empty));
            Assert.IsTrue(N.Question(N.QuestionWho).IsRaised(new LanternPlay().Do(LanternActionKind.Intro).State));
            foreach (var raiser in new[]
                     {
                         LanternAction.Talk(LanternWitness.Vale), LanternAction.Talk(LanternWitness.Nana),
                         LanternAction.Of(LanternActionKind.LookAtGate),
                     })
            {
                var state = LanternState.Empty.Apply(raiser).State;
                Assert.IsTrue(N.Question(N.QuestionWay).IsRaised(state), raiser.ToString());
                Assert.IsTrue(N.Question(N.QuestionWho).IsRaised(state), "any action means the intro happened");
            }

            var bea = LanternState.Empty.Apply(LanternAction.Talk(LanternWitness.Bea)).State;
            Assert.IsFalse(N.Question(N.QuestionWay).IsRaised(bea));
            Assert.IsFalse(N.Question(N.QuestionWhy).IsRaised(bea));
        }

        [Test]
        public void MeasuringAddsTheBootComparisonAndTheSticker()
        {
            var step = LanternState.Empty.Apply(LanternAction.Of(LanternActionKind.MeasurePrints));
            Assert.IsTrue(step.State.Has(LanternFact.PrintsMeasured));
            Assert.IsTrue(step.State.Has(LanternFact.BootCompared));
            Assert.AreEqual(LocalizationKeys.Lantern.ExamineSmallPrintsBoot, step.Lines.Single().Key);
            var looked = LanternState.Empty.Apply(LanternAction.Of(LanternActionKind.LookAtPrints)).State;
            Assert.IsTrue(N.Sticker(N.SmallPrints).Found(looked), "looking is enough (§14)");
            Assert.IsFalse(looked.Has(LanternFact.BootCompared));
        }

        [Test]
        public void StateFromSavedFactsKeepsTheStampHonest()
        {
            var forged = LanternState.FromFacts(new[] { LanternFact.CaseStamped, LanternFact.SolvedWho });
            Assert.IsFalse(forged.Stamped, "a stamp without its conditions is dropped");
            var whole = LanternState.FromFacts(new[] { LanternFact.SolvedWho, LanternFact.SolvedWay, LanternFact.JuneMet });
            Assert.IsTrue(whole.Stamped, "a save interrupted before the stamp gets it back");
            Assert.IsTrue(LanternState.FromFacts(new[] { LanternFact.LanternSeen }).Has(LanternFact.LanternGift));
        }

        internal static IEnumerable<int[]> Permutations(int n)
        {
            var a = Enumerable.Range(0, n).ToArray();
            return Permute(a, 0);
        }

        private static IEnumerable<int[]> Permute(int[] a, int k)
        {
            if (k == a.Length)
            {
                yield return (int[])a.Clone();
                yield break;
            }

            for (int i = k; i < a.Length; i++)
            {
                (a[k], a[i]) = (a[i], a[k]);
                foreach (var p in Permute(a, k + 1))
                {
                    yield return p;
                }

                (a[k], a[i]) = (a[i], a[k]);
            }
        }
    }

    public class LanternHintTests
    {
        [Test]
        public void HintsFollowTheEarliestOpenQuestionsMissingIdea()
        {
            var play = new LanternPlay();
            play.Do(LanternActionKind.Intro);
            Assert.AreEqual(LanternObjective.Porch, LanternHints.ObjectiveFor(play.State), "nothing found: the glowing porch");
            play.Do(LanternActionKind.LookAtLantern);
            Assert.AreEqual(LanternObjective.PorchRail, LanternHints.ObjectiveFor(play.State));
            play.Do(LanternActionKind.LookUp);
            Assert.AreEqual(LanternObjective.NanaPorch, LanternHints.ObjectiveFor(play.State));
            play.Talk(LanternWitness.Nana);
            Assert.AreEqual(LanternObjective.Bench, LanternHints.ObjectiveFor(play.State), "way: not the front");
            play.Talk(LanternWitness.Vale);
            Assert.AreEqual(LanternObjective.SidePassage, LanternHints.ObjectiveFor(play.State));
            play.Do(LanternActionKind.LookAtGate);
            Assert.AreEqual(LanternObjective.MeetJune, LanternHints.ObjectiveFor(play.State));
            play.Talk(LanternWitness.June);
            Assert.AreEqual(LanternObjective.Notebook, LanternHints.ObjectiveFor(play.State));
            play.Solve(N.QuestionWay, N.SideGate, N.ValeWatch);
            play.Solve(N.QuestionWho, N.NanaHat, N.WindowGirl, N.StarLantern);
            Assert.AreEqual(LanternObjective.FreeRoam, LanternHints.ObjectiveFor(play.State));

            var green = new LanternPlay();
            green.Do(LanternActionKind.LookUp);
            Assert.AreEqual(LanternObjective.Green, LanternHints.ObjectiveFor(green.State), "her sign: the lantern table");
        }

        [Test]
        public void HintLinesNameAreasNeverAnswersOrClues()
        {
            var forbidden = new HashSet<string>();
            foreach (var question in N.Questions)
            {
                forbidden.Add(question.AnswerKey);
                forbidden.Add(question.QuestionKey);
            }

            foreach (var sticker in N.Stickers)
            {
                forbidden.Add(sticker.NoteKey);
                forbidden.Add(sticker.TagKey);
            }

            foreach (LanternObjective objective in Enum.GetValues(typeof(LanternObjective)))
            {
                foreach (HintTier tier in Enum.GetValues(typeof(HintTier)))
                {
                    string key = LanternHints.HintFor(objective, tier);
                    Assert.IsNotNull(key);
                    Assert.IsFalse(forbidden.Contains(key), objective + " " + tier);
                }

                bool physical = objective != LanternObjective.Notebook && objective != LanternObjective.FreeRoam;
                Assert.AreEqual(physical, LanternHints.AreaFor(objective) != null, objective.ToString());
            }

            Assert.AreEqual(HintMoves.LineKey(HintMove.Jump),
                LanternHints.HintFor(LanternObjective.MeetJune, HintTier.Action, HintMove.Jump));
            Assert.AreEqual(LocalizationKeys.Lantern.HintPorchLocate, LanternHints.HintFor(LanternObjective.Porch, HintTier.Action),
                "no move blocks the way: the radio stays on two pips");
        }

        [Test]
        public void HintAreasHoldAPlaceClearOfEveryClue()
        {
            foreach (var area in LanternHintAreas.All)
            {
                float clearance = LanternHintAreas.Clearance(area, out string nearest);
                Assert.GreaterOrEqual(clearance, HintAreas.MinClearance, area.Id + " is too close to " + nearest);
                Assert.GreaterOrEqual(area.Radius, HintAreas.MinRadius, area.Id);
            }
        }

        [Test]
        public void TheSessionEscalatesAndRestartsWithANewObjective()
        {
            var session = new LanternHintSession();
            var state = LanternState.Empty.Apply(LanternAction.Of(LanternActionKind.Intro)).State;
            Assert.AreEqual(LocalizationKeys.Lantern.HintPorchObserve, session.Request(state));
            Assert.AreEqual(LocalizationKeys.Lantern.HintPorchLocate, session.Request(state));
            Assert.AreEqual(LocalizationKeys.Lantern.HintPorchLocate, session.Request(state), "two pips where no move blocks the way");
            state = state.Apply(LanternAction.Of(LanternActionKind.LookAtLantern)).State;
            Assert.AreEqual(LocalizationKeys.Lantern.HintPorchRailObserve, session.Request(state));
        }

        [Test]
        public void AStuckMusingsPlaceLeadsToThatAreasHints()
        {
            foreach (var sticker in N.Stickers)
            {
                var objective = LanternHints.ObjectiveForPlace(sticker.PlaceAnchor);
                if (sticker.PlaceAnchor == LanternAnchors.BeaCorner)
                {
                    continue; // Bea's testimony answers only the extra question: no musing ever points to it
                }

                Assert.IsNotNull(LanternHints.AreaFor(objective), sticker.Id);
            }
        }
    }

    public class LanternProgressTests
    {
        [Test]
        public void TheStringLightsOneSmallLanternPerQuestionAndTheBigOneWithTheStamp()
        {
            var play = new LanternPlay();
            Assert.AreEqual(default(LanternString), LanternString.For(play.State));
            foreach (var action in LanternPlay.ClueActions)
            {
                play.Do(action);
            }

            play.Do(LanternPlay.SolveWho);
            var s = LanternString.For(play.State);
            Assert.IsTrue(s.WhoLit);
            Assert.IsFalse(s.WayLit || s.WhyLit || s.BigLit);
            play.Do(LanternPlay.SolveWay);
            play.Talk(LanternWitness.June);
            s = LanternString.For(play.State);
            Assert.IsTrue(s.WayLit && s.BigLit);
            Assert.IsFalse(s.WhyLit);
            play.Do(LanternPlay.SolveWhy);
            Assert.IsTrue(LanternString.For(play.State).SmallLit(2));
        }

        [Test]
        public void TheBadgeComesWithTheStampAndStaysThroughAReplay()
        {
            Assert.AreEqual(BadgeStep.NewKid, LanternProgress.Badge(false, LanternState.Empty));
            Assert.AreEqual(BadgeStep.JuniorDetective, LanternProgress.Badge(false, LanternPlay.Canonical().State));
            Assert.AreEqual(BadgeStep.JuniorDetective, LanternProgress.Badge(true, LanternState.Empty), "a replay keeps it");
            Assert.AreEqual(LocalizationKeys.Lantern.BadgeJuniorDetective, LanternProgress.BadgeTitleKey(BadgeStep.JuniorDetective));
        }

        [Test]
        public void AReplayRestsTheCasesStreetMemoriesButKeepsTheBadge()
        {
            var stamped = LanternPlay.Canonical().State;
            var street = SpookyStreet.Core.Street.StreetRules.Observe(SpookyStreet.Core.Street.StreetState.Empty, stamped);
            Assert.IsTrue(street.HasSolved(LanternCase.CaseId));
            Assert.AreSame(street, SpookyStreet.Core.Street.StreetRules.Observe(street, stamped), "idempotent");

            var shown = SpookyStreet.Core.Street.StreetView.From(street, stamped);
            Assert.IsTrue(shown.Shows(SpookyStreet.Core.Street.StreetMemory.OwlShow));
            Assert.IsTrue(shown.Shows(SpookyStreet.Core.Street.StreetMemory.PorchLanterns));
            Assert.IsFalse(shown.Resting);

            var replay = SpookyStreet.Core.Street.StreetView.From(street, LanternState.Empty);
            Assert.IsTrue(replay.Resting, "the first evening again: the booth shut, the string unlit");
            Assert.IsFalse(replay.Shows(SpookyStreet.Core.Street.StreetMemory.OwlShow));
            Assert.AreEqual(BadgeStep.JuniorDetective, LanternProgress.Badge(street.HasSolved(LanternCase.CaseId), LanternState.Empty));
            Assert.AreEqual(default(LanternString), LanternString.For(LanternState.Empty), "the string rests with the case");
        }

        [Test]
        public void PipsOwnLanternRestsAndTheTableIsAClueWhileTheCaseIsOpen()
        {
            var open = new LanternPlay().Do(LanternActionKind.Intro).State;
            Assert.IsTrue(LanternProgress.PipLanternRests(LanternState.Empty));
            Assert.IsTrue(LanternProgress.PipLanternRests(open));
            Assert.IsFalse(LanternProgress.TableFolds(open));
            Assert.IsTrue(LanternProgress.StarLanternOnHook(open));
            Assert.IsTrue(LanternProgress.GroupsRingPip(open));
            Assert.IsFalse(LanternProgress.StarLanternOnHook(LanternState.Empty), "the opening's dark porch");

            var stamped = LanternPlay.Canonical().State;
            Assert.IsFalse(LanternProgress.PipLanternRests(stamped));
            Assert.IsTrue(LanternProgress.TableFolds(stamped));
            Assert.IsTrue(LanternProgress.StarLanternOnHook(stamped));
        }

        [Test]
        public void TheNotebookShowsOnlyRaisedQuestionsAndNoAnswerBeforeTheChild()
        {
            var play = new LanternPlay();
            play.Do(LanternActionKind.Intro);
            var page = N.Build(play.State);
            Assert.AreEqual(1, page.Questions.Count);
            Assert.IsNull(page.Questions[0].AnswerKey);
            Assert.IsNull(page.Questions[0].AnswerStickers);
            Assert.AreEqual(11, page.OutstandingCount);
            Assert.IsFalse(page.Stamped);

            var done = LanternPlay.Canonical();
            var answers = LanternAnswers.Empty.With(N.QuestionWho, new[] { N.SmallPrints, N.WindowGirl, N.StarLantern });
            page = N.Build(done.State, answers);
            Assert.IsTrue(page.Stamped);
            var who = page.Questions.Single(q => q.Definition.Id == N.QuestionWho);
            CollectionAssert.AreEqual(new[] { N.WindowGirl, N.StarLantern, N.SmallPrints }, who.AnswerStickers,
                "the comic is the child's own stickers, in idea order");
            Assert.AreEqual(3, page.Questions.Count, "why is raised once who is solved");
            Assert.IsNull(N.FirstOpen(done.State), "the extra is never an open question");
        }
    }
}
