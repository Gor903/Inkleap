using Inkleap.Core;
using NUnit.Framework;
using static Inkleap.Tests.Core.TestWorlds;

namespace Inkleap.Tests.Core
{
    public class TapBufferTests
    {
        [Test]
        public void TapAQuarterBeatBeforeLandingFiresOnTheLandingStep()
        {
            CollectionAssert.AreEqual(new[] { 1.03125, 3.0 }, Record(Make(), 1.0, 2.71875).Leaps);
        }

        [Test]
        public void TapJustOutsideTheBufferIsLost()
        {
            CollectionAssert.AreEqual(new[] { 1.03125 }, Record(Make(), 1.0, 2.6875).Leaps);
            CollectionAssert.AreEqual(new[] { 1.03125 }, Record(Make(), 1.0, 2.6).Leaps);
        }

        [Test]
        public void TheLatestTapInTheAirIsTheOneBuffered()
        {
            CollectionAssert.AreEqual(new[] { 1.03125, 3.0 }, Record(Make(), 1.0, 2.0, 2.75).Leaps);
        }

        [Test]
        public void AFutureTapWaitsForItsStep()
        {
            var sim = new Simulation(Make());
            sim.Tap(1.0);
            sim.AdvanceTo(1.0);
            Assert.AreEqual(1.0, sim.Time);
            Assert.IsTrue(sim.Grounded);
            Assert.AreEqual(1, sim.QueuedTaps);
            sim.Step();
            Assert.IsTrue(sim.JustLeapt);
            Assert.AreEqual(0, sim.QueuedTaps);
        }

        [Test]
        public void AFullQueueDropsTheOldestTap()
        {
            var sim = new Simulation(Make(), 2);
            sim.Tap(5.0);
            sim.Tap(6.0);
            sim.Tap(7.0);
            Assert.AreEqual(2, sim.QueuedTaps);
            double firstLeap = -1;
            while (!sim.IsOver && firstLeap < 0)
            {
                sim.Step();
                if (sim.JustLeapt) firstLeap = sim.X;
            }
            Assert.AreEqual(6.03125, firstLeap);
        }

        [Test]
        public void RunSortsItsTaps()
        {
            var sorted = Simulation.Run(Make(Thorn(4)), new[] { 1.0, 2.71875 });
            var shuffled = Simulation.Run(Make(Thorn(4)), new[] { 2.71875, 1.0 });
            Assert.AreEqual((sorted.Alive, sorted.X, sorted.Cause), (shuffled.Alive, shuffled.X, shuffled.Cause));
        }
    }
}
