using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ForensicLab.Editor
{
    public enum PBRSurfaceKind
    {
        LabTiles,
        BrushedSteel,
        WoodCorkboard,
        CrumpledPaper,
        GlassSmears
    }

    public struct PBRTextureSet
    {
        public Texture2D albedo;
        public Texture2D normal;
        public Texture2D metallicGloss; // R = Metallic, A = Smoothness (URP Lit standard)
        public Texture2D emission;
    }

    /// <summary>
    /// Generates seamless 512x512 procedural PBR texture maps (Albedo, Normal, Metallic/Smoothness, Emission)
    /// for clinical-noir surfaces and upgrades all 45 .GLB materials to URP Lit.
    /// </summary>
    public static class ProceduralPBRTextures
    {
        private const string TexFolder = "Assets/ForensicLab/Textures/PBR";
        private const string MatFolder = "Assets/ForensicLab/Materials/PBR_Upgraded";
        private const int TexSize = 512;

        private static readonly Dictionary<PBRSurfaceKind, PBRTextureSet> _cache = new Dictionary<PBRSurfaceKind, PBRTextureSet>();

        [MenuItem("ForensicLab/Generate Procedural PBR Textures & Upgrade 45 GLB Materials")]
        public static void GenerateAndUpgradeAll()
        {
            EnsureAllPBRTextureSets();
            UpgradeAll45GLBPrefabs();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ForensicLab] Procedural PBR texture maps generated and all 45 .GLB materials upgraded to URP Lit.");
        }

        public static Dictionary<PBRSurfaceKind, PBRTextureSet> EnsureAllPBRTextureSets()
        {
            if (_cache.Count == 5 && _cache[PBRSurfaceKind.LabTiles].albedo != null)
                return _cache;

            EnsureFolder(TexFolder);
            EnsureFolder(MatFolder);

            _cache[PBRSurfaceKind.LabTiles] = BuildOrLoadSet("lab_tiles", PBRSurfaceKind.LabTiles);
            _cache[PBRSurfaceKind.BrushedSteel] = BuildOrLoadSet("brushed_steel", PBRSurfaceKind.BrushedSteel);
            _cache[PBRSurfaceKind.WoodCorkboard] = BuildOrLoadSet("wood_corkboard", PBRSurfaceKind.WoodCorkboard);
            _cache[PBRSurfaceKind.CrumpledPaper] = BuildOrLoadSet("crumpled_paper", PBRSurfaceKind.CrumpledPaper);
            _cache[PBRSurfaceKind.GlassSmears] = BuildOrLoadSet("glass_smears", PBRSurfaceKind.GlassSmears);

            AssetDatabase.Refresh();
            return _cache;
        }

        public static PBRSurfaceKind ClassifySurface(string relPathOrName, string matName = "")
        {
            string key = $"{relPathOrName}_{matName}".ToLowerInvariant();

            if (key.Contains("glass") || key.Contains("beaker") || key.Contains("jar") ||
                key.Contains("watchglass") || key.Contains("serology") || key.Contains("slide") ||
                key.Contains("dropper") || key.Contains("geltank") || key.Contains("loupe") ||
                key.Contains("cryovial") || key.Contains("helix") || key.Contains("lens"))
            {
                return PBRSurfaceKind.GlassSmears;
            }

            if (key.Contains("cork") || key.Contains("wood") || key.Contains("desk") ||
                key.Contains("box") || key.Contains("suspect"))
            {
                return PBRSurfaceKind.WoodCorkboard;
            }

            if (key.Contains("ransom") || key.Contains("paper") || key.Contains("filter") ||
                key.Contains("tape") || key.Contains("chalk") || key.Contains("ruler") ||
                key.Contains("marker") || key.Contains("note") || key.Contains("logbook"))
            {
                return PBRSurfaceKind.CrumpledPaper;
            }

            if (key.Contains("roomshell") || key.Contains("tile") || key.Contains("floor") ||
                key.Contains("stool"))
            {
                return PBRSurfaceKind.LabTiles;
            }

            return PBRSurfaceKind.BrushedSteel;
        }

        public static void UpgradeAll45GLBPrefabs()
        {
            EnsureAllPBRTextureSets();
            string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { "Assets/ForensicLab/Models" });
            int upgradedCount = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".glb", StringComparison.OrdinalIgnoreCase)) continue;
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                string rel = path.Replace("Assets/ForensicLab/Models/", "");
                var renderers = prefab.GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers)
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        GetOrCreateUpgradedMaterial(mats[i], rel, r.gameObject.name, i);
                    }
                }
                upgradedCount++;
            }
            Debug.Log($"[ForensicLab] Scanned & prepared URP Lit PBR materials for {upgradedCount} .GLB assets.");
        }

        public static void ApplyPBRToInstance(GameObject instance, string relPath)
        {
            if (instance == null) return;
            EnsureAllPBRTextureSets();

            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers) ApplyPBRToRenderer(r, relPath);
        }

        public static void ApplyPBRToRenderer(Renderer r, string relPath)
        {
            // On an instance that was already upgraded, start again from the model's own materials.
            var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(r);
            var origMats = source != null ? source.sharedMaterials : r.sharedMaterials;
            if (origMats == null || origMats.Length == 0) return;
            var newMats = new Material[origMats.Length];
            for (int i = 0; i < origMats.Length; i++)
            {
                newMats[i] = GetOrCreateUpgradedMaterial(origMats[i], relPath, r.gameObject.name, i);
            }
            r.sharedMaterials = newMats;
        }

        public static Material CreateUpgradedBlockMaterial(string matName, Color baseColor, PBRSurfaceKind kind, Vector2 tiling)
        {
            var sets = EnsureAllPBRTextureSets();
            var set = sets[kind];

            string safeName = SanitizeFileName(matName);
            string matPath = $"{MatFolder}/{safeName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            ConfigureURPLitMaterial(mat, set, kind, baseColor,
                kind == PBRSurfaceKind.BrushedSteel ? 0.85f : 0.12f,
                kind == PBRSurfaceKind.LabTiles ? 0.72f : (kind == PBRSurfaceKind.GlassSmears ? 0.9f : 0.45f),
                Color.black, tiling);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateUpgradedMaterial(Material sourceMat, string relPath, string objName, int slotIndex)
        {
            var sets = EnsureAllPBRTextureSets();
            string glbName = Path.GetFileNameWithoutExtension(relPath);
            string srcName = sourceMat != null ? sourceMat.name : $"{objName}_slot{slotIndex}";
            string matFileName = SanitizeFileName($"{glbName}__{srcName}");
            string matPath = $"{MatFolder}/{matFileName}.mat";

            // Most GLBs have unnamed materials, so the material's own look is used to keep them apart.
            // Without this every part of a model shares one file and ends up with the last part's colour.
            // Suspects are flat-coloured characters and never get the surface textures.
            bool isSuspect = glbName.StartsWith("Suspect_", StringComparison.Ordinal);
            PBRSurfaceKind kind = ClassifySurface(relPath, $"{objName}_{srcName}");
            if (sourceMat != null && string.IsNullOrEmpty(sourceMat.name))
            {
                Color c = ExtractBaseColor(sourceMat);
                string look = isSuspect
                    ? ColorUtility.ToHtmlStringRGB(c)
                    : $"{ColorUtility.ToHtmlStringRGBA(c)}_m{Mathf.RoundToInt(ExtractMetallic(sourceMat, kind) * 100f)}" +
                      $"_s{Mathf.RoundToInt(ExtractSmoothness(sourceMat, kind) * 100f)}" +
                      (ExtractEmission(sourceMat).maxColorComponent > 0.01f ? "_glow" : "");
                matPath = $"{MatFolder}/{SanitizeFileName($"{glbName}__{look}")}.mat";
            }

            PBRTextureSet set = sets[kind];

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            Color baseColor = ExtractBaseColor(sourceMat);
            float metallic = ExtractMetallic(sourceMat, kind);
            float smoothness = ExtractSmoothness(sourceMat, kind);
            Color emission = ExtractEmission(sourceMat);

            // The surface kind is chosen per model; pick what suits this particular part of it.
            bool glowing = emission.maxColorComponent > 0.01f;
            bool plain = isSuspect || glowing;
            if (!plain && baseColor.a < 0.95f)
            {
                kind = PBRSurfaceKind.GlassSmears;
            }
            else if (!plain && kind == PBRSurfaceKind.WoodCorkboard)
            {
                bool brown = baseColor.r > baseColor.g && baseColor.g > baseColor.b * 1.15f && metallic < 0.5f;
                plain = !brown;
            }
            else if (!plain && (kind == PBRSurfaceKind.GlassSmears || kind == PBRSurfaceKind.BrushedSteel))
            {
                kind = PBRSurfaceKind.BrushedSteel;
                plain = metallic < 0.5f; // painted, plastic or rubber parts
            }
            set = sets[kind];

            if (plain)
            {
                mat.SetColor("_BaseColor", baseColor);
                mat.SetFloat("_Metallic", metallic);
                mat.SetFloat("_Smoothness", smoothness);
                if (glowing)
                {
                    mat.SetColor("_EmissionColor", emission);
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                EditorUtility.SetDirty(mat);
                return mat;
            }

            Vector2 tiling = kind == PBRSurfaceKind.LabTiles && relPath.Contains("LabRoomShell")
                ? new Vector2(4f, 4f)
                : Vector2.one;

            ConfigureURPLitMaterial(mat, set, kind, baseColor, metallic, smoothness, emission, tiling);

            // Preserve original albedo texture if the GLB had a unique embedded texture (e.g. ransom note text)
            if (sourceMat != null)
            {
                Texture origTex = GetFirstTexture(sourceMat, "_BaseMap", "baseColorTexture", "_MainTex");
                if (origTex != null && !origTex.name.StartsWith("pbr_"))
                {
                    mat.SetTexture("_BaseMap", origTex);
                }
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureURPLitMaterial(
            Material mat,
            PBRTextureSet set,
            PBRSurfaceKind kind,
            Color baseColor,
            float metallic,
            float smoothness,
            Color emission,
            Vector2 tiling)
        {
            mat.SetColor("_BaseColor", baseColor);
            mat.SetTexture("_BaseMap", set.albedo);
            mat.SetTextureScale("_BaseMap", tiling);

            mat.SetTexture("_BumpMap", set.normal);
            mat.SetTextureScale("_BumpMap", tiling);
            mat.SetFloat("_BumpScale", kind == PBRSurfaceKind.CrumpledPaper ? 1.15f : (kind == PBRSurfaceKind.GlassSmears ? 0.45f : 0.75f));
            mat.EnableKeyword("_NORMALMAP");

            mat.SetTexture("_MetallicGlossMap", set.metallicGloss);
            mat.SetTextureScale("_MetallicGlossMap", tiling);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");

            if (emission.maxColorComponent > 0.01f)
            {
                mat.SetTexture("_EmissionMap", set.emission);
                mat.SetColor("_EmissionColor", emission);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else if (kind == PBRSurfaceKind.BrushedSteel || kind == PBRSurfaceKind.GlassSmears)
            {
                // Subtle clinical rim/UV glint emission map at very low intensity
                mat.SetTexture("_EmissionMap", set.emission);
                mat.SetColor("_EmissionColor", new Color(0.06f, 0.14f, 0.22f, 1f));
                mat.EnableKeyword("_EMISSION");
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            // Glass smears: subtle transparency if baseColor alpha < 0.95
            if (kind == PBRSurfaceKind.GlassSmears && baseColor.a < 0.95f)
            {
                mat.SetFloat("_Surface", 1f); // Transparent
                mat.SetFloat("_Blend", 0f);   // Alpha
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            else
            {
                mat.SetFloat("_Surface", 0f); // Opaque
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = -1;
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
        }

        private static PBRTextureSet BuildOrLoadSet(string prefix, PBRSurfaceKind kind)
        {
            string albedoPath = $"{TexFolder}/pbr_{prefix}_albedo.png";
            string normalPath = $"{TexFolder}/pbr_{prefix}_normal.png";
            string metalPath = $"{TexFolder}/pbr_{prefix}_metallic.png";
            string emissivePath = $"{TexFolder}/pbr_{prefix}_emission.png";

            if (!File.Exists(albedoPath) || !File.Exists(normalPath) || !File.Exists(metalPath) || !File.Exists(emissivePath))
            {
                GenerateTextureSetPNGs(kind, albedoPath, normalPath, metalPath, emissivePath);
                AssetDatabase.Refresh();
                ConfigureTextureImporter(albedoPath, isNormal: false, isSRGB: true);
                ConfigureTextureImporter(normalPath, isNormal: true, isSRGB: false);
                ConfigureTextureImporter(metalPath, isNormal: false, isSRGB: false);
                ConfigureTextureImporter(emissivePath, isNormal: false, isSRGB: true);
            }

            return new PBRTextureSet
            {
                albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath),
                normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath),
                metallicGloss = AssetDatabase.LoadAssetAtPath<Texture2D>(metalPath),
                emission = AssetDatabase.LoadAssetAtPath<Texture2D>(emissivePath)
            };
        }

        private static void GenerateTextureSetPNGs(PBRSurfaceKind kind, string albedoPath, string normalPath, string metalPath, string emissivePath)
        {
            int w = TexSize, h = TexSize;
            float[,] heightMap = new float[w, h];
            Color[] albedo = new Color[w * h];
            Color[] metalGloss = new Color[w * h];
            Color[] emission = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    int idx = y * w + x;

                    switch (kind)
                    {
                        case PBRSurfaceKind.LabTiles:
                            EvalLabTiles(u, v, out albedo[idx], out heightMap[x, y], out metalGloss[idx], out emission[idx]);
                            break;
                        case PBRSurfaceKind.BrushedSteel:
                            EvalBrushedSteel(u, v, out albedo[idx], out heightMap[x, y], out metalGloss[idx], out emission[idx]);
                            break;
                        case PBRSurfaceKind.WoodCorkboard:
                            EvalWoodCorkboard(u, v, out albedo[idx], out heightMap[x, y], out metalGloss[idx], out emission[idx]);
                            break;
                        case PBRSurfaceKind.CrumpledPaper:
                            EvalCrumpledPaper(u, v, out albedo[idx], out heightMap[x, y], out metalGloss[idx], out emission[idx]);
                            break;
                        case PBRSurfaceKind.GlassSmears:
                            EvalGlassSmears(u, v, out albedo[idx], out heightMap[x, y], out metalGloss[idx], out emission[idx]);
                            break;
                    }
                }
            }

            Color[] normal = HeightToNormalMap(heightMap, w, h, kind == PBRSurfaceKind.CrumpledPaper ? 4.2f : 2.6f);

            SavePNG(albedo, w, h, albedoPath);
            SavePNG(normal, w, h, normalPath);
            SavePNG(metalGloss, w, h, metalPath);
            SavePNG(emission, w, h, emissivePath);
        }

        private static void EvalLabTiles(float u, float v, out Color alb, out float height, out Color mg, out Color em)
        {
            float tileCount = 4f;
            float tx = (u * tileCount) % 1f;
            float ty = (v * tileCount) % 1f;
            float edgeDist = Mathf.Min(Mathf.Min(tx, 1f - tx), Mathf.Min(ty, 1f - ty));
            float grout = Mathf.SmoothStep(0.022f, 0.048f, edgeDist);

            float n1 = TileableFBM(u, v, 8f, 3);
            float n2 = TileableFBM(u + 0.31f, v + 0.77f, 24f, 2);
            float tileTone = 0.78f + 0.14f * n1 + 0.08f * n2;

            Color tileCol = new Color(0.62f * tileTone, 0.68f * tileTone, 0.74f * tileTone, 1f);
            Color groutCol = new Color(0.18f, 0.21f, 0.25f, 1f);
            alb = Color.Lerp(groutCol, tileCol, grout);

            height = grout * (0.75f + 0.25f * n2);
            float metallic = Mathf.Lerp(0.02f, 0.10f, grout);
            float smoothness = Mathf.Lerp(0.18f, 0.76f + 0.10f * n1, grout);
            mg = new Color(metallic, metallic, metallic, smoothness);

            // Faint clinical cyan micro-seam reflection accent
            float seamGlow = (1f - grout) * 0.08f;
            em = new Color(seamGlow * 0.2f, seamGlow * 0.7f, seamGlow, 1f);
        }

        private static void EvalBrushedSteel(float u, float v, out Color alb, out float height, out Color mg, out Color em)
        {
            float streak = TileableFBM(u * 1.0f, v * 14f, 6f, 3);
            float fineStreak = TileableFBM(u * 2.0f, v * 42f, 8f, 2);
            float smudge = TileableFBM(u + 0.5f, v + 0.2f, 4f, 2);

            float val = 0.72f + 0.14f * streak + 0.08f * fineStreak - 0.06f * smudge;
            alb = new Color(val * 0.94f, val * 0.97f, val * 1.02f, 1f);

            height = 0.5f + 0.35f * streak + 0.15f * fineStreak;
            float metallic = 0.90f - 0.06f * smudge;
            float smoothness = Mathf.Clamp01(0.66f + 0.18f * streak - 0.14f * smudge);
            mg = new Color(metallic, metallic, metallic, smoothness);

            float ledAccent = Mathf.Pow(Mathf.Max(0f, streak), 3f) * 0.12f;
            em = new Color(ledAccent * 0.3f, ledAccent * 0.75f, ledAccent, 1f);
        }

        private static void EvalWoodCorkboard(float u, float v, out Color alb, out float height, out Color mg, out Color em)
        {
            float grain = TileableFBM(u * 2f, v * 8f, 6f, 3);
            float corkCell = TileableFBM(u, v, 22f, 3);
            float pinHole = Mathf.SmoothStep(0.18f, 0.26f, TileableFBM(u + 0.19f, v + 0.43f, 16f, 2));

            float tone = 0.65f + 0.25f * corkCell + 0.15f * grain;
            alb = new Color(0.66f * tone * pinHole, 0.48f * tone * pinHole, 0.32f * tone * pinHole, 1f);

            height = (0.4f + 0.6f * corkCell) * pinHole;
            mg = new Color(0.02f, 0.02f, 0.02f, 0.16f + 0.12f * corkCell);
            em = Color.black;
        }

        private static void EvalCrumpledPaper(float u, float v, out Color alb, out float height, out Color mg, out Color em)
        {
            // Sharp ridge Voronoi-like creases for crumpled paper
            float f1 = TileableFBM(u, v, 5f, 3);
            float f2 = TileableFBM(u + 0.41f, v + 0.17f, 11f, 3);
            float crease1 = 1f - Mathf.Abs(f1 * 2f - 1f);
            float crease2 = 1f - Mathf.Abs(f2 * 2f - 1f);
            float combinedCrease = Mathf.Clamp01(crease1 * 0.65f + crease2 * 0.35f);
            float fiber = TileableFBM(u, v, 32f, 2);

            float shade = 0.76f + 0.18f * combinedCrease + 0.06f * fiber;
            alb = new Color(0.92f * shade, 0.89f * shade, 0.82f * shade, 1f);

            height = combinedCrease * 0.85f + fiber * 0.15f;
            mg = new Color(0f, 0f, 0f, 0.14f + 0.10f * combinedCrease);

            // Subtle UV-reactive fiber specks
            float speck = fiber > 0.78f ? 0.15f : 0f;
            em = new Color(speck * 0.4f, speck * 0.8f, speck, 1f);
        }

        private static void EvalGlassSmears(float u, float v, out Color alb, out float height, out Color mg, out Color em)
        {
            float wipe = TileableFBM(u * 2.5f, v * 0.8f, 4f, 3);
            float smudge = TileableFBM(u + 0.63f, v + 0.29f, 9f, 3);
            float printRing = Mathf.Sin(Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 42f) * 0.5f + 0.5f;
            float printMask = Mathf.SmoothStep(0.32f, 0.12f, Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)));

            float smearAmount = Mathf.Clamp01(wipe * 0.45f + smudge * 0.4f + printRing * printMask * 0.55f);

            alb = Color.Lerp(new Color(0.82f, 0.90f, 0.95f, 0.88f), new Color(0.94f, 0.97f, 1f, 0.96f), smearAmount);
            height = 0.5f + smearAmount * 0.35f;

            // Clean glass is ultra-glossy (0.95), smeared areas drop to 0.45 for dramatic specular breakup
            float smoothness = Mathf.Lerp(0.95f, 0.42f, smearAmount);
            mg = new Color(0.08f, 0.08f, 0.08f, smoothness);

            float uvResidue = smearAmount * 0.18f;
            em = new Color(uvResidue * 0.35f, uvResidue * 0.85f, uvResidue, 1f);
        }

        private static Color[] HeightToNormalMap(float[,] heightMap, int w, int h, float strength)
        {
            Color[] normals = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                int ym = (y - 1 + h) % h;
                int yp = (y + 1) % h;
                for (int x = 0; x < w; x++)
                {
                    int xm = (x - 1 + w) % w;
                    int xp = (x + 1) % w;

                    float dX = (heightMap[xp, y] - heightMap[xm, y]) * strength;
                    float dY = (heightMap[x, yp] - heightMap[x, ym]) * strength;

                    Vector3 n = new Vector3(-dX, -dY, 1f).normalized;
                    normals[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            return normals;
        }

        private static float TileableFBM(float u, float v, float scale, int octaves)
        {
            float sum = 0f;
            float amp = 0.5f;
            float freq = scale;
            float norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * TileableValueNoise(u * freq, v * freq, Mathf.RoundToInt(freq));
                norm += amp;
                freq *= 2f;
                amp *= 0.5f;
            }
            return sum / Mathf.Max(0.0001f, norm);
        }

        private static float TileableValueNoise(float x, float y, int period)
        {
            int p = Mathf.Max(1, period);
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float fx = x - xi;
            float fy = y - yi;

            float sx = fx * fx * (3f - 2f * fx);
            float sy = fy * fy * (3f - 2f * fy);

            int x0 = ((xi % p) + p) % p;
            int x1 = (x0 + 1) % p;
            int y0 = ((yi % p) + p) % p;
            int y1 = (y0 + 1) % p;

            float n00 = Hash2D(x0, y0);
            float n10 = Hash2D(x1, y0);
            float n01 = Hash2D(x0, y1);
            float n11 = Hash2D(x1, y1);

            float nx0 = Mathf.Lerp(n00, n10, sx);
            float nx1 = Mathf.Lerp(n01, n11, sx);
            return Mathf.Lerp(nx0, nx1, sy);
        }

        private static float Hash2D(int x, int y)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263;
                n = (n ^ (n >> 13)) * 1274126177;
                n = n ^ (n >> 16);
                return (n & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        private static void SavePNG(Color[] pixels, int w, int h, string path)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void ConfigureTextureImporter(string path, bool isNormal, bool isSRGB)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = isSRGB;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 4;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }

        private static Color ExtractBaseColor(Material mat)
        {
            if (mat == null) return Color.white;
            if (mat.HasProperty("_BaseColor")) return mat.GetColor("_BaseColor");
            if (mat.HasProperty("baseColorFactor")) return mat.GetColor("baseColorFactor");
            if (mat.HasProperty("_Color")) return mat.GetColor("_Color");
            return Color.white;
        }

        private static float ExtractMetallic(Material mat, PBRSurfaceKind kind)
        {
            if (mat != null)
            {
                if (mat.HasProperty("_Metallic")) return mat.GetFloat("_Metallic");
                if (mat.HasProperty("metallicFactor")) return mat.GetFloat("metallicFactor");
            }
            return kind == PBRSurfaceKind.BrushedSteel ? 0.85f : 0.08f;
        }

        private static float ExtractSmoothness(Material mat, PBRSurfaceKind kind)
        {
            if (mat != null)
            {
                if (mat.HasProperty("_Smoothness")) return mat.GetFloat("_Smoothness");
                if (mat.HasProperty("roughnessFactor")) return 1f - mat.GetFloat("roughnessFactor");
            }
            return kind == PBRSurfaceKind.GlassSmears ? 0.88f : 0.55f;
        }

        private static Color ExtractEmission(Material mat)
        {
            if (mat == null) return Color.black;
            if (mat.HasProperty("_EmissionColor")) return mat.GetColor("_EmissionColor");
            if (mat.HasProperty("emissiveFactor")) return mat.GetColor("emissiveFactor");
            return Color.black;
        }

        private static Texture GetFirstTexture(Material mat, params string[] props)
        {
            foreach (string p in props)
            {
                if (mat.HasProperty(p))
                {
                    Texture t = mat.GetTexture(p);
                    if (t != null) return t;
                }
            }
            return null;
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name.Replace(' ', '_');
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
