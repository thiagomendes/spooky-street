using System.Collections.Generic;
using NUnit.Framework;
using SpookyStreet.Core.World;
using SpookyStreet.EditorTools;
using UnityEditor;
using UnityEngine;

namespace SpookyStreet.Tests.Project
{
    /// <summary>
    /// Pip's family house as Unity imports it (<see cref="PipHouseArt"/>, tools/blender/env/pip_house.py): a near and a far
    /// mesh in one LOD group with its lit parts beside them, in the lane houses' triangle range; its deck starting at the
    /// kit deck's back edge and its front wall where the contract says, on the ground, inside its footprint; its own atlas.
    /// Measures are taken in the prefab's frame (Unity axes, Y up, front toward -Z: the game turns it 180 degrees, so a
    /// model z is world <see cref="PipHouseArt.Z"/> minus it). Missing files skip, like the other model import tests.
    /// </summary>
    public class PipHouseArtImportTests
    {
        private const string Folder = ModelImportRules.ModelsRoot + "Environment/";
        private const string Path = Folder + PipHouseArt.House + ".fbx";

        private static GameObject Load()
        {
            var prefab = Resources.Load<GameObject>(PipHouseArt.Folder + "/" + PipHouseArt.House);
            if (prefab == null)
            {
                Assert.Ignore(PipHouseArt.House + ".fbx is not committed.");
            }

            return prefab;
        }

        private static Dictionary<string, Transform> Children(GameObject prefab)
        {
            var map = new Dictionary<string, Transform>();
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
            {
                map[t.name] = t;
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

        private static Bounds Bounds(Transform part)
        {
            var filter = part.GetComponent<MeshFilter>();
            Assert.IsNotNull(filter, part.name + " has a mesh");
            var local = filter.sharedMesh.bounds;
            var box = new Bounds(part.TransformPoint(local.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                box.Encapsulate(part.TransformPoint(local.center + Vector3.Scale(local.extents,
                    new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))));
            }

            return box;
        }

        /// <summary>A world z of the contract as a z in the model's own frame (placed at yaw 180).</summary>
        private static float ModelZ(float worldZ) => PipHouseArt.Z - worldZ;

        [Test]
        public void ImportsAsAPropWithoutImportedMaterials()
        {
            var importer = AssetImporter.GetAtPath(Path) as ModelImporter;
            if (importer == null)
            {
                Assert.Ignore(Path + " is not committed.");
            }

            Assert.IsTrue(ModelImportRules.IsGameModelPath(Path));
            Assert.IsFalse(ModelImportRules.IsCharacterPath(Path), "a prop, not a rig");
            Assert.IsFalse(ModelImportRules.IsStaticBatchedPath(Path), "not a street-set model: its meshes stay GPU-only");
            Assert.IsTrue(ModelImportRules.IsPipHousePath(Path));
            Assert.IsFalse(ModelImportRules.IsLaneHousePath(Path));
            Assert.AreEqual(ModelImporterAnimationType.None, importer.animationType);
            Assert.AreEqual(ModelImporterMaterialImportMode.None, importer.materialImportMode);
            Assert.IsTrue(importer.bakeAxisConversion);
            Assert.IsFalse(importer.isReadable);
        }

        [Test]
        public void IsANearAndAFarMeshInOneLodGroupInTheLaneHousesRange()
        {
            var prefab = Load();
            var parts = Children(prefab);
            string near = PipHouseArt.House + PipHouseArt.Lod0Suffix;
            string far = PipHouseArt.House + PipHouseArt.Lod1Suffix;
            Assert.IsTrue(parts.ContainsKey(near), "near mesh");
            Assert.IsTrue(parts.ContainsKey(far), "far mesh");
            Assert.IsTrue(parts.ContainsKey(PipHouseArt.RoomGlow), "the lit windows, door panes and lantern");
            Assert.IsTrue(parts.ContainsKey(PipHouseArt.FaceGlow), "the jack-o'-lantern by the door");
            long nearTris = Triangles(parts[near].GetComponent<MeshFilter>().sharedMesh);
            long farTris = Triangles(parts[far].GetComponent<MeshFilter>().sharedMesh);
            Assert.That(nearTris, Is.InRange(5000L, (long)PipHouseArt.MaxLod0Triangles), "LOD0, as the lane's houses");
            Assert.That(farTris, Is.InRange(1500L, (long)PipHouseArt.MaxLod1Triangles), "LOD1");
            Assert.Less(farTris * 3, nearTris, "the far mesh is far lighter");
            var group = prefab.GetComponentInChildren<LODGroup>(true);
            Assert.IsNotNull(group, "LOD group");
            var lods = group.GetLODs();
            Assert.AreEqual(2, lods.Length);
            Assert.AreEqual(PipHouseArt.Lod0ScreenHeight, lods[0].screenRelativeTransitionHeight, 1e-3f);
            Assert.AreEqual(near, lods[0].renderers[0].name);
            Assert.AreEqual(far, lods[1].renderers[0].name);
            foreach (var name in parts.Keys)
            {
                if (GlowLevels.IsGlowPart(name))
                {
                    Assert.Less(GlowLevels.IntensityFor(name), GlowLevels.AtticWindow * 0.5f, name + ": under the attic window");
                }
            }
        }

        [Test]
        public void FitsBehindThePorchOnTheGround()
        {
            var prefab = Load();
            var parts = Children(prefab);
            foreach (string level in new[] { PipHouseArt.Lod0Suffix, PipHouseArt.Lod1Suffix })
            {
                string name = PipHouseArt.House + level;
                var box = Bounds(parts[name]);
                Assert.That(box.min.y, Is.InRange(-0.05f, 0.03f), name + ": stands on the ground");
                Assert.That(box.max.y, Is.InRange(PipHouseArt.RidgeY, PipHouseArt.RidgeY + 1.6f), name + ": ridge and chimney");
                Assert.LessOrEqual(box.max.x, PipHouseArt.RoofHalfWidth + 0.1f, name + ": width");
                Assert.GreaterOrEqual(box.min.x, -PipHouseArt.RoofHalfWidth - 0.1f, name + ": width");
                Assert.That(box.min.z, Is.InRange(ModelZ(PipHouseArt.DeckFrontZ) - 0.08f, ModelZ(PipHouseArt.DeckFrontZ) + 0.08f),
                    name + ": the deck starts at the kit deck's back edge (world z -15)");
                // the back eave: its overhang, the fascia and the shingle tabs' skirt past it (measured 3.99 m in CI run 46182335891)
                Assert.LessOrEqual(box.max.z, ModelZ(PipHouseArt.BackZ) + PipHouseArt.BackOverhang + 0.2f, name + ": the back");
            }

            // The lit parts: the front windows, the door and the lantern on the front wall (and a window on each side).
            var lit = Bounds(parts[PipHouseArt.RoomGlow]);
            Assert.That(lit.min.z, Is.InRange(ModelZ(PipHouseArt.FrontZ) - 0.3f, ModelZ(PipHouseArt.FrontZ) + 0.02f),
                "the front wall's lit parts, the lantern just in front of it");
            Assert.Less(lit.max.y, PipHouseArt.EaveY, "no lit window above the eave: no attic light");
            var face = Bounds(parts[PipHouseArt.FaceGlow]);
            Assert.Less(Mathf.Abs(face.center.x), PipHouseArt.DeckHalfWidth, "the jack-o'-lantern stands on the deck");
            Assert.That(face.center.z, Is.InRange(ModelZ(PipHouseArt.FrontZ) - 0.8f, ModelZ(PipHouseArt.FrontZ)), "by the door");
        }

        [Test]
        public void HasItsOwnAtlas()
        {
            string basePath = Folder + PipHouseArt.Atlas;
            var colour = AssetImporter.GetAtPath(basePath + "_BaseColor.png") as TextureImporter;
            if (colour == null)
            {
                Assert.Ignore(basePath + " textures are not committed.");
            }

            var normal = AssetImporter.GetAtPath(basePath + "_Normal.png") as TextureImporter;
            Assert.IsNotNull(normal, basePath + "_Normal.png");
            Assert.IsNotNull(AssetImporter.GetAtPath(basePath + "_Emission.png") as TextureImporter, basePath + "_Emission.png");
            Assert.IsTrue(colour.sRGBTexture);
            Assert.AreEqual(TextureImporterType.NormalMap, normal.textureType);
            Assert.AreEqual(PipHouseArt.AtlasSize, AssetDatabase.LoadAssetAtPath<Texture2D>(basePath + "_BaseColor.png").width);
            Assert.IsNotNull(Resources.Load<Texture2D>(PipHouseArt.Folder + "/" + PipHouseArt.House + "_BaseColor"),
                "the house finds its atlas by its own name");
        }
    }
}
