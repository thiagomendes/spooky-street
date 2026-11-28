using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.World;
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
    /// Pip's family house behind the arrival porch in the running game (<see cref="PipHouseArt"/>): it stands at its
    /// placement facing the plaza, with its LOD group and its colliders, the middle south hedge module gave way to it, its
    /// deck walks on a safe footing; Pip, driven with the stick, walks from her porch to her front door and no further,
    /// the rails keep her on the deck, and the play camera behind her at the start keeps its full boom (the house is
    /// behind it and never shortens it).
    /// </summary>
    public class PipHouseTests : InputTestFixture
    {
        private Gamepad _pad;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            _pad = InputSystem.AddDevice<Gamepad>();
            Localizer.ResetForTests();
            CaseDirector.UseTemporarySaveDirectory();
        }

        private static IEnumerator StartGame()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            var game = GameBootstrap.Instance;
            Assert.IsNotNull(game, "scene did not create GameBootstrap");
            game.Ui.NewGameButton.onClick.Invoke();
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            if (game.Director.Cutscenes.Playing)
            {
                game.Director.Cutscenes.Player.SkipNow();
            }

            yield return Wait(0.5f);
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return null;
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

        private IEnumerator Run(Vector3 direction, float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                var dialogue = GameBootstrap.Instance.Director.Dialogue;
                if (dialogue.IsOpen)
                {
                    dialogue.Skip();
                }

                Steer(direction);
                yield return null;
            }

            StopSteering();
            yield return Wait(0.4f);
        }

        private static EnvironmentDressing Environment()
        {
            var env = GameBootstrap.Instance.Environment;
            if (!env.UsesModels || !env.PipHouseAvailable)
            {
                Assert.Ignore("Pip's house model is not committed.");
            }

            return env;
        }

        [UnityTest]
        public IEnumerator TheHouseStandsBehindThePorchFacingThePlaza()
        {
            yield return StartGame();
            var env = Environment();
            var house = env.PipHouse;
            Assert.IsNotNull(house, "Pip's house spawned");
            Assert.AreEqual(PipHouseArt.House, house.name);
            Assert.Less(Vector3.Distance(house.position, new Vector3(PipHouseArt.X, 0f, PipHouseArt.Z)), 0.01f);
            Assert.IsTrue(house.IsChildOf(env.Root));
            Assert.IsFalse(env.StreetRoot != null && house.IsChildOf(env.StreetRoot), "not statically batched (GPU-only meshes)");

            // Its front faces the plaza: the jack-o'-lantern by the door is on the porch side of the house's middle.
            var face = ModelKit.FindDeep(house, PipHouseArt.FaceGlow);
            Assert.IsNotNull(face, "the jack-o'-lantern's lit face");
            var faceBounds = face.GetComponent<Renderer>().bounds;
            Assert.That(faceBounds.center.z, Is.InRange(PipHouseArt.FrontZ, PipHouseArt.FrontZ + 0.9f), "by the front door");
            var lit = ModelKit.FindDeep(house, PipHouseArt.RoomGlow);
            Assert.IsNotNull(lit);
            Assert.IsTrue(lit.GetComponent<Renderer>().enabled, "the windows are lit");

            var group = house.GetComponentInChildren<LODGroup>(true);
            Assert.IsNotNull(group, "LOD group from the import rules");
            Assert.AreEqual(2, group.lodCount);

            // Its colliders (CollisionRules), and the deck's safe footing from the porch to the boundary wall.
            CollisionRules.TryGet(PipHouseArt.House, out var recipe);
            var holder = house.Find(ModelColliders.HolderName);
            Assert.IsNotNull(holder, "colliders");
            Assert.AreEqual(recipe.Parts.Length, holder.GetComponentsInChildren<BoxCollider>(true).Length);
            var footing = GameObject.Find(GreyboxBuilder.PorchBackName);
            Assert.IsNotNull(footing, "the deck's footing");
            Assert.AreEqual(LayerMask.NameToLayer(SafeGroundTracker.SafeGroundLayerName), footing.layer, "safe ground");
            var deck = footing.GetComponent<Collider>().bounds;
            Assert.AreEqual(PipHouseArt.Floor, deck.max.y, 0.01f);
            Assert.AreEqual(PipHouseArt.DeckFrontZ, deck.max.z, 0.01f);
            Assert.AreEqual(-CollisionRules.WallInnerHalfZ, deck.min.z, 0.01f);

            // The middle south hedge module gave way to the house (its greybox line too); the next modules stay.
            foreach (var t in env.StreetRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == EnvironmentLayout.BoundaryHedgeLong && Mathf.Abs(t.position.z + EnvironmentLayout.HedgeLineZ) < 0.1f)
                {
                    Assert.GreaterOrEqual(Mathf.Abs(t.position.x), EnvironmentLayout.HedgeLength - 0.01f, "no hedge where the house is");
                }
            }

            var west = GameObject.Find("Hedge_South");
            var east = GameObject.Find("Hedge_SouthEast");
            Assert.IsNotNull(west, "the south hedge line west of the house");
            Assert.IsNotNull(east, "the south hedge line east of the house");
            Assert.LessOrEqual(west.GetComponent<Collider>().bounds.max.x, -EnvironmentLayout.SouthGapHalfX + 0.01f);
            Assert.GreaterOrEqual(east.GetComponent<Collider>().bounds.min.x, EnvironmentLayout.SouthGapHalfX - 0.01f);
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator PipWalksFromHerPorchToHerDoorAndTheRailsKeepHerOnTheDeck()
        {
            yield return StartGame();
            Environment();
            var game = GameBootstrap.Instance;
            var pip = game.Pip;
            int returns = pip.SafeReturns;
            pip.Teleport(new Vector3(0f, 0.75f, -13.8f));
            yield return Wait(0.5f);

            yield return Run(Vector3.back, 3.5f);
            Vector3 at = pip.transform.position;
            Debug.Log($"[PipHouseTests] at the door: {at}");
            Assert.IsTrue(pip.Grounded, "standing on her deck");
            Assert.That(at.y, Is.InRange(PipHouseArt.Floor - 0.05f, PipHouseArt.Floor + 0.15f), "on the deck, not the lawn below");
            Assert.That(at.z, Is.InRange(-CollisionRules.WallInnerHalfZ, -17.2f), "right at her front door, and no further");
            Assert.Less(Mathf.Abs(at.x), 0.4f);

            pip.Teleport(new Vector3(0f, 0.75f, -16.2f));
            yield return Wait(0.4f);
            yield return Run(Vector3.right, 2.0f);
            at = pip.transform.position;
            Assert.Less(at.x, PipHouseArt.RailX - 0.2f, "the east rail stops her");
            Assert.That(at.y, Is.InRange(PipHouseArt.Floor - 0.05f, PipHouseArt.Floor + 0.15f), "still on the deck");

            pip.Teleport(new Vector3(0f, 0.75f, -16.2f));
            yield return Wait(0.4f);
            yield return Run(Vector3.left, 2.0f);
            at = pip.transform.position;
            Assert.Greater(at.x, -PipHouseArt.RailX + 0.2f, "the west rail stops her");
            Assert.That(at.y, Is.InRange(PipHouseArt.Floor - 0.05f, PipHouseArt.Floor + 0.15f), "still on the deck");

            // From the lawn beside the porch, the bed and the hedge close the way to the house's side.
            pip.Teleport(new Vector3(2.5f, 0.1f, -15.6f));
            yield return Wait(0.4f);
            yield return Run(Vector3.back, 2.5f);
            at = pip.transform.position;
            Assert.Greater(at.z, -CollisionRules.WallInnerHalfZ, "the bed and the wall keep her in the block");
            Assert.AreEqual(returns, pip.SafeReturns, "no fall back to safe ground");
        }

        [UnityTest]
        public IEnumerator ThePlayCameraBehindPipKeepsItsFullBoomOnHerPorch()
        {
            yield return StartGame();
            Environment();
            var game = GameBootstrap.Instance;
            game.Pip.Teleport(GreyboxBuilder.ArrivalSpawn);
            game.Pip.transform.rotation = Quaternion.identity;
            game.CameraRig.Orbit.RequestRecenter();
            yield return Wait(2.0f);
            var eye = game.CameraRig.OutputCamera.transform.position;
            Debug.Log($"[PipHouseTests] play camera at {eye}, boom {game.CameraRig.Distance:F2}");
            Assert.Greater(game.CameraRig.Distance, 3.5f, "the house never shortens the boom behind Pip at the start");
            Assert.IsFalse(PipHouseArt.Contains(eye.x, eye.y, eye.z, 0.2f), "the camera is in front of the house");
        }
    }
}
