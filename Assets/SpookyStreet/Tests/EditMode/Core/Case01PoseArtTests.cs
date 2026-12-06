using System.Collections.Generic;
using NUnit.Framework;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.World;

namespace SpookyStreet.Tests.Core
{
    /// <summary>The case 01 poses contract (<see cref="Case01PoseArt"/>) agrees with the clip lists the game loads by,
    /// and its markers and staging points are consistent.</summary>
    public class Case01PoseArtTests
    {
        [Test]
        public void EveryPoseIsKnownToTheClipListsTheGameLoadsBy()
        {
            var names = new HashSet<string>();
            foreach (var pose in Case01PoseArt.All)
            {
                Assert.IsTrue(names.Add(pose.Model + "." + pose.Name), "twice: " + pose.Name);
                Assert.Greater(pose.Frames, 0, pose.Name);
                Assert.AreEqual(pose.Frames / 30f, pose.Seconds, 1e-5f, pose.Name);
                if (pose.Model == Case01PoseArt.PipModel)
                {
                    // PipAnimator builds a mixer input only for the names in PipClips.All
                    Assert.IsTrue(PipClips.IsKnown(pose.Name), pose.Name + " is in PipClips.All");
                    Assert.AreEqual(PipClips.Idle, pose.Rest, pose.Name);
                }
                else
                {
                    CollectionAssert.Contains(CharacterClips.Case01, pose.Name);
                    // staged in place: never turned toward a cue point
                    Assert.IsFalse(CharacterClips.TurnsToAim(pose.Name), pose.Name);
                }

                // the import's loop flag and NpcAvatar's both come from CharacterClips.IsLooping
                Assert.AreEqual(pose.Loops, CharacterClips.IsLooping(pose.Name), pose.Name + " loops");
                Assert.AreEqual(pose.Loops, pose.Rest == pose.Name, pose.Name + ": a loop rests on itself");
            }

            Assert.AreEqual(7, Case01PoseArt.All.Count);
            Assert.AreEqual(2, Case01PoseArt.Of(Case01PoseArt.PipModel).Count);
            Assert.AreEqual(4, Case01PoseArt.Of(Case01PoseArt.JuneModel).Count);
            Assert.AreEqual(1, Case01PoseArt.Of(Case01PoseArt.KitModel).Count);
            Assert.AreEqual(CharacterClips.Case01.Length, Case01PoseArt.Of("June").Count + Case01PoseArt.Of("Kit").Count);
        }

        [Test]
        public void TheShippedClipsKeepTheirPlaceAndClass()
        {
            // the new Pip clips come after the shipped ones (the mixer inputs follow PipClips.All)
            Assert.AreEqual(PipClips.HandTreat, PipClips.All[17]);
            Assert.IsFalse(PipClips.IsLooping(PipClips.Measure));
            Assert.IsFalse(PipClips.IsLooping(PipClips.FoldLantern));
            // the testimony gestures still aim nowhere, a plain wave still turns
            Assert.IsFalse(CharacterClips.TurnsToAim(CharacterClips.Listen));
            Assert.IsTrue(CharacterClips.TurnsToAim(CharacterClips.Wave));
            Assert.IsTrue(CharacterClips.IsLooping(CharacterClips.KneeTap));
            Assert.IsTrue(CharacterClips.IsLooping("June_Rig|StarPaper"));
            Assert.IsFalse(CharacterClips.IsLooping(CharacterClips.StarPaperLookUp));
        }

        [Test]
        public void MarkersAreInsideTheirClipsAndInOrder()
        {
            AssertOrdered(Case01PoseArt.MeasurePlanted, Case01PoseArt.MeasureLifted);
            AssertOrdered(Case01PoseArt.FoldPailOn, Case01PoseArt.FoldShow, Case01PoseArt.FoldSetDown, Case01PoseArt.FoldPailOff);
            AssertOrdered(Case01PoseArt.StarPaperLiftFrom, Case01PoseArt.StarPaperLiftTo);
            AssertOrdered(Case01PoseArt.HangShow, Case01PoseArt.HangRelease);
            AssertOrdered(Case01PoseArt.PinKneeling, Case01PoseArt.PinShow, Case01PoseArt.PinAt, Case01PoseArt.PinPat1,
                Case01PoseArt.PinPat2, Case01PoseArt.PinRising);
        }

        private static void AssertOrdered(params float[] times)
        {
            float last = 0f;
            foreach (float t in times)
            {
                Assert.Greater(t, last);
                Assert.Less(t, 1f);
                last = t;
            }
        }

        [Test]
        public void StagingPointsAgreeWithTheArtKit()
        {
            // the pail stands on the lantern table: its grip is the pail's height (0.207 m) above the top
            Assert.AreEqual(Case01PoseArt.FoldTableTop + 0.207f, Case01PoseArt.FoldPailGripHeight, 0.01f);
            Assert.Greater(Case01PoseArt.FoldPailGripForward, Case01PoseArt.FoldTableEdgeForward + 0.05f, "pail on the top");
            Assert.Greater(Case01PoseArt.FoldPaperForward, Case01PoseArt.FoldTableEdgeForward + 0.05f, "paper on the top");
            Assert.AreEqual(LanternArt.TableTopHeight, Case01PoseArt.FoldTableTop, 1e-5f);
            Assert.AreEqual(Case01PoseArt.FoldTableEdgeForward + LanternArt.TableDepth / 2f, Case01PoseArt.FoldTableForward, 0.02f);
            // the boot is set down ahead of her and to her left, the prints beside it on the same side
            Assert.Greater(Case01PoseArt.MeasureAnkleForward, 0.1f);
            Assert.Greater(Case01PoseArt.MeasurePrintsLeft, Case01PoseArt.MeasureAnkleLeft);
            // the hook is ahead of June, to her right and above her head's middle (on her toes)
            Assert.Greater(Case01PoseArt.HangHookHeight, 1.2f);
            Assert.Less(Case01PoseArt.HangHookLeft, 0f);
            // the badge spot is between Kit and Pip, on the back of Pip's cape
            Assert.Greater(Case01PoseArt.KitBehindPip, Case01Art.BadgeBehind);
            Assert.AreEqual(0.80f, Case01Art.BadgeHeight, 1e-5f);
        }
    }
}
