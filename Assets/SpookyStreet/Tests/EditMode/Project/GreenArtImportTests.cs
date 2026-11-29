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
    /// The Green's art as Unity imports it (docs/living-street-green.md; tools/blender/env/green.py): props without imported
    /// materials, readable for the street's static batching, on the Green's atlas (the photo board on its own textures); the
    /// photo board's lit painted face with three real holes; the apple tub's six apples pivoted on the water; the gate's two
    /// leaves on their hinges and its lantern on the north pillar; the railings, the wall and the lights where Core's
    /// colliders and the camera band expect them; lit parts under the attic window and the triangle budget. Missing files
    /// skip, like the other model import tests. Measures are in the prefab's world frame (Y up, front toward -Z).
    /// </summary>
    public class GreenArtImportTests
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

        private static Transform Child(GameObject prefab, string name)
        {
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }

            Assert.Fail(prefab.name + " has no " + name);
            return null;
        }

        private static Bounds Part(GameObject prefab, string name) => Bounds(Child(prefab, name).GetComponentsInChildren<MeshFilter>(true));

        [Test]
        public void ModelsImportAsBatchedPropsWithoutImportedMaterialsOnTheirAtlases()
        {
            foreach (string model in GreenLayout.Models)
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
                bool own = Resources.Load<Texture2D>(LaneHouseArt.Folder + "/" + model + "_BaseColor") != null;
                Assert.AreEqual(model == GreenLayout.PhotoBoard, own, model + (own ? " has its own textures" : " uses the Green's atlas"));
            }

            foreach (string atlas in new[] { GreenLayout.Atlas, GreenLayout.PhotoBoard })
            {
                string basePath = Folder + atlas;
                var colour = AssetImporter.GetAtPath(basePath + "_BaseColor.png") as TextureImporter;
                var normal = AssetImporter.GetAtPath(basePath + "_Normal.png") as TextureImporter;
                Assert.IsNotNull(colour, basePath + "_BaseColor.png");
                Assert.IsNotNull(normal, basePath + "_Normal.png");
                Assert.IsNotNull(AssetImporter.GetAtPath(basePath + "_Emission.png") as TextureImporter, basePath + "_Emission.png");
                Assert.IsTrue(colour.sRGBTexture);
                Assert.AreEqual(TextureImporterType.NormalMap, normal.textureType);
                Assert.AreEqual(2048, AssetDatabase.LoadAssetAtPath<Texture2D>(basePath + "_BaseColor.png").width, atlas);
            }

            Assert.AreEqual(1024, AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + GreenLayout.PhotoBoard + "_Emission.png").width,
                "the board's lit paint keeps its detail");
        }

        [Test]
        public void ThePhotoBoardsPaintedFaceIsLitPaintWithThreeRealHoles()
        {
            var board = Load(GreenLayout.PhotoBoard);
            var all = All(board);
            Assert.Less(all.size.x, 2f * GreenLayout.BoardHalfWidth + 0.25f, "the board and its legs' sandbags");
            Assert.That(all.max.y, Is.InRange(GreenLayout.BoardHeight, GreenLayout.BoardHeight + 0.15f), "its wavy top");
            Assert.Greater(all.min.y, -0.03f, "on the ground");
            Assert.That(all.max.z, Is.InRange(GreenLayout.BoardLegDepth - 0.05f, GreenLayout.BoardLegDepth + 0.15f), "the legs brace it from behind");
            var face = Child(board, GreenLayout.PhotoPaintPart);
            var paint = Bounds(face.GetComponentsInChildren<MeshFilter>(true));
            Assert.AreEqual(-GreenLayout.BoardThickness * 0.5f, paint.center.z, 0.01f, "the painted face is the front (toward the path)");
            Assert.Less(paint.size.z, 0.01f, "a flat face");
            Assert.AreEqual(2f * GreenLayout.BoardHalfWidth, paint.size.x, 0.02f, "the painted face is 2.8 m wide");
            Assert.AreEqual(GlowLevels.PhotoPaint, GlowLevels.IntensityFor(face.name), "lit paint, under the lamps");

            // No triangle of the painted face covers a hole's centre (they are cut through, for a child's face).
            var filter = face.GetComponent<MeshFilter>();
            var mesh = filter.sharedMesh;
            var v = mesh.vertices;
            var tris = mesh.triangles;
            foreach (var (across, height) in GreenLayout.FaceHoles)
            {
                var c = new Vector2(across, height);
                for (int t = 0; t < tris.Length; t += 3)
                {
                    Vector3 a = filter.transform.TransformPoint(v[tris[t]]), b = filter.transform.TransformPoint(v[tris[t + 1]]),
                        d = filter.transform.TransformPoint(v[tris[t + 2]]);
                    Assert.IsFalse(Inside(c, new Vector2(a.x, a.y), new Vector2(b.x, b.y), new Vector2(d.x, d.y)), $"the hole at ({across}, {height}) is open");
                }
            }
        }

        private static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool pos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(neg && pos);
        }

        [Test]
        public void TheAppleTubsSixApplesFloatOnTheirOwnPivots()
        {
            var tub = Load(GreenLayout.AppleTub);
            for (int i = 0; i < GreenLayout.Apples; i++)
            {
                var apple = Child(tub, GreenLayout.ApplePrefix + i);
                var pivot = apple.position; // the prefab at the origin; its root carries the Z-up turn
                Assert.AreEqual(GreenLayout.WaterY + 0.02f, pivot.y, 0.02f, apple.name + ": pivot at the apple's middle, on the water");
                Assert.Less(new Vector2(pivot.x, pivot.z).magnitude, GreenLayout.TubRadius - 0.1f, apple.name + " inside the tub");
                var b = Bounds(apple.GetComponentsInChildren<MeshFilter>(true));
                Assert.Less(Vector3.Distance(b.center, pivot), 0.06f, apple.name + ": the pivot is the apple's centre");
            }

            var all = All(tub);
            Assert.That(all.max.y, Is.InRange(GreenLayout.TubRimY - 0.02f, GreenLayout.TubRimY + 0.12f), "the rim (and an apple's stem)");
            Assert.Greater(all.min.y, -0.03f);
        }

        [Test]
        public void TheGateHasItsLeavesOnTheirHingesAndTheLanternOnItsPost()
        {
            var gate = Load(GreenLayout.ParkGate);
            var north = Child(gate, "GateLeafNorth");
            var south = Child(gate, "GateLeafSouth");
            Assert.AreEqual(-GreenLayout.GateHalfWidth, north.position.x, 0.02f, "the north leaf's hinge (model -x: north once turned to face the Green)");
            Assert.AreEqual(GreenLayout.GateHalfWidth, south.position.x, 0.02f);
            Assert.Greater(Part(gate, "GateLeafNorth").max.y, GreenLayout.GateLeafTop - 0.15f, "tall iron leaves");
            var lamp = Part(gate, "Lamp" + GlowLevels.Suffix);
            Assert.Greater(lamp.min.y, GreenLayout.PillarTop - 0.01f, "the lantern stands on the pillar");
            Assert.Less(lamp.center.x, -GreenLayout.GateHalfWidth, "on the north pillar");
            Assert.AreEqual(GreenLayout.GateLanternY, lamp.center.y, 0.25f);
            var railing = All(Load(GreenLayout.ParkRailing));
            Assert.AreEqual(GreenLayout.RailingPanel, railing.max.x, 0.03f, "a 2 m panel along +X");
            Assert.That(railing.max.y, Is.InRange(GreenLayout.RailingTop - 0.02f, GreenLayout.RailingTop + 0.35f), "spiked tips at 1.8 m (the post's ball finial to 2.1 m)");
        }

        [Test]
        public void TheWallIsASeatAndTheLightsHangAboveTheCameraBand()
        {
            var wall = Load(GreenLayout.GreenWall);
            var all = All(wall);
            Assert.AreEqual(GreenLayout.WallEastX - GreenLayout.WallWestX, all.size.x, 0.15f);
            Assert.Less(all.min.z, -GreenLayout.WallHalfDepth + 0.05f, "its front toward the Green");
            // Only the bed's two little lanterns rise above the seat, behind it.
            Assert.Less(all.max.y, GreenLayout.WallTop + 0.35f);
            Assert.Greater(Part(wall, "Lamp" + GlowLevels.Suffix).min.z, GreenLayout.WallHalfDepth, "the lanterns stand in the bed behind the seat");
            var lights = Load(GreenLayout.GreenLights);
            var bulbs = Part(lights, "PaperLantern" + GlowLevels.Suffix);
            Assert.Greater(bulbs.min.y, BackyardsLayout.CameraBandHigh + 0.25f, "every bulb above the camera band");
            Assert.AreEqual(GreenLayout.LightsY, All(lights).max.y, 0.3f, "the posts' tops");
            var park = All(Load(GreenLayout.HollowPark));
            Assert.Less(park.max.y, GreenLayout.TreeTop + 0.6f, "the tree's crown is the highest thing");
            Assert.Greater(park.max.y, GreenLayout.TreeTop - 2f);
        }

        [Test]
        public void TheLitPartsStayUnderTheAtticWindowAndTheBudgetHolds()
        {
            long total = 0;
            var budget = new Dictionary<string, int>
            {
                { GreenLayout.ParkRailing, 600 }, { GreenLayout.ParkRailingPost, 200 }, { GreenLayout.PhotoBoard, 2000 },
                { GreenLayout.HollowPark, 14000 }, { GreenLayout.GreenLights, 9000 }, { GreenLayout.GreenWall, 7000 },
            };
            foreach (string model in GreenLayout.Models)
            {
                var prefab = Load(model);
                long tris = Triangles(prefab);
                Assert.LessOrEqual(tris, budget.TryGetValue(model, out int max) ? max : 5000, model + ": triangles");
                total += tris;
                foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
                {
                    if (GlowLevels.IsGlowPart(t.name))
                    {
                        Assert.Less(GlowLevels.IntensityFor(t.name), GlowLevels.AtticWindow * 0.5f, model + "/" + t.name + ": under the attic window");
                    }
                }
            }

            Debug.Log($"[GreenArtImportTests] {GreenLayout.Models.Count} models, {total} triangles (each once)");
        }
    }
}
