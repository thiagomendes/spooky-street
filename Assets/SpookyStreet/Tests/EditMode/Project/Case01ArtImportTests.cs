using System.Collections.Generic;
using NUnit.Framework;
using SpookyStreet.Core.World;
using SpookyStreet.EditorTools;
using UnityEditor;
using UnityEngine;

namespace SpookyStreet.Tests.Project
{
    /// <summary>
    /// Case 01's new objects as Unity imports them (docs/case01-lantern-art.md, <see cref="Case01Art"/>): the star
    /// hanging from its ring, the string's five lanterns each with its nested lit paper, the badge's steps, the window
    /// card's hat that ducks under the sill, the gate's leaf that swings into the yard by the documented turn with both
    /// latch states on it, the prints smaller than Pip's boot, two atlases and the phone budget. Missing files skip (not
    /// fail), like the other model import tests.
    /// <para>Measures are taken in the prefab's world frame (Unity axes, Y up): an imported FBX root carries the Z-up to
    /// Y-up turn, so children's local positions are still in the builder's axes.</para>
    /// </summary>
    public class Case01ArtImportTests
    {
        private const string Folder = ModelImportRules.ModelsRoot + "Environment/";

        private static IEnumerable<string> Models()
        {
            foreach (var m in Case01Art.PropsModels)
            {
                yield return m;
            }

            foreach (var m in Case01Art.YardModels)
            {
                yield return m;
            }
        }

        private static GameObject Load(string model)
        {
            var prefab = Resources.Load<GameObject>(Case01Art.Folder + "/" + model);
            if (prefab == null)
            {
                Assert.Ignore(model + ".fbx is not committed.");
            }

            return prefab;
        }

        private static Dictionary<string, Transform> Children(GameObject root)
        {
            var map = new Dictionary<string, Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                map[t.name] = t;
            }

            return map;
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

        /// <summary>World bounds of the meshes under <paramref name="root"/> (only its own mesh when not deep).</summary>
        private static Bounds MeshBounds(GameObject root, bool deep = true)
        {
            bool any = false;
            var box = new Bounds();
            var filters = deep ? root.GetComponentsInChildren<MeshFilter>(true) : root.GetComponents<MeshFilter>();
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

            Assert.IsTrue(any, root.name + " has a mesh");
            return box;
        }

        private static int GlowCount(GameObject prefab)
        {
            int glows = 0;
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
            {
                glows += GlowLevels.IsGlowPart(t.name) ? 1 : 0;
            }

            return glows;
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
                Assert.AreEqual(ModelImporterAnimationType.None, importer.animationType, path);
                Assert.IsFalse(importer.importAnimation, path);
                Assert.AreEqual(ModelImporterMaterialImportMode.None, importer.materialImportMode, path);
                Assert.IsTrue(importer.bakeAxisConversion, path);
            }
        }

        [Test]
        public void BothAtlasesImportWithTheirRoles()
        {
            foreach (string atlas in new[] { Case01Art.PropsAtlas, Case01Art.YardAtlas })
            {
                string basePath = Folder + atlas;
                var baseColor = AssetImporter.GetAtPath(basePath + "_BaseColor.png") as TextureImporter;
                if (baseColor == null)
                {
                    Assert.Ignore(basePath + " textures are not committed.");
                }

                var normal = AssetImporter.GetAtPath(basePath + "_Normal.png") as TextureImporter;
                var emission = AssetImporter.GetAtPath(basePath + "_Emission.png") as TextureImporter;
                Assert.IsNotNull(normal, basePath + "_Normal.png");
                Assert.IsNotNull(emission, basePath + "_Emission.png");
                Assert.IsTrue(baseColor.sRGBTexture, atlas);
                Assert.AreEqual(TextureImporterType.NormalMap, normal.textureType, atlas);
                Assert.IsTrue(emission.sRGBTexture, atlas);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath + "_BaseColor.png");
                Assert.IsNotNull(texture, atlas + " loads as a Texture2D");
                Assert.AreEqual(Case01Art.AtlasSize, texture.width, atlas);
                Assert.AreEqual(Case01Art.AtlasSize, texture.height, atlas);
            }

            foreach (string model in Models())
            {
                Assert.IsNull(Resources.Load<Texture2D>(Case01Art.Folder + "/" + model + "_BaseColor"),
                    model + " shares its atlas (ModelKit.FallbackAtlas = " + Case01Art.AtlasOf(model) + ")");
            }
        }

        [Test]
        public void StarHangsFromItsRingWithItsLightInside()
        {
            var prefab = Load(Case01Art.StarLantern);
            var parts = Children(prefab);
            Assert.IsTrue(parts.ContainsKey(Case01Art.StarGlow), "no " + Case01Art.StarGlow);
            Assert.Less(parts[Case01Art.StarGlow].position.magnitude, 1e-4f, "the lit paper shares the star's origin");
            Assert.AreEqual(1, GlowCount(prefab), "everything lit is one child");
            var box = MeshBounds(prefab);
            Assert.That(box.max.y, Is.InRange(-0.01f, 0.02f), "the origin is the top of the hang ring");
            Assert.That(box.size.x, Is.InRange(Case01Art.StarWidth - 0.02f, Case01Art.StarWidth + 0.03f), "tip to tip");
            Assert.That(box.size.z, Is.InRange(0.08f, 0.16f), "two faceted faces and the band");
            Assert.That(box.center.x, Is.EqualTo(0f).Within(0.02f), "hangs plumb");
            Assert.That(-Case01Art.StarDropToCentre, Is.InRange(box.min.y + 0.1f, box.max.y - 0.15f), "its light is inside");
            Assert.That(Triangles(prefab), Is.InRange(300L, 2000L), "phone budget");
        }

        [Test]
        public void StringHasFiveLanternsEachWithItsNestedLitPaper()
        {
            var prefab = Load(Case01Art.LanternString);
            var parts = Children(prefab);
            float previous = float.NegativeInfinity;
            for (int n = 1; n <= Case01Art.StringLanternCount; n++)
            {
                string lantern = Case01Art.StringLantern(n);
                string glow = Case01Art.StringGlow(n);
                Assert.IsTrue(parts.ContainsKey(lantern), lantern);
                Assert.IsTrue(parts.ContainsKey(glow), glow);
                Assert.AreSame(parts[lantern], parts[glow].parent, glow + " is nested under " + lantern + " (hide it = unlit)");
                Assert.Greater(parts[lantern].position.x, previous, lantern + ": left to right seen from the front");
                previous = parts[lantern].position.x;
                var paper = MeshBounds(parts[glow].gameObject, false);
                var unlit = MeshBounds(parts[lantern].gameObject, false);
                Assert.GreaterOrEqual(paper.size.x, unlit.size.x * 0.95f, glow + " covers the unlit paper");
                Assert.Less(paper.max.y, parts[lantern].position.y, glow + " hangs under its hang point");
            }

            Assert.AreEqual(Case01Art.StringLanternCount, GlowCount(prefab));
            var big = MeshBounds(parts[Case01Art.StringGlow(Case01Art.StringBigLantern)].gameObject, false);
            var small = MeshBounds(parts[Case01Art.StringGlow(1)].gameObject, false);
            Assert.Greater(big.size.y, small.size.y + 0.02f, "the middle one is the big lantern");
            var box = MeshBounds(prefab);
            Assert.That(box.size.x, Is.InRange(2f * Case01Art.StringHalfSpan, 2f * Case01Art.StringHalfSpan + 0.12f), "hook to hook");
            Assert.That(box.min.y, Is.InRange(-Case01Art.StringLowest - 0.02f, -Case01Art.StringLowest + 0.02f), "the lowest tassel");
            Assert.That(box.max.y, Is.InRange(0.02f, 0.08f), "the screw hooks over the cord's ends");
            Assert.That(Triangles(prefab), Is.InRange(2000L, 5000L), "props: 0.5-5k triangles");
        }

        [Test]
        public void BadgeHasItsStepsAndFacesFront()
        {
            var prefab = Load(Case01Art.DetectiveBadge);
            var parts = Children(prefab);
            foreach (string step in Case01Art.BadgeSteps)
            {
                Assert.IsTrue(parts.ContainsKey(step), step);
                Assert.Less(parts[step].position.magnitude, 1e-4f, step + " shares the badge's origin");
            }

            Assert.AreEqual(0, GlowCount(prefab), "felt and thread, nothing lit");
            var felt = MeshBounds(prefab, false);
            Assert.That(felt.size.x, Is.InRange(Case01Art.BadgeDiameter - 0.005f, Case01Art.BadgeDiameter + 0.01f), "across");
            Assert.That(felt.min.z, Is.InRange(-0.012f, -0.004f), "the felt stands out in front (-Z) of its pinned back");
            Assert.LessOrEqual(felt.max.z, 0.006f, "only the pin is behind the origin");
            var ribbon = MeshBounds(parts["BadgeRibbon"].gameObject, false);
            Assert.Less(ribbon.min.y, felt.min.y, "the ribbon's tails hang under the disc");
            Assert.That(Triangles(prefab), Is.InRange(300L, 1500L));
        }

        [Test]
        public void JunesPapersAreTheirSizeAndTheDrawingIsLitPaint()
        {
            var paper = MeshBounds(Load(Case01Art.JuneStarPaper));
            Assert.AreEqual(Case01Art.StarPaperWidth, paper.size.x, 0.01f);
            Assert.AreEqual(Case01Art.StarPaperHeight, paper.size.y, 0.01f);
            var drawing = Load(Case01Art.JuneOldDrawing);
            Assert.IsTrue(Children(drawing).ContainsKey(Case01Art.DrawingGlow), Case01Art.DrawingGlow);
            var box = MeshBounds(drawing);
            Assert.AreEqual(Case01Art.DrawingWidth, box.size.x, 0.01f);
            Assert.AreEqual(Case01Art.DrawingHeight, box.size.y, 0.01f);
            var scrap = MeshBounds(Load(Case01Art.OrangeScrap));
            Assert.That(scrap.size.x, Is.InRange(Case01Art.ScrapLength - 0.04f, Case01Art.ScrapLength + 0.03f), "a scrap, not a sheet");
            Assert.That(scrap.min.y, Is.InRange(-0.002f, 0.006f), "lies on the ground");
            Assert.Less(scrap.size.y, 0.03f, "flat");
        }

        [Test]
        public void WindowHatPeeksOverTheSillAndDucksUnderIt()
        {
            var card = Object.Instantiate(Load(Case01Art.WindowLampCard));
            try
            {
                var parts = Children(card);
                Assert.IsTrue(parts.ContainsKey(Case01Art.WindowLampGlow), Case01Art.WindowLampGlow);
                Assert.IsTrue(parts.ContainsKey(Case01Art.WindowHat), Case01Art.WindowHat);
                var hat = parts[Case01Art.WindowHat];
                float sill = -Case01Art.WindowSillTop;
                Assert.Greater(MeshBounds(hat.gameObject).max.y, sill + 0.2f, "the hat's cone peeks over the sill");
                Assert.Less(MeshBounds(card, false).max.y, 0.0f, "the sill and its silhouettes stay in the lower half");
                hat.position += Vector3.down * Case01Art.WindowHatDuck;
                Assert.Less(MeshBounds(hat.gameObject).max.y, sill, "ducked, it is wholly under the sill's top");
                var box = MeshBounds(card);
                Assert.Less(Mathf.Max(-box.min.x, box.max.x), 0.58f, "inside the round window's pane");
            }
            finally
            {
                Object.DestroyImmediate(card);
            }
        }

        [Test]
        public void GateLeafSwingsIntoTheYardByTheDocumentedTurnWithBothLatchesOnIt()
        {
            var gate = Object.Instantiate(Load(Case01Art.SideGate));
            try
            {
                var parts = Children(gate);
                var leaf = parts[Case01Art.GateLeaf];
                Assert.AreEqual(Case01Art.GateHingeX, leaf.position.x, 0.01f, "pivot on the hinge axis");
                Assert.AreEqual(0f, leaf.position.y, 0.01f, "the hinge axis stands on the ground");
                foreach (string latch in new[] { Case01Art.GateLatch, Case01Art.GateLatchUp })
                {
                    Assert.IsTrue(parts.ContainsKey(latch), latch);
                    Assert.AreSame(leaf, parts[latch].parent, latch + " rides on the leaf");
                }

                var down = MeshBounds(parts[Case01Art.GateLatch].gameObject);
                var up = MeshBounds(parts[Case01Art.GateLatchUp].gameObject);
                Assert.Greater(up.max.y, down.max.y + 0.05f, "lifted, the latch's thumb stands up");
                Assert.Less(down.min.x, -Case01Art.GateOpening * 0.5f + 0.02f, "down, it reaches the keeper on the -X post");
                var posts = MeshBounds(gate, false);
                Assert.AreEqual(Case01Art.GateWidth + 0.04f, posts.size.x, 0.02f, "over both posts and their caps");
                Assert.That(posts.max.y, Is.InRange(Case01Art.GatePostHeight, Case01Art.GatePostHeight + 0.2f), "the finials");
                Vector3 shut = MeshBounds(leaf.gameObject, false).center;
                Assert.Less(shut.x, leaf.position.x - 0.3f, "shut, the leaf spans the opening");
                leaf.localRotation *= Quaternion.AngleAxis(Case01Art.GateOpenDegrees, Vector3.forward);
                Vector3 open = MeshBounds(leaf.gameObject, false).center;
                Assert.Greater(open.z - shut.z, 0.3f, "open, it swings into the yard (+Z), away from the street");
                Assert.AreEqual(shut.y, open.y, 0.01f, "about the upright hinge");
                Assert.That(Triangles(gate), Is.InRange(500L, 3000L));
            }
            finally
            {
                Object.DestroyImmediate(gate);
            }
        }

        [Test]
        public void HedgeBedAndPrintsHaveTheirSizes()
        {
            var hedge = MeshBounds(Load(Case01Art.SidePassageHedge));
            Assert.That(hedge.size.x, Is.InRange(Case01Art.HedgeLength, Case01Art.HedgeLength + 0.2f), "the module, its end leaves tucking round");
            Assert.That(hedge.max.y, Is.InRange(Case01Art.HedgeHeight, Case01Art.HedgeHeight + 0.35f), "the street hedge's height with its top leaves");
            var bed = MeshBounds(Load(Case01Art.PumpkinBed));
            Assert.AreEqual(Case01Art.BedWidth, bed.size.x, 0.05f);
            Assert.AreEqual(Case01Art.BedDepth, bed.size.z, 0.08f, "the edging (a leaf or two hang over it)");
            Assert.Less(bed.max.y, 0.6f, "low pumpkins: Pip sees over the bed");
            var prints = MeshBounds(Load(Case01Art.PointyPrints));
            var boot = MeshBounds(Load(Case01Art.PipBootPrint));
            float pointyLength = prints.size.z - 2f * Case01Art.PrintStep;
            Assert.AreEqual(Case01Art.PointyLength + 0.03f, pointyLength, 0.03f, "one print with its rim");
            Assert.Less(pointyLength, boot.size.z - 0.03f, "each print is shorter than Pip's boot");
            Assert.AreEqual(Case01Art.BootLength + 0.03f, boot.size.z, 0.03f, "Pip's sole with its rim");
            foreach (var box in new[] { prints, boot })
            {
                Assert.That(box.min.y, Is.InRange(-0.002f, 0.002f), "pressed into the soil's surface");
                Assert.Less(box.max.y, 0.01f, "a decal, a few millimetres of relief");
            }

            Assert.That(Triangles(Load(Case01Art.SidePassageHedge)), Is.InRange(1000L, 3000L));
            Assert.That(Triangles(Load(Case01Art.PumpkinBed)), Is.InRange(800L, 3000L));
            Assert.Less(Triangles(Load(Case01Art.PointyPrints)) + Triangles(Load(Case01Art.PipBootPrint)), 1000L);
        }
    }
}
