using System;
using UnityEngine;

namespace Inkleap.Ads
{
    // Live unit IDs are written at build time from env vars (Inkleap.Editor.AdIdsBuildStep); without them a build serves Google's test ads.
    [Serializable]
    public sealed class AdSettings
    {
        public const string ResourceName = "AdUnitIds";

        // Placeholder until an Inkleap page exists.
        public const string PrivacyPolicyUrl = "https://gor903.github.io";

        public string Banner = AdIds.Current.TestBannerId;
        public string Interstitial = AdIds.Current.TestInterstitialId;
        public string RewardedContinue = AdIds.Current.TestRewardedId;

        public static AdSettings Load()
        {
            var asset = Resources.Load<TextAsset>(ResourceName);
            return asset != null ? JsonUtility.FromJson<AdSettings>(asset.text) : new AdSettings();
        }

        // env returns a variable's value or null; blank counts as unset.
        public static AdSettings FromEnvironment(Func<string, string> env, AdIds ids) => new AdSettings
        {
            Banner = Read(env, ids.BannerIdVar) ?? ids.TestBannerId,
            Interstitial = Read(env, ids.InterstitialIdVar) ?? ids.TestInterstitialId,
            RewardedContinue = Read(env, ids.RewardedContinueIdVar) ?? ids.TestRewardedId,
        };

        public static string AppIdFrom(Func<string, string> env, AdIds ids) => Read(env, ids.AppIdVar) ?? ids.TestAppId;

        const string PublisherPrefix = "ca-app-pub-";
        const string GoogleTestPublisher = "ca-app-pub-3940256099942544";

        public static bool HasLiveIds(Func<string, string> env, AdIds ids)
        {
            foreach (string name in ids.RequiredVars)
                if (!IsLive(Read(env, name))) return false;
            return true;
        }

        static bool IsLive(string value) =>
            value != null && value.StartsWith(PublisherPrefix) && !value.StartsWith(GoogleTestPublisher);

        static string Read(Func<string, string> env, string name) =>
            env(name) is string value && value.Trim().Length > 0 ? value.Trim() : null;
    }
}
