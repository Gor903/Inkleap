using Inkleap.Core;
using NUnit.Framework;
using static Inkleap.Tests.Core.TestWorlds;

namespace Inkleap.Tests.Core
{
    public class PhysicsTests
    {
        [Test]
        public void ReferenceConfigHoldsTheConceptValues()
        {
            var c = PhysicsConfig.Reference();
            Assert.AreEqual((0.25, 3.0, 3.0, 5.4, 1.5), (c.Radius, c.Gravity, c.JumpVelocity, c.LotusVelocity, c.WindGravity));
            Assert.AreEqual((0.5, 0.5, 0.12, 0.34), (c.ThornWidth, c.ThornHeight, c.ThornInset, c.ThornKillHeight));
            Assert.AreEqual((1.0 / 32, 0.25, 0.3), (c.Step, c.TapBuffer, c.LotusTrigger));
            Assert.AreEqual((0.5, 0.6, 0.08, 0.4), (c.BlockEdgeSlack, c.BlockSideReach, c.BlockTopSlack, c.BlockSideDepth));
            Assert.AreEqual((1.0, 1.0, -1.5, 0.5), (c.StampLow, c.StampPress, c.FallDepth, c.BlossomReach));
            Assert.AreEqual((1e-9, 1e-9, 1e-6), (c.TimeEpsilon, c.LandingEpsilon, c.HeightEpsilon));
            Assert.AreNotSame(c, PhysicsConfig.Reference());
        }

        [Test]
        public void FlatGroundWithoutTapsRunsTheWholeLevel()
        {
            var r = Simulation.Run(Make(), new double[0]);
            Assert.IsTrue(r.Alive);
            Assert.AreEqual(DeathCause.None, r.Cause);
            Assert.AreEqual(Beats, r.X);
            Assert.AreEqual(512, r.Steps);
        }

        [Test]
        public void TapLeapsOnItsStepAndLandsTwoBeatsLater()
        {
            var t = Record(Make(), 1.0);
            CollectionAssert.AreEqual(new[] { 1.03125 }, t.Leaps);
            CollectionAssert.AreEqual(new[] { (2.96875, 0.0) }, t.Landings);
            Assert.AreEqual(1.453125, t.MaxY);
            Assert.IsTrue(t.Sim.IsFinished);
        }

        [Test]
        public void WindHalvesGravityAndDoublesTheAirtime()
        {
            var t = Record(Make(Wind(0, 16)), 1.0);
            CollectionAssert.AreEqual(new[] { (4.96875, 0.0) }, t.Landings);
            Assert.AreEqual(2.953125, t.MaxY);
        }

        [Test]
        public void LotusBouncesWithoutATap()
        {
            var t = Record(Make(Lotus(4)));
            CollectionAssert.IsEmpty(t.Leaps);
            CollectionAssert.AreEqual(new[] { 3.75 }, t.Bounces);
            CollectionAssert.AreEqual(new[] { (7.3125, 0.0) }, t.Landings);
            Assert.AreEqual(4.7759765625000075, t.MaxY);
        }

        [Test]
        public void PipLandsOnABlockAndWalksOffItsEdge()
        {
            var t = Record(Make(Block(4, 2, 1)), 3.0);
            CollectionAssert.AreEqual(new[] { 3.03125 }, t.Leaps);
            CollectionAssert.AreEqual(new[] { (4.5625, 1.0), (6.96875, 0.0) }, t.Landings);
            Assert.IsTrue(t.Sim.IsFinished);
        }

        [Test]
        public void TheConfigInstanceDrivesTheSimulation()
        {
            var light = PhysicsConfig.Reference();
            light.Gravity = light.WindGravity;
            var t = Record(new World(new Element[0], Beats, light), 1.0);
            CollectionAssert.AreEqual(new[] { (4.96875, 0.0) }, t.Landings);
        }
    }
}
