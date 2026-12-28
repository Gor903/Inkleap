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
            Object.DestroyImmediate(library);
            Object.DestroyImmediate(texture);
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
            library.Set(SpriteKeys.Thorn, thorn);
            Sprite got = library.Get(SpriteKeys.Thorn, out Color tint);
            Assert.AreSame(thorn, got);
            Assert.AreEqual(Color.white, tint);
            Object.DestroyImmediate(thorn);
        }

        [Test]
        public void Fallback_IsSharedAcrossKeys()
        {
            Assert.AreSame(library.Get(SpriteKeys.Pip, out _), library.Get(SpriteKeys.Stone, out _));
        }
    }
}
