using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.LivingStreet;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// The side alley and the backyards as the game builds them (docs/living-street-backyards.md), nothing staged but the
    /// camera: 124_alley_from_lane (the gameplay camera behind Pip on the west lane, the lantern-lit alley between the two
    /// south houses), 124b_alley_inside (half way down it, the garden arch ahead), 125_backyards_overview and
    /// 125b_backyards_west (high views over the yards), 126_pip_on_fence (Pip on the north fence's cap behind the heart, the
    /// shed ahead), 126b_pip_on_post (on a washing-line post), 127_tyre_swing (Pip runs into the tyre and it swings away),
    /// 127b_pip_backyard (her back door, box fort and moving-day washing), 128_culling_east_looks_west (from the east lane by
    /// the garden gate: the west lane, the alley and the west yards culled, counts logged) and 128b_culling_yards_look_west
    /// (from the east garden: nothing culled).
    /// </summary>
    [Category("Visual")]
    public class BackyardsCaptureTests : InputTestFixture
    {
        private const int Width = 1278;
        private const int Height = 590;
        private const float MaxMagenta = 0.005f;
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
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

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
            {
                if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Skip();
                }

                yield return null;
            }
        }

        private static IEnumerator Shot(string name)
        {
            var game = GameBootstrap.Instance;
            float scale = Time.timeScale;
            Director.Captions.Clear();
            Time.timeScale = 0f;
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, Director.UiCanvas, name, Width, Height);
            Time.timeScale = scale;
            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
        }

        private static void Face(Vector3 at, Vector3 lookAt)
        {
            var game = GameBootstrap.Instance;
            game.Pip.Teleport(at);
            Vector3 to = lookAt - at;
            to.y = 0f;
            game.Pip.transform.rotation = Quaternion.LookRotation(to, Vector3.up);
            game.CameraRig.Orbit.RequestRecenter();
        }

        private static void Brain(bool on)
        {
            var camera = GameBootstrap.Instance.CameraRig.OutputCamera;
            var brain = camera.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null)
            {
                brain.enabled = on;
            }
        }

        private static void Frame(Vector3 eye, Vector3 at)
        {
            Brain(false);
            var camera = GameBootstrap.Instance.CameraRig.OutputCamera;
            camera.transform.position = eye;
            camera.transform.LookAt(at);
        }

        private static IEnumerator StartGame()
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

            if (Director.Cutscenes != null && Director.Cutscenes.Playing)
            {
                Director.Cutscenes.Player.SkipNow();
            }

            yield return Wait(0.3f);
            GameBootstrap.Instance.Ui.FirstPrompt.SetActive(false);
        }

        [UnityTest]
        [Timeout(420000)]
        public IEnumerator CaptureTheAlleyAndTheBackyards()
        {
            yield return StartGame();
            var game = GameBootstrap.Instance;
            if (!game.Environment.UsesModels || Resources.Load<GameObject>(LaneHouseArt.Folder + "/" + BackyardsLayout.SideAlley) == null)
            {
                Assert.Ignore("Environment or backyards models are not committed.");
            }

            var yards = Stage.Backyards;
            Assert.IsTrue(yards.UsesModels, "the backyards' art");
            float x = BackyardsLayout.AlleyX;

            // 124: from the west lane's south walking line, the gameplay camera behind Pip looking down the alley.
            Face(new Vector3(x + 0.3f, 0.1f, -1.4f), new Vector3(x, 0f, -14f));
            yield return Wait(2.0f);
            Debug.Log($"[BackyardsCaptureTests] the alley from the lane: camera at {game.CameraRig.OutputCamera.transform.position}, boom {game.CameraRig.Distance:F2}");
            yield return Shot("124_alley_from_lane");

            // 124b: half way down the alley, the garden arch ahead and the yards beyond.
            Face(new Vector3(x, 0.1f, -8.5f), new Vector3(x, 0f, -20f));
            yield return Wait(2.0f);
            Debug.Log($"[BackyardsCaptureTests] in the alley: boom {game.CameraRig.Distance:F2} (camera-safe)");
            Assert.Greater(game.CameraRig.Distance, 3.0f, "the camera keeps its boom between the houses");
            yield return Shot("124b_alley_inside");

            // 125: high over the yards behind Pip's house, looking south and west; 125b over the west yard and the patch.
            Face(new Vector3(0f, 0.1f, -33f), new Vector3(0f, 0f, -36f));
            yield return Wait(1.0f);
            Frame(new Vector3(-4f, 12f, -12f), new Vector3(0f, 0f, -29f));
            Stage.Culling.Decide(-4f, -12f);
            yield return Shot("125_backyards_overview");
            Frame(new Vector3(-30f, 7f, -14.5f), new Vector3(-14f, 0f, -27f));
            yield return Shot("125b_backyards_west");
            Brain(true);

            // 126: Pip on the north fence's cap behind the heart, walking toward the shed; 126b on a washing-line post.
            var fence = BackyardsLayout.Stands[4];
            Face(new Vector3(-19f, fence.Top + 0.05f, fence.CentreZ), new Vector3(-9f, fence.Top, fence.CentreZ));
            yield return Wait(2.0f);
            var pip = game.Pip.transform.position;
            Debug.Log($"[BackyardsCaptureTests] Pip on the fence at {pip} (cap {fence.Top:F2}), grounded {game.Pip.Grounded}");
            Assert.AreEqual(fence.Top, pip.y, 0.15f, "Pip stands on the fence's cap");
            yield return Shot("126_pip_on_fence");
            var post = BackyardsLayout.Stands[6];
            Face(new Vector3(post.CentreX, post.Top + 0.05f, post.CentreZ), new Vector3(post.CentreX, post.Top, post.CentreZ - 4f));
            yield return Wait(2.0f);
            pip = game.Pip.transform.position;
            Debug.Log($"[BackyardsCaptureTests] Pip on the post at {pip} (top {post.Top:F2}), grounded {game.Pip.Grounded}");
            Assert.AreEqual(post.Top, pip.y, 0.15f, "Pip stands on the post's top board");
            yield return Shot("126b_pip_on_post");

            // 127: Pip runs into the tyre, and it swings away.
            var tyre = BackyardsSet.TyreRest;
            Face(new Vector3(tyre.x - 2.4f, 0.1f, tyre.z - 0.9f), new Vector3(tyre.x, 0f, tyre.z));
            yield return Wait(1.5f);
            int pushes = yards.Motion.Pushes;
            Press(_keyboard.wKey);
            float until = Time.realtimeSinceStartup + 1.2f;
            while (Time.realtimeSinceStartup < until && yards.Motion.Pushes == pushes)
            {
                yield return null;
            }

            yield return Wait(0.25f);
            Release(_keyboard.wKey);
            yield return Wait(0.2f);
            Debug.Log($"[BackyardsCaptureTests] the tyre: pushes {yards.Motion.Pushes - pushes}, swing {yards.Motion.Degrees:F1} deg");
            // From the side, so Pip does not hide the tyre swinging away.
            Frame(new Vector3(tyre.x - 1.2f, 1.6f, tyre.z - 3.6f), new Vector3(tyre.x + 0.2f, 1.0f, tyre.z));
            yield return Shot("127_tyre_swing");
            Brain(true);

            // 127b: Pip's backyard from its south end: her back door, the fort, the moving day's washing.
            Face(new Vector3(-1.2f, 0.1f, -35.2f), new Vector3(-1.5f, 0f, -26f));
            yield return Wait(2.0f);
            yield return Shot("127b_pip_backyard");

            // 128: the culling check. From the east lane by the garden gate the west lane, the alley and the west yards go;
            // from the east garden behind the gate nothing does.
            var culling = Stage.Culling;
            var eye = new Vector3(GateEye, 4.2f, -13.6f);
            Face(new Vector3(BackyardsLayout.GateX, 0.1f, -9f), new Vector3(BackyardsLayout.GateX, 0f, -14f));
            yield return Wait(1.0f);
            Frame(eye, new Vector3(-10f, 1.5f, -26f));
            culling.Decide(eye.x, eye.z);
            Debug.Log($"[BackyardsCaptureTests] culling from the east lane: viewer {culling.Viewer}, west {culling.WestCount}, east {culling.EastCount}, culled {culling.Culled}");
            Assert.AreEqual(StreetSector.EastLane, culling.Viewer);
            Assert.AreEqual(culling.WestCount, culling.Culled, "the west lane, the alley and the west yards culled");
            yield return Shot("128_culling_east_looks_west");
            eye = new Vector3(36.5f, 3.0f, -16.6f);
            Frame(eye, new Vector3(-10f, 1.0f, -28f));
            culling.Decide(eye.x, eye.z);
            Debug.Log($"[BackyardsCaptureTests] culling from the east garden: viewer {culling.Viewer}, culled {culling.Culled}");
            Assert.AreEqual(StreetSector.Heart, culling.Viewer);
            Assert.AreEqual(0, culling.Culled, "from the yards nothing is culled");
            yield return Shot("128b_culling_yards_look_west");
            Brain(true);
        }

        private const float GateEye = 38.5f;
    }
}
