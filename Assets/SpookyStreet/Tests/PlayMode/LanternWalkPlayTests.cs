using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Audio;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.LivingStreet;
using SpookyStreet.Localization;
using SpookyStreet.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WalkKeys = SpookyStreet.Core.Localization.LocalizationKeys.LanternWalk;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// The Lantern Walk in the running game (docs/living-street-lantern-walk.md): Coach Amara and the lantern children
    /// walk their loop in the crowd's budget, outside the case block; Pip joins with Join, is walked along her spot by her
    /// own motor with no stick at all, keeps her place, steps out with Step out (the stick is hers again), and the end
    /// cheer saves her a spot in the neighbourhood file. The crowd's murmur plays as a second bed under the case.
    /// </summary>
    public class LanternWalkPlayTests : InputTestFixture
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

            Assert.IsNotNull(Stage, "the living street is built with the case");
            Assert.IsNotNull(Stage.Walk, "with its Lantern Walk");
        }

        private static void SkipDialogue()
        {
            if (Director.Dialogue.IsOpen)
            {
                Director.Dialogue.Skip();
            }
        }

        /// <summary>Puts Pip on the walk's line, a little beside her spot, facing it.</summary>
        private static void PlacePipBySpot()
        {
            Stage.Walk.PipSpot(out float sx, out float sz, out _, out _, out _);
            var pip = GameBootstrap.Instance.Pip;
            pip.Teleport(new Vector3(sx + 1.2f, 0.1f, sz + 0.4f));
        }

        /// <summary>
        /// True when the camera's sight line from <paramref name="eye"/> to <paramref name="target"/> passes through the
        /// walker's body (a capsule from its feet to its height, a little wider than its collider).
        /// </summary>
        private static bool Blocks(Vector3 eye, Vector3 target, CrowdBody body)
        {
            // The collider is tall on purpose (Pip never lands on a head); the body itself is a child's or a grown-up's height.
            bool grownUp = body.Capsule != null && body.Capsule.radius > 0.22f;
            float height = grownUp ? 1.75f : 1.1f;
            float radius = (body.Capsule != null ? body.Capsule.radius : 0.25f) + 0.05f;
            Vector3 feet = body.Root.position;
            for (int i = 1; i < 20; i++)
            {
                Vector3 p = Vector3.Lerp(eye, target, i / 20f);
                if (p.y < feet.y || p.y > feet.y + height)
                {
                    continue;
                }

                var flat = new Vector2(p.x - feet.x, p.z - feet.z);
                if (flat.magnitude < radius)
                {
                    return true;
                }
            }

            return false;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator PipJoinsAndWalksWithTheLineWithNoSteeringThenStepsOut()
        {
            yield return StartGame();
            var walk = Stage.Walk;
            Assert.AreEqual(LanternWalkLayout.MaxWalkers, Stage.Crowd.WalkBodies.Count, "Amara and every lantern child have a body");
            Assert.AreEqual(LanternWalkRules.BaseLanterns, Stage.WalkLanterns(), "no case solved yet: three lanterns");

            // Wait until the line walks, then join with the Join prompt beside her spot.
            Time.timeScale = 4f;
            float until = Time.realtimeSinceStartup + 60f;
            while (walk.Phase != LanternWalkPhase.Walking && Time.realtimeSinceStartup < until)
            {
                SkipDialogue();
                yield return null;
            }

            Assert.AreEqual(LanternWalkPhase.Walking, walk.Phase);
            PlacePipBySpot();
            yield return null;
            Stage.Walk.PipSpot(out float sx, out float sz, out _, out _, out _);
            Assert.IsTrue(walk.JoinOffered(GameBootstrap.Instance.Pip.transform.position.x, GameBootstrap.Instance.Pip.transform.position.z),
                "the Join prompt is offered beside her spot");
            Assert.IsTrue(Stage.JoinWalk());
            Assert.IsTrue(Stage.InWalk);
            Assert.IsTrue(GameBootstrap.Instance.Controls.PlayerMoveMuted, "in the line the stick is not needed");

            // Walk with the line for 30 game seconds: she keeps her spot, never enters the case block.
            float worst = 0f, started = Time.time;
            int frames = 0, blocked = 0, sideways = 0;
            var lens = GameBootstrap.Instance.CameraRig.OutputCamera.transform;
            var pip = GameBootstrap.Instance.Pip.transform;
            var crowdBodies = new HashSet<CrowdBody>(Stage.Crowd.WalkBodies);
            until = Time.realtimeSinceStartup + 60f;
            while (Time.time - started < 30f && Time.realtimeSinceStartup < until)
            {
                SkipDialogue();
                yield return null;
                Assert.IsTrue(Stage.InWalk, "she stays in the line until she steps out");
                Assert.IsFalse(LivingStreetLayout.InHeart(pip.position.x, pip.position.z), "the walk never enters the case block");
                Assert.IsTrue(CollisionRules.InsideWalls(pip.position.x, pip.position.z, 0.1f));
                if (Time.time - started > 8f)
                {
                    // The play camera's line to Pip's chest stays clear of every walker in the line.
                    Vector3 eye = lens.position, chest = pip.position + Vector3.up * 0.8f;
                    foreach (var body in crowdBodies)
                    {
                        if (body.Drawn && Blocks(eye, chest, body))
                        {
                            blocked++;
                            Debug.Log($"[LanternWalkPlayTests] {body.KitId} at {body.Root.position} between the camera at {eye} and Pip at {pip.position}");
                            break;
                        }
                    }
                }

                if (Time.time - started > 8f && walk.Phase == LanternWalkPhase.Walking && walk.LeaderSpeed > 0.5f)
                {
                    // She faces the way the line walks (no crab-walking at the line's slow pace).
                    walk.PipSpot(out _, out _, out float lineYaw, out _, out _);
                    bool off = Mathf.Abs(Mathf.DeltaAngle(pip.eulerAngles.y, lineYaw)) > 40f;
                    sideways += off ? 1 : 0;
                    if (off && sideways % 8 == 1)
                    {
                        walk.PipSpot(out float px, out float pz, out _, out _, out _);
                        var state = GameBootstrap.Instance.Pip.State;
                        float nearest = float.MaxValue;
                        foreach (var body in crowdBodies)
                        {
                            if (body.Drawn)
                            {
                                nearest = Mathf.Min(nearest, Vector3.Distance(body.Root.position, pip.position));
                            }
                        }

                        Debug.Log($"[LanternWalkPlayTests] facing {pip.eulerAngles.y:F0} vs line {lineYaw:F0}; Pip {pip.position}, spot ({px:F2}, {pz:F2}), " +
                                  $"velocity ({state.VelocityX:F2}, {state.VelocityZ:F2}), scripted {GameBootstrap.Instance.Controls.ScriptedMove}, " +
                                  $"nearest walker {nearest:F2} m, grounded {state.Grounded}");
                    }
                }

                if (Time.time - started > 6f && walk.Phase == LanternWalkPhase.Walking)
                {
                    walk.PipSpot(out sx, out sz, out _, out _, out _);
                    worst = Mathf.Max(worst, Vector2.Distance(new Vector2(pip.position.x, pip.position.z), new Vector2(sx, sz)));
                    frames++;
                }
            }

            Assert.AreEqual(0, blocked, "no walker ever comes between the play camera and Pip in the line");
            Assert.AreEqual(0, sideways, "she faces the way the line walks");
            Debug.Log($"[LanternWalkPlayTests] Pip in the line: worst gap to her spot {worst:F2} m over {frames} frames; " +
                      $"phase {walk.Phase}, lap time {walk.LapTime:F1} s; Pip facing {pip.eulerAngles.y:F0}, camera yaw {GameBootstrap.Instance.CameraRig.EffectiveYaw:F0}");
            Assert.Greater(frames, 30);
            Assert.Less(worst, 0.9f, "her motor walks her in her place (no steering test)");
            foreach (var body in crowdBodies)
            {
                Assert.IsFalse(LivingStreetLayout.InHeart(body.Root.position.x, body.Root.position.z), body.KitId);
            }

            // Step out: the stick is hers again.
            Assert.IsTrue(Stage.LeaveWalk());
            yield return null;
            Assert.IsFalse(Stage.InWalk);
            Assert.IsFalse(GameBootstrap.Instance.Controls.PlayerMoveMuted);
            Assert.AreEqual(Vector2.zero, GameBootstrap.Instance.Controls.ScriptedMove);
            Assert.AreEqual(1, Stage.WalkJoins);
            Assert.AreEqual(1, Stage.WalkLeaves);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TheEndCheerSavesHerASpot()
        {
            yield return StartGame();
            var walk = Stage.Walk;
            PlacePipBySpot();
            yield return null;
            Assert.IsTrue(Stage.JoinWalk());
            Time.timeScale = 8f;
            float until = Time.realtimeSinceStartup + 90f;
            while (Stage.WalksFinished == 0 && Time.realtimeSinceStartup < until)
            {
                SkipDialogue();
                yield return null;
            }

            Time.timeScale = 1f;
            Assert.AreEqual(1, Stage.WalksFinished, "the walk came round to its end cheer with Pip in the line");
            Assert.IsTrue(walk.HasWalked);
            Assert.IsTrue(Stage.State.Walked, "the street remembers it");
            var reread = new NeighbourhoodStore(new DiskSaveFileSystem(), _directory);
            Assert.IsTrue(reread.Load().Walked, "in neighbourhood.json");
            Assert.AreEqual((walk.ActiveChildren + 1) * LanternWalkClock.Spacing, walk.SpotBack, 1e-4f,
                "Amara keeps her the end of the line");

            // Amara's line follows the cheer.
            until = Time.realtimeSinceStartup + 6f;
            while (Stage.LastWalkLine != WalkKeys.YourSpot && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Assert.AreEqual(WalkKeys.YourSpot, Stage.LastWalkLine);
        }

        [UnityTest]
        [Timeout(180000)]
        public IEnumerator TheCrowdMurmursUnderTheCaseAndCheersStayUnderIt()
        {
            yield return StartGame();
            var audio = GameBootstrap.Instance.Audio;
            Assert.IsNotNull(audio);
            var catalog = AudioEvents.CreateCatalog();
            foreach (string id in new[] { AudioEvents.AmbCrowdMurmur, AudioEvents.StreetStepsStone, AudioEvents.StreetStepsGrass, AudioEvents.StreetKidCheer })
            {
                for (int take = 1; take <= catalog.Get(id).Variants; take++)
                {
                    Assert.IsNotNull(Resources.Load<AudioClip>(catalog.Get(id).ResourcePath(take)), id + " take " + take + " ships");
                }
            }

            for (int i = 0; i < 20; i++)
            {
                yield return null;
            }

            Assert.IsTrue(audio.Rig.IsLooping(AudioEvents.AmbCrowdMurmur), "the crowd's bed plays beside the night's");
            Assert.LessOrEqual(audio.MurmurDb, 0f);

            // On the busy lane the murmur comes up; it never rises over its mastered level.
            GameBootstrap.Instance.Pip.Teleport(new Vector3(30f, 0.1f, 0f));
            float until = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < until)
            {
                SkipDialogue();
                yield return null;
            }

            Debug.Log($"[LanternWalkPlayTests] murmur {audio.MurmurDb:F1} dB, presence {audio.CrowdInputs.Presence:F2}, " +
                      $"clue {audio.CrowdInputs.ClueSounding}, mystery {audio.CrowdInputs.MysteryOnScreen}");
            Assert.Greater(audio.CrowdInputs.Presence, 0f, "people are near Pip on the lane");
            Assert.LessOrEqual(audio.Rig.EventTrimDb(AudioEvents.AmbCrowdMurmur), 0f);

            // A cheer plays in the open street, and is dropped while the notebook (the mystery) has the screen.
            int played = audio.CheersPlayed, dropped = audio.CheersDropped;
            AudioCues.KidCheer(31f, 1f, 0f);
            Assert.AreEqual(played + (audio.CrowdInputs.ClueSounding ? 0 : 1), audio.CheersPlayed);
            Director.OpenNotebook();
            yield return null;
            yield return null;
            AudioCues.KidCheer(31f, 1f, 0f);
            Assert.Greater(audio.CheersDropped, dropped, "no cheer while the notebook is open");
            Assert.IsTrue(audio.CrowdInputs.MysteryOnScreen);
        }
    }
}
