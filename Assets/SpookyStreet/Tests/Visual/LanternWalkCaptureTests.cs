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
    /// The Lantern Walk (docs/living-street-lantern-walk.md): 125 Coach Amara leading the lantern children along the north
    /// sidewalk, 125b Pip walking at the end of the line through the play camera (what the child sees), 125c the end
    /// cheer with Pip in the line (Amara's caption).
    /// </summary>
    [Category("Visual")]
    public class LanternWalkCaptureTests : InputTestFixture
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
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, Director.UiCanvas, name, Width, Height);
            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
        }

        private static void SkipDialogue()
        {
            if (Director.Dialogue.IsOpen)
            {
                Director.Dialogue.Skip();
            }
        }

        private static IEnumerator RunUntil(System.Func<bool> ready, float realSeconds, float speed)
        {
            Time.timeScale = speed;
            float until = Time.realtimeSinceStartup + realSeconds;
            while (!ready() && Time.realtimeSinceStartup < until)
            {
                SkipDialogue();
                yield return null;
            }

            Time.timeScale = 1f;
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
            {
                SkipDialogue();
                yield return null;
            }
        }

        private static Behaviour Frame(Vector3 eye, Vector3 at)
        {
            var camera = GameBootstrap.Instance.CameraRig.OutputCamera;
            var brain = camera.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null)
            {
                brain.enabled = false;
            }

            camera.transform.position = eye;
            camera.transform.LookAt(at);
            return brain;
        }

        private static Vector3 WalkerAt(int i) => Stage.Crowd.WalkBodies[i].Root.position;

        [UnityTest]
        [Timeout(420000)]
        public IEnumerator CapturesTheLanternWalk()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            GameBootstrap.Instance.Ui.NewGameButton.onClick.Invoke();
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            var walk = Stage.Walk;
            Assert.IsNotNull(walk);
            GameBootstrap.Instance.Pip.Teleport(new Vector3(30f, 0.1f, -8.5f)); // out of the line's way for the first frame

            // 125: Amara leads the lantern children east along the north sidewalk, between Mr. Fogg's and Nana Pearl's
            // paths, seen from the lane ahead of her and a little to the side.
            yield return RunUntil(() => walk.Phase == LanternWalkPhase.Walking && walk.Poses[0].Z > 2f && walk.Poses[0].X > 33f,
                90f, 6f);
            yield return Wait(0.2f);
            var amara = Stage.Crowd.WalkBodies[0].Root;
            Vector3 a = amara.position;
            var brain = Frame(new Vector3(a.x + 3.4f, 1.45f, a.z - 2.4f), new Vector3(a.x - 2.2f, 0.75f, a.z + 0.2f));
            Director.Captions.Clear();
            yield return null;
            Debug.Log($"[LanternWalkCaptureTests] 125: Amara at {amara.position}, lap time {walk.LapTime:F1} s, " +
                      $"{walk.ActiveChildren} lantern children");
            yield return Shot("125_lantern_walk_amara_leads");

            // 125b: Pip joins beside her spot (the end of the line) and walks with it, seen through the play camera
            // behind her, exactly as the child sees it on the phone: nobody walks between the camera and her.
            if (brain != null)
            {
                brain.enabled = true;
            }

            walk.PipSpot(out float sx, out float sz, out _, out _, out _);
            GameBootstrap.Instance.Pip.Teleport(new Vector3(sx + 0.8f, 0.1f, sz - 0.6f));
            yield return null;
            Assert.IsTrue(Stage.JoinWalk());
            yield return RunUntil(() => false, 2.5f, 3f); // about 7 game seconds: she has caught up with her spot
            Assert.IsTrue(Stage.InWalk);
            var pip = GameBootstrap.Instance.Pip.transform;
            yield return Wait(1.0f); // the play camera settles behind her
            walk.PipSpot(out _, out _, out float lineYaw, out _, out _);
            Debug.Log($"[LanternWalkCaptureTests] 125b: Pip at {pip.position} facing {pip.eulerAngles.y:F0}, line heading {lineYaw:F0}, " +
                      $"in the line {Stage.InWalk}, " +
                      $"camera at {GameBootstrap.Instance.CameraRig.OutputCamera.transform.position}");
            yield return Wait(0.2f);
            Director.Captions.Clear();
            yield return null;
            yield return Shot("125b_lantern_walk_pip_in_line");
            if (brain != null)
            {
                brain.enabled = true;
            }

            // 125c: the end cheer back at the start, Pip in the line, Amara's caption.
            yield return RunUntil(() => walk.Phase == LanternWalkPhase.Cheering, 90f, 6f);
            Assert.AreEqual(LanternWalkPhase.Cheering, walk.Phase);
            Assert.IsTrue(Stage.InWalk, "Pip walked the whole way");
            // From the lane's middle, north of the line: the whole line, the lamp behind it, not in front.
            Frame(new Vector3(LanternWalkLayout.StartX + 2.4f, 2.0f, 1.0f),
                new Vector3(LanternWalkLayout.StartX + 2.4f, 0.7f, LanternWalkLayout.StartZ - 0.4f));
            yield return Wait(0.8f);
            Debug.Log($"[LanternWalkCaptureTests] 125c: cheer, walks finished {Stage.WalksFinished}, line {Stage.LastWalkLine}");
            yield return Shot("125c_lantern_walk_cheer");
            if (brain != null)
            {
                brain.enabled = true;
            }
        }
    }
}
