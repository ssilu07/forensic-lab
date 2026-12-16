using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace ForensicLab.Editor
{
    public static class AppIconSetter
    {
        private const string DefaultIconPath = "Assets/ForensicLab/Textures/Icons/AppIcon_Default.png";
        private const string AdaptiveBgPath = "Assets/ForensicLab/Textures/Icons/AppIcon_Adaptive_BG.png";
        private const string AdaptiveFgPath = "Assets/ForensicLab/Textures/Icons/AppIcon_Adaptive_FG.png";

        [MenuItem("ForensicLab/Apply App Icons")]
        public static void ApplyAppIcons()
        {
            ConfigureIconImporter(DefaultIconPath, hasAlpha: false);
            ConfigureIconImporter(AdaptiveBgPath, hasAlpha: false);
            ConfigureIconImporter(AdaptiveFgPath, hasAlpha: true);

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            Texture2D defaultTex = AssetDatabase.LoadAssetAtPath<Texture2D>(DefaultIconPath);
            Texture2D bgTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AdaptiveBgPath);
            Texture2D fgTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AdaptiveFgPath);

            if (defaultTex == null || bgTex == null || fgTex == null)
            {
                Debug.LogError("[AppIconSetter] Failed to load one or more icon textures.");
                return;
            }

            // 1. Default icon across platforms
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { defaultTex }, IconKind.Any);

            // 2. Android Adaptive Icons (API 26+)
            PlatformIcon[] adaptiveIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            for (int i = 0; i < adaptiveIcons.Length; i++)
            {
                adaptiveIcons[i].SetTextures(bgTex, fgTex);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, adaptiveIcons);

            AssetDatabase.SaveAssets();
            Debug.Log("[AppIconSetter] Successfully applied Default + Android Adaptive app icons.");
        }

        private static void ConfigureIconImporter(string assetPath, bool hasAlpha)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[AppIconSetter] TextureImporter not found at {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = hasAlpha;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
