using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.World;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// Pip's family house behind the arrival porch, as the game builds it (<see cref="PipHouseArt"/>; nothing staged).
    /// 117_pip_house_opening: the play camera behind Pip on her porch when play starts (the opening's composition, the
    /// house behind the camera). 117b_pip_house_porch: Pip on her porch turned toward her front door, the gameplay
    /// camera behind her: the porch, its roof and valance, the door, the lit windows with the moving boxes.
    /// 117c_pip_house_street: the porch from the street, Pip on the path facing it. 117d_pip_house_lawn: from the lawn
    /// east of the path, the porch and the house's east side. 117e_pip_house_door: at her front door.
    /// </summary>
    [Category("Visual")]
    public class PipHouseCaptureTests : InputTestFixture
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

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return null;
            }
        }

        private static IEnumerator Shot(string name)
        {
            var game = GameBootstrap.Instance;
            Director.Captions.Clear();
            Time.timeScale = 0f;
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, Director.UiCanvas, name, Width, Height);
            Time.timeScale = 1f;
            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
            var eye = game.CameraRig.OutputCamera.transform.position;
            Debug.Log($"[PipHouseCapture] {name}: camera {eye}, boom {game.CameraRig.Distance:F2}, Pip {game.Pip.transform.position}");
        }

        private static IEnumerator Face(Vector3 at, Vector3 lookAt, float settle = 1.8f)
        {
            var game = GameBootstrap.Instance;
            game.Pip.Teleport(at);
            Vector3 to = lookAt - at;
            to.y = 0f;
            game.Pip.transform.rotation = Quaternion.LookRotation(to, Vector3.up);
            game.CameraRig.Orbit.RequestRecenter();
            yield return Wait(settle);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator CapturePipsHouseInTheGame()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            var game = GameBootstrap.Instance;
            if (!game.Environment.UsesModels || !game.Environment.PipHouseAvailable)
            {
                Assert.Ignore("Environment or Pip's house models are not committed.");
            }

            game.Ui.NewGameButton.onClick.Invoke();
            yield return Wait(0.3f);
            if (Director.Cutscenes.Playing)
            {
                Director.Cutscenes.Player.SkipNow();
            }

            yield return Wait(1.5f);
            var house = game.Environment.PipHouse;
            Assert.IsNotNull(house, "Pip's house spawned");
            var lod = house.GetComponentInChildren<LODGroup>(true);
            Debug.Log($"[PipHouseCapture] house at {house.position}, yaw {house.eulerAngles.y:F0}, bounds {ModelKit.RendererBounds(house.gameObject)}, " +
                      $"LODs {(lod != null ? lod.lodCount : 0)}");

            // 117: play starts behind Pip on her porch, facing the owl house; the house stays behind the camera.
            yield return Face(GreyboxBuilder.ArrivalSpawn, GreyboxBuilder.ArrivalSpawn + Vector3.forward, 2.0f);
            Assert.Greater(game.CameraRig.Distance, 3.5f, "the house never shortens the opening's boom");
            yield return Shot("117_pip_house_opening");

            // 117b: Pip on her porch, turned toward her front door.
            var porch = new Vector3(0.25f, 0.75f, -13.7f);
            yield return Face(porch, new Vector3(0.25f, 0.75f, PipHouseArt.FrontZ));
            yield return Shot("117b_pip_house_porch");

            // 117c: the porch from the street (Pip on the path by the mailbox, facing her house).
            var path = new Vector3(0.7f, 0.1f, -6.2f);
            yield return Face(path, new Vector3(0f, 0.1f, PipHouseArt.FrontZ));
            yield return Shot("117c_pip_house_street");

            // 117d: from the lawn east of the path, the porch and the house's east side.
            var lawn = new Vector3(6.2f, 0.1f, -11.6f);
            yield return Face(lawn, new Vector3(0.5f, 0.1f, -17.2f));
            yield return Shot("117d_pip_house_lawn");

            // 117e: at her front door, under the porch roof.
            var door = new Vector3(0.1f, 0.75f, -16.0f);
            yield return Face(door, new Vector3(0.1f, 0.75f, PipHouseArt.FrontZ));
            yield return Shot("117e_pip_house_door");
        }
    }
}
