using Inkleap.Game;
using NUnit.Framework;
using UnityEngine;

namespace Inkleap.Tests.Game
{
    public class SpritePartTests
    {
        const float Tolerance = 1e-4f;

        GameConfig config;
        SpriteLibrary sprites;
        Texture2D texture;
        Sprite strip;
        GameObject host;
        ViewContext ctx;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            sprites = ScriptableObject.CreateInstance<SpriteLibrary>();
            texture = new Texture2D(8, 2);
            // A 4 x 1 unit strip whose pivot is its bottom edge, like a mountain band.
            strip = Sprite.Create(texture, new Rect(0, 0, 8, 2), new Vector2(0.5f, 0f), 2, 0, SpriteMeshType.FullRect);
            sprites.Set(SpriteKeys.MountainsNear, strip);
            sprites.Set(SpriteKeys.StampRope, strip);
            sprites.Set(SpriteKeys.Fog, strip);
            host = new GameObject("host");
            ctx = new ViewContext(sprites, null, config, host.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(strip);
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(sprites);
            Object.DestroyImmediate(config);
        }

        static Rect Drawn(SpritePart part)
        {
            var r = part.Renderer;
            Vector2 size = Vector2.Scale(r.size, part.Transform.localScale);
            Vector2 pivot = r.sprite.pivot / r.sprite.rect.size;
            Vector2 min = (Vector2)part.Transform.localPosition - Vector2.Scale(pivot, size);
            return new Rect(min, size);
        }

        [Test]
        public void TiledAlongX_ScalesOneTileToTheHeightSoItNeverRepeatsUpward()
        {
            var part = new SpritePart(ctx, host.transform, SpriteKeys.MountainsNear, 0, SpritePart.Tiling.X);
            part.Place(-10f, 0f, 20f, 3f);
            Assert.AreEqual(strip.bounds.size.y, part.Renderer.size.y, Tolerance, "more than one tile tall");
            Assert.AreEqual(3f, part.Transform.localScale.x, Tolerance);
            Assert.AreEqual(3f, part.Transform.localScale.y, Tolerance);
            Rect drawn = Drawn(part);
            Assert.AreEqual(-10f, drawn.xMin, Tolerance);
            Assert.AreEqual(20f, drawn.xMax, Tolerance);
            Assert.AreEqual(0f, drawn.yMin, Tolerance);
            Assert.AreEqual(3f, drawn.yMax, Tolerance);
        }

        [Test]
        public void TiledAlongY_ScalesOneTileToTheWidthSoItNeverRepeatsSideways()
        {
            var part = new SpritePart(ctx, host.transform, SpriteKeys.StampRope, 0, SpritePart.Tiling.Y);
            part.Place(0f, 0f, 2f, 10f);
            Assert.AreEqual(strip.bounds.size.x, part.Renderer.size.x, Tolerance, "more than one tile wide");
            Rect drawn = Drawn(part);
            Assert.AreEqual(2f, drawn.width, Tolerance);
            Assert.AreEqual(10f, drawn.height, Tolerance);
            Assert.AreEqual(0f, drawn.yMin, Tolerance);
        }

        [Test]
        public void Sliced_DrawsAtTheRequestedSizeUnscaledSoTheBorderKeepsItsWidth()
        {
            var part = new SpritePart(ctx, host.transform, SpriteKeys.Fog, 0, SpritePart.Tiling.Sliced);
            part.Place(0f, -1f, 7f, 5f);
            Assert.AreEqual(SpriteDrawMode.Sliced, part.Renderer.drawMode);
            Assert.AreEqual(Vector3.one, part.Transform.localScale);
            Assert.AreEqual(new Vector2(7f, 6f), part.Renderer.size);
            Rect drawn = Drawn(part);
            Assert.AreEqual(0f, drawn.xMin, Tolerance);
            Assert.AreEqual(-1f, drawn.yMin, Tolerance);
        }
    
        [Test]
        public void Sliced_WithASliceScale_DrawsItsBorderThatManyTimesWiderAtTheSameSize()
        {
            var part = new SpritePart(ctx, host.transform, SpriteKeys.Fog, 0, SpritePart.Tiling.Sliced) { SliceScale = 2.5f };
            part.Place(0f, -1f, 7f, 5f);
            Assert.AreEqual(2.5f, part.Transform.localScale.x, Tolerance);
            Rect drawn = Drawn(part);
            Assert.AreEqual(7f, drawn.width, Tolerance);
            Assert.AreEqual(6f, drawn.height, Tolerance);
            Assert.AreEqual(0f, drawn.xMin, Tolerance);
        }
    }
}
