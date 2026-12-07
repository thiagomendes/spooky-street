using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Cutscenes;
using SpookyStreet.Core.Flow;
using SpookyStreet.Localization;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CsKeys = SpookyStreet.Core.Localization.LocalizationKeys.Cutscenes;
using LanternKeys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;
using N = SpookyStreet.Core.Case.LanternNotebook;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// S002.5b cutscenes in the running game (D28), on case 01 "Lantern" (docs/case01-lantern.md §9): a new game plays
    /// the opening and gives control on the arrival porch; skip works on touch, keyboard and gamepad; meeting June after
    /// both deductions plays the reveal once, built from the child's stickers, and the ending follows it; the notebook
    /// rewatches the opening and the reveal; Continue and a reload never replay a seen cutscene; pause freezes it. Fresh
    /// temporary save folder per test.
    /// </summary>
    public class CutscenePlayTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private Gamepad _gamepad;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            Localizer.ResetForTests();
            CaseDirector.UseTemporarySaveDirectory(playOpening: true);
            AmbientMotion.ReducedMotion = false;
        }

        public override void TearDown()
        {
            AmbientMotion.ReducedMotion = false;
            CaseCutscenes.AutoPlayOpening = false;
            base.TearDown();
        }

        private static GameBootstrap Game => GameBootstrap.Instance;

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static CaseCutscenes Cutscenes => Director.Cutscenes;

        private static CutscenePlayer Player => Cutscenes.Player;

        private static IEnumerator LoadGame()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            Assert.IsNotNull(GameBootstrap.Instance);
        }

        private static IEnumerator NewGame()
        {
            yield return LoadGame();
            Game.Ui.NewGameButton.onClick.Invoke();
            yield return Frames(3);
            Assert.AreEqual(GameState.Playing, Game.Flow.State);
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

        private static IEnumerator UntilEnded(float limit)
        {
            float until = Time.time + limit;
            while (Player.Active && Time.time < until)
            {
                yield return null;
            }

            Assert.IsFalse(Player.Active, "the cutscene ends by itself");
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button, queueEventOnly: true);
            yield return null;
            yield return null;
            Release(button, queueEventOnly: true);
            yield return null;
        }

        /// <summary>
        /// Where a world point lands through <paramref name="cam"/> on the 19.5:9 phone the shots are made for, whatever
        /// the test runner's screen is (0..1 across and up; z is the depth in front of the camera).
        /// </summary>
        private static Vector3 OnPhone(Camera cam, Vector3 world)
        {
            var clip = Matrix4x4.Perspective(cam.fieldOfView, 19.5f / 9f, cam.nearClipPlane, cam.farClipPlane) *
                       (cam.worldToCameraMatrix * new Vector4(world.x, world.y, world.z, 1f));
            return new Vector3(clip.x / clip.w * 0.5f + 0.5f, clip.y / clip.w * 0.5f + 0.5f, clip.w);
        }

        private static float HudAlpha => Game.Ui.Hud.GetComponent<CanvasGroup>().alpha;

        private static void AssertOnThePorchInControl()
        {
            var pip = Game.Pip.transform.position;
            Assert.IsTrue(CaseStage.OnArrivalPorch(pip.x, pip.z), "play starts on the arrival porch: " + pip);
            Assert.Less(Vector3.Distance(pip, new Vector3(0f, 0.62f, -13.4f)), 0.15f, "at the spawn");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(Game.Pip.transform.eulerAngles.y, 0f)), 1f, "facing the owl house");
            Assert.IsTrue(Game.Controls.GameplayEnabled, "control is back");
            Assert.IsFalse(Director.ModalOpen);
            Assert.AreEqual(1f, HudAlpha, "the HUD is back");
            Assert.AreEqual(Vector2.zero, Game.Controls.ScriptedMove, "nothing pushes the stick any more");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator ANewGamePlaysTheOpeningThenGivesControlOnThePorch()
        {
            yield return NewGame();
            Assert.IsTrue(Cutscenes.Playing, "the opening plays before control");
            Assert.AreEqual(C01Cutscenes.OpeningId, Player.LastId);
            Assert.IsFalse(Game.Controls.GameplayEnabled, "controls are off while it plays");
            Assert.AreEqual(0f, HudAlpha, "the HUD steps aside");
            CollectionAssert.Contains(Cutscenes.Progress.Seen, C01Cutscenes.OpeningId, "marked seen before it plays");
            Assert.IsNotNull(Cutscenes.Boxes, "moving boxes on the porch");

            // Pip steps out onto the porch through the motor (the real walk), then the porch composition.
            float startZ = float.NaN;
            float walked = Game.Pip.DistanceWalked;
            var lines = new HashSet<string>();
            while (Player.Active)
            {
                var playback = Player.Playback;
                if (playback != null && playback.Beat != null)
                {
                    if (playback.Beat.Id == "boxes" && float.IsNaN(startZ))
                    {
                        startZ = Game.Pip.transform.position.z;
                    }

                    if (Player.Line.gameObject.activeInHierarchy)
                    {
                        lines.Add(Player.Line.text);
                    }

                    Assert.IsFalse(Game.Controls.GameplayEnabled);
                    Assert.IsFalse(Director.Lantern.Has(LanternFact.LanternGift), "the star lantern appears after the opening, in play");
                }

                yield return null;
            }

            Assert.Less(startZ, -14.4f, "Pip starts at the back of the porch");
            Assert.Greater(Game.Pip.DistanceWalked - walked, 0.8f, "Pip walked onto the porch");
            Assert.GreaterOrEqual(lines.Count, 3, "the text line plays its captions");
            yield return Frames(3);
            AssertOnThePorchInControl();
            Assert.IsTrue(Director.Lantern.Has(LanternFact.LanternGift), "the star lantern glows on her hook once the opening ends");
            Assert.AreEqual(1, Director.Lantern.Count, "nothing else of the case happens in the opening");
            Assert.IsFalse(Player.LastSkipped);

            // The child can walk at once.
            float before = Game.Pip.DistanceWalked;
            Press(_keyboard.wKey);
            yield return Wait(1.2f);
            Release(_keyboard.wKey);
            yield return Frames(3);
            Assert.Greater(Game.Pip.DistanceWalked - before, 0.5f, "Pip walks off the porch in play");
            Assert.AreEqual(1, Player.PlayCount);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator SkipWorksOnTouchKeyboardAndGamepad()
        {
            // Touch: the skip disc skips at once.
            yield return NewGame();
            yield return Wait(1f);
            Player.Frame.SkipButton.onClick.Invoke();
            Assert.IsTrue(Player.LastSkipped);
            yield return Wait(CutscenePlayback.SkipExitBlend + 0.2f);
            Assert.IsFalse(Player.Active);
            AssertOnThePorchInControl();

            // Touch elsewhere asks first ("Press again to skip"), the second tap skips.
            yield return NewGame();
            yield return Wait(1f);
            Player.Frame.TapCatcher.onClick.Invoke();
            Assert.IsTrue(Player.Active, "one stray tap never skips");
            Assert.IsTrue(Player.Gate.Armed);
            yield return Frames(2);
            Assert.AreEqual(LocalizationKeysCutscenes.SkipAgain, Player.Frame.SkipCaption.GetComponent<LocalizedText>().Key);
            Player.Frame.TapCatcher.onClick.Invoke();
            Assert.IsTrue(Player.LastSkipped);
            yield return Wait(CutscenePlayback.SkipExitBlend + 0.2f);
            AssertOnThePorchInControl();

            // Keyboard: Space twice, in the middle of Pip's walk.
            yield return NewGame();
            while (Player.Playback.Beat == null || Player.Playback.Beat.Id != "boxes" || Player.Playback.BeatTime < 1f)
            {
                yield return null;
            }

            yield return Tap(_keyboard.spaceKey);
            Assert.IsTrue(Player.Active && Player.Gate.Armed);
            yield return Tap(_keyboard.spaceKey);
            Assert.IsTrue(Player.LastSkipped, "keyboard skips");
            yield return Wait(CutscenePlayback.SkipExitBlend + 0.2f);
            AssertOnThePorchInControl();

            // Gamepad: South twice, under reduced motion (a cut back, no blend).
            AmbientMotion.ReducedMotion = true;
            yield return NewGame();
            Assert.IsTrue(Player.ReducedMotion);
            Assert.AreEqual(1f, Player.Playback.Letterbox, "reduced motion: the bars are simply there");
            yield return Wait(2f);
            yield return Tap(_gamepad.buttonSouth);
            yield return Tap(_gamepad.buttonSouth);
            Assert.IsTrue(Player.LastSkipped, "gamepad skips");
            Assert.IsFalse(Player.Active, "reduced motion cuts straight back");
            yield return Frames(3);
            AssertOnThePorchInControl();
        }

        [UnityTest]
        [Timeout(60000)]
        public IEnumerator PauseFreezesTheCutscene()
        {
            yield return NewGame();
            yield return Wait(1.5f);
            Game.Flow.Pause();
            yield return null;
            float elapsed = Player.Playback.Elapsed;
            float until = Time.realtimeSinceStartup + 0.6f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Assert.AreEqual(elapsed, Player.Playback.Elapsed, "paused: it does not run");
            Player.Frame.SkipButton.onClick.Invoke();
            Assert.IsFalse(Player.LastSkipped, "a tap while paused belongs to the pause menu");
            Game.Flow.Resume();
            yield return Wait(0.5f);
            Assert.Greater(Player.Playback.Elapsed, elapsed, "it runs again");
            Assert.IsFalse(Game.Controls.GameplayEnabled, "resume keeps controls off while it plays");
            Player.SkipNow();
            yield return Wait(CutscenePlayback.SkipExitBlend + 0.2f);
            AssertOnThePorchInControl();
        }

        private static readonly string[] Who = { N.WindowGirl, N.StarLantern, N.SmallPrints };
        private static readonly string[] Way = { N.ValeWatch, N.SideGate };

        /// <summary>Plays the lantern case to its two deductions with every clue they need found; June is not met yet.</summary>
        private static IEnumerator PlayToBothDeductions()
        {
            var director = Director;
            float until = Time.time + 10f;
            while (!director.Lantern.Has(LanternFact.LanternGift) && Time.time < until)
            {
                yield return null;
            }

            Assert.IsTrue(director.Lantern.Has(LanternFact.LanternGift), "the star lantern is on her hook");

            foreach (var action in new[]
                     {
                         LanternAction.Of(LanternActionKind.LookAtLantern), LanternAction.Of(LanternActionKind.LookUp),
                         LanternAction.Talk(LanternWitness.Vale), LanternAction.Of(LanternActionKind.SitOnBench),
                         LanternAction.Of(LanternActionKind.LookAtGate), LanternAction.Of(LanternActionKind.LookAtPrints),
                     })
            {
                director.Do(action);
                director.Dialogue.Skip();
                yield return Frames(2);
                director.Bench.End();
            }

            Assert.IsNotNull(director.SolveQuestion(N.QuestionWho, Who));
            Assert.IsNotNull(director.SolveQuestion(N.QuestionWay, Way));
            yield return Frames(5);
            Assert.IsFalse(director.Lantern.Stamped, "the stamp waits for June");
            Assert.IsFalse(Cutscenes.Playing, "no reveal before the child has met June");
            Assert.IsFalse(Cutscenes.RevealPending);
        }

        /// <summary>Meets June (the stamp), lets her own reveal lines play on the card, then waits for the reveal cutscene.</summary>
        private static IEnumerator MeetJuneAndHearHer()
        {
            var director = Director;
            director.Do(LanternAction.Talk(LanternWitness.June));
            Assert.IsTrue(director.Lantern.Stamped, "meeting June after both deductions stamps the case");
            var heard = new List<string>();
            float until = Time.time + 20f;
            while (!Cutscenes.Playing && Time.time < until)
            {
                if (director.Dialogue.IsOpen)
                {
                    Assert.IsFalse(Cutscenes.Playing, "never over June's own lines");
                    heard.Add(director.Dialogue.CurrentLine.Key);
                    director.Dialogue.Skip();
                }

                yield return Frames(2);
            }

            CollectionAssert.IsSubsetOf(new[] { LanternKeys.JuneDark }, heard, "June's own reveal lines come first");
            Assert.IsTrue(Cutscenes.Playing, "then the reveal plays");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator MeetingJuneAfterBothDeductionsPlaysTheRevealOnceThenTheEnding()
        {
            CaseCutscenes.AutoPlayOpening = false;
            yield return NewGame();
            yield return PlayToBothDeductions();
            var director = Director;

            // Never ahead of the child: the reveal and the ending refuse to play before the stamp.
            Assert.IsFalse(Cutscenes.Play(C01Cutscenes.RevealId, false));
            Assert.IsFalse(Cutscenes.Play(LanternCutscenes.EndingId, false));
            Assert.IsFalse(Cutscenes.WatchAgain(C01Cutscenes.RevealId));

            var audio = new RecordingAudio();
            Cutscenes.Audio = audio;
            yield return MeetJuneAndHearHer();
            Assert.AreEqual(C01Cutscenes.RevealId, Player.LastId);
            Assert.IsFalse(Game.Controls.GameplayEnabled);
            Assert.AreEqual("duck:True", audio.Calls.FirstOrDefault(), "the street ducks under it");
            var expected = Way.Concat(Who).ToList();
            CollectionAssert.AreEqual(expected, Player.Current.Stickers, "staged from the child's own stickers, the way first");

            // The child's sticker shows on each sticker shot; June's way follows with its captions; Pip stays out of frame.
            var stickers = new HashSet<string>();
            var captions = new List<string>();
            bool pipHidden = false;
            bool paper = false;
            bool badgeOnCape = false;
            while (Player.Active && Player.LastId == C01Cutscenes.RevealId)
            {
                // June in the loft with her star paper (D26: only here), and the badge kept for Aunt Kit's ceremony.
                paper |= Cutscenes.Poses.StarPaper != null && Cutscenes.Poses.StarPaper.gameObject.activeInHierarchy;
                badgeOnCape |= director.Props.BadgeShown;
                if (Player.Sticker != null && Player.Playback?.Beat?.StickerId != null)
                {
                    stickers.Add(Player.Playback.Beat.StickerId);
                }

                string caption = Player.Playback?.CaptionKey;
                if (caption != null && !captions.Contains(caption))
                {
                    captions.Add(caption);
                }

                pipHidden |= Game.Pip.GetComponentsInChildren<Renderer>().All(r => !r.enabled);
                yield return null;
            }

            CollectionAssert.AreEquivalent(expected, stickers);
            CollectionAssert.AreEqual(new[] { LanternKeys.RevealTable, LanternKeys.RevealGardenGate, LanternKeys.RevealStones, LanternKeys.RevealHook },
                captions, "June's way: the table, the garden gate, the stones, the hook");
            Assert.IsTrue(pipHidden, "Pip stays out of the reveal's frames");
            Assert.IsTrue(paper, "June holds her star paper in the loft");
            Assert.IsFalse(badgeOnCape, "the badge waits for Aunt Kit's press, not on the cape in the reveal");
            Assert.IsNull(Cutscenes.Poses.StarPaper, "the star paper is gone after the reveal");
            Assert.IsNull(Cutscenes.Poses.Stool, "and June's stool");

            // The ending follows at once (the bars stay down), marked seen, and play starts behind Pip on her porch.
            Assert.IsTrue(Player.Active, "the ending follows the reveal");
            Assert.AreEqual(LanternCutscenes.EndingId, Player.LastId);
            Assert.IsFalse(Player.Rewatching);
            Assert.AreEqual(1f, Player.Playback.Letterbox, "no slide out and in between the two");
            CollectionAssert.Contains(Cutscenes.Progress.Seen, LanternCutscenes.EndingId);
            captions.Clear();
            while (Player.Active)
            {
                string caption = Player.Playback?.CaptionKey;
                if (caption != null && !captions.Contains(caption))
                {
                    captions.Add(caption);
                }

                yield return null;
            }

            CollectionAssert.AreEqual(new[]
            {
                LanternKeys.EndingFold, LanternKeys.EndingWindow, LanternKeys.EndingBooth, LanternKeys.EndingBadge, LanternKeys.EndingString,
                LanternKeys.EndingDrawing,
            }, captions, "the bat lantern, the round window, the booth, the badge, the string, the old drawing");
            Assert.IsFalse(Player.LastSkipped);
            Assert.AreEqual("duck:False", audio.Calls.LastOrDefault(), "the street comes back after it");
            yield return Frames(3);
            AssertOnThePorchInControl();
            Assert.IsTrue(Game.Pip.GetComponentsInChildren<Renderer>().Any(r => r.enabled), "Pip is back");

            // Once: nothing plays them again by itself.
            yield return Wait(2f);
            Assert.AreEqual(2, Player.PlayCount);
            CollectionAssert.Contains(Cutscenes.Progress.Seen, C01Cutscenes.RevealId);
            Assert.IsTrue(Cutscenes.StampedThisSession);
            Assert.IsFalse(Cutscenes.RevealPending);

            // Reload and Continue: "the street remembers" plays once, on the first load after the stamp.
            CaseCutscenes.AutoPlayOpening = true;
            yield return LoadGame();
            Assert.IsTrue(Director.Lantern.Stamped);
            Game.Ui.ContinueButton.onClick.Invoke();
            yield return Frames(10);
            Assert.AreEqual(GameState.Playing, Game.Flow.State);
            Assert.IsTrue(Cutscenes.Playing, "the first load after the stamp: the street remembers");
            Assert.AreEqual(LanternCutscenes.StreetRemembersId, Player.LastId);
            CollectionAssert.Contains(Cutscenes.Progress.Seen, LanternCutscenes.StreetRemembersId, "marked seen as it starts");
            captions.Clear();
            bool porchGroup = false;
            bool beaLantern = false;
            while (Player.Active)
            {
                string caption = Player.Playback?.CaptionKey;
                if (caption != null && !captions.Contains(caption))
                {
                    captions.Add(caption);
                }

                porchGroup |= Cutscenes.Poses.PorchChildren > 0;
                beaLantern |= Cutscenes.Poses.BeaLantern != null;
                yield return null;
            }

            CollectionAssert.AreEqual(new[]
            {
                CsKeys.StreetLane, LanternKeys.StreetBell, LanternKeys.StreetJuneWindow, CsKeys.StreetHour, LanternKeys.StreetBeaLantern,
            }, captions, "the lane, the bell at Pip's door, June's window, the hour, Bea's lantern");
            Assert.IsTrue(porchGroup, "children ring Pip's bell");
            Assert.IsTrue(beaLantern, "Bea holds up her new lantern");
            Assert.AreEqual(0, Cutscenes.Poses.PorchChildren, "the porch group goes when it ends");
            Assert.IsNull(Cutscenes.Poses.BeaLantern);
            Assert.IsTrue(Director.Props.JuneWindowBat.activeSelf, "the bat lantern stays in June's window");
            yield return Frames(3);
            AssertOnThePorchInControl();

            // And never again by itself: the next Continue plays nothing, and the seen set and the stamp are kept.
            yield return LoadGame();
            Game.Ui.ContinueButton.onClick.Invoke();
            yield return Frames(10);
            Assert.AreEqual(GameState.Playing, Game.Flow.State);
            Assert.IsFalse(Cutscenes.Playing, "Continue never replays a seen cutscene");
            Assert.AreEqual(0, Player.PlayCount);
            CollectionAssert.IsSupersetOf(Cutscenes.Progress.Seen,
                new[] { C01Cutscenes.RevealId, LanternCutscenes.EndingId, LanternCutscenes.StreetRemembersId }, "still seen after the reload");
            Assert.IsTrue(Game.Controls.GameplayEnabled);
            Assert.IsTrue(Director.Props.BadgeShown, "Pip wears her badge");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheLanternCutscenesSkipOnEveryScheme()
        {
            CaseCutscenes.AutoPlayOpening = false;
            yield return NewGame();
            yield return PlayToBothDeductions();
            yield return MeetJuneAndHearHer();
            Assert.AreEqual(C01Cutscenes.RevealId, Player.LastId);

            // Skipping the reveal (the disc) still ends the night on the ending; two taps skip the ending.
            yield return Wait(1f);
            Player.Frame.SkipButton.onClick.Invoke();
            yield return Wait(CutscenePlayback.SkipExitBlend + 0.2f);
            Assert.IsTrue(Player.Active);
            Assert.AreEqual(LanternCutscenes.EndingId, Player.LastId, "the ending follows a skipped reveal too");
            yield return Wait(1f);
            Player.Frame.TapCatcher.onClick.Invoke();
            Assert.IsTrue(Player.Active && Player.Gate.Armed, "one stray tap never skips");
            Player.Frame.TapCatcher.onClick.Invoke();
            Assert.IsTrue(Player.LastSkipped);
            yield return Wait(CutscenePlayback.SkipExitBlend + 0.2f);
            Assert.IsFalse(Player.Active);
            AssertOnThePorchInControl();

            // Keyboard Space twice skips a rewatch of the reveal.
            Director.OpenNotebook();
            yield return Frames(3);
            Assert.IsTrue(Cutscenes.WatchAgain(C01Cutscenes.RevealId));
            yield return Frames(2);
            yield return Wait(1f);
            yield return Tap(_keyboard.spaceKey);
            yield return Tap(_keyboard.spaceKey);
            Assert.IsTrue(Player.LastSkipped, "keyboard skips");
            yield return Wait(CutscenePlayback.SkipExitBlend + 0.3f);
            Assert.IsFalse(Player.Active, "a rewatch never chains");
            Assert.IsTrue(Director.Notebook.IsOpen, "back to the notebook");

            // Gamepad South twice under reduced motion (a cut straight back).
            AmbientMotion.ReducedMotion = true;
            Assert.IsTrue(Cutscenes.WatchAgain(C01Cutscenes.RevealId));
            yield return Frames(2);
            Assert.IsTrue(Player.ReducedMotion);
            yield return Wait(1f);
            yield return Tap(_gamepad.buttonSouth);
            yield return Tap(_gamepad.buttonSouth);
            Assert.IsTrue(Player.LastSkipped, "gamepad skips");
            Assert.IsFalse(Player.Active, "reduced motion cuts straight back");
            yield return Frames(3);
            Assert.IsTrue(Director.Notebook.IsOpen, "back to the notebook");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheNotebookRewatchesTheOpeningAndTheReveal()
        {
            CaseCutscenes.AutoPlayOpening = false;
            yield return NewGame();
            yield return PlayToBothDeductions();
            var director = Director;
            var notebook = director.Notebook;
            var rewatch = Cutscenes.Rewatch;

            // Before the stamp: the opening is offered from any page, the reveal is not.
            director.OpenNotebook();
            yield return Frames(3);
            Assert.IsTrue(notebook.IsOpen);
            Assert.IsTrue(rewatch.OpeningButton.gameObject.activeInHierarchy, "the opening is rewatchable");
            Assert.IsNull(rewatch.RevealButton, "no reveal before the case is stamped");
            var pipBefore = Game.Pip.transform.position;
            rewatch.OpeningButton.onClick.Invoke();
            yield return Frames(2);
            Assert.IsTrue(Cutscenes.Playing);
            Assert.IsTrue(Player.Rewatching);
            Assert.IsFalse(notebook.IsOpen, "the notebook steps aside");
            yield return Wait(2f);
            Player.SkipNow();
            yield return Wait(CutscenePlayback.SkipExitBlend + 0.3f);
            Assert.IsFalse(Cutscenes.Playing);
            Assert.IsTrue(notebook.IsOpen, "back to the notebook");
            Assert.Less(Vector3.Distance(pipBefore, Game.Pip.transform.position), 0.05f, "a rewatch never moves Pip");
            notebook.Close();
            yield return Frames(2);

            // Meet June, let the reveal start and skip it and the ending, then rewatch it from the case page.
            yield return MeetJuneAndHearHer();
            yield return Wait(1f);
            Player.SkipNow();
            yield return Wait(CutscenePlayback.SkipExitBlend + 0.3f);
            Assert.AreEqual(LanternCutscenes.EndingId, Player.LastId, "the ending follows");
            Player.SkipNow();
            yield return Wait(CutscenePlayback.SkipExitBlend + 0.3f);
            Assert.IsFalse(Cutscenes.Playing);
            int plays = Player.PlayCount;
            director.OpenNotebook();
            yield return Frames(3);
            Assert.IsNotNull(notebook.FinalCard, "the case page");
            Assert.IsNotNull(rewatch.RevealButton, "the case page offers the reveal");
            Assert.IsNotNull(rewatch.EndingButton, "and the ending (the badge)");
            Assert.IsNull(rewatch.StreetButton, "the street scene only once it has played by itself");
            rewatch.RevealButton.onClick.Invoke();
            yield return Frames(2);
            Assert.IsTrue(Cutscenes.Playing && Player.Rewatching);
            Assert.AreEqual(C01Cutscenes.RevealId, Player.LastId);
            Assert.AreEqual(plays + 1, Player.PlayCount);
            yield return UntilEnded(45f);
            yield return Frames(3);
            Assert.IsTrue(notebook.IsOpen, "back to the case page after watching it through (a rewatch never chains)");
            Assert.AreEqual(plays + 1, Player.PlayCount);

            // Keyboard and gamepad rewatch too: on the case page V plays the reveal, the next press (North) the ending.
            pipBefore = Game.Pip.transform.position;
            for (int i = 0; i < 2; i++)
            {
                notebook.ShowPage(notebook.PageCount - 1);
                yield return Frames(2);
                yield return Tap(i % 2 == 0 ? _keyboard.vKey : _gamepad.buttonNorth);
                yield return Frames(2);
                Assert.IsTrue(Cutscenes.Playing, i % 2 == 0 ? "V rewatches" : "gamepad North rewatches");
                Assert.AreEqual(i % 2 == 0 ? C01Cutscenes.RevealId : LanternCutscenes.EndingId, Player.LastId);
                Player.SkipNow();
                yield return Wait(CutscenePlayback.SkipExitBlend + 0.3f);
                Assert.IsTrue(notebook.IsOpen);
                Assert.IsTrue(director.Props.BadgeShown, "the badge stays on her cape after a rewatch");
                Assert.Less(Vector3.Distance(pipBefore, Game.Pip.transform.position), 0.05f, "a rewatch never moves Pip");
            }

            notebook.Close();
            yield return Frames(3);
            Assert.IsTrue(Game.Controls.GameplayEnabled);
        }
    }

    /// <summary>Records what the cutscenes ask of the audio hook.</summary>
    internal sealed class RecordingAudio : ICutsceneAudio
    {
        public List<string> Calls { get; } = new List<string>();

        public void PlayCue(string cueId) => Calls.Add("play:" + cueId);

        public void Babble(CastActor speaker, BabbleEmotion emotion) => Calls.Add("babble:" + speaker + "." + emotion);

        public void Stop(string cueId) => Calls.Add("stop:" + cueId);

        public void Duck(bool ducked) => Calls.Add("duck:" + ducked);
    }

    /// <summary>The cutscene keys used by these tests (kept local so the test reads plainly).</summary>
    internal static class LocalizationKeysCutscenes
    {
        public const string SkipAgain = SpookyStreet.Core.Localization.LocalizationKeys.Cutscenes.SkipAgain;
    }
}
