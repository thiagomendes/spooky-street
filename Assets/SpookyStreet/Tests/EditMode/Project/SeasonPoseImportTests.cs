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
    /// Pip's LookCloser as Unity imports it (docs/progression-art.md, <see cref="SeasonArt"/>): the take is in Pip.fbx
    /// with the contract's length, plays once, starts and ends on Idle frame 0, and while she peers the magnifier's glass
    /// (riding <see cref="SeasonArt.MagnifierSocket"/> as <c>PipCostume.AttachPiece</c> attaches a piece) is where the
    /// contract says. Missing files skip.
    /// </summary>
    public class SeasonPoseImportTests
    {
        private const float PoseMetres = 0.004f;
        private const float PoseDegrees = 1.0f;

        private static string FbxPath => ModelImportRules.ModelsRoot + "Characters/Pip/Pip.fbx";

        private static AnimationClip Clip(string name)
        {
            foreach (var c in Resources.LoadAll<AnimationClip>(PipAvatar.ModelPath))
            {
                if (PipClips.CleanClipName(c.name) == name)
                {
                    return c;
                }
            }

            return null;
        }

        private static GameObject Instance()
        {
            var prefab = Resources.Load<GameObject>(PipAvatar.ModelPath);
            if (prefab == null)
            {
                Assert.Ignore("Pip.fbx is not committed.");
            }

            var root = Object.Instantiate(prefab);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return root;
        }

        private static Dictionary<string, Transform> Bones(GameObject root)
        {
            var map = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                map[t.name] = t;
            }

            return map;
        }

        private static void Sample(GameObject root, string name, float u)
        {
            var clip = Clip(name);
            Assert.IsNotNull(clip, "Pip has no " + name + " clip");
            clip.SampleAnimation(root, Mathf.Clamp01(u) * clip.length);
        }

        private static Dictionary<string, (Vector3 pos, Quaternion rot)> Snapshot(GameObject root)
        {
            var s = new Dictionary<string, (Vector3, Quaternion)>();
            foreach (var kv in Bones(root))
            {
                s[kv.Key] = (kv.Value.localPosition, kv.Value.localRotation);
            }

            return s;
        }

        [Test]
        public void LookCloserIsInPipsFbxAndPlaysOnce()
        {
            var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null)
            {
                Assert.Ignore("Pip.fbx is not committed.");
            }

            var takes = new Dictionary<string, ModelImporterClipAnimation>();
            foreach (var c in importer.clipAnimations)
            {
                takes[c.name] = c;
            }

            Assert.IsTrue(takes.TryGetValue(PipClips.LookCloser, out var take), "Pip.fbx has no LookCloser take");
            Assert.IsFalse(take.loopTime, "LookCloser plays once");
            Assert.AreEqual(SeasonArt.LookCloserFrames, take.lastFrame - take.firstFrame, 0.01f, "LookCloser frames");
            var clip = Clip(PipClips.LookCloser);
            Assert.IsNotNull(clip, "LookCloser not loadable from Resources");
            Assert.AreEqual(SeasonArt.LookCloserSeconds, clip.length, 0.5f / SeasonArt.LookCloserFps);
            foreach (var name in PipClips.All)
            {
                Assert.IsTrue(takes.ContainsKey(name), "Pip.fbx lost " + name);
            }
        }

        [Test]
        public void LookCloserStartsAndEndsOnIdle()
        {
            var root = Instance();
            try
            {
                Sample(root, PipClips.Idle, 0f);
                var rest = Snapshot(root);
                foreach (float u in new[] { 0f, 1f })
                {
                    Sample(root, PipClips.Idle, 0f);
                    Sample(root, PipClips.LookCloser, u);
                    foreach (var kv in Snapshot(root))
                    {
                        var want = rest[kv.Key];
                        Assert.Less(Vector3.Distance(want.pos, kv.Value.pos), PoseMetres, $"LookCloser at {u}: {kv.Key} position");
                        Assert.Less(Quaternion.Angle(want.rot, kv.Value.rot), PoseDegrees, $"LookCloser at {u}: {kv.Key} rotation");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void TheGlassIsOverTheGroundAheadWhileSheLooks()
        {
            var prefab = Resources.Load<GameObject>(PipAvatar.ModelPath);
            if (prefab == null)
            {
                Assert.Ignore("Pip.fbx is not committed.");
            }

            Vector3 lensModel = SeasonArtImportTests.LensOnBindPose(prefab);
            Vector3 left = SeasonArtImportTests.BindPosition(prefab, "Hand_L") - SeasonArtImportTests.BindPosition(prefab, "Hand_R");
            left.y = 0f;
            left.Normalize();
            Vector3 forward = Vector3.Cross(Vector3.up, left);
            var root = Instance();
            try
            {
                SkinnedMeshRenderer skin = null;
                int index = -1;
                foreach (var s in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    for (int i = 0; i < s.bones.Length && index < 0; i++)
                    {
                        if (s.bones[i] != null && s.bones[i].name == SeasonArt.MagnifierSocket)
                        {
                            skin = s;
                            index = i;
                        }
                    }

                    if (index >= 0)
                    {
                        break;
                    }
                }

                Assert.IsNotNull(skin, "a skinned mesh uses " + SeasonArt.MagnifierSocket);
                // her forward on Idle frame 0 (ankles to the balls of both feet) is the bind pose's
                var bones = Bones(root);
                Sample(root, PipClips.Idle, 0f);
                Vector3 feet = bones["Toe_L"].position - bones["Foot_L"].position + bones["Toe_R"].position - bones["Foot_R"].position;
                feet.y = 0f;
                Assert.Greater(Vector3.Dot(feet.normalized, forward), 0.97f, "Idle faces where the bind pose faces");
                // as PipCostume.AttachPiece: the piece rides the bone with bindpose x skin.worldToLocal x its model placement
                Matrix4x4 attach = skin.sharedMesh.bindposes[index] * skin.transform.worldToLocalMatrix;
                Transform hand = skin.bones[index];
                var want = new Vector3(SeasonArt.LookCloserLensForward, SeasonArt.LookCloserLensLeft, SeasonArt.LookCloserLensHeight);
                for (int i = 0; i <= 4; i++)
                {
                    float u = Mathf.Lerp(SeasonArt.LookCloserPeerFrom, SeasonArt.LookCloserPeerTo, i / 4f);
                    Sample(root, PipClips.LookCloser, u);
                    Vector3 lens = (hand.localToWorldMatrix * attach).MultiplyPoint3x4(lensModel);
                    var got = new Vector3(Vector3.Dot(lens, forward), Vector3.Dot(lens, left), lens.y);
                    Debug.Log($"[SeasonPoseImportTests] LookCloser at {u:F2}: the lens centre (ahead, left, up) {got:F3}");
                    Assert.AreEqual(want.x, got.x, SeasonArt.LookCloserLensTolerance, $"at {u:F2}: the glass ahead of her");
                    Assert.AreEqual(want.y, got.y, SeasonArt.LookCloserLensTolerance, $"at {u:F2}: the glass to her left");
                    Assert.AreEqual(want.z, got.z, SeasonArt.LookCloserLensTolerance, $"at {u:F2}: the glass's height");
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
