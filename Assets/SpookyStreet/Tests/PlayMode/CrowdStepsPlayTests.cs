using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.LivingStreet;
using SpookyStreet.Localization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SpookyStreet.Tests.PlayMode
{
    /// <summary>
    /// Owner, from the phone (2026-11-29): "when Pip walks toward the walkers they seem to slide without moving their legs;
    /// only when she stops do they move their legs to walk". The owner's case in the running game, measured on the bodies
    /// themselves (not on the Core's poses, which cannot see a body the view does not animate): Pip walks into a family on
    /// the lane, then stands still beside it. Every walker drawn within the standee distance whose root moves must move its
    /// feet: the feet's travel in the walker's own frame (the legs stepping) against the root's travel over the ground.
    /// Run under the High budget and under the Low one (the tablet's tier: 4 animated walkers in view), with the whole
    /// v2 crowd and the Lantern Walk's walkers.
    /// </summary>
    public class CrowdStepsPlayTests : InputTestFixture
    {
        /// <summary>A window of the measure (seconds): about half a stride.</summary>
        private const float Window = 0.3f;

        /// <summary>A root travelling less than this in a window (0.3 m/s) is a walker standing or shuffling.</summary>
        private const float MovingMetres = 0.09f;

        /// <summary>Feet travelling less than this share of the root's travel (in the walker's frame) are not stepping.</summary>
        private const float SteppingShare = 0.25f;

        /// <summary>Windows measured per detail tier (the log shows which tiers the run covered).</summary>
        private static readonly Dictionary<WalkerDetail, int> ByDetail = new Dictionary<WalkerDetail, int>();

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            Localizer.ResetForTests();
            CaseDirector.UseTemporarySaveDirectory();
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
        }

        private static IEnumerator Until(System.Func<bool> done, float seconds, bool[] result)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < until)
            {
                if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Skip();
                }

                yield return null;
            }

            result[0] = done();
        }

        /// <summary>One walker's body being watched: its feet in its own frame, and what it travelled in this window.</summary>
        private sealed class Watch
        {
            public string Name;
            public CrowdBody Body;
            public System.Func<WalkerPose> Pose;
            public Transform FootL, FootR;
            public Vector3 LastRoot, LastL, LastR;
            public float Root, Feet, Time;
            public bool Seen, Measured;
            public int Windows, Slides;
            public string Worst;
        }

        private static List<Watch> Watchers(CrowdView crowd)
        {
            var list = new List<Watch>();
            for (int i = 0; i < crowd.Bodies.Count; i++)
            {
                int k = i;
                list.Add(new Watch { Name = "crowd " + i + " " + crowd.Bodies[i].KitId, Body = crowd.Bodies[i], Pose = () => crowd.Clock.Poses[k] });
            }

            for (int i = 0; i < crowd.WalkBodies.Count; i++)
            {
                int k = i;
                if (crowd.Walk != null && crowd.Walk.IsActive(k))
                {
                    list.Add(new Watch { Name = "walk " + i + " " + crowd.WalkBodies[i].KitId, Body = crowd.WalkBodies[i], Pose = () => crowd.Walk.Poses[k] });
                }
            }

            foreach (var w in list)
            {
                w.FootL = w.Body.Bone("Foot_L");
                w.FootR = w.Body.Bone("Foot_R");
            }

            return list.Where(w => w.FootL != null && w.FootR != null).ToList();
        }

        /// <summary>One frame of the measure for every watched walker: root travel over the ground, feet travel in its own frame.</summary>
        private static void Sample(List<Watch> watchers, Vector3 eye, string phase)
        {
            foreach (var w in watchers)
            {
                var root = w.Body.Root;
                if (root == null || w.FootL == null || w.FootR == null)
                {
                    continue; // its family changed out of view (new bodies)
                }

                Vector3 p = root.position;
                Vector3 l = root.InverseTransformPoint(w.FootL.position);
                Vector3 r = root.InverseTransformPoint(w.FootR.position);
                bool visible = w.Body.Drawn && Vector3.Distance(eye, p) <= CrowdBudget.StandeeDistance;
                if (w.Seen && visible)
                {
                    w.Root += Vector2.Distance(new Vector2(p.x, p.z), new Vector2(w.LastRoot.x, w.LastRoot.z));
                    w.Feet += Vector3.Distance(l, w.LastL) + Vector3.Distance(r, w.LastR);
                    w.Time += UnityEngine.Time.deltaTime;
                    w.Measured = true;
                }
                else if (!visible)
                {
                    w.Root = w.Feet = w.Time = 0f;
                    w.Measured = false;
                }

                w.Seen = visible;
                w.LastRoot = p;
                w.LastL = l;
                w.LastR = r;
                if (w.Measured && w.Time >= Window)
                {
                    w.Windows++;
                    ByDetail[w.Body.Detail] = (ByDetail.TryGetValue(w.Body.Detail, out int seen) ? seen : 0) + 1;
                    if (w.Root >= MovingMetres && w.Feet < SteppingShare * w.Root)
                    {
                        w.Slides++;
                        var pose = w.Pose();
                        w.Worst = $"{phase}: root {w.Root / w.Time:F2} m/s, feet {w.Feet / w.Time:F2} m/s, detail {w.Body.Detail}, " +
                                  $"clip {pose.Clip}, pose speed {pose.Speed:F2}, gesture {pose.Gesture}, {Vector3.Distance(eye, p):F1} m from the camera";
                    }

                    w.Root = w.Feet = w.Time = 0f;
                }
            }
        }

        private static IEnumerator PipWalksIntoAFamilyThenStands(CrowdTier tier)
        {
            yield return StartGame();
            var crowd = Stage.Crowd;
            crowd.Budget = CrowdBudget.For(tier);
            ByDetail.Clear();
            var controller = GameBootstrap.Instance.Pip.GetComponent<CharacterController>();
            var watchers = Watchers(crowd);
            if (watchers.Count == 0)
            {
                Assert.Ignore("the crowd kit's models are not committed in this checkout (placeholder bodies have no feet)");
            }

            // A family walking the lane's open middle, out of the heart.
            var ok = new bool[1];
            int group = -1;
            Time.timeScale = 4f;
            yield return Until(() =>
            {
                for (int g = 0; g < crowd.Clock.GroupCount; g++)
                {
                    var p = crowd.Bodies[crowd.Clock.FirstWalker(g)].Root.position;
                    if (crowd.Clock.RouteOf(g).Size == 3 && !crowd.Clock.IsStopped(g) && p.x > 27f && p.x < 38f)
                    {
                        group = g;
                        return true;
                    }
                }

                return false;
            }, 90f, ok);
            Time.timeScale = 1f;
            Assert.IsTrue(ok[0], "a family walks the lane");

            // Pip comes from 6 m in front of it and walks into it at a child's walking pace, as on the phone.
            var lead = crowd.Bodies[crowd.Clock.FirstWalker(group)].Root;
            Vector3 dir = lead.forward;
            dir.y = 0f;
            dir.Normalize();
            Vector3 from = lead.position + dir * 6f;
            Vector3 to = lead.position - dir * 3f;
            GameBootstrap.Instance.Pip.Teleport(new Vector3(from.x, 0.1f, from.z));
            yield return null;
            var eye = Stage.Crowd.View != null ? Stage.Crowd.View.transform : null;
            watchers = Watchers(crowd); // a finished lap may have brought a group's next family (new bodies)

            float t = 0f;
            while (t < 5f)
            {
                var p = controller.transform.position;
                Vector3 go = to - p;
                go.y = 0f;
                if (go.magnitude < 0.3f)
                {
                    break;
                }

                Physics.SyncTransforms();
                controller.Move(go.normalized * 2.2f * Time.deltaTime + Vector3.down * 0.02f);
                t += Time.deltaTime;
                yield return null;
                Sample(watchers, eye != null ? eye.position : p, "Pip walking");
            }

            // Then she stands still beside the family for as long again (the owner's "only when she stops").
            t = 0f;
            while (t < 5f)
            {
                t += Time.deltaTime;
                yield return null;
                Sample(watchers, eye != null ? eye.position : controller.transform.position, "Pip standing");
            }

            int windows = watchers.Sum(w => w.Windows);
            var sliding = watchers.Where(w => w.Slides > 0).ToList();
            foreach (var w in watchers.Where(w => w.Windows > 0))
            {
                Debug.Log($"[CrowdStepsPlayTests] {tier}: {w.Name}: {w.Windows} windows, {w.Slides} sliding" + (w.Worst != null ? " (" + w.Worst + ")" : ""));
            }

            Debug.Log($"[CrowdStepsPlayTests] {tier}: {windows} windows of {Window} s measured on {watchers.Count(w => w.Windows > 0)} walkers, " +
                      $"{sliding.Sum(w => w.Slides)} sliding; by detail: " + string.Join(", ", ByDetail.Select(kv => kv.Key + " " + kv.Value)));
            Assert.Greater(windows, 20, "walkers were measured");
            Assert.IsEmpty(sliding.Select(w => w.Name + ": " + w.Worst).ToList(), "a walker's root moves while its feet do not step");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WalkersStepWheneverTheyMoveWhilePipWalksIntoThemAndStands() =>
            PipWalksIntoAFamilyThenStands(CrowdTier.High);

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WalkersStepWheneverTheyMoveUnderTheTabletsLowBudget() =>
            PipWalksIntoAFamilyThenStands(CrowdTier.Low);

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator WalkersStepWheneverTheyMoveUnderTheMediumBudget() =>
            PipWalksIntoAFamilyThenStands(CrowdTier.Medium);
    }
}
