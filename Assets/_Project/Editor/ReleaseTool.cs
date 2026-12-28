using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Inkleap.Editor
{
    // Apply, Verify and Build, each reachable from the menu and the command line; Build runs Verify first and refuses on any problem.
    public static class ReleaseTool
    {
        const string Tag = "[Inkleap]";

        // ---- apply ------------------------------------------------------------

        [MenuItem("Inkleap/Release/Apply Settings")]
        public static void Apply()
        {
            PlayerSettings.companyName = ReleaseSettings.CompanyName;
            PlayerSettings.productName = ReleaseSettings.ProductName;
            PlayerSettings.SetApplicationIdentifier(
                UnityEditor.Build.NamedBuildTarget.Android, ReleaseSettings.ApplicationId);

            ApplyOrientation();

            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;

            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)ReleaseSettings.MinSdk;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)ReleaseSettings.TargetSdk;

            // ARM64 only: the store requires 64-bit and minSdk 26 makes 32-bit devices negligible.
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(
                UnityEditor.Build.NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetManagedStrippingLevel(
                UnityEditor.Build.NamedBuildTarget.Android, ManagedStrippingLevel.High);

            // Draw inside the cutout rather than letterboxing around it; the
            // interface keeps itself clear with SafeAreaFitter.
            PlayerSettings.Android.renderOutsideSafeArea = true;

            PlayerSettings.Android.forceInternetPermission = ReleaseSettings.RequiresInternet;

            // Swappy slowed frames to 6-15 fps on a Galaxy S24 Ultra under Samsung's 30 Hz game lock.
            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.Android.forceSDCardPermission = false;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan, UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });

            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public;
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.allowDebugging = false;
            EditorUserBuildSettings.connectProfiler = false;

            EditorBuildSettings.scenes = ReleaseSettings.ScenePaths
                .Select(p => new EditorBuildSettingsScene(p, true))
                .ToArray();

            PlayerSettings.bundleVersion = ReleaseSettings.VersionName;
            // Only ever climbs: the store rejects a code it has already seen.
            if (PlayerSettings.Android.bundleVersionCode < ReleaseSettings.FirstVersionCode)
                PlayerSettings.Android.bundleVersionCode = ReleaseSettings.FirstVersionCode;

            ApplyIcons();

            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} Release settings applied.");
        }

        internal static void ApplyOrientation()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
        }

        // Adaptive is the only non-obsolete Android icon kind in Unity 6; both layers use the flat icon for now.
        static void ApplyIcons()
        {
            var target = UnityEditor.Build.NamedBuildTarget.Android;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(ReleaseSettings.IconPath);
            if (icon == null) return;

            int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = icon;
            PlayerSettings.SetIcons(target, icons, IconKind.Application);

            PlatformIconKind kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
            PlatformIcon[] adaptive = PlayerSettings.GetPlatformIcons(target, kind);
            foreach (PlatformIcon slot in adaptive) slot.SetTextures(icon, icon);
            PlayerSettings.SetPlatformIcons(target, kind, adaptive);
        }

        // ---- verify -----------------------------------------------------------

        // Empty means releasable; the live-ID check is only for a store build, so a preflight on a bare machine can still pass.
        public static List<string> Verify(bool requireLiveIds)
        {
            List<string> problems = VerifyPlayerSettings();

            if (!EditorUserBuildSettings.buildAppBundle)
                problems.Add("Output format is APK; the store needs an app bundle.");

            if (EditorUserBuildSettings.development)
                problems.Add("Development build is on.");

            if (EditorUserBuildSettings.allowDebugging)
                problems.Add("Script debugging is on.");

            if (EditorUserBuildSettings.connectProfiler)
                problems.Add("Autoconnect profiler is on.");

            // Test IDs in a store build would serve no paid ads and break AdMob policy.
            if (requireLiveIds && !AdIdsBuildStep.HasLiveIds(Inkleap.Ads.AdIds.Android))
                problems.Add("AdMob IDs are not set: " + string.Join(", ", Inkleap.Ads.AdIds.Android.RequiredVars) +
                             " must all be in the environment.");

            problems.AddRange(VerifyAdsBuildSteps());
            problems.AddRange(VerifyScenes());
            return problems;
        }

        // Everything Apply writes into ProjectSettings, plus the manifest and icon files; independent of the editor's active target.
        public static List<string> VerifyPlayerSettings()
        {
            var problems = new List<string>();
            var target = UnityEditor.Build.NamedBuildTarget.Android;

            string id = PlayerSettings.GetApplicationIdentifier(target);
            if (id != ReleaseSettings.ApplicationId)
                problems.Add($"Application id is '{id}', expected '{ReleaseSettings.ApplicationId}'.");

            if (PlayerSettings.productName != ReleaseSettings.ProductName)
                problems.Add($"Product name is '{PlayerSettings.productName}', expected '{ReleaseSettings.ProductName}'.");

            if (PlayerSettings.companyName != ReleaseSettings.CompanyName)
                problems.Add($"Company name is '{PlayerSettings.companyName}', expected '{ReleaseSettings.CompanyName}'.");

            if ((int)PlayerSettings.Android.minSdkVersion != ReleaseSettings.MinSdk)
                problems.Add($"minSdk is {(int)PlayerSettings.Android.minSdkVersion}, expected {ReleaseSettings.MinSdk}.");

            if ((int)PlayerSettings.Android.targetSdkVersion != ReleaseSettings.TargetSdk)
                problems.Add($"targetSdk is {(int)PlayerSettings.Android.targetSdkVersion}, expected {ReleaseSettings.TargetSdk}.");

            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
                problems.Add($"Target architectures are {PlayerSettings.Android.targetArchitectures}, expected ARM64 only.");

            if (PlayerSettings.GetScriptingBackend(target) != ScriptingImplementation.IL2CPP)
                problems.Add("Scripting backend is not IL2CPP.");

            problems.AddRange(VerifyOrientation());

            if (PlayerSettings.Android.applicationEntry != AndroidApplicationEntry.GameActivity)
                problems.Add($"Application entry is {PlayerSettings.Android.applicationEntry}, expected GameActivity " +
                             "(the custom manifest launches UnityPlayerGameActivity).");

            if (PlayerSettings.Android.optimizedFramePacing)
                problems.Add("Optimized frame pacing is on; it slows frames on Samsung's game lock.");

            if (PlayerSettings.Android.forceInternetPermission != ReleaseSettings.RequiresInternet)
                problems.Add($"forceInternetPermission is {PlayerSettings.Android.forceInternetPermission}, " +
                             $"expected {ReleaseSettings.RequiresInternet}.");

            // The trap this check exists for: deleting the manifest restores the network permission with no warning.
            if (!File.Exists(ReleaseSettings.ManifestPath))
                problems.Add($"Custom manifest is missing at {ReleaseSettings.ManifestPath}; " +
                             "without it Unity adds the network permission back.");
            else
                problems.AddRange(ManifestCheck.Check(File.ReadAllText(ReleaseSettings.ManifestPath),
                    ReleaseSettings.Permissions, ReleaseSettings.RemovedPermissions, ReleaseSettings.ActivityClass,
                    ReleaseSettings.ManifestOrientation));

            if (!File.Exists(ReleaseSettings.IconPath))
                problems.Add($"Icon source missing at {ReleaseSettings.IconPath}.");

            if (PlayerSettings.Android.bundleVersionCode < ReleaseSettings.FirstVersionCode)
                problems.Add($"Bundle version code must be at least {ReleaseSettings.FirstVersionCode}.");

            if (PlayerSettings.bundleVersion != ReleaseSettings.VersionName)
                problems.Add($"Version name is '{PlayerSettings.bundleVersion}', expected '{ReleaseSettings.VersionName}'.");

            return problems;
        }

        // GMA's manifest and gradle steps are #if UNITY_ANDROID, so an editor launched for another target skips them silently.
        static IEnumerable<string> VerifyAdsBuildSteps()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                yield return $"Editor scripts are compiled for {EditorUserBuildSettings.activeBuildTarget}; " +
                             "launch Unity with -buildTarget Android.";

            if (Type.GetType("GoogleMobileAds.Editor.ManifestProcessor, GoogleMobileAds.Editor") == null)
                yield return "GMA Android build steps are not compiled; the bundle would ship without the ads app id.";

            if (!File.Exists(AndroidAdsDependencies.MainTemplatePath))
                yield return $"{AndroidAdsDependencies.MainTemplatePath} is missing; the ads libraries would not be in the bundle.";
            else
            {
                List<string> missing = AndroidAdsDependencies.MissingArtifacts(
                    File.ReadAllText(AndroidAdsDependencies.MainTemplatePath));
                if (missing.Count > 0)
                    yield return $"{AndroidAdsDependencies.MainTemplatePath} lacks {string.Join(", ", missing)}.";
            }
        }

        static IEnumerable<string> VerifyOrientation()
        {
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.LandscapeLeft)
                yield return $"Default orientation is {PlayerSettings.defaultInterfaceOrientation}, expected LandscapeLeft.";

            // A locked game that still autorotates ships a layout nobody designed.
            if (PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown)
                yield return "Orientation is Landscape but portrait autorotation is still allowed.";

            if (!PlayerSettings.allowedAutorotateToLandscapeLeft || !PlayerSettings.allowedAutorotateToLandscapeRight)
                yield return "Both landscape directions must stay allowed.";
        }

        static IEnumerable<string> VerifyScenes()
        {
            string[] expected = ReleaseSettings.ScenePaths;
            string[] actual = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

            // Order matters: the first enabled scene is the one that loads.
            if (!actual.SequenceEqual(expected))
                yield return $"Build list is [{string.Join(", ", actual)}], expected [{string.Join(", ", expected)}].";

            foreach (string path in expected)
                if (!File.Exists(path))
                    yield return $"Scene missing at {path}.";
        }

        [MenuItem("Inkleap/Release/Verify")]
        public static void VerifyMenu()
        {
            List<string> problems = Verify(false);
            if (problems.Count == 0)
            {
                Debug.Log($"{Tag} Verify passed: the project is releasable.");
                return;
            }

            Debug.LogError($"{Tag} Verify found {problems.Count} problem(s):\n  - " +
                           string.Join("\n  - ", problems));
        }

        // ---- build ------------------------------------------------------------

        [MenuItem("Inkleap/Release/Build Bundle")]
        public static void BuildMenu() => Build();

        public static bool Build()
        {
            // Library-local setting: a fresh CI checkout has not run Apply.
            EditorUserBuildSettings.buildAppBundle = true;

            List<string> problems = Verify(true);
            if (problems.Count > 0)
            {
                Debug.LogError($"{Tag} BUILD REFUSED — {problems.Count} preflight problem(s):\n  - " +
                               string.Join("\n  - ", problems));
                return false;
            }

            Directory.CreateDirectory(ReleaseSettings.OutputDirectory);

            bool signed = ApplySigningFromEnvironment(out string signingNote);
            string fileName = signed
                ? ReleaseSettings.BundleName
                : Path.GetFileNameWithoutExtension(ReleaseSettings.BundleName) + "-UNSIGNED.aab";
            string output = Path.Combine(ReleaseSettings.OutputDirectory, fileName);

            Debug.Log($"{Tag} Building {output} ({signingNote})");

            var options = new BuildPlayerOptions
            {
                scenes = ReleaseSettings.ScenePaths,
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };

            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                // Passwords never linger in the project settings file.
                WipeSigningFromProjectSettings();
            }

            bool ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log(ok
                ? $"{Tag} Build succeeded: {output}"
                : $"{Tag} Build FAILED: {report.summary.result}, {report.summary.totalErrors} error(s)");

            // The size in a build report measures the intermediate project, not
            // the artifact. Read the file itself instead.
            if (ok && File.Exists(output))
                Debug.Log($"{Tag} Artifact on disk: {new FileInfo(output).Length} bytes");

            return ok && CheckBundle(output);
        }

        // A bundle that builds without ads is the failure this guards; the name keeps it from being uploaded.
        static bool CheckBundle(string output)
        {
            List<string> problems;
            // An unreadable bundle must fail closed, or the CI upload step keeps it.
            try { problems = AabCheck.Problems(output); }
            catch (Exception e) { problems = new List<string> { $"bundle could not be read: {e.GetType().Name}" }; }
            if (problems.Count == 0)
            {
                Debug.Log($"{Tag} BUNDLE CHECK OK");
                return true;
            }

            foreach (string p in problems) Debug.LogError($"{Tag} BUNDLE CHECK: {p}");

            string failed = Path.Combine(Path.GetDirectoryName(output),
                Path.GetFileNameWithoutExtension(output) + "-FAILED-CHECK.aab");
            if (File.Exists(failed)) File.Delete(failed);
            if (File.Exists(output)) File.Move(output, failed);
            return false;
        }

        /// <summary>
        /// Signing credentials come from the environment, never from a file. An
        /// unsigned build is still produced, but named so nobody can mistake it
        /// for a releasable one.
        /// </summary>
        static bool ApplySigningFromEnvironment(out string note)
        {
            string keystore = Environment.GetEnvironmentVariable(ReleaseSettings.EnvKeystore);
            string keystorePass = Environment.GetEnvironmentVariable(ReleaseSettings.EnvKeystorePass);
            string alias = Environment.GetEnvironmentVariable(ReleaseSettings.EnvKeyAlias);
            string aliasPass = Environment.GetEnvironmentVariable(ReleaseSettings.EnvKeyPass);

            if (string.IsNullOrEmpty(keystore) || string.IsNullOrEmpty(keystorePass) ||
                string.IsNullOrEmpty(alias) || string.IsNullOrEmpty(aliasPass))
            {
                PlayerSettings.Android.useCustomKeystore = false;
                note = $"unsigned — no {ReleaseSettings.EnvKeystore}* variables in the environment";
                return false;
            }

            if (!File.Exists(keystore))
            {
                PlayerSettings.Android.useCustomKeystore = false;
                note = $"unsigned — keystore not found at {keystore}";
                return false;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystore;
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keyaliasPass = aliasPass;

            note = $"signed with alias '{alias}'";
            return true;
        }

        static void WipeSigningFromProjectSettings()
        {
            PlayerSettings.Android.keystorePass = "";
            PlayerSettings.Android.keyaliasPass = "";
            AssetDatabase.SaveAssets();
        }

        // ---- command line -------------------------------------------------------

        public static void CIApply()
        {
            Apply();
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(0);
        }

        public static void CIVerify()
        {
            List<string> problems = Verify(false);
            foreach (string p in problems) Debug.LogError($"{Tag} PREFLIGHT: {p}");

            Debug.Log(problems.Count == 0
                ? $"{Tag} PREFLIGHT OK"
                : $"{Tag} PREFLIGHT FAILED with {problems.Count} problem(s)");

            EditorApplication.Exit(problems.Count == 0 ? 0 : 1);
        }

        public static void CIBuild()
        {
            bool ok = Build();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Every upload needs a higher code; bumped here, never by hand.</summary>
        public static void CIBumpVersionCode()
        {
            PlayerSettings.Android.bundleVersionCode++;
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag} Version code is now {PlayerSettings.Android.bundleVersionCode}");
            EditorApplication.Exit(0);
        }
    }
}
