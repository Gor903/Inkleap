using System;

namespace Inkleap.Core
{
    [Serializable]
    public sealed class AdPacingConfig
    {
        public double FirstAdAfterSeconds = 300;
        public double MinSecondsBetween = 180;

        public static AdPacingConfig Reference() => new AdPacingConfig();
    }

    public enum AdMoment
    {
        ResultsClosed,
        LeftLevelToMenu,
        DeathRestart,
    }

    // When an interstitial may show; times are seconds since the session began.
    public sealed class InterstitialPacing
    {
        readonly AdPacingConfig _config;
        double _lastAdAt = double.NegativeInfinity;

        public InterstitialPacing(AdPacingConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public bool ShouldShow(AdMoment moment, double now, bool adsRemoved)
        {
            if (adsRemoved || moment == AdMoment.DeathRestart) return false;
            if (now < _config.FirstAdAfterSeconds) return false;
            return now - _lastAdAt >= _config.MinSecondsBetween;
        }

        public void NoteInterstitialShown(double now) => _lastAdAt = now;

        // A rewarded ad the player chose also counts as an ad watched.
        public void NoteRewardedShown(double now) => _lastAdAt = now;
    }

    public static class BannerRules
    {
        public static bool ShouldShow(ScreenId screen, bool adsRemoved) =>
            !adsRemoved && (screen == ScreenId.Menu || screen == ScreenId.LevelSelect);
    }
}
