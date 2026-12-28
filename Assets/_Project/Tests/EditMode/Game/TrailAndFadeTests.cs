using System.IO;
using Inkleap.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Inkleap.Tests.Game
{
    // Concept ink.trail: Pip red at the head fading into the trail's own ink, alpha 230 down to 60; the death fade eases paper in.
    public class TrailAndFadeTests
    {
        const float Tolerance = 1e-3f;
        const float ConceptHeadAlpha = 230f / 255f;
        const float ConceptTailAlpha = 60f / 255f;
        const int Steps = 24;

        static void AssertRgb(Color want, Color got, string what)
        {
            Assert.AreEqual(want.r, got.r, Tolerance, what + " r");
            Assert.AreEqual(want.g, got.g, Tolerance, what + " g");
            Assert.AreEqual(want.b, got.b, Tolerance, what + " b");
        }

        [Test]
        public void TrailHead_IsPipRed_AndAlphaFallsTowardTheTail([Values(0, 1, 4)] int trail)
        {
            Color tint = Palette.TrailTint(trail);
            Color head = ViewMath.TrailColour(tint, 0f);
            AssertRgb(Palette.Red, head, "head");
            Assert.AreEqual(ConceptHeadAlpha, head.a, Tolerance);
            float last = head.a;
            for (int i = 1; i <= Steps; i++)
            {
                float a = ViewMath.TrailColour(tint, (float)i / Steps).a;
                Assert.Less(a, last, "alpha at step " + i);
                last = a;
            }
            Color tail = ViewMath.TrailColour(tint, 1f);
            AssertRgb(tint, tail, "tail");
            Assert.AreEqual(ConceptTailAlpha, tail.a, Tolerance);
        }

        [Test]
        public void TrailSamples_ByDistanceTravelled_SoAStraightBounceUpStillLeavesDots()
        {
            const float spacing = 0.125f;
            Assert.IsTrue(ViewMath.TrailSampleDue(Vector2.zero, new Vector2(0f, 0.2f), spacing), "straight up");
            Assert.IsTrue(ViewMath.TrailSampleDue(Vector2.zero, new Vector2(0.13f, 0f), spacing), "along the ground");
            Assert.IsFalse(ViewMath.TrailSampleDue(Vector2.zero, new Vector2(0.05f, 0.05f), spacing), "too close");
        }

        [Test]
        public void TrailDotArt_IsWhite_SoTheColourIsNotDarkenedByTheTint()
        {
            var sprites = AssetDatabase.LoadAssetAtPath<SpriteLibrary>("Assets/_Project/Config/SpriteLibrary.asset");
            Sprite dot = sprites.Get(SpriteKeys.TrailDot, out _);
            string path = Path.Combine(Application.dataPath, "..", AssetDatabase.GetAssetPath(dot.texture));
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(path));
            Color centre = tex.GetPixel(tex.width / 2, tex.height / 2);
            Object.DestroyImmediate(tex);
            AssertRgb(Color.white, centre, "dot centre");
        }

        [Test]
        public void DeathFade_EasesFromClearToItsAlphaOverTheFadeSeconds()
        {
            const float seconds = 0.3f, max = 0.7f;
            Assert.AreEqual(0f, ViewMath.DeathFade(0, seconds, max), Tolerance);
            Assert.AreEqual(0f, ViewMath.DeathFade(-1, seconds, max), Tolerance);
            float last = 0f;
            for (int i = 1; i <= Steps; i++)
            {
                float a = ViewMath.DeathFade(seconds * i / Steps, seconds, max);
                Assert.Greater(a, last, "step " + i);
                last = a;
            }
            Assert.AreEqual(max, last, Tolerance);
            Assert.AreEqual(max, ViewMath.DeathFade(5, seconds, max), Tolerance);
            Assert.Less(ViewMath.DeathFade(seconds / 4, seconds, max), max / 4, "eases in rather than jumping");
        }
    }
}
