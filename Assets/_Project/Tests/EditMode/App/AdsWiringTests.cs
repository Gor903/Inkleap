using Inkleap.Ads;
using Inkleap.Core;
using Inkleap.Game;
using NUnit.Framework;

namespace Inkleap.Tests.App
{
    // Every ad and store decision point, driven through the real screens with a spy ad network and the editor store.
    public class AdsWiringTests : AppFixture
    {
        void AssertBanner(bool shown, string where) => Assert.AreEqual(shown, ads.BannerVisible, "banner on " + where);

        [Test]
        public void Banner_ShowsOnTheMenuAndLevelSelectOnly()
        {
            Boot();
            AssertBanner(true, "the menu");
            Click(app.Menu.LevelsButton);
            AssertBanner(true, "level select");
            app.Back();
            Click(app.Menu.TrailsButton);
            AssertBanner(false, "trails");
            app.Back();
            Click(app.Menu.SettingsButton);
            AssertBanner(false, "settings");
            app.Back();
            AssertBanner(true, "the menu again");

            Assert.IsTrue(app.OpenLevel(0));
            AssertBanner(false, "the run");
            RunFor(1.0);
            Click(app.Hud.PauseButton);
            AssertBanner(false, "pause");
            Click(app.Pause.ResumeButton);
            RunUntil(() => Run.State == RunState.Dead, "a death");
            AssertBanner(false, "the death");
            RunUntil(() => Run.Try == 2, "the restart");
            ClearLevel(0);
            AssertBanner(false, "the results");
        }

        [Test]
        public void Interstitial_NeverAfterADeathRestart_AndThreeMinutesApart()
        {
            Boot();
            clock.Advance(app.Config.adPacing.FirstAdAfterSeconds);
            Assert.IsTrue(app.OpenLevel(0));
            RunUntil(() => Run.Try == 2, "a death and its restart");
            Click(app.Hud.PauseButton);
            Click(app.Pause.RestartButton);
            Assert.AreEqual(0, ads.InterstitialShows, "a restart, after a death or from pause, is never followed by an ad");

            Click(app.Hud.PauseButton);
            Click(app.Pause.LevelsButton);
            Assert.AreEqual(1, ads.InterstitialShows, "leaving the level to the menu after five minutes");
            Assert.AreEqual(ScreenId.LevelSelect, app.Router.Current);

            Assert.IsTrue(app.OpenLevel(0));
            RunFor(1.0);
            Click(app.Hud.PauseButton);
            Click(app.Pause.LevelsButton);
            Assert.AreEqual(1, ads.InterstitialShows, "the next one waits three minutes");

            clock.Advance(app.Config.adPacing.MinSecondsBetween);
            ClearLevel(0);
            Click(app.Results.MenuButton);
            Assert.AreEqual(2, ads.InterstitialShows, "closing the results once the gap has passed");
        }

        [Test]
        public void RemoveAds_OnTheMenu_ShowsThePrice_AndBuyingHidesBannerAndInterstitials()
        {
            Boot();
            StoreButton button = app.Menu.RemoveAds;
            Assert.IsTrue(button.gameObject.activeInHierarchy);
            Assert.IsTrue(button.Button.interactable);
            Assert.AreEqual(Strings.RemoveAdsLabel(EditorPurchaseService.Price), button.Label.text);

            Click(button.Button);

            Assert.IsTrue(app.Save.Data.adsRemoved);
            Assert.IsTrue(ReadSave().adsRemoved, "the purchase is written at once");
            AssertBanner(false, "the menu after the purchase");
            Assert.IsFalse(button.gameObject.activeSelf, "an owned purchase is not offered again");

            Click(app.Menu.LevelsButton);
            AssertBanner(false, "level select after the purchase");
            clock.Advance(app.Config.adPacing.FirstAdAfterSeconds);
            ClearLevel(0);
            Click(app.Results.MenuButton);
            Assert.AreEqual(0, ads.InterstitialShows);
        }

        [Test]
        public void RemoveAds_KeepsTheRewardedContinue()
        {
            Seed(d => d.adsRemoved = true);
            Boot();
            Assert.IsFalse(app.Menu.RemoveAds.gameObject.activeSelf);
            Assert.IsTrue(app.OpenLevel(0));
            RunUntil(() => app.ContinueOffer.IsShown, "the continue offer");
            Click(app.ContinueOffer.AcceptButton);
            Assert.AreEqual(1, ads.RewardedShows);
            Assert.IsTrue(Run.Session.ContinueUsed);
        }

        [Test]
        public void StoreUnavailable_GreysTheRemoveAdsButtons()
        {
            store.Unavailable = true;
            Boot();
            Assert.IsTrue(app.Menu.RemoveAds.gameObject.activeInHierarchy);
            Assert.IsFalse(app.Menu.RemoveAds.Button.interactable);
            Assert.AreEqual(Palette.Ink3, app.Menu.RemoveAds.Label.color);
            Click(app.Menu.SettingsButton);
            Assert.IsTrue(app.Settings.RemoveAds.gameObject.activeInHierarchy);
            Assert.IsFalse(app.Settings.RemoveAds.Button.interactable);
        }

        [Test]
        public void Settings_RemoveAds_BuysToo()
        {
            Boot();
            Click(app.Menu.SettingsButton);
            Click(app.Settings.RemoveAds.Button);
            Assert.IsTrue(app.Save.Data.adsRemoved);
            Assert.IsFalse(app.Settings.RemoveAds.gameObject.activeSelf);
            app.Back();
            AssertBanner(false, "the menu after buying in settings");
        }

        [Test]
        public void Settings_Restore_SaysWhenThereIsNothing_AndGrantsAnEarlierPurchase()
        {
            Boot();
            Click(app.Menu.SettingsButton);
            Click(app.Settings.RestoreButton);
            Assert.AreEqual(Strings.RestoreNothing, app.Settings.Message.text);
            Assert.IsFalse(app.Save.Data.adsRemoved);

            store.BoughtBefore = true;
            Click(app.Settings.RestoreButton);
            Assert.AreEqual(Strings.RestoreDone, app.Settings.Message.text);
            Assert.IsTrue(app.Save.Data.adsRemoved);
            app.Back();
            AssertBanner(false, "the menu after a restore");
        }

        [Test]
        public void RemoveAds_RefundedOnPlay_IsTakenBackAtLaunch_AndTheBannerReturns()
        {
            Seed(d => d.adsRemoved = true);
            store.StillListed = false;
            Boot();
            Assert.IsFalse(app.Save.Data.adsRemoved);
            Assert.IsFalse(ReadSave().adsRemoved, "the refund is written at once");
            AssertBanner(true, "the menu after a refund");
            Assert.IsTrue(app.Menu.RemoveAds.gameObject.activeSelf, "a refunded purchase is offered again");
        }

        [Test]
        public void RemoveAds_StillListed_IsKept()
        {
            Seed(d => d.adsRemoved = true);
            store.StillListed = true;
            Boot();
            Assert.IsTrue(app.Save.Data.adsRemoved);
            AssertBanner(false, "the menu while still owned");
            Assert.IsFalse(app.Menu.RemoveAds.gameObject.activeSelf);
        }

        [Test]
        public void RemoveAds_WhenTheStoreGivesNoAnswer_IsKept()
        {
            Seed(d => d.adsRemoved = true);
            store.StillListed = null;
            Boot();
            Assert.IsTrue(app.Save.Data.adsRemoved);
            AssertBanner(false, "the menu with no answer");
        }

        [Test]
        public void RemoveAds_RefundCheck_NeverGrantsAdsFreeToANewPlayer()
        {
            store.StillListed = false;
            Boot();
            Assert.IsFalse(app.Save.Data.adsRemoved);
            AssertBanner(true, "the menu of a new player");
        }

        [Test]
        public void Settings_Privacy_OpensThePolicy_AndAdChoicesShowsOnlyWhereRequired()
        {
            Boot();
            Click(app.Menu.SettingsButton);
            Click(app.Settings.PrivacyButton);
            CollectionAssert.AreEqual(new[] { AdSettings.PrivacyPolicyUrl }, openedUrls);
            Assert.AreEqual("https://gor903.github.io", AdSettings.PrivacyPolicyUrl);
            Assert.IsFalse(app.Settings.AdChoicesButton.gameObject.activeSelf, "no consent region, no ad choices");
            app.Back();

            ads.PrivacyRequired = true;
            ads.RaiseReadinessChanged();
            Click(app.Menu.SettingsButton);
            Assert.IsTrue(app.Settings.AdChoicesButton.gameObject.activeSelf);
            Click(app.Settings.AdChoicesButton);
            Assert.AreEqual(1, ads.PrivacyShows);
        }

        [Test]
        public void Settings_AdChoices_AppearsWhenTheConsentAnswerArrivesWhileOpen()
        {
            Boot();
            Click(app.Menu.SettingsButton);
            Assert.IsFalse(app.Settings.AdChoicesButton.gameObject.activeSelf);
            ads.PrivacyRequired = true;
            ads.RaiseReadinessChanged();
            Assert.IsTrue(app.Settings.AdChoicesButton.gameObject.activeSelf);
        }

        [Test]
        public void ContinueAd_HoldsTheDeath_WhileItPlays()
        {
            ads.HoldRewarded = true;
            Boot();
            Assert.IsTrue(app.OpenLevel(0));
            RunUntil(() => app.ContinueOffer.IsShown, "the continue offer");
            Click(app.ContinueOffer.AcceptButton);
            RunFor(app.Config.timing.restartSeconds * 3);
            Assert.AreEqual(1, Run.Try, "no restart while the ad plays");
            Assert.AreEqual(RunState.Paused, Run.State);

            ads.PendingRewarded(true);
            Assert.AreEqual(RunState.Countdown, Run.State);
            Assert.AreEqual(1, Run.Try);
            Assert.IsTrue(Run.Session.Assisted);
        }

        [Test]
        public void ContinueAd_NotEarned_RestartsNormally()
        {
            ads.HoldRewarded = true;
            Boot();
            Assert.IsTrue(app.OpenLevel(0));
            RunUntil(() => app.ContinueOffer.IsShown, "the continue offer");
            Click(app.ContinueOffer.AcceptButton);
            ads.PendingRewarded(false);
            RunUntil(() => Run.Try == 2, "the restart");
            Assert.IsFalse(Run.Session.Assisted);
        }
    }
}
