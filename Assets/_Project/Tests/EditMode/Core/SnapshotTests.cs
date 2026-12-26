using Inkleap.Core;
using NUnit.Framework;

namespace Inkleap.Tests.Core
{
    public class SnapshotTests
    {
        static (bool, double, double, DeathCause, int) Finish(Simulation sim)
        {
            while (!sim.IsOver) sim.Step();
            return (sim.IsFinished, sim.X, sim.Y, sim.Cause, sim.Mask);
        }

        static void TapFrom(Simulation sim, double[] taps)
        {
            foreach (double t in taps)
                if (t > sim.Time) sim.Tap(t);
        }

        [Test]
        public void RestoringASnapshotReplaysTheSameRun()
        {
            var level = TestLevels.Load(4);
            var sim = new Simulation(new World(level, PhysicsConfig.Reference()));
            foreach (double t in level.BlossomTaps) sim.Tap(t);
            sim.AdvanceTo(40.0);
            var snap = sim.Snapshot();
            var first = Finish(sim);
            Assert.AreEqual((true, 7), (first.Item1, first.Item5));

            sim.Restore(snap);
            Assert.AreEqual(40.0, sim.Time);
            TapFrom(sim, level.BlossomTaps);
            Assert.AreEqual(first, Finish(sim));
        }

        [Test]
        public void SnapshotCarriesTheWholeState()
        {
            var sim = new Simulation(TestWorlds.Make(TestWorlds.Blossom(0.25, 0.25)));
            sim.Tap(1.0);
            sim.Tap(2.5);
            sim.Tap(3.0);
            sim.AdvanceTo(3.0);
            var s = sim.Snapshot();
            Assert.AreEqual((96, 3.0, 0.0, 0.0, true, 1), (s.Step, s.X, s.Y, s.Vy, s.Grounded, s.Mask));
            Assert.AreEqual((true, 2.5), (s.HasPending, s.Pending));
            Assert.AreEqual(1, sim.QueuedTaps);
        }

        [Test]
        public void RestoreDropsQueuedTapsAndClearsDeath()
        {
            var world = TestWorlds.Make(TestWorlds.Thorn(4));
            var sim = new Simulation(world);
            var start = sim.Snapshot();
            sim.Tap(12.0);
            Finish(sim);
            Assert.AreEqual(DeathCause.Thorn, sim.Cause);
            sim.Restore(start);
            Assert.AreEqual((0, DeathCause.None, false, 0), (sim.StepIndex, sim.Cause, sim.IsOver, sim.QueuedTaps));
            sim.Tap(3.0);
            Assert.IsTrue(Finish(sim).Item1);
        }

        [Test]
        public void PlayRecordsASnapshotPerStepAndResumesFromIt()
        {
            var level = TestLevels.Load(2);
            var world = new World(level, PhysicsConfig.Reference());
            var sim = new Simulation(world);
            var record = new SimSnapshot[world.EndStep + 1];
            var taps = level.SolutionTaps;
            var full = sim.Play(taps, 0, record);
            Assert.IsTrue(full.Alive);
            for (int k = 0; k < full.Steps; k++) Assert.AreEqual(k, record[k].Step);

            var head = new double[taps.Length - 1];
            System.Array.Copy(taps, head, head.Length);
            sim.Reset();
            var cut = sim.Play(head, 0, record);
            Assert.IsFalse(cut.Alive);
            int k0 = (int)System.Math.Floor(taps[taps.Length - 1] / world.Config.Step);
            sim.Restore(record[k0]);
            var resumed = sim.Play(taps, taps.Length - 1);
            Assert.AreEqual((full.Alive, full.X, full.Cause), (resumed.Alive, resumed.X, resumed.Cause));
        }

        [Test]
        public void AdvanceToStopsOnTheBeatAndAtTheEnd()
        {
            var sim = new Simulation(TestWorlds.Make());
            Assert.AreEqual(80, sim.AdvanceTo(2.5));
            Assert.AreEqual((80, 2.5), (sim.StepIndex, sim.Time));
            Assert.AreEqual(0, sim.AdvanceTo(2.51));
            sim.AdvanceTo(1000);
            Assert.AreEqual((true, 512), (sim.IsFinished, sim.StepIndex));
        }
    }
}
