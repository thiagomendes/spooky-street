using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.LivingStreet;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// Nana Pearl's pumpkin carving through the play camera (docs/living-street-pumpkin-carving.md), nothing staged:
    /// 134 the face picker over the framed table with Nana at it; 134b Pip scooping with her spoon (lid off, pulp going
    /// into the bowl); 134c Pip drawing the face with her marker; 134d Nana cutting with her saw (dark cuts); 134e the
    /// face lit on the table; 134f Pip's pumpkin glowing on her porch steps, seen from the path.
    /// </summary>
    [Category("Visual")]
    public class PumpkinCarvingCaptureTests : InputTestFixture
    {
        private const int Width = 1278;
        private const int Height = 590;
        private const float MaxMagenta = 0.005f;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            CaseDirector.UseTemporarySaveDirectory();
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("No graphics device (-nographics); visual captures need rendering.");
            }
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            base.TearDown();
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static LivingStreetStage Stage => Director.Living;

        private static IEnumerator Shot(string name)
        {
            var game = GameBootstrap.Instance;
            float scale = Time.timeScale;
            Time.timeScale = 0f;
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, Director.UiCanvas, name, Width, Height);
            Time.timeScale = scale;
            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
            Debug.Log($"[PumpkinCapture] {name}: camera {game.CameraRig.OutputCamera.transform.position}, Pip {game.Pip.transform.position}, " +
                      $"carving {Stage.Carving.Phase} t={Stage.Carving.Time:F2}");
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < until)
            {
                if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Skip();
                }

                yield return null;
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CapturesThePumpkinCarving()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            var game = GameBootstrap.Instance;
            game.Ui.NewGameButton.onClick.Invoke();
            yield return Until(() => false, 0.3f);
            if (Director.Cutscenes.Playing)
            {
                Director.Cutscenes.Player.SkipNow();
            }

            yield return Until(() => false, 1f);
            string pearl = LivingStreetLayout.Pearl;
            yield return Until(() => Stage.Doors.CanInvite(pearl), 30f);
            var pip = game.Pip;
            pip.Teleport(new Vector3(PumpkinCarvingLayout.PipX + 0.35f, 0.1f, PumpkinCarvingLayout.PipZ - 0.6f));
            pip.transform.rotation = Quaternion.Euler(0f, PumpkinCarvingLayout.PipYaw, 0f);
            game.CameraRig.Orbit.RequestRecenter();
            yield return Until(() => false, 1.2f);
            Assert.IsTrue(Stage.OpenCarving(), "Use at the table");

            // 134: the picker, Nana at her table over it (she has walked out meanwhile).
            yield return Until(() => Stage.Doors.AtCraft(pearl), 15f);
            yield return Until(() => false, 1.0f);
            Stage.PumpkinScreen.FaceButton(PumpkinFace.Happy).onClick.Invoke();
            yield return Shot("134_pumpkin_picker");

            Stage.PumpkinScreen.CarveButton.onClick.Invoke();
            yield return Until(() => Stage.Carving.Phase == CarvingPhase.Carving, 10f);
            Director.Captions.Clear();

            // 134b: the first scoop's touch; 134c: the second marker stroke; 134d: Nana's second cut; 134e: lit.
            yield return Until(() => Stage.Carving.Time >= CarvingTimeline.ScoopStart(0) + CarvingTimeline.PipContact, 20f);
            yield return Shot("134b_pumpkin_scoop");
            yield return Until(() => Stage.Carving.Time >= CarvingTimeline.DrawStart(1) + CarvingTimeline.PipContact, 20f);
            yield return Shot("134c_pumpkin_draw");
            yield return Until(() => Stage.Carving.Time >= CarvingTimeline.CutStart(1) + CarvingTimeline.NanaContact, 20f);
            yield return Shot("134d_pumpkin_nana_cuts");
            yield return Until(() => Stage.Carving.Time >= CarvingTimeline.LitAt + CarvingTimeline.GlowSeconds, 20f);
            yield return Shot("134e_pumpkin_lit");
            yield return Until(() => Stage.PumpkinsCarved > 0 && !Director.ModalOpen, 20f);
            Assert.AreEqual(PumpkinFace.Happy, Stage.State.Pumpkin);

            // 134f: Pip on the path, turned to her porch, her pumpkin glowing on the top step.
            Director.Captions.Clear();
            pip.Teleport(new Vector3(-0.9f, 0.1f, -9.4f));
            pip.transform.rotation = Quaternion.Euler(0f, 170f, 0f);
            game.CameraRig.Orbit.RequestRecenter();
            yield return Until(() => false, 2.0f);
            Director.Captions.Clear();
            Assert.IsTrue(Stage.StepPumpkin.Lit);
            yield return Shot("134f_pumpkin_on_pips_steps");
        }
    }
}
