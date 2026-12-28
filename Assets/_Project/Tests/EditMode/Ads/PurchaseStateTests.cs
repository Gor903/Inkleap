using Inkleap.Ads;
using NUnit.Framework;

namespace Inkleap.Tests.Ads
{
    // What the settings screen reads: buyable, greyed out when the store is gone, and restore answers.
    public class PurchaseStateTests
    {
        [Test]
        public void ProductId_IsRemoveAds()
        {
            Assert.AreEqual("remove_ads", PurchaseIds.RemoveAds);
        }

        [Test]
        public void NullService_NothingToBuy_StoreUnavailable()
        {
            var store = new NullPurchaseService();
            Assert.IsFalse(store.CanBuy);
            Assert.IsTrue(store.StoreUnavailable);
            Assert.AreEqual("", store.RemoveAdsPrice);
        }

        [Test]
        public void NullService_RestoreFails()
        {
            RestoreResult? got = null;
            new NullPurchaseService().Restore(r => got = r);
            Assert.AreEqual(RestoreResult.Failed, got);
        }

        [Test]
        public void EditorService_BuyGrantsAdsRemoved_AndPriceIsTheStorePrice()
        {
            var store = new EditorPurchaseService();
            int owned = 0;
            store.RemoveAdsOwned += () => owned++;
            Assert.IsTrue(store.CanBuy);
            Assert.IsFalse(store.StoreUnavailable);
            Assert.AreEqual("$2.99", store.RemoveAdsPrice);
            store.BuyRemoveAds();
            Assert.AreEqual(1, owned);
        }

        [Test]
        public void EditorService_RestoreFindsAnEarlierPurchaseOnly()
        {
            var store = new EditorPurchaseService();
            int owned = 0;
            store.RemoveAdsOwned += () => owned++;
            RestoreResult? got = null;

            store.Restore(r => got = r);
            Assert.AreEqual(RestoreResult.NothingFound, got);
            Assert.AreEqual(0, owned);

            store.BoughtBefore = true;
            store.Restore(r => got = r);
            Assert.AreEqual(RestoreResult.Restored, got);
            Assert.AreEqual(1, owned);
        }

        [Test]
        public void EditorService_StoreUnavailable_GreysTheButton()
        {
            var store = new EditorPurchaseService { Unavailable = true };
            Assert.IsTrue(store.StoreUnavailable);
            Assert.IsFalse(store.CanBuy);
        }

        [Test]
        public void StoreService_BeforeInit_IsBuyableNowhere()
        {
            var store = new StorePurchaseService();
            Assert.IsFalse(store.CanBuy);
            Assert.IsFalse(store.StoreUnavailable, "Unavailable only once the store has failed, not before it was asked.");
        }
    }
}
