using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.Crowd;
using SpookyStreet.EditorTools;
using UnityEditor;
using UnityEngine;

namespace SpookyStreet.Tests.Project
{
    /// <summary>
    /// Crowd kit v2 as Unity imports it (docs/living-street-crowd-art.md "Kit v2"): the small child's v2 file, the older
    /// child's and the grown-up's v2 file, each a readable Generic rig on Pip's skeleton conventions with every clip of its
    /// body, every part and its LOD1 skinned to one skeleton with one bind pose per bone (so a walker merges into one mesh),
    /// each walker and resident inside the iPhone budget, and its own atlas (found by the model's name). The small child's
    /// and the grown-up's v2 skeletons are the shipped ones bone for bone, so their clips are the same. Missing files skip.
    /// </summary>
    public class CrowdKitV2ImportTests
    {
        private const string Folder = "Assets/SpookyStreet/Content/Resources/" + CrowdKit.Folder + "/";

        private static IEnumerable<string> Models()
        {
            yield return CrowdKit.ChildV2Model;
            yield return CrowdKit.OlderModel;
            yield return CrowdKit.AdultV2Model;
        }

        private static GameObject Load(string model)
        {
            var prefab = Resources.Load<GameObject>(CrowdKit.Folder + "/" + model);
            if (prefab == null)
            {
                Assert.Ignore(model + ".fbx is not committed.");
            }

            return prefab;
        }

        private static Dictionary<string, Transform> Bones(GameObject prefab)
        {
            var map = new Dictionary<string, Transform>();
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
            {
                map[t.name] = t;
            }

            return map;
        }

        private static Dictionary<string, SkinnedMeshRenderer> Skins(GameObject prefab)
        {
            var map = new Dictionary<string, SkinnedMeshRenderer>();
            foreach (var smr in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                map[smr.name] = smr;
            }

            return map;
        }

        private static long Triangles(Mesh mesh)
        {
            long total = 0;
            for (int i = 0; mesh != null && i < mesh.subMeshCount; i++)
            {
                total += mesh.GetIndexCount(i) / 3;
            }

            return total;
        }

        [Test]
        public void ModelImportsAsAReadableGenericRigWithEveryClipOfItsBody([ValueSource(nameof(Models))] string model)
        {
            string path = Folder + model + ".fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                Assert.Ignore(model + ".fbx is not committed.");
            }

            Assert.IsTrue(ModelImportRules.IsCrowdPath(path));
            Assert.AreEqual(ModelImporterAnimationType.Generic, importer.animationType);
            Assert.AreEqual(ModelImporterMaterialImportMode.None, importer.materialImportMode);
            Assert.IsTrue(importer.isReadable, "parts are merged on the CPU at spawn");
            var names = new Dictionary<string, ModelImporterClipAnimation>();
            foreach (var clip in importer.clipAnimations)
            {
                StringAssert.DoesNotContain("|", clip.name);
                Assert.AreEqual(CharacterClips.IsLooping(clip.name), clip.loopTime, clip.name + " loop flag");
                names[clip.name] = clip;
            }

            CollectionAssert.IsSubsetOf(CrowdKit.Clips, names.Keys);
            foreach (var t in CrowdClipTimings.For(model))
            {
                Assert.IsTrue(names.TryGetValue(t.Name, out var c), $"{model} has no {t.Name}");
                Assert.AreEqual(t.Frames, c.lastFrame - c.firstFrame, 0.01f, t.Name + " frames");
            }

            // the Walk cycle: the small child's 24 frames, the older child's 31, the grown-up's 41
            int walk = CrowdKit.IsGrownUpModel(model) ? 41 : CrowdKit.IsOlderChildModel(model) ? 31 : 24;
            Assert.AreEqual(walk, names["Walk"].lastFrame - names["Walk"].firstFrame, 0.01f, "Walk frames");
        }

        [Test]
        public void EveryPartIsSkinnedToOneSkeletonAtItsBodysHeight([ValueSource(nameof(Models))] string model)
        {
            var prefab = Load(model);
            var bones = Bones(prefab);
            foreach (var b in CrowdKit.CostumeBones)
            {
                Assert.IsTrue(bones.ContainsKey(b), model + " has no costume bone " + b);
            }

            float height = CrowdKit.Height(model);
            Assert.That(bones["Head"].position.y, Is.InRange(height * 0.7f, height * 0.92f), model + " head height");
            var skins = Skins(prefab);
            var bindposes = new Dictionary<string, Matrix4x4>();
            foreach (var part in CrowdKit.PartsOf(model))
            {
                foreach (var name in new[] { part.Name, part.Name + CrowdKit.Lod1Suffix })
                {
                    Assert.IsTrue(skins.TryGetValue(name, out var smr), $"{model} has no skinned mesh {name}");
                    Assert.Greater(smr.sharedMesh.vertexCount, 0, name);
                    Assert.AreEqual(1, smr.sharedMesh.subMeshCount, name + ": one material (the atlas)");
                    Assert.AreEqual(smr.bones.Length, smr.sharedMesh.bindposes.Length, name);
                    for (int i = 0; i < smr.bones.Length; i++)
                    {
                        Assert.IsNotNull(smr.bones[i], name + " bone " + i);
                        Assert.IsTrue(bones.ContainsKey(smr.bones[i].name), name + ": foreign bone " + smr.bones[i].name);
                        var bp = smr.sharedMesh.bindposes[i];
                        if (bindposes.TryGetValue(smr.bones[i].name, out var seen))
                        {
                            for (int k = 0; k < 16; k++)
                            {
                                Assert.AreEqual(seen[k], bp[k], 1e-4f, $"{name}: bind pose of {smr.bones[i].name}");
                            }
                        }
                        else
                        {
                            bindposes[smr.bones[i].name] = bp;
                        }
                    }
                }
            }
        }

        [TestCase(CrowdKit.ChildV2Model, CrowdKit.ChildModel)]
        [TestCase(CrowdKit.AdultV2Model, CrowdKit.AdultModel)]
        public void TheV2FileIsTheShippedBodyBoneForBone(string model, string shipped)
        {
            var a = Bones(Load(model));
            var b = Bones(Load(shipped));
            int compared = 0;
            foreach (var kv in b)
            {
                // the skinned parts differ by file; the tail bones follow the file's tail (Theo's long dragon tail in v2)
                bool tail = kv.Key.StartsWith("Tail_", System.StringComparison.Ordinal);
                if (kv.Value.GetComponent<SkinnedMeshRenderer>() != null || tail || !a.TryGetValue(kv.Key, out var t))
                {
                    continue;
                }

                Assert.Less(Vector3.Distance(kv.Value.position, t.position), 1e-3f, $"{model}: {kv.Key} where {shipped} has it");
                compared++;
            }

            // every bone but the two tail bones: Pip's 26 and the Pail and Blink costume bones
            Assert.AreEqual(28, compared, "the skeleton's bones were compared");
            foreach (string bone in new[] { "Hips", "Head", "Hand_R", "Pail", "Foot_L", "Tail_1", "Blink" })
            {
                Assert.IsTrue(a.ContainsKey(bone) && b.ContainsKey(bone), bone);
            }
        }

        [Test]
        public void EveryV2WalkerAndResidentFitsTheIphoneBudget()
        {
            var prefabs = Models().ToDictionary(m => m, m => Skins(Load(m)));
            foreach (var w in CrowdKit.WalkersV2.Concat(CrowdKit.Residents))
            {
                var skins = prefabs[w.Model];
                for (int lod = 0; lod < 2; lod++)
                {
                    long tris = 0;
                    foreach (var name in CrowdKit.MeshNames(w, lod))
                    {
                        Assert.IsTrue(skins.ContainsKey(name), $"{w.Id}: {name} missing");
                        tris += Triangles(skins[name].sharedMesh);
                    }

                    int max = lod == 0 ? CrowdKit.MaxLod0Triangles : CrowdKit.MaxLod1Triangles;
                    Assert.LessOrEqual(tris, max, $"{w.Id} LOD{lod} triangles");
                    Assert.Greater(tris, max / 4, $"{w.Id} LOD{lod} looks empty");
                }
            }
        }

        [Test]
        public void EachFileHasItsOwnAtlasWithItsRoles([ValueSource(nameof(Models))] string model)
        {
            var colour = AssetImporter.GetAtPath(Folder + model + "_BaseColor.png") as TextureImporter;
            if (colour == null)
            {
                Assert.Ignore(model + "'s atlas is not committed.");
            }

            Assert.IsTrue(colour.sRGBTexture);
            Assert.AreEqual(TextureImporterType.Default, colour.textureType);
            var normal = AssetImporter.GetAtPath(Folder + model + "_Normal.png") as TextureImporter;
            Assert.IsNotNull(normal);
            Assert.AreEqual(TextureImporterType.NormalMap, normal.textureType);
            Assert.IsNotNull(AssetImporter.GetAtPath(Folder + model + "_Emission.png") as TextureImporter);
            var tex = Resources.Load<Texture2D>(CrowdKit.Folder + "/" + model + "_BaseColor");
            Assert.IsNotNull(tex, "ModelKit finds the atlas by the model's name");
            Assert.AreEqual(CrowdKit.AtlasSize, tex.width);
        }
    }
}
