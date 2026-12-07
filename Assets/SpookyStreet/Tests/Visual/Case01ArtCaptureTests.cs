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
    /// Case 01's new objects in the game's light (docs/case01-lantern-art.md), before the world wiring places them:
    /// this test spawns them itself through <see cref="ModelKit"/> at <see cref="Case01Art"/>'s proposed placements.
    /// 134_case01_porch: the play camera on Pip's porch, the star lantern on her hook, the badge on her cape, the owl
    /// house's round window with the lamp card. 134b_case01_house: from the path, Pip turned toward her porch: the
    /// lantern string with two small and the big lantern lit. 134c_case01_side_gate: Pip in the street at the side
    /// gate (open, latch up) between the hedge modules. 134d_case01_prints: inside the gate, the pumpkin bed and the
    /// pointy prints with Pip's boot print beside them. 134e_case01_table: Pip at a stand-in lantern table with June's
    /// offcuts on it. 134f_case01_window: the play camera's eye zoomed on the round window, June's hat peeking.
    /// 134g_case01_props: the orange scrap, June's star paper and old drawing, the badge, on the path.
    /// </summary>
    [Category("Visual")]
    public class Case01ArtCaptureTests : InputTestFixture
    {
        private const int Width = 1278;
        private const int Height = 590;
        private const float MaxMagenta = 0.005f;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Gamepad>();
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
            game.Director.Captions.Clear();
            Time.timeScale = 0f;
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, game.Director.UiCanvas, name, Width, Height);
            Time.timeScale = 1f;
            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
        }

        private static float Ground(float x, float z)
        {
            return Physics.Raycast(new Vector3(x, 4f, z), Vector3.down, out var hit, 8f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) ? hit.point.y : EnvironmentLayout.SidewalkTop;
        }

        /// <summary>The ground under the south hedge line at <paramref name="x"/>: the lowest of every hit, since the
        /// shipped line's collider box (Hedge_SouthEast, about 1.2 m tall, separate from the hidden module's mesh) stays
        /// and its top would lift the gate and hedges into the air. Checked to be the ground, not a collider's top.</summary>
        private static float HedgeLineGround(float x)
        {
            float y = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(new Vector3(x, 4f, Case01Art.GateZ), Vector3.down, 8f, Physics.DefaultRaycastLayers,
                         QueryTriggerInteraction.Ignore))
            {
                y = Mathf.Min(y, hit.point.y);
            }

            Assert.Less(y, EnvironmentLayout.SidewalkTop + 0.2f, $"x {x}: the gate and hedges stand on the ground");
            return y;
        }

        private static void Face(Vector3 direction)
        {
            var game = GameBootstrap.Instance;
            game.Pip.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            game.CameraRig.Orbit.RequestRecenter();
        }

        private static GameObject Spawn(ModelKit kit, string model, Transform root, Vector3 at, float yaw)
        {
            var go = kit.Spawn(model, root, at, yaw);
            Assert.IsNotNull(go, model + " is not loadable");
            return go;
        }

        private static Transform Find(GameObject root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }

            Assert.Fail(root.name + " has no " + name);
            return null;
        }

        /// <summary>Hides the shipped south hedge module the side passage replaces (x 3..9), for this capture only.</summary>
        private static void HideReplacedHedge()
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t.name == EnvironmentLayout.BoundaryHedgeLong && Mathf.Abs(t.position.x - Case01Art.GateX) < 0.5f &&
                    Mathf.Abs(t.position.z - Case01Art.GateZ) < 0.6f)
                {
                    t.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>The badge pinned on Pip's cape as <see cref="Case01Art"/> describes it: first star only.</summary>
        private static void PinBadge(ModelKit props, Transform root)
        {
            var pip = GameBootstrap.Instance.Pip.transform;
            Vector3 at = pip.position + Vector3.up * Case01Art.BadgeHeight - pip.forward * Case01Art.BadgeBehind;
            var badge = Spawn(props, Case01Art.DetectiveBadge, root, at, pip.eulerAngles.y);
            for (int i = 1; i < Case01Art.BadgeSteps.Count; i++)
            {
                Find(badge, Case01Art.BadgeSteps[i]).gameObject.SetActive(false);
            }

            Transform bone = null;
            foreach (var t in pip.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == Case01Art.BadgeMountBone)
                {
                    bone = t;
                }
            }

            if (bone != null)
            {
                badge.transform.SetParent(bone, true);
            }
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CaptureTheCase01Art()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            var game = GameBootstrap.Instance;
            var props = new ModelKit(game.Materials, Case01Art.Folder) { FallbackAtlas = Case01Art.PropsAtlas };
            var yard = new ModelKit(game.Materials, Case01Art.Folder) { FallbackAtlas = Case01Art.YardAtlas };
            var lanterns = PaperLanternArt.Kit(game.Materials);
            if (!game.Environment.UsesModels || !props.Has(Case01Art.StarLantern) || !yard.Has(Case01Art.SideGate))
            {
                Assert.Ignore("Environment or case 01 models are not committed.");
            }

            game.Ui.NewGameButton.onClick.Invoke();
            yield return Wait(0.3f);
            if (game.Director.Cutscenes.Playing)
            {
                game.Director.Cutscenes.Player.SkipNow();
                yield return Wait(0.2f);
            }

            game.Ui.FirstPrompt.SetActive(false);
            // The review stages the kit by hand: the case's own set (which now builds the same pieces) steps aside, so
            // nothing is drawn twice and the rays meet the ground, not the set's bed.
            var caseSet = game.Director.Props != null ? game.Director.Props.gameObject : null;
            if (caseSet != null)
            {
                caseSet.SetActive(false);
            }

            Physics.SyncTransforms();
            var root = new GameObject("Case01ArtCapture").transform;

            // the porch: the star on Pip's hook, the string on the porch roof (two small and the big one lit)
            var hook = Spawn(lanterns, LanternArt.Hook, root,
                new Vector3(LanternArt.PorchHookX, LanternArt.PorchHookY, LanternArt.PorchHookZ), LanternArt.PorchHookYaw);
            var hang = PaperLanternArt.HangPoint(hook);
            Assert.IsTrue(hang.HasValue, "the hook has its hang point");
            Spawn(props, Case01Art.StarLantern, root, hang.Value, LanternArt.PorchHookYaw - 20f);
            var lanternString = Spawn(props, Case01Art.LanternString, root,
                new Vector3(Case01Art.StringX, Case01Art.StringY, Case01Art.StringZ), Case01Art.StringYaw);
            for (int n = 1; n <= Case01Art.StringLanternCount; n++)
            {
                Find(lanternString, Case01Art.StringGlow(n)).gameObject.SetActive(n >= 2 && n <= 4);
            }

            Spawn(props, Case01Art.WindowLampCard, root,
                new Vector3(Case01Art.WindowCardX, Case01Art.WindowCardY, Case01Art.WindowCardZ), Case01Art.WindowCardYaw);

            // the side passage: gate open with the latch up, the hedge modules, the bed, the prints and a boot print
            HideReplacedHedge();
            var gate = Spawn(yard, Case01Art.SideGate, root, new Vector3(Case01Art.GateX, HedgeLineGround(Case01Art.GateX), Case01Art.GateZ),
                Case01Art.GateYaw);
            Find(gate, Case01Art.GateLatch).gameObject.SetActive(false);
            Find(gate, Case01Art.GateLeaf).localRotation *= Quaternion.AngleAxis(Case01Art.GateOpenDegrees, Vector3.forward);
            foreach (float x in Case01Art.HedgeXs)
            {
                Spawn(yard, Case01Art.SidePassageHedge, root, new Vector3(x, HedgeLineGround(x), Case01Art.HedgeZ), Case01Art.HedgeYaw);
            }

            float bedY = Ground(Case01Art.BedX, Case01Art.BedZ);
            Spawn(yard, Case01Art.PumpkinBed, root, new Vector3(Case01Art.BedX, bedY, Case01Art.BedZ), Case01Art.BedYaw);
            var prints = Spawn(yard, Case01Art.PointyPrints, root,
                new Vector3(Case01Art.PrintsX, bedY + Case01Art.PrintsY, Case01Art.PrintsZ), Case01Art.PrintsYaw);
            Spawn(yard, Case01Art.PipBootPrint, root, prints.transform.TransformPoint(new Vector3(0.185f, 0f, 0.02f)), Case01Art.PrintsYaw);

            // 134: the play camera on the porch
            game.Pip.Teleport(new Vector3(0f, 0.75f, -13.4f));
            Face(Vector3.forward);
            yield return Wait(1.0f);
            PinBadge(props, root);
            yield return Wait(1.0f);
            yield return Shot("134_case01_porch");

            // 134b: from the path, looking back at Pip's house
            game.Pip.Teleport(new Vector3(0.3f, 0.15f, -7.6f));
            Face(Vector3.back);
            yield return Wait(2.0f);
            yield return Shot("134b_case01_house");

            // 134c: in the street at the side gate
            game.Pip.Teleport(new Vector3(Case01Art.GateX + 1.0f, Ground(Case01Art.GateX + 1.0f, -15.6f) + 0.1f, -15.6f));
            Face(Vector3.back);
            yield return Wait(2.0f);
            yield return Shot("134c_case01_side_gate");

            // 134d: the play camera in the east yard, Pip past the bed's end facing north up the passage (prints on her left)
            game.Pip.Teleport(new Vector3(6.3f, Ground(6.3f, -21.3f) + 0.1f, -21.3f));
            Face(Vector3.forward);
            yield return Wait(2.0f);
            yield return Shot("134d_case01_prints");

            // 134e: a stand-in lantern table with June's offcuts on its top
            var tableAt = new Vector3(4.3f, 0f, -10.4f);
            tableAt.y = Ground(tableAt.x, tableAt.z);
            const float tableYaw = 160f;
            Spawn(lanterns, LanternArt.Table, root, tableAt, tableYaw);
            Spawn(props, Case01Art.TableStarScraps, root, tableAt + Vector3.up * Case01Art.TableScrapsLift, tableYaw);
            Vector3 front = Quaternion.Euler(0f, tableYaw, 0f) * Vector3.back;
            game.Pip.Teleport(tableAt + front * 0.9f + Vector3.up * 0.1f);
            Face(-front);
            yield return Wait(2.0f);
            yield return Shot("134e_case01_table");

            // 134f, 134g: fixed cameras (the round window zoomed from the porch's play eye; the small props on the path)
            var camera = game.CameraRig.OutputCamera;
            var brain = camera.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null)
            {
                brain.enabled = false;
            }

            float fov = camera.fieldOfView;
            camera.transform.position = new Vector3(0.17f, 2.18f, -17.2f);
            camera.transform.LookAt(new Vector3(Case01Art.WindowCardX, Case01Art.WindowCardY, Case01Art.WindowCardZ));
            camera.fieldOfView = fov / 3f;
            yield return Shot("134f_case01_window");
            camera.fieldOfView = fov;

            var board = new Vector3(-2.2f, 0f, -8.6f);
            board.y = Ground(board.x, board.z);
            Spawn(props, Case01Art.OrangeScrap, root, board + new Vector3(-0.35f, 0f, 0f), 200f);
            Spawn(props, Case01Art.JuneStarPaper, root, board + new Vector3(-0.05f, 0.45f, 0f), 180f);
            Spawn(props, Case01Art.JuneOldDrawing, root, board + new Vector3(0.28f, 0.45f, 0f), 180f);
            Spawn(props, Case01Art.DetectiveBadge, root, board + new Vector3(0.56f, 0.45f, 0f), 180f);
            game.Pip.Teleport(new Vector3(-4.5f, Ground(-4.5f, -6f) + 0.1f, -6f));
            camera.transform.position = board + new Vector3(0.1f, 0.85f, 1.15f);
            camera.transform.LookAt(board + new Vector3(0.1f, 0.33f, 0f));
            yield return Wait(0.5f);
            yield return Shot("134g_case01_props");
            if (brain != null)
            {
                brain.enabled = true;
            }

            Object.Destroy(root.gameObject);
            if (caseSet != null)
            {
                caseSet.SetActive(true);
            }
        }
    }
}
