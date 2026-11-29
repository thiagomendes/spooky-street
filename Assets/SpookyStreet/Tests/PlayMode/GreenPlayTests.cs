using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.LivingStreet;
using SpookyStreet.Localization;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// The Green in the running game (docs/living-street-green.md): its pieces and colliders are built, the apple tub stays
    /// out of the batch with its six apples, everything culls with the east lane; Pip walks with the stick from the east lane
    /// along the path to the park gate, which holds her (the gate and the railings are solid); she climbs onto the low wall
    /// with a tap jump and walks along it; the closed sky surrounds the Green (the dome is the merged sky mesh).
    /// </summary>
    public class GreenPlayTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private Gamepad _pad;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _pad = InputSystem.AddDevice<Gamepad>();
            Localizer.ResetForTests();
            CaseDirector.UseTemporarySaveDirectory();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            base.TearDown();
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static LivingStreetStage Stage => Director.Living;

        private static IEnumerator StartGame()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            Assert.IsNotNull(GameBootstrap.Instance);
            GameBootstrap.Instance.Ui.NewGameButton.onClick.Invoke();
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            Assert.IsNotNull(Stage, "the living street is built with the case");
            Assert.IsNotNull(Stage.Green, "and the Green with it");
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                KeepPlaying();
                yield return null;
            }
        }

        private static void KeepPlaying()
        {
            if (Director.Dialogue.IsOpen)
            {
                Director.Dialogue.Skip();
            }
        }

        private void Steer(Vector3 direction)
        {
            var camera = GameBootstrap.Instance.CameraRig.OutputCamera.transform;
            Vector3 forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            direction.y = 0f;
            var stick = direction.sqrMagnitude > 1e-6f ? new Vector2(Vector3.Dot(direction.normalized, right), Vector3.Dot(direction.normalized, forward)) : Vector2.zero;
            Set(_pad.leftStick, stick.sqrMagnitude > 1e-4f ? stick.normalized : Vector2.zero);
        }

        private void StopSteering() => Set(_pad.leftStick, Vector2.zero);

        private static void Place(Vector3 at, Vector3 lookAt)
        {
            var pip = GameBootstrap.Instance.Pip;
            pip.Teleport(at);
            Vector3 to = lookAt - at;
            to.y = 0f;
            pip.transform.rotation = Quaternion.LookRotation(to, Vector3.up);
            GameBootstrap.Instance.CameraRig.Orbit.RequestRecenter();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TheGreenIsBuiltWithItsCollidersItsTubOutsideTheBatchAndCullsWithTheEastLane()
        {
            yield return StartGame();
            var green = Stage.Green;
            Assert.AreEqual(GreenLayout.Colliders.Length, green.Colliders.GetComponentsInChildren<BoxCollider>().Length, "every Core collider");
            if (GameBootstrap.Instance.Environment.UsesModels && Resources.Load<GameObject>(LaneHouseArt.Folder + "/" + GreenLayout.GreenWall) != null)
            {
                Assert.IsTrue(green.UsesModels);
                int own = 0;
                foreach (var p in GreenLayout.Placements)
                {
                    foreach (string m in GreenLayout.Models)
                    {
                        own += m == p.Model ? 1 : 0;
                    }
                }

                Assert.AreEqual(own, green.Art.Count, "each of the Green's own models");
                Assert.GreaterOrEqual(green.Spawned, GreenLayout.Placements.Length + GreenLayout.RailingPieces.Count + GreenLayout.LawnTiles.Length,
                    "every placement, railing piece and lawn tile");
                Assert.IsNotNull(green.Board, "the photo board");
                Assert.IsNotNull(green.Gate, "the park gate");
                Assert.IsNotNull(green.Tub, "the apple tub");
                Assert.AreNotEqual(green.StaticRoot, green.Tub.parent, "the tub is not batched: its apples can move later");
                Assert.AreEqual(GreenLayout.Apples, green.Apples.Count, "six apples, each its own child");
                foreach (var apple in green.Apples)
                {
                    var p = apple.position;
                    Assert.AreEqual(GreenLayout.WaterY + 0.02f, p.y, 0.06f, apple.name + " floats on the water");
                    Assert.Less(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(GreenLayout.TubX, GreenLayout.TubZ)), GreenLayout.TubRadius,
                        apple.name + " in the tub");
                }

                Debug.Log($"[GreenPlayTests] spawned {green.Spawned}, art {green.Art.Count}, renderers {green.GetComponentsInChildren<Renderer>().Length}");
            }

            // Everything culls with the east lane.
            var culling = Stage.Culling;
            int managed = 0;
            foreach (var r in green.GetComponentsInChildren<Renderer>())
            {
                managed += culling.Manages(r) ? 1 : 0;
            }

            Assert.AreEqual(green.GetComponentsInChildren<Renderer>().Length, managed, "every renderer of the Green culls with the east lane");
            Place(new Vector3(-41f, 0.1f, 0.5f), new Vector3(-45f, 0f, 0.5f));
            yield return Wait(1.5f);
            Assert.AreEqual(StreetSector.WestLane, culling.Viewer);
            foreach (var r in green.GetComponentsInChildren<Renderer>())
            {
                Assert.IsTrue(r.forceRenderingOff, r.name + " is culled from the west lane's bend");
            }

            // The sky the game draws is the merged sky (the dome and the Green's bulge).
            var dome = GameObject.Find(GreyboxBuilder.SkyDomeName);
            Assert.IsNotNull(dome);
            var bounds = dome.GetComponent<MeshFilter>().sharedMesh.bounds;
            Assert.Greater(dome.transform.TransformPoint(bounds.max).x, SkyModel.BulgeCentreX + SkyModel.BulgeRadius - 1f, "the sky reaches over Hollow Park");
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator PipWalksFromTheEastLaneAlongThePathToTheGateWhichHoldsHer()
        {
            yield return StartGame();
            var pip = GameBootstrap.Instance.Pip;
            Place(new Vector3(40f, 0.1f, 0f), new Vector3(60f, 0f, 0f));
            yield return Wait(0.5f);
            int returns = pip.SafeReturns;
            var target = new Vector3(GreenLayout.RailingX + 3f, 0f, GreenLayout.GateZ); // beyond the gate: she must stop at it
            float until = Time.time + 14f;
            float furthest = 0f;
            while (Time.time < until)
            {
                KeepPlaying();
                var at = pip.transform.position;
                Steer(target - new Vector3(at.x, 0f, at.z));
                furthest = Mathf.Max(furthest, at.x);
                yield return null;
            }

            StopSteering();
            yield return Wait(0.3f);
            var end = pip.transform.position;
            Debug.Log($"[GreenPlayTests] walked to the gate: Pip at {end}, furthest x {furthest:F2}");
            Assert.Greater(end.x, GreenLayout.RailingX - 1.0f, "she walked the whole path to the gate");
            Assert.Less(furthest, GreenLayout.RailingX - 0.1f, "the shut gate holds her");
            Assert.AreEqual(returns, pip.SafeReturns, "no fall on the way");
            Assert.Less(end.y, 0.3f, "on the path");

            // A chain jump at the railings beside the gate does not carry her over either.
            Place(new Vector3(GreenLayout.RailingX - 1.2f, 0.1f, 6f), new Vector3(GreenLayout.RailingX + 3f, 0f, 6f));
            yield return Wait(0.4f);
            for (int k = 0; k < 3; k++)
            {
                Press(_keyboard.spaceKey, queueEventOnly: true);
                float t = Time.time + 0.45f;
                while (Time.time < t)
                {
                    Steer(Vector3.right);
                    yield return null;
                }

                Release(_keyboard.spaceKey, queueEventOnly: true);
                yield return Wait(0.15f);
            }

            StopSteering();
            yield return Wait(1.0f);
            Assert.Less(pip.transform.position.x, GreenLayout.EastWallX, "the railings and the wall behind them hold her");
            Assert.IsTrue(CollisionRules.InsideWalls(pip.transform.position.x, pip.transform.position.z, 0f));
        }

        [UnityTest]
        [Timeout(150000)]
        public IEnumerator PipClimbsOntoTheLowWallWithATapJumpAndWalksAlongIt()
        {
            yield return StartGame();
            var pip = GameBootstrap.Instance.Pip;
            float x = 55.5f;
            Place(new Vector3(x, 0.1f, GreenLayout.WallZ - 1.4f), new Vector3(x, 0f, GreenLayout.WallZ + 2f));
            yield return Wait(0.5f);
            int returns = pip.SafeReturns;
            Press(_keyboard.spaceKey, queueEventOnly: true);
            float pressed = Time.time;
            bool released = false;
            float until = Time.time + 2.5f;
            while (Time.time < until)
            {
                KeepPlaying();
                var at = pip.transform.position;
                var flat = new Vector3(x - at.x, 0f, GreenLayout.WallZ - at.z);
                if (flat.magnitude > 0.12f)
                {
                    Steer(flat);
                }
                else
                {
                    StopSteering();
                }

                if (!released && Time.time - pressed > 0.06f)
                {
                    Release(_keyboard.spaceKey, queueEventOnly: true);
                    released = true;
                }

                yield return null;
            }

            StopSteering();
            yield return Wait(0.4f);
            var on = pip.transform.position;
            Debug.Log($"[GreenPlayTests] on the low wall: Pip at {on}");
            Assert.AreEqual(GreenLayout.WallTop, on.y, 0.12f, "she stands on the wall's cap");
            Assert.Less(Mathf.Abs(on.z - GreenLayout.WallZ), GreenLayout.WallHalfDepth + 0.15f);

            // Along the wall's top toward its east end, staying up.
            float lowest = float.MaxValue;
            until = Time.time + 2.0f;
            while (Time.time < until)
            {
                KeepPlaying();
                Steer(Vector3.right);
                lowest = Mathf.Min(lowest, pip.transform.position.y);
                yield return null;
            }

            StopSteering();
            yield return Wait(0.3f);
            Assert.Greater(pip.transform.position.x, x + 1.5f, "she walked along it");
            Assert.Greater(lowest, GreenLayout.WallTop - 0.15f, "without falling off");
            Assert.AreEqual(returns, pip.SafeReturns);
        }
    }
}
