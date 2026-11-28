using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Controls;
using SpookyStreet.Core.Nonverbal;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// Android family tablets (docs/android.md): 118 the first moment of play with the touch controls on a 16:10 screen
    /// (the Galaxy Tab S10 FE and Redmi Pad 2 class) and 118b on 5:3 (other Android tablets). Asserts the stick, Jump,
    /// Use and Pause discs sit wholly on screen and apart, as on the iPhone (19.5:9) and iPad (4:3) frames.
    /// </summary>
    [Category("Visual")]
    public class TabletAspectCaptureTests : InputTestFixture
    {
        private const float MaxMagenta = 0.005f;

        private static readonly string[] HudParts =
        {
            "StickZone/StickVisuals/StickBase", "JumpButton", "UseButton", "PauseButton",
        };

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Touchscreen>();
            CaseDirector.UseTemporarySaveDirectory();
            ControlSchemeTracker.Override = ControlScheme.Touch;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("No graphics device (-nographics); visual captures need rendering.");
            }
        }

        public override void TearDown()
        {
            ControlSchemeTracker.Override = null;
            base.TearDown();
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator TouchHudFitsTabletAspects()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            var game = GameBootstrap.Instance;
            Assert.IsNotNull(game);
            game.Ui.NewGameButton.onClick.Invoke();
            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }

            Assert.IsTrue(game.Ui.Hud.activeInHierarchy, "the touch HUD shows in play");
            yield return CheckHudFits(game, 1280, 800, "118 (16:10)");
            yield return Shot(game, "118_tablet_16x10_play", 1280, 800);
            yield return CheckHudFits(game, 1280, 768, "118b (5:3)");
            yield return Shot(game, "118b_tablet_5x3_play", 1280, 768);
        }

        private static IEnumerator Shot(GameBootstrap game, string name, int width, int height)
        {
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, game.Ui.GetComponent<Canvas>(), name, width,
                height);
            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
        }

        /// <summary>
        /// Lays the HUD canvas out at <paramref name="width"/> × <paramref name="height"/> (as the capture does) and checks
        /// every touch control is inside the screen and that no two of them overlap.
        /// </summary>
        private static IEnumerator CheckHudFits(GameBootstrap game, int width, int height, string label)
        {
            var canvas = game.Ui.GetComponent<Canvas>();
            var camera = game.CameraRig.OutputCamera;
            var target = new RenderTexture(width, height, 24);
            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            var previousTarget = camera.targetTexture;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            camera.targetTexture = target;
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();

            var boxes = new Rect[HudParts.Length];
            var screenRect = new Rect(0f, 0f, width, height);
            for (int p = 0; p < HudParts.Length; p++)
            {
                var rect = (RectTransform)game.Ui.Hud.transform.Find(HudParts[p]);
                Assert.IsNotNull(rect, $"{label}: {HudParts[p]} exists");
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
                Vector2 max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
                boxes[p] = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                Assert.IsTrue(boxes[p].xMin >= screenRect.xMin - 2f && boxes[p].xMax <= screenRect.xMax + 2f &&
                              boxes[p].yMin >= screenRect.yMin - 2f && boxes[p].yMax <= screenRect.yMax + 2f,
                    $"{label}: {HudParts[p]} {boxes[p]} is off the {width} × {height} screen");
            }

            for (int a = 0; a < boxes.Length; a++)
            {
                for (int b = a + 1; b < boxes.Length; b++)
                {
                    Assert.IsFalse(boxes[a].Overlaps(boxes[b]), $"{label}: {HudParts[a]} overlaps {HudParts[b]}");
                }
            }

            camera.targetTexture = previousTarget;
            canvas.renderMode = previousMode;
            canvas.worldCamera = previousCamera;
            target.Release();
            Object.Destroy(target);
            yield return null;
        }
    }
}
