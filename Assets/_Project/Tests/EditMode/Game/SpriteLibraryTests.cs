using System;
using System.IO;
using System.Reflection;
using Inkleap.Game;
using NUnit.Framework;
using UnityEngine;

namespace Inkleap.Tests.Game
{
    public class SpriteLibraryTests
    {
        SpriteLibrary library;
        Texture2D texture;

        [SetUp]
        public void SetUp()
        {
            library = ScriptableObject.CreateInstance<SpriteLibrary>();
            texture = new Texture2D(4, 4);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(library);
            UnityEngine.Object.DestroyImmediate(texture);
        }

        [Test]
        public void MissingKey_FallsBackToAOnePixelWhiteSpriteTintedFromThePalette()
        {
            Sprite sprite = library.Get(SpriteKeys.Blossom, out Color tint);
            Assert.IsNotNull(sprite);
            Assert.AreEqual(1f, sprite.rect.width);
            Assert.AreEqual(1f, sprite.rect.height);
            Assert.AreEqual(Color.white, sprite.texture.GetPixel(0, 0));
            Assert.AreEqual(Palette.Red, tint);
            library.Get(SpriteKeys.Paper, out Color paper);
            Assert.AreEqual(Palette.Paper, paper);
        }

        [Test]
        public void KnownKey_ReturnsItsSpriteUntinted()
        {
            var thorn = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            library.Set(SpriteKeys.Thorn0, thorn);
            Sprite got = library.Get(SpriteKeys.Thorn0, out Color tint);
            Assert.AreSame(thorn, got);
            Assert.AreEqual(Color.white, tint);
            UnityEngine.Object.DestroyImmediate(thorn);
        }

        [Test]
        public void Fallback_IsSharedAcrossKeys()
        {
            Assert.AreSame(library.Get(SpriteKeys.Pip, out _), library.Get(SpriteKeys.StoneTile, out _));
        }

        [Serializable]
        class Manifest
        {
            public ManifestSprite[] sprites;
        }

        [Serializable]
        class ManifestSprite
        {
            public string name;
        }

        [Test]
        public void EveryKey_IsASpriteInTheArtManifest()
        {
            string path = Path.Combine(Application.dataPath, "_Project", "Art", "art-manifest.json");
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (var s in manifest.sprites) names.Add(s.name);
            int keys = 0;
            foreach (var f in typeof(SpriteKeys).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!f.IsLiteral || f.FieldType != typeof(string)) continue;
                keys++;
                string key = (string)f.GetRawConstantValue();
                Assert.IsTrue(names.Contains(key), $"SpriteKeys.{f.Name} = '{key}' is not in the art manifest");
            }
            Assert.Greater(keys, 0);
        }
    }
}
