using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Cutscenes;
using Keys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;
using N = SpookyStreet.Core.Case.LanternNotebook;

namespace SpookyStreet.Tests.Core
{
    /// <summary>Case 01 "Lantern"'s reveal and ending cutscenes (docs/case01-lantern.md §9): when they play and what they show.</summary>
    public class LanternCutsceneTests
    {
        private static readonly string[] Who = { N.WindowGirl, N.StarLantern, N.SmallPrints };
        private static readonly string[] Way = { N.ValeWatch, N.SideGate };

        private static LanternState Run(out LanternStep last, out LanternAnswers answers, bool meetJune = true)
        {
            var actions = new[]
            {
                LanternAction.Of(LanternActionKind.Intro), LanternAction.Of(LanternActionKind.LookAtLantern),
                LanternAction.Of(LanternActionKind.LookUp), LanternAction.Talk(LanternWitness.Vale),
                LanternAction.Of(LanternActionKind.LookAtGate), LanternAction.Of(LanternActionKind.LookAtPrints),
                LanternAction.Solve(N.QuestionWho, Who), LanternAction.Solve(N.QuestionWay, Way),
            };
            var state = LanternState.Empty;
            answers = LanternAnswers.Empty;
            last = null;
            foreach (var action in actions.Concat(meetJune ? new[] { LanternAction.Talk(LanternWitness.June) } : new LanternAction[0]))
            {
                last = state.Apply(action);
                state = last.State;
                if (action.Kind == LanternActionKind.Solve && last.Outcome == LanternOutcome.Progressed)
                {
                    answers = answers.With(action.Question, action.Stickers);
                }
            }

            return state;
        }

        [Test]
        public void NeitherPlaysAheadOfTheChild()
        {
            var open = Run(out var step, out var answers, meetJune: false);
            Assert.IsFalse(open.Stamped);
            Assert.IsNull(LanternCutscenes.AfterStamp(step, new string[0]), "no reveal before June");
            Assert.IsNull(LanternCutscenes.Build(C01Cutscenes.RevealId, open, answers));
            Assert.IsNull(LanternCutscenes.Build(LanternCutscenes.EndingId, open, answers));
            Assert.IsFalse(LanternCutscenes.CanRewatch(C01Cutscenes.RevealId, open));
            CollectionAssert.AreEqual(new[] { C01Cutscenes.OpeningId }, LanternCutscenes.Rewatchable(open));
            Assert.AreSame(C01Cutscenes.Opening, LanternCutscenes.Build(C01Cutscenes.OpeningId, open, answers));
        }

        [Test]
        public void TheStampPlaysTheRevealOnceAndTheEndingFollowsIt()
        {
            var stamped = Run(out var step, out _);
            Assert.IsTrue(step.StampedCase);
            Assert.AreEqual(C01Cutscenes.RevealId, LanternCutscenes.AfterStamp(step, new string[0]));
            Assert.IsNull(LanternCutscenes.AfterStamp(step, new[] { C01Cutscenes.RevealId }), "once per save");

            Assert.AreEqual(LanternCutscenes.EndingId, LanternCutscenes.AfterCutscene(C01Cutscenes.RevealId, false, new[] { C01Cutscenes.RevealId }, stamped));
            Assert.IsNull(LanternCutscenes.AfterCutscene(C01Cutscenes.RevealId, true, new string[0], stamped), "a rewatch never chains");
            Assert.IsNull(LanternCutscenes.AfterCutscene(C01Cutscenes.RevealId, false, new[] { LanternCutscenes.EndingId }, stamped));
            Assert.IsNull(LanternCutscenes.AfterCutscene(LanternCutscenes.EndingId, false, new string[0], stamped));
            CollectionAssert.AreEqual(new[] { C01Cutscenes.OpeningId, C01Cutscenes.RevealId }, LanternCutscenes.Rewatchable(stamped));
            Assert.IsTrue(C01Cutscenes.IsKnown(LanternCutscenes.EndingId), "the seen set records the ending");
        }

        [Test]
        public void TheRevealShowsTheChildsStickersThenJunesWay()
        {
            var stamped = Run(out _, out var answers);
            var reveal = LanternCutscenes.Build(C01Cutscenes.RevealId, stamped, answers);
            Assert.IsNotNull(reveal);
            Assert.AreEqual(C01Cutscenes.RevealId, reveal.Id);
            CollectionAssert.AreEqual(Way.Concat(Who).ToArray(), reveal.Stickers, "the way's stickers, then the who's, as she placed them");
            CollectionAssert.AreEqual(new[] { Keys.RevealTable, Keys.RevealGardenGate, Keys.RevealStones, Keys.RevealHook }, reveal.CaptionKeys);
            Assert.IsTrue(reveal.HidePip, "Pip may stand anywhere when it plays");
            Assert.That(reveal.Duration, Is.InRange(Cutscene.MinSeconds, Cutscene.MaxSeconds));
        }

        [Test]
        public void TheEndingFoldsTheBatLanternGivesTheBadgeAndRestsOnTheCrest()
        {
            var stamped = Run(out _, out var answers);
            var ending = LanternCutscenes.Build(LanternCutscenes.EndingId, stamped, answers);
            Assert.AreSame(LanternCutscenes.Ending, ending);
            CollectionAssert.AreEqual(new[]
            {
                Keys.EndingFold, Keys.EndingWindow, Keys.EndingBooth, Keys.EndingBadge, Keys.EndingString, Keys.EndingDrawing,
            }, ending.CaptionKeys);
            Assert.That(ending.Duration, Is.InRange(Cutscene.MinSeconds, Cutscene.MaxSeconds));
            Assert.AreEqual(1, ending.Settle.Count, "play starts on Pip's porch");
            Assert.AreEqual(CastActor.Pip, ending.Settle[0].Actor);
        }
    }
}
