using Inkleap.Ads;
using NUnit.Framework;

namespace Inkleap.Tests.Ads
{
    // An expired rewarded ad used to stay held forever, hiding the continue offer for the rest of the session.
    public class AdExpiryTests
    {
        sealed class FakeAd
        {
            public bool Showable = true;
            public int Destroyed;
        }

        static bool Drop(ref FakeAd ad) => AdExpiry.Drop(ref ad, a => a.Showable, a => a.Destroyed++);

        [Test]
        public void ExpiredAd_IsDestroyedAndLetGo_SoANewOneCanLoad()
        {
            var ad = new FakeAd { Showable = false };
            FakeAd held = ad;

            Assert.IsTrue(Drop(ref held));

            Assert.IsNull(held);
            Assert.AreEqual(1, ad.Destroyed);
        }

        [Test]
        public void ShowableAd_IsKept()
        {
            var ad = new FakeAd();
            FakeAd held = ad;

            Assert.IsFalse(Drop(ref held));

            Assert.AreSame(ad, held);
            Assert.AreEqual(0, ad.Destroyed);
        }

        [Test]
        public void NoAd_NeedsNothingDropped()
        {
            FakeAd held = null;
            Assert.IsFalse(Drop(ref held));
        }
    }
}
