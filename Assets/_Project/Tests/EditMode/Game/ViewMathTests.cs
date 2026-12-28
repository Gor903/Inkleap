using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;

namespace Inkleap.Tests.Game
{
    public class ViewMathTests
    {
        const double Tolerance = 1e-6;
        static readonly ViewTuning View = new ViewTuning();

        [Test]
        public void Camera_KeepsPipThreeAndAHalfBeatsFromTheLeftEdge()
        {
            Assert.AreEqual(6.5, ViewMath.CameraX(10, View), Tolerance);
        }

        [Test]
        public void Lift_StartsAboveTheLowMarkAndStopsAtTheHighOne()
        {
            Assert.AreEqual(0, ViewMath.Lift(1.0, View), Tolerance);
            Assert.AreEqual(1.5, ViewMath.Lift(4.0, View), Tolerance);
            Assert.AreEqual(3.5, ViewMath.Lift(10.0, View), Tolerance);
        }

        [Test]
        public void Ortho_ShowsThirteenBeatsWithTheGroundAtSeventyFourPercentDown()
        {
            float aspect = 13f / 6f;
            Assert.AreEqual(3.0, ViewMath.OrthoSize(View, aspect), Tolerance);
            Assert.AreEqual(1.44, ViewMath.CentreY(View, aspect, 0), Tolerance);
            Assert.AreEqual(2.44, ViewMath.CentreY(View, aspect, 1), Tolerance);
        }

        [Test]
        public void Window_SpansTheViewPlusTwoBeatsEachSide()
        {
            var w = ViewMath.Window(6.5, View);
            Assert.AreEqual(4.5, w.A, Tolerance);
            Assert.AreEqual(21.5, w.B, Tolerance);
            Assert.IsTrue(ViewMath.Visible(new BeatSpan(21.5, 22), w));
            Assert.IsTrue(ViewMath.Visible(new BeatSpan(3, 4.5), w));
            Assert.IsFalse(ViewMath.Visible(new BeatSpan(21.6, 22), w));
            Assert.IsFalse(ViewMath.Visible(new BeatSpan(3, 4.4), w));
        }

        [Test]
        public void Extent_CoversWhatEachKindDraws()
        {
            AssertSpan(12, 12.5, ViewMath.Extent(new Element(ElementKind.Thorn, 12, 0, 0)));
            AssertSpan(5, 7, ViewMath.Extent(new Element(ElementKind.Gap, 5, 2, 0)));
            AssertSpan(7, 9, ViewMath.Extent(new Element(ElementKind.Lotus, 8, 0, 0)));
            AssertSpan(30, 34, ViewMath.Extent(new Element(ElementKind.Fog, 30, 4, 0)));
            AssertSpan(19.7, 20.3, ViewMath.Extent(new Element(ElementKind.Blossom, 20, 1.75, 0)));
        }

        [Test]
        public void GroundSpans_RunBetweenMergedGapsFromBeforeTheStartToPastTheEnd()
        {
            var els = new[]
            {
                new Element(ElementKind.Gap, 10, 2, 0),
                new Element(ElementKind.Thorn, 15, 0, 0),
                new Element(ElementKind.Gap, 11, 3, 0),
                new Element(ElementKind.Gap, 20, 1, 0),
            };
            var spans = ViewMath.GroundSpans(els, 30);
            Assert.AreEqual(3, spans.Count);
            AssertSpan(-50, 10, spans[0]);
            AssertSpan(14, 20, spans[1]);
            AssertSpan(21, 70, spans[2]);
        }

        [Test]
        public void TickOrigin_IsTheFirstBarLineInTheSpan_SoLongTicksFallOnTheBar()
        {
            Assert.AreEqual(-48, ViewMath.TickOrigin(-50, 12), Tolerance);
            Assert.AreEqual(32, ViewMath.TickOrigin(28.8, 42), Tolerance);
            Assert.AreEqual(8, ViewMath.TickOrigin(8, 20), Tolerance);
            Assert.AreEqual(29, ViewMath.TickOrigin(29, 31.5), Tolerance, "no bar line inside: start of the span");
        }

        [Test]
        public void MaxConcurrent_CountsTheMostItemsOneWindowCanHold()
        {
            var items = new[] { new BeatSpan(0, 1), new BeatSpan(3, 4), new BeatSpan(30, 31) };
            Assert.AreEqual(2, ViewMath.MaxConcurrent(items, View));
            var crowded = new[] { new BeatSpan(0, 1), new BeatSpan(16, 17), new BeatSpan(18, 19) };
            Assert.AreEqual(3, ViewMath.MaxConcurrent(crowded, View));
        }

        [Test]
        public void Plank_ShakesHalfABeatBeforeItFallsThenDropsForPointEight()
        {
            Assert.AreEqual(PlankPhase.Solid, ViewMath.Plank(10, 9, View, out _));
            Assert.AreEqual(PlankPhase.Shake, ViewMath.Plank(10, 9.75, View, out double shake));
            Assert.AreEqual(0.25, shake, Tolerance);
            Assert.AreEqual(PlankPhase.Drop, ViewMath.Plank(10, 10.4, View, out double drop));
            Assert.AreEqual(0.5, drop, Tolerance);
            Assert.AreEqual(PlankPhase.Gone, ViewMath.Plank(10, 11, View, out _));
            Assert.AreEqual(PlankPhase.Solid, ViewMath.Plank(1e9, 500, View, out _));
        }

        [Test]
        public void Stamp_FallsEasedHoldsLowForThePressThenRises()
        {
            Assert.AreEqual(2.6, ViewMath.StampBottom(10, 5, View, 1), Tolerance);
            Assert.AreEqual(2.6, ViewMath.StampBottom(10, 9.65, View, 1), Tolerance);
            Assert.AreEqual(2.2, ViewMath.StampBottom(10, 9.825, View, 1), Tolerance);
            Assert.AreEqual(1.0, ViewMath.StampBottom(10, 10.5, View, 1), Tolerance);
            Assert.AreEqual(1.8, ViewMath.StampBottom(10, 11.3, View, 1), Tolerance);
            Assert.AreEqual(2.6, ViewMath.StampBottom(10, 12, View, 1), Tolerance);
        }

        [Test]
        public void StampShadow_DarkensAsThePressNears()
        {
            Assert.AreEqual(View.stampShadowMin, ViewMath.StampShadowAlpha(10, 5, View), Tolerance);
            Assert.AreEqual(View.stampShadowMax, ViewMath.StampShadowAlpha(10, 10, View), Tolerance);
            Assert.AreEqual((View.stampShadowMin + View.stampShadowMax) / 2, ViewMath.StampShadowAlpha(10, 11, View), Tolerance);
        }

        static void AssertSpan(double a, double b, BeatSpan s)
        {
            Assert.AreEqual(a, s.A, Tolerance, "start");
            Assert.AreEqual(b, s.B, Tolerance, "end");
        }
    }
}
