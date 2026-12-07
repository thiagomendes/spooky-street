using System.Collections;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Cutscenes;
using SpookyStreet.Core.Flow;
using SpookyStreet.Core.World;
using SpookyStreet.Localization;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using N = SpookyStreet.Core.Case.LanternNotebook;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// Case 01's WP2 art kit in the running street (docs/case01-lantern-art.md) and the WP6 poses where the case calls
    /// for them (docs/case01-lantern-poses.md): every piece is its art on its own atlas, the gate's leaf is there and
    /// open, the star hangs by its ring; Measure plants Pip's boot by the prints; June's shy hello; the ending's fold,
    /// window and badge poses carry their props and put everything back, played through or skipped.
    /// </summary>
    public class LanternArtKitPlayTests
    {
        private static readonly string[] Who = { N.WindowGirl, N.StarLantern, N.SmallPrints };
        private static readonly string[] Way = { N.ValeWatch, N.SideGate };

        [SetUp]
        public void Setup()
        {
            Localizer.ResetForTests();
            CaseDirector.UseTemporarySaveDirectory();
            CaseCutscenes.AutoPlayOpening = false;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        private static GameBootstrap Game => GameBootstrap.Instance;

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static IEnumerator NewGame()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            Assert.IsNotNull(GameBootstrap.Instance);
            Game.Ui.NewGameButton.onClick.Invoke();
            for (int i = 0; i < 6; i++)
            {
                yield return null;
            }

            Assert.AreEqual(GameState.Playing, Game.Flow.State);
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return null;
            }
        }

        private static bool KitImported => Resources.Load<GameObject>(Case01Art.Folder + "/" + Case01Art.StarLantern) != null &&
                                            Resources.Load<GameObject>(Case01Art.Folder + "/" + Case01Art.SideGate) != null;

        private static string BaseMapOf(Renderer renderer)
        {
            var material = renderer.sharedMaterial;
            if (material == null)
            {
                return null;
            }

            var texture = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : material.mainTexture;
            return texture != null ? texture.name : null;
        }

        private static Transform Child(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        [UnityTest]
        public IEnumerator TheSetBuildsEveryPieceOfTheKitOnItsOwnAtlas()
        {
            yield return NewGame();
            if (!KitImported)
            {
                Assert.Ignore("Case 01 art models are not committed.");
            }

            var set = Director.Props;
            Assert.IsTrue(LanternSet.UseArtKit);
            Assert.AreEqual(LanternSet.ArtModelCount, set.ArtModels, "every piece is its art");
            var greybox = set.GetComponentsInChildren<Transform>(true).Where(t => t.name.EndsWith(LanternSet.GreyboxSuffix)).Select(t => t.name).ToList();
            CollectionAssert.IsEmpty(greybox, "no greybox stand-in is left");

            // Each model draws with its own atlas (the yard pieces on Case01Yard, never the props atlas).
            foreach (string model in new[] { Case01Art.SideGate, Case01Art.SidePassageHedge, Case01Art.PumpkinBed, Case01Art.PointyPrints,
                         Case01Art.PipBootPrint, Case01Art.StarLantern, Case01Art.OrangeScrap, Case01Art.LanternString })
            {
                var piece = Child(set.transform, model);
                Assert.IsNotNull(piece, model + " is in the set");
                string expected = Case01Art.AtlasOf(model) + ModelKit.BaseColorSuffix;
                foreach (var renderer in piece.GetComponentsInChildren<Renderer>(true))
                {
                    Assert.AreEqual(expected, BaseMapOf(renderer), $"{model}/{renderer.name} uses its own atlas");
                }
            }

            // The gate's leaf is there, drawn, and stands in the passage's opening (it was lost on the wrong atlas).
            var leaf = set.GateLeaf;
            Assert.IsNotNull(leaf, "the gate has its leaf");
            // (the latch's down part is hidden by design while the gate stands open, so only the shown parts count)
            var leafRenderers = leaf.GetComponentsInChildren<Renderer>(false);
            Assert.IsNotEmpty(leafRenderers, "the leaf has its pickets");
            var bounds = leafRenderers[0].bounds;
            foreach (var r in leafRenderers)
            {
                Assert.IsTrue(r.enabled, r.name + " is drawn");
                bounds.Encapsulate(r.bounds);
            }

            Debug.Log($"[ArtKit] gate leaf bounds {bounds.center} size {bounds.size}");
            Assert.Less(Mathf.Abs(bounds.center.x - Case01Art.GateX), 1.2f, "the leaf is at the gate");
            Assert.Less(Mathf.Abs(bounds.center.z - Case01Art.GateZ), 1.2f);
            Assert.Greater(bounds.size.y, 0.5f, "a full leaf, not a sliver");

            // The gate and its hedges stand on the ground; the star hangs by its ring from Pip's hook.
            var gate = Child(set.transform, Case01Art.SideGate);
            Assert.Less(Mathf.Abs(gate.position.y), 0.2f, "the gate stands on the ground");
            var hang = Director.Living != null && Director.Living.Set != null && Director.Living.Set.PorchLantern != null
                ? Director.Living.Set.PorchLantern.position
                : set.StarLantern.position;
            Assert.Less(Vector3.Distance(hang, set.StarLantern.position), 0.01f, "the star's ring is at the hook's hang point");
            Assert.IsNotNull(set.BedLight, "a warm light over the bed");

            // The orange scrap lies just over the lawn's swells.
            var scrap = Child(set.transform, Case01Art.OrangeScrap);
            var spot = LanternStage.OrangeScrapSpot;
            Assert.IsTrue(Physics.Raycast(new Vector3(spot.X, 3f, spot.Z), Vector3.down, out var hit, 6f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore));
            Assert.AreEqual(hit.point.y + LanternSet.FlatPropLift, scrap.position.y, 0.005f, "lifted 2 cm over the ground");

            // Case 01's badge shows its first step only.
            var badge = set.SpawnBadge(null);
            Assert.IsNotNull(badge);
            for (int i = 0; i < Case01Art.BadgeSteps.Count; i++)
            {
                var step = Child(badge.transform, Case01Art.BadgeSteps[i]);
                Assert.IsNotNull(step, Case01Art.BadgeSteps[i]);
                Assert.AreEqual(i == 0, step.gameObject.activeSelf, Case01Art.BadgeSteps[i]);
            }

            Object.Destroy(badge);

            // The badge on her cape rides the cape bone where the contract measures it in Idle (pinned on her bind pose it
            // sank into the cape once Idle played).
            yield return Wait(0.5f);
            var pip = Game.Pip.transform;
            Assert.AreEqual(Case01Art.BadgeMountBone, set.Badge.parent.name, "the badge rides her cape");
            var local = pip.InverseTransformPoint(set.Badge.position);
            Debug.Log($"[ArtKit] badge local to Pip {local:F3}");
            Assert.AreEqual(0f, local.x, 0.035f, "centred on her back");
            Assert.AreEqual(Case01Art.BadgeHeight, local.y, 0.035f, "at the contract's height");
            Assert.AreEqual(-Case01Art.BadgeBehind, local.z, 0.035f, "on the cape's surface, behind her");
        }

        [UnityTest]
        public IEnumerator MeasurePlantsPipsBootBesideThePrints()
        {
            yield return NewGame();
            var director = Director;
            director.Do(LanternAction.Of(LanternActionKind.LookAtPrints));
            director.Dialogue.Skip();
            yield return null;
            director.Do(LanternAction.Of(LanternActionKind.MeasurePrints));
            var set = director.Props;
            var spot = set.MeasureSpot;
            var pip = Game.Pip.transform;
            Assert.Less(Flat(pip.position, new Vector3(spot.Position.X, 0f, spot.Position.Z)), 0.02f, "Pip stands at her Measure mark");
            Assert.AreEqual(spot.FacingYaw, pip.eulerAngles.y, 0.5f, "turned so the prints are where the clip expects them");
            Assert.IsTrue(set.BootShown, "her boot print stays after it");
            Assert.IsTrue(LanternStage.InSidePassage(pip.position.x, pip.position.z));

            // While she measures, no sound caption from the street drops in over her (the gate's creak, a cheer).
            Assert.IsTrue(director.MomentHeld, "Measure is a held moment");
            director.Captions.ShowKey(SpookyStreet.Core.Localization.LocalizationKeys.Lantern.CaptionGateCreak, () => Vector3.zero);
            Assert.AreNotEqual(SpookyStreet.Core.Localization.LocalizationKeys.Lantern.CaptionGateCreak, director.Captions.CurrentKey,
                "sound captions wait while a moment is held");
            if (!director.MeasurePlayed)
            {
                Assert.Ignore("Pip's model or her Measure clip is not imported.");
            }

            float planted = (Case01PoseArt.MeasurePlanted + Case01PoseArt.MeasureLifted) * 0.5f * Case01PoseArt.Measure.Seconds;
            yield return Wait(planted);
            var foot = Child(pip, "Foot_L");
            Assert.IsNotNull(foot, "Pip has her Foot_L bone");
            float gap = Flat(foot.position, set.BootPrintAt);
            Debug.Log($"[ArtKit] Foot_L {foot.position} boot print {set.BootPrintAt} gap {gap:F3} pip {pip.position}");
            Assert.Less(gap, 0.08f, "her planted boot is on her boot print");
            Assert.Less(Mathf.Abs(pip.position.y - spot.Position.Y), 0.06f, "she stands on the bed's soil");
        }

        [UnityTest]
        public IEnumerator JuneGivesHerShyHelloBeforeTheDeductions()
        {
            yield return NewGame();
            var june = Director.Cast != null ? Director.Cast.June : null;
            if (june == null || june.Avatar == null || !june.Avatar.HasClip(CharacterClips.ShyHello))
            {
                Assert.Ignore("June's model or her ShyHello clip is not imported.");
            }

            Director.Do(LanternAction.Talk(LanternWitness.June));
            Assert.AreEqual(SpookyStreet.Core.Localization.LocalizationKeys.Lantern.JuneShy, Director.Dialogue.CurrentLine.Key);
            Assert.AreEqual(CharacterClips.ShyHello, june.Avatar.OneShot, "her shy hello plays with her line");
        }

        /// <summary>Plays to both deductions, meets June (the stamp) and skips to the ending.</summary>
        private static IEnumerator ToTheEnding()
        {
            var director = Director;
            foreach (var action in new[]
                     {
                         LanternAction.Of(LanternActionKind.LookAtLantern), LanternAction.Of(LanternActionKind.LookUp),
                         LanternAction.Talk(LanternWitness.Vale), LanternAction.Of(LanternActionKind.SitOnBench),
                         LanternAction.Of(LanternActionKind.LookAtGate), LanternAction.Of(LanternActionKind.LookAtPrints),
                     })
            {
                director.Do(action);
                director.Dialogue.Skip();
                yield return null;
                director.Bench.End();
            }

            Assert.IsNotNull(director.SolveQuestion(N.QuestionWho, Who));
            Assert.IsNotNull(director.SolveQuestion(N.QuestionWay, Way));
            director.Do(LanternAction.Talk(LanternWitness.June));
            Assert.IsTrue(director.Lantern.Stamped);
            var player = director.Cutscenes.Player;
            float until = Time.time + 60f;
            while (player.LastId != LanternCutscenes.EndingId && Time.time < until)
            {
                if (director.Dialogue.IsOpen)
                {
                    director.Dialogue.Skip();
                }
                else if (player.Active && player.LastId == C01Cutscenes.RevealId)
                {
                    player.SkipNow();
                }

                yield return null;
            }

            Assert.AreEqual(LanternCutscenes.EndingId, player.LastId, "the ending plays");
        }

        private static IEnumerator Until(string beatId, float beatTime)
        {
            var player = Director.Cutscenes.Player;
            float until = Time.time + 60f;
            while (player.Active && Time.time < until)
            {
                var playback = player.Playback;
                if (playback != null && playback.Beat != null && playback.Beat.Id == beatId && playback.BeatTime >= beatTime)
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail($"never reached {beatId} at {beatTime:F2}s");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator TheEndingsPosesCarryTheirPropsAndPutEverythingBack()
        {
            yield return NewGame();
            var director = Director;
            var kit = director.Cast != null ? director.Cast.Kit : null;
            yield return ToTheEnding();
            var poses = director.Cutscenes.Poses;
            var set = director.Props;

            // 1. The fold: Pip at the lantern table, the bat lantern in her hand, then on the table.
            yield return Until("fold", 0.2f);
            Assert.IsFalse(set.BadgeShown, "from the stamp the badge waits for Aunt Kit's press");
            bool art = poses.Played.Contains(PipClips.FoldLantern);
            float fold = Case01PoseArt.FoldLantern.Seconds;
            yield return Until("fold", (Case01PoseArt.FoldShow + Case01PoseArt.FoldSetDown) * 0.5f * fold);
            if (poses.FoldedBat != null && art)
            {
                Assert.IsTrue(poses.FoldedBat.gameObject.activeSelf, "the finished bat lantern shows in her hand");
                var fingers = Child(Game.Pip.transform, "Fingers_L");
                Assert.Less(Vector3.Distance(fingers.position, poses.FoldedBat.position), 0.1f, "hanging from her left hand");
            }

            // 2. The window: June at her window, the lantern hung on its hook.
            float hang = Case01PoseArt.HangLantern.Seconds;
            yield return Until("window", Case01PoseArt.HangRelease * hang + 0.3f);
            var june = director.Cast != null ? director.Cast.June : null;
            if (june != null)
            {
                var stand = LanternPoseStaging.HangStand(LanternPoseStaging.JuneWindowHook, LanternPoseStaging.JuneWindowYaw);
                Assert.Less(Flat(june.transform.position, new Vector3(stand.Position.X, 0f, stand.Position.Z)), 0.02f, "June at her window");
                CollectionAssert.Contains(poses.Played, CharacterClips.HangLantern);
            }

            if (poses.HungBat != null)
            {
                var hook = LanternPoseStaging.JuneWindowHook;
                Assert.Less(Vector3.Distance(new Vector3(hook.X, hook.Y, hook.Z), poses.HungBat.position), 0.01f, "the bat lantern on the hook");
            }

            // 4. The badge: Aunt Kit behind Pip with the badge in her hand (the first shot sees it); the cape's badge only
            //    after the press (the second shot, from behind Pip).
            float pin = Case01PoseArt.PinBadge.Seconds;
            yield return Until("badge_show", Case01PoseArt.PinShow * pin);
            if (kit != null && poses.Played.Contains(CharacterClips.PinBadge))
            {
                var pip = Game.Pip.transform;
                var spot = LanternPoseStaging.KitPin(new CastSpot(pip.position.x, pip.position.y, pip.position.z, pip.eulerAngles.y));
                Assert.Less(Flat(kit.transform.position, new Vector3(spot.Position.X, 0f, spot.Position.Z)), 0.02f, "Kit kneels behind Pip");
                Assert.IsFalse(kit.enabled, "no greeting wave over the pose");
                if (poses.CarriedBadge != null)
                {
                    Assert.IsTrue(poses.CarriedBadge.gameObject.activeSelf, "the badge in her hand");
                    Assert.IsFalse(set.BadgeShown, "not on the cape before the press");
                    var view = Game.CameraRig.OutputCamera.WorldToViewportPoint(poses.CarriedBadge.position);
                    Assert.IsTrue(view.z > 0f && view.x > 0.1f && view.x < 0.9f && view.y > 0.1f && view.y < 0.9f,
                        "the shot sees the badge in her hand: " + view);
                }

                yield return Until("badge", Mathf.Max(0.05f, Case01PoseArt.PinPat1 * pin - (LanternCutscenes.BadgeShowSeconds - 0.05f)));
                Assert.IsTrue(set.BadgeShown, "on the cape from the press");
                if (poses.CarriedBadge != null)
                {
                    Assert.IsFalse(poses.CarriedBadge.gameObject.activeSelf, "the copy is gone at the press");
                }
            }

            var player = director.Cutscenes.Player;
            float until = Time.time + 40f;
            while (player.Active && Time.time < until)
            {
                yield return null;
            }

            Assert.IsFalse(player.Active, "the ending ends");
            yield return null;
            Assert.IsNull(poses.FoldedBat, "the props are gone");
            Assert.IsNull(poses.HungBat);
            Assert.IsNull(poses.CarriedBadge);
            Assert.IsTrue(set.BadgeShown, "the badge stays on her cape");
            if (kit != null)
            {
                Assert.IsTrue(kit.enabled, "Aunt Kit is herself again");
                Assert.Greater(Flat(kit.transform.position, Game.Pip.transform.position), 1.5f, "and back where she was, not on Pip's porch");
            }

        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator SkippingTheEndingDuringTheBadgePutsEverythingBack()
        {
            yield return NewGame();
            var director = Director;
            var kit = director.Cast != null ? director.Cast.Kit : null;
            Vector3 kitWas = kit != null ? kit.transform.position : Vector3.zero;
            yield return ToTheEnding();
            yield return Until("badge_show", Case01PoseArt.PinShow * Case01PoseArt.PinBadge.Seconds);
            var poses = director.Cutscenes.Poses;
            director.Cutscenes.Player.SkipNow();
            float until = Time.time + 10f;
            while (director.Cutscenes.Player.Active && Time.time < until)
            {
                yield return null;
            }

            yield return null;
            Assert.IsNull(poses.CarriedBadge, "the carried badge is gone");
            Assert.IsTrue(director.Props.BadgeShown, "the badge is on her cape");
            if (kit != null)
            {
                Assert.IsTrue(kit.enabled);
                Assert.Less(Vector3.Distance(kitWas, kit.transform.position), 0.05f, "Aunt Kit is back where she was");
            }
        }
    }
}
