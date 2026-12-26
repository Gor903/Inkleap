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
        public const string Locked = "Locked";
        public const string Calibration = "Calibration";
        public const string Music = "Music";
        public const string Sfx = "Sound effects";
        public const string Haptics = "Haptics";
        public const string RemoveAds = "Remove ads";
        public const string RestorePurchase = "Restore purchase";
        public const string Privacy = "Privacy";
        public const string AdChoices = "Ad choices";

        public static string Try(int n) => "try " + n;
        public static string BestPercent(int percent) => "best " + percent + "%";
        public static string BlossomTotal(int have, int max) => have + "/" + max;
    }
}
