using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Cutscenes;
using SpookyStreet.Core.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using N = SpookyStreet.Core.Case.LanternNotebook;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// S002.5b cutscene frames (D28) on case 01 "Lantern" (docs/case01-lantern.md §9): the opening (52 the street at dusk,
    /// 53 the moving boxes as Pip steps out, 54 the owl house's round window), the reveal staged from the child's stickers
    /// (55 a sticker shot with Mr. Vale's sticker, 56 the stepping stones, 57 the star lantern on the hook, 137 June in the
    /// loft with her star paper) and the ending (74 Aunt Kit showing the badge, 71 the badge on Pip's porch); on the next
    /// load "the street remembers" (135..135e) and the case page with its discs (136). Every other beat, and other
    /// stickers' shots through a second reveal built from other stickers, is captured small ("r_*") for review only.
    /// </summary>
    [Category("Visual")]
    public class CutsceneCaptureTests : InputTestFixture
    {
        private const int Width = 1278;
        private const int Height = 590;
        private const int ReviewWidth = 640;
        private const int ReviewHeight = 296;
        private const float MaxMagenta = 0.005f;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            CaseDirector.UseTemporarySaveDirectory(playOpening: true);
            SpookyStreet.Controls.ControlSchemeTracker.Override = null;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("No graphics device (-nographics); visual captures need rendering.");
            }
        }

        public override void TearDown()
        {
            CaseCutscenes.AutoPlayOpening = false;
            base.TearDown();
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static CutscenePlayer Player => Director.Cutscenes.Player;

        private static IEnumerator Shot(string name, int width = Width, int height = Height)
        {
            var game = GameBootstrap.Instance;
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, game.Director.UiCanvas, name, width, height);
            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return null;
            }
        }

        /// <summary>Waits for <paramref name="beatId"/> at <paramref name="time"/> s, freezes the cutscene and captures it.</summary>
        private static IEnumerator At(string beatId, float time, string name, bool review = false)
        {
            float until = Time.time + 60f;
            while (Player.Active && Time.time < until)
            {
                var playback = Player.Playback;
                var beat = playback.Beat;
                if (beat != null && beat.Id == beatId && (playback.BeatTime >= time || playback.Waiting))
                {
                    break;
                }

                int index = -1;
                for (int i = 0; i < playback.Cutscene.Beats.Count; i++)
                {
                    if (playback.Cutscene.Beats[i].Id == beatId)
                    {
                        index = i;
                    }
                }

                Assert.GreaterOrEqual(index, 0, beatId + " is in " + playback.Cutscene.Id);
                if (!playback.Playing || playback.BeatIndex > index)
                {
                    Assert.Fail(name + ": passed " + beatId);
                }

                yield return null;
            }

            Assert.IsTrue(Player.Active, name + ": the cutscene is playing");
            Player.Hold = true;
            var move = GameBootstrap.Instance.Controls.ScriptedMove;
            GameBootstrap.Instance.Controls.ScriptedMove = Vector2.zero;
            Debug.Log($"[CutsceneCapture] {name}: {Player.Playback.Beat?.Id} at {Player.Playback.BeatTime:F2}s, camera " +
                      $"{Player.Playback.Camera}, sticker {(Player.Sticker != null)}, line '{Player.Line.text}'");
            yield return review ? Shot(name, ReviewWidth, ReviewHeight) : Shot(name);
            GameBootstrap.Instance.Controls.ScriptedMove = move;
            Player.Hold = false;
        }

        private static readonly string[] Who = { N.WindowGirl, N.StarLantern, N.SmallPrints };
        private static readonly string[] Way = { N.ValeWatch, N.SideGate };

        /// <summary>Finds the clues, makes both deductions, meets June (the stamp) and lets her lines play: the reveal starts.</summary>
        private static IEnumerator PlayToTheStamp()
        {
            var director = Director;
            float until = Time.time + 10f;
            while (!director.Lantern.Has(LanternFact.LanternGift) && Time.time < until)
            {
                yield return null;
            }

            foreach (var action in new[]
                     {
                         LanternAction.Of(LanternActionKind.LookAtLantern), LanternAction.Of(LanternActionKind.LookUp),
                         LanternAction.Talk(LanternWitness.Vale), LanternAction.Of(LanternActionKind.SitOnBench),
                         LanternAction.Of(LanternActionKind.LookAtGate), LanternAction.Of(LanternActionKind.LookAtPrints),
                     })
            {
                director.Do(action);
                director.Dialogue.Skip();
                yield return null;
                yield return null;
                director.Bench.End();
            }

            Assert.IsNotNull(director.SolveQuestion(N.QuestionWho, Who));
            Assert.IsNotNull(director.SolveQuestion(N.QuestionWay, Way));
            director.Do(LanternAction.Talk(LanternWitness.June));
            Assert.IsTrue(director.Lantern.Stamped, "meeting June after both deductions stamps the case");
            until = Time.time + 20f;
            while (!Director.Cutscenes.Playing && Time.time < until)
            {
                if (director.Dialogue.IsOpen)
                {
                    director.Dialogue.Skip();
                }

                yield return null;
            }

            Director.Captions.Clear();
            Assert.IsTrue(Director.Cutscenes.Playing, "the reveal plays after June's own lines");
        }

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator CapturesTheOpeningAndTheReveal()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            GameBootstrap.Instance.Ui.NewGameButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(Director.Cutscenes.Playing, "the opening plays");

            // The opening.
            // The opening (docs/case01-lantern.md §9): the dark porch, a group walking past it, Pip carrying a box in under the
            // empty hook, the star lantern lit on the hook when she comes back out, the bell, and the question.
            yield return At("town", 2.8f, "52_opening_town");
            yield return At("boxes", 1.3f, "53_opening_boxes");
            yield return At("walk_past", 1.0f, "150_opening_walk_past");
            yield return At("walk_past", 2.35f, "150b_opening_walk_past_glance");
            yield return At("walk_past", 4.1f, "150c_opening_walk_past_on");
            yield return At("window", 2.6f, "54_opening_window");
            yield return At("wave", 1.6f, "r_opening_wave", review: true);
            yield return At("carry_in", 0.8f, "151_opening_carry_in");
            yield return At("carry_in", 2.5f, "151b_opening_carry_in_door");
            yield return At("carry_in", 3.45f, "151c_opening_hook_empty");
            yield return At("lantern", 0.9f, "152_opening_lantern");
            yield return At("lantern", 2.5f, "152b_opening_lantern_pip_out");
            yield return At("bell", 1.3f, "153_opening_bell");
            yield return At("porch", 1.4f, "154_opening_question");
            yield return At("porch", 2.8f, "r_opening_porch", review: true);
            while (Player.Active)
            {
                yield return null;
            }

            yield return Wait(0.5f);
            yield return Shot("r_opening_control", ReviewWidth, ReviewHeight);

            // The reveal, from the child's stickers (the way: Mr. Vale's watch, the side gate; the who: the girl at the window,
            // the star lantern, the small prints), then June's way.
            yield return PlayToTheStamp();
            Assert.AreEqual(C01Cutscenes.RevealId, Player.LastId);
            var reveal = Player.Current;
            foreach (var beat in reveal.Beats)
            {
                string id = beat.Id;
                if (id == "sticker." + N.ValeWatch)
                {
                    yield return At(id, 1.1f, "55_reveal_sticker_vale");
                }
                else if (id == "stones")
                {
                    yield return At(id, 2.0f, "56_reveal_stones");
                }
                else if (id == "hook")
                {
                    yield return At(id, 2.0f, "57_reveal_hook");
                }
                else if (id == "loft")
                {
                    // 137: June on her stool in the loft, her star paper on her knees; 137b she looks up from it.
                    yield return At(id, LanternCutscenes.LoftLookUpAt - 0.4f, "137_reveal_loft_paper");
                    yield return At(id, LanternCutscenes.LoftLookUpAt + 1.1f, "137b_reveal_loft_look_up");
                }
                else
                {
                    yield return At(id, beat.Duration * 0.6f, "r_reveal_" + id.Replace("c01.sticker.", "").Replace('.', '_'), review: true);
                }
            }

            // The ending follows the reveal (71 the badge on Pip's cape, on her porch).
            float endingBy = Time.time + 10f;
            while (Player.LastId != LanternCutscenes.EndingId && Time.time < endingBy)
            {
                yield return null;
            }

            Assert.AreEqual(LanternCutscenes.EndingId, Player.LastId, "the ending follows the reveal");
            float fold = Case01PoseArt.FoldLantern.Seconds;
            float hang = Case01PoseArt.HangLantern.Seconds;
            float pin = Case01PoseArt.PinBadge.Seconds;
            foreach (var beat in LanternCutscenes.Ending.Beats)
            {
                if (beat.Id == "fold")
                {
                    // 72: Pip folding at the lantern table (her pail on it); 72b the bat lantern held up, done
                    yield return At("fold", 1.6f, "72_ending_fold");
                    yield return At("fold", (Case01PoseArt.FoldShow + Case01PoseArt.FoldSetDown) * 0.5f * fold, "72b_ending_fold_bat");
                }
                else if (beat.Id == "window")
                {
                    // 73: June at her window lifting the bat lantern to the hook; 73b hung, her hands away
                    yield return At("window", (Case01PoseArt.HangShow + Case01PoseArt.HangRelease) * 0.5f * hang, "73_ending_june_hang");
                    yield return At("window", Case01PoseArt.HangRelease * hang + 0.8f, "73b_ending_june_hung");
                }
                else if (beat.Id == "thanks")
                {
                    // 155: June at her window with the bat lantern hung: "For me? A bat! I love it."
                    yield return At("thanks", 1.4f, "155_ending_june_thanks");
                }
                else if (beat.Id == "june_drawing")
                {
                    // 156: June on her stool in the loft, her old drawing lifted to show it; 156b she looks up as she asks
                    float lifted = (Case01PoseArt.StarPaperLiftFrom + Case01PoseArt.StarPaperLiftTo) * 0.5f * Case01PoseArt.StarPaper.Seconds;
                    yield return At("june_drawing", lifted + 0.4f, "156_ending_june_drawing");
                    yield return At("june_drawing", LanternCutscenes.DrawingLookUpAt + 1.2f, "156b_ending_june_asks");
                }
                else if (beat.Id == "badge_show")
                {
                    // 74: Aunt Kit kneeling behind Pip, the badge held up high (from her right, before the press); 74c lowering it
                    yield return At("badge_show", Case01PoseArt.PinShow * pin + 0.05f, "74_ending_kit_badge");
                    yield return At("badge_show", (Case01PoseArt.PinShow + Case01PoseArt.PinAt) * 0.5f * pin + 0.05f, "74c_ending_kit_badge_low");
                }
                else if (beat.Id == "badge")
                {
                    // 74b the press (from behind Pip); 71 the badge on Pip's cape
                    float from = LanternCutscenes.BadgeShowSeconds - 0.05f;
                    yield return At("badge", Case01PoseArt.PinPat1 * pin - from, "74b_ending_kit_pin");
                    yield return At("badge", beat.Duration - 0.2f, "71_ending_badge");
                }
                else
                {
                    yield return At(beat.Id, beat.Duration * 0.6f, "r_ending_" + beat.Id, review: true);
                }
            }

            while (Player.Active)
            {
                yield return null;
            }

            yield return Wait(0.5f);
            yield return Shot("r_ending_control", ReviewWidth, ReviewHeight);

            // Other stickers' shots, through a reveal built from a different set (review only).
            var alternative = LanternAnswers.Empty
                .With(N.QuestionWay, new[] { N.BenchView, N.SmallPrints })
                .With(N.QuestionWho, new[] { N.NanaHat, N.StarScraps, N.DarkPorch });
            var other = LanternCutscenes.Reveal(alternative);
            Player.Play(other, false, true, false);
            foreach (string sticker in new[] { N.BenchView, N.NanaHat, N.StarScraps, N.DarkPorch })
            {
                yield return At("sticker." + sticker, 1.0f, "r_reveal_alt_" + sticker.Replace("c01.sticker.", ""), review: true);
            }

            Player.SkipNow();
            yield return Wait(0.6f);
            Assert.IsFalse(Player.Active);

            // The next load: "the street remembers" plays once (135 the lane, 135b children ring Pip's bell, 135c the bat
            // lantern in June's window, 135d the hour with Mr. Vale, 135e Bea and her new lantern).
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            GameBootstrap.Instance.Ui.ContinueButton.onClick.Invoke();
            yield return Wait(0.3f);
            Assert.IsTrue(Director.Cutscenes.Playing, "the first load after the stamp: the street remembers");
            Assert.AreEqual(LanternCutscenes.StreetRemembersId, Player.LastId);
            yield return At("lane", 2.2f, "135_street_lane");
            yield return At("bell", 1.6f, "135b_street_bell");
            yield return At("june_window", 2.0f, "135c_street_june_window");
            yield return At("hour", 2.4f, "135d_street_hour");
            yield return At("bea", 1.4f, "135e_street_bea_lantern");
            yield return At("porch", 0.6f, "r_street_porch", review: true);
            while (Player.Active)
            {
                yield return null;
            }

            yield return Wait(0.5f);
            yield return Shot("r_street_control", ReviewWidth, ReviewHeight);

            // 136: the case page offers the reveal, the ending ("the badge") and the street, each on its own disc.
            Director.OpenNotebook();
            yield return Wait(0.4f);
            var notebook = Director.Notebook;
            notebook.ShowPage(notebook.PageCount - 1);
            yield return Wait(0.6f);
            Assert.IsNotNull(Director.Cutscenes.Rewatch.EndingButton, "136: the ending's disc");
            Assert.IsNotNull(Director.Cutscenes.Rewatch.StreetButton, "136: the street's disc, once it has played");
            yield return Shot("136_notebook_case_discs");
            notebook.Close();
            yield return Wait(0.3f);

            // And the load after that: nothing replays by itself.
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            GameBootstrap.Instance.Ui.ContinueButton.onClick.Invoke();
            yield return Wait(0.5f);
            Assert.IsFalse(Director.Cutscenes.Playing, "a seen cutscene never replays on Continue");
            yield return Shot("r_continue_control", ReviewWidth, ReviewHeight);
        }
    }
}
