using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ForensicLab.Editor
{
    public static class AndroidReleaseBuilder
    {
        private const string KeystoreFile = "forensiclab-release.jks";
        private const string StorePass = "8750257510";
        private const string KeyAlias = "key0";
        private const string KeyPass = "8750257510";
        private const string OutputAabPath = "Builds/Android/ForensicLab_Release.aab";
        private const string OutputApkPath = "Builds/Android/ForensicLab_Release.apk";

        [MenuItem("ForensicLab/Build Android Release (.aab)")]
        public static void BuildReleaseAab()
        {
            BuildAndroidRelease(OutputAabPath, buildAppBundle: true);
        }

        [MenuItem("ForensicLab/Build Android Release (.apk)")]
        public static void BuildReleaseApk()
        {
            BuildAndroidRelease(OutputApkPath, buildAppBundle: false);
        }

        private static void BuildAndroidRelease(string outputPath, bool buildAppBundle)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string keystoreFullPath = Path.Combine(projectRoot, KeystoreFile);
            if (!File.Exists(keystoreFullPath))
            {
                Debug.LogError($"[AndroidReleaseBuilder] Keystore not found at: {keystoreFullPath}");
                EditorApplication.Exit(1);
                return;
            }

            string outDir = Path.GetDirectoryName(Path.Combine(projectRoot, outputPath));
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            // Configure signing
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystoreFullPath;
            PlayerSettings.Android.keystorePass = StorePass;
            PlayerSettings.Android.keyaliasName = KeyAlias;
            PlayerSettings.Android.keyaliasPass = KeyPass;

            // Release settings (IL2CPP + ARM64/ARMv7)
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            EditorUserBuildSettings.buildAppBundle = buildAppBundle;
            EditorUserBuildSettings.androidBuildType = AndroidBuildType.Release;

            AssetDatabase.SaveAssets();

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[AndroidReleaseBuilder] No enabled scenes in EditorBuildSettings.");
                EditorApplication.Exit(1);
                return;
            }

            BuildPlayerOptions buildOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            string kind = buildAppBundle ? "AAB" : "APK";
            Debug.Log($"[AndroidReleaseBuilder] Starting Android Release {kind} build -> {outputPath}");
            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[AndroidReleaseBuilder] {kind} Build SUCCEEDED! Size: {summary.totalSize / (1024f * 1024f):F2} MB, Time: {summary.totalTime.TotalSeconds:F1}s");
            }
            else
            {
                Debug.LogError($"[AndroidReleaseBuilder] {kind} Build FAILED with result: {summary.result}, errors: {summary.totalErrors}");
                EditorApplication.Exit(1);
            }
        }
    }
}
