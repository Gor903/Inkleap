namespace Inkleap.Editor
{
    // Everything the release build depends on; Apply writes these and Verify checks them, so the two cannot drift.
    public static class ReleaseSettings
    {
        // Irreversible once published.
        public const string ApplicationId = "com.gor903.inkleap";
        public const string ProductName = "Inkleap";
        public const string CompanyName = "Gor903";

        // The store orders by version code, which only ever climbs (ReleaseTool.CIBumpVersionCode).
        public const string VersionName = "1.0.0";
        public const int FirstVersionCode = 1;

        // Unity 6000.6's AndroidSdkVersions starts at 26, so a lower value is silently clamped.
        public const int MinSdk = 26;
        public const int TargetSdk = 36;

        // Both landscape directions; the run is a side-scroller and the layout is designed for it only.
        public const string ManifestOrientation = "sensorLandscape";

        // Exactly the scenes that ship, in build order; Verify fails on any difference.
        public static readonly string[] ScenePaths =
        {
            "Assets/_Project/Scenes/Main.unity",
        };

        // Deleting it silently restores Unity's own permission set.
        public const string ManifestPath = "Assets/Plugins/Android/AndroidManifest.xml";

        // The only permissions the custom manifest may declare.
        public static readonly string[] Permissions =
        {
            "android.permission.VIBRATE",
            "android.permission.INTERNET",
            "android.permission.ACCESS_NETWORK_STATE",
        };

        // What AdMob, Play Billing and their libraries merge in at build; the bundle may carry these and nothing else.
        public static readonly string[] SdkMergedPermissions =
        {
            "com.android.vending.BILLING",
            "com.google.android.gms.permission.AD_ID",
            "android.permission.ACCESS_ADSERVICES_AD_ID",
            "android.permission.ACCESS_ADSERVICES_ATTRIBUTION",
            "android.permission.ACCESS_ADSERVICES_TOPICS",
            "android.permission.WAKE_LOCK",
            "android.permission.FOREGROUND_SERVICE",
            // Not requested: WorkManager's services guard themselves with these android:permission attributes.
            "android.permission.BIND_JOB_SERVICE",
            "android.permission.DUMP",
        };

        // Permissions Unity adds on its own that the manifest must strip; none, since ads need the network.
        public static readonly string[] RemovedPermissions = { };

        // Paired with the GameActivity application entry.
        public const string ActivityClass = "com.unity3d.player.UnityPlayerGameActivity";

        // One flat icon: it also feeds both adaptive layers until dedicated layers are drawn.
        public const string IconPath = "Assets/_Project/Art/Ui/icon_app.png";

        public const string OutputDirectory = "Build";
        public const string BundleName = "inkleap.aab";

        // Signing comes from the environment; these are only the variable names.
        public const string EnvKeystore = "INKLEAP_KEYSTORE";
        public const string EnvKeystorePass = "INKLEAP_KEYSTORE_PASS";
        public const string EnvKeyAlias = "INKLEAP_KEY_ALIAS";
        public const string EnvKeyPass = "INKLEAP_KEY_PASS";

        // Ads and Play Billing need the network; moves with Permissions, the manifest and the Data safety form.
        public const bool RequiresInternet = true;
    }
}
