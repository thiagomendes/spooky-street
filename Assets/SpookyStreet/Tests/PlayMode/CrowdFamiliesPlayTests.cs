using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.Core.Crowd;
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
    /// Crowd kit v2's families in the running game (<see cref="CrowdCasting"/>, docs/living-street-crowd-art.md "Kit v2"):
    /// the street starts with each route's own family (the Penns on the first door round), a group's bodies change to its
    /// next family when it finishes a lap and is out of view, the walkers' places and count never change, and no walker is
    /// ever on the street twice.
    /// </summary>
    public class CrowdFamiliesPlayTests : InputTestFixture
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
            Time.timeScale = 1f;
            base.TearDown();
        }

        private static CaseDirector Director => GameBootstrap.Instance.Director;

        private static CrowdView Crowd => Director.Living.Crowd;

        private static IEnumerator StartGame()
        {
            yield return SceneManager.LoadSceneAsync("LanternLane", LoadSceneMode.Single);
            yield return null;
            GameBootstrap.Instance.Ui.NewGameButton.onClick.Invoke();
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }

            Assert.IsNotNull(Director.Living, "the living street is built with the case");
        }

        private static bool KitCommitted() =>
            Resources.Load<GameObject>(CrowdKit.Folder + "/" + CrowdKit.OlderModel) != null &&
            Resources.Load<GameObject>(CrowdKit.Folder + "/" + CrowdKit.ChildV2Model) != null &&
            Resources.Load<GameObject>(CrowdKit.Folder + "/" + CrowdKit.AdultV2Model) != null &&
            Resources.Load<GameObject>(CrowdKit.Folder + "/" + CrowdKit.ChildModel) != null;

        private static List<string> Shown(int group)
        {
            var crowd = Crowd;
            int first = crowd.Clock.FirstWalker(group);
            return Enumerable.Range(first, CrowdRoutes.Street[group].Size).Select(i => crowd.Bodies[i].KitId).ToList();
        }

        private static void AssertNoWalkerTwice()
        {
            var ids = Crowd.Bodies.Select(b => b.KitId).Where(id => id != null).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count(), "a walker is on the street twice: " + string.Join(", ", ids));
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator TheStreetStartsWithEachRoutesOwnFamilyAndAFamilyCanBeShown()
        {
            yield return StartGame();
            if (!KitCommitted())
            {
                Assert.Ignore("The crowd kit's models are not committed.");
            }

            var crowd = Crowd;
            Assert.AreEqual(CrowdRoutes.StreetWalkerCount, crowd.Bodies.Count);
            Assert.AreEqual(CrowdRoutes.Street.Count, crowd.GroupCount);
            for (int g = 0; g < crowd.GroupCount; g++)
            {
                Assert.AreEqual(0, crowd.ShownFamily(g));
                CollectionAssert.AreEqual(CrowdCasting.FamiliesOf(CrowdRoutes.Street[g])[0], Shown(g), CrowdRoutes.Street[g].Id);
            }

            CollectionAssert.AreEqual(new[] { "PennTwinSkeleton", "PennTwinGhost", "PennMum" }, Shown(0), "the Penns go first");
            int count = crowd.Bodies.Count;
            var before = crowd.Bodies[crowd.Clock.FirstWalker(1)].Root;
            int changed = -1;
            crowd.FamilyChanged += (g, f) => changed = g;
            crowd.ShowFamily(1, 2);
            Assert.AreEqual(1, changed);
            CollectionAssert.AreEqual(CrowdCasting.FamiliesOf(CrowdRoutes.Street[1])[2], Shown(1), "the cat family");
            Assert.AreEqual(count, crowd.Bodies.Count, "the same walkers, in the same places");
            Assert.IsTrue(crowd.Bodies.All(b => b.IsKit), "every walker is a kit body");
            yield return null;
            Assert.IsTrue(before == null, "the old bodies are gone");
            AssertNoWalkerTwice();
            // the shown family is held for the rest of the lap, then the street goes on drawing
            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }

            Assert.AreEqual(2, crowd.ShownFamily(1));
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator AFinishedLapBringsTheNextFamilyOutOfView()
        {
            yield return StartGame();
            if (!KitCommitted())
            {
                Assert.Ignore("The crowd kit's models are not committed.");
            }

            var crowd = Crowd;
            // (the view swaps only while every walker of the group is out of the camera's view and walking its loop)
            var changes = new List<(int group, int family, int expected)>();
            crowd.FamilyChanged += (g, f) =>
                changes.Add((g, f, CrowdCasting.FamilyIndex(CrowdRoutes.Street[g], crowd.Clock.Laps(g))));
            // The crowd's clock is run forward (game time sped up; nothing is skipped) until a group has walked a lap.
            Time.timeScale = 8f;
            float until = Time.realtimeSinceStartup + 150f;
            while (changes.Count == 0 && Time.realtimeSinceStartup < until)
            {
                if (Director.Dialogue.IsOpen)
                {
                    Director.Dialogue.Skip();
                }

                AssertNoWalkerTwice();
                yield return null;
            }

            Time.timeScale = 1f;
            Assert.IsNotEmpty(changes, "a group finished a lap and changed family");
            var (group, family, expected) = changes[0];
            var route = CrowdRoutes.Street[group];
            Assert.AreEqual(expected, family, "the family of the lap the group is on");
            Assert.AreNotEqual(0, family);
            CollectionAssert.AreEqual(CrowdCasting.FamiliesOf(route)[family], Shown(group));
            Assert.AreEqual(CrowdRoutes.StreetWalkerCount, crowd.Bodies.Count);
            AssertNoWalkerTwice();
        }
    }
}
