using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using ForensicLab.Core;
using ForensicLab.CrimeScene;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForensicLab.Editor
{
    /// <summary>
    /// Photographs the main room of every case for the lobby cards.
    /// Run it again after changing a case location: ForensicLab/Bake Case Card Art.
    /// </summary>
    public static class CaseCardArtBaker
    {
        private const string OutDir = "Assets/ForensicLab/Resources/CaseArt";
        private const int Width = 1024, Height = 640;

        [MenuItem("ForensicLab/Bake Case Card Art")]
        public static void Bake()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/ForensicLabScene.unity");
            EditorApplication.playModeStateChanged += OnPlayMode;
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode) return;
            EditorApplication.playModeStateChanged -= OnPlayMode;
            GameStateManager.Instance.StartCoroutine(BakeAll());
        }

        private static IEnumerator BakeAll()
        {
            // Starting a case writes progress, so the editor's own progress is put back afterwards
            var keys = new List<string> { "ForensicLab_UnlockedCases", "ForensicLab_CompletedCases" };
            foreach (string id in CaseDataSO.AllCaseIds) keys.Add("ForensicLab_Save_" + id);
            var before = new Dictionary<string, string>();
            foreach (string key in keys) before[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;

            Directory.CreateDirectory(OutDir);
            yield return new WaitForSeconds(0.5f);
            var gm = GameStateManager.Instance;
            gm.UnlockAllCasesForPreview();
            var tools = UnityEngine.Object.FindAnyObjectByType<CrimeSceneToolController>(FindObjectsInactive.Include);
            foreach (string id in CaseDataSO.AllCaseIds)
            {
                gm.StartCase(id, DifficultyMode.GuidedStudent);
                yield return new WaitForSeconds(0.3f);
                CaseBriefingIntroController.Instance?.SkipIntro();
                gm.SetCrimeSceneLocation("lab4b");
                yield return new WaitForSeconds(0.5f);
                Shoot(tools.sceneCamera, $"{OutDir}/{id}.png");
                Debug.Log("[CaseCardArtBaker] " + id);
            }

            foreach (string key in keys)
                if (before[key] == null) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetString(key, before[key]);
            PlayerPrefs.Save();
            if (Application.isBatchMode) EditorApplication.Exit(0);
            else EditorApplication.ExitPlaymode();
        }

        private static void Shoot(Camera cam, string path)
        {
            float fov = cam.fieldOfView;
            var rt = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.fieldOfView = 58f;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            cam.fieldOfView = fov;
            File.WriteAllBytes(path, tex.EncodeToPNG());
        }
    }
}
