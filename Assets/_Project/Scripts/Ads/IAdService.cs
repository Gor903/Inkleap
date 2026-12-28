using System;

namespace Inkleap.Ads
{
    // The single ad seam, so the game builds, runs and tests with no ad SDK present.
    public interface IAdService
    {
        void Init();

        bool IsRewardedReady { get; }

        // Called with true only when the player earned the reward; false on no fill, no network or a skipped ad.
        void ShowRewarded(Action<bool> onDone);

        bool IsInterstitialReady { get; }

        // onClosed runs once, after the ad closes or fails, so the game always moves on.
        void ShowInterstitial(Action onClosed);

        void ShowBanner();

        void HideBanner();
    }
}
