using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Controls;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Flow;
using SpookyStreet.Core.Nonverbal;
using SpookyStreet.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using LanternKeys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// S003a in the running game (docs/S003a-pass.md), on the lantern case: talking to a witness plays their testimony
    /// gesture on the line that has one (Mr. Vale's watch on his repeat; the lantern case's other lines have none) (<see cref="Core.Characters.LineGestures"/>), and a tier-1 hint makes Pip glance toward the side the
    /// area lies on while she stands (<see cref="HintPresentation.PipGlance"/>). Fresh temporary save folder per test.
    /// </summary>
    public class TestimonyGesturePlayTests : InputTestFixture
    {
        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            CaseDirector.UseTemporarySaveDirectory();
            ControlSchemeTracker.Override = null;
        }

        public override void TearDown()
        {
            ControlSchemeTracker.Override = null;
            base.TearDown();
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static IEnumerator StartGame()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            Assert.IsNotNull(GameBootstrap.Instance, "scene did not create GameBootstrap");
            GameBootstrap.Instance.Ui.NewGameButton.onClick.Invoke();
            yield return Wait(0.6f);
            Assert.AreEqual(GameState.Playing, GameBootstrap.Instance.Flow.State);
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return null;
            }
        }

        /// <summary>Closes the conversation and any memory replay it started.</summary>
        private static IEnumerator CloseTalk()
        {
            Director.Dialogue.Skip();
            yield return Wait(0.3f);
            if (Director.Nonverbal.MemoryReplay.Active)
            {
                Director.Nonverbal.MemoryReplay.End(false);
            }

            yield return Wait(0.3f);
            Director.Captions.Clear();
        }

        [UnityTest]
        public IEnumerator ATestimonyTalkPlaysTheSpeakersGestureOnItsLine()
        {
            yield return StartGame();
            var game = GameBootstrap.Instance;
            var layer = Director.Nonverbal;
            var bea = game.Witnesses.Bea;
            var vale = game.Witnesses.Vale;
            if (bea == null || vale == null || bea.Avatar == null || !bea.Avatar.HasClip(CharacterClips.ShadeEyes) ||
                vale.Avatar == null || !vale.Avatar.HasClip(CharacterClips.CheckWatch))
            {
                Assert.Ignore("The witness models with the S003a gestures are not committed.");
            }

            Director.Captions.Clear();

            // Bea's lantern lines (what she saw of the dark porch) carry no gesture: she stays as she is.
            float beaYaw = bea.transform.eulerAngles.y;
            Director.Do(LanternAction.Talk(LanternWitness.Bea));
            Assert.AreEqual(LanternKeys.BeaDarkPorch, Director.Dialogue.CurrentLine.Key);
            yield return Wait(0.9f);
            Assert.IsNull(layer.LastTestimonyGesture, "no gesture on her line");
            Assert.IsFalse(bea.Gesturing);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(bea.transform.eulerAngles.y, beaYaw)), 1f, "and no turn");
            yield return CloseTalk();

            // Mr. Vale's first account has no gesture (the path he watched is what it is about).
            Director.Do(LanternAction.Talk(LanternWitness.Vale));
            Assert.AreEqual(LanternKeys.ValeWatch, Director.Dialogue.CurrentLine.Key);
            yield return Wait(0.9f);
            Assert.IsFalse(vale.Gesturing, "no gesture on his first line");
            Assert.IsNull(layer.LastTestimonyGesture);
            yield return CloseTalk();

            // On his repeat he checks his watch, seated, without turning on his bench.
            float valeYaw = vale.transform.eulerAngles.y;
            Director.Do(LanternAction.Talk(LanternWitness.Vale));
            Assert.AreEqual(LanternKeys.ValeRepeat, Director.Dialogue.CurrentLine.Key);
            yield return Wait(0.9f);
            Assert.AreEqual(CharacterClips.CheckWatch, layer.LastTestimonyGesture);
            Assert.AreSame(vale, layer.LastTestimonyGestureBy);
            Assert.IsTrue(vale.Gesturing, "he checks his watch");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(vale.transform.eulerAngles.y, valeYaw)), 0.5f, "he stays put on his bench");

            // A line skipped before its moment drops its gesture.
            yield return CloseTalk();
            yield return Wait(2.6f);
            Assert.IsFalse(vale.Gesturing);
            Director.Do(LanternAction.Talk(LanternWitness.Vale));
            Assert.AreEqual(LanternKeys.ValeRepeat, Director.Dialogue.CurrentLine.Key);
            Director.Dialogue.Skip();
            yield return Wait(0.9f);
            Assert.IsFalse(vale.Gesturing, "the line was gone before the watch came up");
            yield return CloseTalk();
        }

        [UnityTest]
        public IEnumerator ATierOneHintMakesPipGlanceTowardTheArea()
        {
            yield return StartGame();
            var game = GameBootstrap.Instance;
            var animator = game.Pip.GetComponent<PipAvatar>().Animator;
            if (animator == null || !animator.HasClip(PipClips.GlanceLeft))
            {
                Assert.Ignore("Pip.fbx with the glance clips is not committed.");
            }

            // "Who" is covered and the bench view is found, so the hint leads to the side passage. Pip stands out on
            // the lane, 6 m from it, facing west: the passage lies to her left.
            foreach (var action in new[]
                     {
                         LanternAction.Of(LanternActionKind.LookAtLantern), LanternAction.Of(LanternActionKind.LookUp),
                         LanternAction.Talk(LanternWitness.Nana), LanternAction.Of(LanternActionKind.SitOnBench),
                     })
            {
                Director.Do(action);
                Director.Dialogue.Skip();
                Director.Bench.End();
                yield return null;
            }

            Director.Captions.Clear();
            Assert.AreEqual(LanternObjective.SidePassage, LanternHints.ObjectiveFor(Director.Lantern));
            var layer = Director.Nonverbal;
            var guide = layer.Guide;
            var passage = LanternHints.AreaFor(LanternObjective.SidePassage).Centre;
            game.Pip.Teleport(new Vector3(passage.X, 0.15f, passage.Z + 6f));
            game.Pip.transform.rotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
            yield return Wait(1.2f);
            Assert.IsTrue(game.Pip.Grounded, "Pip stands");

            layer.RadioButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(guide.BreezeActive, "tier 1 nudges");
            Assert.AreEqual(PipClips.GlanceLeft, guide.PipGlance, "she glances toward the side passage, on her left");
            Assert.AreEqual(PipClips.GlanceLeft, animator.OneShot);
            yield return Wait(1.6f);
            Assert.IsNull(animator.OneShot, "the glance ends; the breeze carries on");
            Assert.IsTrue(guide.BreezeActive);

            // Facing the yard: it is in front of her, so she does not glance (the breeze and the glow show it).
            var yard = LanternHints.AreaFor(LanternObjective.SidePassage);
            Vector3 to = new Vector3(yard.Centre.X, 0f, yard.Centre.Z) - new Vector3(game.Pip.transform.position.x, 0f,
                game.Pip.transform.position.z);
            game.Pip.transform.rotation = Quaternion.LookRotation(to.normalized, Vector3.up);
            yield return Wait(0.3f);
            Assert.IsTrue(guide.StartBreeze(LanternObjective.SidePassage));
            Assert.IsNull(guide.PipGlance, "the area is ahead of her");
            Assert.IsNull(animator.OneShot);

            // Reduced motion: no glance either.
            game.Pip.transform.rotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
            yield return Wait(0.3f);
            var reduced = guide.ReducedMotion;
            guide.ReducedMotion = () => true;
            Assert.IsTrue(guide.StartBreeze(LanternObjective.SidePassage));
            Assert.IsNull(guide.PipGlance, "reduced motion keeps Pip still");
            guide.ReducedMotion = reduced;

            // Standing again with the yard to her left she glances; then the radio's second press is the trail: no glance.
            Assert.IsTrue(guide.StartBreeze(LanternObjective.SidePassage));
            Assert.AreEqual(PipClips.GlanceLeft, guide.PipGlance, "standing again with the yard to her left");
            yield return Wait(1.6f);
            layer.RadioButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(guide.Active, "tier 2: the bats");
            Assert.IsNull(animator.OneShot, "the bats lead; Pip does not glance again");
        }
    }
}
