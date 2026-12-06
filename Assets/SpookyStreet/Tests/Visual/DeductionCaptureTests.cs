using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Case;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using N = SpookyStreet.Core.Case.LanternNotebook;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// S002.5a deduction notebook frames (D26, mock docs/evidence/s002/mystery_first/mf_notebook_deduction_sheet.jpg):
    /// an open question with the shared tray (45), a wrong try wobbling home while Pip thinks (46), Pip's musing with
    /// the missing clue's place (47), the solved comic drawn from the child's stickers (48) and the case-closed card (49).
    /// </summary>
    [Category("Visual")]
    public class DeductionCaptureTests : InputTestFixture
    {
        private const int Width = 1278;
        private const int Height = 590;
        private const float MaxMagenta = 0.005f;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            CaseDirector.UseTemporarySaveDirectory();
            SpookyStreet.Controls.ControlSchemeTracker.Override = null;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("No graphics device (-nographics); visual captures need rendering.");
            }
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static IEnumerator Shot(string name)
        {
            var game = GameBootstrap.Instance;
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, game.Director.UiCanvas, name, Width, Height);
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

        private static IEnumerator Do(params LanternAction[] actions)
        {
            foreach (var action in actions)
            {
                Director.Do(action);
                Director.Dialogue.Skip();
                Director.Bench.End();
                yield return null;
                yield return null;
            }

            Director.Captions.Clear();
            yield return Wait(0.5f);
        }

        private static LanternAction A(LanternActionKind kind) => LanternAction.Of(kind);

        private static LanternAction Talk(LanternWitness witness) => LanternAction.Talk(witness);

        private static bool CutscenePlaying => Director.Cutscenes != null && Director.Cutscenes.Playing;

        private static IEnumerator OpenOn(string questionId)
        {
            Director.OpenNotebook();
            yield return null;
            var notebook = Director.Notebook;
            notebook.ShowPage(notebook.PageQuestions.IndexOf(N.Question(questionId)));
            yield return Wait(1.0f); // the page settles and the stickers wiggle in
            Director.Captions.Clear();
        }

        private static void Place(params string[] ids)
        {
            var notebook = Director.Notebook;
            foreach (string id in ids)
            {
                notebook.TapSticker(id);
                notebook.TapSlot(notebook.CurrentBoard.FirstEmpty());
            }
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator CapturesTheDeductionNotebook()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            GameBootstrap.Instance.Ui.NewGameButton.onClick.Invoke();
            yield return Wait(1.0f);
            var notebook = Director.Notebook;

            // 45: "Who hung the lantern?" with two stickers placed and the shared tray (found stickers + "?" outlines).
            // (The prints wait until after 47: "Which way did they come?" still misses its side clue there.)
            yield return Do(A(LanternActionKind.LookAtLantern), A(LanternActionKind.LookUp), A(LanternActionKind.LookAtScrap),
                Talk(LanternWitness.Nana), Talk(LanternWitness.Vale));
            yield return OpenOn(N.QuestionWho);
            Place(N.WindowGirl, N.StarLantern);
            yield return Wait(0.4f);
            Director.Captions.Clear();
            yield return Shot("45_deduction_tray");

            // 46: the third sticker is the shiny decoy: mid-wobble home, Pip thinking.
            Place(N.OrangeScrap);
            float until = Time.time + 3f;
            while (notebook.Thought == null && Time.time < until)
            {
                yield return null;
            }

            Assert.IsNotNull(notebook.Thought, "46_deduction_wobble: Pip should be thinking");
            yield return Wait(0.22f);
            Director.Captions.Clear();
            // Freeze the notebook's clock for the capture's few rendered frames: mid-wobble, Pip still thinking.
            var animate = notebook.CanAnimate;
            notebook.CanAnimate = () => false;
            yield return Shot("46_deduction_wobble");
            notebook.CanAnimate = animate;
            yield return Wait(2.5f);

            // 47: stuck on "Which way did they come?": Pip muses and the missing clue's "?" lights with its place (the side
            // passage), never which stickers go together.
            notebook.ShowPage(notebook.PageQuestions.IndexOf(N.Question(N.QuestionWay)));
            yield return Wait(0.8f);
            notebook.HintButton.onClick.Invoke();
            yield return Wait(0.9f);
            Assert.IsNotNull(notebook.PlaceBadge, "47_deduction_musing: the place badge should show");
            yield return Shot("47_deduction_musing");

            // 48: the right set: the comic from the child's stickers, after it has played and holds (Pip has found the
            // small prints in the side passage meanwhile).
            notebook.Close();
            yield return Wait(0.3f);
            yield return Do(A(LanternActionKind.LookAtPrints));
            yield return OpenOn(N.QuestionWho);
            Place(N.SmallPrints, N.WindowGirl, N.StarLantern);
            until = Time.time + 4f;
            while (notebook.Checking && Time.time < until)
            {
                yield return null;
            }

            yield return Wait(3.6f);
            Assert.AreEqual(3, notebook.ComicPanels.Count, "48_deduction_comic: three panels");
            Director.Captions.Clear();
            yield return Shot("48_deduction_comic");
            notebook.Close();

            // 49: the side gate, the way, June in the loft (the stamp), then the case-closed card in the notebook.
            yield return Do(A(LanternActionKind.LookAtGate));
            Assert.IsNotNull(Director.SolveQuestion(N.QuestionWay, new[] { N.ValeWatch, N.SideGate }));
            Director.Do(Talk(LanternWitness.June));
            Assert.IsTrue(Director.Lantern.Stamped, "49_case_closed: meeting June stamps the case");
            until = Time.time + 20f;
            while ((Director.Dialogue.IsOpen || CutscenePlaying || Director.ModalOpen) && Time.time < until)
            {
                if (CutscenePlaying)
                {
                    Director.Cutscenes.Player.SkipNow();
                }
                else if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Skip();
                }

                yield return Wait(0.3f);
            }

            Director.OpenNotebook();
            yield return Wait(0.5f);
            notebook.ShowPage(notebook.PageCount - 1);
            yield return Wait(1.0f);
            Assert.IsNotNull(notebook.FinalCard, "49_case_closed: the final card should show");
            Director.Captions.Clear();
            yield return Shot("49_case_closed");
            notebook.Close();
        }
    }
}
