using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Save;
using SpookyStreet.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using N = SpookyStreet.Core.Case.LanternNotebook;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// "The street remembers" and the Continue recap: 62 Kit's booth open and lit after case 01, 63 the lantern string
    /// lit on Pip's porch with the detective badge on her back, 64 the title's Continue with the picture recap of a
    /// mid-case save. Review frames: the recap of a closed save and the same street during a replay (memories resting).
    /// </summary>
    [Category("Visual")]
    public class StreetMemoryCaptureTests : InputTestFixture
    {
        private const int Width = 1278;
        private const int Height = 590;
        private const int ReviewWidth = 640;
        private const int ReviewHeight = 296;
        private const float MaxMagenta = 0.005f;

        private string _directory;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            _directory = CaseDirector.UseTemporarySaveDirectory();
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("No graphics device (-nographics); visual captures need rendering.");
            }
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static IEnumerator Shot(string name, Canvas canvas, int width = Width, int height = Height)
        {
            var game = GameBootstrap.Instance;
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, canvas, name, width, height);
            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return null;
            }
        }

        private static IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }
        }

        private static LanternAction A(LanternActionKind kind) => LanternAction.Of(kind);

        /// <summary>Case 01 to the stamp: the canonical route, the child's two deductions, then June in the loft.</summary>
        private static LanternAction[] CanonicalActions() => new[]
        {
            A(LanternActionKind.Intro), A(LanternActionKind.LookAtLantern), A(LanternActionKind.LookUp),
            LanternAction.Talk(LanternWitness.Vale), A(LanternActionKind.LookAtGate), A(LanternActionKind.LookAtPrints),
            LanternAction.Solve(N.QuestionWho, new[] { N.WindowGirl, N.StarLantern, N.SmallPrints }),
            LanternAction.Solve(N.QuestionWay, new[] { N.ValeWatch, N.SideGate }),
            LanternAction.Talk(LanternWitness.June),
        };

        private void WriteCaseSave(int actions, string anchor)
        {
            var state = LanternState.Empty;
            var all = CanonicalActions();
            for (int i = 0; i < actions && i < all.Length; i++)
            {
                state = state.Apply(all[i]).State;
            }

            var store = new LanternSaveStore(new DiskSaveFileSystem(), _directory);
            store.Load();
            Assert.IsTrue(store.Save(state, anchor));
        }

        /// <summary>Takes the lens off the follow camera and frames <paramref name="at"/> from <paramref name="eye"/>.</summary>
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

        private static void PlacePip(Vector3 at, Vector3 lookAt)
        {
            var pip = GameBootstrap.Instance.Pip;
            pip.Teleport(at);
            Vector3 to = lookAt - at;
            to.y = 0f;
            pip.transform.rotation = Quaternion.LookRotation(to, Vector3.up);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CapturesTheRememberingStreetAndTheContinueRecap()
        {
            // 64: the title with a mid-case save (the lantern, the window, Mr. Vale: both questions open).
            WriteCaseSave(4, LanternAnchors.Plaza);
            yield return Load();
            Assert.IsTrue(Director.Recap.Visible);
            var titleCanvas = GameBootstrap.Instance.Ui.GetComponent<Canvas>();
            yield return Shot("64_continue_recap", titleCanvas);

            // The recap of a closed save, then the street that remembers.
            WriteCaseSave(CanonicalActions().Length, LanternAnchors.Porch);
            yield return Load();
            Assert.IsTrue(Director.Recap.Stamp.activeSelf);
            yield return Shot("r_continue_recap_closed", GameBootstrap.Instance.Ui.GetComponent<Canvas>(), ReviewWidth, ReviewHeight);
            GameBootstrap.Instance.Ui.ContinueButton.onClick.Invoke();
            yield return Wait(1.5f); // the wind turns the owl now and then; let the street settle

            // 62: Kit's booth open and lit, the door open, the owl on the roof; Pip on the path looking up at it.
            var kit = CaseStage.KitBooth.Position;
            var booth = new Vector3(kit.X, kit.Y + 1.2f, kit.Z);
            PlacePip(new Vector3(0.9f, 0.05f, 6.2f), booth);
            yield return Wait(0.4f);
            var brain = Frame(new Vector3(3.6f, 2.2f, 1.8f), new Vector3(0.3f, 3.5f, kit.Z));
            yield return Shot("62_street_booth_open", Director.UiCanvas);

            // 63: the lantern string lit on Pip's porch, Pip on the path below it with the badge on her back.
            Assert.IsTrue(Director.Props.BadgeShown, "63: the badge shows after the stamp");
            Assert.Greater(Director.Props.LitOnString, 0, "63: the string has lanterns lit");
            var stringAt = LanternSet.StringAt;
            PlacePip(new Vector3(stringAt.x + 0.3f, 0.05f, stringAt.z + 3.2f), new Vector3(stringAt.x, 0f, stringAt.z));
            if (brain != null)
            {
                brain.enabled = true;
            }

            yield return Wait(0.6f);
            Frame(new Vector3(stringAt.x + 1.8f, 1.7f, stringAt.z + 6.4f), stringAt + new Vector3(0f, -0.9f, 1.2f));
            yield return Shot("63_street_lantern_string", Director.UiCanvas);

            // Review: the same booth shot during a replay (case 01's memories rest until its stamp).
            Director.Replay();
            yield return Wait(0.5f);
            Frame(new Vector3(3.6f, 2.2f, 1.8f), new Vector3(0.3f, 3.5f, kit.Z));
            yield return Shot("r_replay_booth_resting", Director.UiCanvas, ReviewWidth, ReviewHeight);
            if (brain != null)
            {
                brain.enabled = true;
            }
        }
    }
}
