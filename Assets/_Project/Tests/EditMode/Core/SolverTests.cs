using Inkleap.Core;
using NUnit.Framework;
using static Inkleap.Tests.Core.TestWorlds;

namespace Inkleap.Tests.Core
{
    public class SolverTests
    {
        static readonly int[] Levels = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };

        [TestCaseSource(nameof(Levels))]
        public void SolverFindsTheCommittedSolution(int n)
        {
            var level = TestLevels.Load(n);
            var taps = Solver.Solve(new World(level, PhysicsConfig.Reference()));
            Assert.IsNotNull(taps);
            CollectionAssert.AreEqual(level.SolutionTaps, taps);
        }

        [Test]
        public void SolverMatchesTheReferenceOnSmallWorlds()
        {
            CollectionAssert.IsEmpty(Solver.Solve(Make()));
            CollectionAssert.AreEqual(new[] { 3.75 }, Solver.Solve(Make(Thorn(4))));
        }

        [Test]
        public void AnUnclearableWorldGivesNull()
        {
            var small = SolverConfig.Reference();
            small.Budget = 500;
            Assert.IsNull(Solver.Solve(Make(Gap(4, 10)), small));
        }

        [Test]
        public void ReferenceConfigHoldsTheConceptValues()
        {
            var c = SolverConfig.Reference();
            Assert.AreEqual((1.0 / 8, 60000, 0.001, 5.0, 0.5), (c.TapGrid, c.Budget, c.FinishSlack, c.LookBack, c.MinProgress));
            Assert.AreEqual((1.0 / 16, 1.0), (c.WindowStep, c.WindowLimit));
        }
    }
}
