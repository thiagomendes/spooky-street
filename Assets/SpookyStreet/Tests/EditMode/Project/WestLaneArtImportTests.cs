using System.Collections.Generic;
using NUnit.Framework;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.Crowd;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.EditorTools;
using UnityEditor;
using UnityEngine;

namespace SpookyStreet.Tests.Project
{
    /// <summary>
    /// The west lane's art as Unity imports it (docs/living-street-west-lane.md): the three porch houses on the east lane's
    /// contract (<see cref="LaneHouseArt"/>: a near and a far mesh in one LOD group with the lit parts beside them, inside
    /// the footprint and clear of the visitor's stand, the budget the east lane's houses used, one atlas per house shared
    /// with its leaf and lamp), the bend's three models on their shared atlas, and the west lane's people on the grown-up
    /// body (the same skeleton and every clip of the walkers' grown-up, merged into one mesh each). Missing files skip,
    /// like the other model import tests. Measures are in the prefab's world frame (Y up, front toward -Z).
    /// </summary>
    public class WestLaneArtImportTests
    {
        private const string Folder = ModelImportRules.ModelsRoot + "Environment/";
        private const string CrowdFolder = "Assets/SpookyStreet/Content/Resources/" + CrowdKit.Folder + "/";

        private static GameObject Load(string folder, string model)
        {
            var prefab = Resources.Load<GameObject>(folder + "/" + model);
            if (prefab == null)
            {
                Assert.Ignore(model + ".fbx is not committed.");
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

        private static Bounds Bounds(IEnumerable<MeshFilter> filters)
        {
            bool any = false;
            var box = new Bounds();
            foreach (var filter in filters)
            {
                if (filter.sharedMesh == null)
                {
                    continue;
                }

                var local = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = local.center + Vector3.Scale(local.extents,
                        new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    var p = filter.transform.TransformPoint(corner);
                    if (!any)
                    {
                        box = new Bounds(p, Vector3.zero);
                        any = true;
                    }
                    else
                    {
                        box.Encapsulate(p);
                    }
                }
            }

            return box;
        }

        private static IEnumerable<string> Models()
        {
            foreach (string id in LaneHouseArt.WestHouses)
            {
                yield return LaneHouseArt.House(id);
                yield return LaneHouseArt.DoorLeaf(id);
                yield return LaneHouseArt.PorchLamp(id);
            }

            yield return WestLaneLayout.BendSteps;
            yield return WestLaneLayout.CiderTable;
            yield return WestLaneLayout.BrambleRowSkyline;
        }

        [Test]
        public void ModelsImportAsPropsWithoutImportedMaterials()
        {
            foreach (string model in Models())
            {
                string path = Folder + model + ".fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    Assert.Ignore(path + " is not committed.");
                }

                Assert.IsTrue(ModelImportRules.IsGameModelPath(path), path);
                Assert.IsFalse(ModelImportRules.IsCharacterPath(path), path + ": a prop, not a rig");
                Assert.IsFalse(ModelImportRules.IsStaticBatchedPath(path), path + ": not a street-set model");
                Assert.AreEqual(model.StartsWith("LaneHouse"), ModelImportRules.IsLaneHousePath(path), path);
                Assert.AreEqual(ModelImporterAnimationType.None, importer.animationType, path);
                Assert.AreEqual(ModelImporterMaterialImportMode.None, importer.materialImportMode, path);
                Assert.IsTrue(importer.bakeAxisConversion, path);
            }
        }

        [Test]
        public void EachWestHouseIsANearAndAFarMeshInOneLodGroupInTheLanesBudget()
        {
            foreach (string id in LaneHouseArt.WestHouses)
            {
                string model = LaneHouseArt.House(id);
                var prefab = Load(LaneHouseArt.Folder, model);
                var parts = Children(prefab);
                Assert.IsTrue(parts.ContainsKey(model + LaneHouseArt.Lod0Suffix), model + ": near mesh");
                Assert.IsTrue(parts.ContainsKey(model + LaneHouseArt.Lod1Suffix), model + ": far mesh");
                Assert.IsTrue(parts.ContainsKey(LaneHouseArt.RoomGlow), model + ": lit windows and hall");
                var near = parts[model + LaneHouseArt.Lod0Suffix].GetComponent<MeshFilter>().sharedMesh;
                var far = parts[model + LaneHouseArt.Lod1Suffix].GetComponent<MeshFilter>().sharedMesh;
                Assert.That(Triangles(near), Is.InRange(5000L, (long)LaneHouseArt.MaxLod0Triangles), model + " LOD0: the east lane's budget");
                Assert.That(Triangles(far), Is.InRange(1500L, (long)LaneHouseArt.MaxLod1Triangles), model + " LOD1");
                Assert.Less(Triangles(far) * 3, Triangles(near), model + ": the far mesh is far lighter");
                var group = prefab.GetComponentInChildren<LODGroup>(true);
                Assert.IsNotNull(group, model + ": LOD group");
                var lods = group.GetLODs();
                Assert.AreEqual(2, lods.Length, model);
                Assert.AreEqual(LaneHouseArt.Lod0ScreenHeight, lods[0].screenRelativeTransitionHeight, 1e-3f, model);
                Assert.AreEqual(model + LaneHouseArt.Lod0Suffix, lods[0].renderers[0].name);
                Assert.AreEqual(model + LaneHouseArt.Lod1Suffix, lods[1].renderers[0].name);
                foreach (var name in parts.Keys)
                {
                    if (GlowLevels.IsGlowPart(name))
                    {
                        Assert.Less(GlowLevels.IntensityFor(name), GlowLevels.AtticWindow * 0.5f, model + "/" + name + ": under the attic window");
                    }
                }
            }
        }

        [Test]
        public void EachWestHouseFitsItsFootprintDoorAndStand()
        {
            foreach (string id in LaneHouseArt.WestHouses)
            {
                string model = LaneHouseArt.House(id);
                var prefab = Load(LaneHouseArt.Folder, model);
                LaneHouseArt.Footprint(id, out float width, out float depth);
                LaneHouseArt.Door(id, out _, out float wall);
                foreach (string level in new[] { LaneHouseArt.Lod0Suffix, LaneHouseArt.Lod1Suffix })
                {
                    var mesh = Children(prefab)[model + level].GetComponent<MeshFilter>();
                    var box = Bounds(new[] { mesh });
                    Assert.That(box.min.y, Is.InRange(-0.05f, 0.02f), model + level + ": stands on the ground");
                    Assert.That(box.size.y, Is.InRange(5f, 13f), model + level + ": height");
                    Assert.GreaterOrEqual(box.min.x, -width / 2f - 0.05f, model + level + ": footprint (x)");
                    Assert.LessOrEqual(box.max.x, width / 2f + 0.05f, model + level + ": footprint (x)");
                    Assert.LessOrEqual(box.max.z, depth / 2f + 0.05f, model + level + ": footprint (back)");
                    Assert.Greater(box.min.z, LaneHouseArt.Stand(id) + 0.3f, model + level + ": the visitor's stand is clear");
                }

                var hall = Bounds(new[] { Children(prefab)[LaneHouseArt.RoomGlow].GetComponent<MeshFilter>() });
                Assert.Greater(hall.max.z, wall + 0.5f, model + ": the hall reaches into the house");
            }
        }

        [Test]
        public void EachWestLeafHangsOnItsHingeEdgeAndEachLampGlowsFromItsOrigin()
        {
            foreach (string id in LaneHouseArt.WestHouses)
            {
                var leaf = Load(LaneHouseArt.Folder, LaneHouseArt.DoorLeaf(id));
                var box = Bounds(leaf.GetComponentsInChildren<MeshFilter>(true));
                Assert.That(box.min.x, Is.InRange(-0.02f, 0.03f), id + ": the hinge edge at the origin");
                Assert.That(box.max.x, Is.InRange(LaneHouseArt.LeafWidth - 0.05f, LaneHouseArt.LeafWidth + 0.02f), id + ": closes along +X");
                Assert.That(box.min.y, Is.InRange(-0.02f, 0.03f), id + ": from the sill");
                Assert.That(box.max.y, Is.InRange(LaneHouseArt.LeafHeight - 0.05f, LaneHouseArt.LeafHeight + 0.02f), id);
                Assert.That(box.min.z, Is.InRange(-0.14f, -0.02f), id + ": its face and knob toward the street (-Z)");
                Assert.That(box.max.z, Is.InRange(0.02f, LaneHouseArt.HingeInset), id + ": stays in front of the wall");

                var lamp = Load(LaneHouseArt.Folder, LaneHouseArt.PorchLamp(id));
                var parts = Children(lamp);
                Assert.IsTrue(parts.ContainsKey(LaneHouseArt.LampGlow), id + ": the glass");
                var glass = Bounds(new[] { parts[LaneHouseArt.LampGlow].GetComponent<MeshFilter>() });
                Assert.Less(glass.center.magnitude, 0.08f, id + ": the origin is in the glass");
                var lampBox = Bounds(lamp.GetComponentsInChildren<MeshFilter>(true));
                Assert.That(lampBox.max.z, Is.InRange(LaneHouseArt.LampOut - 0.02f, LaneHouseArt.LampOut + 0.02f), id + ": the bracket meets the wall");
            }
        }

        [Test]
        public void EachWestHouseHasItsOwnAtlasAndTheBendSharesOne()
        {
            foreach (string atlas in new[]
                     {
                         LaneHouseArt.Atlas(LaneHouseArt.Hallorans), LaneHouseArt.Atlas(LaneHouseArt.Saltbox),
                         LaneHouseArt.Atlas(LaneHouseArt.Cedar), WestLaneLayout.BendAtlas,
                     })
            {
                string basePath = Folder + atlas;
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
                Assert.AreEqual(LaneHouseArt.AtlasSize, AssetDatabase.LoadAssetAtPath<Texture2D>(basePath + "_BaseColor.png").width);
            }

            foreach (string id in LaneHouseArt.WestHouses)
            {
                Assert.IsNull(Resources.Load<Texture2D>(LaneHouseArt.Folder + "/" + LaneHouseArt.DoorLeaf(id) + "_BaseColor"),
                    "the leaf shares the house's atlas (ModelKit.FallbackAtlas)");
            }

            foreach (string model in new[] { WestLaneLayout.BendSteps, WestLaneLayout.CiderTable, WestLaneLayout.BrambleRowSkyline })
            {
                Assert.IsNull(Resources.Load<Texture2D>(LaneHouseArt.Folder + "/" + model + "_BaseColor"), model + " uses the bend's atlas");
            }
        }

        [Test]
        public void TheBendsModelsMatchItsCollidersAndStayUnderTheBudget()
        {
            var steps = Load(LaneHouseArt.Folder, WestLaneLayout.BendSteps);
            var box = Bounds(steps.GetComponentsInChildren<MeshFilter>(true));
            Assert.That(box.min.y, Is.InRange(-0.6f, 0.05f), "BendSteps stands on the lane's ground (its ramp's slab sinks a little)");
            Assert.AreEqual(0f, box.center.x, WestLaneLayout.LandingHalfWidth, "centred on the bend's line");
            Assert.LessOrEqual(box.min.z, WestLaneLayout.RampStartZ + 0.1f, "the ramp starts at the lane");
            Assert.GreaterOrEqual(box.max.z, WestLaneLayout.TableWallZ, "the steps go on behind the table");
            Assert.LessOrEqual(box.max.y, WestLaneLayout.LandingY + 3f, "low enough to sit under Bramble Row's bank");
            Assert.LessOrEqual(box.max.x, 3.2f, "inside the slot in the north hedge");

            var table = Load(LaneHouseArt.Folder, WestLaneLayout.CiderTable);
            var t = Bounds(table.GetComponentsInChildren<MeshFilter>(true));
            Assert.That(t.min.y, Is.InRange(-0.05f, 0.05f), "the table stands on the landing");
            Assert.That(t.max.x - t.min.x, Is.InRange(WestLaneLayout.TableHalfWidth * 2f, WestLaneLayout.TableHalfWidth * 2f + 1.6f));
            Assert.IsTrue(Children(table).ContainsKey(LaneHouseArt.LampGlow), "a lantern lights the table");

            var skyline = Load(LaneHouseArt.Folder, WestLaneLayout.BrambleRowSkyline);
            var s = Bounds(skyline.GetComponentsInChildren<MeshFilter>(true));
            Assert.LessOrEqual(s.max.y, 11.5f, "tall narrow roofs, inside the sky dome");
            foreach (var r in skyline.GetComponentsInChildren<Renderer>(true))
            {
                Assert.IsFalse(GlowLevels.IsGlowPart(r.name), "nothing glows on Bramble Row's roofs (case 02's intro): " + r.name);
            }

            foreach (var (prefab, budget) in new[] { (steps, 16000L), (table, 4000L), (skyline, 12000L) })
            {
                long tris = 0;
                foreach (var f in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    tris += Triangles(f.sharedMesh);
                }

                Assert.LessOrEqual(tris, budget, prefab.name);
            }
        }

        [Test]
        public void TheWestLanePeopleAreKitPartsOnTheGrownUpBody()
        {
            string path = CrowdFolder + CrowdKit.NeighbourWestModel + ".fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                Assert.Ignore(path + " is not committed.");
            }

            Assert.IsTrue(ModelImportRules.IsCrowdPath(path));
            Assert.IsTrue(importer.isReadable, "parts are merged on the CPU at spawn");
            Assert.AreEqual(ModelImporterAnimationType.Generic, importer.animationType);
            var clips = new List<string>();
            foreach (var clip in importer.clipAnimations)
            {
                Assert.AreEqual(CharacterClips.IsLooping(clip.name), clip.loopTime, clip.name);
                clips.Add(clip.name);
            }

            CollectionAssert.IsSubsetOf(CrowdKit.Clips, clips);
            foreach (var timing in CrowdClipTimings.For(CrowdKit.NeighbourWestModel))
            {
                CollectionAssert.Contains(clips, timing.Name, "the grown-up's trick-or-treat clips");
            }

            var prefab = Load(CrowdKit.Folder, CrowdKit.NeighbourWestModel);
            var adult = Load(CrowdKit.Folder, CrowdKit.AdultModel);
            var skins = new Dictionary<string, SkinnedMeshRenderer>();
            foreach (var smr in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skins[smr.name] = smr;
            }

            var bones = Children(prefab);
            var adultBones = Children(adult);
            foreach (string b in new[] { "Hips", "Head", "Hand_R", "Foot_L", "Pail", "Blink" })
            {
                Assert.IsTrue(bones.ContainsKey(b), "no bone " + b);
                Assert.AreEqual(adultBones[b].position.y, bones[b].position.y, 0.002f, b + ": the grown-up body's skeleton");
            }

            foreach (var part in CrowdKit.NeighbourWestParts)
            {
                foreach (var name in new[] { part.Name, part.Name + CrowdKit.Lod1Suffix })
                {
                    Assert.IsTrue(skins.TryGetValue(name, out var smr), "no skinned mesh " + name);
                    Assert.AreEqual(1, smr.sharedMesh.subMeshCount, name + ": one material");
                    Assert.AreEqual(smr.bones.Length, smr.sharedMesh.bindposes.Length, name);
                }
            }

            foreach (var n in CrowdKit.WestPeople)
            {
                for (int lod = 0; lod < 2; lod++)
                {
                    long tris = 0;
                    foreach (var name in CrowdKit.MeshNames(n, lod))
                    {
                        tris += Triangles(skins[name].sharedMesh);
                    }

                    Assert.LessOrEqual(tris, lod == 0 ? CrowdKit.MaxLod0Triangles : CrowdKit.MaxLod1Triangles, $"{n.Id} LOD{lod}");
                }
            }

            var atlas = Resources.Load<Texture2D>(CrowdKit.Folder + "/" + CrowdKit.NeighbourWestModel + "_BaseColor");
            Assert.IsNotNull(atlas, "the west lane's people's atlas, found by the model's name");
            Assert.AreEqual(CrowdKit.AtlasSize, atlas.width);
        }
    }
}
