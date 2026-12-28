using System;
using System.Collections.Generic;
using Inkleap.Ads;
using NUnit.Framework;

namespace Inkleap.Tests.Ads
{
    // Live IDs come only from the environment, and any missing one falls back to Google's test ID.
    public class AdSettingsTests
    {
        static readonly AdIds Ids = AdIds.Android;

        static Func<string, string> Env(Dictionary<string, string> vars) =>
            name => vars.TryGetValue(name, out string value) ? value : null;

        static Dictionary<string, string> AllLive() => new Dictionary<string, string>
        {
            [Ids.AppIdVar] = "ca-app-pub-1111111111111111~1",
            [Ids.BannerIdVar] = "ca-app-pub-1111111111111111/2",
            [Ids.InterstitialIdVar] = "ca-app-pub-1111111111111111/3",
            [Ids.RewardedContinueIdVar] = "ca-app-pub-1111111111111111/4",
        };

        [Test]
        public void EachPlacementGetsItsOwnUnit()
        {
            AdSettings settings = AdSettings.FromEnvironment(Env(AllLive()), Ids);
            Assert.AreEqual("ca-app-pub-1111111111111111/2", settings.Banner);
            Assert.AreEqual("ca-app-pub-1111111111111111/3", settings.Interstitial);
            Assert.AreEqual("ca-app-pub-1111111111111111/4", settings.RewardedContinue);
            Assert.AreEqual("ca-app-pub-1111111111111111~1", AdSettings.AppIdFrom(Env(AllLive()), Ids));
        }

        [Test]
        public void DefaultSettings_AreGoogleTestIds()
        {
            var settings = new AdSettings();
            Assert.AreEqual(Ids.TestBannerId, settings.Banner);
            Assert.AreEqual(Ids.TestInterstitialId, settings.Interstitial);
            Assert.AreEqual(Ids.TestRewardedId, settings.RewardedContinue);
        }

        [Test]
        public void MissingOrBlankVars_FallBackToGoogleTestIds()
        {
            var vars = AllLive();
            vars[Ids.BannerIdVar] = "  ";
            vars.Remove(Ids.InterstitialIdVar);
            vars.Remove(Ids.AppIdVar);
            AdSettings settings = AdSettings.FromEnvironment(Env(vars), Ids);
            Assert.AreEqual(Ids.TestBannerId, settings.Banner);
            Assert.AreEqual(Ids.TestInterstitialId, settings.Interstitial);
            Assert.AreEqual(Ids.TestAppId, AdSettings.AppIdFrom(Env(vars), Ids));
        }

        [Test]
        public void LiveIds_NeedEveryVar()
        {
            Assert.IsTrue(AdSettings.HasLiveIds(Env(AllLive()), Ids));
            foreach (string name in Ids.RequiredVars)
            {
                var vars = AllLive();
                vars.Remove(name);
                Assert.IsFalse(AdSettings.HasLiveIds(Env(vars), Ids), $"Missing {name} still counts as live.");
            }
        }

        // The names are the CI secrets android.yml passes through; renaming one silently ships test ads.
        [Test]
        public void EnvVarNames_MatchTheWorkflow()
        {
            CollectionAssert.AreEqual(
                new[]
                {
                    "INKLEAP_ADMOB_APP_ID", "INKLEAP_ADMOB_BANNER_ID",
                    "INKLEAP_ADMOB_INTERSTITIAL_ID", "INKLEAP_ADMOB_REWARDED_CONTINUE_ID",
                },
                Ids.RequiredVars);
        }

        [Test]
        public void RepoIds_AreGooglesTestIds()
        {
            const string googleTestPublisher = "ca-app-pub-3940256099942544";
            StringAssert.StartsWith(googleTestPublisher, Ids.TestAppId);
            StringAssert.StartsWith(googleTestPublisher, Ids.TestBannerId);
            StringAssert.StartsWith(googleTestPublisher, Ids.TestInterstitialId);
            StringAssert.StartsWith(googleTestPublisher, Ids.TestRewardedId);
            Assert.AreEqual("ca-app-pub-3940256099942544~3347511713", Ids.TestAppId);
            Assert.AreEqual("ca-app-pub-3940256099942544/9214589741", Ids.TestBannerId);
        }

        [Test]
        public void PrivacyPolicyUrl_IsSet()
        {
            StringAssert.StartsWith("https://", AdSettings.PrivacyPolicyUrl);
        }

        [TestCase("ca-app-pub-3940256099942544/6300978111")]
        [TestCase("banner")]
        public void LiveIds_RejectTestOrMalformedUnits(string unit)
        {
            var vars = AllLive();
            vars[Ids.BannerIdVar] = unit;
            Assert.IsFalse(AdSettings.HasLiveIds(Env(vars), Ids));
        }

        [Test]
        public void LiveIds_AcceptRealShapedUnits()
        {
            var vars = new Dictionary<string, string>();
            foreach (string name in Ids.RequiredVars) vars[name] = "ca-app-pub-1111111111111111/2222222222";
            Assert.IsTrue(AdSettings.HasLiveIds(Env(vars), Ids));
        }
    }
}
