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
    /// The Green as the game builds it (docs/living-street-green.md), nothing staged but the camera and Pip's place:
    /// 129_green_from_lane (the gameplay camera behind Pip on the east lane, the Green and the park gate at the lane's end),
    /// 129b_green_from_heart (the vista east from the heart's gap: the gate and Hollow Park's tree at the end of the lane),
    /// 130_photo_board (Pip behind a face hole, close from the path's side), 130b_photo_board_back (the board's
    /// back and legs, Pip at the hole), 131_apple_tub (Pip at the tub's stand, from the side), 131b_apple_tub_close, 132_park_gate (the
    /// gameplay camera behind Pip at the shut gate, Hollow Park's hill and tree beyond), 132b_hollow_park (over the railings:
    /// the dark hill, the tree, no kites, no wind wheel), 133_low_wall (Pip on the wall's cap) and 133b_green_looks_west (back
    /// over the plaza to the lane).
    /// </summary>
    [Category("Visual")]
    public class GreenCaptureTests : InputTestFixture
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
        public IEnumerator CaptureTheGreen()
        {
            yield return StartGame();
            var game = GameBootstrap.Instance;
            if (!game.Environment.UsesModels || Resources.Load<GameObject>(LaneHouseArt.Folder + "/" + GreenLayout.GreenWall) == null)
            {
                Assert.Ignore("Environment or Green models are not committed.");
            }

            var green = Stage.Green;
            Assert.IsTrue(green.UsesModels, "the Green's art");

            // 129: from the east lane behind Pip, the gameplay camera looking down the lane into the Green.
            Face(new Vector3(38.5f, 0.1f, -0.4f), new Vector3(62f, 0f, 0f));
            yield return Wait(2.0f);
            Debug.Log($"[GreenCaptureTests] from the lane: camera at {game.CameraRig.OutputCamera.transform.position}, viewer {Stage.Culling.Viewer}");
            yield return Shot("129_green_from_lane");

            // 129b: the vista east along the lane from the heart's gap (the gate on the lane's axis, the hill's tree beyond).
            Face(new Vector3(20.5f, 0.1f, -2.4f), new Vector3(40f, 0f, -1f));
            yield return Wait(2.0f);
            yield return Shot("129b_green_from_heart");

            // 130: Pip behind the left face hole, seen from the photo's spot on the path; 130b the board's back.
            GreenLayout.PhotoStand(0, out float hx, out float hz);
            Face(new Vector3(hx, 0.1f, hz), new Vector3(hx, 0f, GreenLayout.PhotoCameraZ));
            yield return Wait(1.5f);
            Frame(new Vector3(GreenLayout.BoardX - 0.3f, 1.25f, GreenLayout.BoardZ - 2.7f), new Vector3(GreenLayout.BoardX - 0.25f, 1.05f, GreenLayout.BoardZ));
            Debug.Log($"[GreenCaptureTests] Pip behind hole 0 at {game.Pip.transform.position}");
            yield return Shot("130_photo_board");
            Frame(new Vector3(GreenLayout.BoardX + 2.6f, 1.9f, GreenLayout.BoardZ + 3.3f), new Vector3(GreenLayout.BoardX, 0.9f, GreenLayout.BoardZ));
            yield return Shot("130b_photo_board_back");
            Brain(true);

            // 131: Pip at the apple tub's stand, facing it; 131b close on the tub, its apples on the water.
            GreenLayout.TubStand(out float tx, out float tz);
            Face(new Vector3(tx, 0.1f, tz), new Vector3(GreenLayout.TubX, 0f, GreenLayout.TubZ));
            yield return Wait(2.0f);
            // From the side, so Pip at the stand does not hide the tub.
            Frame(new Vector3(GreenLayout.TubX + 2.6f, 1.7f, GreenLayout.TubZ + 2.2f), new Vector3(GreenLayout.TubX - 0.3f, 0.6f, GreenLayout.TubZ + 0.3f));
            yield return Shot("131_apple_tub");
            Frame(new Vector3(GreenLayout.TubX + 1.1f, 1.35f, GreenLayout.TubZ + 0.9f), new Vector3(GreenLayout.TubX - 0.1f, 0.72f, GreenLayout.TubZ));
            yield return Shot("131b_apple_tub_close");
            Brain(true);

            // 132: the gameplay camera behind Pip at the shut gate; 132b over the railings at Hollow Park.
            Face(new Vector3(GreenLayout.RailingX - 2.2f, 0.1f, 0.4f), new Vector3(GreenLayout.RailingX + 10f, 0f, 0f));
            yield return Wait(2.0f);
            yield return Shot("132_park_gate");
            Frame(new Vector3(GreenLayout.RailingX - 1.6f, 2.6f, -5.5f), new Vector3(GreenLayout.TreeX, 6.5f, GreenLayout.TreeZ - 1.5f));
            yield return Shot("132b_hollow_park");
            Brain(true);

            // 133: Pip on the low wall's cap; 133b back over the plaza toward the lane.
            Face(new Vector3(55.5f, GreenLayout.WallTop + 0.05f, GreenLayout.WallZ), new Vector3(55.5f, GreenLayout.WallTop, GreenLayout.WallZ - 4f));
            yield return Wait(2.0f);
            var pip = game.Pip.transform.position;
            Debug.Log($"[GreenCaptureTests] Pip on the wall at {pip}, grounded {game.Pip.Grounded}");
            Assert.AreEqual(GreenLayout.WallTop, pip.y, 0.15f, "Pip stands on the wall");
            Frame(new Vector3(52.0f, 1.7f, 8.4f), new Vector3(55.2f, 0.8f, GreenLayout.WallZ));
            yield return Shot("133_low_wall");
            Brain(true);
            Face(new Vector3(60.5f, 0.1f, 0.6f), new Vector3(40f, 0f, 0f));
            yield return Wait(2.0f);
            yield return Shot("133b_green_looks_west");
        }
    }
}
