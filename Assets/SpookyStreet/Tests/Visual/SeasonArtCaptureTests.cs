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
    /// The season's street art kit in the game's light (docs/progression-art.md), before the world wiring (P4) places it:
    /// this test spawns it itself through <see cref="ModelKit"/> at <see cref="SeasonArt"/>'s and
    /// <see cref="LensSpotsArt"/>'s proposed placements.
    /// 160_season_parcel: the play camera on the path, June's parcel on Pip's doormat. 160b_season_parcel_open: the parcel
    /// opened, the magnifier on its tissue, the ribbon on the rail. 160c_season_string: the play camera in the heart's south,
    /// the seven later segments along the south hedge (tonight's last lantern unlit). 160d_season_window: the round window
    /// zoomed from the porch, June waving. 160e_season_look_closer: Pip's LookCloser at frame 48, the magnifier in her
    /// left hand, over the mushrooms. 160f..160m: each find's close shot framed by the magnifier's ring, with its light.
    /// 160n_season_find_play: the play camera a step from the ladybird (the find stays calm at play distance).
    /// </summary>
    [Category("Visual")]
    public class SeasonArtCaptureTests : InputTestFixture
    {
        private const int Width = 1278;
        private const int Height = 590;
        private const float MaxMagenta = 0.005f;
        private const float StageX = 5.0f;
        private const float StageZ = -8.0f;
        private const float Facing = 160f;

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
            try
            {
                yield return FrameCapture.Capture(game.CameraRig.OutputCamera, game.Director.UiCanvas, name, Width, Height);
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
            var t = ModelKit.FindDeep(root.transform, name);
            Assert.IsNotNull(t, root.name + " has no " + name);
            return t;
        }

        private static Behaviour Brain(bool on)
        {
            var camera = GameBootstrap.Instance.CameraRig.OutputCamera;
            var brain = camera.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null)
            {
                brain.enabled = on;
            }

            return brain;
        }

        /// <summary>Pip on the stage as an NPC avatar (no animation graph), the magnifier attached to her left hand as
        /// <c>PipCostume.AttachPiece</c> attaches a piece, held on LookCloser's frame <paramref name="u"/>.</summary>
        private static Transform LookingPip(ModelKit props, Transform parent, Vector3 at, float yaw, float u)
        {
            var game = GameBootstrap.Instance;
            var avatar = NpcAvatar.Spawn(game.Materials, PipAvatar.ModelName, parent, at, yaw, PipClips.Idle);
            Assert.IsNotNull(avatar, "Pip did not spawn");
            Transform root = avatar.transform, model = avatar.Model;
            Object.DestroyImmediate(avatar);
            // Pip's face part is named as PipAvatar finds it (its name holds "Face")
            var faces = new ModelKit(game.Materials, PipAvatar.ModelFolder);
            Texture2D faceMap = null;
            foreach (var name in PipAvatar.FaceTextureNames)
            {
                faceMap = faceMap != null ? faceMap : faces.Texture(name);
            }

            if (faceMap != null)
            {
                Material face = game.Materials.Textured(faceMap, null);
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer.gameObject.name.IndexOf("Face", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        MaterialLibrary.ApplyAll(renderer, face);
                    }
                }
            }

            var prefab = Resources.Load<GameObject>(PipAvatar.ModelPath);
            Matrix4x4 bind = Matrix4x4.identity, skinWorldToLocal = Matrix4x4.identity;
            bool found = false;
            foreach (var skin in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                for (int i = 0; i < skin.bones.Length && !found; i++)
                {
                    if (skin.bones[i] != null && skin.bones[i].name == SeasonArt.MagnifierSocket)
                    {
                        bind = skin.sharedMesh.bindposes[i];
                        skinWorldToLocal = skin.transform.worldToLocalMatrix;
                        found = true;
                    }
                }
            }

            Assert.IsTrue(found, "Pip's skin uses " + SeasonArt.MagnifierSocket);
            var bone = ModelKit.FindDeep(model, SeasonArt.MagnifierSocket);
            var piece = props.Load(SeasonArt.Magnifier);
            Assert.IsNotNull(piece, SeasonArt.Magnifier);
            Matrix4x4 m = bind * skinWorldToLocal * piece.transform.localToWorldMatrix;
            var held = props.Spawn(SeasonArt.Magnifier, bone, Vector3.zero);
            held.transform.localPosition = m.GetColumn(3);
            held.transform.localRotation = m.rotation;
            held.transform.localScale = m.lossyScale;
            foreach (var c in Resources.LoadAll<AnimationClip>(PipAvatar.ModelPath))
            {
                if (PipClips.CleanClipName(c.name) == PipClips.LookCloser)
                {
                    c.SampleAnimation(model.gameObject, Mathf.Clamp01(u) * c.length);
                    return root;
                }
            }

            Assert.Fail("Pip has no LookCloser clip");
            return root;
        }

        [UnityTest]
        [Timeout(400000)]
        public IEnumerator CaptureTheSeasonArt()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            var game = GameBootstrap.Instance;
            var props = new ModelKit(game.Materials, SeasonArt.Folder) { FallbackAtlas = SeasonArt.PropsAtlas };
            var finds = new ModelKit(game.Materials, LensSpotsArt.Folder) { FallbackAtlas = LensSpotsArt.Atlas };
            if (!game.Environment.UsesModels || !props.Has(SeasonArt.StarParcel) || !finds.Has(LensSpotsArt.ModelOf(LensSpotsArt.Frog)) ||
                !NpcAvatar.Exists(PipAvatar.ModelName))
            {
                Assert.Ignore("Environment, Pip or season models are not committed.");
            }

            game.Ui.NewGameButton.onClick.Invoke();
            yield return Wait(0.3f);
            if (game.Director.Cutscenes.Playing)
            {
                game.Director.Cutscenes.Player.SkipNow();
                yield return Wait(0.2f);
            }

            game.Ui.FirstPrompt.SetActive(false);
            var caseSet = game.Director.Props != null ? game.Director.Props.gameObject : null;
            if (caseSet != null)
            {
                caseSet.SetActive(false);
            }

            Physics.SyncTransforms();
            var root = new GameObject("SeasonArtCapture").transform;

            // the parcel on the doormat (closed), the ribbon only once it is opened
            var parcel = Spawn(props, SeasonArt.StarParcel, root, new Vector3(SeasonArt.ParcelX, SeasonArt.ParcelY, SeasonArt.ParcelZ),
                SeasonArt.ParcelYaw);
            Find(parcel, SeasonArt.ParcelLidOff).gameObject.SetActive(false);
            var railRibbon = Spawn(props, SeasonArt.ParcelRailRibbon, root,
                new Vector3(SeasonArt.RailRibbonX, SeasonArt.RailRibbonY, SeasonArt.RailRibbonZ), SeasonArt.RailRibbonYaw);
            railRibbon.SetActive(false);

            // the seven later segments; tonight's (night 8) last lantern still unlit
            for (int night = SeasonArt.FirstSegmentNight; night <= SeasonArt.LastSegmentNight; night++)
            {
                SeasonArt.SegmentPlacement(night, out float sx, out float sz);
                var segment = Spawn(props, SeasonArt.LanternSegment, root, new Vector3(sx, Ground(sx, sz), sz), SeasonArt.SegmentYaw);
                Find(segment, SeasonArt.SegmentNearStake).gameObject.SetActive(night == SeasonArt.FirstSegmentNight);
                if (night == SeasonArt.LastSegmentNight)
                {
                    Find(segment, SeasonArt.SegmentGlow(SeasonArt.SegmentLanterns)).gameObject.SetActive(false);
                }
            }

            // June waving at the round window, in the lamp card's place, her arm partway through a beat
            var wave = Spawn(props, SeasonArt.JuneWindowWave, root,
                new Vector3(Case01Art.WindowCardX, Case01Art.WindowCardY, Case01Art.WindowCardZ), Case01Art.WindowCardYaw);
            var arm = Find(wave, SeasonArt.WaveArm);
            arm.RotateAround(arm.position, Quaternion.Euler(0f, Case01Art.WindowCardYaw, 0f) * Vector3.forward, SeasonArt.WaveSwingDegrees * 0.7f);

            // the eight finds
            foreach (var spot in LensSpotsArt.All)
            {
                Spawn(finds, spot.Model, root, new Vector3(spot.X, spot.Y, spot.Z), spot.Yaw);
            }

            // 160: the play camera on the path, Pip turned toward her porch
            game.Pip.Teleport(new Vector3(0.2f, Ground(0.2f, -13.8f) + 0.1f, -13.8f));
            Face(Vector3.back);
            yield return Wait(2.0f);
            yield return Shot("160_season_parcel");

            // 160b: opened, from beside the porch steps
            Find(parcel, SeasonArt.ParcelLid).gameObject.SetActive(false);
            Find(parcel, SeasonArt.ParcelRibbon).gameObject.SetActive(false);
            Find(parcel, SeasonArt.ParcelLidOff).gameObject.SetActive(true);
            railRibbon.SetActive(true);
            var camera = game.CameraRig.OutputCamera;
            float fov = camera.fieldOfView, near = camera.nearClipPlane;
            var brain = Brain(false);
            camera.transform.position = new Vector3(0.7f, 1.45f, -16.7f);
            camera.transform.LookAt(new Vector3(-0.6f, 0.9f, -17.75f));
            yield return Wait(0.3f);
            yield return Shot("160b_season_parcel_open");
            Brain(true);

            // 160c: the play camera in the heart's south, looking west along the hedge
            game.Pip.Teleport(new Vector3(-8.0f, Ground(-8.0f, -13.0f) + 0.1f, -13.0f));
            Face(Quaternion.Euler(0f, 250f, 0f) * Vector3.forward);
            yield return Wait(2.0f);
            yield return Shot("160c_season_string");

            // 160d: the round window zoomed from the porch's play eye
            Brain(false);
            camera.transform.position = new Vector3(0.17f, 2.18f, -17.2f);
            camera.transform.LookAt(new Vector3(Case01Art.WindowCardX, Case01Art.WindowCardY, Case01Art.WindowCardZ));
            camera.fieldOfView = fov / 3f;
            yield return Shot("160d_season_window");
            camera.fieldOfView = fov;

            // 160e: LookCloser on the open lawn, a find on her spot; the player's Pip waits off the stage
            game.Pip.Teleport(new Vector3(-4.5f, Ground(-4.5f, -6f) + 0.1f, -6f));
            var stage = new Vector3(StageX, Ground(StageX, StageZ), StageZ);
            var me = LookingPip(props, root, stage, Facing, 48f / SeasonArt.LookCloserFrames);
            Vector3 ahead = me.forward, left = -me.right;
            Spawn(finds, LensSpotsArt.ModelOf(LensSpotsArt.Mushrooms), root,
                stage + ahead * SeasonArt.LookCloserSpotAhead + left * SeasonArt.LookCloserSpotLeft, Facing + 180f);
            camera.transform.position = stage + ahead * 0.35f + left * 2.0f + Vector3.up * 0.8f;
            camera.transform.LookAt(stage + ahead * 0.35f + Vector3.up * 0.55f);
            camera.fieldOfView = 40f;
            yield return Wait(0.3f);
            yield return Shot("160e_season_look_closer");
            Object.Destroy(me.gameObject);

            // 160f..160m: the close shots, the magnifier's ring framing each find, a small warm light by the camera
            var light = new GameObject("CloseLight").AddComponent<Light>();
            light.type = LightType.Point;
            ColorUtility.TryParseHtmlString(LensSpotsArt.CloseLightColor, out var warm);
            light.color = warm;
            light.range = 1.2f;
            light.intensity = 1.5f;
            const float lensScale = 0.1f;
            char frame = 'f';
            foreach (var spot in LensSpotsArt.All)
            {
                spot.CloseEye(out float ex, out float ey, out float ez);
                spot.CloseLookAt(out float tx, out float ty, out float tz);
                var eye = new Vector3(ex, ey, ez);
                var target = new Vector3(tx, ty, tz);
                camera.transform.position = eye;
                camera.transform.LookAt(target);
                camera.fieldOfView = spot.CloseFov;
                camera.nearClipPlane = 0.01f;
                var lens = props.Spawn(SeasonArt.MagnifierLens, camera.transform,
                    new Vector3(0f, 0f, SeasonArt.LensDistance(spot.CloseFov) * lensScale), 0f, lensScale);
                light.transform.position = eye + Vector3.up * LensSpotsArt.CloseLightRaise + (target - eye) * LensSpotsArt.CloseLightAhead;
                yield return Wait(0.2f);
                yield return Shot("160" + frame + "_season_close_" + spot.Id);
                Object.Destroy(lens);
                frame++;
            }

            Object.Destroy(light.gameObject);
            camera.nearClipPlane = near;
            camera.fieldOfView = fov;
            if (brain != null)
            {
                brain.enabled = true;
            }

            // 160n: the play camera a step from the ladybird: calm at play distance
            var ladybird = LensSpotsArt.Get(LensSpotsArt.Ladybird);
            ladybird.Stand(out float px, out float pz, out float pyaw);
            ladybird.Front(out float fx, out float fz);
            game.Pip.Teleport(new Vector3(px + fx * 0.5f, Ground(px, pz) + 0.1f, pz + fz * 0.5f));
            Face(Quaternion.Euler(0f, pyaw, 0f) * Vector3.forward);
            yield return Wait(2.0f);
            yield return Shot("160n_season_find_play");

            Object.Destroy(root.gameObject);
            if (caseSet != null)
            {
                caseSet.SetActive(true);
            }
        }
    }
}
