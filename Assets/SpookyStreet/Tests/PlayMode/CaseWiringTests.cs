using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Flow;
using SpookyStreet.Core.Save;
using SpookyStreet.Core.World;
using SpookyStreet.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using LanternKeys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;
using NoteKeys = SpookyStreet.Core.Localization.LocalizationKeys.Notebook;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// Case 01 "Lantern" wiring (S002 harness, ported from the knocks case): Use targets report lantern actions, the
    /// dialogue card plays the step's lines, the intro lights the star lantern once, the notebook shows the case, and
    /// saves restore the facts. Every test runs against a fresh temporary save folder.
    /// </summary>
    public class CaseWiringTests : InputTestFixture
    {
        private const string SceneName = "LanternLane";

        private Keyboard _keyboard;
        private string _saves;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            Localizer.ResetForTests();
            _saves = CaseDirector.UseTemporarySaveDirectory();
        }

        private static IEnumerator LoadGame()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            Assert.IsNotNull(GameBootstrap.Instance, "scene did not create GameBootstrap");
            Assert.IsNotNull(GameBootstrap.Instance.Director, "GameBootstrap did not create the case director");
        }

        private static IEnumerator StartGame()
        {
            yield return LoadGame();
            GameBootstrap.Instance.Ui.NewGameButton.onClick.Invoke();
            yield return Frames(10);
            Assert.AreEqual(GameState.Playing, GameBootstrap.Instance.Flow.State);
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

        /// <summary>Queued so the press is processed in the next frame's input update, before Update reads it.</summary>
        private IEnumerator Tap(KeyControl key)
        {
            Press(key, queueEventOnly: true);
            yield return null;
            yield return null;
            Release(key, queueEventOnly: true);
            yield return null;
        }

        /// <summary>Puts Pip <paramref name="distance"/> m from a stage point, on the side away from <paramref name="away"/>.</summary>
        private static IEnumerator StandAt(string pointId, Vector3 away, float distance)
        {
            var game = GameBootstrap.Instance;
            var point = LanternWorld.Find(pointId);
            var at = new Vector3(point.Position.X, point.Position.Y, point.Position.Z);
            away.y = 0f;
            game.Pip.Teleport(at + away.normalized * distance + Vector3.up * 0.1f);
            yield return Wait(0.5f); // settle and let the interaction cool-down pass
            var target = game.Director.Targets.Current;
            Assert.IsNotNull(target, "no Use target near " + pointId);
            Assert.AreEqual(pointId, target.Id, "wrong Use target selected");
            Assert.AreEqual(LanternWorld.VerbKey(target.Id, game.Director.Lantern), game.Ui.UseVerbKey, "Use disc shows the verb");
        }

        private static Vector3 PointPosition(string id)
        {
            var p = LanternWorld.Find(id).Position;
            return new Vector3(p.X, p.Y, p.Z);
        }

        /// <summary>Beside Bea, on the lane side.</summary>
        private static IEnumerator StandByBea() =>
            StandAt(LanternStage.Bea, Mathf.Abs(PointPosition(LanternStage.Bea).z) > 0.8f
                ? new Vector3(0f, 0f, -Mathf.Sign(PointPosition(LanternStage.Bea).z)) : Vector3.right, 1.0f);

        /// <summary>
        /// uGUI draws nothing when a line does not fit its rect (Andika's line box is ~1.5 × the font size): every
        /// non-empty label must show at least one character (CI run 45 frames).
        /// </summary>
        private static void AssertEveryLabelDraws(GameObject root)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var text in root.GetComponentsInChildren<UnityEngine.UI.Text>())
            {
                if (string.IsNullOrEmpty(text.text))
                {
                    continue;
                }

                var settings = text.GetGenerationSettings(text.rectTransform.rect.size);
                var generator = new TextGenerator();
                generator.Populate(text.text, settings);
                Assert.Greater(generator.characterCountVisible, 0, $"{text.name} ('{text.text}') draws nothing: rect too short");
            }
        }

        [UnityTest]
        public IEnumerator TalkingToBeaRecordsBeaSpokeAndPlaysHerLine()
        {
            yield return StartGame();
            var game = GameBootstrap.Instance;
            var director = game.Director;
            yield return StandByBea();

            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(director.Lantern.Has(LanternFact.BeaSpoke), "talking to Bea records beaSpoke");
            Assert.IsTrue(director.Dialogue.IsOpen, "her line plays on the speech card");
            Assert.IsTrue(director.Captions.Raised, "captions lift above the speech card");
            Assert.AreEqual(Speaker.Bea, director.Dialogue.CurrentLine.Speaker);
            Assert.AreEqual(LanternKeys.BeaDarkPorch, director.Dialogue.CurrentLine.Key);
            Assert.AreEqual(Localizer.Get(LanternKeys.BeaDarkPorch), director.Dialogue.CurrentText);
            yield return null;
            AssertEveryLabelDraws(director.Dialogue.gameObject);
            Assert.IsFalse(game.Controls.GameplayEnabled, "the conversation holds gameplay input");
            Assert.IsTrue(File.Exists(LanternSaveStore.PathsFor(_saves).Latest), "a gained fact autosaves");

            var bea = game.Witnesses != null ? game.Witnesses.Bea : null;
            if (bea != null && bea.Avatar.IsAnimated)
            {
                yield return Frames(2);
                Assert.IsTrue(bea.Conversing);
                Assert.AreEqual(CharacterClips.Talk, bea.Avatar.Loop, "Bea plays her talk loop while speaking");
            }

            // Tap anywhere: the only line closes, control returns.
            yield return Wait(0.3f);
            director.Dialogue.Advance();
            yield return Frames(3);
            Assert.IsFalse(director.Dialogue.IsOpen);
            Assert.IsTrue(game.Controls.GameplayEnabled, "control returns after the conversation");
            if (bea != null)
            {
                Assert.IsFalse(bea.Conversing);
            }

            // A repeat plays her second line and gains nothing.
            var before = director.Lantern;
            var step = director.Do(LanternAction.Talk(LanternWitness.Bea));
            Assert.AreEqual(LanternOutcome.Repeated, step.Outcome);
            Assert.AreSame(before, director.Lantern);
            Assert.AreEqual(LanternKeys.BeaLantern, director.Dialogue.CurrentLine.Key);
        }

        [UnityTest]
        public IEnumerator HoldingUseDoesNotSkipLines()
        {
            yield return StartGame();
            var director = GameBootstrap.Instance.Director;
            yield return StandByBea();

            Press(_keyboard.eKey, queueEventOnly: true);
            yield return Frames(3);
            Assert.IsTrue(director.Dialogue.IsOpen, "pressing Use opened the conversation");
            yield return Wait(1.2f); // still holding Use
            Assert.IsTrue(director.Dialogue.IsOpen, "holding Use must not dismiss the line");
            Assert.AreEqual(0, director.Dialogue.LineIndex);

            Release(_keyboard.eKey, queueEventOnly: true);
            yield return Frames(3);
            Assert.IsTrue(director.Dialogue.IsOpen, "releasing does not advance either");
            yield return Tap(_keyboard.eKey);
            yield return Frames(2);
            Assert.IsFalse(director.Dialogue.IsOpen, "a fresh press advances (closes the single line)");
        }

        [UnityTest]
        public IEnumerator BenchViewRecordsTheViewAndHandsTheCameraBack()
        {
            yield return StartGame();
            var game = GameBootstrap.Instance;
            var director = game.Director;
            // In front of the free end of the bench (the direction Mr. Vale faces).
            float facing = (EnvironmentLayout.BenchYaw + EnvironmentLayout.ModelFacingOffset) * Mathf.Deg2Rad;
            yield return StandAt(LanternStage.Bench, new Vector3(Mathf.Sin(facing), 0f, Mathf.Cos(facing)), 1.2f);

            yield return Tap(_keyboard.eKey);
            Assert.IsTrue(director.Lantern.Has(LanternFact.ViewChecked), "sitting records the view");
            Assert.IsTrue(director.Bench.Active, "the camera drops to the bench viewpoint");
            Assert.AreEqual(BenchView.BenchShot, director.Bench.Shot);
            Assert.AreEqual(LanternKeys.ExamineBenchView, director.Dialogue.CurrentLine.Key, "Pip says what she sees");
            Assert.IsTrue(director.Bench.Active, "the shot holds under her line");
            director.Dialogue.Skip();
            yield return Frames(3);

            Press(_keyboard.sKey);
            yield return Frames(5);
            Release(_keyboard.sKey);
            Assert.IsFalse(director.Bench.Active, "moving hands the camera back");

            // Without moving it times out after the hold.
            director.Do(LanternAction.Of(LanternActionKind.SitOnBench));
            Assert.IsTrue(director.Bench.Active);
            director.Dialogue.Skip();
            yield return Wait(BenchView.HoldSeconds + 0.3f);
            Assert.IsFalse(director.Bench.Active);
        }

        [UnityTest]
        public IEnumerator TheOwlHouseDoorStaysShutAndOffersNothingToKnock()
        {
            // Replaces FrontDoorIsStuckFromOutsideWithNoFact: the lantern case never opens or knocks on the owl house door.
            yield return StartGame();
            var game = GameBootstrap.Instance;
            var door = CaseStage.FrontDoor;
            game.Pip.Teleport(new Vector3(door.X, door.Y + 0.1f, door.Z - 0.6f));
            yield return Wait(0.5f);
            Assert.IsTrue(game.Director.House == null || !game.Director.House.DoorOpen, "the owl house door stays shut");
            Assert.AreNotEqual(SpookyStreet.Core.Localization.LocalizationKeys.Verbs.Knock, game.Ui.UseVerbKey, "nothing to knock on");
            if (game.Director.Targets.Current != null)
            {
                StringAssert.StartsWith("lantern.", game.Director.Targets.Current.Id);
            }
        }

        [UnityTest]
        public IEnumerator TheIntroLightsTheStarLanternOnce()
        {
            // Replaces KnocksPlayOnceOnTheFirstSteps and KnocksPlayEvenWhenPipGoesStraightPast: the case's opening beat
            // is now the star lantern lit on Pip's hook as play starts (§5), once.
            yield return StartGame();
            var director = GameBootstrap.Instance.Director;
            int gifts = 0;
            director.LanternStepped += step => gifts += step.Gains(LanternFact.LanternGift) ? 1 : 0;
            Assert.IsTrue(director.Lantern.Has(LanternFact.LanternGift), "lit as play starts");
            Assert.IsTrue(director.Props.StarLanternShown);
            Assert.IsFalse(director.Dialogue.IsOpen, "the intro never stops play");

            Press(_keyboard.wKey);
            yield return Wait(1.0f);
            Release(_keyboard.wKey);
            GameBootstrap.Instance.Pip.Teleport(new Vector3(0f, 0.1f, -6f));
            yield return Frames(5);
            Assert.AreEqual(0, gifts, "it happens once");
            Assert.AreEqual(1, director.Lantern.Count);
        }

        [UnityTest]
        public IEnumerator NotebookShowsOnlyRaisedQuestionsAndTheRadioMuses()
        {
            yield return StartGame();
            var game = GameBootstrap.Instance;
            var director = game.Director;
            Assert.IsTrue(director.NotebookButton.gameObject.activeInHierarchy, "notebook disc in the HUD");
            director.NotebookButton.onClick.Invoke();
            yield return Frames(2);

            var notebook = director.Notebook;
            Assert.IsTrue(notebook.IsOpen);
            Assert.IsFalse(game.Controls.GameplayEnabled, "the notebook holds gameplay input");
            Assert.AreEqual(1, notebook.QuestionLabels.Count, "only the lantern has asked anything (D26)");
            Assert.AreEqual(Localizer.Get(LanternKeys.QuestionWho), notebook.QuestionLabels[0].text);
            Assert.IsNull(notebook.AnswerLabels[0], "nothing answered before the child solves it");
            Assert.IsNull(notebook.FinalCard);
            Assert.AreEqual(3, notebook.Slots.Count, "three empty slots");
            Assert.Greater(notebook.OutlineCount, 0, "a ? for clues still out there");

            // The radio on an open question: Pip muses with its captions and the missing clue's place lights.
            notebook.HintButton.onClick.Invoke();
            yield return null;
            Assert.IsNotNull(notebook.Thought, "Pip's musing");
            CollectionAssert.AreEqual(new[] { LanternKeys.MusingFaceQuestion, LanternKeys.MusingPrintBoot }, notebook.ThoughtCaptionKeys,
                "both pictures of the musing read as their captions");
            Assert.IsNotNull(notebook.PlaceBadge, "the missing clue shows its place");

            notebook.CloseButton.onClick.Invoke();
            yield return Frames(3);
            Assert.IsFalse(notebook.IsOpen);
            Assert.IsTrue(game.Controls.GameplayEnabled);

            // Mr. Vale raises the way question; a found sticker sits in the tray and its tap shows its memory.
            director.Do(LanternAction.Talk(LanternWitness.Vale));
            director.Dialogue.Skip();
            director.Do(LanternAction.Of(LanternActionKind.SitOnBench));
            director.Dialogue.Skip();
            yield return Frames(2);
            director.OpenNotebook();
            yield return Frames(2);
            Assert.AreEqual(2, notebook.QuestionLabels.Count);
            Assert.AreEqual(Localizer.Get(LanternKeys.QuestionWay), notebook.QuestionLabels[1].text);
            Assert.AreEqual(2, notebook.TrayStickers.Count);
            AssertEveryLabelDraws(notebook.gameObject);
            notebook.TapSticker(LanternNotebook.BenchView);
            // D32: the tap opens the sticker's memory card, captioned with its note.
            Assert.AreEqual(LanternNotebook.BenchView, notebook.MemorySticker, "the tap shows where it was found");
            Assert.AreEqual(LanternMemories.For(LanternNotebook.BenchView).CaptionKey, notebook.MemoryCard.CaptionKey);
            Assert.AreEqual(LanternNotebook.BenchView, notebook.HeldSticker, "tap-tap: the sticker is picked up");
            notebook.Close();
        }

        [UnityTest]
        public IEnumerator SaveThenReloadRestoresFactsAndContinues()
        {
            yield return StartGame();
            var director = GameBootstrap.Instance.Director;
            director.Do(LanternAction.Talk(LanternWitness.Bea));
            director.Dialogue.Skip();
            director.Do(LanternAction.Of(LanternActionKind.LookAtScrap));
            director.Dialogue.Skip();
            Assert.IsTrue(director.HasSave);
            Assert.IsTrue(File.Exists(LanternSaveStore.PathsFor(_saves).Latest));

            // Reload the scene: the new director reads the same folder before play starts.
            yield return LoadGame();
            var game = GameBootstrap.Instance;
            var restored = game.Director;
            Assert.AreNotSame(director, restored);
            Assert.AreEqual(GameState.Title, game.Flow.State);
            Assert.AreEqual(SaveLoadStatus.Latest, restored.Resume.Status);
            Assert.IsTrue(restored.Lantern.Has(LanternFact.BeaSpoke));
            Assert.IsTrue(restored.Lantern.Has(LanternFact.ScrapExamined));
            Assert.IsTrue(restored.Props.StarLanternShown, "the world is rebuilt from facts before play");
            Assert.IsFalse(restored.Notice.IsOpen, "a clean resume needs no notice");
            Assert.IsTrue(game.Ui.ContinueButton.gameObject.activeSelf, "Continue is offered");

            game.Ui.ContinueButton.onClick.Invoke();
            yield return Frames(3);
            Assert.AreEqual(GameState.Playing, game.Flow.State);
            Assert.IsTrue(LanternWorld.TryGetAnchor(restored.AnchorId, out var anchor));
            Vector3 pip = game.Pip.transform.position;
            Assert.Less(new Vector2(pip.x - anchor.X, pip.z - anchor.Z).magnitude, 0.6f, "Pip resumes at the saved anchor");
            Assert.IsTrue(restored.Lantern.Has(LanternFact.BeaSpoke), "facts survive Continue");

            // New game with a case in progress asks first.
            game.Flow.Pause();
            game.Flow.QuitToTitle();
            yield return null;
            game.Ui.NewGameButton.onClick.Invoke();
            Assert.AreEqual(GameState.Title, game.Flow.State, "new game waits for confirmation");
            Assert.IsTrue(restored.Notice.IsOpen);
            restored.Notice.PrimaryButton.onClick.Invoke();
            yield return Frames(2);
            Assert.AreEqual(GameState.Playing, game.Flow.State);
            CollectionAssert.AreEqual(new[] { LanternFact.LanternGift }, restored.Lantern.Facts, "a new case starts with only the gift");
        }

        [UnityTest]
        public IEnumerator ClosedCaseShowsTheFinalCardAndReplayResetsOnlyTheCase()
        {
            yield return StartGame();
            var director = GameBootstrap.Instance.Director;
            foreach (var action in new[]
                     {
                         LanternAction.Of(LanternActionKind.LookAtLantern), LanternAction.Of(LanternActionKind.LookUp),
                         LanternAction.Talk(LanternWitness.Vale), LanternAction.Of(LanternActionKind.LookAtGate),
                         LanternAction.Of(LanternActionKind.LookAtPrints), LanternAction.Talk(LanternWitness.June),
                     })
            {
                director.Do(action);
                director.Dialogue.Skip();
            }

            var notebook = director.Notebook;
            Assert.IsFalse(director.Lantern.Stamped, "the stamp waits for the deductions");
            director.OpenNotebook();
            yield return Frames(2);
            Assert.IsNull(notebook.FinalCard, "no Case closed card before the child explains the case");
            Assert.IsNotNull(notebook.CurrentQuestion);
            Assert.IsFalse(notebook.CurrentQuestion.IsSolved(director.Lantern));
            notebook.Close();
            yield return Frames(2);

            Assert.IsNull(director.SolveQuestion(LanternNotebook.QuestionWay, new[] { LanternNotebook.OrangeScrap, LanternNotebook.SmallPrints }),
                "a wrong set records nothing");
            Assert.IsNotNull(director.SolveQuestion(LanternNotebook.QuestionWho,
                new[] { LanternNotebook.WindowGirl, LanternNotebook.StarLantern, LanternNotebook.SmallPrints }));
            Assert.IsNotNull(director.SolveQuestion(LanternNotebook.QuestionWay, new[] { LanternNotebook.ValeWatch, LanternNotebook.SmallPrints }));
            Assert.IsTrue(director.Lantern.Stamped);
            yield return Frames(3);
            // June's reveal lines, then the reveal and the ending cutscenes (skipped here).
            float until = Time.time + 30f;
            while ((director.Dialogue.IsOpen || director.RevealLinesWaiting ||
                    (director.Cutscenes != null && (director.Cutscenes.Playing || director.Cutscenes.RevealPending))) && Time.time < until)
            {
                if (director.Cutscenes != null && director.Cutscenes.Playing)
                {
                    director.Cutscenes.Player.SkipNow();
                }
                else if (director.Dialogue.IsOpen)
                {
                    director.Dialogue.Skip();
                }

                yield return Frames(2);
            }

            director.OpenNotebook();
            yield return Frames(2);
            Assert.IsNotNull(notebook.FinalCard, "the final card appears once the case is stamped");
            Assert.IsNotNull(notebook.AnswerLabels[0]);
            Assert.IsNotNull(notebook.AnswerLabels[1]);
            notebook.ReplayButton.onClick.Invoke();
            Assert.IsTrue(director.Notice.IsOpen, "Replay asks for confirmation");
            Assert.AreEqual(NoteKeys.ReplayConfirm, director.Notice.BodyKey);
            director.Notice.PrimaryButton.onClick.Invoke();
            yield return Frames(3);
            CollectionAssert.AreEqual(new[] { LanternFact.LanternGift }, director.Lantern.Facts, "the case starts again from the gift");
            Assert.IsFalse(notebook.IsOpen);
            Assert.AreEqual(0, director.Props.LitOnString, "the world is rebuilt for the fresh case");
        }
    }
}
