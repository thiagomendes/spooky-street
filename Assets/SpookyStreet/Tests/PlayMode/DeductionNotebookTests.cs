using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Flow;
using SpookyStreet.Localization;
using SpookyStreet.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using N = SpookyStreet.Core.Case.LanternNotebook;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// S002.5a (D26): the deduction notebook in the running game. Questions appear as the world raises them; the child
    /// answers by placing found stickers with a touch drag, tap-tap, or the keyboard cursor (D25); a wrong set wobbles
    /// home while Pip thinks; a right set draws the comic from the child's stickers; the "Case closed" card needs the
    /// lantern case's two deductions and meeting June (docs/case01-lantern.md). Nothing is pre-solved. Fresh temporary save folder per test.
    /// </summary>
    public class DeductionNotebookTests : InputTestFixture
    {
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            Localizer.ResetForTests();
            CaseDirector.UseTemporarySaveDirectory();
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static IEnumerator StartGame()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            Assert.IsNotNull(GameBootstrap.Instance);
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

        /// <summary>Drives the world through the reducer (the stage tests cover the real Use targets).</summary>
        private static IEnumerator Do(params LanternAction[] actions)
        {
            foreach (var action in actions)
            {
                Director.Do(action);
                for (int guard = 0; guard < 8 && Director.Dialogue.IsOpen; guard++)
                {
                    Director.Dialogue.Skip();
                    yield return Frames(2);
                }

                Director.Bench.End();
                yield return Frames(2);
            }

            Director.Captions.Clear();
            yield return Wait(0.4f);
        }

        private static LanternAction A(LanternActionKind kind) => LanternAction.Of(kind);

        private static LanternAction Talk(LanternWitness witness) => LanternAction.Talk(witness);

        private static IEnumerator OpenOn(string questionId)
        {
            Director.OpenNotebook();
            yield return Frames(2);
            var notebook = Director.Notebook;
            Assert.IsTrue(notebook.IsOpen);
            int page = notebook.PageQuestions.IndexOf(N.Question(questionId));
            Assert.GreaterOrEqual(page, 0, questionId + " has been raised");
            notebook.ShowPage(page);
            yield return Wait(0.5f);
        }

        private static IEnumerator Verdict()
        {
            var notebook = Director.Notebook;
            float until = Time.time + 6f;
            while (notebook.Checking && Time.time < until)
            {
                yield return null;
            }

            Assert.IsFalse(notebook.Checking, "the verdict arrives");
        }

        private static Vector2 Screen(RectTransform rect) => RectTransformUtility.WorldToScreenPoint(null, rect.position);

        /// <summary>A real touch drag through the sticker's own handlers: lift, follow the thumb, drop on the slot.</summary>
        private static IEnumerator Drag(string stickerId, int slot)
        {
            var notebook = Director.Notebook;
            var sticker = notebook.TraySticker(stickerId);
            Assert.IsNotNull(sticker, stickerId + " is in the tray");
            var data = new PointerEventData(EventSystem.current) { position = Screen(sticker.Rect), button = PointerEventData.InputButton.Left };
            data.pressPosition = data.position;
            ExecuteEvents.Execute(sticker.gameObject, data, ExecuteEvents.beginDragHandler);
            yield return null;
            Vector2 target = Screen(notebook.Slots[slot].rectTransform);
            for (int i = 1; i <= 4; i++)
            {
                data.position = Vector2.Lerp(data.pressPosition, target, i / 4f);
                ExecuteEvents.Execute(sticker.gameObject, data, ExecuteEvents.dragHandler);
                yield return null;
            }

            ExecuteEvents.Execute(sticker.gameObject, data, ExecuteEvents.endDragHandler);
            yield return Frames(2);
        }

        private static void AssertNothingSolvedOnThePages()
        {
            var notebook = Director.Notebook;
            for (int p = 0; p < notebook.PageQuestions.Count; p++)
            {
                if (notebook.PageQuestions[p].IsSolved(Director.Lantern))
                {
                    continue;
                }

                Assert.IsNull(notebook.AnswerLabels[p], notebook.PageQuestions[p].Id + ": no answer words before it is solved");
            }

            Assert.IsNull(notebook.FinalCard);
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator CanonicalPlaythroughRaisesQuestionsWobblesAWrongSetAndStampsTheCase()
        {
            yield return StartGame();
            var director = Director;
            var notebook = director.Notebook;
            CollectionAssert.AreEqual(new[] { N.Question(N.QuestionWho) }, N.Raised(director.Lantern),
                "the lantern on the hook asks who left it, and nothing else yet");

            yield return Do(A(LanternActionKind.LookAtLantern), A(LanternActionKind.LookUp), A(LanternActionKind.LookAtScrap),
                Talk(LanternWitness.Vale), A(LanternActionKind.SitOnBench), A(LanternActionKind.LookAtGate),
                A(LanternActionKind.LookAtPrints), A(LanternActionKind.MeasurePrints));
            Assert.AreEqual(2, N.Raised(director.Lantern).Count, "Mr. Vale raised how she reached the porch");
            Assert.IsFalse(director.Lantern.Has(LanternFact.SolvedWho), "finding clues does not answer it");

            // A wrong set (the orange decoy for her sign, no sign of a child) by tap-tap: it wobbles home and Pip thinks.
            yield return OpenOn(N.QuestionWho);
            AssertNothingSolvedOnThePages();
            foreach (string id in new[] { N.WindowGirl, N.OrangeScrap, N.StarLantern })
            {
                notebook.TapSticker(id);
                notebook.TapSlot(notebook.CurrentBoard.FirstEmpty());
                yield return null;
            }

            Assert.IsTrue(notebook.CurrentBoard.IsFull);
            Assert.IsTrue(notebook.Checking, "Pip pauses before the verdict");
            yield return Verdict();
            Assert.AreEqual(DeductionVerdict.Wrong, notebook.LastCheck.Verdict);
            Assert.IsTrue(notebook.CurrentBoard.IsEmpty, "the first wrong try sends every sticker home");
            Assert.IsNotNull(notebook.Thought, "Pip thinks");
            Assert.AreEqual(N.Found(director.Lantern).Count, notebook.TrayStickers.Count, "every found sticker is back in the tray");
            Assert.IsFalse(director.Lantern.Has(LanternFact.SolvedWho));

            // The right set: the slots glow, the case records it, and the comic is drawn from these stickers.
            foreach (string id in new[] { N.SmallPrints, N.WindowGirl, N.StarLantern })
            {
                notebook.TapSticker(id);
                notebook.TapSlot(notebook.CurrentBoard.FirstEmpty());
                yield return null;
            }

            yield return Verdict();
            Assert.AreEqual(DeductionVerdict.Right, notebook.LastCheck.Verdict);
            Assert.IsTrue(director.Lantern.Has(LanternFact.SolvedWho));
            var saved = director.LanternAnswers.Get(N.QuestionWho);
            Assert.IsNotNull(saved, "the child's own set is kept with the solved fact");
            CollectionAssert.AreEqual(new[] { N.WindowGirl, N.StarLantern, N.SmallPrints }, CaseDeduction.Comic(N.Question(N.QuestionWho), saved));
            Assert.AreEqual(3, notebook.ComicPanels.Count, "one panel per sticker the child placed");
            yield return Wait(4f);
            Assert.IsFalse(notebook.ComicPlaying, "it plays twice and holds");
            Assert.IsNotNull(notebook.FoundStamp);
            Assert.IsTrue(notebook.FoundStamp.activeSelf, "Found it!");
            Assert.AreEqual(3, N.Raised(director.Lantern).Count, "the detective's extra (why) is asked only now");
            notebook.Close();
            yield return Frames(3);

            // The way in: the front was watched, the side was open.
            yield return OpenOn(N.QuestionWay);
            notebook.TapSticker(N.ValeWatch);
            notebook.TapSlot(0);
            notebook.TapSticker(N.SideGate);
            notebook.TapSlot(1);
            yield return Verdict();
            Assert.IsTrue(director.Lantern.Has(LanternFact.SolvedWay));
            Assert.IsFalse(director.Lantern.Stamped, "no stamp before meeting June");
            notebook.Close();
            yield return Frames(3);

            // June in the loft: the stamp; then the final card in the notebook.
            yield return Do(Talk(LanternWitness.June));
            Assert.IsTrue(director.LastStep.StampedCase && director.Lantern.Stamped);
            yield return Wait(0.5f);
            // Her reveal lines, then the reveal and the ending (skipped: the cutscene tests watch them), until the screen
            // is free.
            float freeUntil = Time.time + 60f;
            int free = 0;
            while (free < 6 && Time.time < freeUntil)
            {
                bool busy = director.Dialogue.IsOpen || director.Cutscenes.Playing || director.Cutscenes.RevealPending ||
                            director.RevealLinesWaiting || director.ModalOpen;
                free = busy ? 0 : free + 1;
                if (director.Cutscenes.Playing)
                {
                    director.Cutscenes.Player.SkipNow();
                }
                else if (director.Dialogue.IsOpen)
                {
                    director.Dialogue.Skip();
                }

                yield return Wait(busy ? 0.3f : 0f);
            }

            director.OpenNotebook();
            yield return Frames(3);
            Assert.IsTrue(notebook.IsOpen);
            Assert.IsNotNull(notebook.FinalCard, "Case closed");
            notebook.Close();

            // The answers survive a reload with the child's own sets.
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            Assert.IsTrue(Director.Lantern.Stamped);
            CollectionAssert.AreEquivalent(new[] { N.WindowGirl, N.StarLantern, N.SmallPrints }, Director.LanternAnswers.Get(N.QuestionWho));
        }

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator NothingIsPreSolvedAfterEveryWorldAction()
        {
            yield return StartGame();
            yield return Do(A(LanternActionKind.LookAtLantern), A(LanternActionKind.LookUp), A(LanternActionKind.LookAtScrap),
                A(LanternActionKind.SitOnBench), A(LanternActionKind.LookAtGate), A(LanternActionKind.LookAtPrints),
                A(LanternActionKind.MeasurePrints), A(LanternActionKind.LookAtTable), A(LanternActionKind.LookOutWindow),
                Talk(LanternWitness.Vale), Talk(LanternWitness.Bea), Talk(LanternWitness.Nana), Talk(LanternWitness.June));
            Assert.IsFalse(Director.Lantern.Stamped, "meeting June answers nothing");
            var notebook = Director.Notebook;
            Director.OpenNotebook();
            yield return Frames(3);
            Assert.AreEqual(2, notebook.PageCount, "who and how; why waits for who");
            for (int p = 0; p < notebook.PageCount; p++)
            {
                notebook.ShowPage(p);
                yield return Frames(2);
                Assert.IsNull(notebook.AnswerLabels[p], "no answer words");
                Assert.AreEqual(0, notebook.ComicPanels.Count, "no comic");
                Assert.IsNull(notebook.FoundStamp, "no stamp");
                Assert.IsTrue(notebook.CurrentBoard.IsEmpty, "no sticker placed for the child");
                foreach (var slot in notebook.Slots)
                {
                    Assert.AreEqual(notebook.Slots[0].rectTransform.sizeDelta, slot.rectTransform.sizeDelta,
                        "every slot has the same shape: nothing says which clue goes where");
                    Assert.AreEqual(0, slot.GetComponentsInChildren<NotebookSticker>(true).Length,
                        "an empty slot holds nothing: no pre-shaped clue, no tick");
                }
            }

            Assert.IsNull(notebook.FinalCard);
            notebook.Close();
        }

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator TouchDragPlacesStickersAndAWrongDropGoesHome()
        {
            yield return StartGame();
            yield return Do(Talk(LanternWitness.Vale), A(LanternActionKind.LookAtGate), A(LanternActionKind.LookAtScrap));
            yield return OpenOn(N.QuestionWay);
            var notebook = Director.Notebook;
            int page = notebook.CurrentPage;

            yield return Drag(N.SideGate, 1);
            Assert.AreEqual(page, notebook.CurrentPage, "dragging a sticker never swipes the page");
            Assert.AreEqual(N.SideGate, notebook.CurrentBoard.Slots[1], "dropped on the slot it was let go over");
            Assert.IsNotNull(notebook.SlotSticker(1));
            Assert.IsNull(notebook.TraySticker(N.SideGate), "it left the tray");

            // A wrong second sticker (the orange scrap on the front path): the pair wobbles home.
            yield return Drag(N.OrangeScrap, 0);
            Assert.IsTrue(notebook.CurrentBoard.IsFull);
            yield return Verdict();
            Assert.AreEqual(DeductionVerdict.Wrong, notebook.LastCheck.Verdict);
            Assert.IsTrue(notebook.CurrentBoard.IsEmpty);
            Assert.IsNotNull(notebook.TraySticker(N.SideGate), "back in the tray");

            // Right by drag: the comic.
            yield return Drag(N.ValeWatch, 0);
            yield return Drag(N.SideGate, 1);
            yield return Verdict();
            Assert.AreEqual(DeductionVerdict.Right, notebook.LastCheck.Verdict);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.SolvedWay));
            Assert.AreEqual(2, notebook.ComicPanels.Count);
            notebook.Close();
        }

        [UnityTest]
        [Timeout(90000)]
        public IEnumerator TheKeyboardCursorPicksPlacesAndSolves()
        {
            yield return StartGame();
            yield return Do(Talk(LanternWitness.Vale), A(LanternActionKind.LookAtGate));
            yield return OpenOn(N.QuestionWay);
            var notebook = Director.Notebook;
            Assert.AreEqual(CursorRow.Tray, notebook.CursorRow);
            foreach (string id in new[] { N.ValeWatch, N.SideGate })
            {
                // Down to the tray, home to the left, then right to the sticker; Enter picks, Enter places.
                yield return Tap(_keyboard.downArrowKey);
                for (int i = 0; i < 6; i++)
                {
                    yield return Tap(_keyboard.leftArrowKey);
                }

                int index = new List<string>(TrayIds(notebook)).IndexOf(id);
                Assert.GreaterOrEqual(index, 0, id);
                for (int i = 0; i < index; i++)
                {
                    yield return Tap(_keyboard.rightArrowKey);
                }

                Assert.AreEqual(index, notebook.CursorIndex);
                yield return Tap(_keyboard.enterKey);
                Assert.AreEqual(id, notebook.HeldSticker, "Enter picks the sticker");
                Assert.AreEqual(CursorRow.Slots, notebook.CursorRow, "the cursor jumps to the first empty slot");
                yield return Tap(_keyboard.enterKey);
                Assert.IsNull(notebook.HeldSticker);
                Assert.GreaterOrEqual(notebook.CurrentBoard.SlotOf(id), 0, "Enter places it");
            }

            yield return Verdict();
            Assert.AreEqual(DeductionVerdict.Right, notebook.LastCheck.Verdict);
            Assert.IsTrue(Director.Lantern.Has(LanternFact.SolvedWay));

            // Escape closes the notebook.
            yield return Tap(_keyboard.escapeKey);
            yield return Frames(2);
            Assert.IsFalse(notebook.IsOpen);
        }

        private static IEnumerable<string> TrayIds(NotebookView notebook)
        {
            foreach (var s in notebook.TrayStickers)
            {
                yield return s.StickerId;
            }
        }
    }
}
