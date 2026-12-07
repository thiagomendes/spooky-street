using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Flow;
using SpookyStreet.Core.Nonverbal;
using SpookyStreet.Core.World;
using SpookyStreet.Localization;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using LanternKeys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// Clue attractions in the running game, lantern case (docs/case01-lantern.md §7): the side gate creaks and swings
    /// in the breeze while Pip is near it on the street (a caption says so with the sound off), stops once she has
    /// looked at it, and swings less under reduced motion; the knocks case's attractions (S002.5b) never play, since
    /// that case is retired (D36). Fresh temporary save folder per test.
    /// </summary>
    public class ClueAttractionPlayTests : InputTestFixture
    {
        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            Localizer.ResetForTests();
            CaseDirector.UseTemporarySaveDirectory();
        }

        public override void TearDown()
        {
            AmbientMotion.ReducedMotion = false;
            base.TearDown();
        }

        private static GameBootstrap Game => GameBootstrap.Instance;

        private static CaseDirector Director => Game.Director;

        private static ClueAttractionView View => Director.Nonverbal.Attractions;

        private static IEnumerator StartGame()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            Assert.IsNotNull(GameBootstrap.Instance, "scene did not create GameBootstrap");
            Game.Ui.NewGameButton.onClick.Invoke();
            yield return Wait(0.6f);
            Assert.AreEqual(GameState.Playing, Game.Flow.State);
            Assert.IsNotNull(View, "the attractions are built with the case");
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return null;
            }
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private static IEnumerator Put(Vector3 at)
        {
            Game.Pip.Teleport(at + Vector3.up * 0.05f);
            yield return Frames(4);
        }

        private static void Do(LanternActionKind kind)
        {
            Director.Do(LanternAction.Of(kind));
            if (Director.Dialogue.IsOpen)
            {
                Director.Dialogue.Skip();
            }
        }

        private static Vector3 GateStand => LanternRoute.StandFor(LanternStage.SideGate);

        /// <summary>Records the gate leaf's largest swing over <paramref name="seconds"/>.</summary>
        private static IEnumerator Swing(float seconds, float[] max)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                max[0] = Mathf.Max(max[0], Mathf.Abs(Director.Props.GateSwingDegrees));
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator TheSideGateCreaksNearbyAndStopsOnceLookedAt()
        {
            yield return StartGame();
            var set = Director.Props;
            yield return Put(GateStand + new Vector3(0f, 0f, LanternWorld.GateAttractionRadius + 4f));
            yield return Wait(0.3f);
            Assert.IsFalse(set.GateBreeze, "out of earshot the gate is still");

            yield return Put(GateStand + new Vector3(0f, 0f, 1.5f));
            float until = Time.time + 2f;
            while (Director.Captions.CurrentKey != LanternKeys.CaptionGateCreak && Time.time < until)
            {
                yield return null;
            }

            Assert.IsTrue(set.GateBreeze, "near it, the gate swings in the breeze");
            Assert.AreEqual(LanternKeys.CaptionGateCreak, Director.Captions.CurrentKey, "its creak shows as a caption");
            var max = new float[1];
            yield return Swing(2.5f, max);
            Assert.Greater(max[0], 1f, "the leaf visibly swings");
            Assert.LessOrEqual(max[0], LanternSet.GateSwingAmplitude + 0.5f);

            // The child looks at it: the creak stops for good and the leaf settles back to open.
            Do(LanternActionKind.LookAtGate);
            yield return Frames(2);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.GateExamined));
            Assert.IsFalse(set.GateBreeze, "found, the gate stops calling");
            yield return Wait(2.5f);
            Assert.Less(Mathf.Abs(set.GateSwingDegrees), 0.5f, "the leaf rests on its own pose");
            yield return Put(GateStand + new Vector3(0f, 0f, LanternWorld.GateAttractionRadius + 4f));
            yield return Put(GateStand + new Vector3(0f, 0f, 1.5f));
            yield return Wait(0.5f);
            Assert.IsFalse(set.GateBreeze, "it never calls again");
            Assert.AreNotEqual(LanternKeys.CaptionGateCreak, Director.Captions.CurrentKey);
        }

        [UnityTest]
        public IEnumerator ReducedMotionShrinksTheGateSwing()
        {
            yield return StartGame();
            AmbientMotion.ReducedMotion = true;
            yield return Put(GateStand + new Vector3(0f, 0f, 1.5f));
            var max = new float[1];
            yield return Swing(3f, max);
            Assert.IsTrue(Director.Props.GateBreeze, "the gate still calls");
            Assert.Greater(max[0], 0.2f, "it still moves a little");
            Assert.Less(max[0], LanternSet.GateSwingAmplitude * 0.33f + 0.5f, "the swing is small under reduced motion");
        }

        [UnityTest]
        public IEnumerator TheKnocksCasesAttractionsNeverPlay()
        {
            yield return StartGame();
            foreach (var a in ClueAttractions.All)
            {
                Assert.IsFalse(View.IsPlaying(a.Id), a.Id + " belongs to the retired knocks case");
            }

            // Not even beside where those clues stood (the treehouse cloth, the loft sill).
            yield return Put(new Vector3(CaseRouteLayout.RoofMinX + 1f, CaseRouteLayout.TreehouseY, CaseRouteLayout.BridgeZ - 0.4f));
            yield return Wait(1f);
            foreach (var a in ClueAttractions.All)
            {
                Assert.IsFalse(View.IsPlaying(a.Id), a.Id + " stays silent near its old spot");
                Assert.IsFalse(View.GlintVisible(a.Id), a.Id + " shows no glint");
            }
        }
    }
}
