using System;
using UnityEngine;

namespace Inkleap.Ads
{
    // Stands in for AdMob in the editor and in tests: every ad is ready and a rewarded ad pays out at once.
    public sealed class EditorAdService : IAdService
    {
        public event Action ReadinessChanged
        {
            add { }
            remove { }
        }

        public int RewardedShown { get; private set; }
        public int InterstitialsShown { get; private set; }
        public bool BannerVisible { get; private set; }

        public void Init() { }

        public void ShowBanner() => BannerVisible = true;

        public void HideBanner() => BannerVisible = false;

        public bool IsRewardedReady => true;

        public void ShowRewarded(Action<bool> onDone)
        {
            RewardedShown++;
            onDone?.Invoke(true);
        }

        public bool IsInterstitialReady => true;

        public void ShowInterstitial(Action onClosed)
        {
            InterstitialsShown++;
            onClosed?.Invoke();
        }

        // Off by default, like most regions; tests turn it on to stand in for a consent region.
        public bool PrivacyOptionsRequired { get; set; }

        public void ShowPrivacyOptions() => Application.OpenURL(AdSettings.PrivacyPolicyUrl);
    }
}
