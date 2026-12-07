using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// Interior frames with house v3 (D24.1), case 01 "The Lantern on Pip's Porch": the treehouse route
    /// (18_treehouse_route), the exterior with its lit window cards (30_exterior_cards), the treehouse cabin from inside
    /// (32_cabin_inside), June at her lookout in the loft of the separate interior (19_attic_june), the hall facing the
    /// shut front door (23_hall_door) and the stair (29_stair). The crank cutaway, the open door's page turn and the
    /// knocks finale went with the knocks case.
    /// </summary>
    [Category("Visual")]
    public class InteriorCaptureTests : InputTestFixture
    {
        private const int Width = 1278;
        private const int Height = 590;
        private const float MaxMagenta = 0.005f;
        private const float Ifz = CaseRouteLayout.InteriorFrontZ;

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

        private static IEnumerator Shot(string name, Canvas canvas = null)
        {
            var game = GameBootstrap.Instance;
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, canvas != null ? canvas : game.Director.UiCanvas,
                name, Width, Height);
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

        private static Behaviour Brain(Camera camera) => camera.GetComponent("CinemachineBrain") as Behaviour;

        private static void Face(Vector3 from, Vector3 to)
        {
            var game = GameBootstrap.Instance;
            Vector3 d = to - from;
            d.y = 0f;
            game.Pip.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            game.CameraRig.Orbit.RequestRecenter();
        }

        /// <summary>Walks Pip into a threshold's exit zone from just outside it and waits for the page to go.</summary>
        private static IEnumerator Cross(Vector3 approach, Vector3 inZone)
        {
            var game = GameBootstrap.Instance;
            var travel = game.Director.Travel;
            int before = travel.Crossings;
            game.Pip.Teleport(approach);
            yield return Wait(0.8f);
            game.Pip.Teleport(inZone);
            float until = Time.time + 3f;
            while ((travel.Active || travel.Crossings == before) && Time.time < until)
            {
                yield return null;
            }

            Assert.AreEqual(before + 1, travel.Crossings, "a crossing at " + inZone);
            yield return Wait(0.3f);
        }

        private static Vector3 InCabin(float cx, float cy)
        {
            CaseRouteLayout.CabinToWorld(CaseRouteLayout.CabinPlatX + cx, CaseRouteLayout.CabinPlatY + cy, out float x,
                out float z);
            return new Vector3(x, CaseRouteLayout.TreehouseY + 0.05f, z);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CaptureInteriorFrames()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            var game = GameBootstrap.Instance;
            var director = game.Director;
            if (director.House == null)
            {
                Assert.Ignore("Environment models are not committed: the interior is not staged.");
            }

            game.Ui.NewGameButton.onClick.Invoke();
            yield return Wait(0.3f);
            director.Do(LanternAction.Talk(LanternWitness.Bea));
            director.Dialogue.Skip();
            yield return Wait(0.3f);
            var camera = game.CameraRig.OutputCamera;
            var brain = Brain(camera);

            // 18: the treehouse route from the side yard, Pip on the ramp landing.
            game.Pip.Teleport(new Vector3(-12.45f, CaseRouteLayout.RampLandingY + 0.05f, 15.6f));
            yield return Wait(1.0f);
            brain.enabled = false;
            camera.transform.position = new Vector3(-16.5f, 6.2f, 3.6f);
            camera.transform.LookAt(new Vector3(-7.6f, 2.2f, 13.2f));
            yield return Shot("18_treehouse_route");
            brain.enabled = true;

            // 30: the exterior from the front yard: same street scale, the window cards lit, the attic window brightest.
            brain.enabled = false;
            camera.transform.position = new Vector3(5.6f, 2.3f, 1.6f);
            camera.transform.LookAt(new Vector3(-0.4f, 3.0f, 12.0f));
            director.Captions.Clear();
            yield return Shot("30_exterior_cards");
            brain.enabled = true;

            // 32: inside the treehouse cabin, looking toward the lookout bay (the short cabin boom).
            var cabinAt = InCabin(-0.45f, 0.5f);
            game.Pip.Teleport(cabinAt);
            Face(cabinAt, InCabin(-0.45f, 1.5f));
            yield return Wait(2.2f);
            Debug.Log("[InteriorCaptureTests] 32_cabin_inside: " + director.Framing.Shot);
            Assert.IsTrue(director.Framing.Active, "32: the cabin camera has the room");
            director.Captions.Clear();
            yield return Shot("32_cabin_inside");

            // 19: in by June's window (the page turns), then near June at her lookout (gameplay camera).
            var before = director.Lantern;
            yield return Cross(new Vector3(-4.3f, 2.55f, CaseRouteLayout.ExteriorWindowZ),
                new Vector3(-3.36f, 2.55f, CaseRouteLayout.ExteriorWindowZ));
            Assert.AreSame(before, director.Lantern, "19: climbing in records nothing; the child finds June herself");
            Assert.IsTrue(director.House.InteriorShown, "19: the interior is drawn");
            var june = LanternStage.JuneLookoutSpot;
            var pipAt = new Vector3(1.5f, CaseRouteLayout.LoftY + 0.05f, Ifz + 2.7f);
            game.Pip.Teleport(pipAt);
            // Look a little left of June, so she stands right of Pip in the shoulder view.
            Face(pipAt, new Vector3(june.X - 0.4f, june.Y, june.Z));
            yield return Wait(2.2f);
            Debug.Log("[InteriorCaptureTests] 19_attic_june: " + director.Framing.Shot);
            yield return Shot("19_attic_june");

            // 23: the hall facing the front door, which stays shut in this case.
            var hall = new Vector3(0f, 0.65f, Ifz + 2.4f);
            game.Pip.Teleport(hall);
            Face(hall, hall + Vector3.back);
            yield return Wait(2.0f);
            Assert.IsFalse(director.House.DoorOpen, "23: the front door stays shut");
            Debug.Log("[InteriorCaptureTests] 23_hall_door: " + director.Framing.Shot);
            yield return Shot("23_hall_door");

            // 29: halfway up the lower flight, going up along the west wall.
            float stairZ = Ifz + 4.2f;
            var stairAt = new Vector3(-2.85f, CaseRouteLayout.LowerFlightAt(stairZ) + 0.05f, stairZ);
            game.Pip.Teleport(stairAt);
            Face(stairAt, stairAt + Vector3.forward);
            yield return Wait(2.0f);
            Debug.Log("[InteriorCaptureTests] 29_stair: " + director.Framing.Shot);
            yield return Shot("29_stair");
        }
    }
}
