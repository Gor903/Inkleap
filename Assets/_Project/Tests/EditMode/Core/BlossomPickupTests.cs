using Inkleap.Core;
using NUnit.Framework;
using static Inkleap.Tests.Core.TestWorlds;

namespace Inkleap.Tests.Core
{
    public class BlossomPickupTests
    {
        static int Mask(World world, params double[] taps) => Simulation.Run(world, taps).Mask;

        [Test]
        public void PickedWhenPipsCentreIsWithinReach()
        {
            Assert.AreEqual(1, Mask(Make(Blossom(8, 0.25))));
            Assert.AreEqual(1, Mask(Make(Blossom(8, 0.75))), "exactly at reach counts");
            Assert.AreEqual(0, Mask(Make(Blossom(8, 0.7500001))));
        }

        [Test]
        public void AHighBlossomNeedsALeap()
        {
            Assert.AreEqual(1, Mask(Make(Blossom(8, 1.75)), 7.0));
            Assert.AreEqual(0, Mask(Make(Blossom(8, 1.75))));
        }

        [Test]
        public void BitsFollowElementOrder()
        {
            var w = Make(Blossom(8, 0.25), Blossom(4, 0.25), Blossom(12, 3.0));
            Assert.AreEqual(3, w.BlossomCount);
            Assert.AreEqual(0b011, Mask(w));
        }

        [Test]
        public void NothingIsPickedOnTheDeathStep()
        {
            var r = Simulation.Run(Make(Thorn(8), Blossom(8.375, 0.25)), new double[0]);
            Assert.AreEqual((false, DeathCause.Thorn, 0), (r.Alive, r.Cause, r.Mask));
            Assert.AreEqual(1, Mask(Make(Thorn(8), Blossom(8.25, 0.25))));
        }
    }
}
