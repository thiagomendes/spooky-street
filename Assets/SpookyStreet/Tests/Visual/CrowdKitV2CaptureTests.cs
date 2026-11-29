using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Characters;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.Crowd;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.LivingStreet;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// Crowd kit v2 in the game's light (docs/living-street-crowd-art.md "Kit v2"): every v2 combination and named resident
    /// posed by this test on the north sidewalk (its recipe's parts only, its own atlas through <c>ModelKit</c>, the glow
    /// material for lantern carriers), Pip among them for scale, from the front and from behind (the walkers are seen from
    /// behind as often): 130 the small children, 131 the older children with the Penn twins, 132 the grown-ups with Coach
    /// Amara, Theo's dad and the Penns' mum. 133 posed families walking the sidewalk from the gameplay camera behind Pip;
    /// 133b the live crowd on the east lane with v2 families drawn onto its groups (<see cref="CrowdView.ShowFamily"/>).
    /// </summary>
    [Category("Visual")]
    public class CrowdKitV2CaptureTests : InputTestFixture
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
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
            {
                var director = GameBootstrap.Instance.Director;
                if (director.Dialogue.IsOpen)
                {
                    director.Dialogue.Skip();
                }

                yield return null;
            }
        }

        private static IEnumerator Shot(string name)
        {
            var game = GameBootstrap.Instance;
            game.Director.Captions.Clear();
            float scale = Time.timeScale;
            Time.timeScale = 0f;
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, game.Director.UiCanvas, name, Width, Height);
            Time.timeScale = scale;
            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
        }

        private static float Ground(float x, float z)
        {
            return Physics.Raycast(new Vector3(x, 4f, z), Vector3.down, out var hit, 8f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) ? hit.point.y : EnvironmentLayout.SidewalkTop;
        }

        /// <summary>A walker as the street shows it: its recipe's LOD0 parts only, its model's atlas (with the lantern
        /// glow), facing <paramref name="yaw"/>, posed at <paramref name="clip"/> time <paramref name="u"/>.</summary>
        private static GameObject Walker(CrowdWalkerRecipe recipe, Vector3 at, float yaw, string clip, float u)
        {
            var game = GameBootstrap.Instance;
            var kit = new ModelKit(game.Materials, CrowdKit.Folder) { FallbackAtlas = CrowdKit.Atlas };
            var prefab = kit.Load(recipe.Model);
            Assert.IsNotNull(prefab, recipe.Model + " is not loadable");
            Assert.IsNotNull(kit.Texture(recipe.Model + ModelKit.BaseColorSuffix), recipe.Model + " has its own atlas");
            var root = new GameObject("Crowd_" + recipe.Id);
            root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var model = Object.Instantiate(prefab, root.transform, false);
            model.transform.localRotation = Quaternion.Euler(0f, NpcAvatar.ModelYawOffset, 0f) * prefab.transform.localRotation;
            var keep = new HashSet<string>(CrowdKit.MeshNames(recipe, 0));
            Material material = keep.Contains(CrowdKitBodyFactory.LanternPart)
                ? kit.GlowMaterialFor(recipe.Model, CrowdKitBodyFactory.LanternGlow)
                : kit.MaterialFor(recipe.Model);
            int shown = 0;
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool on = keep.Contains(smr.name);
                smr.gameObject.SetActive(on);
                smr.updateWhenOffscreen = true;
                MaterialLibrary.ApplyAll(smr, material);
                shown += on ? 1 : 0;
            }

            Assert.AreEqual(keep.Count, shown, recipe.Id + ": every part of the recipe is in the model");
            AnimationClip sample = null;
            foreach (var c in Resources.LoadAll<AnimationClip>(CrowdKit.Folder + "/" + recipe.Model))
            {
                if (PipClips.CleanClipName(c.name) == clip)
                {
                    sample = c;
                }
            }

            Assert.IsNotNull(sample, recipe.Model + " has no " + clip);
            sample.SampleAnimation(model, u * sample.length);
            return root;
        }

        private static Behaviour Frame(Vector3 eye, Vector3 at)
        {
            var camera = GameBootstrap.Instance.CameraRig.OutputCamera;
            var brain = camera.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null)
            {
                brain.enabled = false;
            }

            camera.transform.position = eye;
            camera.transform.LookAt(at);
            return brain;
        }

        private static IEnumerator StartStreet()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            var game = GameBootstrap.Instance;
            game.Ui.NewGameButton.onClick.Invoke();
            yield return Wait(0.3f);
            if (game.Director.Cutscenes.Playing)
            {
                game.Director.Cutscenes.Player.SkipNow();
                yield return Wait(0.2f);
            }

            game.Ui.FirstPrompt.SetActive(false);
        }

        private static bool Committed() =>
            GameBootstrap.Instance.Environment.UsesModels &&
            Resources.Load<GameObject>(CrowdKit.Folder + "/" + CrowdKit.OlderModel) != null &&
            Resources.Load<GameObject>(CrowdKit.Folder + "/" + CrowdKit.ChildV2Model) != null &&
            Resources.Load<GameObject>(CrowdKit.Folder + "/" + CrowdKit.AdultV2Model) != null;

        /// <summary>One lineup on the north sidewalk with Pip in the middle, front then back.</summary>
        private static IEnumerator Lineup(IList<CrowdWalkerRecipe> recipes, string front, string back, float spacing,
            float eyeHeight, float distance)
        {
            var game = GameBootstrap.Instance;
            const float lineZ = 3.4f;
            var spawned = new List<GameObject>();
            int n = recipes.Count + 1;
            int pipSlot = n / 2;
            for (int i = 0, w = 0; i < n; i++)
            {
                float x = (i - (n - 1) * 0.5f) * spacing;
                if (i == pipSlot)
                {
                    game.Pip.Teleport(new Vector3(x, Ground(x, lineZ) + 0.05f, lineZ));
                    game.Pip.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                    continue;
                }

                spawned.Add(Walker(recipes[w++], new Vector3(x, Ground(x, lineZ), lineZ), 180f, "Idle", 0f));
            }

            yield return Wait(1.0f);
            var brain = Frame(new Vector3(0f, eyeHeight, lineZ - distance), new Vector3(0f, eyeHeight * 0.62f, lineZ));
            yield return Shot(front);
            foreach (var go in spawned)
            {
                go.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            }

            game.Pip.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            yield return null;
            yield return Shot(back);
            foreach (var go in spawned)
            {
                Object.Destroy(go);
            }

            if (brain != null)
            {
                brain.enabled = true;
            }

            yield return null;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CaptureTheV2Lineups()
        {
            yield return StartStreet();
            if (!Committed())
            {
                Assert.Ignore("Environment or crowd kit v2 models are not committed.");
            }

            var all = CrowdKit.WalkersV2.Concat(CrowdKit.Residents).ToList();
            yield return Lineup(all.Where(w => w.Model == CrowdKit.ChildV2Model).ToList(), "130_v2_small_front",
                "130b_v2_small_back", 0.7f, 1.1f, 5.4f);
            yield return Lineup(all.Where(w => w.Model == CrowdKit.OlderModel).ToList(), "131_v2_older_front",
                "131b_v2_older_back", 0.78f, 1.35f, 5.8f);
            yield return Lineup(all.Where(w => w.Model == CrowdKit.AdultV2Model).ToList(), "132_v2_grownups_front",
                "132b_v2_grownups_back", 0.82f, 1.6f, 7.6f);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CaptureTheFamiliesOnTheStreet()
        {
            yield return StartStreet();
            if (!Committed())
            {
                Assert.Ignore("Environment or crowd kit v2 models are not committed.");
            }

            var game = GameBootstrap.Instance;
            // 133: the gameplay camera behind Pip on the plaza; posed families walk the sidewalk in front of her house, one
            // family a line: the Penns, a bee family, Theo with his dad, two older children with the patchwork giant
            var pipAt = new Vector3(0f, 0.15f, 0.6f);
            game.Pip.Teleport(pipAt);
            game.Pip.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            game.CameraRig.Orbit.RequestRecenter();
            var spawned = new List<GameObject>();
            var families = new[]
            {
                (new[] { "PennTwinSkeleton", "PennTwinGhost", "PennMum" }, -3.6f, 3.5f, 90f),
                (new[] { "BeeKid", "BeeKidB", "BeeGrownUp" }, 1.4f, 3.2f, -90f),
                (new[] { "TheoDad", "Theo" }, -1.2f, 2.2f, 90f),
                (new[] { "BeeOlder", "RobotOlder", "GiantGrownUp" }, 3.9f, 2.4f, -90f),
            };
            int k = 0;
            foreach (var (ids, x0, z0, yaw) in families)
            {
                float dir = yaw > 0f ? 1f : -1f;
                for (int m = 0; m < ids.Length; m++)
                {
                    var recipe = CrowdKit.Find(ids[m]);
                    bool grown = recipe.IsGrownUp;
                    float x = x0 - dir * (grown ? 1.0f : 0.45f * m);
                    float z = z0 + (grown ? 0f : (m % 2 == 0 ? -0.3f : 0.3f));
                    spawned.Add(Walker(recipe, new Vector3(x, Ground(x, z), z), yaw, "Walk", 0.17f * k++));
                }
            }

            yield return Wait(2.0f);
            yield return Shot("133_v2_families_street");
            foreach (var go in spawned)
            {
                Object.Destroy(go);
            }

            // 133b: the live crowd on the east lane. Its groups draw their families lap by lap; here each is given a v2
            // family at once (CrowdView.ShowFamily) where it walks, and the camera looks along the lane.
            var crowd = game.Director.Living.Crowd;
            var routes = CrowdRoutes.Street.ToList();
            int groupA = routes.FindIndex(r => r.Id == "group_a");
            int groupB = routes.FindIndex(r => r.Id == "group_b");
            int strollers = routes.FindIndex(r => r.Id == "strollers");
            crowd.ShowFamily(groupB, 1);
            crowd.ShowFamily(strollers, 1);
            Assert.AreEqual(1, crowd.ShownFamily(groupB));
            Assert.AreEqual("BeeKid", crowd.Bodies[crowd.Clock.FirstWalker(groupB)].KitId);
            Assert.AreEqual("PennTwinSkeleton", crowd.Bodies[crowd.Clock.FirstWalker(groupA)].KitId, "lap 0: the Penns");
            yield return Wait(1.0f);
            var lead = crowd.Bodies[crowd.Clock.FirstWalker(groupA)].Root.position;
            var others = crowd.Bodies[crowd.Clock.FirstWalker(groupB)].Root.position;
            var centre = (lead + others) * 0.5f;
            game.Pip.Teleport(new Vector3(centre.x - 4.5f, 0.1f, 0.0f));
            var brain = Frame(new Vector3(centre.x - 7.0f, 2.2f, -1.0f), centre + Vector3.up * 0.6f);
            yield return null;
            yield return Shot("133b_v2_live_crowd");
            Debug.Log($"[CrowdKitV2CaptureTests] 133b: group_a at {lead}, group_b at {others}, " +
                      $"families {crowd.ShownFamily(groupA)}/{crowd.ShownFamily(groupB)}/{crowd.ShownFamily(strollers)}");
            if (brain != null)
            {
                brain.enabled = true;
            }
        }
    }
}
