using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Flow;
using SpookyStreet.Core.Nonverbal;
using SpookyStreet.Core.Save;
using SpookyStreet.Core.Street;
using SpookyStreet.Localization;
using SpookyStreet.Save;
using SpookyStreet.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Lines = SpookyStreet.Core.Localization.LocalizationKeys.CaseLines;
using N = SpookyStreet.Core.Case.LanternNotebook;
using LanternKeys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// S002.5b "the street remembers" (D29) and the Continue picture recap in the running game, on the lantern case
    /// (docs/case01-lantern.md §11): stamping case 01 and reloading shows the street's changes; a confirmed replay keeps the street but rests case 01's memories until the
    /// stamp; a confirmed New game forgets them; Continue shows a recap of a mid-case and of a closed save, never an
    /// answer. Fresh temporary save folder per test.
    /// </summary>
    public class StreetMemoryPlayTests : InputTestFixture
    {
        private string _directory;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            Localizer.ResetForTests();
            _directory = CaseDirector.UseTemporarySaveDirectory();
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            Assert.IsNotNull(GameBootstrap.Instance);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return null;
            }
        }

        private static IEnumerator Continue()
        {
            Assert.IsTrue(GameBootstrap.Instance.Ui.ContinueButton.gameObject.activeSelf, "Continue is offered");
            GameBootstrap.Instance.Ui.ContinueButton.onClick.Invoke();
            yield return Frames(10);
            Assert.AreEqual(GameState.Playing, GameBootstrap.Instance.Flow.State);
        }

        private static IEnumerator Do(params LanternAction[] actions)
        {
            foreach (var action in actions)
            {
                Director.Do(action);
                for (int guard = 0; guard < 8 && Director.Dialogue.IsOpen; guard++)
                {
                    Director.Dialogue.Skip();
                    yield return Frames(2);
                }

                Director.Bench.End();
                yield return Frames(2);
            }

            Director.Captions.Clear();
        }

        private static LanternAction A(LanternActionKind kind) => LanternAction.Of(kind);

        /// <summary>Case 01 to the stamp: the canonical route, the child's two deductions, then June in the loft.</summary>
        private static LanternState StampedState()
        {
            var state = LanternState.Empty;
            foreach (var action in CanonicalActions())
            {
                state = state.Apply(action).State;
            }

            Assert.IsTrue(state.Stamped);
            return state;
        }

        private static LanternAction[] CanonicalActions() => new[]
        {
            A(LanternActionKind.Intro), A(LanternActionKind.LookAtLantern), A(LanternActionKind.LookUp),
            LanternAction.Talk(LanternWitness.Vale), A(LanternActionKind.LookAtGate), A(LanternActionKind.LookAtPrints),
            LanternAction.Solve(N.QuestionWho, new[] { N.WindowGirl, N.StarLantern, N.SmallPrints }),
            LanternAction.Solve(N.QuestionWay, new[] { N.ValeWatch, N.SideGate }),
            LanternAction.Talk(LanternWitness.June),
        };

        private void WriteCaseSave(LanternState state, string anchor)
        {
            var store = new LanternSaveStore(new DiskSaveFileSystem(), _directory);
            store.Load();
            Assert.IsTrue(store.Save(state, anchor));
        }

        private StreetState StreetOnDisk()
        {
            var store = new StreetStore(new DiskSaveFileSystem(), _directory);
            return store.Load();
        }

        private static void AssertStreetRemembers(string where)
        {
            var director = Director;
            var street = director.Street;
            var view = street.WorldView;
            Assert.IsTrue(view.Remembers(LanternCase.CaseId), where);
            Assert.IsFalse(view.Resting, where);
            Assert.IsTrue(view.PorchLanterns && view.JuneBatLantern && view.BeaLantern && view.GroupsAtPip,
                where + ": the lantern evening's memories (§11)");
            Assert.IsTrue(view.OwlBows && view.BoothOpen, where + ": the owl show stays (D42)");
            Assert.IsFalse(view.JuneOutside || view.FrontDoorOpen || view.BeaOwlSticker,
                where + ": the knocks evening's memories are not the lantern case's");
            Assert.IsTrue(street.BoothLamp.enabled, where + ": the booth is lit");
            if (street.BeaSticker != null)
            {
                Assert.IsFalse(street.BeaSticker.activeSelf, where + ": no owl sticker from the retired knocks evening");
            }

            if (director.Cast != null)
            {
                Assert.AreNotEqual(JunePlacement.Treehouse, director.Cast.JuneMark, where + ": June keeps to the lantern case's spots");
                Assert.IsTrue(director.Cast.Kit == null || director.Cast.Kit.gameObject.activeSelf, where + ": Kit at her open booth");
            }

            if (director.House != null)
            {
                Assert.IsFalse(director.House.DoorOpen, where + ": the lantern case never opens the owl house's door");
            }

            if (director.Workshop != null)
            {
                // S004: in play the show clock drives the owl ("on the hour") instead of the 9 s wind.
                Assert.IsTrue(director.Workshop.OwlBowing && (director.Workshop.WindEnabled || director.Street.ShowClock.Running),
                    where + ": the owl bows with the wind or on the hour");
            }

            Assert.IsTrue(director.Props.BadgeShown, where + ": Pip wears her detective badge");
            var lantern = director.Lantern;
            Assert.AreEqual(!lantern.Stamped || !lantern.Has(LanternFact.ScrapsExamined),
                LanternWorld.IsOffered(LanternStage.LanternTable, lantern, false),
                where + ": the table is a clue only while its star scraps are still to find (they stay findable after the stamp)");
        }

        private static void AssertStreetResting(string where)
        {
            var director = Director;
            var street = director.Street;
            Assert.IsFalse(street.WorldView.Any, where);
            Assert.IsTrue(street.WorldView.Resting, where);
            Assert.IsFalse(street.BoothLamp.enabled, where);
            if (street.BeaSticker != null)
            {
                Assert.IsFalse(street.BeaSticker.activeSelf, where);
            }

            if (director.Cast != null)
            {
                Assert.AreEqual(JunePlacement.Attic, director.Cast.JuneMark, where + ": June keeps her lookout in the loft again");
                Assert.IsFalse(director.Cast.Kit != null && director.Cast.Kit.gameObject.activeSelf, where + ": the booth is shut");
            }

            Assert.IsFalse(director.Props.BadgeShown, where + ": the badge waits for the stamp");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator ClosingCase01AndReloadingShowsTheStreetsChanges()
        {
            yield return Load();
            GameBootstrap.Instance.Ui.NewGameButton.onClick.Invoke();
            yield return Frames(10);
            Assert.IsTrue(Director.Street.State.IsEmpty);
            Assert.IsFalse(Director.Street.BoothLamp.enabled);
            var route = new List<LanternAction>(CanonicalActions());
            route.RemoveAt(0); // the intro already played
            yield return Do(route.ToArray());
            if (Director.Cutscenes.Playing)
            {
                Director.Cutscenes.Player.SkipNow();
            }

            for (int guard = 0; guard < 8 && Director.Dialogue.IsOpen; guard++)
            {
                Director.Dialogue.Skip(); // the reveal's lines
                yield return Frames(2);
            }

            yield return Frames(3);
            Assert.IsTrue(Director.Lantern.Stamped);
            Assert.IsTrue(Director.Street.State.HasSolved(LanternCase.CaseId), "the stamp teaches the street");
            Assert.IsTrue(File.Exists(StreetStore.PathsFor(_directory).Latest), "street.json beside the case save");
            Assert.IsTrue(StreetOnDisk().HasSolved(LanternCase.CaseId));
            Assert.IsTrue(Director.Street.BoothLamp.enabled, "the booth lamp comes on with the stamp");

            // Reload: the world applies the street on load, after the case is closed.
            yield return Load();
            AssertStreetRemembers("after reload");
            yield return Continue();
            AssertStreetRemembers("in play");
            // The street remembers in words: after the stamp friends greet Pip as the detective.
            yield return AssertGreets(LanternWitness.Vale, LanternKeys.ValeAfter, "Mr. Vale: the lantern suits her porch");
            yield return AssertGreets(LanternWitness.June, LanternKeys.JuneWelcome, "June, welcoming her");
        }

        /// <summary>Talks to <paramref name="witness"/> and checks the bubble plays <paramref name="key"/> with its words,
        /// and that the talk leaves the case as it was.</summary>
        private static IEnumerator AssertGreets(LanternWitness witness, string key, string message)
        {
            var before = Director.Lantern;
            Director.Do(LanternAction.Talk(witness));
            yield return Wait(0.3f);
            var dialogue = Director.Dialogue;
            Assert.IsTrue(dialogue.IsOpen, message);
            Assert.AreEqual(key, dialogue.CurrentLine.Key, message);
            Assert.AreEqual(LanternWorld.SpeakerOf(witness), dialogue.CurrentLine.Speaker, message);
            Assert.AreEqual(Localizer.Get(key), dialogue.CurrentText, message + ": the words on the card");
            CollectionAssert.AreEquivalent(before.Facts, Director.Lantern.Facts, message + ": a greeting changes no case fact");
            dialogue.Skip();
            yield return Frames(2);
        }

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator ATalkAfterARememberedLoadPlaysTheChangedGreeting()
        {
            WriteCaseSave(StampedState(), LanternAnchors.Porch);
            yield return Load();
            AssertStreetRemembers("stamped save");
            yield return Continue();
            Assert.IsTrue(Director.Street.WorldView.Remembers(LanternCase.CaseId));
            yield return AssertGreets(LanternWitness.Vale, LanternKeys.ValeAfter, "Mr. Vale");
            yield return AssertGreets(LanternWitness.June, LanternKeys.JuneWelcome, "June");
            yield return AssertGreets(LanternWitness.Kit, LanternKeys.KitBadge, "Aunt Kit at her open booth");
            yield return AssertGreets(LanternWitness.Kit, LanternKeys.KitBadge, "and again: the greeting is how she talks now");
        }

        /// <summary>
        /// S004: after case 01 the owl's wind cycle becomes a show "on the hour" (the bell, three bows, Mr. Vale's
        /// watch) counted only in street play, and three knocks on the booth make the owl bow; inert during a replay.
        /// </summary>
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TheOwlBowsOnTheHourAndOnThreeKnocksOnlyAfterTheCase()
        {
            WriteCaseSave(StampedState(), LanternAnchors.Porch);
            yield return Load();
            yield return Continue();
            var street = Director.Street;
            var clock = street.ShowClock;
            var workshop = Director.Workshop;
            if (workshop == null)
            {
                Assert.Ignore("Greybox build: no workshop to bow.");
            }

            Assert.IsTrue(clock.Running, "the street remembers: the show clock runs");
            Assert.IsFalse(workshop.WindEnabled, "the 9 s wind gives way to the hour");
            float before = clock.Clock;
            yield return Wait(1f);
            Assert.Greater(clock.Clock, before + 0.5f, "it counts play on the street");

            // Anything holding the screen stops it.
            Director.OpenNotebook();
            yield return Frames(3);
            float held = clock.Clock;
            yield return Wait(0.6f);
            Assert.AreEqual(held, clock.Clock, 1e-4f, "the notebook stops the clock");
            Director.Notebook.Close();
            yield return Frames(3);

            // On the hour: the bell, the owl's three bows with the wind wheel, Vale's watch when he is in view.
            int bells = street.BellDings;
            int shows = clock.Shows;
            clock.Advance(BoothShowClock.IntervalSeconds - clock.Clock - 0.3f, true);
            yield return Wait(0.6f);
            Assert.AreEqual(shows + 1, clock.Shows, "one show on the hour");
            Assert.AreEqual(bells + 1, street.BellDings, "the booth's bell dings");
            Assert.IsTrue(workshop.Playing && workshop.WindCycle, "the wheel whirrs and the owl bows");
            yield return Wait(MechanismMotion.CycleSeconds);
            Assert.AreEqual(3, workshop.BowsThisCycle, "three bows");

            // Three knocks on the booth's shutter (Use) make the owl bow (D42: her show, not a clue).
            var point = CaseStage.Find(CaseStage.PointOwlBooth);
            Game.Pip.Teleport(new Vector3(point.Position.X + 0.3f, point.Position.Y, point.Position.Z - 0.8f));
            Director.CutCamera();
            yield return Frames(3);
            var booth = Director.BoothKnock;
            Assert.IsTrue(booth.Offered(Game.Pip.transform.position), "the booth's shutter is offered after the case");
            Assert.AreEqual(SpookyStreet.Core.Localization.LocalizationKeys.Verbs.Knock, booth.VerbKey);
            var stateBefore = Director.Lantern;
            shows = clock.Shows;
            for (int i = 0; i < BoothShowClock.KnocksForBow; i++)
            {
                Assert.AreEqual(shows, clock.Shows, "no bow before the third knock");
                booth.Interact();
                yield return Wait(0.3f);
            }

            Assert.AreEqual(shows + 1, clock.Shows, "the third knock: the owl bows");
            Assert.IsTrue(workshop.Playing);
            Assert.AreSame(stateBefore, Director.Lantern, "a knock changes no case fact");

            // A replay rests the memories: the clock stops and the shutter is not offered.
            Director.Replay();
            yield return Frames(3);
            Assert.IsFalse(clock.Running, "inert while case 01 is replayed");
            Assert.AreEqual(BoothShow.None, clock.Knock());
            Assert.IsFalse(booth.Offered(Game.Pip.transform.position), "no knock on the booth during the replay");
        }

        private static GameBootstrap Game => GameBootstrap.Instance;

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator ReplayKeepsTheStreetButCase01StartsWholeUntilItsStamp()
        {
            // A stamped save from before the street file existed: the first load teaches the street (migration).
            WriteCaseSave(StampedState(), LanternAnchors.Porch);
            Assert.IsFalse(File.Exists(StreetStore.PathsFor(_directory).Latest));
            yield return Load();
            Assert.IsTrue(StreetOnDisk().HasSolved(LanternCase.CaseId), "migrated from no file");
            AssertStreetRemembers("stamped save");
            yield return Continue();

            Director.Replay();
            yield return Frames(5);
            Assert.IsFalse(Director.Lantern.Stamped, "replaying resets the case");
            Assert.LessOrEqual(Director.Lantern.Count, 1, "only the intro's lantern gift, if it already played");
            Assert.IsTrue(Director.Street.State.HasSolved(LanternCase.CaseId), "the street keeps its memory");
            Assert.IsTrue(StreetOnDisk().HasSolved(LanternCase.CaseId), "and so does its file");
            AssertStreetResting("replay");

            // Mid-replay, a reload keeps both: the street remembers, the replayed case's memories rest.
            yield return Do(A(LanternActionKind.LookAtLantern), LanternAction.Talk(LanternWitness.Vale));
            yield return Load();
            Assert.IsTrue(Director.Street.State.HasSolved(LanternCase.CaseId));
            AssertStreetResting("replay after reload");
            yield return Continue();

            // The greetings rest with the other memories: the replay hears the first evening's lines.
            Assert.IsFalse(Director.Street.WorldView.Remembers(LanternCase.CaseId));
            Director.Do(LanternAction.Talk(LanternWitness.Vale));
            yield return Wait(0.3f);
            Assert.AreEqual(LanternKeys.ValeRepeat, Director.Dialogue.CurrentLine.Key, "Mr. Vale tells the replay what he watched");
            Director.Dialogue.Skip();
            yield return Frames(2);

            // Solving it again brings the lamp and the sticker back at the stamp, and the rest on the next load.
            var replayed = Director.Lantern;
            foreach (var action in CanonicalActions())
            {
                if (replayed.Apply(action).Gained.Count > 0)
                {
                    yield return Do(action);
                    replayed = Director.Lantern;
                }
            }

            if (Director.Cutscenes.Playing)
            {
                Director.Cutscenes.Player.SkipNow();
            }

            for (int guard = 0; guard < 8 && Director.Dialogue.IsOpen; guard++)
            {
                Director.Dialogue.Skip();
                yield return Frames(2);
            }

            Assert.IsTrue(Director.Lantern.Stamped);
            Assert.IsTrue(Director.Street.BoothLamp.enabled);
            yield return Load();
            AssertStreetRemembers("replay stamped again");
            yield return Continue();
            yield return AssertGreets(LanternWitness.Vale, LanternKeys.ValeAfter, "the greetings come back with the stamp");
        }

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator AConfirmedNewGameForgetsTheStreet()
        {
            WriteCaseSave(StampedState(), LanternAnchors.Porch);
            yield return Load();
            AssertStreetRemembers("before");
            var ui = GameBootstrap.Instance.Ui;
            ui.NewGameButton.onClick.Invoke();
            yield return Frames(2);
            Assert.IsTrue(Director.Notice.IsOpen, "New game asks first");
            Assert.IsTrue(Director.Street.State.HasSolved(LanternCase.CaseId), "nothing changes before the answer");
            Director.Notice.PrimaryButton.onClick.Invoke();
            yield return Frames(5);
            Assert.IsTrue(Director.Street.State.IsEmpty);
            Assert.IsTrue(StreetOnDisk().IsEmpty);
            Assert.IsFalse(Director.Street.WorldView.Any);
            Assert.IsFalse(Director.Street.BoothLamp.enabled);
            Assert.IsFalse(Director.Street.WorldView.Remembers(LanternCase.CaseId), "the greetings are forgotten too");
            if (Director.Cutscenes.Playing)
            {
                Director.Cutscenes.Player.SkipNow();
                yield return Frames(3);
            }

            Director.Do(LanternAction.Talk(LanternWitness.Vale));
            yield return Wait(0.3f);
            Assert.AreEqual(LanternKeys.ValeWatch, Director.Dialogue.CurrentLine.Key, "Pip is the new kid again");
            Director.Dialogue.Skip();
        }

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator ContinueShowsAPictureRecapOfAMidCaseSave()
        {
            yield return Load();
            Assert.IsFalse(Director.Recap.Visible, "no save, no recap");

            var state = LanternState.Empty;
            foreach (var action in CanonicalActions().Take(6))
            {
                state = state.Apply(action).State; // the lantern, the rail, Mr. Vale, the gate, the prints
            }

            WriteCaseSave(state, LanternAnchors.SideGate);
            yield return Load();
            var recap = Director.Recap;
            Assert.IsTrue(recap.Visible, "Continue shows the recap");
            Assert.IsTrue(GameBootstrap.Instance.Ui.ContinueButton.gameObject.activeSelf);
            Assert.AreEqual(LanternWorld.PlacePart(LanternAnchors.SideGate), recap.PlacePart, "where Pip was");
            var open = N.FirstOpen(state);
            Assert.IsNotNull(open);
            CollectionAssert.AreEqual(ContinueRecap.QuestionChips(open.Id), recap.ChipParts, "the open question's chips");
            Assert.IsTrue(recap.Line.gameObject.activeSelf);
            Assert.AreEqual(Localizer.Get(open.QuestionKey), recap.Line.text, "its words under the pictures");
            Assert.IsFalse(recap.Stamp.activeSelf);
            Assert.AreEqual(1, recap.FilledDots, "chapter 1: nothing answered yet");
            int found = N.Found(state).Count;
            Assert.AreEqual(System.Math.Min(found, ContinueRecap.MaxStickerIcons), recap.StickerIds.Count);
            CollectionAssert.Contains(recap.Texts.ToList(), Localizer.Plural(recap.Recap.StickersKey, found, found));
            AssertNoAnswerText(recap);

            // Continue resumes at that place; back on the title the recap follows the save.
            yield return Continue();
            Assert.AreEqual(LanternAnchors.SideGate, Director.AnchorId);
            GameBootstrap.Instance.Flow.Pause();
            yield return Frames(2);
            GameBootstrap.Instance.Flow.QuitToTitle();
            yield return Frames(3);
            Assert.IsTrue(Director.Recap.Visible);
            AssertNoAnswerText(Director.Recap);
        }

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator ContinueShowsTheStampForAClosedSave()
        {
            WriteCaseSave(StampedState(), LanternAnchors.Porch);
            yield return Load();
            var recap = Director.Recap;
            Assert.IsTrue(recap.Visible);
            Assert.IsTrue(recap.Stamp.activeSelf, "Case closed");
            Assert.IsEmpty(recap.ChipParts, "no open question");
            Assert.IsFalse(recap.Line.gameObject.activeSelf);
            Assert.AreEqual(ContinueRecap.ChapterCount, recap.FilledDots);
            Assert.AreEqual(LanternWorld.PlacePart(LanternAnchors.Porch), recap.PlacePart);
            AssertNoAnswerText(recap);
        }

        private static void AssertNoAnswerText(ContinueRecapView recap)
        {
            var texts = recap.Texts.ToList();
            Assert.IsNotEmpty(texts);
            foreach (var question in N.Questions)
            {
                string answer = Localizer.Get(question.AnswerKey);
                foreach (string text in texts)
                {
                    StringAssert.DoesNotContain(answer, text, "the recap never shows an answer");
                }
            }
        }
    }
}
