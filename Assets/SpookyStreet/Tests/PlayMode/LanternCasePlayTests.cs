using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Cutscenes;
using SpookyStreet.Core.Flow;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.Save;
using SpookyStreet.Core.World;
using SpookyStreet.LivingStreet;
using SpookyStreet.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using LanternKeys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;
using N = SpookyStreet.Core.Case.LanternNotebook;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// Case 01 "The Lantern on Pip's Porch" played in the running game (docs/case01-lantern.md): the canonical route and a
    /// curious child's route through the real Use targets, the child's own deductions, the stamp and its payoff; a resume
    /// at every major step; the side passage walked by keyboard and by stick through its colliders; and the crowd kept
    /// 1.5 m from every clue while the case is open. Every test runs against a fresh temporary save folder.
    /// </summary>
    public class LanternCasePlayTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private Gamepad _pad;
        private string _saves;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _pad = InputSystem.AddDevice<Gamepad>();
            Localizer.ResetForTests();
            _saves = CaseDirector.UseTemporarySaveDirectory();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            base.TearDown();
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            Assert.IsNotNull(GameBootstrap.Instance, "scene did not create GameBootstrap");
            Assert.IsNotNull(Director, "GameBootstrap did not create the case director");
        }

        private static IEnumerator StartGame()
        {
            yield return Load();
            GameBootstrap.Instance.Ui.NewGameButton.onClick.Invoke();
            yield return Frames(10);
            Assert.AreEqual(GameState.Playing, GameBootstrap.Instance.Flow.State);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return null;
            }
        }

        private IEnumerator Tap(KeyControl key)
        {
            Press(key, queueEventOnly: true);
            yield return null;
            yield return null;
            Release(key, queueEventOnly: true);
            yield return null;
        }

        /// <summary>Closes every card the last step opened (lines advance one by one, as a child taps through them).</summary>
        private static bool ScreenBusy =>
            Director.Dialogue.IsOpen || Director.Notebook.IsOpen || Director.Cutscenes.Playing || Director.Cutscenes.RevealPending ||
            Director.RevealLinesWaiting;

        /// <summary>
        /// Reads the cards to their end and closes the notebook; after the stamp, June's reveal lines, the reveal and the
        /// ending play on (skipped here: their own tests watch them) until the screen is free for a few frames.
        /// </summary>
        private static IEnumerator CloseCards()
        {
            float until = Time.time + 60f;
            int free = 0;
            while (free < 6 && Time.time < until)
            {
                if (!ScreenBusy)
                {
                    free++;
                    yield return null;
                    continue;
                }

                free = 0;
                yield return Wait(0.25f);
                if (Director.Cutscenes.Playing)
                {
                    Director.Cutscenes.Player.SkipNow();
                }
                else if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Advance();
                }
                else if (Director.Notebook.IsOpen)
                {
                    Director.Notebook.Close();
                }
            }

            yield return Frames(3);
            Assert.IsFalse(Director.Dialogue.IsOpen || Director.Notebook.IsOpen, "the cards close");
            Assert.IsFalse(Director.Cutscenes.Playing, "nothing plays on");
        }

        private static Vector3 Of(StagePoint p) => new Vector3(p.X, p.Y, p.Z);

        private static void Place(Vector3 at, Vector3 lookAt)
        {
            var pip = GameBootstrap.Instance.Pip;
            pip.Teleport(at);
            Vector3 to = lookAt - at;
            to.y = 0f;
            if (to.sqrMagnitude > 1e-4f)
            {
                pip.transform.rotation = Quaternion.LookRotation(to, Vector3.up);
            }

            Director.CutCamera();
        }

        private static Vector3 StandFor(string id) => LanternRoute.StandFor(id);

        /// <summary>Walks up to a target the way a child does, checks the Use disc offers it with its verb, and uses it.</summary>
        private IEnumerator UseTarget(string id)
        {
            var point = LanternWorld.Find(id);
            Place(StandFor(id), Of(point.Position));
            yield return Wait(0.6f);
            var current = Director.Targets.Current;
            Assert.IsNotNull(current, "no Use target near " + id + " (Pip at " + GameBootstrap.Instance.Pip.transform.position + ")");
            Assert.AreEqual(id, current.Id, "the Use disc picks the target Pip faces");
            Assert.AreEqual(LanternWorld.VerbKey(id, Director.Lantern), GameBootstrap.Instance.Ui.UseVerbKey, "the disc shows its verb");
            Assert.AreNotEqual(SpookyStreet.Core.Localization.LocalizationKeys.Verbs.Knock, GameBootstrap.Instance.Ui.UseVerbKey,
                "the lantern case never knocks");
            yield return Tap(_keyboard.eKey);
            yield return Frames(2);
        }

        /// <summary>Rings Nana Pearl's bell three times, as at every door; her answer is the case's testimony.</summary>
        private static IEnumerator RingNana()
        {
            var stage = Director.Living;
            var pearl = LivingStreetLayout.Door(LivingStreetLayout.Pearl);
            Place(new Vector3(pearl.StandX, 0.1f, pearl.StandZ - 0.3f), new Vector3(pearl.DoorX, 1f, pearl.DoorZ));
            var answered = new List<string>();
            Action<string> listen = answered.Add;
            stage.Happened += listen;
            float until = Time.realtimeSinceStartup + 90f;
            Time.timeScale = 3f;
            while (!Director.Lantern.Has(LanternFact.NanaSpoke) && Time.realtimeSinceStartup < until)
            {
                if (Director.Dialogue.IsOpen)
                {
                    break;
                }

                if (stage.Doors.CanRing(pearl.Id, Ringer.Pip) && Director.Targets.ExtraActive &&
                    Director.Targets.VerbKey == SpookyStreet.Core.Localization.LocalizationKeys.LivingStreet.VerbRing)
                {
                    Director.Targets.Interact();
                }

                yield return null;
            }

            Time.timeScale = 1f;
            stage.Happened -= listen;
            Assert.IsTrue(Director.Lantern.Has(LanternFact.NanaSpoke), "Nana Pearl answers Pip's ring with her testimony");
            CollectionAssert.Contains(answered, "the case answers at " + pearl.Id);
            Assert.IsTrue(Director.Dialogue.IsOpen, "her line plays on the speech card");
            Assert.AreEqual(LanternKeys.NanaHat, Director.Dialogue.CurrentLine.Key);
            Assert.AreEqual(SpookyStreet.Core.Localization.LocalizationKeys.LivingStreet.SpeakerPearl, Director.Dialogue.ShownNameKey,
                "her name tab reads Nana Pearl");
        }

        private static void Solve(string questionId)
        {
            var question = N.Question(questionId);
            var set = N.CanonicalAnswer(question, Director.Lantern);
            Assert.IsNotNull(set, questionId + " can be answered with the stickers found");
            Assert.IsNotNull(Director.SolveQuestion(questionId, set), "the child's right set solves " + questionId);
        }

        private static IEnumerator IntoTheLoft()
        {
            Assume.That(GameBootstrap.Instance.Environment.UsesModels, "the loft is part of the owl house models");
            LanternWorld.TryGetAnchor(LanternAnchors.Loft, out var loft);
            Place(Of(loft), Of(LanternStage.JuneLookoutSpot));
            yield return Wait(0.5f);
            Assert.IsTrue(CaseRouteLayout.Inside(GameBootstrap.Instance.Pip.transform.position.x, GameBootstrap.Instance.Pip.transform.position.z));
        }

        // ------------------------------------------------------------------------------------------------- routes

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TheCanonicalRouteEndsWithTheChildsOwnDeductionsAndJuneInTheLoft()
        {
            yield return StartGame();
            var set = Director.Props;
            Assert.IsTrue(Director.Lantern.Has(LanternFact.LanternGift), "the intro lights the star lantern on Pip's hook");
            Assert.IsTrue(set.StarLanternShown, "it hangs on her hook");
            Assert.IsTrue(File.Exists(LanternSaveStore.PathsFor(_saves).Latest), "the gift autosaves");
            yield return Wait(0.5f);
            Assert.IsTrue(Director.Living == null || !Director.Living.PorchOpen,
                "while the radio points at her porch, no group turns in at her steps (a crowd there would point)");

            // Pip's porch: the lantern on the hook, then "Look up" at the rail (the hat ducks at the round window).
            yield return UseTarget(LanternStage.StarLantern);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.LanternSeen));
            Assert.AreEqual(LanternKeys.ExamineStarLantern, Director.Dialogue.CurrentLine.Key);
            yield return CloseCards();
            yield return UseTarget(LanternStage.WindowLook);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.WindowGirl));
            Assert.AreEqual(CaseDirector.LookUpShot, Director.Bench.Shot, "the camera frames the round window up the lane");
            yield return CloseCards();
            yield return Wait(0.3f);
            Assert.IsTrue(LanternWorld.PorchOpen(Director.Lantern), "the radio now points away from her porch");
            Assert.IsTrue(Director.Living == null || Director.Living.PorchOpen,
                "with the star lantern lit and the radio pointing away, the groups ring Pip's bell");

            // Mr. Vale on the bench, then the side gate and the prints (looked at, then measured with Pip's boot).
            yield return UseTarget(LanternStage.Vale);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.ValeSpoke));
            Assert.AreEqual(LanternKeys.ValeWatch, Director.Dialogue.CurrentLine.Key);
            yield return CloseCards();
            yield return UseTarget(LanternStage.SideGate);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.GateExamined));
            yield return CloseCards();
            yield return UseTarget(LanternStage.SmallPrints);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.PrintsMeasured));
            yield return CloseCards();
            Assert.AreEqual(SpookyStreet.Core.Localization.LocalizationKeys.Verbs.Measure, LanternWorld.VerbKey(LanternStage.SmallPrints, Director.Lantern),
                "the prints now offer Measure");
            yield return UseTarget(LanternStage.SmallPrints);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.BootCompared));
            Assert.IsTrue(set.BootShown, "Pip's boot print lies beside the small ones");
            yield return CloseCards();

            // The child's own deductions (the notebook checks them; nothing is answered for her).
            Assert.IsNull(Director.SolveQuestion(N.QuestionWho, new[] { N.OrangeScrap, N.StarLantern, N.SmallPrints }),
                "a wrong set is never recorded");
            Solve(N.QuestionWho);
            Solve(N.QuestionWay);
            Assert.IsFalse(Director.Lantern.Stamped, "the stamp waits for June");
            Assert.AreEqual(2, set.LitOnString, "a small lantern lights on the string for each answer");

            // June last, in the loft: meeting her is the stamp, and her reveal plays.
            yield return IntoTheLoft();
            yield return UseTarget(LanternStage.JuneLookout);
            Assert.IsTrue(Director.Lantern.Stamped, "meeting June after both deductions stamps the case");
            Assert.AreEqual(RevealStage.Loft, Director.LastStep.Reveal);
            var heard = new List<string>();
            for (int guard = 0; guard < 40 && heard.Count < 2; guard++)
            {
                yield return Wait(0.3f);
                if (Director.Dialogue.IsOpen)
                {
                    if (!heard.Contains(Director.Dialogue.CurrentLine.Key))
                    {
                        heard.Add(Director.Dialogue.CurrentLine.Key);
                    }

                    Director.Dialogue.Advance();
                }
            }

            CollectionAssert.AreEqual(new[] { LanternKeys.JuneDark, LanternKeys.JuneWelcome }, heard, "June's reveal plays once the case is stamped");

            // Then the reveal (skipped here) and the ending (watched through); play starts behind Pip on her porch, out of the house.
            float until = Time.time + 20f;
            while (!Director.Cutscenes.Playing && Time.time < until)
            {
                if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Advance();
                }

                yield return null;
            }

            var player = Director.Cutscenes.Player;
            Assert.AreEqual(C01Cutscenes.RevealId, player.LastId, "the reveal follows June's lines");
            yield return Wait(1f);
            player.SkipNow();
            yield return Wait(CutscenePlayback.SkipExitBlend + 0.3f);
            Assert.AreEqual(LanternCutscenes.EndingId, player.LastId, "the ending follows the reveal");
            until = Time.time + 60f;
            while (player.Active && Time.time < until)
            {
                yield return null;
            }

            Assert.IsFalse(player.Active, "the ending plays through");
            yield return Wait(0.5f);
            var at = GameBootstrap.Instance.Pip.transform.position;
            Assert.IsTrue(CaseStage.OnArrivalPorch(at.x, at.z), "on her porch after the ending: " + at);
            Assert.IsFalse(CaseRouteLayout.Inside(at.x, at.z), "out of the owl house");
            Assert.IsFalse(Director.House != null && Director.House.InteriorShown, "the interior is put away");
            yield return CloseCards();
            Assert.IsTrue(set.String.BigLit, "the big lantern on the string lights with the stamp");
            Assert.IsTrue(set.BadgeShown, "Pip wears her detective badge");
            Assert.AreEqual(!Director.Lantern.Has(LanternFact.ScrapsExamined),
                LanternWorld.IsOffered(LanternStage.LanternTable, Director.Lantern, false),
                "after the stamp the lantern table is a clue only while its star scraps are still to find");
            Assert.IsTrue(GameBootstrap.Instance.Controls.GameplayEnabled, "in control");
            Assert.IsFalse(Director.ModalOpen);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ACuriousChildGoesToTheWindowAndTheLoftFirstAndTheGreenBeforeTheBench()
        {
            yield return StartGame();

            // Straight up to the loft: June is shy, says nothing of her star, and walks down to wait by Pip's porch.
            yield return IntoTheLoft();
            yield return UseTarget(LanternStage.WindowView);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.ViewExamined));
            Assert.AreEqual(CaseDirector.WindowViewShot, Director.Bench.Shot, "the view from the round window down the lane");
            yield return CloseCards();
            yield return UseTarget(LanternStage.JuneLookout);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.JuneMet));
            Assert.AreEqual(LanternKeys.JuneShy, Director.Dialogue.CurrentLine.Key);
            Assert.IsNull(Director.Dialogue.ShownNameKey, "June's name tab stays hidden before her reveal");
            Assert.IsFalse(Director.Lantern.Stamped);
            yield return CloseCards();
            Assert.IsTrue(Director.Cast == null || Director.Cast.JuneWalking || Director.Cast.JuneAtPorch, "June follows Pip down");
            yield return Wait(1f);
            Assert.IsFalse(LanternWorld.IsOffered(LanternStage.JuneLookout, Director.Lantern, true), "she is no longer at her lookout");

            // Back on the street: the Green before the bench, Nana Pearl through her bell, then Bea.
            yield return UseTarget(LanternStage.LanternTable);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.ScrapsExamined), "the lantern table is a clue until the stamp");
            yield return CloseCards();
            yield return RingNana();
            yield return CloseCards();
            yield return UseTarget(LanternStage.Bench);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.ViewChecked));
            Assert.AreEqual(BenchView.BenchShot, Director.Bench.Shot);
            yield return CloseCards();
            yield return UseTarget(LanternStage.Bea);
            Assert.AreEqual(LanternKeys.BeaDarkPorch, Director.Dialogue.CurrentLine.Key);
            yield return CloseCards();
            yield return UseTarget(LanternStage.OrangeScrap);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.ScrapExamined), "the honest decoy is a sticker like the others");
            yield return CloseCards();
            yield return UseTarget(LanternStage.WindowLook);
            yield return CloseCards();
            yield return UseTarget(LanternStage.StarLantern);
            yield return CloseCards();
            yield return UseTarget(LanternStage.SideGate);
            yield return CloseCards();
            yield return UseTarget(LanternStage.SmallPrints);
            yield return CloseCards();
            yield return UseTarget(LanternStage.Vale);
            yield return CloseCards();

            // Her deductions in the notebook stamp the case there: the reveal follows once the notebook closes.
            Solve(N.QuestionWho);
            Solve(N.QuestionWhy); // raised by the first answer
            Director.OpenNotebook();
            yield return Frames(2);
            Solve(N.QuestionWay);
            Assert.IsTrue(Director.Lantern.Stamped, "June was met: the last deduction stamps the case");
            Assert.AreEqual(RevealStage.Notebook, Director.LastStep.Reveal);
            Assert.IsFalse(Director.Dialogue.IsOpen, "the reveal waits for the notebook");
            Director.Notebook.Close();
            yield return Frames(4);
            Assert.IsTrue(Director.Dialogue.IsOpen, "then June's reveal plays");
            Assert.AreEqual(LanternKeys.JuneDark, Director.Dialogue.CurrentLine.Key);
            yield return CloseCards();
            Assert.AreEqual(4, Director.Props.LitOnString, "three small lanterns and the big one");
        }

        // ------------------------------------------------------------------------------------------------- resume

        private static readonly LanternAction[][] Stages =
        {
            // The porch clues.
            new[] { LanternAction.Of(LanternActionKind.LookAtLantern), LanternAction.Of(LanternActionKind.LookUp) },
            // The side passage.
            new[] { LanternAction.Talk(LanternWitness.Vale), LanternAction.Of(LanternActionKind.LookAtGate), LanternAction.Of(LanternActionKind.LookAtPrints) },
            // June met in the loft (she waits by Pip's porch).
            new[] { LanternAction.Talk(LanternWitness.June) },
            // Both deductions: the stamp.
            new[] { LanternAction.Solve(N.QuestionWho, null), LanternAction.Solve(N.QuestionWay, null) },
        };

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator AResumeAtEveryMajorStepRebuildsTheSameWorld()
        {
            yield return StartGame();
            for (int s = 0; s < Stages.Length; s++)
            {
                foreach (var action in Stages[s])
                {
                    if (action.Kind == LanternActionKind.Solve)
                    {
                        Solve(action.Question);
                    }
                    else
                    {
                        Director.Do(action);
                    }

                    yield return CloseCards();
                }

                var facts = new List<LanternFact>(Director.Lantern.Facts);
                string anchor = Director.AnchorId;
                bool juneAtPorch = LanternProgress.JuneWaitsAtPorch(Director.Lantern);
                int lit = Director.Props.LitOnString;
                bool stamped = Director.Lantern.Stamped;

                yield return Load();
                Assert.IsTrue(Director.HasSave, $"stage {s}: the save is there");
                CollectionAssert.AreEquivalent(facts, Director.Lantern.Facts, $"stage {s}: the facts come back");
                Assert.IsTrue(GameBootstrap.Instance.Ui.ContinueButton.gameObject.activeInHierarchy, "Continue is offered");
                GameBootstrap.Instance.Ui.ContinueButton.onClick.Invoke();
                yield return Frames(10);
                Assert.AreEqual(GameState.Playing, GameBootstrap.Instance.Flow.State);
                var restore = LanternWorld.RestorePoint(anchor, out _);
                Assert.Less(Vector3.Distance(Of(restore), GameBootstrap.Instance.Pip.transform.position), 1.5f, $"stage {s}: Pip at her anchor");
                Assert.IsTrue(Director.Props.StarLanternShown, "the star lantern is back on the hook");
                Assert.AreEqual(lit, Director.Props.LitOnString, $"stage {s}: the string as it was");
                if (Director.Cast != null)
                {
                    Assert.AreEqual(juneAtPorch, Director.Cast.JuneAtPorch, $"stage {s}: June where she waits");
                }

                Assert.AreEqual(stamped, Director.Props.BadgeShown, $"stage {s}: the badge only after the stamp");
                Assert.AreEqual(Director.Lantern.Count, facts.Count, "Continue gains nothing by itself");
            }
        }

        // ------------------------------------------------------------------------------------------------ the bench

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TheBenchViewPansAlongTheWholeFrontPathThenRestsOnThePorch()
        {
            // "Nobody came up your path": sitting on the bench, the view starts where the path leaves the sidewalk, pans
            // along all of it and rests on Pip's steps and door; the camera is Pip's own eyes, so she is not drawn.
            yield return StartGame();
            yield return UseTarget(LanternStage.Bench);
            var view = Director.Bench;
            Assert.IsTrue(view.Active);
            Assert.AreEqual(BenchView.BenchShot, view.Shot);
            Assert.IsTrue(view.PipHidden, "Pip is not drawn in her own view");
            Assert.Less(view.PanProgress, 0.05f, "it starts at the sidewalk end");
            Assert.Less(Vector3.Distance(view.LookingAt, Of(LanternShots.BenchAt(0f).LookAt)), 0.2f, "looking at the path's sidewalk end");
            var forward0 = view.CameraTransform.forward;

            float until = Time.time + BenchView.HoldSeconds;
            while (view.Active && view.PanProgress < 1f && Time.time < until)
            {
                if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Skip();
                }

                yield return null;
            }

            Assert.IsTrue(view.Active, "the pan ends before the hold");
            Assert.AreEqual(1f, view.PanProgress, 1e-4f);
            Assert.Less(Vector3.Distance(view.LookingAt, Of(LanternShots.Bench.LookAt)), 0.05f, "it rests on Pip's porch");
            Assert.Greater(Vector3.Angle(forward0, view.CameraTransform.forward), 30f, "the view really turned along the path");
            Assert.AreEqual(LanternShots.Bench.VerticalFov(view.Aspect), view.FieldOfView, 0.05f, "the rest shot's own lens");

            yield return Wait(BenchView.HoldSeconds);
            Assert.IsFalse(view.Active, "the hold ends by itself");
            Assert.IsFalse(view.PipHidden, "Pip is drawn again");
        }

        // ------------------------------------------------------------------------------------------- side passage

        /// <summary>The stick (or keys) that walk Pip toward a direction on the street, through the camera's view.</summary>
        private static Vector2 OnScreen(Vector3 world)
        {
            var cam = GameBootstrap.Instance.CameraRig.OutputCamera.transform;
            var forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            var right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
            return new Vector2(Vector3.Dot(world, right), Vector3.Dot(world, forward)).normalized;
        }

        private IEnumerator WalkThePassage(Action<Vector2> steer)
        {
            var start = new Vector3(EnvironmentLayout.SideGateX, 0.1f, -14.6f);
            Place(start, start + Vector3.back);
            GameBootstrap.Instance.CameraRig.Orbit.RequestRecenter();
            yield return Wait(0.8f);
            var pip = GameBootstrap.Instance.Pip.transform;
            float minX = float.MaxValue, maxX = float.MinValue;
            float gateZ = EnvironmentLayout.SideGateZ;
            float until = Time.time + 4f;
            while (Time.time < until && pip.position.z > gateZ + 0.35f)
            {
                steer(OnScreen(Vector3.back));
                yield return null;
            }

            // In the gate's opening (between the hedge's faces) the hedge holds: straight east into it, she stays there.
            steer(Vector2.zero);
            yield return Wait(0.3f);
            Assert.That(pip.position.z, Is.InRange(gateZ - 0.45f, gateZ + 0.45f),
                "Pip stands in the open gate, between the hedge's faces (z " + pip.position.z + ")");
            // (The keys turn Pip to the nearest of four ways on screen, so she may drift out of the opening: what must hold
            // is that she is never east of it while between the hedge's faces, i.e. never in or through the hedge.)
            float hedgeNorth = gateZ + 0.5f, hedgeSouth = gateZ - 0.5f;
            float postEast = EnvironmentLayout.SideGateX + EnvironmentLayout.SideGateWidth * 0.5f;
            float inHedgeMaxX = float.MinValue;
            until = Time.time + 1.5f;
            while (Time.time < until)
            {
                steer(OnScreen(Vector3.right));
                var at = pip.position;
                if (at.z < hedgeNorth && at.z > hedgeSouth)
                {
                    inHedgeMaxX = Mathf.Max(inHedgeMaxX, at.x);
                }

                yield return null;
            }

            Assert.Less(inHedgeMaxX, postEast, "the hedge beside the gate holds Pip (x " + inHedgeMaxX + " between its faces)");

            // Back to the middle of the gate, the way she came in.
            var gate = new Vector3(EnvironmentLayout.SideGateX, 0f, gateZ + 0.2f);
            until = Time.time + 4f;
            while (Time.time < until)
            {
                var to = gate - pip.position;
                to.y = 0f;
                if (to.magnitude < 0.25f)
                {
                    break;
                }

                steer(OnScreen(to.normalized));
                yield return null;
            }

            steer(Vector2.zero);
            yield return Wait(0.3f);

            // On through into the passage behind the house.
            until = Time.time + 6f;
            while (Time.time < until && pip.position.z > -19.4f)
            {
                steer(OnScreen(Vector3.back));
                minX = Mathf.Min(minX, pip.position.x);
                maxX = Mathf.Max(maxX, pip.position.x);
                yield return null;
            }

            steer(Vector2.zero);
            yield return Wait(0.3f);
            Assert.Less(pip.position.z, -19f, "Pip walks through the open gate into the passage (z " + pip.position.z + ")");
            Assert.IsTrue(LanternStage.InSidePassage(pip.position.x, pip.position.z), "she stands in the side passage");
            Assert.Greater(minX, EnvironmentLayout.SidePassageMinX, "never through Pip's house wall");
            Assert.Less(maxX, EnvironmentLayout.SidePassageMaxX, "never through the east fence");

            // Back out the way she came, toward the street.
            until = Time.time + 7f;
            while (Time.time < until && pip.position.z < -15.2f)
            {
                steer(OnScreen(Vector3.forward));
                yield return null;
            }

            steer(Vector2.zero);
            Assert.Greater(pip.position.z, -15.6f, "and back out to the street");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TheSidePassageWalksByKeyboard()
        {
            yield return StartGame();
            // The keys nearest the way to go (a child holds one arrow key and lets the camera follow).
            KeyControl held = null;
            yield return WalkThePassage(dir =>
            {
                KeyControl key = dir == Vector2.zero ? null
                    : Mathf.Abs(dir.y) >= Mathf.Abs(dir.x) ? (dir.y > 0f ? _keyboard.wKey : _keyboard.sKey)
                    : dir.x > 0f ? _keyboard.dKey : _keyboard.aKey;
                if (key == held)
                {
                    return;
                }

                if (held != null)
                {
                    Release(held, queueEventOnly: true);
                }

                if (key != null)
                {
                    Press(key, queueEventOnly: true);
                }

                held = key;
            });
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TheSidePassageWalksByStick()
        {
            yield return StartGame();
            yield return WalkThePassage(dir => Set(_pad.leftStick, dir));
        }

        // ------------------------------------------------------------------------------------------------ the crowd

        [UnityTest]
        [Timeout(200000)]
        public IEnumerator TheCrowdKeepsClearOfEveryClueAndNeverTestifies()
        {
            yield return StartGame();
            var stage = Director.Living;
            Assume.That(stage != null && stage.Crowd != null, "the living street runs with the case");
            // June waits by Pip's porch: the case is open and the groups ring Pip's bell (her porch mark counts too).
            Director.Do(LanternAction.Talk(LanternWitness.June));
            yield return CloseCards();
            Place(new Vector3(-12f, 0.1f, -8f), Vector3.zero);
            float worst = float.MaxValue;
            string worstAt = null;
            int mostInBlock = 0;
            Time.timeScale = 5f;
            float until = Time.realtimeSinceStartup + 45f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Skip();
                }

                int inBlock = 0;
                foreach (var body in stage.Crowd.Bodies)
                {
                    Vector3 p = body.Root.position;
                    float d = LanternWorld.ClueDistance(p.x, p.z, out string clue);
                    if (d < worst)
                    {
                        worst = d;
                        worstAt = $"{body.Root.name} at {p} near {clue}";
                    }

                    inBlock += LivingStreetLayout.InHeart(p.x, p.z) ? 1 : 0;
                    Assert.IsNull(body.Root.GetComponentInChildren<SpookyStreet.Characters.Witness>(), "walkers are no witnesses");
                }

                mostInBlock = Mathf.Max(mostInBlock, inBlock);
                Assert.LessOrEqual(inBlock, CrowdClock.CaseHeartCap, "at most three walkers in the case block");
            }

            Time.timeScale = 1f;
            Debug.Log($"[LanternCasePlayTests] closest walker to a clue {worst:F2} m ({worstAt}); most in the block {mostInBlock}");
            Assert.GreaterOrEqual(worst, LivingStreetRules.ClueClearance, worstAt);
            foreach (var point in Director.Targets.Points)
            {
                Assert.IsTrue(point.Id.StartsWith("lantern."), "only the case's own targets testify: " + point.Id);
            }
        }
    }
}
