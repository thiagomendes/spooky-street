using System.IO;
using NUnit.Framework;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.EditorTools;
using UnityEditor;
using UnityEngine;

namespace SpookyStreet.Tests.Project
{
    /// <summary>
    /// The neighbours' shadow atlas (tools/blender/env/door_shadows.py, <see cref="DoorShadows"/>) as Unity imports it: a
    /// linear mask under the model import rules (a 2D texture, mipmaps, clamped, ASTC 6x6 on iOS) at its full 1024 by 2048,
    /// loadable from Resources; and in the source PNG every neighbour's every walk frame holds a solid head and body where
    /// Core puts them, soft at the edge, with empty gutters so no tile bleeds into the next.
    /// </summary>
    public class DoorShadowArtImportTests
    {
        [Test]
        public void TheAtlasImportsAsALinearMipmappedMaskAtFullSize()
        {
            string path = DoorShadows.AssetPath;
            Assert.IsTrue(ModelImportRules.IsGameModelPath(path), "under the model import rules");
            Assert.IsFalse(ModelImportRules.IsColorTexture(path), "a _Mask is linear data");
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.IsNotNull(importer, path + " has no texture importer");
            Assert.AreEqual(TextureImporterType.Default, importer.textureType);
            Assert.AreEqual(TextureImporterShape.Texture2D, importer.textureShape);
            Assert.IsFalse(importer.sRGBTexture);
            Assert.IsTrue(importer.mipmapEnabled);
            Assert.AreEqual(TextureWrapMode.Clamp, importer.wrapMode);
            Assert.GreaterOrEqual(importer.maxTextureSize, DoorShadows.AtlasHeight);
            var ios = importer.GetPlatformTextureSettings(ModelImportRules.IosPlatform);
            Assert.IsTrue(ios.overridden, "iOS override");
            Assert.AreEqual(TextureImporterFormat.ASTC_6x6, ios.format, "iOS format (keeps alpha)");

            var texture = Resources.Load<Texture2D>(DoorShadows.ResourcePath);
            Assert.IsNotNull(texture, "Resources/" + DoorShadows.ResourcePath);
            Assert.AreEqual(DoorShadows.AtlasWidth, texture.width);
            Assert.AreEqual(DoorShadows.AtlasHeight, texture.height);
        }

        [Test]
        public void EveryNeighbourWalksInEveryFrameWithEmptyGutters()
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(source.LoadImage(File.ReadAllBytes(DoorShadows.AssetPath)));
                Assert.AreEqual(DoorShadows.AtlasWidth, source.width);
                Assert.AreEqual(DoorShadows.AtlasHeight, source.height);
                float pxPerMetreX = DoorShadows.TileWidth / DoorShadows.TileMetresWide;
                float pxPerMetreY = DoorShadows.TileHeight / DoorShadows.TileMetresTall;
                // The root in the tile (the tile's centre stands TileAhead in front of it) and the head over the floor.
                int rootX = Mathf.RoundToInt(DoorShadows.TileWidth * 0.5f - DoorShadows.TileAhead * pxPerMetreX);
                int headY = Mathf.RoundToInt((DoorShadows.HeadHeight - DoorShadows.TileFloor) * pxPerMetreY);
                int chestY = Mathf.RoundToInt((1.3f - DoorShadows.TileFloor) * pxPerMetreY);
                for (int row = 0; row < DoorShadows.Rows.Count; row++)
                {
                    int y0 = DoorShadows.AtlasHeight - (row + 1) * DoorShadows.TileHeight; // row 0 is the PNG's top
                    for (int frame = 0; frame < DoorShadows.Frames; frame++)
                    {
                        int x0 = frame * DoorShadows.TileWidth;
                        string at = $"{DoorShadows.Rows[row]} frame {frame}";
                        float head = 0f;
                        float chest = 0f;
                        for (int dx = -6; dx <= 6; dx++)
                        {
                            head = Mathf.Max(head, source.GetPixel(x0 + rootX + dx, y0 + headY).a);
                            chest = Mathf.Max(chest, source.GetPixel(x0 + rootX + dx, y0 + chestY).a);
                        }

                        Assert.Greater(head, 0.95f, at + ": a solid head where Core puts it");
                        Assert.Greater(chest, 0.95f, at + ": a solid body");
                        for (int i = 0; i < DoorShadows.TileHeight; i += 3)
                        {
                            Assert.Less(source.GetPixel(x0, y0 + i).a, 0.01f, at + " left gutter");
                            Assert.Less(source.GetPixel(x0 + DoorShadows.TileWidth - 1, y0 + i).a, 0.01f, at + " right gutter");
                        }

                        for (int i = 0; i < DoorShadows.TileWidth; i += 3)
                        {
                            Assert.Less(source.GetPixel(x0 + i, y0 + DoorShadows.TileHeight - 1).a, 0.01f, at + " top gutter");
                            Assert.Less(source.GetPixel(x0 + i, y0).a, 0.01f, at + " bottom gutter");
                        }

                        // Soft at the edge (the frosted glass), never a hard cut-out: some pixels between clear and solid.
                        int soft = 0;
                        for (int x = 0; x < DoorShadows.TileWidth; x++)
                        {
                            float a = source.GetPixel(x0 + x, y0 + headY).a;
                            soft += a > 0.1f && a < 0.9f ? 1 : 0;
                        }

                        Assert.GreaterOrEqual(soft, 4, at + ": a soft edge across the head");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(source);
            }
        }
    }
}
