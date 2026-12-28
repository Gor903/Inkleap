using System.Collections.Generic;

namespace Inkleap.Ads
{
    // The env-var names and Google test IDs for the Android build; live IDs are injected at build, never stored in the repo.
    public sealed class AdIds
    {
        public readonly string AppIdVar;
        public readonly string BannerIdVar;
        public readonly string InterstitialIdVar;
        public readonly string RewardedContinueIdVar;

        public readonly string TestAppId;
        public readonly string TestBannerId;
        public readonly string TestInterstitialId;
        public readonly string TestRewardedId;

        public readonly IReadOnlyList<string> RequiredVars;

        public static readonly AdIds Android = new AdIds("INKLEAP_ADMOB_",
            "ca-app-pub-3940256099942544~3347511713",
            "ca-app-pub-3940256099942544/9214589741",
            "ca-app-pub-3940256099942544/1033173712",
            "ca-app-pub-3940256099942544/5224354917");

        public static AdIds Current => Android;

        AdIds(string prefix, string testAppId, string testBannerId, string testInterstitialId, string testRewardedId)
        {
            AppIdVar = prefix + "APP_ID";
            BannerIdVar = prefix + "BANNER_ID";
            InterstitialIdVar = prefix + "INTERSTITIAL_ID";
            RewardedContinueIdVar = prefix + "REWARDED_CONTINUE_ID";
            RequiredVars = new[] { AppIdVar, BannerIdVar, InterstitialIdVar, RewardedContinueIdVar };
            TestAppId = testAppId;
            TestBannerId = testBannerId;
            TestInterstitialId = testInterstitialId;
            TestRewardedId = testRewardedId;
        }
    }
}
