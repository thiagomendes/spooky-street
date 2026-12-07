using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Characters;
using SpookyStreet.Controls;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Nonverbal;
using SpookyStreet.Core.Save;
using SpookyStreet.Player;
using SpookyStreet.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using LanternKeys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// S003a pass frames (docs/S003a-pass.md), case 01 "The Lantern on Pip's Porch": 66 Mr. Vale checking his watch
    /// when Pip asks him again, and 67 Pip's hint glance as the tier-1 breeze leaves her toward the side passage. Each
    /// main frame has the game's UI; the review frames (<c>r_*</c>) show the same frozen moment without it, closer. Game
    /// time is held while a frame renders, so a clip is caught on its pose. Bea's shading of her eyes (65) and her
    /// greeting vignette (68) went with the knocks case's lines.
    /// </summary>
    [Category("Visual")]
    public class TestimonyGestureCaptureTests : InputTestFixture
    {
        private const int Width = 1278;
        private const int Height = 590;
        private const int ReviewWidth = 640;
        private const int ReviewHeight = 296;
        private const float MaxMagenta = 0.005f;

        private string _directory;
        private Canvas _blank;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            _directory = CaseDirector.UseTemporarySaveDirectory();
            ControlSchemeTracker.Override = null;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("No graphics device (-nographics); visual captures need rendering.");
            }
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            ControlSchemeTracker.Override = null;
            base.TearDown();
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        /// <summary>A capture with game time held (several slow batchmode frames would carry the clip past its pose).</summary>
        private static IEnumerator Shot(string name, Canvas canvas, int width = Width, int height = Height)
        {
            var game = GameBootstrap.Instance;
            float scale = Time.timeScale;
            Time.timeScale = 0f;
            try
            {
                yield return FrameCapture.Capture(game.CameraRig.OutputCamera, canvas, name, width, height);
            }
            finally
            {
                Time.timeScale = scale;
            }

            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
        }

        /// <summary>A canvas with nothing on it, for the review frames without the game's UI.</summary>
        private Canvas Blank()
        {
            if (_blank == null)
            {
                _blank = new GameObject("BlankCaptureCanvas").AddComponent<Canvas>();
            }

            return _blank;
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return null;
            }
        }

        private static IEnumerator Load(bool newGame)
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            if (newGame)
            {
                GameBootstrap.Instance.Ui.NewGameButton.onClick.Invoke();
                yield return Wait(1.0f);
            }
        }

        /// <summary>Holds the camera at <paramref name="eye"/> looking at <paramref name="look"/> (the brain off).</summary>
        private static void Frame(Vector3 eye, Vector3 look)
        {
            var camera = GameBootstrap.Instance.CameraRig.OutputCamera;
            var brain = camera.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null)
            {
                brain.enabled = false;
            }

            camera.transform.position = eye;
            camera.transform.LookAt(look);
        }

        private static void Release()
        {
            var camera = GameBootstrap.Instance.CameraRig.OutputCamera;
            var brain = camera.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null)
            {
                brain.enabled = true;
            }
        }

        private static void Stand(Vector3 at, Vector3 look)
        {
            var game = GameBootstrap.Instance;
            game.Pip.Teleport(at + Vector3.up * 0.05f);
            Vector3 to = look - at;
            to.y = 0f;
            game.Pip.transform.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
            game.Ui.FirstPrompt.SetActive(false);
            game.CameraRig.Orbit.RequestRecenter();
        }

        private static IEnumerator CloseTalk()
        {
            Director.Dialogue.Skip();
            yield return Wait(0.3f);
            if (Director.Nonverbal.MemoryReplay.Active)
            {
                Director.Nonverbal.MemoryReplay.End(false);
            }

            yield return Wait(0.3f);
            Director.Captions.Clear();
        }

        /// <summary>A three-quarter view of a witness from in front of where they face now (they may have turned).</summary>
        private static void FrameWitness(Witness witness, float distance, float side, float eyeHeight, float lookHeight)
        {
            Transform t = witness.transform;
            Vector3 eye = t.position + Quaternion.Euler(0f, side, 0f) * t.forward * distance + Vector3.up * eyeHeight;
            Frame(eye, t.position + Vector3.up * lookHeight);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CapturesTheTestimonyGesturesAndThePipGlance()
        {
            yield return Load(true);
            var game = GameBootstrap.Instance;
            var layer = Director.Nonverbal;
            var bea = game.Witnesses.Bea;
            var vale = game.Witnesses.Vale;
            Assert.IsNotNull(bea);
            Assert.IsNotNull(vale);
            foreach (var kind in new[] { LanternActionKind.LookAtLantern, LanternActionKind.LookUp })
            {
                Director.Do(LanternAction.Of(kind));
                for (int guard = 0; guard < 8 && Director.Dialogue.IsOpen; guard++)
                {
                    Director.Dialogue.Skip();
                }

                Director.Bench.End();
            }

            yield return Wait(0.8f); // the camera blends back from the look-up shot
            Director.Captions.Clear();

            // 66: Mr. Vale, second talk: seated, he shows the listener his watch (gesture 1.5 s in: the dial rolled toward
            // Pip): he watched the front path all evening.
            var valeAt = vale.transform.position;
            // Pip on his other side from the camera, so she does not cover him.
            Stand(valeAt + vale.transform.forward * 1.8f - vale.transform.right * 1.1f, valeAt);
            yield return Wait(1.0f);
            Director.Do(LanternAction.Talk(LanternWitness.Vale));
            yield return CloseTalk();
            yield return Wait(0.5f);
            Director.Do(LanternAction.Talk(LanternWitness.Vale));
            Assert.AreEqual(LanternKeys.ValeRepeat, Director.Dialogue.CurrentLine.Key);
            yield return Wait(0.6f + 1.0f);
            Assert.AreEqual(CharacterClips.CheckWatch, layer.LastTestimonyGesture, "66: Vale checks his watch");
            Assert.IsTrue(vale.Gesturing, "66: mid-gesture");
            FrameWitness(vale, 3.2f, 30f, 1.45f, 0.45f);
            yield return Shot("66_vale_check_watch", Director.UiCanvas);
            FrameWitness(vale, 1.7f, 25f, 1.15f, 0.85f);
            yield return Shot("r_vale_check_watch_close", Blank(), ReviewWidth, ReviewHeight);
            Release();
            yield return CloseTalk();

            // 67: nobody came up the front path (and Nana Pearl's pointy hat answers "who"'s last idea), so the hint leads to
            // the side passage. Pip north of it facing west; the radio's first press: the breeze leaves her and she
            // glances left, toward the passage (0.55 s in: peering).
            Director.Do(LanternAction.Talk(LanternWitness.Nana));
            yield return CloseTalk();
            Assert.AreEqual(LanternObjective.SidePassage, LanternHints.ObjectiveFor(Director.Lantern));
            var passage = LanternHints.AreaFor(LanternObjective.SidePassage).Centre;
            var pipAt = new Vector3(passage.X, 0.1f, passage.Z + 6f);
            Stand(pipAt, pipAt + Vector3.left * 4f);
            yield return Wait(1.4f);
            var animator = game.Pip.GetComponent<PipAvatar>().Animator;
            layer.RadioButton.onClick.Invoke();
            Assert.IsTrue(layer.Guide.BreezeActive, "67: tier 1 nudges");
            if (animator != null)
            {
                Assert.AreEqual(PipClips.GlanceLeft, layer.Guide.PipGlance, "67: she glances toward the side passage");
            }

            yield return Wait(0.55f);
            var pip = game.Pip.transform;
            Vector3 left = -pip.right;
            Frame(pip.position + pip.forward * 2.3f + left * 2.0f + Vector3.up * 1.25f,
                pip.position + Vector3.up * 0.75f + left * 0.9f);
            yield return Shot("67_pip_hint_glance", Director.UiCanvas);
            Frame(pip.position - pip.forward * 3.4f - left * 1.4f + Vector3.up * 2.4f,
                pip.position + left * 2.6f + Vector3.up * 0.5f);
            yield return Shot("r_pip_hint_glance_wide", Blank(), ReviewWidth, ReviewHeight);
            Frame(pip.position + pip.forward * 1.3f + left * 1.1f + Vector3.up * 1.0f, pip.position + Vector3.up * 0.75f);
            yield return Shot("r_pip_hint_glance_close", Blank(), ReviewWidth, ReviewHeight);
            Release();
        }
    }
}
