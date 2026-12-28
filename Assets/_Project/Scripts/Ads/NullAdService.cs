using System;

namespace Inkleap.Ads
{
    // No ads at all: nothing is ever ready and every call returns straight away.
    public sealed class NullAdService : IAdService
    {
        public void Init() { }

        public bool IsRewardedReady => false;

        public void ShowRewarded(Action<bool> onDone) => onDone?.Invoke(false);

        public bool IsInterstitialReady => false;

        public void ShowInterstitial(Action onClosed) => onClosed?.Invoke();

        public void ShowBanner() { }

        public void HideBanner() { }
    }
}
