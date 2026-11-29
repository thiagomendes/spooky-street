using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.LivingStreet;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// The west lane and its bend as the game builds them (docs/living-street-west-lane.md), nothing staged but the camera:
    /// 119_west_gap_from_heart: the gameplay camera behind Pip in the heart, the hedge gap and the lane beyond it.
    /// 120_west_lane_start: just through the gap, looking down the lane (the Hallorans' party house, the saltbox, the cedar
    /// house, and the bend's corner). 121_west_bend_steps: at the ramp's foot, the steps climbing to the cider table and
    /// Bramble Row's roofs and washing lines beyond. 121b_cider_table: on the landing, the table and the two Bramble Row
    /// grown-ups chatting. 122_hallorans_treat_handover: Pip rang the party house's bell three times, Mrs. Halloran hands
    /// her a treat, Mr. Halloran in the doorway. 123_culling_west_looks_east: from the west lane's bend looking back east over
    /// the heart, the east lane culled as a whole (counts logged); 123b_culling_heart_looks_east: from the heart, the east
    /// lane drawn again.
    /// </summary>
    [Category("Visual")]
    public class WestLaneCaptureTests : InputTestFixture
    {
        private const int Width = 1278;
        private const int Height = 590;
        private const float MaxMagenta = 0.005f;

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

        public override void TearDown()
        {
            Time.timeScale = 1f;
            base.TearDown();
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static LivingStreetStage Stage => Director.Living;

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

        private static IEnumerator Shot(string name, bool keepCaptions = false)
        {
            var game = GameBootstrap.Instance;
            float scale = Time.timeScale;
            if (!keepCaptions)
            {
                Director.Captions.Clear();
            }

            Time.timeScale = 0f;
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, Director.UiCanvas, name, Width, Height);
            Time.timeScale = scale;
            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
        }

        private static void Face(Vector3 at, Vector3 lookAt)
        {
            var game = GameBootstrap.Instance;
            game.Pip.Teleport(at);
            Vector3 to = lookAt - at;
            to.y = 0f;
            game.Pip.transform.rotation = Quaternion.LookRotation(to, Vector3.up);
            game.CameraRig.Orbit.RequestRecenter();
        }

        private static void Frame(Vector3 eye, Vector3 at)
        {
            var camera = GameBootstrap.Instance.CameraRig.OutputCamera;
            var brain = camera.GetComponent("CinemachineBrain") as Behaviour;
            if (brain != null)
            {
                brain.enabled = false;
            }

            camera.transform.position = eye;
            camera.transform.LookAt(at);
        }

        private static LivingStreetSet.DoorRig Rig(string id)
        {
            foreach (var rig in Stage.Set.Doors)
            {
                if (rig.Door.Id == id)
                {
                    return rig;
                }
            }

            return null;
        }

        private static IEnumerator StartGame()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            GameBootstrap.Instance.Ui.NewGameButton.onClick.Invoke();
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            if (Director.Cutscenes != null && Director.Cutscenes.Playing)
            {
                Director.Cutscenes.Player.SkipNow();
            }

            yield return Wait(0.3f);
            GameBootstrap.Instance.Ui.FirstPrompt.SetActive(false);
        }

        [UnityTest]
        [Timeout(420000)]
        public IEnumerator CaptureTheWestLaneAndItsBend()
        {
            yield return StartGame();
            var game = GameBootstrap.Instance;
            if (!game.Environment.UsesModels || Resources.Load<GameObject>(LaneHouseArt.Folder + "/" + LaneHouseArt.House(LaneHouseArt.Hallorans)) == null)
            {
                Assert.Ignore("Environment or west lane models are not committed.");
            }

            Assert.IsNotNull(Stage, "the living street");
            foreach (var door in LivingStreetLayout.WestDoors)
            {
                var rig = Rig(door.Id);
                Assert.IsNotNull(rig.House, door.Id + ": the west lane's own house");
                Assert.AreEqual(LaneHouseArt.House(door.Id), rig.House.name);
                Assert.AreEqual(LaneHouseArt.DoorLeaf(door.Id), rig.Leaf.name);
                foreach (var body in rig.Figures)
                {
                    Assert.IsTrue(body.IsKit, door.Id + ": the neighbour is a crowd kit body");
                }
            }

            Assert.AreEqual(3, Stage.Set.BendArt.Count, "the steps, the cider table and Bramble Row's skyline");
            Assert.AreEqual(2, Stage.Set.Chatters.Count, "two Bramble Row grown-ups at the cider table");

            // 119: in the heart, the gameplay camera behind Pip, looking west through the hedge gap.
            Face(new Vector3(-14.5f, 0.1f, -0.8f), new Vector3(-30f, 0f, 0.6f));
            yield return Wait(2.0f);
            yield return Shot("119_west_gap_from_heart");

            // 120: just through the gap, looking down the west lane toward the bend.
            Face(new Vector3(-23.6f, 0.1f, -0.4f), new Vector3(-36f, 0f, 1.2f));
            yield return Wait(2.0f);
            yield return Shot("120_west_lane_start");

            // 121: at the ramp's foot, the steps climbing to the cider table and Bramble Row beyond.
            Face(new Vector3(WestLaneLayout.StepsX + 0.6f, 0.1f, 2.4f), new Vector3(WestLaneLayout.StepsX, 1.5f, 14f));
            yield return Wait(2.0f);
            yield return Shot("121_west_bend_steps");

            // 121b: on the landing in front of the table, the two grown-ups chatting behind it.
            Face(new Vector3(WestLaneLayout.TableViewX + 0.3f, WestLaneLayout.LandingY + 0.15f, WestLaneLayout.TableViewZ - 0.4f),
                new Vector3(WestLaneLayout.TableX, WestLaneLayout.LandingY, WestLaneLayout.TableZ));
            yield return Wait(2.0f);
            var pip = game.Pip.transform.position;
            Debug.Log($"[WestLaneCaptureTests] Pip on the landing at {pip} (landing {WestLaneLayout.LandingY:F2} m), grounded {game.Pip.Grounded}");
            Assert.Greater(pip.y, WestLaneLayout.LandingY - 0.2f, "Pip stands on the landing, not under it");
            yield return Shot("121b_cider_table");

            // 122: the party house: three rings, the door opens, Mrs. Halloran brings Pip her treat.
            var party = LivingStreetLayout.Door(LivingStreetLayout.Hallorans);
            Vector3 stand = new Vector3(party.StandX, 0.1f, party.StandZ);
            Vector3 doorAt = new Vector3(party.DoorX, 0f, party.DoorZ);
            Face(stand + (stand - doorAt).normalized * 0.25f, doorAt);
            yield return Wait(1.6f);
            float free = Time.realtimeSinceStartup + 40f;
            while (!Stage.Doors.CanRing(party.Id, Ringer.Pip) && Time.realtimeSinceStartup < free)
            {
                yield return null; // the west lane's family may be visiting
            }

            for (int r = 0; r < NeighbourDoors.RingsToOpen; r++)
            {
                Assert.IsTrue(Stage.Ring(party), "ring " + (r + 1));
                yield return Wait(r < NeighbourDoors.RingsToOpen - 1 ? NeighbourDoors.RingBeat + 0.1f : 0.1f);
            }

            float until = Time.realtimeSinceStartup + 12f;
            int treats = Stage.TreatsReceived;
            bool handing = false;
            while (Time.realtimeSinceStartup < until && Stage.TreatsReceived == treats)
            {
                handing = Stage.Doors.Figure(party.Id, 0, out _, out _, out _, out _, out _, out var clip, out float t, out _) &&
                          clip == WalkerClip.GiveTreat && t >= WalkerClips.GiveRelease - 0.15f;
                if (handing)
                {
                    break;
                }

                if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Skip();
                }

                yield return null;
            }

            Debug.Log($"[WestLaneCaptureTests] the Hallorans: swing {Stage.Doors.SwingDegrees(party.Id):F0} deg, handing {handing}, " +
                      $"phase {Stage.Doors.Phase(party.Id)}, figures drawn {Rig(party.Id).Figures[0].Drawn}/{Rig(party.Id).Figures[1].Drawn}");
            Assert.IsTrue(handing || Stage.TreatsReceived > treats, "Mrs. Halloran hands Pip her treat");
            yield return Shot("122_hallorans_treat_handover", keepCaptions: true);
            float shut = Time.realtimeSinceStartup + 20f;
            while (Stage.Doors.Phase(party.Id) != DoorPhase.Closed && Time.realtimeSinceStartup < shut)
            {
                yield return null;
            }

            Director.Captions.Clear();

            // 123: the culling check. From the west lane looking back east over the heart, the east lane is culled as a
            // whole; from the heart, it is drawn again.
            var culling = Stage.Culling;
            // Backyards build: the east lane goes only once the camera is in the west lane's bend.
            Face(new Vector3(-40f, 0.1f, 1.2f), new Vector3(0f, 0f, 0f));
            yield return Wait(1.0f);
            var eye = new Vector3(-39f, 3.2f, 1.5f);
            Frame(eye, new Vector3(10f, 2.2f, 0f));
            culling.Decide(eye.x, eye.z);
            Debug.Log($"[WestLaneCaptureTests] culling from the west lane: viewer {culling.Viewer}, east renderers {culling.EastCount}, " +
                      $"west {culling.WestCount}, culled {culling.Culled}");
            Assert.AreEqual(StreetSector.WestLane, culling.Viewer);
            Assert.AreEqual(culling.EastCount, culling.Culled, "every east lane renderer is culled");
            yield return Shot("123_culling_west_looks_east");
            eye = new Vector3(-6f, 3.2f, -1.5f);
            Frame(eye, new Vector3(30f, 2.2f, 1f));
            culling.Decide(eye.x, eye.z);
            Debug.Log($"[WestLaneCaptureTests] culling from the heart: viewer {culling.Viewer}, culled {culling.Culled}");
            Assert.AreEqual(StreetSector.Heart, culling.Viewer);
            Assert.AreEqual(0, culling.Culled, "from the heart both lanes may draw (the frustum leaves out the one behind)");
            yield return Shot("123b_culling_heart_looks_east");
        }
    }
}
