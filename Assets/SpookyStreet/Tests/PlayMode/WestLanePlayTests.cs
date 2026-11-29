using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.LivingStreet;
using SpookyStreet.Localization;
using SpookyStreet.Player;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// The west lane in the running game (docs/living-street-west-lane.md): the bend's stonework, colliders and the two
    /// Bramble Row grown-ups are there; Pip runs from the heart through the west gap, up the ramp and the steps to the
    /// cider table, and no run, chain jump or glide gets her past the table (or out of the lane); a west door opens on the
    /// third ring and hands her a treat; and a lane end is culled as a whole while the camera stands in the other lane.
    /// </summary>
    public class WestLanePlayTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private Gamepad _pad;
        private bool _jumpDown;
        private float _jumpPressedAt;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _pad = InputSystem.AddDevice<Gamepad>();
            Localizer.ResetForTests();
            CaseDirector.UseTemporarySaveDirectory();
            _jumpDown = false;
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
            var dialogue = Director.Dialogue;
            if (dialogue.IsOpen)
            {
                dialogue.Skip();
            }
        }

        private void Steer(Vector3 direction)
        {
            var camera = GameBootstrap.Instance.CameraRig.OutputCamera.transform;
            Vector3 forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            direction.y = 0f;
            direction.Normalize();
            var stick = new Vector2(Vector3.Dot(direction, right), Vector3.Dot(direction, forward));
            Set(_pad.leftStick, stick.sqrMagnitude > 1e-4f ? stick.normalized : Vector2.zero);
        }

        private void StopSteering() => Set(_pad.leftStick, Vector2.zero);

        private void JumpEveryLanding(PipMotor pip)
        {
            if (pip.Grounded && !_jumpDown)
            {
                Press(_keyboard.spaceKey, queueEventOnly: true);
                _jumpDown = true;
                _jumpPressedAt = Time.time;
            }
            else if (pip.Grounded && _jumpDown && Time.time - _jumpPressedAt > 0.2f)
            {
                Release(_keyboard.spaceKey, queueEventOnly: true);
                _jumpDown = false;
            }
        }

        private void ReleaseJump()
        {
            if (_jumpDown)
            {
                Release(_keyboard.spaceKey, queueEventOnly: true);
                _jumpDown = false;
            }
        }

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
        public IEnumerator TheBendStandsItsStoneworkCollidersAndBrambleRowsGrownUps()
        {
            yield return StartGame();
            var set = Stage.Set;
            Assert.IsNotNull(set.BendColliders);
            Assert.AreEqual(WestLaneLayout.Colliders.Length, set.BendColliders.GetComponentsInChildren<BoxCollider>().Length,
                "every Core collider of the bend is built");
            foreach (var box in set.BendColliders.GetComponentsInChildren<BoxCollider>())
            {
                Assert.IsFalse(box.isTrigger, box.name + ": solid");
            }

            if (GameBootstrap.Instance.Environment.UsesModels &&
                Resources.Load<GameObject>(LaneHouseArt.Folder + "/" + WestLaneLayout.BendSteps) != null)
            {
                Assert.AreEqual(3, set.BendArt.Count, "the steps, the cider table and Bramble Row's skyline");
                foreach (var art in set.BendArt)
                {
                    Assert.AreEqual(set.StaticRoot, art.parent, art.name + ": culled with the lane's static root");
                }
            }

            Assert.AreEqual(WestLaneLayout.Chatters.Count, set.Chatters.Count, "the two Bramble Row grown-ups");
            for (int i = 0; i < set.Chatters.Count; i++)
            {
                var body = set.Chatters[i];
                var (x, z, _, recipe) = WestLaneLayout.Chatters[i];
                Assert.AreEqual(x, body.Root.position.x, 1e-3f);
                Assert.AreEqual(z, body.Root.position.z, 1e-3f);
                Assert.AreEqual(WestLaneLayout.LandingY, body.Root.position.y, 1e-3f, recipe + " stands on the landing");
                if (Resources.Load<GameObject>(SpookyStreet.Core.Crowd.CrowdKit.Folder + "/" + SpookyStreet.Core.Crowd.CrowdKit.NeighbourWestModel) != null)
                {
                    Assert.IsTrue(body.IsKit, recipe + ": a crowd kit body");
                    Assert.AreEqual(recipe, body.KitId);
                }
            }

            // The sectors: the lanes' renderers are sorted out of the heart's.
            Assert.Greater(Stage.Culling.EastCount, 10, "the east lane's renderers");
            Assert.Greater(Stage.Culling.WestCount, 10, "the west lane's renderers");
            yield return null;
        }

        [UnityTest]
        [Timeout(150000)]
        public IEnumerator PipRunsThroughTheGapAndUpTheStepsToTheCiderTableButNoFurther()
        {
            yield return StartGame();
            var game = GameBootstrap.Instance;
            var pip = game.Pip;

            // Through the west gap: from the plaza's west edge to the lane, the stick held west.
            Place(new Vector3(-17f, 0.1f, -0.4f), new Vector3(-30f, 0f, -0.4f));
            yield return Wait(0.4f);
            float until = Time.time + 4f;
            while (Time.time < until && pip.transform.position.x > -27f)
            {
                KeepPlaying();
                Steer(Vector3.left);
                yield return null;
            }

            StopSteering();
            Debug.Log($"[WestLanePlayTests] through the gap: Pip at {pip.transform.position}");
            Assert.Less(pip.transform.position.x, -24f, "Pip runs through the hedge gap into the west lane");

            // Up the ramp and the steps to the landing: the stick held north from the ramp's foot.
            Place(new Vector3(WestLaneLayout.StepsX, 0.1f, 3.6f), new Vector3(WestLaneLayout.StepsX, 0f, 14f));
            yield return Wait(0.4f);
            until = Time.time + 6f;
            while (Time.time < until && pip.transform.position.z < WestLaneLayout.TableViewZ)
            {
                KeepPlaying();
                Steer(Vector3.forward);
                yield return null;
            }

            StopSteering();
            yield return Wait(0.4f);
            Vector3 top = pip.transform.position;
            Debug.Log($"[WestLanePlayTests] up the steps: Pip at {top}, grounded {pip.Grounded}");
            Assert.Greater(top.z, WestLaneLayout.StepsEndZ, "Pip climbs the steps");
            Assert.AreEqual(WestLaneLayout.LandingY, top.y, 0.15f, "and stands on the landing");
            Assert.IsTrue(pip.Grounded);

            // The cider table closes the way: running, chain-jumping and gliding north from the landing gets her no further.
            int returns = pip.SafeReturns;
            float farthest = top.z;
            until = Time.time + 6f;
            while (Time.time < until)
            {
                KeepPlaying();
                Steer(Vector3.forward);
                JumpEveryLanding(pip);
                yield return null;
                farthest = Mathf.Max(farthest, pip.transform.position.z);
            }

            StopSteering();
            ReleaseJump();
            yield return Wait(1.5f);
            Debug.Log($"[WestLanePlayTests] against the table: farthest z {farthest:F2} (wall {WestLaneLayout.TableWallZ:F2}), end {pip.transform.position}");
            Assert.Less(farthest, WestLaneLayout.TableWallZ, "nothing past the cider table");
            Assert.IsTrue(CollisionRules.InsideWalls(pip.transform.position.x, pip.transform.position.z, 0.2f), "still in the lane");
            Assert.AreEqual(returns, pip.SafeReturns, "no safe-ground return");
        }

        [UnityTest]
        [Timeout(150000)]
        public IEnumerator AWestDoorOpensOnTheThirdRingAndHandsPipHerTreat()
        {
            yield return StartGame();
            var cedar = LivingStreetLayout.Door(LivingStreetLayout.Cedar);
            Place(new Vector3(cedar.StandX, 0.1f, cedar.StandZ + 0.3f), new Vector3(cedar.DoorX, 1f, cedar.DoorZ));
            Time.timeScale = 4f;
            float free = Time.realtimeSinceStartup + 40f;
            while (!Stage.Doors.CanRing(cedar.Id, Ringer.Pip) && Time.realtimeSinceStartup < free)
            {
                KeepPlaying();
                yield return null;
            }

            Time.timeScale = 1f;
            Assert.IsTrue(Stage.Doors.CanRing(cedar.Id, Ringer.Pip), "the cedar house's door is free to ring");
            yield return Wait(0.3f);
            Assert.IsTrue(Director.Targets.ExtraActive, "the bell is the Use target at the foot of the steps");
            for (int r = 0; r < NeighbourDoors.RingsToOpen; r++)
            {
                Assert.IsTrue(Stage.Ring(cedar), "ring " + (r + 1));
                yield return Wait(r < NeighbourDoors.RingsToOpen - 1 ? NeighbourDoors.RingBeat + 0.1f : 0.1f);
            }

            int treats = Stage.TreatsReceived;
            float until = Time.time + 10f;
            while (Time.time < until && Stage.TreatsReceived == treats)
            {
                KeepPlaying();
                yield return null;
            }

            Assert.AreEqual(treats + 1, Stage.TreatsReceived, "one treat for Pip");
            Assert.AreEqual(1, Stage.State.Visits(cedar.Id), "the visit is remembered");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator ALaneEndIsCulledAsAWholeWhileTheCameraStandsInTheOtherLane()
        {
            yield return StartGame();
            var culling = Stage.Culling;
            // Backyards build: the west lane culls the east lane from its bend (just past the gap it stays drawn).
            Place(new Vector3(-41f, 0.1f, 0.5f), new Vector3(-45f, 0f, 0.5f));
            yield return Wait(1.5f);
            Assert.AreEqual(StreetSector.WestLane, culling.Viewer, "the camera follows Pip into the west lane's bend");
            Assert.AreEqual(culling.EastCount, culling.Culled, "the east lane is culled as a whole");
            int eastWalkersDrawn = 0;
            foreach (var body in Stage.Crowd.Bodies)
            {
                if (body.Root.position.x > EnvironmentLayout.BlockHalfX && body.Drawn)
                {
                    eastWalkersDrawn++;
                }
            }

            Assert.AreEqual(0, eastWalkersDrawn, "and its walkers");

            Place(new Vector3(0f, 0.1f, -4f), new Vector3(0f, 0f, 5f));
            yield return Wait(1.5f);
            Assert.AreEqual(StreetSector.Heart, culling.Viewer);
            Assert.AreEqual(0, culling.Culled, "from the heart nothing is culled by sector");

            Place(new Vector3(34f, 0.1f, 0f), new Vector3(40f, 0f, 0f));
            yield return Wait(1.5f);
            Assert.AreEqual(StreetSector.EastLane, culling.Viewer);
            Assert.AreEqual(culling.WestCount, culling.Culled, "the west lane is culled as a whole");
        }
    }
}
