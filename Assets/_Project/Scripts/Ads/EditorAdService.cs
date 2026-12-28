using System;

namespace Inkleap.Ads
{
    // Stands in for the network in the editor: every rewarded ad is instantly watched to the end, so the continue can be tried.
    public sealed class EditorAdService : IAdService
    {
        public void Init() { }

        public bool IsRewardedReady => true;

        public void ShowRewarded(Action<bool> onDone) => onDone?.Invoke(true);

        public bool IsInterstitialReady => true;

        public void ShowInterstitial(Action onClosed) => onClosed?.Invoke();

        public void ShowBanner() { }

        public void HideBanner() { }
    }
}
