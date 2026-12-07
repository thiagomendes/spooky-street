using System.Collections;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Keepsakes;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.LivingStreet;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpookyStreet.Tests.Visual
{
    /// <summary>
    /// Trick-or-treating on the living street (owner, 2026-11-28; docs/living-street-slice.md §6.2), in the running game:
    /// 111 the hall light on and the neighbour's shadow crossing the lit window between rings, 112 a door mid-way open on
    /// its hinge curve, 113 a neighbour handing a treat into a child's pail at the release, 114 a family waiting its turn a
    /// few metres back while the door is busy, 115 Pip handing a treat at her porch, 115b the little queen (a lantern, no
    /// pail) taking her sweet in her free hand, 116a–c a family walking round the
    /// lane's east corner together and 116d the strollers stopping to admire a porch's jack-o'-lanterns. Each moment is
    /// held still (game time stopped) while it is rendered, and the log says what it shows.
    /// </summary>
    [Category("Visual")]
    public class TrickOrTreatCaptureTests : InputTestFixture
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

        private static IEnumerator Shot(string name)
        {
            var game = GameBootstrap.Instance;
            float scale = Time.timeScale;
            Time.timeScale = 0f; // the moment holds still while it renders
            Director.Captions.Clear();
            yield return FrameCapture.Capture(game.CameraRig.OutputCamera, Director.UiCanvas, name, Width, Height);
            Time.timeScale = scale;
            float magenta = FrameCapture.MagentaFraction(FrameCapture.LastFrame);
            Assert.LessOrEqual(magenta, MaxMagenta, $"{name}: {magenta:P1} of the frame is error-shader magenta");
            Assert.Greater(FrameCapture.MeanLuminance(FrameCapture.LastFrame), 0.02f, $"{name}: frame is black");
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

        /// <summary>Runs the game (sped up by <paramref name="speed"/>) until <paramref name="ready"/>; then normal speed.</summary>
        private static IEnumerator Until(System.Func<bool> ready, float realSeconds, float speed = 1f)
        {
            Time.timeScale = speed;
            float until = Time.realtimeSinceStartup + realSeconds;
            while (!ready() && Time.realtimeSinceStartup < until)
            {
                if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Skip();
                }

                yield return null;
            }

            Time.timeScale = 1f;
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

        private static void PlacePip(Vector3 at, Vector3 lookAt)
        {
            var pip = GameBootstrap.Instance.Pip;
            pip.Teleport(at);
            Vector3 to = lookAt - at;
            to.y = 0f;
            pip.transform.rotation = Quaternion.LookRotation(to, Vector3.up);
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

        private static Vector3 World(NeighbourDoor door, float outward, float across, float y)
        {
            DoorStoops.Point(door, outward, across, out float x, out float z);
            return new Vector3(x, y, z);
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator CapturesTrickOrTreating()
        {
            yield return StartGame();
            Assert.IsNotNull(Stage);
            var fogg = LivingStreetLayout.Door(LivingStreetLayout.Fogg);
            var rig = Rig(fogg.Id);

            // 111: Pip has rung Mr. Fogg's bell twice: the hall light is on and his shadow crosses the lit window.
            PlacePip(new Vector3(fogg.StandX + 0.3f, 0.1f, fogg.StandZ - 0.4f), new Vector3(fogg.DoorX, 1f, fogg.DoorZ));
            yield return Until(() => Stage.Doors.CanRing(fogg.Id, Ringer.Pip), 40f, 4f);
            Assert.IsTrue(Stage.Ring(fogg), "ring 1");
            yield return Wait(NeighbourDoors.RingBeat + 0.1f);
            Assert.IsTrue(Stage.Ring(fogg), "ring 2");
            // Taken while the shadow is in the window's right half, clear of the paper ghost in the middle.
            yield return Until(() => Stage.Doors.Silhouette(fogg.Id) >= 0.72f, 4f);
            DoorStoops.HallWindow(fogg, out float window, out _, out _, out _, out _, out _);
            var windowAt = rig.Hinge.parent.TransformPoint(new Vector3((window + fogg.DoorLocalX) * 0.5f, 1.6f, fogg.WallLocalZ));
            Frame(World(fogg, 5.6f, -2.4f, 2.0f), windowAt);
            Debug.Log($"[TrickOrTreatCaptureTests] 111: hall light {Stage.Doors.HallLight(fogg.Id):F2} (lamp on {rig.HallLight.enabled}), " +
                      $"window cover {rig.WindowCover.enabled}, shadow at {Stage.Doors.Silhouette(fogg.Id):F2}, shown {rig.Silhouette.enabled}");
            Assert.IsTrue(rig.Silhouette.enabled, "the shadow is in the window");
            var card = rig.House != null ? SpookyStreet.World.ModelKit.FindDeep(rig.House, SpookyStreet.Core.World.LaneHouseArt.RoomGlow) : null;
            var cardRenderer = card != null ? card.GetComponent<Renderer>() : null;
            Debug.Log($"[TrickOrTreatCaptureTests] 111: shadow bounds {rig.Silhouette.bounds}, cover bounds {rig.WindowCover.bounds}, " +
                      $"window centre {rig.Hinge.parent.TransformPoint(new Vector3(window, 1.75f, -2.75f))}, room cards " +
                      $"{(cardRenderer != null ? cardRenderer.bounds.ToString() : "none")}, house at {(rig.House != null ? rig.House.position + " yaw " + rig.House.eulerAngles.y : "none")}, " +
                      $"door frame yaw {rig.Hinge.parent.eulerAngles.y}");
            yield return Shot("111_doorbell_hall_light_shadow");

            // 112: the third ring: his hand on the door's edge, the leaf mid-way on its hinge curve.
            yield return Until(() => Stage.Doors.CanRing(fogg.Id, Ringer.Pip), 4f);
            Assert.IsTrue(Stage.Ring(fogg), "ring 3 opens the door");
            yield return Until(() => Stage.Doors.SwingDegrees(fogg.Id) >= fogg.Gag.OpenDegrees * 0.45f, 4f);
            Frame(World(fogg, 3.6f, 2.2f, 1.8f), World(fogg, 0.2f, -0.1f, 1.3f));
            Debug.Log($"[TrickOrTreatCaptureTests] 112: swing {Stage.Doors.SwingDegrees(fogg.Id):F0} of {fogg.Gag.OpenDegrees:F0} deg, " +
                      $"phase {Stage.Doors.Phase(fogg.Id)}");
            yield return Shot("112_door_mid_open");
            yield return Until(() => Stage.Doors.Phase(fogg.Id) == DoorPhase.Closed, 20f);

            // 113: a family at a door: the neighbour lets a sweet go over a child's pail.
            PlacePip(new Vector3(-12f, 0.1f, -8f), Vector3.zero); // out of the way
            string door113 = null;
            yield return Until(() =>
            {
                foreach (var d in LivingStreetLayout.Doors)
                {
                    if (Stage.Doors.Holder(d.Id) >= 0 && Stage.Doors.Phase(d.Id) == DoorPhase.Giving)
                    {
                        door113 = d.Id;
                        return true;
                    }
                }

                return false;
            }, 90f, 6f);
            Assert.IsNotNull(door113, "a family visits a door");
            var d113 = LivingStreetLayout.Door(door113);
            yield return Until(() =>
                Stage.Doors.Figure(door113, 0, out _, out _, out _, out _, out _, out var clip, out float t, out _) &&
                clip == SpookyStreet.Core.LivingStreet.WalkerClip.GiveTreat && t >= WalkerClips.GiveRelease + 0.03f, 25f);
            Stage.Doors.Figure(door113, 0, out float gx, out float gz, out _, out _, out _, out var gclip, out float gt, out _);
            Frame(World(d113, DoorStoops.TreatOut(d113) + 0.4f, 2.3f, 1.25f), new Vector3(gx, 0.75f, gz) +
                  (World(d113, DoorStoops.ReceiveOut(d113), 0f, 0f) - new Vector3(gx, 0f, gz)) * 0.5f);
            Debug.Log($"[TrickOrTreatCaptureTests] 113: {door113}, giver clip {gclip} at {gt:F2} s, sweets shown {Stage.SweetsShown}, " +
                      $"giver has GiveTreat {Rig(door113).Figures[0].HasClip(SpookyStreet.Core.Crowd.CrowdClipTimings.GiveTreat)}");
            yield return Shot("113_neighbour_treat_into_pail");

            // 114: Pip holds Mr. Fogg's door (one ring) and a family waits its turn a few metres back on the sidewalk.
            PlacePip(new Vector3(fogg.StandX + 0.3f, 0.1f, fogg.StandZ - 0.4f), new Vector3(fogg.DoorX, 1f, fogg.DoorZ));
            yield return Until(() => Stage.Doors.CanRing(fogg.Id, Ringer.Pip) && Stage.Doors.Phase(fogg.Id) == DoorPhase.Closed, 60f, 6f);
            Assert.IsTrue(Stage.Ring(fogg));
            int queued = -1;
            yield return Until(() =>
            {
                for (int g = 0; g < Stage.Crowd.Clock.GroupCount; g++)
                {
                    if (Stage.Crowd.Clock.IsQueued(g) && Stage.Crowd.Clock.DoorOf(g) == fogg.Id)
                    {
                        queued = g;
                    }
                }

                return queued >= 0;
            }, 120f, 6f);
            Assert.GreaterOrEqual(queued, 0, "a family waits its turn");
            yield return Wait(1.0f);
            var waiting = Stage.Crowd.Bodies[Stage.Crowd.Clock.FirstWalker(queued)].Root.position;
            // From the sidewalk beyond Pip, looking back past her at the family waiting a few metres back.
            var pipAt = new Vector3(fogg.StandX, 0.6f, fogg.StandZ);
            var along = waiting - pipAt;
            along.y = 0f;
            Frame(pipAt - along.normalized * 3.2f + new Vector3(0f, 1.7f, -1.6f), Vector3.Lerp(pipAt, waiting, 0.55f) + Vector3.up * 0.3f);
            Debug.Log($"[TrickOrTreatCaptureTests] 114: family {queued} waits at ({waiting.x:F1}, {waiting.z:F1}), Pip at the stand");
            yield return Shot("114_group_waits_turn");
            yield return Wait(NeighbourDoors.RingBeat);
            Stage.Ring(fogg);
            yield return Wait(NeighbourDoors.RingBeat + 0.1f);
            Stage.Ring(fogg);
            yield return Until(() => Stage.Doors.Phase(fogg.Id) == DoorPhase.Closed, 20f);

            // Case 01's radio points at Pip's porch until the child has looked at the star lantern and up at the round
            // window (a crowd at her steps would point there, §3.4 rule 2); after that the groups may turn in.
            Director.Do(LanternAction.Of(LanternActionKind.LookAtLantern));
            Director.Do(LanternAction.Of(LanternActionKind.LookUp));
            yield return Wait(0.3f);
            Director.Bench.End();
            Assert.IsTrue(LanternWorld.PorchOpen(Director.Lantern), "the radio points away from her porch now");

            // 115: Pip's lantern hangs; a family rings her bell and she hands a treat to each child.
            Stage.MakeLantern(new PipLantern(LanternShape.Bat, LanternColour.Orange));
            PlacePip(new Vector3(0.35f, 0.1f, -12.35f), new Vector3(0.35f, 0f, -10f));
            yield return Until(() => Stage.Crowd.Clock.WaitingAtPorch >= 0, 150f, 6f);
            Assert.GreaterOrEqual(Stage.Crowd.Clock.WaitingAtPorch, 0, "a family came to Pip's bell");
            bool handing = false;
            int queen = -1;
            float queenAt = 0f;
            System.Action<string> watch = what =>
            {
                handing |= what.StartsWith("Pip hands a treat", System.StringComparison.Ordinal);
                const string released = "treat for walker ";
                if (queen < 0 && what.StartsWith(released, System.StringComparison.Ordinal) &&
                    int.TryParse(what.Substring(released.Length), out int w) && Stage.Crowd.Bodies[w].TakesTreatInHand)
                {
                    queen = w;
                    queenAt = Time.time;
                }
            };
            Stage.Happened += watch;
            Assert.IsTrue(Stage.GiveTreat());
            yield return Until(() => handing, 10f);
            yield return Wait(WalkerClips.HandRelease + 0.04f);
            Frame(new Vector3(2.6f, 1.4f, -10.6f), new Vector3(0.35f, 0.75f, -11.9f));
            Debug.Log($"[TrickOrTreatCaptureTests] 115: sweets shown {Stage.SweetsShown}, treats given {Stage.TreatsGiven}");
            yield return Shot("115_pip_hands_treat_porch");

            // 115b: the little queen carries a lantern, not a pail: her sweet lands in her free hand (never beside the
            // lantern) and goes as she closes it. Taken just after the drop, the sweet resting on her fingers.
            yield return Until(() => queen >= 0, 12f);
            Stage.Happened -= watch;
            if (queen >= 0)
            {
                yield return Until(() => Time.time >= queenAt + LivingStreetStage.DropSeconds + 0.06f, 2f);
                var q = Stage.Crowd.Bodies[queen];
                Vector3 catchAt = q.TreatCatch();
                // From her free hand's side (her left), clear of Pip in front of her.
                Frame(q.Root.position + q.Root.forward * 0.85f - q.Root.right * 0.95f + Vector3.up * 1.0f, catchAt + Vector3.down * 0.08f);
                var hand = q.Bone(SpookyStreet.Core.Crowd.CrowdKit.FreeHandBone);
                Debug.Log($"[TrickOrTreatCaptureTests] 115b: {q.KitId} takes her sweet in her free hand at {catchAt}, " +
                          $"fingers at {(hand != null ? hand.position.ToString() : "none")}, pail mouth {q.PailMouth()}, sweets shown {Stage.SweetsShown}");
                yield return Shot("115b_queen_sweet_in_hand");
            }
            else
            {
                Debug.Log("[TrickOrTreatCaptureTests] 115b: the family at Pip's porch has no lantern carrier this time");
            }

            yield return Wait(8f);

            // 116a-c: a family turns the lane's east corner together (three moments 0.5 s apart), on a curve.
            PlacePip(new Vector3(-12f, 0.1f, -8f), Vector3.zero);
            yield return Until(() =>
            {
                var p = Stage.Crowd.Bodies[0].Root.position;
                return !Stage.Crowd.Clock.IsStopped(0) && Mathf.Abs(p.x - (CrowdRoutes.EastTurnX - 1.6f)) < 0.3f && p.z > 1.2f;
            }, 150f, 6f);
            Frame(new Vector3(CrowdRoutes.EastTurnX - 3.4f, 2.4f, -4.6f), new Vector3(CrowdRoutes.EastTurnX - 0.4f, 0.7f, 0.2f));
            foreach (string letter in new[] { "a", "b", "c" })
            {
                var lead = Stage.Crowd.Bodies[0].Root;
                Debug.Log($"[TrickOrTreatCaptureTests] 116{letter}: lead child at ({lead.position.x:F2}, {lead.position.z:F2}) facing {lead.eulerAngles.y:F0}");
                yield return Shot("116" + letter + "_family_turns_corner");
                yield return Wait(0.5f);
            }

            // 116d: the strollers stop to admire Mr. Fogg's stacked jack-o'-lanterns (the grown-up chats, the child points).
            int strollers = Stage.Crowd.Clock.GroupCount - 1;
            yield return Until(() =>
            {
                var p = Stage.Crowd.Bodies[Stage.Crowd.Clock.FirstWalker(strollers)].Root.position;
                return Stage.Crowd.Clock.IsStopped(strollers) && Mathf.Abs(p.x - 31.2f) < 1.5f && Mathf.Abs(p.z - 0.4f) < 1.5f;
            }, 150f, 6f);
            yield return Wait(1.0f);
            var admire = Stage.Crowd.Bodies[Stage.Crowd.Clock.FirstWalker(strollers)].Root.position;
            // From behind and beside them, looking where they look (the porch they admire is in the frame).
            var gaze = Stage.Crowd.Bodies[Stage.Crowd.Clock.FirstWalker(strollers)].Root.forward;
            gaze.y = 0f;
            gaze.Normalize();
            var beside = new Vector3(gaze.z, 0f, -gaze.x);
            Frame(admire - gaze * 3.2f + beside * 1.6f + Vector3.up * 1.6f, admire + gaze * 3.5f + Vector3.up * 0.9f);
            Debug.Log($"[TrickOrTreatCaptureTests] 116d: strollers stopped at ({admire.x:F1}, {admire.z:F1})");
            yield return Shot("116d_admire_decoration");
        }

        /// <summary>Mean luminance of a small box of the last frame around a viewport point (0..1).</summary>
        /// <summary>
        /// A world point in the last captured frame. The capture renders at its own size and then gives the camera back
        /// to the batchmode screen, whose aspect differs, so the projection is made at the captured frame's aspect.
        /// </summary>
        private static Vector3 CaptureViewport(Camera camera, Vector3 world)
        {
            var frame = FrameCapture.LastFrame;
            camera.aspect = (float)frame.width / frame.height;
            Vector3 viewport = camera.WorldToViewportPoint(world);
            camera.ResetAspect();
            return viewport;
        }

        private static float BoxLuminance(Vector3 viewport, int half = 3)
        {
            var frame = FrameCapture.LastFrame;
            int cx = Mathf.RoundToInt(viewport.x * frame.width);
            int cy = Mathf.RoundToInt(viewport.y * frame.height);
            double sum = 0;
            int n = 0;
            for (int y = cy - half; y <= cy + half; y++)
            {
                for (int x = cx - half; x <= cx + half; x++)
                {
                    if (x < 0 || y < 0 || x >= frame.width || y >= frame.height)
                    {
                        continue;
                    }

                    var c = frame.GetPixel(x, y);
                    sum += 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b;
                    n++;
                }
            }

            return n == 0 ? -1f : (float)(sum / n);
        }

        /// <summary>
        /// The neighbours' own shadows behind the frosted hall windows between rings (owner, 2026-12-07; docs/living-street-door-shadow.md),
        /// at three doors with different outlines: 111b/c Mr. Fogg (bobble beanie and beard, a tin), 111d/e Nana Pearl
        /// (her bun and basket, walking the other way), 111f/g the two Abbotts one behind the other in their narrow window.
        /// Each door: the gameplay camera of frame 111 and close on the window, the same held moment. At Mr. Fogg's and Nana
        /// Pearl's the head must read darker than the frosted glass beside it (runs 223 to 227 were green with the shadow
        /// hidden behind the room card).
        /// </summary>
        [UnityTest]
        [Timeout(420000)]
        public IEnumerator CapturesTheNeighboursShadowsAtTheirWindows()
        {
            yield return StartGame();
            Assert.IsNotNull(Stage);
            var shots = new (string Id, float Progress, string Game, string Close, bool Measure)[]
            {
                (LivingStreetLayout.Fogg, 0.3f, "111b_shadow_fogg_game", "111c_shadow_fogg_close", true),
                (LivingStreetLayout.Pearl, 0.3f, "111d_shadow_pearl_game", "111e_shadow_pearl_close", true),
                (LivingStreetLayout.Abbotts, 0.5f, "111f_shadow_abbotts_game", "111g_shadow_abbotts_close", false),
            };
            foreach (var s in shots)
            {
                var door = LivingStreetLayout.Door(s.Id);
                var rig = Rig(s.Id);
                var frame = rig.Hinge.parent;
                Assert.IsTrue(rig.ShadowArt, s.Id + ": the shadow art is in use (atlas and paper shader found)");
                PlacePip(new Vector3(door.StandX, 0.1f, door.StandZ), new Vector3(door.DoorX, 1f, door.DoorZ));
                yield return Until(() => Stage.Doors.CanRing(door.Id, Ringer.Pip) && Stage.Doors.Phase(door.Id) == DoorPhase.Closed, 90f, 6f);
                Assert.IsTrue(Stage.Ring(door), s.Id + " ring 1");
                yield return Wait(NeighbourDoors.RingBeat + 0.1f);
                Assert.IsTrue(Stage.Ring(door), s.Id + " ring 2");
                yield return Until(() => Stage.Doors.Silhouette(door.Id) >= s.Progress, 4f);
                float progress = Stage.Doors.Silhouette(door.Id);
                Assert.IsTrue(rig.Silhouette.enabled && rig.Frost.enabled, s.Id + ": the shadow on the frosted glass");

                DoorStoops.HallWindow(door, out float centre, out float bottom, out float top, out _, out float wall, out float toward);
                float mid = (bottom + top) * 0.5f;
                var gameEye = World(door, 5.6f, 2.4f * Mathf.Sign(centre - door.DoorLocalX), 2.0f);
                var gameAt = frame.TransformPoint(new Vector3((centre + door.DoorLocalX) * 0.5f, 1.6f, wall));
                var closeEye = frame.TransformPoint(new Vector3(centre + 0.35f * toward, mid + 0.1f, wall - 2.3f));
                var closeAt = frame.TransformPoint(new Vector3(centre, mid, wall));
                int count = DoorShadows.FigureCount(door, Stage.Set.OneShadowFigure);
                float root = DoorShadows.Root(door, DoorShadows.FigureProgress(progress, 0, count));
                Debug.Log($"[TrickOrTreatCaptureTests] {s.Game}: {door.Id} shadow at {progress:F2}, {count} figure(s), lead root x {root:F2} " +
                          $"(window {centre:F2}), frame {DoorShadows.Frame(progress, 0, false)}, frost {DoorShadows.Frost(Stage.Doors.HallLight(door.Id)):F2}, " +
                          $"reduced motion {SpookyStreet.World.AmbientMotion.ReducedMotion}, one figure {Stage.Set.OneShadowFigure}");

                Time.timeScale = 0f; // the same held moment for both views
                Frame(gameEye, gameAt);
                yield return Shot(s.Game);
                Frame(closeEye, closeAt);
                yield return Shot(s.Close);
                if (s.Measure)
                {
                    var camera = GameBootstrap.Instance.CameraRig.OutputCamera;
                    // The middle of the head (below a hat or a bun), which stands over the tile's centre, just ahead of the root.
                    float headY = DoorStoops.Sill + DoorShadows.HeadHeight - 0.05f;
                    float headX = root + toward * DoorShadows.TileAhead;
                    float head = BoxLuminance(CaptureViewport(camera, frame.TransformPoint(new Vector3(headX, headY, wall))));
                    float glass = BoxLuminance(CaptureViewport(camera, frame.TransformPoint(new Vector3(2f * centre - headX, headY, wall))));
                    Debug.Log($"[TrickOrTreatCaptureTests] {s.Close}: head luminance {head:F3}, frosted glass beside it {glass:F3}");
                    Assert.Greater(glass, 0.35f, s.Id + ": the frosted window is lit");
                    Assert.Less(head, glass * 0.7f, s.Id + ": the neighbour's head reads darker than the frosted glass beside it");
                }

                Time.timeScale = 1f;
            }
        }
    }
}
