using System.Collections;
using System.IO;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Flow;
using SpookyStreet.Core.Localization;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.LivingStreet;
using SpookyStreet.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Keys = SpookyStreet.Core.Localization.LocalizationKeys.PumpkinCarving;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// Nana Pearl's pumpkin carving in the running game (docs/living-street-pumpkin-carving.md): Use at her table opens the
    /// face picker and brings Nana out of her door to the table while the camera frames it and Pip walks to her spot; the
    /// picker works by touch, pad and keys, every name fits in English and Portuguese; the carving plays with the lid,
    /// the spoon, the marker and the saw; the pumpkin is saved and glows on Pip's steps; Nana goes back in and the
    /// camera returns; Replay keeps it and a New game clears it. Fresh temporary save folder per test.
    /// </summary>
    public class PumpkinCarvingPlayTests : InputTestFixture
    {
        private string _directory;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            Localizer.ResetForTests();
            _directory = CaseDirector.UseTemporarySaveDirectory();
        }

        public override void TearDown()
        {
            Time.timeScale = 1f;
            base.TearDown();
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static LivingStreetStage Stage => Director.Living;

        private static IEnumerator StartGame()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            GameBootstrap.Instance.Ui.NewGameButton.onClick.Invoke();
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            if (Director.Cutscenes.Playing)
            {
                Director.Cutscenes.Player.SkipNow();
            }

            yield return Wait(0.5f);
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
            {
                if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Skip();
                }

                yield return null;
            }
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }
        }

        /// <summary>
        /// Waits until Nana's door is free: a trick-or-treat group may hold it or queue for it (a visit takes a while),
        /// so the street runs faster meanwhile. Nothing in the carving depends on the clock.
        /// </summary>
        private static IEnumerator DoorFree(string door)
        {
            Time.timeScale = 4f;
            float until = Time.realtimeSinceStartup + 60f;
            while (!Stage.Doors.CanInvite(door) && Time.realtimeSinceStartup < until)
            {
                if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Skip();
                }

                yield return null;
            }

            Time.timeScale = 1f;
        }

        private static float FullSizeWidth(UnityEngine.UI.Text label, string value)
        {
            var settings = label.GetGenerationSettings(Vector2.zero);
            settings.resizeTextForBestFit = false;
            settings.fontSize = label.fontSize;
            settings.scaleFactor = 1f;
            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            settings.generateOutOfBounds = true;
            return new TextGenerator().GetPreferredWidth(value, settings);
        }

        /// <summary>Pip a step back from her spot at Nana's table, facing it.</summary>
        public static void PlacePipNearTable()
        {
            var pip = GameBootstrap.Instance.Pip;
            var at = new Vector3(PumpkinCarvingLayout.PipX + 0.35f, 0.1f, PumpkinCarvingLayout.PipZ - 0.6f);
            pip.Teleport(at);
            pip.transform.rotation = Quaternion.Euler(0f, PumpkinCarvingLayout.PipYaw, 0f);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator NanaCarvesPipsPumpkinAndItGlowsOnHerSteps()
        {
            yield return StartGame();
            string pearl = LivingStreetLayout.Pearl;
            Assert.IsFalse(Stage.StepPumpkin.Root.gameObject.activeSelf, "no pumpkin on her steps before she carves one");
            Assert.IsNull(Stage.TablePumpkin.Face, "a fresh pumpkin waits on the table");

            PlacePipNearTable();
            yield return Wait(0.4f);
            yield return DoorFree(pearl);
            Assert.IsTrue(Stage.Doors.CanInvite(pearl), "Nana's door is free (no visit, nobody queued)");
            yield return null;
            yield return null;
            Assert.IsTrue(Director.Targets.ExtraActive);
            Assert.AreEqual(Keys.VerbCarve, Director.Targets.VerbKey, "at the table, Carve (not Nana's doorbell)");
            Director.Targets.Interact();
            yield return null;

            var screen = Stage.PumpkinScreen;
            Assert.IsTrue(screen.Picking, "the face picker opens");
            Assert.IsTrue(Director.ModalOpen, "it holds the controls");
            Assert.IsTrue(Stage.Doors.Crafting(pearl), "Nana is on her way out");
            var rig = GameBootstrap.Instance.CameraRig;
            Assert.AreEqual(PumpkinCarvingLayout.PipYaw, rig.KeepBehindYaw ?? -1f, 0.01f, "the camera frames the table");
            Assert.AreEqual(LivingStreetStage.CarveDistance, rig.DistanceOverride ?? -1f, 0.01f);

            // Every face's name fits on its card at full size, in English and in Portuguese.
            foreach (var locale in new[] { "en", "pt-BR" })
            {
                var table = StringTable.Parse(Resources.Load<TextAsset>("Localization/" + locale).text);
                Localizer.Catalog.SetActive(table);
                yield return null;
                yield return null;
                foreach (var pair in screen.FaceNames)
                {
                    Assert.IsTrue(table.TryGet(PumpkinCraft.FaceKey(pair.Key), out string value), locale + " " + pair.Key);
                    Assert.AreEqual(value, pair.Value.text);
                    float width = FullSizeWidth(pair.Value, value);
                    Assert.LessOrEqual(width, LanternPickerLayout.LabelTextBudget, $"{locale} '{value}' fits its card");
                    Assert.AreEqual(1, pair.Value.cachedTextGenerator.lineCount, $"{locale} '{value}' stays on one line");
                }
            }

            Localizer.Catalog.ResetToFallback();
            yield return null;

            // The board fits the screen, below the close disc.
            var board = new Vector3[4];
            screen.Board.GetWorldCorners(board);
            var disc = new Vector3[4];
            ((RectTransform)screen.CloseButton.transform).GetWorldCorners(disc);
            Assert.IsTrue(board[2].x < disc[0].x || board[2].y < disc[0].y, "the board never runs under the close disc");
            Assert.Greater(board[0].x, 0f);
            Assert.Less(board[2].x, Screen.width);
            Assert.Greater(board[0].y, 0f);

            // Pad and keys: the d-pad walks the faces and Submit picks; the chosen card has its mat.
            var nav = screen.Navigation;
            nav.FocusOn(PumpkinCraft.FocusFace(PumpkinFace.Happy));
            foreach (var face in PumpkinCraft.Faces)
            {
                Assert.AreEqual(PumpkinCraft.FocusFace(face), nav.Focus);
                nav.Submit();
                Assert.AreEqual(face, screen.Chosen, "Submit picks " + face);
                Assert.IsTrue(screen.ChosenMat(face).gameObject.activeSelf);
                nav.Navigate(UiDirection.Right);
            }

            // Pip has walked to her spot and turned to the table meanwhile.
            yield return Until(() => Vector3.Distance(Flat(GameBootstrap.Instance.Pip.transform.position),
                new Vector3(PumpkinCarvingLayout.PipX, 0f, PumpkinCarvingLayout.PipZ)) < 0.2f, 5f);
            var pipNow = GameBootstrap.Instance.Pip.transform;
            Assert.Less(Vector3.Distance(Flat(pipNow.position), new Vector3(PumpkinCarvingLayout.PipX, 0f, PumpkinCarvingLayout.PipZ)), 0.2f,
                "Pip walks to her spot at the table");
            yield return Wait(0.6f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(pipNow.eulerAngles.y, PumpkinCarvingLayout.PipYaw)), 12f, "and turns to it");

            // Touch: the cheeky face, carved.
            screen.FaceButton(PumpkinFace.Cheeky).onClick.Invoke();
            screen.CarveButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(screen.Picking, "the board goes; the skip disc stays");
            Assert.IsTrue(screen.IsOpen);
            yield return Until(() => Stage.Doors.AtCraft(pearl), 15f);
            Assert.IsTrue(Stage.Doors.AtCraft(pearl), "Nana stands at her table");

            bool spoon = false, pen = false, knife = false, lidOff = false, drew = false, cutDark = false;
            float until = Time.realtimeSinceStartup + CarvingTimeline.Total + 10f;
            while (Stage.PumpkinsCarved == 0 && Time.realtimeSinceStartup < until)
            {
                spoon |= Stage.SpoonShown;
                pen |= Stage.PenShown;
                knife |= Stage.KnifeShown;
                lidOff |= Stage.TablePumpkin.LidOff > 0.99f;
                drew |= Stage.TablePumpkin.DrawnShown > 0;
                cutDark |= Stage.TablePumpkin.CutShown > 0 && !Stage.TablePumpkin.Lit;
                yield return null;
            }

            Assert.IsTrue(knife, "Nana's saw in her hand");
            Assert.IsTrue(lidOff, "the lid comes off");
            Assert.IsTrue(spoon, "Pip scoops with her spoon");
            Assert.IsTrue(pen, "Pip draws with her marker");
            Assert.IsTrue(drew, "the face is drawn");
            Assert.IsTrue(cutDark, "Nana cuts it (dark before the candle)");
            Assert.AreEqual(1, Stage.PumpkinsCarved);
            Assert.AreEqual(PumpkinFace.Cheeky, Stage.State.Pumpkin, "saved");
            Assert.IsTrue(Stage.TablePumpkin.Lit);
            Assert.AreEqual(PumpkinCraft.Cuts, Stage.TablePumpkin.CutShown);
            Assert.IsTrue(Stage.StepPumpkin.Root.gameObject.activeSelf, "her pumpkin glows on her steps");
            Assert.IsTrue(Stage.StepPumpkin.Lit);
            Assert.AreEqual(PumpkinFace.Cheeky, Stage.StepPumpkin.Face);
            Assert.IsFalse(Stage.SpoonShown || Stage.PenShown || Stage.KnifeShown, "the tools are put down");
            yield return Wait(0.2f);
            Assert.IsFalse(Director.ModalOpen, "the controls come back");
            Assert.IsFalse(screen.IsOpen);
            Assert.IsNull(rig.KeepBehindYaw, "the camera is handed back");
            Assert.IsNull(rig.DistanceOverride);
            yield return Until(() => Stage.Doors.Phase(pearl) == DoorPhase.Closed, 15f);
            Assert.IsFalse(Stage.Doors.NeighbourShown(pearl), "Nana goes back in");
            Assert.IsFalse(Stage.Doors.Crafting(pearl));
            StringAssert.Contains("\"pumpkinFace\": \"cheeky\"", File.ReadAllText(NeighbourhoodStore.PathsFor(_directory).Latest));

            // Back during a second carving skips to her lit pumpkin (the new face replaces the old one).
            PlacePipNearTable();
            yield return Wait(0.3f);
            yield return DoorFree(pearl);
            Assert.IsTrue(Stage.Doors.CanInvite(pearl), "Nana's door is free (no visit, nobody queued)");
            Assert.IsTrue(Stage.OpenCarving());
            screen.FaceButton(PumpkinFace.Sleepy).onClick.Invoke();
            screen.CarveButton.onClick.Invoke();
            yield return Until(() => Stage.Carving.Phase == CarvingPhase.Carving, 15f);
            screen.Navigation.Back();
            yield return null;
            yield return null;
            Assert.AreEqual(2, Stage.PumpkinsCarved);
            Assert.AreEqual(PumpkinFace.Sleepy, Stage.State.Pumpkin);
            Assert.AreEqual(PumpkinFace.Sleepy, Stage.StepPumpkin.Face);

            // Closing the picker carves nothing.
            yield return DoorFree(pearl);
            Assert.IsTrue(Stage.Doors.CanInvite(pearl), "Nana's door is free (no visit, nobody queued)");
            Assert.IsTrue(Stage.OpenCarving());
            screen.CloseButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(screen.IsOpen);
            Assert.AreEqual(PumpkinFace.Sleepy, Stage.State.Pumpkin, "nothing lost, nothing changed");

            // Replay keeps it (D31); a confirmed New game clears it.
            Director.Replay();
            yield return null;
            Assert.IsTrue(Stage.StepPumpkin.Root.gameObject.activeSelf, "Replay keeps her pumpkin");
            Stage.OnNewGame();
            yield return null;
            Assert.IsFalse(Stage.StepPumpkin.Root.gameObject.activeSelf, "New game clears it");
            Assert.IsNull(Stage.State.Pumpkin);
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
