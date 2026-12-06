using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Characters;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.World;
using SpookyStreet.Player;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// Case 01's new poses in the game's light (docs/case01-lantern-poses.md), before the cutscenes use them: this test
    /// spawns the characters itself in Pip's front yard, holds each clip on a key frame and stages the props where
    /// <see cref="Case01PoseArt"/> says. No UI. 139_case01_pose_measure: Pip's boot set beside the pointy prints.
    /// 139b_case01_pose_fold: Pip folding at the lantern table, her pail on it. 139c_case01_pose_fold_show: the bat
    /// lantern held up. 139d_case01_pose_june_hello: June's shy wave. 139e_case01_pose_june_star: June seated with
    /// the star paper. 139f_case01_pose_june_star_lift: the paper lifted to her face. 139g_case01_pose_june_hang: the
    /// lantern's ring on the hook. 139h_case01_pose_kit_show: Aunt Kit kneeling behind Pip, the badge up.
    /// 139i_case01_pose_kit_pin: the badge pinned on the back of Pip's cape, Kit's arms open.
    /// </summary>
    [Category("Visual")]
    public class Case01PoseCaptureTests : InputTestFixture
    {
        private const int Width = 1278;
        private const int Height = 590;
        private const float MaxMagenta = 0.005f;
        // open lawn east of the path, clear of the street lamp (2.2, -9.6) for every camera below
        private const float StageX = 5.0f;
        private const float StageZ = -8.0f;
        private const float Facing = 160f; // toward Pip's porch light

        private Canvas _blank;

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

        private IEnumerator Shot(string name)
        {
            if (_blank == null)
            {
                _blank = new GameObject("BlankCaptureCanvas").AddComponent<Canvas>();
            }

            var game = GameBootstrap.Instance;
            game.Director.Captions.Clear();
            Time.timeScale = 0f;
            try
            {
                yield return FrameCapture.Capture(game.CameraRig.OutputCamera, _blank, name, Width, Height);
            }
            finally
            {
                Time.timeScale = 1f;
            }

            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
        }

        private static float Ground(float x, float z)
        {
            return Physics.Raycast(new Vector3(x, 4f, z), Vector3.down, out var hit, 8f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) ? hit.point.y : EnvironmentLayout.SidewalkTop;
        }

        /// <summary>A point in a character's frame: metres ahead, to its left and up from its root.</summary>
        private static Vector3 At(Transform root, float forward, float left, float up) =>
            root.position + root.forward * forward - root.right * left + Vector3.up * up;

        /// <summary>The camera held at a point of <paramref name="root"/>'s frame, looking at another (the brain off).</summary>
        private static void Look(Transform root, Vector3 eye, Vector3 look)
        {
            var camera = GameBootstrap.Instance.CameraRig.OutputCamera;
            var brain = camera.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null)
            {
                brain.enabled = false;
            }

            camera.transform.position = At(root, eye.x, eye.y, eye.z);
            camera.transform.LookAt(At(root, look.x, look.y, look.z));
        }

        /// <summary>A character on the stage, its animation graph removed so <see cref="Pose"/> can hold a clip on a
        /// frame.</summary>
        private sealed class Actor
        {
            public string ModelName;
            public Transform Root;
            public Transform Model;
        }

        private static Actor Cast(string model, Transform parent, Vector3 at, float yaw)
        {
            var game = GameBootstrap.Instance;
            var avatar = NpcAvatar.Spawn(game.Materials, model, parent, at, yaw, CharacterClips.Idle);
            Assert.IsNotNull(avatar, model + " did not spawn");
            var actor = new Actor { ModelName = model, Root = avatar.transform, Model = avatar.Model };
            Object.DestroyImmediate(avatar);
            if (model == PipAvatar.ModelName)
            {
                // Pip's face part is named as PipAvatar finds it (its name holds "Face")
                var kit = new ModelKit(game.Materials, PipAvatar.ModelFolder);
                Texture2D faceMap = null;
                foreach (var name in PipAvatar.FaceTextureNames)
                {
                    faceMap = faceMap != null ? faceMap : kit.Texture(name);
                }

                if (faceMap != null)
                {
                    Material face = game.Materials.Textured(faceMap, null);
                    foreach (var renderer in actor.Model.GetComponentsInChildren<Renderer>(true))
                    {
                        if (renderer.gameObject.name.IndexOf("Face", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            MaterialLibrary.ApplyAll(renderer, face);
                        }
                    }
                }
            }

            return actor;
        }

        private static void Pose(Actor actor, string clipName, float u)
        {
            AnimationClip clip = null;
            foreach (var c in Resources.LoadAll<AnimationClip>(NpcAvatar.PathFor(actor.ModelName)))
            {
                if (PipClips.CleanClipName(c.name) == clipName)
                {
                    clip = c;
                }
            }

            Assert.IsNotNull(clip, $"{actor.ModelName} has no {clipName} clip");
            clip.SampleAnimation(actor.Model.gameObject, Mathf.Clamp01(u) * clip.length);
        }

        private static Transform Bone(Actor actor, string name)
        {
            var bone = ModelKit.FindDeep(actor.Model, name);
            Assert.IsNotNull(bone, name);
            return bone;
        }

        private static GameObject Spawn(ModelKit kit, string model, Transform parent, Vector3 at, float yaw)
        {
            var go = kit.Spawn(model, parent, at, yaw);
            Assert.IsNotNull(go, model + " is not loadable");
            return go;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CaptureTheCase01Poses()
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
            if (!game.Environment.UsesModels || !NpcAvatar.Exists("June") || !NpcAvatar.Exists("Kit") ||
                !NpcAvatar.Exists("Pip") || !props.Has(Case01Art.DetectiveBadge))
            {
                Assert.Ignore("Environment, character or case 01 models are not committed.");
            }

            game.Ui.NewGameButton.onClick.Invoke();
            yield return Wait(0.3f);
            if (game.Director.Cutscenes.Playing)
            {
                game.Director.Cutscenes.Player.SkipNow();
                yield return Wait(0.2f);
            }

            game.Ui.FirstPrompt.SetActive(false);
            // the player's Pip waits off the stage
            game.Pip.Teleport(new Vector3(-4.5f, Ground(-4.5f, -6f) + 0.1f, -6f));
            yield return Wait(1.0f);

            var stage = new Vector3(StageX, Ground(StageX, StageZ), StageZ);
            var root = new GameObject("Case01PoseCapture").transform;

            // ---- Pip: Measure, her left boot planted beside the pointy prints ------------------------------------------
            var pip = Cast("Pip", root, stage, Facing);
            Transform me = pip.Root;
            // the lawn mesh has no collider: its swells rise up to 18 mm over the ground the rays meet (street.py
            // LAWN_MAX), so the prints lie just above them (in the game they are pressed into the bed's soil)
            var prints = Spawn(yard, Case01Art.PointyPrints, root,
                At(me, Case01PoseArt.MeasurePrintsForward, Case01PoseArt.MeasurePrintsLeft, 0.022f), Facing);
            Pose(pip, PipClips.Measure, 0.5f);
            Look(me, new Vector3(1.5f, 1.5f, 0.9f), new Vector3(0.2f, 0.1f, 0.45f));
            yield return Shot("139_case01_pose_measure");
            Object.Destroy(prints);

            // ---- Pip: FoldLantern at the lantern table -------------------------------------------------------------------
            var stageProps = new GameObject("FoldProps").transform;
            stageProps.SetParent(root, false);
            Spawn(lanterns, LanternArt.Table, stageProps, At(me, Case01PoseArt.FoldTableForward, 0f, 0f), Facing);
            Pose(pip, PipClips.FoldLantern, 50f / Case01PoseArt.FoldFrames);
            Look(me, new Vector3(0.9f, 1.5f, 1.45f), new Vector3(0.3f, 0f, 0.7f));
            yield return Shot("139b_case01_pose_fold");

            Pose(pip, PipClips.FoldLantern, 92f / Case01PoseArt.FoldFrames);
            var knuckles = Bone(pip, "Fingers_L");
            var bat = PaperLanternArt.SpawnLantern(lanterns, LanternArt.Bat, LanternArt.Plum, stageProps,
                knuckles.position - Vector3.up * Case01PoseArt.FoldRingAlongFingers, Facing + 180f);
            Assert.IsNotNull(bat, "the bat lantern");
            Look(me, new Vector3(1.9f, 0.9f, 1.0f), new Vector3(0f, 0.15f, 0.85f));
            yield return Shot("139c_case01_pose_fold_show");
            Object.Destroy(stageProps.gameObject);
            Object.Destroy(pip.Root.gameObject);

            // ---- June: ShyHello --------------------------------------------------------------------------------------------
            var june = Cast("June", root, stage, Facing);
            me = june.Root;
            Pose(june, CharacterClips.ShyHello, 40f / Case01PoseArt.ShyHelloFrames);
            Look(me, new Vector3(2.2f, 0.5f, 1.05f), new Vector3(0f, 0f, 0.8f));
            yield return Shot("139d_case01_pose_june_hello");

            // ---- June: StarPaper on a seat, the paper riding her left hand ----------------------------------------------
            var seat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(seat.GetComponent<Collider>());
            seat.transform.SetParent(root, false);
            seat.transform.position = At(me, -Case01PoseArt.JuneSeatBehind, 0f, Case01PoseArt.JuneSeatHeight / 2f);
            seat.transform.rotation = me.rotation;
            seat.transform.localScale = new Vector3(0.34f, Case01PoseArt.JuneSeatHeight, 0.34f);
            game.Materials.Apply(seat.GetComponent<Renderer>(), new Color(0.36f, 0.25f, 0.18f));
            Pose(june, CharacterClips.StarPaper, 0f);
            Vector3 normal = (Vector3.up * 0.78f - me.forward * 0.62f).normalized;
            Vector3 across = -me.right;
            var paper = Spawn(props, Case01Art.JuneStarPaper, root,
                At(me, Case01PoseArt.StarPaperForward, Case01PoseArt.StarPaperLeft, Case01PoseArt.StarPaperHeight), 0f);
            paper.transform.rotation = Quaternion.LookRotation(-normal, Vector3.Cross(-normal, across));
            paper.transform.SetParent(Bone(june, "Hand_L"), true);
            Pose(june, CharacterClips.StarPaper, 30f / Case01PoseArt.StarPaperFrames);
            Look(me, new Vector3(1.8f, 0.6f, 0.95f), new Vector3(0.1f, 0f, 0.55f));
            yield return Shot("139e_case01_pose_june_star");
            Pose(june, CharacterClips.StarPaper, 92f / Case01PoseArt.StarPaperFrames);
            yield return Shot("139f_case01_pose_june_star_lift");
            Object.Destroy(paper);
            Object.Destroy(seat);

            // ---- June: HangLantern, the ring on the hook at the release --------------------------------------------------
            Pose(june, CharacterClips.HangLantern, Case01PoseArt.HangRelease);
            var hung = PaperLanternArt.SpawnLantern(lanterns, LanternArt.Bat, LanternArt.Orange, root,
                At(me, Case01PoseArt.HangHookForward, Case01PoseArt.HangHookLeft, Case01PoseArt.HangHookHeight), Facing + 180f);
            Assert.IsNotNull(hung, "the bat lantern");
            Look(me, new Vector3(2.3f, -0.9f, 1.3f), new Vector3(0.1f, -0.12f, 1.05f));
            yield return Shot("139g_case01_pose_june_hang");
            Object.Destroy(hung);
            Object.Destroy(june.Root.gameObject);

            // ---- Aunt Kit: PinBadge, kneeling behind Pip ----------------------------------------------------------------
            var kit = Cast("Kit", root, stage, Facing);
            me = kit.Root;
            var front = Cast("Pip", root, At(me, Case01PoseArt.KitBehindPip, Case01PoseArt.KitRightOfPip, 0f), Facing);
            Pose(front, PipClips.Idle, 0f);
            Transform pipRoot = front.Root;
            var badge = Spawn(props, Case01Art.DetectiveBadge, root,
                pipRoot.position + Vector3.up * Case01Art.BadgeHeight - pipRoot.forward * Case01Art.BadgeBehind, Facing);
            for (int i = 1; i < Case01Art.BadgeSteps.Count; i++)
            {
                var step = ModelKit.FindDeep(badge.transform, Case01Art.BadgeSteps[i]);
                if (step != null)
                {
                    step.gameObject.SetActive(false);
                }
            }

            // the badge rides her left hand up to the press, with the placement it has there
            Pose(kit, CharacterClips.PinBadge, Case01PoseArt.PinAt);
            badge.transform.SetParent(Bone(kit, "Hand_L"), true);
            Pose(kit, CharacterClips.PinBadge, 56f / Case01PoseArt.PinBadgeFrames);
            Look(me, new Vector3(0.7f, -1.9f, 1.1f), new Vector3(0.35f, 0.05f, 0.7f));
            yield return Shot("139h_case01_pose_kit_show");

            // pinned: from Pip's side, a little behind her, as Kit opens her arms (the line of sight to the badge keeps
            // 0.2 m from Kit's open hand at this frame)
            Pose(kit, CharacterClips.PinBadge, Case01PoseArt.PinAt);
            badge.transform.SetParent(Bone(front, Case01Art.BadgeMountBone), true);
            Pose(kit, CharacterClips.PinBadge, 104f / Case01PoseArt.PinBadgeFrames);
            Look(me, new Vector3(-0.2f, 1.9f, 1.1f), new Vector3(0.49f, 0.12f, 0.8f));
            yield return Shot("139i_case01_pose_kit_pin");

            var camera = game.CameraRig.OutputCamera;
            var brain = camera.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null)
            {
                brain.enabled = true;
            }

            Object.Destroy(root.gameObject);
        }
    }
}
