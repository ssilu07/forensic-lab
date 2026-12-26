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
        private const string CredentialsFile = "keystore.properties"; // gitignored
        private const string KeyAlias = "key0";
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

        // Environment variable first, then the local gitignored keystore.properties file
        private static string GetCredential(string projectRoot, string envName, string propertyName)
        {
            string value = System.Environment.GetEnvironmentVariable(envName);
            if (!string.IsNullOrEmpty(value)) return value;

            string path = Path.Combine(projectRoot, CredentialsFile);
            if (!File.Exists(path)) return null;
            string prefix = propertyName + "=";
            string line = File.ReadLines(path).FirstOrDefault(l => l.StartsWith(prefix, StringComparison.Ordinal));
            return line?.Substring(prefix.Length).Trim();
        }

        private static void ExitIfBatchMode()
        {
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }

        private static void BuildAndroidRelease(string outputPath, bool buildAppBundle)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string keystoreFullPath = Path.Combine(projectRoot, KeystoreFile);
            if (!File.Exists(keystoreFullPath))
            {
                Debug.LogError($"[AndroidReleaseBuilder] Keystore not found at: {keystoreFullPath}");
                ExitIfBatchMode();
                return;
            }

            string storePass = GetCredential(projectRoot, "FORENSICLAB_KEYSTORE_PASS", "storePassword");
            string keyPass = GetCredential(projectRoot, "FORENSICLAB_KEY_PASS", "keyPassword");
            if (string.IsNullOrEmpty(storePass) || string.IsNullOrEmpty(keyPass))
            {
                Debug.LogError($"[AndroidReleaseBuilder] Signing passwords missing. Add storePassword= and keyPassword= to {CredentialsFile}, or set FORENSICLAB_KEYSTORE_PASS and FORENSICLAB_KEY_PASS.");
                ExitIfBatchMode();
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
            PlayerSettings.Android.keystorePass = storePass;
            PlayerSettings.Android.keyaliasName = KeyAlias;
            PlayerSettings.Android.keyaliasPass = keyPass;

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
                ExitIfBatchMode();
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
                ExitIfBatchMode();
            }
        }
    }
}
