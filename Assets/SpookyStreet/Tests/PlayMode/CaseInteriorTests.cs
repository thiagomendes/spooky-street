using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Flow;
using SpookyStreet.Core.World;
using SpookyStreet.Localization;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Lines = SpookyStreet.Core.Localization.LocalizationKeys.CaseLines;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// S002 interior wiring with house v3 in the scene: the treehouse route and the house are walkable with real
    /// colliders (MAP-01) and each leg ends in a threshold that carries Pip, under the paper page-turn, into the
    /// separate interior and back out (D24.1); a round trip through both thresholds never double-triggers. The knocks
    /// playthroughs retired with that case (D36); the lantern case's routes and resumes are LanternCasePlayTests. Every test runs against a fresh save folder.
    /// </summary>
    public class CaseInteriorTests : InputTestFixture
    {
        private const string SceneName = "LanternLane";
        private const float Ifz = CaseRouteLayout.InteriorFrontZ;

        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            Localizer.ResetForTests();
            CaseDirector.UseTemporarySaveDirectory();
            AmbientMotion.ReducedMotion = false;
        }

        public override void TearDown()
        {
            AmbientMotion.ReducedMotion = false;
            base.TearDown();
        }

        private static GameBootstrap Game => GameBootstrap.Instance;

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static IEnumerator LoadGame()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            Assert.IsNotNull(GameBootstrap.Instance, "scene did not create GameBootstrap");
        }

        private static IEnumerator StartGame()
        {
            yield return LoadGame();
            if (Game.Environment == null || !Game.Environment.UsesModels)
            {
                Assert.Ignore("Environment models are not committed: the interior is not staged.");
            }

            Assert.IsNotNull(Director.House, "the interior stage is built with the models");
            Assert.IsNotNull(Director.Travel, "the thresholds are wired with the models");
            Game.Ui.NewGameButton.onClick.Invoke();
            yield return Frames(10);
            Assert.AreEqual(GameState.Playing, Game.Flow.State);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return null;
            }
        }

        private IEnumerator Tap(KeyControl key)
        {
            Press(key, queueEventOnly: true);
            yield return null;
            yield return null;
            Release(key, queueEventOnly: true);
            yield return null;
        }

        private static Vector3 At(StagePoint p) => new Vector3(p.X, p.Y, p.Z);

        private static Vector3 Arrival(ThresholdEnd end) => new Vector3(end.ArriveX, end.ArriveY, end.ArriveZ);

        private static bool PipInside => CaseRouteLayout.Inside(Game.Pip.transform.position.x, Game.Pip.transform.position.z);

        private IEnumerator SkipDialogue()
        {
            if (Director.Dialogue.IsOpen)
            {
                Director.Dialogue.Skip();
            }

            yield return Wait(0.4f);
        }

        /// <summary>
        /// Stands Pip just clear of <paramref name="exit"/>'s zone (so the tracker is armed), steps into it and waits for
        /// the page-turn to finish. Asserts one crossing, input held during it, and Pip at the paired arrival point.
        /// </summary>
        private static IEnumerator Cross(ThresholdEnd exit, Vector3 approach, Vector3 inZone)
        {
            var travel = Director.Travel;
            int before = travel.Crossings;
            Game.Pip.Teleport(approach + Vector3.up * 0.05f);
            yield return Wait(0.8f);
            Assert.IsTrue(travel.Tracker.Armed, $"armed before {exit}");
            Game.Pip.Teleport(inZone + Vector3.up * 0.05f);
            float until = Time.time + 1f;
            while (!travel.Active && Time.time < until)
            {
                yield return null;
            }

            Assert.IsTrue(travel.Active, $"the page turns at {exit}");
            yield return null;
            Assert.IsFalse(Game.Controls.GameplayEnabled, "input is ignored during the page-turn");
            until = Time.time + 2f;
            while (travel.Active && Time.time < until)
            {
                yield return null;
            }

            Assert.IsFalse(travel.Active, "the page-turn ends");
            yield return Frames(3);
            Assert.AreEqual(before + 1, travel.Crossings, $"exactly one crossing at {exit}");
            Assert.IsTrue(Game.Controls.GameplayEnabled || Director.ModalOpen, "control is back after the page-turn");
            var arrive = Thresholds.Pair(exit);
            Vector3 pip = Game.Pip.transform.position;
            Assert.Less(new Vector2(pip.x - arrive.ArriveX, pip.z - arrive.ArriveZ).magnitude, 0.3f,
                $"Pip arrives at {arrive} ({pip})");
            Assert.AreEqual(arrive.Inside, PipInside, "on the arrival's side of the walls");
        }

        /// <summary>From the bridge end in by June's window (the crossing reports EnterAttic on arrival).</summary>
        private static IEnumerator EnterByWindow()
        {
            yield return Cross(Thresholds.DormerOutside,
                new Vector3(-4.3f, 2.5f, CaseRouteLayout.ExteriorWindowZ),
                new Vector3(-3.36f, 2.5f, CaseRouteLayout.ExteriorWindowZ));
            yield return Frames(3);
        }

        private static IEnumerator OutByTheDoor()
        {
            yield return Cross(Thresholds.DoorInside, new Vector3(0f, CaseRouteLayout.FloorY, Ifz + 1.0f),
                new Vector3(0f, CaseRouteLayout.FloorY, Ifz + 0.05f));
        }

        // ---------------------------------------------------------------------------------------------- MAP-01

        /// <summary>
        /// Drives Pip's CharacterController (motor off) along each leg of the mandatory route with gravity, as a walk at
        /// a steady pace with no jump: every waypoint is reached at its height, and each leg's end crosses its threshold
        /// to the next leg's start.
        /// </summary>
        [UnityTest]
        [Timeout(150000)]
        public IEnumerator MandatoryRouteIsWalkableWithTheAuthoredColliders()
        {
            yield return StartGame();
            // The lantern intro first, so no conversation holds the thresholds while Pip walks.
            yield return Wait(0.3f);
            yield return SkipDialogue();
            Director.House.SetDoor(true);
            var pip = Game.Pip;
            var controller = pip.GetComponent<CharacterController>();
            var legs = CaseRouteLayout.MandatoryLegs;
            var first = legs[0].Points[0];
            pip.Teleport(new Vector3(first.X, first.Y + 0.05f, first.Z));
            pip.enabled = false;
            yield return Wait(0.6f);
            float vy = 0f;
            int crossings = Director.Travel.Crossings;
            foreach (var leg in legs)
            {
                var route = leg.Points;
                Vector3 start = pip.transform.position;
                Assert.Less(new Vector2(start.x - route[0].X, start.z - route[0].Z).magnitude, 0.3f,
                    $"{leg.Name} starts at {route[0]} (Pip at {start})");
                for (int i = 1; i < route.Length; i++)
                {
                    var goal = new Vector3(route[i].X, route[i].Y, route[i].Z);
                    float limit = Time.time + 8f;
                    while (Time.time < limit && !Director.Travel.Active)
                    {
                        float dt = Mathf.Min(Time.deltaTime, 0.05f);
                        Vector3 to = goal - pip.transform.position;
                        to.y = 0f;
                        if (to.magnitude < 0.12f)
                        {
                            break;
                        }

                        vy = controller.isGrounded ? -2f : vy - 9.8f * dt;
                        Vector3 step = to.normalized * Mathf.Min(to.magnitude, 3f * dt);
                        controller.Move(new Vector3(step.x, vy * dt, step.z));
                        yield return null;
                    }

                    if (Director.Travel.Active)
                    {
                        Assert.AreEqual(route.Length - 1, i, $"{leg.Name}: crossed early, before {route[i]}");
                        break;
                    }

                    Vector3 at = pip.transform.position;
                    Assert.Less(new Vector2(at.x - goal.x, at.z - goal.z).magnitude, 0.3f, $"stuck before {route[i]} at {at}");
                    Assert.AreEqual(goal.y, at.y, 0.3f, $"wrong height at {route[i]}");
                }

                if (leg.Exit == ThresholdId.None)
                {
                    continue;
                }

                float until = Time.time + 3f;
                while ((Director.Travel.Active || Director.Travel.Crossings == crossings) && Time.time < until)
                {
                    yield return null;
                }

                Assert.AreEqual(crossings + 1, Director.Travel.Crossings, $"{leg.Name} ends through {leg.Exit}");
                crossings = Director.Travel.Crossings;
                vy = 0f;
                yield return Wait(0.3f);
            }

            pip.enabled = true;
            Assert.IsFalse(PipInside, "the route ends on the porch");
        }

        [UnityTest]
        public IEnumerator SkilledAscentSurfacesHoldPip()
        {
            yield return StartGame();
            foreach (var point in CaseRouteLayout.SkilledAscent)
            {
                Game.Pip.Teleport(new Vector3(point.X, point.Y + 0.4f, point.Z));
                yield return Wait(0.6f);
                Vector3 at = Game.Pip.transform.position;
                Assert.IsTrue(Game.Pip.Grounded, point + " holds Pip");
                // On the awning slope the capsule rests a little above the surface under its centre.
                Assert.AreEqual(point.Y, at.y, 0.2f, point + " height");
            }
        }

        // CASE-01: the knocks playthroughs (canonical, attic-first with an early crank, reload after the window entry)
        // retired with the knocks case (D36); the lantern case's routes and resumes are LanternCasePlayTests.

        // ------------------------------------------------------------------------------------------- thresholds

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator ThresholdRoundTripNeverDoubleTriggers()
        {
            yield return StartGame();
            var travel = Director.Travel;
            var house = Director.House;
            var before = Director.Lantern;

            // In by the window, then stand still at the arrival point: nothing more happens.
            yield return EnterByWindow();
            Assert.AreEqual(1, travel.Crossings);
            Assert.AreSame(before, Director.Lantern, "the loft's way in records no fact in the lantern case");
            yield return Wait(1.5f);
            Assert.AreEqual(1, travel.Crossings, "no bounce back from the arrival point");
            Assert.IsTrue(house.InteriorShown);

            // Back out by the window: Pip arrives on the bridge, the rooms stop drawing.
            yield return Cross(Thresholds.DormerInside, Arrival(Thresholds.DormerInside),
                new Vector3(-3.45f, CaseRouteLayout.LoftY, CaseRouteLayout.InnerWindowZ));
            Assert.AreEqual(2, travel.Crossings);
            yield return Frames(3);
            Assert.IsFalse(house.InteriorShown, "on the bridge the rooms are not drawn");
            Vector3 lens = Game.CameraRig.OutputCamera.transform.position;
            Assert.IsFalse(CaseRouteLayout.Inside(lens.x, lens.z), "the lens cut back out to the street");

            // The owl house's front door stays shut in the lantern case: standing in its doorway crosses nothing.
            Game.Pip.Teleport(new Vector3(0f, 0.65f, CaseRouteLayout.FrontZ - 1.4f));
            yield return Wait(0.8f);
            Game.Pip.Teleport(new Vector3(0.05f, 0.65f, CaseRouteLayout.FrontZ - 0.3f));
            yield return Wait(0.8f);
            Assert.AreEqual(2, travel.Crossings, "the shut door is no way in");
            Assert.IsFalse(travel.Active);

            // Once open, the door works both ways (step back first, so the open doorway is walked into).
            Game.Pip.Teleport(new Vector3(0f, 0.65f, CaseRouteLayout.FrontZ - 1.4f));
            yield return Wait(0.3f);
            house.SetDoor(true);
            yield return Cross(Thresholds.DoorOutside, new Vector3(0f, 0.6f, CaseRouteLayout.FrontZ - 1.4f),
                new Vector3(0.05f, 0.6f, CaseRouteLayout.FrontZ - 0.3f));
            Assert.AreEqual(3, travel.Crossings);
            Assert.IsTrue(house.InteriorShown);
            yield return OutByTheDoor();
            Assert.AreEqual(4, travel.Crossings);

            // Reduced motion: the same crossing as a quick fade.
            AmbientMotion.ReducedMotion = true;
            float started = Time.time;
            yield return Cross(Thresholds.DoorOutside, new Vector3(0f, 0.6f, CaseRouteLayout.FrontZ - 1.4f),
                new Vector3(0.05f, 0.6f, CaseRouteLayout.FrontZ - 0.3f));
            Assert.IsTrue(travel.Wipe.ReducedMotion, "reduced motion fades instead of turning the page");
            Assert.AreEqual(5, travel.Crossings);
            AmbientMotion.ReducedMotion = false;
            Assert.Greater(Time.time - started, 0f);
        }
    }
}
