using System.Collections.Generic;
using NUnit.Framework;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.EditorTools;
using UnityEditor;
using UnityEngine;

namespace SpookyStreet.Tests.Project
{
    /// <summary>
    /// The side alley's and the backyards' art as Unity imports it (docs/living-street-backyards.md;
    /// tools/blender/env/backyards.py): props without imported materials, readable for the street's static batching, on one
    /// shared atlas; each piece's measures where Core's colliders and route expect them (fence caps, post tops, the shed's
    /// roof, the fort, the bins, the butt, the stoop), the alley's and the arch's lanterns above the camera band (D24), the
    /// swing's pivot on the limb, lit parts under the attic window, and the triangle budget. Missing files skip, like the
    /// other model import tests. Measures are in the prefab's world frame (Y up, front toward -Z).
    /// </summary>
    public class BackyardsArtImportTests
    {
        private const string Folder = ModelImportRules.ModelsRoot + "Environment/";

        private static GameObject Load(string model)
        {
            var prefab = Resources.Load<GameObject>(LaneHouseArt.Folder + "/" + model);
            if (prefab == null)
            {
                Assert.Ignore(model + ".fbx is not committed.");
            }

            return prefab;
        }

        private static long Triangles(GameObject prefab)
        {
            long total = 0;
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                for (int i = 0; mesh != null && i < mesh.subMeshCount; i++)
                {
                    total += mesh.GetIndexCount(i) / 3;
                }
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

        private static Bounds All(GameObject prefab) => Bounds(prefab.GetComponentsInChildren<MeshFilter>(true));

        private static Bounds Part(GameObject prefab, string name)
        {
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return Bounds(t.GetComponentsInChildren<MeshFilter>(true));
                }
            }

            Assert.Fail(prefab.name + " has no " + name);
            return default;
        }

        [Test]
        public void ModelsImportAsBatchedPropsWithoutImportedMaterialsOnOneAtlas()
        {
            foreach (string model in BackyardsLayout.Models)
            {
                string path = Folder + model + ".fbx";
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    Assert.Ignore(path + " is not committed.");
                }

                Assert.IsTrue(ModelImportRules.IsGameModelPath(path), path);
                Assert.IsFalse(ModelImportRules.IsCharacterPath(path), path + ": a prop");
                Assert.IsTrue(ModelImportRules.IsStaticBatchedPath(path), path + ": batched with the street (readable)");
                Assert.IsTrue(importer.isReadable, path);
                Assert.IsFalse(ModelImportRules.IsLaneHousePath(path), path);
                Assert.AreEqual(ModelImporterAnimationType.None, importer.animationType, path);
                Assert.AreEqual(ModelImporterMaterialImportMode.None, importer.materialImportMode, path);
                Assert.IsTrue(importer.bakeAxisConversion, path);
                Assert.IsNull(Resources.Load<Texture2D>(LaneHouseArt.Folder + "/" + model + "_BaseColor"), model + " uses the backyards' atlas");
            }

            string basePath = Folder + BackyardsLayout.Atlas;
            var colour = AssetImporter.GetAtPath(basePath + "_BaseColor.png") as TextureImporter;
            var normal = AssetImporter.GetAtPath(basePath + "_Normal.png") as TextureImporter;
            Assert.IsNotNull(colour, basePath + "_BaseColor.png");
            Assert.IsNotNull(normal, basePath + "_Normal.png");
            Assert.IsNotNull(AssetImporter.GetAtPath(basePath + "_Emission.png") as TextureImporter, basePath + "_Emission.png");
            Assert.IsTrue(colour.sRGBTexture);
            Assert.AreEqual(TextureImporterType.NormalMap, normal.textureType);
            Assert.AreEqual(2048, AssetDatabase.LoadAssetAtPath<Texture2D>(basePath + "_BaseColor.png").width);
        }

        [Test]
        public void TheFencesCapsAndPostsStandWhereTheRouteExpectsThem()
        {
            var fence = All(Load(BackyardsLayout.YardFence));
            Assert.That(fence.min.y, Is.InRange(-0.03f, 0.03f), "on the ground");
            Assert.That(fence.max.y, Is.InRange(BackyardsLayout.FenceTop - 0.02f, BackyardsLayout.FenceTop + 0.13f), "the cap at 1.2 m (the post's finial a little above)");
            Assert.That(fence.min.x, Is.InRange(-0.1f, 0f), "the post at the origin");
            Assert.AreEqual(BackyardsLayout.PanelLength, fence.max.x, 0.02f, "a 2 m panel along +X");
            Assert.That(fence.size.z, Is.InRange(BackyardsLayout.CapWidth - 0.01f, BackyardsLayout.CapWidth + 0.06f), "the cap's width");
            var back = All(Load(BackyardsLayout.BackFence));
            Assert.AreEqual(BackyardsLayout.BackFenceTop, back.max.y, 0.1f);
            Assert.AreEqual(BackyardsLayout.PanelLength, back.max.x, 0.02f);
            Assert.That(All(Load(BackyardsLayout.FencePost)).max.y, Is.InRange(BackyardsLayout.FenceTop - 0.02f, BackyardsLayout.FenceTop + 0.13f));
            Assert.That(All(Load(BackyardsLayout.BackFencePost)).max.y, Is.InRange(BackyardsLayout.BackFenceTop - 0.02f, BackyardsLayout.BackFenceTop + 0.12f));

            foreach (string model in new[] { BackyardsLayout.WashingLineA, BackyardsLayout.WashingLineB, BackyardsLayout.WashingLinePip })
            {
                var line = All(Load(model));
                Assert.AreEqual(BackyardsLayout.PostTop, line.max.y, 0.05f, model + ": the posts' top boards are the highest thing");
                Assert.AreEqual(-BackyardsLayout.LineHalfSpan, line.min.x, BackyardsLayout.PostCapHalf + 0.05f, model + ": posts at ±2.2 m");
                Assert.AreEqual(BackyardsLayout.LineHalfSpan, line.max.x, BackyardsLayout.PostCapHalf + 0.05f, model);
                Assert.Greater(line.min.y, -0.03f, model);
            }
        }

        [Test]
        public void TheShedTheFortTheBinsTheButtAndTheStoopMatchTheirColliders()
        {
            var shed = All(Load(BackyardsLayout.GardenShed));
            Assert.AreEqual(BackyardsLayout.ShedRoofNorthY, shed.max.y, 0.12f, "the roof's high back");
            Assert.AreEqual(BackyardsLayout.ShedRoofX1 - BackyardsLayout.ShedX, shed.max.x, 0.12f, "the roof's overhang");
            Assert.LessOrEqual(shed.max.z, BackyardsLayout.ShedRoofNorthZ - BackyardsLayout.ShedZ + 0.08f, "against the north fence");
            var fort = All(Load(BackyardsLayout.BoxFort));
            Assert.That(fort.max.y, Is.GreaterThan(BackyardsLayout.FortTop), "the pennant over its roof");
            Assert.That(fort.max.x, Is.InRange(BackyardsLayout.FortHalfX - 0.05f, BackyardsLayout.FortHalfX + 0.35f), "its doorway's flap folded out");
            var bins = All(Load(BackyardsLayout.CompostBins));
            Assert.AreEqual(BackyardsLayout.BinTop, bins.max.y, 0.08f, "the lids at 1.0 m");
            var butt = All(Load(BackyardsLayout.WaterButt));
            Assert.AreEqual(BackyardsLayout.ButtTop, butt.max.y, 0.06f);
            Assert.That(butt.max.z, Is.InRange(BackyardsLayout.ButtHalf - 0.02f, BackyardsLayout.ButtHalf + 0.06f));
            var stoop = All(Load(BackyardsLayout.PipBackStoop));
            Assert.LessOrEqual(stoop.max.z, 0.02f, "in front of the house's back wall");
            Assert.Greater(stoop.max.y, PipHouseArt.Floor + 2f, "the back door on the wall");
            Assert.Less(stoop.max.y, PipHouseArt.EaveY, "under the eave: no high window lit");
        }

        [Test]
        public void TheAlleysAndTheArchsLanternsHangAboveTheCameraBand()
        {
            var alley = Load(BackyardsLayout.SideAlley);
            var lanterns = Part(alley, "PaperLantern" + GlowLevels.Suffix);
            Assert.Greater(lanterns.min.y, BackyardsLayout.CameraBandHigh + 0.1f, "the festoons' lanterns clear the band (D24)");
            var all = All(alley);
            Assert.Less(all.max.y, BackyardsLayout.FestoonY + 0.4f);
            Assert.GreaterOrEqual(all.min.x, BackyardsLayout.CedarEastX - BackyardsLayout.AlleyX - 0.1f, "between the house walls");
            Assert.LessOrEqual(all.max.x, BackyardsLayout.PoleEastX - BackyardsLayout.AlleyX + 0.15f);
            var arch = Load(BackyardsLayout.GardenArch);
            Assert.Greater(Part(arch, "PaperLantern" + GlowLevels.Suffix).min.y, BackyardsLayout.CameraBandHigh + 0.1f, "the arch's lantern too");
            Assert.That(All(arch).max.x, Is.InRange(1.4f, 1.75f), "posts 2.8 m apart, its beams a little beyond");
            var lantern = All(Load(BackyardsLayout.GardenLantern));
            Assert.AreEqual(BackyardsLayout.LanternPostTop, lantern.max.y, 0.1f);
        }

        [Test]
        public void TheSwingHangsFromItsLimbOnItsOwnPivot()
        {
            var tree = Load(BackyardsLayout.SwingTree);
            Transform swing = null;
            foreach (var t in tree.GetComponentsInChildren<Transform>(true))
            {
                swing = t.name == BackyardsLayout.SwingPart ? t : swing;
            }

            Assert.IsNotNull(swing, "the Swing child");
            var pivot = swing.position; // the prefab sits at the origin; its root carries the Z-up turn (KeepsakeArtImportTests)
            Assert.AreEqual(BackyardsLayout.SwingPivotOffsetX, pivot.x, 0.02f, "the pivot on the limb");
            Assert.AreEqual(BackyardsLayout.SwingPivotY, pivot.y, 0.02f);
            Assert.AreEqual(0f, pivot.z, 0.02f);
            var hang = Bounds(swing.GetComponentsInChildren<MeshFilter>(true));
            Assert.AreEqual(BackyardsLayout.TyreY - BackyardsLayout.TyreRadius, hang.min.y, 0.06f, "the tyre's bottom");
            Assert.AreEqual(BackyardsLayout.TyreX - BackyardsLayout.TreeX, hang.center.x, 0.1f, "under the pivot");
            Assert.Greater(All(tree).max.y, 5f, "a crown over the yard");
        }

        [Test]
        public void TheLitPartsStayUnderTheAtticWindowAndTheBudgetHolds()
        {
            long total = 0;
            var budget = new Dictionary<string, int>
            {
                { BackyardsLayout.YardFence, 300 }, { BackyardsLayout.BackFence, 300 }, { BackyardsLayout.FencePost, 150 },
                { BackyardsLayout.BackFencePost, 100 }, { BackyardsLayout.GardenStones, 150 }, { BackyardsLayout.GardenLantern, 400 },
                { BackyardsLayout.SideAlley, 13000 }, { BackyardsLayout.PumpkinPatch, 12000 }, { BackyardsLayout.SwingTree, 7000 },
            };
            foreach (string model in BackyardsLayout.Models)
            {
                var prefab = Load(model);
                long tris = Triangles(prefab);
                Assert.LessOrEqual(tris, budget.TryGetValue(model, out int max) ? max : 4000, model + ": triangles");
                total += tris;
                foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
                {
                    if (GlowLevels.IsGlowPart(t.name))
                    {
                        Assert.Less(GlowLevels.IntensityFor(t.name), GlowLevels.AtticWindow * 0.5f, model + "/" + t.name + ": under the attic window");
                    }
                }
            }

            Debug.Log($"[BackyardsArtImportTests] {BackyardsLayout.Models.Count} models, {total} triangles (each once)");
        }
    }
}
