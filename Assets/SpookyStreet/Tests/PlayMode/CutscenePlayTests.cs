using System.Collections;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Cutscenes;
using SpookyStreet.Core.Flow;
using SpookyStreet.Core.Save;
using SpookyStreet.Localization;
using SpookyStreet.Save;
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

            // Pip steps out onto the porch through the motor (the real walk), then the porch composition. Her hook is dark
            // until the lantern beat (no lantern, no glow); a group walks past; she carries a box in and goes indoors; the
            // star lantern is lit on the hook when she comes back out, and stays lit through to play.
            float startZ = float.NaN;
            float walked = Game.Pip.DistanceWalked;
            var lines = new HashSet<string>();
            var keys = new List<string>();
            bool sawLantern = false;
            int walkers = 0;
            bool box = false;
            bool pipIndoors = false;
            var props = Director.Props;
            while (Player.Active)
            {
                var playback = Player.Playback;
                if (playback != null && playback.Beat != null)
                {
                    if (playback.Beat.Id == "boxes" && float.IsNaN(startZ))
                    {
                        startZ = Game.Pip.transform.position.z;
                    }

                    sawLantern |= playback.Beat.Id == "lantern";
                    if (playback.Playing && !sawLantern)
                    {
                        Assert.IsFalse(props.StarLanternShown, playback.Beat.Id + ": the hook is empty before the lantern beat");
                        Assert.IsFalse(props.StarLightOn, playback.Beat.Id + ": and dark");
                    }
                    else if (sawLantern)
                    {
                        Assert.IsTrue(props.StarLanternShown, playback.Beat.Id + ": the star lantern is up from its beat on");
                        Assert.IsTrue(props.StarLightOn, playback.Beat.Id + ": and lit");
                    }

                    if (playback.Beat.Id == "walk_past")
                    {
                        walkers = Mathf.Max(walkers, Cutscenes.Poses.WalkingChildren);
                    }
                    else if (playback.Playing && playback.Beat.Id != "boxes")
                    {
                        Assert.AreEqual(0, Cutscenes.Poses.WalkingChildren, playback.Beat.Id + ": the group has walked on");
                    }

                    if (playback.Beat.Id == "carry_in")
                    {
                        box |= Cutscenes.Poses.CarriedBox != null && Cutscenes.Poses.CarriedBox.gameObject.activeInHierarchy;
                        if (playback.BeatTime > C01Cutscenes.CarryInHideAt + 0.05f)
                        {
                            pipIndoors |= Game.Pip.GetComponentsInChildren<Renderer>().All(r => !r.enabled);
                        }
                    }

                    if (playback.CaptionKey != null && !keys.Contains(playback.CaptionKey))
                    {
                        keys.Add(playback.CaptionKey);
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
            CollectionAssert.AreEqual(C01Cutscenes.Opening.CaptionKeys, keys, "every caption, the walk-past to the question");
            Assert.Contains(Localizer.Get(LanternKeys.QuestionWho), lines.ToList(), "then the question: who hung the lantern?");
            Assert.AreEqual(3, walkers, "a group walks past the dark porch");
            Assert.IsTrue(box, "Pip carries a box");
            Assert.IsTrue(pipIndoors, "and goes indoors with it");
            Assert.IsNull(Cutscenes.Poses.CarriedBox, "the box went in with her");
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(props.StarLanternShown && props.StarLightOn, "the star lantern never blinks off at the hand-over");
                yield return null;
            }

            AssertOnThePorchInControl();
            Assert.IsTrue(Director.Lantern.Has(LanternFact.LanternGift), "the star lantern glows on her hook once the opening ends");
            Assert.IsTrue(props.StarLanternShown && props.StarLightOn);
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
            Assert.IsTrue(Director.Lantern.Has(LanternFact.LanternGift), "skipped before its beat, the star lantern is up in play");
            Assert.IsTrue(Director.Props.StarLanternShown && Director.Props.StarLightOn);
            Assert.AreEqual(0, Cutscenes.Poses.WalkingChildren);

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
        [Timeout(120000)]
        public IEnumerator ASkipAfterTheLanternAppearsKeepsItLitAndARewatchDarkensThePorchUntilItsBeat()
        {
            yield return NewGame();
            var props = Director.Props;
            while (Player.Active && (Player.Playback.Beat == null || Player.Playback.Beat.Id != "bell"))
            {
                yield return null;
            }

            Assert.IsTrue(props.StarLanternShown && props.StarLightOn, "the lantern beat has hung it");
            Player.SkipNow();
            while (Player.Active || !Director.Lantern.Has(LanternFact.LanternGift))
            {
                Assert.IsTrue(props.StarLanternShown && props.StarLightOn, "never off between the skip and play");
                yield return null;
            }

            yield return Frames(2);
            AssertOnThePorchInControl();
            Assert.IsTrue(props.StarLanternShown && props.StarLightOn);
            Assert.AreEqual(0, Cutscenes.Poses.PorchChildren, "the bell's group has gone");

            // The rewatch: the porch as on her first evening until the lantern beat, then the lantern again; afterwards the
            // facts as they were, and Pip where the child left her.
            Game.Pip.Teleport(new Vector3(1.2f, 0.65f, -12.6f));
            yield return Frames(2);
            var before = Game.Pip.transform.position;
            Assert.IsTrue(Cutscenes.WatchAgain(C01Cutscenes.OpeningId));
            bool dark = false;
            bool lit = false;
            while (Player.Active)
            {
                var beat = Player.Playback.Beat;
                if (beat != null && Player.Playback.Playing)
                {
                    if (beat.Id == "boxes" || (beat.Id == "town" && Player.Playback.BeatTime > 0.2f))
                    {
                        dark |= !props.StarLanternShown && !props.StarLightOn;
                        Assert.IsFalse(props.StarLanternShown, beat.Id + ": a rewatch shows the dark porch too");
                    }
                    else if (beat.Id == "bell")
                    {
                        lit |= props.StarLanternShown && props.StarLightOn;
                    }
                }

                yield return null;
            }

            Assert.IsTrue(dark && lit, "dark, then lit, in the rewatch");
            yield return Frames(3);
            Assert.IsTrue(props.StarLanternShown && props.StarLightOn, "after the rewatch the lantern is on its hook again");
            Assert.IsTrue(Director.Lantern.Has(LanternFact.LanternGift));
            Assert.Less(Vector3.Distance(before, Game.Pip.transform.position), 0.2f, "a rewatch never moves Pip");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator ContinueOnTheNewMysteryCardPlaysTheOpeningOnTheFirstEvening()
        {
            // A player from the retired knocks case: the card waits, and that save's cutscenes had seen the opening.
            string directory = CaseDirector.UseTemporarySaveDirectory(playOpening: true);
            File.WriteAllText(KnocksCaseRetirement.RetiredPath(directory), "{}");
            new CutsceneProgressStore(new DiskSaveFileSystem(), directory).MarkSeen(C01Cutscenes.OpeningId, CaseState.Empty);
            yield return LoadGame();
            Assert.IsTrue(Director.NewMysteryWaiting, "the new mystery card");
            Assert.IsFalse(Director.Props.StarLanternShown, "the hook is empty on the title");
            Game.Ui.ContinueButton.onClick.Invoke();
            yield return Frames(3);
            Assert.AreEqual(GameState.Playing, Game.Flow.State);
            Assert.IsTrue(Cutscenes.Playing, "Continue on the card starts the lantern case with its opening");
            Assert.AreEqual(C01Cutscenes.OpeningId, Player.LastId);
            Assert.IsFalse(Director.Lantern.Has(LanternFact.LanternGift), "the lantern is not hung yet");
            Assert.IsFalse(Director.Props.StarLanternShown || Director.Props.StarLightOn);

            // A quit in the middle of it, before the lantern is hung: the next title offers no Continue into a half-told
            // opening (nothing of the case has happened), and New game plays the opening again from the dark porch.
            yield return Wait(1f);
            yield return LoadGame();
            Assert.IsFalse(Director.NewMysteryWaiting, "the card went once the lantern case was started");
            Assert.IsFalse(Game.Ui.ContinueButton.gameObject.activeSelf, "nothing to continue yet");
            Assert.IsFalse(Director.Props.StarLanternShown || Director.Props.StarLightOn, "no lantern on the title of a save without it");
            Game.Ui.NewGameButton.onClick.Invoke();
            yield return Frames(3);
            Assert.IsTrue(Cutscenes.Playing, "New game plays the opening");
            Assert.AreEqual(C01Cutscenes.OpeningId, Player.LastId);
            Assert.IsFalse(Director.Props.StarLanternShown || Director.Props.StarLightOn);
            Player.SkipNow();
            yield return Wait(CutscenePlayback.SkipExitBlend + 0.3f);
            AssertOnThePorchInControl();
            Assert.IsTrue(Director.Lantern.Has(LanternFact.LanternGift), "the lantern is hung as play starts");
            Assert.IsTrue(Director.Props.StarLanternShown && Director.Props.StarLightOn);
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
            bool drawingInItsBeat = false;
            bool drawingElsewhere = false;
            while (Player.Active)
            {
                string caption = Player.Playback?.CaptionKey;
                if (caption != null && !captions.Contains(caption))
                {
                    captions.Add(caption);
                }

                bool drawing = Cutscenes.Poses.OldDrawing != null && Cutscenes.Poses.OldDrawing.gameObject.activeInHierarchy;
                if (Player.Playback?.Beat?.Id == "june_drawing" && Player.Playback.Playing)
                {
                    drawingInItsBeat |= drawing;
                }
                else if (Player.Playback != null && Player.Playback.Playing)
                {
                    drawingElsewhere |= drawing;
                }

                yield return null;
            }

            CollectionAssert.AreEqual(new[]
            {
                LanternKeys.EndingFold, LanternKeys.EndingWindow, LanternKeys.JuneThanks, LanternKeys.EndingBooth, LanternKeys.EndingBadge,
                LanternKeys.EndingString, LanternKeys.JuneSeed, LanternKeys.EndingDrawing,
            }, captions, "the bat lantern, the round window and June's thanks, the booth, the badge, the string, June's old drawing and her question");
            Assert.IsTrue(drawingInItsBeat, "June holds her old drawing in the loft as she asks");
            Assert.IsFalse(drawingElsewhere, "the drawing is there only in its beat");
            Assert.IsNull(Cutscenes.Poses.OldDrawing, "and gone after the ending");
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
