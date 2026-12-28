using System;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Inkleap.Tests.Assets
{
    public class ArtImportTests
    {
        const string ArtDir = "Assets/_Project/Art/";
        const int PixelsPerUnit = 256;
        const float PivotTolerance = 0.001f;

        [Serializable]
        class EntryDto
        {
            public string name;
            public string path;
            public int width;
            public int height;
            public float[] pivot;
            public string tile;
            public int[] border;
        }

        [Serializable]
        class ManifestDto
        {
            public int ppu;
            public EntryDto[] sprites;
        }

        static ManifestDto Manifest() =>
            JsonUtility.FromJson<ManifestDto>(File.ReadAllText(Path.Combine(Application.dataPath, "_Project", "Art", "art-manifest.json")));

        static EntryDto[] Entries() => Manifest().sprites;

        [Test]
        public void ManifestIsAt256PixelsPerUnitAndListsSprites()
        {
            var m = Manifest();
            Assert.AreEqual(PixelsPerUnit, m.ppu);
            Assert.GreaterOrEqual(m.sprites.Length, 60);
        }

        [Test]
        public void EverySpriteImportsAtItsSizePivotAndPpu()
        {
            foreach (var e in Entries())
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + e.path);
                Assert.IsNotNull(sprite, e.name);
                Assert.AreEqual(PixelsPerUnit, sprite.pixelsPerUnit, e.name);
                Assert.AreEqual(e.width, (int)sprite.rect.width, e.name);
                Assert.AreEqual(e.height, (int)sprite.rect.height, e.name);
                Assert.AreEqual(e.pivot[0], sprite.pivot.x / e.width, PivotTolerance, e.name);
                Assert.AreEqual(e.pivot[1], sprite.pivot.y / e.height, PivotTolerance, e.name);
            }
        }

        [Test]
        public void ImporterSettingsSuitFlatInkSprites()
        {
            foreach (var e in Entries())
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(ArtDir + e.path);
                Assert.AreEqual(TextureImporterType.Sprite, imp.textureType, e.name);
                Assert.AreEqual(SpriteImportMode.Single, imp.spriteImportMode, e.name);
                Assert.IsFalse(imp.mipmapEnabled, e.name);
                Assert.IsFalse(imp.isReadable, e.name);
                Assert.IsTrue(imp.alphaIsTransparency, e.name);
                Assert.AreEqual(FilterMode.Bilinear, imp.filterMode, e.name);
            }
        }

        [Test]
        public void TilesRepeatOnTheirAxesAndNothingElseDoes()
        {
            foreach (var e in Entries())
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(ArtDir + e.path);
                Assert.AreEqual(e.tile.Contains("x") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, imp.wrapModeU, e.name);
                Assert.AreEqual(e.tile.Contains("y") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, imp.wrapModeV, e.name);
                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                if (e.tile != "" || e.border[0] + e.border[2] + e.border[1] + e.border[3] > 0)
                    Assert.AreEqual(SpriteMeshType.FullRect, settings.spriteMeshType, e.name);
            }
        }

        [Test]
        public void NineSliceBordersCarryOver()
        {
            foreach (var e in Entries())
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(ArtDir + e.path);
                Assert.AreEqual(new Vector4(e.border[0], e.border[1], e.border[2], e.border[3]), imp.spriteBorder, e.name);
            }
        }

        [Test]
        public void TheFourFontsAreImported()
        {
            foreach (var f in new[] { "NotoSerifDisplay-Black", "NotoSerifDisplay-Regular", "NotoSans-Medium", "NotoSans-Bold" })
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Font>($"Assets/_Project/Fonts/{f}.ttf"), f);
        }
    }
}
