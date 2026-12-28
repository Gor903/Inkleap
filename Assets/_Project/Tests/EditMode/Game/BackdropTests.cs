using System.IO;
using Inkleap.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Inkleap.Tests.Game
{
    // The backdrop against concept scene.py: soft hills between about a quarter and three fifths down, fill to the ground, mist on the horizon.
    public class BackdropTests
    {
        const string LibraryPath = "Assets/_Project/Config/SpriteLibrary.asset";
        const float Aspect = 1560f / 720f;
        const float Tolerance = 1e-4f;
        const float RidgeTop = 0.25f;
        const float RidgeBottom = 0.62f;
        const float MistLow = 0.2f;
        const float MistHigh = 0.9f;
        const int ColumnStep = 16;

        GameConfig config;
        GameObject host;
        ParallaxBackdrop backdrop;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            var sprites = AssetDatabase.LoadAssetAtPath<SpriteLibrary>(LibraryPath);
            Assert.IsNotNull(sprites, "no sprite library");
            host = new GameObject("Backdrop");
            backdrop = host.AddComponent<ParallaxBackdrop>();
            backdrop.Setup(new ViewContext(sprites, null, config, host.transform));
            backdrop.Sync(0, 0, Aspect);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(config);
        }

        static Rect Drawn(SpritePart part)
        {
            var r = part.Renderer;
            Vector2 size = Vector2.Scale(r.size, part.Transform.localScale);
            Vector2 pivot = r.sprite.pivot / r.sprite.rect.size;
            Vector2 min = (Vector2)part.Transform.position - Vector2.Scale(pivot, size);
            return new Rect(min, size);
        }

        // Screen fraction from the top for a world y, with the camera where the run puts it.
        float FromTop(float y)
        {
            float h = ViewMath.ViewHeight(config.view, Aspect);
            float top = ViewMath.CentreY(config.view, Aspect, 0) + h / 2f;
            return (top - y) / h;
        }

        // The top of the wash in each column, as a fraction of the sprite's height from its bottom.
        static float[] Ridge(Sprite sprite)
        {
            string path = Path.Combine(Application.dataPath, "..", AssetDatabase.GetAssetPath(sprite.texture));
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(path));
            int w = tex.width, h = tex.height;
            float max = 0f;
            for (int y = 0; y < h; y++) max = Mathf.Max(max, tex.GetPixel(w / 2, y).a);
            var ridge = new float[w / ColumnStep];
            for (int i = 0; i < ridge.Length; i++)
            {
                int y = h - 1;
                while (y > 0 && tex.GetPixel(i * ColumnStep, y).a < max / 2f) y--;
                ridge[i] = (y + 1f) / h;
            }
            Object.DestroyImmediate(tex);
            return ridge;
        }

        [Test]
        public void EveryBand_IsOneTileTallSoItsFlatFillNeverShowsAboveTheRidge()
        {
            for (int i = 0; i < backdrop.LayerCount; i++)
            {
                var r = backdrop.Layer(i).Renderer;
                Assert.AreEqual(r.sprite.bounds.size.y, r.size.y, Tolerance, SpriteKeys.Mountains[i]);
            }
            Assert.AreEqual(backdrop.Mist.Renderer.sprite.bounds.size.y, backdrop.Mist.Renderer.size.y, Tolerance, "mist");
        }

        [Test]
        public void Ridges_SitBetweenAQuarterAndThreeFifthsDown_FarAboveNear_WithTheFillDownToTheGround()
        {
            float behind = float.MinValue;
            for (int i = 0; i < backdrop.LayerCount; i++)
            {
                var part = backdrop.Layer(i);
                Rect band = Drawn(part);
                string name = SpriteKeys.Mountains[i];
                Assert.LessOrEqual(band.yMin, 0f + Tolerance, name + " fill stops above the ground");
                float sum = 0f;
                foreach (float f in Ridge(part.Renderer.sprite))
                {
                    float down = FromTop(band.yMin + f * band.height);
                    Assert.That(down, Is.InRange(RidgeTop, RidgeBottom), name);
                    sum += down;
                }
                Assert.Greater(sum, behind, name + " is not lower than the layer behind it");
                behind = sum;
            }
        }

        [Test]
        public void Mist_LiesOnTheHorizonJustAboveTheGround_InFrontOfTheHills()
        {
            Rect mist = Drawn(backdrop.Mist);
            Assert.That(mist.center.y, Is.InRange(MistLow, MistHigh));
            for (int i = 0; i < backdrop.LayerCount; i++)
                Assert.Greater(backdrop.Mist.Renderer.sortingOrder, backdrop.Layer(i).Renderer.sortingOrder);
        }
    }
}
