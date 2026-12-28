using System;

namespace Inkleap.Core
{
    // English UI text in one place.
    public static class Strings
    {
        public const string Title = "Inkleap";
        public const string Play = "Play";
        public const string Levels = "Levels";
        public const string Trails = "Trails";
        public const string Settings = "Settings";
        public const string Resume = "Resume";
        public const string Restart = "Restart";
        public const string Retry = "Retry";
        public const string Next = "Next";
        public const string Clear = "CLEAR";
        public const string Continue = "Continue from this bar";
        public const string Assisted = "Assisted";
        public const string Locked = "locked";
        public const string Calibration = "Calibration";
        public const string Music = "Music";
        public const string Sfx = "Sound effects";
        public const string Haptics = "Haptics";
        public const string RemoveAds = "Remove ads";
        public const string RestorePurchase = "Restore purchase";
        public const string Privacy = "Privacy";
        public const string AdChoices = "Ad choices";
        // Shown until the store sends its own localised price.
        public const string RemoveAdsPrice = "$2.99";
        public const string RestoreDone = "Purchase restored";
        public const string RestoreNothing = "No purchase to restore";
        public const string RestoreFailed = "The store could not be reached";

        public const string Tagline = "tap with the beat · leap the ink";
        public const string LevelsFooter = "10 levels · each adds one new ink to leap";
        public const string On = "On";
        public const string Off = "Off";
        public const string Selected = "Selected";
        public const string Paused = "Paused";
        const string Dot = " · ";

        // The HUD shows a try number every death; numbers above this are built on demand.
        public const int CachedTries = 999;
        const string TryPrefix = "try ";

        static readonly string[] Percents = BuildPercents();
        static readonly string[] Tries = new string[CachedTries + 1];

        // Cached so the HUD can relabel every frame without garbage; filled the first time each try is reached.
        public static string RemoveAdsLabel(string price) => RemoveAds + "  " + (string.IsNullOrEmpty(price) ? RemoveAdsPrice : price);
        // Cached so the HUD can relabel every frame without garbage; filled the first time each try is reached.
        public static string Try(int n)
        {
            if (n < 0 || n > CachedTries) return TryPrefix + n;
            return Tries[n] ??= TryPrefix + n;
        }
        public static string PlayLabel(int number, string name, int best) =>
            "Level " + number + Dot + name + (best > 0 ? Dot + BestPercent(best) : "");
        public static string ResultLine(int percent, int tries) => Percent(percent) + Dot + tries + (tries == 1 ? " try" : " tries");
        public static string CalibrationValue(int ms) => (ms > 0 ? "+" : "") + ms + " ms";
        public static string BlossomsLabel(int have, int max) => "blossoms " + BlossomTotal(have, max);
        public static string Bpm(double bpm) => Math.Round(bpm) + " bpm";
        public static string Percent(int percent) => percent >= 0 && percent <= SaveRules.MaxPercent ? Percents[percent] : percent + "%";

        static string[] BuildPercents()
        {
            var all = new string[SaveRules.MaxPercent + 1];
            for (int i = 0; i <= SaveRules.MaxPercent; i++) all[i] = i + "%";
            return all;
        }
        public static string NeedsBlossoms(int count) => count + " blossoms";
        public static string NodeStatus(bool unlocked, bool cleared, bool assisted, int best, double bpm)
        {
            if (!unlocked) return Locked;
            if (cleared) return Bpm(bpm) + (assisted ? Dot + Assisted.ToLowerInvariant() : "");
            return best > 0 ? BestPercent(best) : Bpm(bpm);
        }
        public static string LevelCaption(int number, string adds) => "Level " + number + Dot + adds;
        public static string BestPercent(int percent) => "best " + percent + "%";
        public static string BlossomTotal(int have, int max) => have + "/" + max;
    }
}
