using System.Collections.Generic;
using NUnit.Framework;
using SpookyStreet.Core.World;
using SpookyStreet.EditorTools;
using SpookyStreet.Player;
using UnityEditor;
using UnityEngine;

namespace SpookyStreet.Tests.Project
{
    /// <summary>
    /// The season's street art kit as Unity imports it (docs/progression-art.md, <see cref="SeasonArt"/>,
    /// <see cref="LensSpotsArt"/>): props without imported materials on two shared atlases, the magnifier in Pip's left
    /// fist on her bind pose, the close-shot lens round its origin, the parcel's four states, the ribbon on the rail cap,
    /// the string segment's four lanterns with their nested lit paper, June's wave inside the round pane, and the eight
    /// finds small, unlit and with their moving parts. Missing files skip (not fail), like the other model import tests.
    /// <para>Measures are taken in the prefab's world frame (Unity axes, Y up) with the prefab at the origin.</para>
    /// </summary>
    public class SeasonArtImportTests
    {
        private const string Folder = ModelImportRules.ModelsRoot + "Season/";

        private static IEnumerable<string> Models()
        {
            foreach (var m in SeasonArt.PropsModels)
            {
                yield return m;
            }

            foreach (var spot in LensSpotsArt.All)
            {
                yield return spot.Model;
            }
        }

        private static GameObject Load(string model)
        {
            var prefab = Resources.Load<GameObject>(SeasonArt.Folder + "/" + model);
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

        /// <summary>Where a bone is in the model's frame on the bind pose (from a skinned mesh's bind pose).</summary>
        internal static Vector3 BindPosition(GameObject model, string bone)
        {
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var bones = skin.bones;
                for (int i = 0; i < bones.Length; i++)
                {
                    if (bones[i] != null && bones[i].name == bone)
                    {
                        Matrix4x4 bind = skin.transform.localToWorldMatrix * skin.sharedMesh.bindposes[i].inverse;
                        return bind.MultiplyPoint3x4(Vector3.zero);
                    }
                }
            }

            Assert.Fail("No skinned mesh of " + model.name + " uses the bone " + bone);
            return Vector3.zero;
        }

        /// <summary>The lens centre on Pip's bind pose, in her model's frame: her left from her right hand to her left on the
        /// bind pose, her forward from that and up.</summary>
        internal static Vector3 LensOnBindPose(GameObject pip)
        {
            Vector3 left = BindPosition(pip, "Hand_L") - BindPosition(pip, "Hand_R");
            left.y = 0f;
            left.Normalize();
            Vector3 forward = Vector3.Cross(Vector3.up, left);
            return forward * SeasonArt.LensRestForward + left * SeasonArt.LensRestLeft + Vector3.up * SeasonArt.LensRestHeight;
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
            foreach (string atlas in new[] { SeasonArt.PropsAtlas, SeasonArt.FindsAtlas })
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
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath + "_BaseColor.png");
                Assert.IsNotNull(texture, atlas + " loads as a Texture2D");
                Assert.AreEqual(SeasonArt.AtlasSize, texture.width, atlas);
                Assert.AreEqual(SeasonArt.AtlasSize, texture.height, atlas);
            }

            foreach (string model in Models())
            {
                Assert.IsNull(Resources.Load<Texture2D>(SeasonArt.Folder + "/" + model + "_BaseColor"),
                    model + " shares its atlas");
            }
        }

        [Test]
        public void MagnifierSitsInPipsLeftFistOnTheBindPose()
        {
            var pip = Resources.Load<GameObject>(PipAvatar.ModelPath);
            if (pip == null)
            {
                Assert.Ignore("Pip.fbx is not committed.");
            }

            var magnifier = Load(SeasonArt.Magnifier);
            Assert.IsTrue(Children(pip).ContainsKey(SeasonArt.MagnifierSocket), "Pip.fbx has no " + SeasonArt.MagnifierSocket);
            Vector3 hand = BindPosition(pip, SeasonArt.MagnifierSocket);
            Vector3 lens = LensOnBindPose(pip);
            var box = MeshBounds(magnifier);
            Debug.Log($"[SeasonArtImportTests] Hand_L bind {hand:F3}; magnifier {box.min:F3}..{box.max:F3}; lens {lens:F3}");
            Assert.IsTrue(box.Contains(lens) || box.SqrDistance(lens) < 0.005f * 0.005f, "the lens centre the contract gives is in it");
            Assert.Less(box.max.y, hand.y, "under her wrist, in her fist");
            Assert.Less(box.SqrDistance(hand), 0.08f * 0.08f, "the handle is in her hand");
            Assert.That(Vector3.Distance(hand, lens), Is.InRange(0.1f, 0.2f), "the glass is ahead of her fist");
            Vector3 left = BindPosition(pip, "Hand_L") - BindPosition(pip, "Hand_R");
            Assert.Greater(Vector3.Dot(box.center - new Vector3(0f, box.center.y, 0f), left), 0f, "on her left side");
            Assert.That(Mathf.Min(box.size.x, box.size.z), Is.InRange(2f * SeasonArt.LensOuterRadius - 0.005f, 2f * SeasonArt.LensOuterRadius + 0.02f),
                "the rim across (the glass lies flat on the bind pose)");
            Assert.Less(box.size.y, 0.06f, "flat on the bind pose: the glass faces down");
            Assert.AreEqual(0, GlowCount(magnifier));
            Assert.That(Triangles(magnifier), Is.InRange(500L, 1600L));
        }

        [Test]
        public void TheCloseLensIsARingRoundItsOrigin()
        {
            var lens = Load(SeasonArt.MagnifierLens);
            var box = MeshBounds(lens);
            float outer = SeasonArt.LensCloseInnerRadius * SeasonArt.LensOuterRadius / SeasonArt.LensInnerRadius;
            Assert.AreEqual(2f * outer, box.size.x, 0.03f, "the rim across");
            Assert.AreEqual(0f, box.center.x, 0.01f, "centred on its origin");
            Assert.AreEqual(outer, box.max.y, 0.015f, "the rim's top");
            Assert.Less(box.min.y, -outer - 0.2f, "the handle hangs below");
            Assert.Less(box.size.z, 0.15f, "a thin ring facing the camera");
            Assert.AreEqual(0, GlowCount(lens));
            Assert.That(Triangles(lens), Is.InRange(400L, 1500L));
        }

        [Test]
        public void ParcelHasItsFourStates()
        {
            var parcel = Object.Instantiate(Load(SeasonArt.StarParcel));
            try
            {
                var parts = Children(parcel);
                foreach (string part in SeasonArt.ParcelParts)
                {
                    Assert.IsTrue(parts.ContainsKey(part), part);
                }

                var box = MeshBounds(parcel, false);
                Assert.AreEqual(SeasonArt.ParcelWidth, box.size.x, 0.015f, "across");
                Assert.That(box.size.z, Is.InRange(SeasonArt.ParcelDepth - 0.01f, SeasonArt.ParcelDepth + 0.05f), "deep (the tissue spills over)");
                Assert.AreEqual(0f, box.min.y, 0.006f, "stands on the mat");
                Assert.AreEqual(SeasonArt.ParcelHeight, box.max.y, 0.012f, "the box's rim");
                var lid = MeshBounds(parts[SeasonArt.ParcelLid].gameObject);
                Assert.Greater(lid.min.y, SeasonArt.ParcelHeight - 0.04f, "the lid sits on the box");
                Assert.Less(lid.max.y, SeasonArt.ParcelHeight + SeasonArt.ParcelLidHeight + 0.01f);
                var off = MeshBounds(parts[SeasonArt.ParcelLidOff].gameObject);
                Assert.Less(off.max.y, 0.06f, "the lid off lies on the mat");
                Assert.Greater(off.min.x, SeasonArt.ParcelWidth * 0.5f - 0.02f, "beside the box, not in it");
                var ribbon = MeshBounds(parts[SeasonArt.ParcelRibbon].gameObject);
                Assert.Greater(ribbon.max.y, lid.max.y + 0.02f, "its bow stands on the lid");
                var held = MeshBounds(parts[SeasonArt.ParcelMagnifier].gameObject);
                Assert.Less(Mathf.Max(Mathf.Abs(held.min.x), Mathf.Abs(held.max.x)), SeasonArt.ParcelWidth * 0.5f, "inside the box");
                Assert.That(held.center.y, Is.InRange(0.05f, SeasonArt.ParcelHeight + 0.01f), "lying in the tissue");
                Assert.AreEqual(0, GlowCount(parcel));
                Assert.That(Triangles(parcel), Is.InRange(800L, 3500L));
            }
            finally
            {
                Object.DestroyImmediate(parcel);
            }
        }

        [Test]
        public void RailRibbonSitsOnTheCap()
        {
            var ribbon = Load(SeasonArt.ParcelRailRibbon);
            var box = MeshBounds(ribbon);
            Assert.That(box.max.y, Is.InRange(0f, 0.05f), "the origin is the cap's top; the bow stands a little proud");
            Assert.That(box.min.y, Is.InRange(-0.25f, -0.04f), "the loop goes round the cap, the tails hang");
            Assert.Less(Mathf.Max(box.size.x, box.size.z), 0.3f, "a ribbon, not a banner");
            Assert.AreEqual(0, GlowCount(ribbon));
            Assert.Less(Triangles(ribbon), 600L);
        }

        [Test]
        public void SegmentHasFourLanternsEachWithItsNestedLitPaper()
        {
            var prefab = Load(SeasonArt.LanternSegment);
            var parts = Children(prefab);
            float previous = float.NegativeInfinity;
            for (int n = 1; n <= SeasonArt.SegmentLanterns; n++)
            {
                string lantern = SeasonArt.SegmentLantern(n);
                string glow = SeasonArt.SegmentGlow(n);
                Assert.IsTrue(parts.ContainsKey(lantern), lantern);
                Assert.IsTrue(parts.ContainsKey(glow), glow);
                Assert.AreSame(parts[lantern], parts[glow].parent, glow + " is nested under " + lantern + " (hide it = unlit)");
                Assert.Greater(parts[lantern].position.x, previous, lantern + ": from the near end");
                previous = parts[lantern].position.x;
                Assert.That(parts[lantern].position.y, Is.InRange(SeasonArt.SegmentCordHeight - 0.12f, SeasonArt.SegmentCordHeight + 0.02f),
                    lantern + " hangs from the cord");
                var paper = MeshBounds(parts[glow].gameObject, false);
                Assert.Less(paper.max.y, parts[lantern].position.y, glow + " hangs under its hang point");
            }

            Assert.AreEqual(SeasonArt.SegmentLanterns, GlowCount(prefab));
            var big = MeshBounds(parts[SeasonArt.SegmentGlow(SeasonArt.SegmentBigLantern)].gameObject, false);
            var small = MeshBounds(parts[SeasonArt.SegmentGlow(1)].gameObject, false);
            Assert.Greater(big.size.y, small.size.y + 0.01f, "the big lantern");
            Assert.IsTrue(parts.ContainsKey(SeasonArt.SegmentNearStake), SeasonArt.SegmentNearStake);
            var stake = MeshBounds(parts[SeasonArt.SegmentNearStake].gameObject, false);
            Assert.Less(stake.center.x, parts[SeasonArt.SegmentLantern(1)].position.x, "the near stake is at the near end");
            var box = MeshBounds(prefab);
            Assert.That(box.size.x, Is.InRange(SeasonArt.SegmentSpan, SeasonArt.SegmentSpan + 0.12f), "stake to stake");
            Assert.That(box.max.y, Is.InRange(SeasonArt.SegmentCordHeight, SeasonArt.SegmentCordHeight + 0.25f), "the crooks over the cord");
            Assert.That(box.min.y, Is.InRange(-0.1f, 0.01f), "the stakes stand in the ground");
            Assert.That(Triangles(prefab), Is.InRange(2000L, 5000L), "props: 0.5-5k triangles");
        }

        [Test]
        public void JunesWaveStaysInsideTheRoundPane()
        {
            var card = Object.Instantiate(Load(SeasonArt.JuneWindowWave));
            try
            {
                var parts = Children(card);
                Assert.IsTrue(parts.ContainsKey(SeasonArt.WaveArm), SeasonArt.WaveArm);
                var arm = parts[SeasonArt.WaveArm];
                var body = MeshBounds(card, false);
                Assert.Less(Mathf.Max(-body.min.x, body.max.x), 0.58f, "inside the round window's pane");
                Assert.Less(body.max.y, 0.25f, "June from the waist up, low in the pane");
                Assert.Greater(arm.position.x, 0.1f, "her waving arm is right of the pane's upright bar");
                float restX = MeshBounds(arm.gameObject, false).center.x;
                foreach (float angle in new[] { 0f, SeasonArt.WaveSwingDegrees })
                {
                    var rest = arm.rotation;
                    arm.RotateAround(arm.position, Vector3.forward, angle);
                    var a = MeshBounds(arm.gameObject, false);
                    for (int i = 0; i < 4; i++)
                    {
                        var corner = new Vector2((i & 1) == 0 ? a.min.x : a.max.x, (i & 2) == 0 ? a.min.y : a.max.y);
                        Assert.Less(corner.magnitude, 0.6f, $"the arm at {angle} degrees stays in the pane");
                    }

                    Assert.Greater(a.max.y, arm.position.y + 0.15f, $"the hand is up, over the shoulder, at {angle} degrees");
                    if (angle > 0f)
                    {
                        Assert.Less(a.center.x, restX - 0.02f, "swung toward the pane's middle");
                    }

                    arm.rotation = rest;
                }

                Assert.AreEqual(0, GlowCount(card), "a silhouette: the lamp card's glow stays the lamp card's");
                Assert.Less(Triangles(card), 400L);
            }
            finally
            {
                Object.DestroyImmediate(card);
            }
        }

        [Test]
        public void FindsAreSmallUnlitAndHaveTheirParts()
        {
            foreach (var spot in LensSpotsArt.All)
            {
                var prefab = Load(spot.Model);
                var parts = Children(prefab);
                foreach (string part in spot.Parts)
                {
                    Assert.IsTrue(parts.ContainsKey(part), spot.Model + " has no " + part);
                    Assert.Less(MeshBounds(parts[part].gameObject).size.magnitude, 0.08f, part + ": a tiny thing");
                }

                Assert.AreEqual(0, GlowCount(prefab), spot.Id + ": nothing lit, calm at play distance");
                var box = MeshBounds(prefab);
                Assert.Less(Mathf.Max(box.size.x, box.size.z), 0.6f, spot.Id + ": a tiny diorama");
                Assert.Less(box.max.y, 0.16f, spot.Id + ": low");
                Assert.That(Triangles(prefab), Is.InRange(150L, 3000L), spot.Id);
            }
        }
    }
}
