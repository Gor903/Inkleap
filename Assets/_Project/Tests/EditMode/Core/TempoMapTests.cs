using Inkleap.Core;
using NUnit.Framework;

namespace Inkleap.Tests.Core
{
    public class TempoMapTests
    {
        const double Tol = 1e-9;

        static TempoMap Rising() => new TempoMap(new[] { (0.0, 136.0), (48.0, 144.0), (112.0, 152.0) });

        [Test]
        public void SingleTempoIsLinear()
        {
            var map = new TempoMap(new[] { (0.0, 120.0) });
            Assert.AreEqual(2.0, map.Seconds(4), Tol);
            Assert.AreEqual(4.0, map.Beat(2.0), Tol);
            Assert.AreEqual(120.0, map.Bpm(37.5), Tol);
        }

        [Test]
        public void BpmChangesAtTheBoundaryBeat()
        {
            var map = Rising();
            Assert.AreEqual(136.0, map.Bpm(47.999), Tol);
            Assert.AreEqual(144.0, map.Bpm(48.0), Tol);
            Assert.AreEqual(152.0, map.Bpm(500.0), Tol);
        }

        [Test]
        public void SecondsAccumulateAcrossSegments()
        {
            var map = Rising();
            double firstTwo = 48 * 60.0 / 136 + 64 * 60.0 / 144;
            Assert.AreEqual(48 * 60.0 / 136, map.Seconds(48), Tol);
            Assert.AreEqual(firstTwo, map.Seconds(112), Tol);
            Assert.AreEqual(firstTwo + 16 * 60.0 / 152, map.Seconds(128), Tol);
        }

        [Test]
        public void BeatInvertsSeconds()
        {
            var map = Rising();
            foreach (double beat in new[] { 0.0, 0.25, 47.75, 48.0, 90.5, 112.0, 130.125 })
                Assert.AreEqual(beat, map.Beat(map.Seconds(beat)), 1e-9, $"beat {beat}");
        }

        [Test]
        public void TimeBeforeTheStartRunsAtTheFirstTempo()
        {
            var map = Rising();
            Assert.AreEqual(-60.0 / 136, map.Seconds(-1), Tol);
            Assert.AreEqual(-1.0, map.Beat(-60.0 / 136), Tol);
        }

        [Test]
        public void RejectsABadChangeList()
        {
            Assert.Throws<System.ArgumentException>(() => new TempoMap(new (double, double)[0]));
            Assert.Throws<System.ArgumentException>(() => new TempoMap(new[] { (4.0, 120.0) }));
            Assert.Throws<System.ArgumentException>(() => new TempoMap(new[] { (0.0, 120.0), (0.0, 130.0) }));
            Assert.Throws<System.ArgumentException>(() => new TempoMap(new[] { (0.0, 0.0) }));
        }
    }
}
