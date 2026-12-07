using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using LanternKeys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// Case 01 "The Lantern on Pip's Porch" (docs/case01-lantern.md), the spots a child visits: 120 the star lantern on
    /// Pip's hook, 121 the "Look up" shot (the pointy hat ducking at the round window), 122 the bench view of the whole
    /// front path, 123 the side passage with the small pointy prints, 124 June at her lookout in the loft on her first
    /// line, and 125 the loft's view out of the round window down to Pip's porch. The gate's swing is in
    /// ClueHintCaptureTests (58), the sticker memories in StickerMemoryCaptureTests, the lantern string and the badge in
    /// StreetMemoryCaptureTests (63).
    /// </summary>
    [Category("Visual")]
    public class LanternCaseCaptureTests : InputTestFixture
    {
        private const int Width = 1278;
        private const int Height = 590;
        private const float MaxMagenta = 0.005f;
        private const float Ifz = CaseRouteLayout.InteriorFrontZ;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            CaseDirector.UseTemporarySaveDirectory();
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("No graphics device (-nographics); visual captures need rendering.");
            }
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static IEnumerator Shot(string name)
        {
            var game = GameBootstrap.Instance;
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, Director.UiCanvas, name, Width, Height);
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

        private static Vector3 At(StagePoint p) => new Vector3(p.X, p.Y, p.Z);

        private static Vector3 Target(string id) => At(LanternWorld.Find(id).Position);

        /// <summary>Puts Pip at <paramref name="at"/> facing <paramref name="look"/>, the follow camera behind her.</summary>
        private static IEnumerator Stand(Vector3 at, Vector3 look, float settle = 1.4f)
        {
            var game = GameBootstrap.Instance;
            game.Pip.Teleport(at + Vector3.up * 0.05f);
            Vector3 to = look - at;
            to.y = 0f;
            game.Pip.transform.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
            game.Ui.FirstPrompt.SetActive(false);
            game.CameraRig.Orbit.RequestRecenter();
            Director.CutCamera();
            yield return Wait(settle);
            Director.Captions.Clear();
        }

        /// <summary>Holds the lens at <paramref name="eye"/> looking at <paramref name="look"/>; returns the brain.</summary>
        private static Behaviour Frame(Vector3 eye, Vector3 look)
        {
            var camera = GameBootstrap.Instance.CameraRig.OutputCamera;
            var brain = camera.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null)
            {
                brain.enabled = false;
            }

            camera.transform.position = eye;
            camera.transform.LookAt(look);
            return brain;
        }

        private static void Release(Behaviour brain)
        {
            if (brain != null)
            {
                brain.enabled = true;
            }
        }

        private static void SkipTalk()
        {
            for (int guard = 0; guard < 8 && Director.Dialogue.IsOpen; guard++)
            {
                Director.Dialogue.Skip();
            }

            Director.Captions.Clear();
        }

        /// <summary>Walks Pip into a threshold's exit zone from just outside it and waits for the page to go.</summary>
        private static IEnumerator Cross(Vector3 approach, Vector3 inZone)
        {
            var game = GameBootstrap.Instance;
            var travel = Director.Travel;
            int before = travel.Crossings;
            game.Pip.Teleport(approach);
            yield return Wait(0.8f);
            game.Pip.Teleport(inZone);
            float until = Time.time + 3f;
            while ((travel.Active || travel.Crossings == before) && Time.time < until)
            {
                yield return null;
            }

            Assert.AreEqual(before + 1, travel.Crossings, "a crossing at " + inZone);
            yield return Wait(0.3f);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CapturesTheLanternCaseSpots()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            var game = GameBootstrap.Instance;
            game.Ui.NewGameButton.onClick.Invoke();
            yield return Wait(1.0f);
            SkipTalk();
            Assert.IsTrue(Director.Lantern.Has(LanternFact.LanternGift), "the opening has hung the lantern");

            // 120: the star lantern glowing on Pip's hook, Pip on the porch below it, the Use disc offering a look.
            var lantern = Target(LanternStage.StarLantern);
            yield return Stand(new Vector3(lantern.x, 0.75f, lantern.z + 0.9f), lantern);
            Assert.IsTrue(Director.Props.StarLanternShown, "120: the star lantern is on the hook");
            // The lantern hangs from the hook arm, above the hook's foot (the target's point): frame it with Pip below.
            var hanging = new Vector3(lantern.x - LanternArt.HangX,
                lantern.y + LanternArt.HangHeight - LanternMemories.StarHangDrop, lantern.z);
            var brain = Frame(new Vector3(hanging.x + 1.8f, hanging.y + 0.3f, hanging.z + 3.6f), hanging + new Vector3(0f, -0.8f, 0f));
            yield return Shot("120_star_lantern_porch");
            Release(brain);

            // 121: "Look up" from the porch rail: the telephoto shot up the lane, the pointy hat ducking at the window.
            var rail = Target(LanternStage.WindowLook);
            yield return Stand(new Vector3(rail.x, 0.75f, rail.z + 0.7f), rail, 0.8f);
            Director.Do(LanternAction.Of(LanternActionKind.LookUp));
            Assert.AreEqual(CaseDirector.LookUpShot, Director.Bench.Shot, "121: the look-up shot");
            yield return Wait(BenchView.BlendSeconds + 0.5f);
            Director.Captions.Clear();
            Assert.IsTrue(Director.Bench.Active, "121: the shot still holds");
            Assert.IsTrue(Director.Bench.PipHidden, "121: Pip's own eyes: she is not in front of the lens");
            yield return Shot("121_look_up_window");
            SkipTalk();
            Director.Bench.End();
            yield return Wait(BenchView.BlendSeconds + 0.2f);

            // 122: on Mr. Vale's bench the view pans along Pip's whole front path: (a) where it leaves the sidewalk,
            // (b) halfway, then (122) her steps, deck and door. Nobody on it anywhere.
            var bench = Target(LanternStage.Bench);
            yield return Stand(bench + new Vector3(1.0f, 0.1f, -1.0f), bench, 0.8f);
            Director.Do(LanternAction.Of(LanternActionKind.SitOnBench));
            Assert.AreEqual(BenchView.BenchShot, Director.Bench.Shot, "122: the bench view");
            Assert.IsTrue(Director.Bench.PipHidden, "122: the view is Pip's own eyes");
            yield return Wait(BenchView.BlendSeconds + 0.1f);
            SkipTalk();
            Assert.Less(Director.Bench.PanProgress, 0.05f, "122a: still at the sidewalk end");
            yield return Shot("122a_bench_pan_sidewalk");
            float panUntil = Time.time + BenchView.HoldSeconds;
            while (Director.Bench.Active && Director.Bench.PanProgress < 0.5f && Time.time < panUntil)
            {
                yield return null;
            }

            Assert.IsTrue(Director.Bench.Active, "122b: the pan is under way");
            yield return Shot("122b_bench_pan_middle");
            while (Director.Bench.Active && Director.Bench.PanProgress < 1f && Time.time < panUntil)
            {
                yield return null;
            }

            yield return Wait(0.3f);
            Assert.IsTrue(Director.Bench.Active, "122: it rests on the porch");
            Assert.AreEqual(1f, Director.Bench.PanProgress, 1e-4f);
            yield return Shot("122_bench_view");
            Director.Bench.End();
            yield return Wait(BenchView.BlendSeconds + 0.2f);

            // 123: the side passage: Pip by the small pointy prints in the soft soil, the open gate behind them.
            var prints = Target(LanternStage.SmallPrints);
            var standAt = new Vector3(EnvironmentLayout.SideGateX, 0.1f, prints.z + 0.9f);
            Assert.IsTrue(LanternStage.InSidePassage(standAt.x, standAt.z) ||
                          LanternStage.InSidePassage(prints.x, prints.z), "123: the prints lie in the passage");
            yield return Stand(standAt, prints);
            brain = Frame(standAt + new Vector3(-1.3f, 2.3f, 2.9f), prints + new Vector3(0f, 0.2f, 0f));
            yield return Shot("123_side_passage_prints");
            Release(brain);

            if (Director.House == null || Director.Travel == null)
            {
                Assert.Ignore("Environment models are not committed: the loft is not staged.");
            }

            // 124: in by June's window; June at her lookout, on her first (shy) line.
            yield return Cross(new Vector3(-4.3f, 2.55f, CaseRouteLayout.ExteriorWindowZ),
                new Vector3(-3.36f, 2.55f, CaseRouteLayout.ExteriorWindowZ));
            var june = At(LanternStage.JuneLookoutSpot);
            var byJune = new Vector3(june.x - 1.1f, CaseRouteLayout.LoftY, june.z + 0.9f);
            yield return Stand(byJune, june, 2.0f);
            Director.Do(LanternAction.Talk(LanternWitness.June));
            yield return Wait(1.2f); // her shy hello: the small low wave (ShyHello frames 28..48)
            Assert.IsTrue(Director.Dialogue.IsOpen, "124: June speaks");
            Assert.AreEqual(LanternKeys.JuneShy, Director.Dialogue.CurrentLine.Key, "124: before the deductions she is shy");
            // From the side (the follow camera is behind Pip, who would hide June): both of them over the card.
            var side = Frame(new Vector3(june.x - 0.5f, june.y + 1.45f, june.z - 1.8f),
                new Vector3(june.x - 0.55f, june.y + 0.35f, june.z + 0.45f));
            yield return Shot("124_june_lookout");
            Release(side);
            SkipTalk();
            yield return Wait(0.5f);

            // 125: the loft's view out of the round window, down the lane to Pip's porch hook.
            var window = Target(LanternStage.WindowView);
            yield return Stand(new Vector3(window.x, window.y, window.z + 0.9f), window, 1.0f);
            Director.Do(LanternAction.Of(LanternActionKind.LookOutWindow));
            Assert.AreEqual(CaseDirector.WindowViewShot, Director.Bench.Shot, "125: the window view");
            yield return Wait(BenchView.BlendSeconds + 0.5f);
            SkipTalk();
            yield return Shot("125_window_view");
            Director.Bench.End();
        }

        /// <summary>
        /// The case's own set on its WP2 art kit in game light (126): the star on Pip's hook, the side gate open and shut,
        /// Measure (Pip's boot planted by the prints in the bed), the bed with her boot print after it, the lantern string
        /// lit over the porch and the badge on her cape (126j at play distance), Measure from the play camera (126i), the
        /// prints pointing to the gate (126h), June's bat lantern in her window (126k, 126l). The ending's poses (June hanging the bat lantern, Aunt Kit pinning
        /// the badge) are in CutsceneCaptureTests (72..74).
        /// </summary>
        [UnityTest]
        [Timeout(300000)]
        public IEnumerator CapturesTheCase01ArtKitInPlay()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            var game = GameBootstrap.Instance;
            game.Ui.NewGameButton.onClick.Invoke();
            yield return Wait(1.0f);
            SkipTalk();
            var set = Director.Props;
            Debug.Log($"[ArtKit] art models {set.ArtModels} of {LanternSet.ArtModelCount}");
            if (set.ArtModels == 0)
            {
                Assert.Ignore("Case 01 art models are not committed.");
            }

            Assert.AreEqual(LanternSet.ArtModelCount, set.ArtModels, "every piece of the kit is its art, none a greybox");

            // 126: the star lantern on Pip's hook, lit, from the path (Pip on the porch under it).
            // (the Use marker over the hook is hidden for these review shots: it sat right on the star)
            Director.Prompt.gameObject.SetActive(false);
            var star = set.StarLantern.position;
            yield return Stand(new Vector3(star.x + 0.6f, 0.75f, star.z + 0.8f), star);
            var brain = Frame(new Vector3(star.x + 1.2f, star.y + 0.05f, star.z + 2.4f), star + Vector3.down * Case01Art.StarDropToCentre);
            yield return Shot("126_kit_star_hook");
            Release(brain);

            // 126b, 126c: the side gate from the street, open (as June left it), then drawn shut.
            var gate = new Vector3(Case01Art.GateX, 0f, Case01Art.GateZ);
            yield return Stand(new Vector3(gate.x + 1.9f, 0.1f, gate.z + 4.2f), gate, 0.8f); // behind the camera
            brain = Frame(gate + new Vector3(1.6f, 1.5f, 3.2f), gate + new Vector3(0f, 0.5f, 0f));
            Debug.Log($"[ArtKit] gate leaf {set.GateLeaf?.name} at {set.GateLeaf?.position}");
            yield return Shot("126b_kit_gate_open");
            set.GateShut = true;
            yield return Wait(0.2f);
            yield return Shot("126c_kit_gate_shut");
            set.GateShut = false;
            Release(brain);

            // 126d: Measure, her left boot planted beside the middle print; 126e: the bed after it, her boot print left.
            var prints = Target(LanternStage.SmallPrints);
            yield return Stand(new Vector3(prints.x + 0.5f, 0.15f, prints.z + 0.9f), prints, 0.8f);
            Director.Do(LanternAction.Of(LanternActionKind.LookAtPrints));
            SkipTalk();
            yield return Wait(0.3f);
            Director.Do(LanternAction.Of(LanternActionKind.MeasurePrints));
            Assert.IsTrue(Director.MeasurePlayed, "126d: Pip plays Measure");
            var spot = set.MeasureSpot;
            var me = new Vector3(spot.Position.X, spot.Position.Y, spot.Position.Z);
            var face = Quaternion.Euler(0f, spot.FacingYaw, 0f);
            float planted = (Case01PoseArt.MeasurePlanted + Case01PoseArt.MeasureLifted) * 0.5f * Case01PoseArt.Measure.Seconds;
            yield return Wait(planted);
            // 126i: the same moment from the play camera, as the child sees it (her line up, no street caption left over).
            Debug.Log($"[ArtKit] measure caption '{Director.Captions.CurrentKey}' pip {game.Pip.transform.position}");
            Assert.AreNotEqual(LanternKeys.CaptionGateCreak, Director.Captions.CurrentKey, "126i: no creak caption over Measure");
            yield return Shot("126i_kit_measure_play");
            SkipTalk(); // her line about the boot closes; the Measure pose plays on
            Director.Captions.Clear();
            yield return null;
            var boot = set.BootPrintAt;
            // from her left and in front, over the pumpkins (her right is the house wall)
            brain = Frame(me + face * new Vector3(-1.1f, 1.3f, 0.8f), boot + Vector3.up * 0.2f);
            yield return Shot("126d_kit_measure");
            Release(brain);
            SkipTalk();
            yield return Wait(Case01PoseArt.Measure.Seconds);
            Assert.IsTrue(set.BootShown, "126e: her boot print stays");
            var bed = new Vector3(Case01Art.BedX, 0f, Case01Art.BedZ);
            yield return Stand(bed + new Vector3(1.4f, 0.1f, -1.6f), bed, 0.6f);
            brain = Frame(bed + new Vector3(0.9f, 1.6f, -1.5f), bed + new Vector3(-0.2f, 0f, 0.05f));
            yield return Shot("126e_kit_bed_prints");
            Release(brain);

            // 126h: the prints from above and behind them: their toes point along the passage to the little side gate.
            brain = Frame(prints + new Vector3(0.9f, 2.6f, -1.9f), prints + new Vector3(0.15f, 0f, 1.1f));
            yield return Shot("126h_kit_prints_toward_gate");
            Release(brain);

            // 126f: the lantern string lit over Pip's porch (the case stamped: who, way and the big one); 126g the badge on
            // her cape, from behind her on the porch.
            var stamped = LanternState.FromFacts(new[]
            {
                LanternFact.LanternGift, LanternFact.SolvedWho, LanternFact.SolvedWay, LanternFact.JuneMet, LanternFact.CaseStamped,
            });
            set.Apply(stamped, false);
            Assert.AreEqual(3, set.LitOnString, "126f: who, way and the big one");
            yield return Stand(new Vector3(0f, 0.75f, -13.4f), new Vector3(0f, 0.75f, -10f), 0.8f);
            var stringAt = LanternSet.StringAt;
            brain = Frame(new Vector3(0.6f, 1.6f, -11.6f), stringAt + new Vector3(0f, -0.2f, 0f));
            yield return Shot("126f_kit_string_lit");
            Release(brain);
            Assert.IsTrue(set.BadgeShown, "126g: the badge on her cape");
            var pip = game.Pip.transform;
            var badge = set.Badge.position;
            brain = Frame(badge - pip.forward * 1.1f + pip.right * 0.35f + Vector3.up * 0.25f, badge);
            yield return Shot("126g_kit_badge_cape");
            Release(brain);

            // 126j: the badge at play distance, from the play camera behind her on the porch.
            yield return Wait(0.3f);
            yield return Shot("126j_kit_badge_play");

            // 126k: the bat lantern in June's own window (the owl house's west wall) as "the street remembers" frames it;
            // 126l the same window from the lane.
            Assert.IsTrue(set.JuneWindowBat.activeSelf, "126k: the bat lantern in June's window after the stamp");
            var hook = LanternPoseStaging.JuneWindowOutsideHook;
            var window = new Vector3(hook.X, hook.Y - 0.4f, hook.Z);
            brain = Frame(new Vector3(-5.2f, 2.05f, 11.75f), window);
            yield return Shot("126k_kit_june_window_bat");
            brain = Frame(new Vector3(-1.4f, 1.6f, 3.6f), window);
            yield return Shot("126l_kit_june_window_lane");
            Release(brain);
            set.Apply(Director.Lantern, false);
            Director.Prompt.gameObject.SetActive(true);
        }
    }
}
