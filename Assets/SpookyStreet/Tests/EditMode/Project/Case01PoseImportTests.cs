using System.Collections.Generic;
using NUnit.Framework;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.World;
using SpookyStreet.EditorTools;
using SpookyStreet.Player;
using UnityEditor;
using UnityEngine;

namespace SpookyStreet.Tests.Project
{
    /// <summary>
    /// The case 01 poses as Unity imports them (docs/case01-lantern-poses.md): every clip of
    /// <see cref="Case01PoseArt"/> is in its character's FBX with the contract's length and loop flag, the shipped clips
    /// are still there, each clip starts and ends on its rest frame, and the hands and feet are where the contract's
    /// staging points say at its markers. Missing files skip.
    /// </summary>
    public class Case01PoseImportTests
    {
        private const float PoseMetres = 0.004f;
        private const float PoseDegrees = 1.0f;

        private static readonly string[] Models = { Case01PoseArt.PipModel, Case01PoseArt.JuneModel, Case01PoseArt.KitModel };

        private static string FbxPath(string model) => ModelImportRules.ModelsRoot + "Characters/" + model + "/" + model + ".fbx";

        private static string ResourcePath(string model) =>
            model == Case01PoseArt.PipModel ? PipAvatar.ModelPath : "Models/Characters/" + model + "/" + model;

        private static AnimationClip Clip(string model, string name)
        {
            foreach (var c in Resources.LoadAll<AnimationClip>(ResourcePath(model)))
            {
                if (PipClips.CleanClipName(c.name) == name)
                {
                    return c;
                }
            }

            return null;
        }

        private sealed class Figure : System.IDisposable
        {
            public readonly GameObject Root;
            public readonly Dictionary<string, Transform> Bones = new Dictionary<string, Transform>();
            private readonly string _model;

            public Figure(string model)
            {
                _model = model;
                var prefab = Resources.Load<GameObject>(ResourcePath(model));
                if (prefab == null)
                {
                    Assert.Ignore(model + ".fbx is not committed.");
                }

                Root = Object.Instantiate(prefab);
                Root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (var t in Root.GetComponentsInChildren<Transform>(true))
                {
                    Bones[t.name] = t;
                }
            }

            public void Sample(string clipName, float u)
            {
                var clip = Clip(_model, clipName);
                Assert.IsNotNull(clip, $"{_model} has no {clipName} clip");
                clip.SampleAnimation(Root, Mathf.Clamp01(u) * clip.length);
            }

            public Dictionary<string, (Vector3 pos, Quaternion rot)> Snapshot()
            {
                var s = new Dictionary<string, (Vector3, Quaternion)>();
                foreach (var kv in Bones)
                {
                    s[kv.Key] = (kv.Value.localPosition, kv.Value.localRotation);
                }

                return s;
            }

            /// <summary>The character's forward on the ground at Idle frame 0: from the ankles to the balls of both feet
            /// (both, so a turned-out foot does not tilt it).</summary>
            public Vector3 Forward()
            {
                Sample(CharacterClips.Idle, 0f);
                Vector3 f = Bones["Toe_L"].position - Bones["Foot_L"].position + Bones["Toe_R"].position -
                            Bones["Foot_R"].position;
                f.y = 0f;
                return f.normalized;
            }

            public void Dispose() => Object.DestroyImmediate(Root);
        }

        /// <summary>A point in the character's frame (ahead, to its left, up) from its root on the ground.</summary>
        private static Vector3 Local(Vector3 world, Vector3 forward) =>
            new Vector3(Vector3.Dot(world, forward), Vector3.Dot(world, -Vector3.Cross(Vector3.up, forward)), world.y);

        private static void AssertSamePose(Dictionary<string, (Vector3 pos, Quaternion rot)> want,
            Dictionary<string, (Vector3 pos, Quaternion rot)> got, string what)
        {
            foreach (var kv in want)
            {
                var g = got[kv.Key];
                Assert.Less(Vector3.Distance(kv.Value.pos, g.pos), PoseMetres, $"{what}: {kv.Key} position");
                Assert.Less(Quaternion.Angle(kv.Value.rot, g.rot), PoseDegrees, $"{what}: {kv.Key} rotation");
            }
        }

        private static void AssertPoint(Vector3 want, Vector3 got, float tolerance, string what)
        {
            Assert.AreEqual(want.x, got.x, tolerance, what + " ahead");
            Assert.AreEqual(want.y, got.y, tolerance, what + " to the left");
            Assert.AreEqual(want.z, got.z, tolerance, what + " height");
        }

        [Test]
        public void EveryModelHasItsCase01ClipsAndKeepsTheShippedOnes([ValueSource(nameof(Models))] string model)
        {
            var importer = AssetImporter.GetAtPath(FbxPath(model)) as ModelImporter;
            if (importer == null)
            {
                Assert.Ignore(model + ".fbx is not committed.");
            }

            var takes = new Dictionary<string, ModelImporterClipAnimation>();
            foreach (var c in importer.clipAnimations)
            {
                takes[c.name] = c;
            }

            Assert.Greater(Case01PoseArt.Of(model).Count, 0);
            foreach (var pose in Case01PoseArt.Of(model))
            {
                Assert.IsTrue(takes.TryGetValue(pose.Name, out var c), $"{model}.fbx has no {pose.Name} take");
                Assert.AreEqual(pose.Loops, c.loopTime, pose.Name + " loop flag");
                Assert.AreEqual(pose.Frames, c.lastFrame - c.firstFrame, 0.01f, pose.Name + " frames");
                var clip = Clip(model, pose.Name);
                Assert.IsNotNull(clip, pose.Name + " not loadable from Resources");
                Assert.AreEqual(pose.Seconds, clip.length, 0.5f / Case01PoseArt.Fps, pose.Name + " seconds");
            }

            // the shipped clips are kept: Pip's whole moveset, and every clip the cast already played
            var shipped = new List<string>();
            if (model == Case01PoseArt.PipModel)
            {
                shipped.AddRange(PipClips.All);
            }
            else if (model == Case01PoseArt.JuneModel)
            {
                shipped.AddRange(new[]
                {
                    CharacterClips.Idle, CharacterClips.Talk, CharacterClips.Walk, CharacterClips.KneeTap, CharacterClips.Point,
                    CharacterClips.Wave, CharacterClips.Listen,
                });
            }
            else
            {
                shipped.AddRange(new[]
                {
                    CharacterClips.Idle, CharacterClips.Talk, CharacterClips.OpenBooth, CharacterClips.Wave, CharacterClips.Ponder,
                });
            }

            foreach (var name in shipped)
            {
                Assert.IsTrue(takes.ContainsKey(name), $"{model}.fbx lost {name}");
            }
        }

        [Test]
        public void TheClipsStartAndEndOnTheirRestFrame([ValueSource(nameof(Models))] string model)
        {
            using (var fig = new Figure(model))
            {
                foreach (var pose in Case01PoseArt.Of(model))
                {
                    fig.Sample(pose.Rest, 0f);
                    var rest = fig.Snapshot();
                    fig.Sample(pose.Name, 0f);
                    AssertSamePose(rest, fig.Snapshot(), $"{model} {pose.Name} first frame");
                    fig.Sample(pose.Rest, 0f);
                    fig.Sample(pose.Name, 1f);
                    AssertSamePose(rest, fig.Snapshot(), $"{model} {pose.Name} last frame");
                }
            }
        }

        [Test]
        public void PipsBootIsPlantedWhereTheContractSays()
        {
            using (var fig = new Figure(Case01PoseArt.PipModel))
            {
                Vector3 ahead = fig.Forward();
                float restHeight = fig.Bones["Foot_L"].position.y;
                var want = new Vector3(Case01PoseArt.MeasureAnkleForward, Case01PoseArt.MeasureAnkleLeft, restHeight);
                Vector3 first = Vector3.zero;
                for (int i = 0; i <= 4; i++)
                {
                    float u = Mathf.Lerp(Case01PoseArt.MeasurePlanted, Case01PoseArt.MeasureLifted, i / 4f);
                    fig.Sample(PipClips.Measure, u);
                    Vector3 p = Local(fig.Bones["Foot_L"].position, ahead);
                    AssertPoint(want, p, 0.02f, $"Measure at {u:F2}: her left ankle");
                    if (i == 0)
                    {
                        first = p;
                    }

                    // planted: the boot does not slide while it is down
                    Assert.Less(Vector3.Distance(first, p), 0.01f, $"Measure at {u:F2}: the planted boot slides");
                }
            }
        }

        [Test]
        public void PipsPailStandsOnTheTableWhileSheFolds()
        {
            using (var fig = new Figure(Case01PoseArt.PipModel))
            {
                Vector3 ahead = fig.Forward();
                var want = new Vector3(Case01PoseArt.FoldPailGripForward, Case01PoseArt.FoldPailGripLeft,
                    Case01PoseArt.FoldPailGripHeight);
                for (int i = 0; i <= 4; i++)
                {
                    float u = Mathf.Lerp(Case01PoseArt.FoldPailOn, Case01PoseArt.FoldPailOff, i / 4f);
                    fig.Sample(PipClips.FoldLantern, u);
                    AssertPoint(want, Local(fig.Bones["Pail"].position, ahead), 0.015f, $"FoldLantern at {u:F2}: the pail grip");
                }
            }
        }

        [Test]
        public void JunesLanternRingMeetsTheHookAtTheRelease()
        {
            using (var fig = new Figure(Case01PoseArt.JuneModel))
            {
                Vector3 ahead = fig.Forward();
                fig.Sample(CharacterClips.HangLantern, Case01PoseArt.HangRelease);
                Vector3 ring = Local(fig.Bones["Fingers_R"].position, ahead) - new Vector3(0f, 0f, Case01PoseArt.HangRingDrop);
                var hook = new Vector3(Case01PoseArt.HangHookForward, Case01PoseArt.HangHookLeft, Case01PoseArt.HangHookHeight);
                AssertPoint(hook, ring, 0.02f, "HangLantern release: the ring");
            }
        }

        [Test]
        public void KitsHandIsAtTheBadgeSpotAtThePressAndNeverInsidePip()
        {
            using (var fig = new Figure(Case01PoseArt.KitModel))
            {
                Vector3 ahead = fig.Forward();
                // the badge spot on Pip's cape, in Kit's frame
                var badge = new Vector3(Case01PoseArt.KitBehindPip - Case01Art.BadgeBehind, Case01PoseArt.KitRightOfPip,
                    Case01Art.BadgeHeight);
                fig.Sample(CharacterClips.PinBadge, Case01PoseArt.PinAt);
                Vector3 knuckles = Local(fig.Bones["Fingers_L"].position, ahead);
                // the badge is held at her fingertips, a hand's width beyond the knuckles
                Assert.Less(Vector3.Distance(badge, knuckles), 0.09f, $"PinBadge press: knuckles {knuckles} far from the badge");
                for (int f = 0; f <= Case01PoseArt.PinBadgeFrames; f += 3)
                {
                    fig.Sample(CharacterClips.PinBadge, f / (float)Case01PoseArt.PinBadgeFrames);
                    foreach (string bone in new[] { "Fingers_L", "Fingers_R", "Hand_L", "Hand_R" })
                    {
                        // her hands stay on her side of the cape's back
                        Vector3 p = Local(fig.Bones[bone].position, ahead);
                        Assert.Less(p.x, badge.x, $"PinBadge frame {f}: {bone} reaches into Pip");
                    }
                }
            }
        }
    }
}
