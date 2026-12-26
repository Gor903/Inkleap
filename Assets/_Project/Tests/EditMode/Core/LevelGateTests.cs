using System.Linq;
using Inkleap.Core;
using NUnit.Framework;

namespace Inkleap.Tests.Core
{
    public class LevelGateTests
    {
        static readonly int[] Levels = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        const double NeverFalls = 99;
        const double PhraseBeats = 8;

        static bool Stays(ElementDto plank) => plank.b - System.Math.Floor(plank.x / PhraseBeats) * PhraseBeats >= NeverFalls;

        [TestCaseSource(nameof(Levels))]
        public void EveryCommittedLevelPassesTheGate(int n)
        {
            var failures = LevelGate.Check(TestLevels.Load(n));
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [Test]
        public void WindowsReproduceTheCommittedNumbersAndPlayTaps()
        {
            var level = TestLevels.Load(3);
            var world = new World(level, PhysicsConfig.Reference());
            var windows = TapWindows.Measure(world, level.SolutionTaps);
            Assert.AreEqual(level.SolutionTaps.Length, windows.Length);
            Assert.AreEqual(level.TightestWindowMs, TapWindows.Tightest(windows, level.Tempo));
            Assert.AreEqual(level.MedianWindowMs, TapWindows.Median(windows, level.Tempo));
            CollectionAssert.AreEqual(level.PlayTaps, TapWindows.Centred(windows));
        }

        [Test]
        public void GateReportsWrongNumbersAndOffGridEvents()
        {
            var dto = TestLevels.Dto(6);
            dto.tightestWindowMs += 1;
            dto.blossomTaps = new double[0];
            var plank = dto.elements.First(e => e.kind == "plank" && !Stays(e));
            plank.b += 0.125;
            var failures = LevelGate.Check(LevelData.FromDto(dto));
            Assert.IsTrue(failures.Any(f => f.StartsWith("tightest window")), string.Join("\n", failures));
            Assert.IsTrue(failures.Any(f => f.StartsWith("blossomTaps")), string.Join("\n", failures));
            Assert.IsTrue(failures.Any(f => f.StartsWith("plank fall")), string.Join("\n", failures));
        }

        [Test]
        public void NeverFallingPlanksAreNotTimedEvents()
        {
            var dto = TestLevels.Dto(6);
            var never = dto.elements.First(e => e.kind == "plank" && Stays(e));
            never.b += 0.125;
            Assert.IsFalse(LevelGate.Check(LevelData.FromDto(dto)).Any(f => f.StartsWith("plank fall")));
        }
    }
}
