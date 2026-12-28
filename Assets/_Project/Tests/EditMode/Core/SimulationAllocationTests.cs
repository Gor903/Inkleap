using Inkleap.Core;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Inkleap.Tests.Core
{
    public class SimulationAllocationTests
    {
        [Test]
        public void SteppingTappingAndSnapshotsAllocateNothing()
        {
            var level = TestLevels.Load(10);
            var sim = new Simulation(new World(level, PhysicsConfig.Reference()));
            var taps = level.BlossomTaps;
            var snap = sim.Snapshot();
            void Run()
            {
                sim.Restore(snap);
                foreach (double t in taps) sim.Tap(t);
                while (!sim.IsOver) sim.AdvanceTo(sim.Time + 1);
                sim.Restore(snap);
                foreach (double t in taps) sim.Tap(t);
                while (!sim.IsOver) sim.Step();
                var end = sim.Snapshot();
                sim.Restore(end);
            }
            Run();
            Assert.IsTrue(sim.IsFinished);
            Assert.That(Run, Is.Not.AllocatingGCMemory());
        }
    }
}
