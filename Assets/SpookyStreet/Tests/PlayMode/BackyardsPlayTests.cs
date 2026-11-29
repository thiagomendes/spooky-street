using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.LivingStreet;
using SpookyStreet.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// The side alley and the backyards in the running game (docs/living-street-backyards.md): the pieces, colliders and
    /// swing are built and sorted into the lanes' culling; Pip walks the ground path from the west lane through the alley
    /// (the camera keeps its boom between the houses) and every yard gate to the east lane with the stick alone; every hop of
    /// the fence-top route lands where Core says with the jumps and the glide a child has; the tyre swings away when she runs
    /// into it; and the east lane goes only once the camera is in the west lane's bend, while the alley and the west yards go
    /// from the east lane.
    /// </summary>
    public class BackyardsPlayTests : InputTestFixture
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
            Assert.IsNotNull(Stage.Backyards, "and the backyards with it");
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
        public IEnumerator TheAlleyAndTheBackyardsAreBuiltWithTheirCollidersAndTheirSwing()
        {
            yield return StartGame();
            var yards = Stage.Backyards;
            Assert.AreEqual(BackyardsLayout.Colliders.Length, yards.Colliders.GetComponentsInChildren<BoxCollider>().Length, "every Core collider");
            foreach (var box in yards.Colliders.GetComponentsInChildren<BoxCollider>())
            {
                Assert.IsFalse(box.isTrigger, box.name);
            }

            if (GameBootstrap.Instance.Environment.UsesModels && Resources.Load<GameObject>(LaneHouseArt.Folder + "/" + BackyardsLayout.YardFence) != null)
            {
                Assert.IsTrue(yards.UsesModels);
                int own = 0;
                foreach (var p in BackyardsLayout.Placements)
                {
                    foreach (string m in BackyardsLayout.Models)
                    {
                        own += m == p.Model ? 1 : 0;
                    }
                }

                Assert.AreEqual(own, yards.Art.Count, "each of the backyards' own models");
                Assert.IsNotNull(yards.Swing, "the tyre swing's moving part");
                Assert.AreNotEqual(yards.StaticRoot, yards.Swing.parent, "the swing is not batched");
                Assert.Greater(yards.Spawned, BackyardsLayout.Panels.Count + BackyardsLayout.Stones.Length, "panels, stones and lawn");
                Debug.Log($"[BackyardsPlayTests] spawned {yards.Spawned}, art {yards.Art.Count}, renderers {yards.StaticRoot.GetComponentsInChildren<Renderer>().Length}");
            }

            // The pieces join the lanes' culling by x: the alley and the west yards with the west lane, the yards behind the
            // east lane with it.
            var culling = Stage.Culling;
            var alley = yards.StaticRoot.GetComponentsInChildren<Renderer>();
            int west = 0;
            int east = 0;
            foreach (var r in alley)
            {
                west += culling.Manages(r) && r.bounds.center.x < -EnvironmentLayout.BlockHalfX ? 1 : 0;
                east += culling.Manages(r) && r.bounds.center.x > EnvironmentLayout.BlockHalfX ? 1 : 0;
            }

            Assert.Greater(west, 10, "the alley's and the west yards' renderers cull with the west lane");
            Assert.Greater(east, 10, "the east yards' with the east lane");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator PipWalksFromTheWestLaneThroughTheAlleyAndEveryYardGateToTheEastLane()
        {
            yield return StartGame();
            var game = GameBootstrap.Instance;
            var pip = game.Pip;
            var path = BackyardsLayout.GroundPath;
            Place(new Vector3(path[0].X, 0.1f, path[0].Z), new Vector3(path[1].X, 0f, path[1].Z));
            yield return Wait(0.5f);
            int returns = pip.SafeReturns;
            float shortestBoom = float.MaxValue;
            for (int i = 1; i < path.Count; i++)
            {
                var target = new Vector3(path[i].X, 0f, path[i].Z);
                float limit = Time.time + 3f + Vector3.Distance(new Vector3(path[i - 1].X, 0f, path[i - 1].Z), target) / 2.5f;
                while (Time.time < limit)
                {
                    KeepPlaying();
                    var at = pip.transform.position;
                    var to = target - new Vector3(at.x, 0f, at.z);
                    if (to.magnitude < 0.45f)
                    {
                        break;
                    }

                    Steer(to);
                    if (BackyardsLayout.InAlley(at.x, at.z) && at.z < -6f && at.z > -12f)
                    {
                        shortestBoom = Mathf.Min(shortestBoom, game.CameraRig.Distance);
                    }

                    yield return null;
                }

                var p = pip.transform.position;
                float miss = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(target.x, target.z));
                Assert.Less(miss, 0.8f, $"Pip reaches waypoint {i} ({target.x}, {target.z}) on foot; she is at {p}");
                Assert.IsTrue(CollisionRules.InsideWalls(p.x, p.z, 0f), $"inside the walls at {p}");
            }

            StopSteering();
            yield return Wait(0.3f);
            Debug.Log($"[BackyardsPlayTests] ground path: Pip at {pip.transform.position}, shortest boom in the alley {shortestBoom:F2} m");
            Assert.IsTrue(LivingStreetLayout.InEastLane(pip.transform.position.x, pip.transform.position.z), "she ends on the east lane");
            Assert.AreEqual(returns, pip.SafeReturns, "never a fall");
            Assert.Greater(shortestBoom, 3.0f, "the camera keeps its boom in the alley (camera-safe)");
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator EveryHopOfTheFenceTopRouteLandsWithTheJumpsAndTheGlideAChildHas()
        {
            yield return StartGame();
            var pip = GameBootstrap.Instance.Pip;
            var failures = new List<string>();
            var stands = BackyardsLayout.Stands;
            for (int i = 0; i < BackyardsLayout.Hops.Count; i++)
            {
                var hop = BackyardsLayout.Hops[i];
                var to = stands[hop.To];
                float fromTop = hop.From >= 0 ? BackyardsLayout.StandTop(stands[hop.From], hop.TakeoffZ) : 0f;
                var start = new Vector3(hop.TakeoffX, fromTop + 0.05f, hop.TakeoffZ);
                var land = new Vector3(hop.LandX, BackyardsLayout.StandTop(to, hop.LandZ), hop.LandZ);
                Place(start, land);
                yield return Wait(0.5f);
                if (!pip.Grounded)
                {
                    failures.Add($"hop {i} ({to}): Pip does not stand at its take-off {start} (at {pip.transform.position})");
                    continue;
                }

                int returns = pip.SafeReturns;
                bool jump = hop.Move != HopMove.Walk;
                bool hold = hop.Move == HopMove.Held || hop.Move == HopMove.Glide;
                if (jump)
                {
                    Press(_keyboard.spaceKey, queueEventOnly: true);
                }

                float pressed = Time.time;
                bool left = !jump;
                float until = Time.time + 6f;
                float lowest = float.MaxValue;
                while (Time.time < until)
                {
                    KeepPlaying();
                    var at = pip.transform.position;
                    var flat = new Vector3(land.x - at.x, 0f, land.z - at.z);
                    if (flat.magnitude > 0.15f)
                    {
                        Steer(flat);
                    }
                    else
                    {
                        StopSteering();
                    }

                    if (jump && !hold && Time.time - pressed > 0.06f)
                    {
                        Release(_keyboard.spaceKey, queueEventOnly: true);
                        jump = false;
                    }

                    if (!pip.Grounded)
                    {
                        left = true;
                    }

                    if (left)
                    {
                        lowest = Mathf.Min(lowest, at.y);
                    }

                    if (left && pip.Grounded && (hop.Move != HopMove.Walk || flat.magnitude < 0.3f))
                    {
                        break;
                    }

                    yield return null;
                }

                StopSteering();
                if (hold)
                {
                    Release(_keyboard.spaceKey, queueEventOnly: true);
                }

                yield return Wait(0.3f);
                var end = pip.transform.position;
                float top = BackyardsLayout.StandTop(to, end.z);
                bool on = Mathf.Abs(end.y - top) < 0.2f && to.Contains(end.x, end.z, 0.4f) && pip.SafeReturns == returns;
                if (hop.Move == HopMove.Walk && lowest < top - 0.3f)
                {
                    on = false;
                }

                Debug.Log($"[BackyardsPlayTests] hop {i} {hop.Move} to {to}: Pip at {end} (top {top:F2}), {(on ? "on it" : "MISSED")}");
                if (!on)
                {
                    failures.Add($"hop {i} {hop.Move} to {to}: Pip ended at {end}, the top is {top:F2}");
                }
            }

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [UnityTest]
        [Timeout(150000)]
        public IEnumerator TheTyreSwingsAwayWhenPipRunsIntoItAndSettles()
        {
            yield return StartGame();
            var yards = Stage.Backyards;
            var tyre = BackyardsSet.TyreRest;
            Place(new Vector3(tyre.x - 2.6f, 0.1f, tyre.z), new Vector3(tyre.x + 3f, 0f, tyre.z));
            yield return Wait(0.6f);
            int pushes = yards.Motion.Pushes;
            float peak = 0f;
            float until = Time.time + 1.6f;
            while (Time.time < until)
            {
                KeepPlaying();
                Steer(Vector3.right);
                peak = Mathf.Max(peak, yards.Motion.Degrees);
                yield return null;
            }

            StopSteering();
            float settle = Time.time + 2f;
            while (Time.time < settle)
            {
                peak = Mathf.Max(peak, yards.Motion.Degrees);
                yield return null;
            }

            Debug.Log($"[BackyardsPlayTests] tyre: pushes {yards.Motion.Pushes - pushes}, peak {peak:F1} deg, swing {(yards.Swing != null ? yards.Swing.rotation.eulerAngles.ToString() : "none")}");
            Assert.Greater(yards.Motion.Pushes, pushes, "Pip's run pushed it");
            Assert.Greater(peak, 6f, "it swung away");
            Assert.LessOrEqual(peak, TyreSwing.MaxDegrees + 0.5f + TyreSwing.BreezeDegrees);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TheEastLaneGoesOnlyFromTheBendAndTheWestYardsFromTheEastLane()
        {
            yield return StartGame();
            var culling = Stage.Culling;
            // In the alley: nothing is culled.
            Place(new Vector3(BackyardsLayout.AlleyX, 0.1f, -9f), new Vector3(BackyardsLayout.AlleyX, 0f, -16f));
            yield return Wait(1.5f);
            Assert.AreEqual(StreetSector.Heart, culling.Viewer, "the alley is no lane end");
            Assert.AreEqual(0, culling.Culled);
            // In the backyards behind Pip's house: nothing either.
            Place(new Vector3(0f, 0.1f, -33f), new Vector3(-20f, 0f, -30f));
            yield return Wait(1.5f);
            Assert.AreEqual(StreetSector.Heart, culling.Viewer);
            Assert.AreEqual(0, culling.Culled, "the yards run the street's length: both ends may be in view");
            // From the bend the east lane and the east yards go.
            Place(new Vector3(-41f, 0.1f, 0.5f), new Vector3(-45f, 0f, 0.5f));
            yield return Wait(1.5f);
            Assert.AreEqual(StreetSector.WestLane, culling.Viewer, "the camera in the west lane's bend");
            Assert.AreEqual(culling.EastCount, culling.Culled, "the east lane culled as a whole, its yards with it");
            // From the east lane the west lane, the alley and the west yards go.
            Place(new Vector3(34f, 0.1f, 0f), new Vector3(40f, 0f, 0f));
            yield return Wait(1.5f);
            Assert.AreEqual(StreetSector.EastLane, culling.Viewer);
            Assert.AreEqual(culling.WestCount, culling.Culled, "the west lane culled as a whole, the alley and its yards with it");
            foreach (var r in Stage.Backyards.StaticRoot.GetComponentsInChildren<Renderer>())
            {
                if (r.bounds.center.x < -EnvironmentLayout.BlockHalfX - 1f)
                {
                    Assert.IsTrue(r.forceRenderingOff, r.name + " (west yards) culled from the east lane");
                }
            }
        }
    }
}
