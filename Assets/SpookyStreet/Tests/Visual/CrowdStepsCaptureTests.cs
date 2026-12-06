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
    /// Walkers stepping aside for Pip (owner, 2026-11-29: they slid without moving their legs): 140a to 140d, a family on
    /// the lane parting as Pip walks into it, a fifth of a second apart, seen from the side so the legs show. Each walker
    /// near Pip should be mid-step, turned toward where it steps. The log lists each walker's clip, speed and facing.
    /// </summary>
    [Category("Visual")]
    public class CrowdStepsCaptureTests : InputTestFixture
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
            Time.timeScale = 0f; // the moment holds still while it renders
            Director.Captions.Clear();
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, Director.UiCanvas, name, Width, Height);
            Time.timeScale = scale;
            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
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

            GameBootstrap.Instance.Ui.FirstPrompt.SetActive(false);
        }

        private static void Frame(Vector3 eye, Vector3 at)
        {
            var camera = GameBootstrap.Instance.CameraRig.OutputCamera;
            var brain = camera.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null)
            {
                brain.enabled = false;
            }

            camera.transform.position = eye;
            camera.transform.LookAt(at);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AFamilyStepsAsideForPip()
        {
            yield return StartGame();
            var crowd = Stage.Crowd;
            var controller = GameBootstrap.Instance.Pip.GetComponent<CharacterController>();
            GameBootstrap.Instance.Pip.Teleport(new Vector3(-12f, 0.1f, -8f));
            int group = -1;
            Time.timeScale = 4f;
            float until = Time.realtimeSinceStartup + 90f;
            while (group < 0 && Time.realtimeSinceStartup < until)
            {
                if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Skip();
                }

                for (int g = 0; g < crowd.Clock.GroupCount && group < 0; g++)
                {
                    var p = crowd.Bodies[crowd.Clock.FirstWalker(g)].Root.position;
                    if (crowd.Clock.RouteOf(g).Size == 3 && !crowd.Clock.IsStopped(g) && p.x > 28f && p.x < 36f && Mathf.Abs(p.z) < 2.2f)
                    {
                        group = g;
                    }
                }

                yield return null;
            }

            Time.timeScale = 1f;
            Assert.GreaterOrEqual(group, 0, "a family walks the lane");
            var lead = crowd.Bodies[crowd.Clock.FirstWalker(group)].Root;
            Vector3 dir = lead.forward;
            dir.y = 0f;
            dir.Normalize();
            Vector3 meet = lead.position + dir * 1.5f;
            Vector3 from = lead.position + dir * 4.5f;
            Vector3 to = lead.position - dir * 3f;
            GameBootstrap.Instance.Pip.Teleport(new Vector3(from.x, 0.1f, from.z));
            Vector3 side = new Vector3(dir.z, 0f, -dir.x);
            float t = 0f;
            int shot = 0;
            float next = 1.0f;
            while (t < 4f && shot < 4)
            {
                Frame(meet + side * 5.5f + Vector3.up * 1.6f, meet + Vector3.up * 0.6f);
                var p = controller.transform.position;
                Vector3 go = to - p;
                go.y = 0f;
                if (go.magnitude > 0.3f)
                {
                    Physics.SyncTransforms();
                    controller.Move(go.normalized * 2.2f * Time.deltaTime + Vector3.down * 0.02f);
                }

                t += Time.deltaTime;
                yield return null;
                if (t >= next)
                {
                    string log = "";
                    int first = crowd.Clock.FirstWalker(group);
                    for (int m = 0; m < 3; m++)
                    {
                        var pose = crowd.Clock.ShownPoses[first + m];
                        log += $" [{crowd.Bodies[first + m].KitId}: {pose.Clip} {pose.Speed:F2} m/s yaw {pose.Yaw:F0} " +
                               $"giving way {crowd.Clock.GivingWay(first + m):F2} m/s, {crowd.Bodies[first + m].Detail}]";
                    }

                    string name = "140" + (char)('a' + shot) + "_walkers_step_aside";
                    Debug.Log($"[CrowdStepsCaptureTests] {name}: t {t:F2} s, Pip at ({p.x:F1}, {p.z:F1});{log}");
                    yield return Shot(name);
                    shot++;
                    next += 0.2f;
                }
            }

            Assert.AreEqual(4, shot, "four moments of the family parting");
        }
    }
}
