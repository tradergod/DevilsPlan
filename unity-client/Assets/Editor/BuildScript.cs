#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MindArena.Editor
{
    /// <summary>
    /// CLI & Menu Android APK build script for Unity 6000.0 LTS / 2022.3 LTS.
    /// Batchmode invocation:
    ///   Unity -batchmode -nographics -quit -projectPath unity-client \
    ///         -executeMethod MindArena.Editor.BuildScript.BuildAndroidApk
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
            if (string.IsNullOrWhiteSpace(version)) version = "0.1.0";
            version = version.TrimStart('v', 'V');

            string outDir = Environment.GetEnvironmentVariable("APK_OUT_DIR");
            if (string.IsNullOrWhiteSpace(outDir))
                outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "builds"));
            Directory.CreateDirectory(outDir);

            string apkPath = Path.Combine(outDir, $"MindArena-v{version}.apk");

            PlayerSettings.companyName = "MindArena";
            PlayerSettings.productName = "Mind Arena";
            PlayerSettings.bundleVersion = version;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.mindarena.devilstables");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.forceInternetPermission = true;
            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = BuildScenes,
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            Debug.Log($"[BuildScript] Building Android APK -> {apkPath}");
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
