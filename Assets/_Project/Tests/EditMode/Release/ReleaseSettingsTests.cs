using System.IO;
using Inkleap.Editor;
using NUnit.Framework;
using UnityEditor;

namespace Inkleap.Tests.Release
{
    public class ReleaseSettingsTests
    {
        [Test]
        public void StoreIdentity_IsFixed()
        {
            Assert.AreEqual("com.gor903.inkleap", ReleaseSettings.ApplicationId);
            Assert.AreEqual("Inkleap", ReleaseSettings.ProductName);
            Assert.AreEqual("1.0.0", ReleaseSettings.VersionName);
            Assert.AreEqual("inkleap.aab", ReleaseSettings.BundleName);
            Assert.AreEqual(26, ReleaseSettings.MinSdk);
            Assert.AreEqual(36, ReleaseSettings.TargetSdk);
        }

        // The workflow passes these names and uploads Build/inkleap.aab; a rename on either side ships nothing.
        [Test]
        public void SigningEnvNames_MatchTheWorkflow()
        {
            Assert.AreEqual("INKLEAP_KEYSTORE", ReleaseSettings.EnvKeystore);
            Assert.AreEqual("INKLEAP_KEYSTORE_PASS", ReleaseSettings.EnvKeystorePass);
            Assert.AreEqual("INKLEAP_KEY_ALIAS", ReleaseSettings.EnvKeyAlias);
            Assert.AreEqual("INKLEAP_KEY_PASS", ReleaseSettings.EnvKeyPass);
        }

        [Test]
        public void Permissions_AreTheThreeTheGameDeclares()
        {
            CollectionAssert.AreEquivalent(
                new[] { "android.permission.VIBRATE", "android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE" },
                ReleaseSettings.Permissions);
        }

        [Test]
        public void ManifestAndIcon_ExistInTheRepo()
        {
            Assert.IsTrue(File.Exists(ReleaseSettings.ManifestPath));
            Assert.IsTrue(File.Exists(ReleaseSettings.IconPath));
        }

        [Test]
        public void ProjectSettings_AreApplied()
        {
            CollectionAssert.IsEmpty(ReleaseTool.VerifyPlayerSettings());
            Assert.GreaterOrEqual(PlayerSettings.Android.bundleVersionCode, 1);
        }

        [Test]
        public void OrientationIsLandscapeLocked()
        {
            Assert.AreEqual(UIOrientation.LandscapeLeft, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeLeft);
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeRight);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortraitUpsideDown);
            StringAssert.Contains($"android:screenOrientation=\"{ReleaseSettings.ManifestOrientation}\"",
                File.ReadAllText(ReleaseSettings.ManifestPath));
        }

        // CIVerify runs on a machine with no live IDs; only the build itself must refuse test IDs (D10).
        [Test]
        public void LiveIds_AreRequiredOnlyForTheBuild()
        {
            Assume.That(AdIdsBuildStep.HasLiveIds(Inkleap.Ads.AdIds.Android), Is.False);
            Assert.That(string.Join("\n", ReleaseTool.Verify(true)), Does.Contain("AdMob IDs are not set"));
            Assert.That(string.Join("\n", ReleaseTool.Verify(false)), Does.Not.Contain("AdMob IDs are not set"));
        }

        [Test]
        public void ScenePaths_ListTheMainScene()
        {
            CollectionAssert.AreEqual(new[] { "Assets/_Project/Scenes/Main.unity" }, ReleaseSettings.ScenePaths);
        }
    }
}
