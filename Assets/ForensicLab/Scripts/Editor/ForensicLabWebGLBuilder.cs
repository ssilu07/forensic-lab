using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ForensicLab.Editor
{
    public static class ForensicLabWebGLBuilder
    {
        [MenuItem("ForensicLab/Build WebGL for Localhost")]
        public static void BuildWebGL()
        {
            string outputDir = Path.GetFullPath("Builds/WebGL");
            if (!Directory.Exists(outputDir))
                Directory.CreateDirectory(outputDir);

            // Ensure WebGL uses PC quality tier (HDR + Soft Shadows + 2048 shadowmap)
            int pcQualityIndex = System.Array.IndexOf(QualitySettings.names, "PC");
            if (pcQualityIndex >= 0)
            {
                QualitySettings.SetQualityLevel(pcQualityIndex, true);
            }

            // Disable compression so standard localhost HTTP servers serve it without special Content-Encoding headers
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "PROJECT:ForensicLab";
            PlayerSettings.productName = "ForensicLab";
            PlayerSettings.companyName = "ForensicLab Studio";
            PlayerSettings.runInBackground = true;

            string[] scenes = { "Assets/Scenes/ForensicLabScene.unity" };

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[ForensicLab] WebGL build succeeded at: {outputDir} ({report.summary.totalSize / (1024f * 1024f):F2} MB)");
            }
            else
            {
                Debug.LogError($"[ForensicLab] WebGL build failed: {report.summary.result}");
                EditorApplication.Exit(1);
            }
        }
    }
}
