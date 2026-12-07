using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Cutscenes;
using SpookyStreet.Core.Save;
using SpookyStreet.Core.World;
using CsKeys = SpookyStreet.Core.Localization.LocalizationKeys.Cutscenes;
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
            Assert.IsNull(LanternCutscenes.Build(LanternCutscenes.StreetRemembersId, open, answers));
            Assert.IsNull(LanternCutscenes.OnContinue(new string[0], open, true, false), "no street scene before the stamp");
            Assert.IsFalse(LanternCutscenes.CanRewatch(C01Cutscenes.RevealId, open));
            Assert.IsFalse(LanternCutscenes.CanRewatch(LanternCutscenes.EndingId, open));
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
            // The case page offers the reveal and the ending ("Watch: the badge"); the street scene once it has played.
            CollectionAssert.AreEqual(new[] { C01Cutscenes.OpeningId, C01Cutscenes.RevealId, LanternCutscenes.EndingId },
                LanternCutscenes.Rewatchable(stamped));
            CollectionAssert.AreEqual(new[] { C01Cutscenes.OpeningId, C01Cutscenes.RevealId, LanternCutscenes.EndingId, LanternCutscenes.StreetRemembersId },
                LanternCutscenes.Rewatchable(stamped, new[] { LanternCutscenes.StreetRemembersId }));
            Assert.AreEqual("cs.c01.ending", LanternCutscenes.EndingId, "the ending has its own id");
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
            // June in the loft with her star paper, after the stickers and before her way: shot in the loft, the paper on cue.
            var loft = reveal.Beats.Single(b => b.Id == "loft");
            int at = reveal.Beats.ToList().IndexOf(loft);
            Assert.AreEqual("table", reveal.Beats[at + 1].Id);
            Assert.IsTrue(reveal.Beats[at - 1].Id.StartsWith("sticker.", StringComparison.Ordinal));
            Assert.IsTrue(loft.Signals.Any(s => s.Channel == CueChannel.World && s.Id == CutsceneWorld.JuneStarPaper));
            Assert.IsTrue(CaseRouteLayout.Inside(loft.Shot.Start.Eye.X, loft.Shot.Start.Eye.Z), "shot inside the loft");
            Assert.IsTrue(CaseRouteLayout.Inside(loft.Shot.End.Eye.X, loft.Shot.End.Eye.Z));
            Assert.GreaterOrEqual(loft.Duration, LanternCutscenes.LoftLookUpAt + Case01PoseArt.StarPaperLookUp.Seconds, "she looks up on screen");
            Assert.IsNull(loft.CaptionKey, "June's lines were on her dialogue card: not repeated here");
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

        [Test]
        public void TheStreetRemembersPlaysOnceOnTheNextLoadAfterTheStamp()
        {
            var stamped = Run(out _, out var answers);
            var none = new string[0];
            Assert.AreEqual(LanternCutscenes.StreetRemembersId, LanternCutscenes.OnContinue(none, stamped, true, false));
            Assert.IsNull(LanternCutscenes.OnContinue(none, stamped, true, true), "not in the run where the stamp landed");
            Assert.IsNull(LanternCutscenes.OnContinue(none, stamped, false, false), "not while a replay rests the memories");
            Assert.IsNull(LanternCutscenes.OnContinue(new[] { LanternCutscenes.StreetRemembersId }, stamped, true, false), "once per save");

            var street = LanternCutscenes.Build(LanternCutscenes.StreetRemembersId, stamped, answers);
            Assert.AreSame(LanternCutscenes.StreetRemembers, street);
            CollectionAssert.AreEqual(new[] { "lane", "bell", "june_window", "hour", "bea", "porch" }, street.Beats.Select(b => b.Id));
            CollectionAssert.AreEqual(new[] { CsKeys.StreetLane, Keys.StreetBell, Keys.StreetJuneWindow, CsKeys.StreetHour, Keys.StreetBeaLantern },
                street.CaptionKeys);
            Assert.IsTrue(street.Beats.Single(b => b.Id == "bell").Signals.Any(s => s.Id == CutsceneWorld.PorchGroup), "the group rings Pip's bell");
            Assert.IsTrue(street.Beats.Single(b => b.Id == "bea").Signals.Any(s => s.Id == CutsceneWorld.BeaLantern), "Bea's new lantern");
            Assert.IsTrue(street.Beats.Single(b => b.Id == "hour").Signals.Any(s => s.Id == CutsceneWorld.OwlShow), "the owl bows on the hour");
            Assert.That(street.Duration, Is.InRange(15f, 22f), "about 15 s");
            Assert.AreEqual(CastActor.Pip, street.Settle.Single().Actor, "play starts behind Pip on her porch");
        }

        [Test]
        public void TheLanternCutscenesFireEveryCueOnceAt30And60FpsAndSkipAnywhere()
        {
            var stamped = Run(out _, out var answers);
            var allowed = new[]
            {
                CharacterClips.Walk, CharacterClips.Wave, CharacterClips.CheckWatch, CharacterClips.Idle, CharacterClips.OpenBooth,
            };
            foreach (string id in new[] { C01Cutscenes.RevealId, LanternCutscenes.EndingId, LanternCutscenes.StreetRemembersId })
            {
                var cutscene = LanternCutscenes.Build(id, stamped, answers);
                var at30 = Play(cutscene, 1f / 30f);
                var at60 = Play(cutscene, 1f / 60f);
                CollectionAssert.AreEqual(at30, at60, id + ": the same events in the same order");
                int cues = cutscene.Beats.Sum(b => b.Cast.Count + b.Signals.Count);
                Assert.AreEqual(cues, at60.Count(e => e.StartsWith("Cast", StringComparison.Ordinal) || e.StartsWith("Signal", StringComparison.Ordinal)),
                    id + ": every cue exactly once");
                Assert.That(cutscene.Duration, Is.InRange(Cutscene.MinSeconds, Cutscene.MaxSeconds), id);
                foreach (var beat in cutscene.Beats)
                {
                    Assert.LessOrEqual(beat.Duration, 6f, beat.Id + ": one idea, a few seconds");
                    foreach (var cue in beat.Cast.Where(c => c.Clip != null))
                    {
                        CollectionAssert.Contains(allowed, cue.Clip, beat.Id + " uses only clips the cast has");
                    }
                }

                // Skip at any time: it ends, and nothing fires after the skip.
                for (float skipAt = 0f; skipAt < cutscene.Duration; skipAt += 1.7f)
                {
                    var playback = new CutscenePlayback(cutscene, false);
                    playback.Advance(0f);
                    float t = 0f;
                    while (t < skipAt && !playback.IsDone)
                    {
                        playback.Advance(1f / 60f);
                        t += 1f / 60f;
                    }

                    playback.Skip();
                    var after = new List<CutsceneEvent>();
                    for (int i = 0; i < 600 && !playback.IsDone; i++)
                    {
                        after.AddRange(playback.Advance(1f / 30f));
                    }

                    Assert.IsTrue(playback.IsDone, id + " ends after a skip at " + skipAt);
                    CollectionAssert.AreEqual(new[] { CutsceneEventKind.Ended }, after.Select(e => e.Kind), id + ": no cue after a skip at " + skipAt);
                }
            }
        }

        private static List<string> Play(Cutscene cutscene, float dt)
        {
            var playback = new CutscenePlayback(cutscene, false);
            var log = playback.Advance(0f).Select(Describe).ToList();
            for (int i = 0; i < 4000 && !playback.IsDone; i++)
            {
                log.AddRange(playback.Advance(dt).Select(Describe));
            }

            Assert.IsTrue(playback.IsDone, cutscene.Id + " ends");
            return log;
        }

        private static string Describe(CutsceneEvent e) =>
            e.Kind + ":" + e.Beat + ":" + (e.Cast != null ? e.Cast.ToString() : "") + (e.Signal != null ? e.Signal.ToString() : "");

        [Test]
        public void ALanternSavesSeenSeedIsTheEndingAfterTheUpdate()
        {
            // The seen set as the build that shipped the ending wrote it: the ending under the seed's id, no knocks facts.
            var fs = new MemorySaveFileSystem();
            var store = new CutsceneProgressStore(fs, "saves");
            string json = "{\"schemaVersion\": 1, \"caseId\": \"" + CaseDefinition.CaseId + "\", \"seenCutscenes\": [\"cs.c01.opening\", " +
                          "\"cs.c01.reveal\", \"cs.c01.seed\"], \"basisFacts\": []}";
            Assert.IsTrue(CutsceneProgressData.TryRead(json, out var data, out _));
            CollectionAssert.AreEquivalent(new[] { C01Cutscenes.OpeningId, C01Cutscenes.RevealId, LanternCutscenes.EndingId }, data.Seen);

            var stamped = Run(out _, out _);
            Assert.IsNull(LanternCutscenes.AfterCutscene(C01Cutscenes.RevealId, false, data.Seen, stamped), "the ending does not play twice");
            CollectionAssert.Contains(LanternCutscenes.Rewatchable(stamped, data.Seen), LanternCutscenes.EndingId, "and it is on the case page");

            // Written back, it is the ending's own id from now on.
            store.Load(CaseState.Empty);
            store.MarkSeen(LanternCutscenes.EndingId, CaseState.Empty);
            CollectionAssert.Contains(new CutsceneProgressStore(fs, "saves").Load(CaseState.Empty), LanternCutscenes.EndingId);
        }
    }
}
