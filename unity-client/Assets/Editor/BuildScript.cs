#if UNITY_EDITOR
using System;
using System.IO;
using MindArena.Core.Update;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MindArena.Editor
{
    /// <summary>
    /// CLI & Menu Android APK build script for Unity 6000.0 LTS / 2022.3 LTS.
    /// Automatically computes monotonic Android bundleVersionCode from SemVer and supports
    /// optional persistent signing keystore env vars for seamless in-app upgrades.
    /// </summary>
    public static class BuildScript
    {
        private static readonly string[] BuildScenes =
        {
            "Assets/Scenes/Bootstrap.unity"
        };

        [MenuItem("MindArena/Build Android APK")]
        public static void BuildAndroidApk()
        {
            string version = Environment.GetEnvironmentVariable("APP_VERSION");
            if (string.IsNullOrWhiteSpace(version)) version = "0.2.0";
            version = version.TrimStart('v', 'V');

            string outDir = Environment.GetEnvironmentVariable("APK_OUT_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
                outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "builds"));
            Directory.CreateDirectory(outDir);

            string apkPath = Path.Combine(outDir, $"MindArena-v{version}.apk");

            PlayerSettings.companyName = "MindArena";
            PlayerSettings.productName = "Mind Arena";
            PlayerSettings.bundleVersion = version;
            PlayerSettings.Android.bundleVersionCode = UpdateCheckerCore.ComputeAndroidVersionCode(version);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.mindarena.devilstables");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.forceInternetPermission = true;
            EditorUserBuildSettings.buildAppBundle = false;

            // Optional persistent signing keystore (recommended so v0.2.0 -> v0.3.0 in-app updates share signature)
            string ksB64 = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_BASE64");
            string ksPass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
            string keyAlias = Environment.GetEnvironmentVariable("ANDROID_KEY_ALIAS");
            string keyPass = Environment.GetEnvironmentVariable("ANDROID_KEY_PASS");

            if (!string.IsNullOrWhiteSpace(ksB64) && !string.IsNullOrWhiteSpace(ksPass) && !string.IsNullOrWhiteSpace(keyAlias))
            {
                string ksPath = Path.Combine(outDir, "release.keystore");
                File.WriteAllBytes(ksPath, Convert.FromBase64String(ksB64));
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ksPath;
                PlayerSettings.Android.keystorePass = ksPass;
                PlayerSettings.Android.keyaliasName = keyAlias;
                PlayerSettings.Android.keyaliasPass = string.IsNullOrWhiteSpace(keyPass) ? ksPass : keyPass;
                Debug.Log("[BuildScript] Configured custom release keystore for consistent in-app update signing.");
            }
            else
            {
                PlayerSettings.Android.useCustomKeystore = false;
            }

            var options = new BuildPlayerOptions
            {
                scenes = BuildScenes,
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            Debug.Log($"[BuildScript] Building Android APK v{version} (code={PlayerSettings.Android.bundleVersionCode}) -> {apkPath}");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[BuildScript] SUCCESS: {apkPath} ({summary.totalSize / (1024f * 1024f):F2} MB)");
            }
            else
            {
                string msg = $"[BuildScript] FAILED: {summary.result} (Errors: {summary.totalErrors})";
                Debug.LogError(msg);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw new Exception(msg);
            }
        }
    }
}
#endif
