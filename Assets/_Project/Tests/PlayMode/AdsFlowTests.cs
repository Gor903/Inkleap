using System.Collections;
using Inkleap.Ads;
using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Inkleap.Tests.PlayMode
{
    // The ad seam as the game drives it: the real scene and AppController on the editor ad and store services.
    public class AdsFlowTests : AppTestFixture
    {
        EditorAdService editorAds;
        EditorPurchaseService editorStore;

        IEnumerator BootWithEditorServices()
        {
            editorAds = new EditorAdService();
            editorStore = new EditorPurchaseService();
            yield return Boot(adService: editorAds, store: editorStore);
        }

        [UnityTest]
        public IEnumerator Banner_FollowsTheScreen_OnTheRealApp()
        {
            yield return BootWithEditorServices();
            Assert.IsTrue(editorAds.BannerVisible, "menu");
            yield return Click(app.Menu.LevelsButton);
            Assert.IsTrue(editorAds.BannerVisible, "level select");
            yield return Click(app.LevelSelect.BackButton);
            yield return Click(app.Menu.SettingsButton);
            Assert.IsFalse(editorAds.BannerVisible, "settings");
            yield return Click(app.Settings.BackButton);
            Assert.IsTrue(editorAds.BannerVisible, "menu again");
            yield return Click(app.Menu.PlayButton);
            Assert.AreEqual(ScreenId.Game, app.Router.Current);
            Assert.IsFalse(editorAds.BannerVisible, "a run");
            yield return Advance(() => Run.State == RunState.Dead, "a death");
            Assert.IsFalse(editorAds.BannerVisible, "a death");
        }

        [UnityTest]
        public IEnumerator Interstitial_AtTheResultsClose_OnlyAfterFiveMinutes_AndNeverAfterADeathRestart()
        {
            yield return BootWithEditorServices();
            clock.Advance(app.Config.adPacing.FirstAdAfterSeconds);
            yield return Click(app.Menu.PlayButton);
            yield return Advance(() => Run.Try == 2, "a death and its restart");
            Assert.AreEqual(0, editorAds.InterstitialsShown, "no interstitial after a death-restart");

            yield return PlayByTouch(app.Levels[0].PlayTaps, () => app.Router.Current == ScreenId.Results, "the results card");
            Assert.AreEqual(0, editorAds.InterstitialsShown);
            yield return Click(app.Results.MenuButton);
            Assert.AreEqual(1, editorAds.InterstitialsShown, "closing the results after five minutes");
            Assert.AreEqual(ScreenId.Menu, app.Router.Current);
        }

        [UnityTest]
        public IEnumerator RemoveAds_FromTheMenu_HidesTheBanner_AndSkipsInterstitials()
        {
            yield return BootWithEditorServices();
            Assert.IsTrue(app.Menu.RemoveAds.Button.interactable);
            Assert.AreEqual(Strings.RemoveAdsLabel(EditorPurchaseService.Price), app.Menu.RemoveAds.Label.text);
            yield return Click(app.Menu.RemoveAds.Button);
            Assert.IsTrue(app.Save.Data.adsRemoved);
            Assert.IsFalse(editorAds.BannerVisible);
            Assert.IsFalse(app.Menu.RemoveAds.gameObject.activeSelf);

            clock.Advance(app.Config.adPacing.FirstAdAfterSeconds);
            yield return Click(app.Menu.PlayButton);
            yield return PlayByTouch(app.Levels[0].PlayTaps, () => app.Router.Current == ScreenId.Results, "the results card");
            yield return Click(app.Results.MenuButton);
            Assert.AreEqual(0, editorAds.InterstitialsShown);
            Assert.IsFalse(editorAds.BannerVisible);
        }

        [UnityTest]
        public IEnumerator Continue_GoesThroughTheRewardedAd_EvenWithAdsRemoved()
        {
            yield return BootWithEditorServices();
            yield return Click(app.Menu.RemoveAds.Button);
            yield return Click(app.Menu.PlayButton);
            yield return Advance(() => app.ContinueOffer.IsShown, "the continue offer");
            yield return Click(app.ContinueOffer.AcceptButton);
            Assert.AreEqual(1, editorAds.RewardedShown);
            Assert.AreEqual(1, Run.Try);
            Assert.IsTrue(Run.Session.ContinueUsed);
        }

        [UnityTest]
        public IEnumerator StoreUnavailable_GreysTheRemoveAdsButton()
        {
            editorAds = new EditorAdService();
            editorStore = new EditorPurchaseService { Unavailable = true };
            yield return Boot(adService: editorAds, store: editorStore);
            Assert.IsTrue(app.Menu.RemoveAds.gameObject.activeInHierarchy);
            Assert.IsFalse(app.Menu.RemoveAds.Button.interactable);
        }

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
            IAdService nullAds = new NullAdService();
            bool? paid = null;
            bool closed = false;

            Assert.IsFalse(nullAds.IsRewardedReady);
            nullAds.ShowRewarded(earned => paid = earned);
            nullAds.ShowInterstitial(() => closed = true);
            nullAds.ShowBanner();
            nullAds.HideBanner();

            Assert.AreEqual(false, paid);
            Assert.IsTrue(closed);
        }
    }
}
