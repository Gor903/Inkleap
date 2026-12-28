using Inkleap.Ads;
using Inkleap.Core;
using NUnit.Framework;

namespace Inkleap.Tests.PlayMode
{
    // The ad seam on its own, with the editor and null services standing in for AdMob; plain tests, so they never share the app fixture's scene teardown.
    public class AdServiceTests
    {
        [Test]
        public void Banner_FollowsTheScreen_AndNeverShowsInARun()
        {
            var ads = new EditorAdService();
            foreach (ScreenId screen in System.Enum.GetValues(typeof(ScreenId)))
            {
                if (BannerRules.ShouldShow(screen, false)) ads.ShowBanner(); else ads.HideBanner();
                bool inRun = screen == ScreenId.Game || screen == ScreenId.Pause || screen == ScreenId.ContinueOffer;
                if (inRun) Assert.IsFalse(ads.BannerVisible, $"{screen} must not carry a banner.");
            }
            ads.ShowBanner();
            Assert.IsTrue(ads.BannerVisible);
            ads.HideBanner();
            Assert.IsFalse(ads.BannerVisible);
        }

        [Test]
        public void Interstitial_WhenPacingAllows_ShowsOnce_ThenWaits()
        {
            var ads = new EditorAdService();
            var pacing = new InterstitialPacing(AdPacingConfig.Reference());
            double now = 400;
            bool closed = false;

            Assert.IsTrue(pacing.ShouldShow(AdMoment.ResultsClosed, now, adsRemoved: false));
            ads.ShowInterstitial(() => closed = true);
            pacing.NoteInterstitialShown(now);

            Assert.IsTrue(closed);
            Assert.AreEqual(1, ads.InterstitialsShown);
            Assert.IsFalse(pacing.ShouldShow(AdMoment.LeftLevelToMenu, now + 60, adsRemoved: false));
        }

        [Test]
        public void RemoveAds_SkipsInterstitials_ButTheContinueStaysOptional()
        {
            var ads = new EditorAdService();
            var pacing = new InterstitialPacing(AdPacingConfig.Reference());
            Assert.IsFalse(pacing.ShouldShow(AdMoment.ResultsClosed, 1000, adsRemoved: true));
            Assert.IsFalse(BannerRules.ShouldShow(ScreenId.Menu, adsRemoved: true));

            bool? paid = null;
            Assert.IsTrue(ads.IsRewardedReady);
            ads.ShowRewarded(earned => paid = earned);
            Assert.AreEqual(true, paid);
            Assert.AreEqual(1, ads.RewardedShown);
        }

        [Test]
        public void NullService_NoAd_RewardedFailsLikeNoFill_InterstitialMovesOn()
        {
            IAdService ads = new NullAdService();
            bool? paid = null;
            bool closed = false;

            Assert.IsFalse(ads.IsRewardedReady);
            ads.ShowRewarded(earned => paid = earned);
            ads.ShowInterstitial(() => closed = true);
            ads.ShowBanner();
            ads.HideBanner();

            Assert.AreEqual(false, paid);
            Assert.IsTrue(closed);
        }
    }
}
