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
    }
}
