using System.IO;
using System.Linq;
using System.IO.Compression;
using System.Text;
using Inkleap.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Inkleap.Tests.Release
{
    // A bundle that built fine can still carry no ads or the wrong permissions; the artifact itself is the only proof.
    public class AabCheckTests
    {
        const string ManifestEntry = "base/manifest/AndroidManifest.xml";
        const string DexEntry = "base/dex/classes.dex";
        const string LiveManifest =
            "com.google.android.gms.ads.APPLICATION_ID ca-app-pub-1111111111111111~2222222222 " +
            "com.google.android.gms.permission.AD_ID com.android.vending.BILLING " +
            "android.permission.VIBRATE android.permission.INTERNET android.permission.ACCESS_NETWORK_STATE " +
            "android.permission.ACCESS_ADSERVICES_AD_ID android.permission.WAKE_LOCK";
        const string FullDex =
            "Lcom/google/android/gms/ads/MobileAds; Lcom/google/android/ump/UserMessagingPlatform; Lcom/google/unity/ads/";

        string _path;

        [SetUp]
        public void SetUp() => _path = Path.Combine(Path.GetTempPath(), $"aabcheck-{Path.GetRandomFileName()}.aab");

        [TearDown]
        public void TearDown() { if (File.Exists(_path)) File.Delete(_path); }

        void Write(params (string name, string content)[] entries) =>
            WriteBytes(entries.Select(e => (e.name, Encoding.UTF8.GetBytes(e.content))).ToArray());

        void WriteBytes(params (string name, byte[] bytes)[] entries)
        {
            using (var zip = ZipFile.Open(_path, ZipArchiveMode.Create))
                foreach (var (name, bytes) in entries)
                    using (var stream = zip.CreateEntry(name).Open())
                        stream.Write(bytes, 0, bytes.Length);
        }

        static byte[] RealManifest() => File.ReadAllBytes(
            Path.Combine(Application.dataPath, "_Project", "Tests", "EditMode", "Fixtures", "bundle-manifest.pb"));

        static byte[] Latin1(string text) => Encoding.GetEncoding("ISO-8859-1").GetBytes(text);

        string Problems() => string.Join("\n", AabCheck.Problems(_path));

        [Test]
        public void AllPresent_NoProblems()
        {
            Write((ManifestEntry, LiveManifest), (DexEntry, FullDex));

            Assert.IsEmpty(AabCheck.Problems(_path));
        }

        [Test]
        public void NoGmaDex_ReportsMobileAds()
        {
            Write((ManifestEntry, LiveManifest), (DexEntry, "Lcom/unity3d/player/UnityPlayer;"));

            Assert.That(Problems(), Does.Contain("MobileAds"));
        }

        [Test]
        public void NoAppIdMeta_ReportsAppId()
        {
            Write((ManifestEntry, LiveManifest.Replace("com.google.android.gms.ads.APPLICATION_ID", "x")), (DexEntry, FullDex));

            Assert.That(Problems(), Does.Contain("APPLICATION_ID"));
        }

        [Test]
        public void NoBilling_ReportsBilling()
        {
            Write((ManifestEntry, LiveManifest.Replace("com.android.vending.BILLING", "x")), (DexEntry, FullDex));

            Assert.That(Problems(), Does.Contain("BILLING"));
        }

        [Test]
        public void TestPublisherId_Reported()
        {
            Write((ManifestEntry, LiveManifest + " ca-app-pub-3940256099942544~3347511713"), (DexEntry, FullDex));

            Assert.That(Problems(), Does.Contain("test"));
        }

        [Test]
        public void MissingManifestEntry_Reported()
        {
            Write((DexEntry, FullDex));

            Assert.That(Problems(), Does.Contain("AndroidManifest.xml"));
        }

        [Test]
        public void UnexpectedPermission_Reported()
        {
            Write((ManifestEntry, LiveManifest + " android.permission.CAMERA"), (DexEntry, FullDex));

            Assert.That(Problems(), Does.Contain("android.permission.CAMERA"));
        }

        [Test]
        public void SdkMergedPermissions_AreAllowed()
        {
            string merged = LiveManifest + " android.permission.ACCESS_ADSERVICES_ATTRIBUTION" +
                            " android.permission.ACCESS_ADSERVICES_TOPICS android.permission.FOREGROUND_SERVICE";
            Write((ManifestEntry, merged), (DexEntry, FullDex));

            Assert.IsEmpty(AabCheck.Problems(_path));
        }

        [Test]
        public void RealBundleManifest_NoProblems()
        {
            WriteBytes((ManifestEntry, RealManifest()), (DexEntry, Latin1(FullDex)));

            Assert.IsEmpty(AabCheck.Problems(_path));
        }

        [Test]
        public void RealBundleManifest_WithExtraUsesPermission_Reported()
        {
            byte[] manifest = RealManifest().Concat(Latin1("android.permission.CAMERA")).ToArray();
            WriteBytes((ManifestEntry, manifest), (DexEntry, Latin1(FullDex)));

            Assert.That(Problems(), Does.Contain("android.permission.CAMERA"));
        }

        [Test]
        public void TypedForegroundServicePermission_Reported()
        {
            Write((ManifestEntry, LiveManifest + " android.permission.FOREGROUND_SERVICE_CAMERA"), (DexEntry, FullDex));

            Assert.That(Problems(), Does.Contain("FOREGROUND_SERVICE_CAMERA"));
        }
    }
}
