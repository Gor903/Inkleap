using Inkleap.Core;
using NUnit.Framework;
using static Inkleap.Tests.Core.TestWorlds;

namespace Inkleap.Tests.Core
{
    public class CollisionTests
    {
        static void Dies(World world, DeathCause cause, double x, params double[] taps)
        {
            var r = Simulation.Run(world, taps);
            Assert.IsFalse(r.Alive);
            Assert.AreEqual(cause, r.Cause);
            Assert.AreEqual(x, r.X);
        }

        static void Lives(World world, params double[] taps)
        {
            var r = Simulation.Run(world, taps);
            Assert.IsTrue(r.Alive, $"died of {r.Cause} at {r.X}");
            Assert.AreEqual(DeathCause.None, r.Cause);
        }

        [Test]
        public void ThornKillsUnlessJumped()
        {
            Dies(Make(Thorn(4)), DeathCause.Thorn, 3.875);
            Lives(Make(Thorn(4)), 3.0);
            Lives(Make(Thorn(4)), 2.875);
        }

        [Test]
        public void BlockSideKillsUnlessJumpedOnto()
        {
            Dies(Make(Block(4, 2, 1)), DeathCause.BlockSide, 3.875);
            Lives(Make(Block(4, 2, 1)), 3.0);
        }

        [Test]
        public void HangingThornKillsAJumpUnderIt()
        {
            Dies(Make(Ceil(3, 3, 1.6)), DeathCause.HangingThorn, 3.0, 2.5);
            Lives(Make(Ceil(3, 3, 1.6)));
        }

        [Test]
        public void StampKillsOnlyARaisedPipDuringItsPress()
        {
            Dies(Make(Stamp(4, 1, 3.5)), DeathCause.Stamp, 3.78125, 3.5);
            Lives(Make(Stamp(4, 1, 8.0)), 3.5);
            Lives(Make(Stamp(4, 1, 4.0)));
        }

        [Test]
        public void GapIsFallenIntoUnlessAPlankStillSpansIt()
        {
            Dies(Make(Gap(4, 1)), DeathCause.Fell, 5.03125);
            Lives(Make(Gap(4, 1), Plank(4, 1, 99)));
            Dies(Make(Gap(4, 1), Plank(4, 1, 4.5)), DeathCause.Fell, 5.5);
        }

        [Test]
        public void FloorQueriesMirrorTheReference()
        {
            var w = Make(Gap(4, 1), Plank(4, 1, 4.5), Block(8, 2, 1));
            Assert.IsTrue(w.FloorAt(4.5, 4.0, out double f));
            Assert.AreEqual(0.0, f);
            Assert.IsFalse(w.FloorAt(4.5, 4.5, out _));
            Assert.IsTrue(w.FloorAt(4.0, 9.0, out f), "a gap's edge is still ground");
            Assert.IsTrue(w.FloorAt(7.875, 0, out f));
            Assert.AreEqual(1.0, f);
            Assert.IsTrue(w.FloorAt(7.87, 0, out f));
            Assert.AreEqual(0.0, f);
            Assert.AreEqual(3.0, Make().GravityAt(1));
            Assert.AreEqual(1.5, Make(Wind(0, 2)).GravityAt(2));
        }
    }
}
