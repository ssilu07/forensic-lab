using ForensicLab.Core;
using ForensicLab.CrimeScene;
using ForensicLab.Deduction;
using ForensicLab.LabStations;
using ForensicLab.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ForensicLab.Editor
{
    public static class ForensicLabSceneBuilder
    {
        [MenuItem("ForensicLab/Build Complete 3D Scene & Pilot Case")]
        public static void BuildCompleteProjectScene()
        {
            EnsureFolder("Assets/ForensicLab/Data");
            EnsureFolder("Assets/ForensicLab/Materials");
            ProceduralPBRTextures.GenerateAndUpgradeAll();

            string casePath = "Assets/ForensicLab/Data/CaseData_Pilot01.asset";
            CaseDataSO caseAsset = AssetDatabase.LoadAssetAtPath<CaseDataSO>(casePath);
            if (caseAsset == null)
            {
                caseAsset = ScriptableObject.CreateInstance<CaseDataSO>();
                caseAsset.InitializePilotCase01();
                AssetDatabase.CreateAsset(caseAsset, casePath);
            }
            else
            {
                caseAsset.InitializePilotCase01();
                EditorUtility.SetDirty(caseAsset);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.027f, 0.043f, 0.07f);
            RenderSettings.fogDensity = 0.045f;

            // Global Managers
            GameObject managersRoot = new GameObject("--- MANAGERS ---");
            var gsm = managersRoot.AddComponent<GameStateManager>();
            gsm.activeCase = caseAsset;
            managersRoot.AddComponent<ForensicAudioManager>();
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // URP Post-Processing Volume (Clinical Noir: ACES Tonemapping, Bloom, Vignette, Color Adjustments)
            GameObject volObj = new GameObject("GlobalPostProcessVolume");
            var vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.88f);
            bloom.intensity.Override(1.25f);
            bloom.scatter.Override(0.68f);
            bloom.highQualityFiltering.Override(true);
            bloom.tint.Override(new Color(0.86f, 0.94f, 1.0f));

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.Override(TonemappingMode.ACES);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.15f);
            colorAdj.contrast.Override(16f);
            colorAdj.saturation.Override(-8f);
            colorAdj.colorFilter.Override(new Color(0.95f, 0.98f, 1.04f));

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.34f);
            vignette.smoothness.Override(0.42f);
            vignette.rounded.Override(true);
            vignette.color.Override(new Color(0.02f, 0.03f, 0.06f));

            AssetDatabase.CreateAsset(profile, "Assets/ForensicLab/Data/ForensicVolumeProfile.asset");
            vol.sharedProfile = profile;

            // Crime Scene (3 Locations + Inspection Rig)
            GameObject crimeSceneRoot = BuildCrimeScene(gsm, out Camera csCam, out CrimeSceneToolController toolCtrl);
            gsm.crimeSceneRoot = crimeSceneRoot;
            gsm.crimeSceneCamera = csCam;
            CaseLocationBuilder.Build(gsm);

            // 6-Station 3D Forensic Lab Workbench
            GameObject labRoot = BuildForensicLab(out Camera labCam, out var chrom, out var flame, out var gel, out var blood, out var math, out var fp);
            gsm.forensicLabRoot = labRoot;
            gsm.forensicLabCamera = labCam;

            // 3D Suspect Interrogation Room
            GameObject intRoot = BuildInterrogationRoom(out Camera intCam);
            gsm.interrogationRoot = intRoot;
            gsm.interrogationCamera = intCam;

            // Deduction Corkboard
            GameObject deductionRoot = BuildDeductionBoard(out Camera dedCam);
            gsm.deductionBoardRoot = deductionRoot;
            gsm.deductionBoardCamera = dedCam;

            // Glassmorphic HUD Canvas
            GameObject hudObj = new GameObject("ForensicHUDCanvas");
            var hud = hudObj.AddComponent<ForensicHUDController>();
            hud.toolController = toolCtrl;
            hud.chromatographyStation = chrom;
            hud.flameTestStation = flame;
            hud.gelStation = gel;
            hud.bloodTypingStation = blood;
            hud.mathCalculator = math;
            hud.fingerprintMatcher = fp;

            string scenePath = "Assets/Scenes/ForensicLabScene.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ForensicLab] Complete Unity 6 URP 3D Scene with 45 .GLB assets built successfully!");
        }

        private static GameObject BuildCrimeScene(GameStateManager gsm, out Camera csCam, out CrimeSceneToolController toolCtrl)
        {
            GameObject root = new GameObject("CrimeScene_Root");

            // Noir Cinematic Lighting
            GameObject dirLightObj = new GameObject("NoirKeyLight");
            dirLightObj.transform.SetParent(root.transform, false);
            dirLightObj.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            var dl = dirLightObj.AddComponent<Light>();
            dl.type = LightType.Directional;
            dl.intensity = 0.55f;
            dl.color = new Color(0.62f, 0.76f, 0.94f);
            dl.shadows = LightShadows.Soft;

            // Camera + UV Flashlight + Close-Up Inspection Anchor
            GameObject camObj = new GameObject("CrimeSceneCamera");
            camObj.transform.SetParent(root.transform, false);
            camObj.transform.position = new Vector3(0f, 1.65f, -3.0f);
            camObj.transform.rotation = Quaternion.Euler(10f, 0f, 0f);
            csCam = camObj.AddComponent<Camera>();
            csCam.clearFlags = CameraClearFlags.SolidColor;
            csCam.backgroundColor = new Color(0.03f, 0.04f, 0.07f);
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            GameObject spotObj = new GameObject("UV_FlashlightSpot");
            spotObj.transform.SetParent(camObj.transform, false);
            var spot = spotObj.AddComponent<Light>();
            spot.type = LightType.Spot; spot.range = 14f; spot.spotAngle = 32f;
            spot.shadows = LightShadows.Soft;
            spot.shadowStrength = 0.78f;

            var mistGo = CreateParticleSystem(camObj.transform, "LuminolMist", new Color(0.3f, 0.85f, 1f, 0.45f), 0.08f, 1.5f, false);

            // Close-Up 3D Item Inspection Rig attached to camera
            var inspectCtrl = root.AddComponent<ItemInspectionController>();
            inspectCtrl.inspectionCamera = csCam;
            GameObject anchor = new GameObject("InspectAnchor");
            anchor.transform.SetParent(camObj.transform, false);
            anchor.transform.localPosition = new Vector3(-0.28f, -0.02f, 1.15f);
            inspectCtrl.inspectAnchor = anchor.transform;
            var inspectLight = new GameObject("InspectKeyLight").AddComponent<Light>();
            inspectLight.transform.SetParent(camObj.transform, false);
            inspectLight.transform.localPosition = new Vector3(0.4f, 0.5f, 0.4f);
            inspectLight.type = LightType.Point; inspectLight.intensity = 2.8f; inspectLight.range = 4f; inspectLight.enabled = false;
            inspectCtrl.inspectKeyLight = inspectLight;

            // Ballistics Laser Line
            GameObject laserObj = new GameObject("BallisticsLaserLine");
            laserObj.transform.SetParent(root.transform, false);
            var lr = laserObj.AddComponent<LineRenderer>();
            lr.startWidth = 0.025f; lr.endWidth = 0.025f;
            lr.material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(3.5f, 0.1f, 0.15f, 1f) };
            lr.enabled = false;
            GameObject shooterInd = CreateLitBlock(root.transform, "ShooterOriginMarker", Vector3.zero, new Vector3(0.45f, 0.04f, 0.45f), new Color(0f, 0.94f, 1f));
            shooterInd.SetActive(false);

            toolCtrl = root.AddComponent<CrimeSceneToolController>();
            toolCtrl.sceneCamera = csCam;
            toolCtrl.flashlightSpot = spot;
            toolCtrl.luminolMistParticles = mistGo;
            toolCtrl.laserTrajectoryLine = lr;
            toolCtrl.shooterOriginIndicator = shooterInd.transform;

            var introCtrl = root.AddComponent<CaseBriefingIntroController>();
            introCtrl.targetCamera = csCam;
            introCtrl.toolController = toolCtrl;

            // --- LOCATION 1: LAB 4B ---
            GameObject lab4b = new GameObject("Loc_Lab4B");
            lab4b.transform.SetParent(root.transform, false);
            gsm.lab4bLocationRoot = lab4b;

            SpawnGLB("Environment/LabRoomShell.glb", lab4b.transform, Vector3.zero, Vector3.zero, 1f);
            SpawnGLB("Environment/FumeHood_Broken.glb", lab4b.transform, new Vector3(-2.2f, 0f, 2.9f), new Vector3(0, 180f, 0), 1f);
            SpawnGLB("Environment/LabWorkbench.glb", lab4b.transform, new Vector3(0f, 0f, 1.1f), Vector3.zero, 1f);
            SpawnGLB("Environment/Prop_Microscope.glb", lab4b.transform, new Vector3(1.05f, 0.92f, 1.2f), new Vector3(0, -25f, 0), 1f);
            SpawnGLB("Environment/Prop_Centrifuge.glb", lab4b.transform, new Vector3(-1.15f, 0.92f, 1.2f), new Vector3(0, 20f, 0), 1f);
            SpawnGLB("Environment/LabStool_Fallen.glb", lab4b.transform, new Vector3(1.55f, 0.18f, -0.15f), new Vector3(90f, 25f, 10f), 1f);
            SpawnGLB("Environment/LabSafetyProps.glb", lab4b.transform, new Vector3(2.1f, 0f, 3.5f), new Vector3(0, 180f, 0), 1f);
            SpawnGLB("Tools_Clues/Clue_CrimeSceneTape.glb", lab4b.transform, new Vector3(-1.8f, 0f, 2.2f), new Vector3(0, 20f, 0), 1f);
            SpawnGLB("Tools_Clues/Clue_ChalkOutline.glb", lab4b.transform, new Vector3(0.6f, 0f, -0.8f), new Vector3(0, 22f, 0), 1f);
            SpawnGLB("Tools_Clues/Tool_BallisticsTripod.glb", lab4b.transform, new Vector3(-1.4f, 0f, 1.2f), new Vector3(0, 22f, 0), 1f);

            // Clues in Lab 4B
            SpawnGLBClue("Tools_Clues/Clue_RansomNote.glb", lab4b.transform, new Vector3(-0.75f, 0.92f, 0.9f), new Vector3(0, 15f, 0), 1f, "ev_ransom_note");
            SpawnGLBClue("Tools_Clues/Clue_ShatteredGlassAndPowder.glb", lab4b.transform, new Vector3(-1.85f, 0f, 2.1f), new Vector3(0, 20f, 0), 1f, "ev_copper_powder");
            SpawnGLBClue("Tools_Clues/Clue_CryoVialRack.glb", lab4b.transform, new Vector3(0.15f, 0.92f, 1.05f), new Vector3(0, -10f, 0), 1f, "ev_dna_swab");

            // Luminol Trail
            GameObject lumQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            lumQuad.name = "Ev_LuminolBloodTrail";
            lumQuad.transform.SetParent(lab4b.transform, false);
            lumQuad.transform.position = new Vector3(-1.1f, 0.015f, 2.0f);
            lumQuad.transform.rotation = Quaternion.Euler(90f, 25f, 0f);
            lumQuad.transform.localScale = new Vector3(1.6f, 2.2f, 1f);
            Shader lumShader = Shader.Find("ForensicLab/URP_LuminolReveal");
            Material lumMat = new Material(lumShader != null ? lumShader : Shader.Find("Universal Render Pipeline/Unlit"));
            Texture2D maskTex = ProceduralUITextures.CreateBloodTrailMask();
            AssetDatabase.CreateAsset(maskTex, "Assets/ForensicLab/Data/LuminolMask.asset");
            lumMat.SetTexture("_MainTex", maskTex);
            lumMat.SetColor("_GlowColor", new Color(0f, 0.941f, 1f, 1f));
            lumMat.SetFloat("_EmissionIntensity", 4.5f);
            AssetDatabase.CreateAsset(lumMat, "Assets/ForensicLab/Materials/LuminolTrailMat.mat");
            lumQuad.GetComponent<Renderer>().sharedMaterial = lumMat;
            var lumEv = lumQuad.AddComponent<EvidenceInteractable>();
            lumEv.evidenceId = "ev_luminol_blood";
            lumEv.requiresLuminolReveal = true;

            // Ballistics Impact Points
            var bp1 = CreateLitBlock(lab4b.transform, "Ballistics_ShatteredGlass", new Vector3(-2.0f, 1.45f, 2.45f), new Vector3(0.22f, 0.22f, 0.06f), new Color(0.95f, 0.25f, 0.2f));
            var bEv1 = bp1.AddComponent<EvidenceInteractable>(); bEv1.isBallisticsImpactPoint = true; bEv1.ballisticsPointIndex = 0;
            var bp2 = CreateLitBlock(lab4b.transform, "Ballistics_WallImpact", new Vector3(-2.3f, 1.32f, 3.95f), new Vector3(0.22f, 0.22f, 0.08f), new Color(0.95f, 0.25f, 0.2f));
            var bEv2 = bp2.AddComponent<EvidenceInteractable>(); bEv2.isBallisticsImpactPoint = true; bEv2.ballisticsPointIndex = 1;

            // Lab 4B Clinical Noir Overhead & Cyan Rim Lights
            CreateNoirSpotLight(lab4b.transform, "Lab4B_OverheadKey", new Vector3(0f, 3.4f, 1.1f), new Vector3(90f, 0f, 0f), new Color(0.84f, 0.92f, 1f), 4.2f, 9f, 68f, true);
            CreateNoirSpotLight(lab4b.transform, "Lab4B_CyanRimLight", new Vector3(-2.8f, 2.6f, 3.8f), new Vector3(32f, 145f, 0f), new Color(0.16f, 0.76f, 1f), 3.6f, 10f, 60f, true);

            // --- LOCATION 2: COLD STORAGE VAULT ---
            GameObject vault = new GameObject("Loc_ColdVault");
            vault.transform.SetParent(root.transform, false);
            gsm.vaultLocationRoot = vault;
            CreateLitBlock(vault.transform, "VaultFloor", new Vector3(0, -0.05f, 0), new Vector3(8f, 0.1f, 8f), new Color(0.08f, 0.14f, 0.20f));
            SpawnGLB("Environment/LabWorkbench.glb", vault.transform, new Vector3(0f, 0f, 1.2f), Vector3.zero, 1f);
            SpawnGLB("Tools_Clues/Prop_EvidenceBoxes.glb", vault.transform, new Vector3(-1.8f, 0f, 2.2f), Vector3.zero, 1f);
            SpawnGLBClue("Tools_Clues/Clue_GlassBeaker.glb", vault.transform, new Vector3(0.45f, 0.92f, 1.0f), Vector3.zero, 1.2f, "ev_fingerprint_beaker");
            SpawnGLBClue("Lab_Stations/ForensicThermometer.glb", vault.transform, new Vector3(-0.55f, 0.92f, 1.0f), new Vector3(0, 12f, 0), 1.6f, "ev_spatter_cooling");
            CreateNoirSpotLight(vault.transform, "Vault_FrostKeySpot", new Vector3(0f, 3.3f, 1.1f), new Vector3(85f, 0f, 0f), new Color(0.68f, 0.88f, 1f), 4.6f, 10f, 70f, true);
            CreateNoirSpotLight(vault.transform, "Vault_IceRimLight", new Vector3(2.2f, 2.4f, 3.2f), new Vector3(28f, -140f, 0f), new Color(0.18f, 0.84f, 1f), 3.8f, 9f, 58f, true);
            vault.SetActive(false);

            // --- LOCATION 3: LOADING DOCK ---
            GameObject dock = new GameObject("Loc_LoadingDock");
            dock.transform.SetParent(root.transform, false);
            gsm.dockLocationRoot = dock;
            CreateLitBlock(dock.transform, "DockFloor", new Vector3(0, -0.05f, 0), new Vector3(8f, 0.1f, 8f), new Color(0.12f, 0.12f, 0.14f));
            SpawnGLB("Environment/LabWorkbench.glb", dock.transform, new Vector3(0f, 0f, 1.2f), Vector3.zero, 1f);
            SpawnGLB("Tools_Clues/Prop_EvidenceBoxes.glb", dock.transform, new Vector3(1.8f, 0f, 2.4f), Vector3.zero, 1f);
            SpawnGLBClue("Tools_Clues/Clue_RansomNote.glb", dock.transform, new Vector3(-0.4f, 0.92f, 1.0f), new Vector3(0, -12f, 0), 1.2f, "ev_dock_logbook");
            SpawnGLBClue("Tools_Clues/Clue_ShatteredGlassAndPowder.glb", dock.transform, new Vector3(0.65f, 0f, 0.2f), new Vector3(0, 30f, 0), 1.2f, "ev_dock_boots");
            CreateNoirSpotLight(dock.transform, "Dock_SodiumKeySpot", new Vector3(-0.3f, 3.5f, 1.0f), new Vector3(82f, 10f, 0f), new Color(1f, 0.76f, 0.42f), 4.4f, 11f, 72f, true);
            CreateNoirSpotLight(dock.transform, "Dock_MoonRimLight", new Vector3(2.4f, 2.6f, 3.4f), new Vector3(30f, -145f, 0f), new Color(0.32f, 0.58f, 0.98f), 3.6f, 10f, 60f, true);
            dock.SetActive(false);

            ApplyCrimeSceneLighting(root, lab4b, vault, dock);
            return root;
        }

        [MenuItem("ForensicLab/Refresh Crime Scene Lighting")]
        public static void RefreshCrimeSceneLighting()
        {
            var gsm = UnityEngine.Object.FindFirstObjectByType<GameStateManager>(FindObjectsInactive.Include);
            if (gsm == null)
            {
                Debug.LogError("No GameStateManager in the open scene.");
                return;
            }
            ApplyCrimeSceneLighting(gsm.crimeSceneRoot, gsm.lab4bLocationRoot, gsm.vaultLocationRoot, gsm.dockLocationRoot);
            EditorSceneManager.MarkAllScenesDirty();
        }

        /// <summary>
        /// Keeps the three crime scene locations readable on a phone screen. The mobile renderer allows only 4 extra
        /// lights per object and Lab 4B already uses them all (with the flashlight), so its existing lights are
        /// strengthened instead of adding more. Surfaces are dark by design, so an exposure lift does the rest; its
        /// volume lives under the crime scene root and is therefore off in the lab and the other rooms.
        /// </summary>
        private static void ApplyCrimeSceneLighting(GameObject crimeSceneRoot, GameObject lab4b, GameObject vault, GameObject dock)
        {
            crimeSceneRoot.transform.Find("NoirKeyLight").GetComponent<Light>().intensity = 2.2f;
            SetSpot(lab4b, "Lab4B_OverheadKey", 10f, 110f);
            SetSpot(vault, "Vault_FrostKeySpot", 11f, 110f);
            SetSpot(dock, "Dock_SodiumKeySpot", 10.5f, 110f);
            SetFill(vault, "Vault_FrontFill", new Color(0.72f, 0.88f, 1f));
            SetFill(dock, "Dock_FrontFill", new Color(1f, 0.86f, 0.66f));

            const string profilePath = "Assets/ForensicLab/Data/CrimeSceneExposure.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            if (!profile.TryGet(out ColorAdjustments exposure))
            {
                exposure = profile.Add<ColorAdjustments>(false);
                exposure.name = nameof(ColorAdjustments);
                AssetDatabase.AddObjectToAsset(exposure, profile);
            }
            exposure.postExposure.Override(1.6f);
            exposure.contrast.Override(0f);
            EditorUtility.SetDirty(exposure);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);

            var volumeTransform = crimeSceneRoot.transform.Find("CrimeSceneExposure");
            var volume = volumeTransform != null
                ? volumeTransform.GetComponent<Volume>()
                : new GameObject("CrimeSceneExposure").AddComponent<Volume>();
            volume.transform.SetParent(crimeSceneRoot.transform, false);
            volume.isGlobal = true;
            volume.priority = 5f;
            volume.sharedProfile = profile;
        }

        private static void SetSpot(GameObject location, string name, float intensity, float angle)
        {
            var l = location.transform.Find(name).GetComponent<Light>();
            l.intensity = intensity;
            l.spotAngle = angle;
        }

        private static void SetFill(GameObject location, string name, Color color)
        {
            var existing = location.transform.Find(name);
            var l = existing != null ? existing.GetComponent<Light>() : new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(location.transform, false);
            l.transform.localPosition = new Vector3(0f, 2.6f, -1.6f);
            l.type = LightType.Point;
            l.color = color;
            l.intensity = 6f;
            l.range = 11f;
            l.shadows = LightShadows.None;
        }

        private static GameObject BuildForensicLab(
            out Camera labCam,
            out ChromatographyStation chrom,
            out FlameTestStation flame,
            out GelElectrophoresisStation gel,
            out BloodTypingStation blood,
            out ForensicMathCalculator math,
            out FingerprintMatcher fp)
        {
            GameObject root = new GameObject("ForensicLab_Workbench");

            // Clinical Overhead Surgical Lighting + Soft Fill (no dark void)
            GameObject lightObj = new GameObject("LabWorkLight");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.rotation = Quaternion.Euler(52f, 18f, 0f);
            var dl = lightObj.AddComponent<Light>();
            dl.type = LightType.Directional; dl.intensity = 1.35f; dl.color = new Color(0.95f, 0.98f, 1f); dl.shadows = LightShadows.Soft;

            CreateNoirSpotLight(root.transform, "SurgicalOverhead_Left", new Vector3(-0.85f, 2.55f, -0.15f), new Vector3(88f, 0f, 0f), new Color(0.96f, 0.99f, 1f), 4.6f, 5.5f, 68f, true);
            CreateNoirSpotLight(root.transform, "SurgicalOverhead_Right", new Vector3(0.35f, 2.55f, -0.15f), new Vector3(88f, 0f, 0f), new Color(0.96f, 0.99f, 1f), 4.6f, 5.5f, 68f, true);

            var fillLight = new GameObject("LabAmbientFill").AddComponent<Light>();
            fillLight.transform.SetParent(root.transform, false);
            fillLight.transform.localPosition = new Vector3(-0.3f, 1.85f, -1.35f);
            fillLight.type = LightType.Point; fillLight.color = new Color(0.82f, 0.92f, 1.0f); fillLight.intensity = 2.4f; fillLight.range = 7.5f;

            GameObject camObj = new GameObject("LabCamera");
            camObj.transform.SetParent(root.transform, false);
            camObj.transform.position = new Vector3(-0.35f, 1.45f, -1.65f);
            camObj.transform.rotation = Quaternion.Euler(24f, 0f, 0f);
            labCam = camObj.AddComponent<Camera>();
            labCam.clearFlags = CameraClearFlags.SolidColor; labCam.backgroundColor = new Color(0.11f, 0.16f, 0.22f);
            labCam.nearClipPlane = 0.05f;
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            camObj.AddComponent<ForensicLabCameraController>();

            // Step Spotlight Highlighter
            var highlighterGo = new GameObject("LabStepHighlighter");
            highlighterGo.transform.SetParent(root.transform, false);
            highlighterGo.AddComponent<LabStepHighlighter>();

            // Realistic Well-Lit Forensic Lab Room Enclosure (clinical tiled walls, ceiling, surgical panels, fume hood, props)
            BuildLabRoomEnclosure(root.transform);

            SpawnGLB("Environment/LabRoomShell.glb", root.transform, new Vector3(0, 0, -1.2f), Vector3.zero, 1f);
            SpawnGLB("Environment/LabWorkbench.glb", root.transform, new Vector3(-0.3f, 0, 0f), Vector3.zero, 1f);
            SpawnGLB("Icons/Icon_DNAHelix3D.glb", root.transform, new Vector3(0.88f, 0.94f, 0.22f), Vector3.zero, 0.75f);

            // PBR Brushed Steel Benchtop Surface + Station Lab Mats
            var benchSurface = GameObject.CreatePrimitive(PrimitiveType.Cube);
            benchSurface.name = "PBR_BrushedSteelBenchtop";
            benchSurface.transform.SetParent(root.transform, false);
            benchSurface.transform.localPosition = new Vector3(-0.32f, 0.905f, -0.15f);
            benchSurface.transform.localScale = new Vector3(2.25f, 0.025f, 1.05f);
            var steelMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            steelMat.color = new Color(0.68f, 0.73f, 0.78f);
            steelMat.SetFloat("_Metallic", 0.82f);
            steelMat.SetFloat("_Smoothness", 0.68f);
            benchSurface.GetComponent<Renderer>().sharedMaterial = steelMat;

            // Station Mats (dark-slate anti-static mats for crisp visual contrast)
            Vector3[] matCenters = {
                new Vector3(-1.15f, 0.919f, 0f),
                new Vector3(-0.45f, 0.919f, 0f),
                new Vector3(0.25f, 0.919f, 0f),
                new Vector3(-1.00f, 0.919f, -0.35f),
                new Vector3(-0.30f, 0.919f, -0.35f),
                new Vector3(0.38f, 0.919f, -0.35f)
            };
            for (int m = 0; m < matCenters.Length; m++)
            {
                var matObj = CreateLitBlock(root.transform, $"StationMat_{m}", matCenters[m], new Vector3(0.56f, 0.004f, 0.34f), new Color(0.11f, 0.15f, 0.21f));
                Object.DestroyImmediate(matObj.GetComponent<Collider>());
            }

            // Station A: Chromatography
            GameObject stA = new GameObject("StationA_Chromatography");
            stA.transform.SetParent(root.transform, false); stA.transform.position = new Vector3(-1.15f, 0.92f, 0f);
            chrom = stA.AddComponent<ChromatographyStation>();
            chrom.beakerTarget = SpawnGLB("Lab_Stations/ChromatographyJar.glb", stA.transform, Vector3.zero, Vector3.zero, 1.4f).transform;
            chrom.filterPaperPackTransform = SpawnGLB("Lab_Stations/FilterPaperStrips.glb", stA.transform, new Vector3(0.22f, 0, 0), Vector3.zero, 1.4f).transform;
            chrom.stripTransforms = new Transform[4];
            for (int s = 0; s < 4; s++)
            {
                var strip = CreateLitBlock(stA.transform, $"Strip_{s}", new Vector3(-0.15f + s * 0.10f, 0.18f, 0), new Vector3(0.04f, 0.24f, 0.006f), Color.white);
                chrom.stripTransforms[s] = strip.transform;
                for (int b = 0; b < 4; b++) CreateLitBlock(strip.transform, $"Band_{b}", Vector3.zero, new Vector3(0.95f, 0.06f, 1.4f), Color.clear);
            }
            chrom.solventFrontMarker = CreateLitBlock(stA.transform, "SolventFront", new Vector3(0, 0.08f, -0.02f), new Vector3(0.42f, 0.006f, 0.01f), Color.cyan).transform;
            var caliperObj = SpawnGLB("Lab_Stations/VernierCaliper.glb", stA.transform, new Vector3(0, 0.12f, -0.04f), Vector3.zero, 1.3f);
            var rulerLine = CreateLitBlock(caliperObj.transform, "DigitalRulerLine", Vector3.zero, new Vector3(0.34f, 0.004f, 0.006f), new Color(1f, 0.8f, 0.1f));
            chrom.digitalRulerTransform = caliperObj.transform;

            // Station B: Flame Test
            GameObject stB = new GameObject("StationB_FlameTest");
            stB.transform.SetParent(root.transform, false); stB.transform.position = new Vector3(-0.45f, 0.92f, 0f);
            flame = stB.AddComponent<FlameTestStation>();
            flame.bunsenBurnerTransform = SpawnGLB("Lab_Stations/BunsenBurner.glb", stB.transform, Vector3.zero, Vector3.zero, 1.6f).transform;
            flame.watchGlassTransform = SpawnGLB("Lab_Stations/WatchGlass.glb", stB.transform, new Vector3(-0.22f, 0, 0.1f), Vector3.zero, 1.5f).transform;
            flame.hclDropperTransform = SpawnGLB("Lab_Stations/HClDropperBottle.glb", stB.transform, new Vector3(0.22f, 0, 0.1f), Vector3.zero, 1.5f).transform;
            flame.bunsenFlameParticles = CreateParticleSystem(stB.transform, "BunsenFlame", new Color(0.15f, 0.55f, 1f), 0.06f, 0.9f, true);
            flame.bunsenFlameParticles.transform.localPosition = new Vector3(0, 0.22f, 0);
            var fLight = new GameObject("FlameLight").AddComponent<Light>();
            fLight.transform.SetParent(stB.transform, false); fLight.transform.localPosition = new Vector3(0, 0.26f, 0);
            fLight.type = LightType.Point; fLight.range = 2.0f; fLight.intensity = 2.5f; flame.flamePointLight = fLight;
            flame.wireLoopTransform = SpawnGLB("Lab_Stations/InoculatingLoop.glb", stB.transform, new Vector3(-0.16f, 0.10f, 0), Vector3.zero, 1.4f).transform;
            flame.litmusStripRenderer = CreateLitBlock(stB.transform, "LitmusStrip", new Vector3(0.16f, 0.03f, 0), new Vector3(0.04f, 0.01f, 0.14f), Color.white).GetComponent<Renderer>();
            flame.acidFizzParticles = CreateParticleSystem(stB.transform, "AcidFizz", Color.white, 0.03f, 0.7f, false);
            flame.acidFizzParticles.transform.localPosition = new Vector3(-0.22f, 0.06f, 0.1f);

            // Station C: DNA Gel Electrophoresis
            GameObject stC = new GameObject("StationC_GelElectrophoresis");
            stC.transform.SetParent(root.transform, false); stC.transform.position = new Vector3(0.25f, 0.92f, 0f);
            gel = stC.AddComponent<GelElectrophoresisStation>();
            SpawnGLB("Lab_Stations/GelTank.glb", stC.transform, Vector3.zero, Vector3.zero, 1.4f);
            gel.dcPowerSupplyTransform = SpawnGLB("Lab_Stations/DCPowerSupply.glb", stC.transform, new Vector3(0.28f, 0, -0.05f), Vector3.zero, 1.3f).transform;
            gel.micropipetteTransform = SpawnGLB("Lab_Stations/MicropipetteSet.glb", stC.transform, new Vector3(-0.28f, 0, 0.05f), Vector3.zero, 1.3f).transform;
            gel.gelBlockRenderer = CreateLitBlock(stC.transform, "AgaroseGel", new Vector3(0, 0.04f, 0), new Vector3(0.34f, 0.06f, 0.30f), new Color(0.25f, 0.35f, 0.48f)).GetComponent<Renderer>();
            gel.gelLanes = new Transform[4];
            for (int l = 0; l < 4; l++)
            {
                var laneObj = new GameObject($"Lane_{l}"); laneObj.transform.SetParent(stC.transform, false);
                laneObj.transform.localPosition = new Vector3(-0.105f + l * 0.07f, 0.072f, 0.11f);
                gel.gelLanes[l] = laneObj.transform;
                for (int b = 0; b < 4; b++) CreateLitBlock(laneObj.transform, $"DNABand_{b}", Vector3.zero, new Vector3(0.045f, 0.008f, 0.014f), new Color(1f, 0.45f, 0.1f));
            }
            gel.cathodeBubbleParticles = CreateParticleSystem(stC.transform, "CathodeBubbles", Color.white, 0.02f, 0.6f, true);
            gel.cathodeBubbleParticles.transform.localPosition = new Vector3(0, 0.06f, 0.14f);
            gel.anodeBubbleParticles = CreateParticleSystem(stC.transform, "AnodeBubbles", Color.red, 0.02f, 0.6f, true);
            gel.anodeBubbleParticles.transform.localPosition = new Vector3(0, 0.06f, -0.14f);

            // Station D: Blood Typing
            GameObject stD = new GameObject("StationD_BloodTyping");
            stD.transform.SetParent(root.transform, false); stD.transform.position = new Vector3(-1.0f, 0.92f, -0.35f);
            blood = stD.AddComponent<BloodTypingStation>();
            SpawnGLB("Lab_Stations/SerologySlide_3Well.glb", stD.transform, Vector3.zero, Vector3.zero, 1.8f);
            blood.antiAWellRenderer = CreateLitBlock(stD.transform, "AntiAWell", new Vector3(-0.13f, 0.025f, 0), new Vector3(0.09f, 0.01f, 0.09f), Color.white).GetComponent<Renderer>();
            blood.antiBWellRenderer = CreateLitBlock(stD.transform, "AntiBWell", new Vector3(0f, 0.025f, 0), new Vector3(0.09f, 0.01f, 0.09f), Color.white).GetComponent<Renderer>();
            blood.antiRhWellRenderer = CreateLitBlock(stD.transform, "AntiRhWell", new Vector3(0.13f, 0.025f, 0), new Vector3(0.09f, 0.01f, 0.09f), Color.white).GetComponent<Renderer>();
            blood.antiAClumps = CreateClumpCluster(blood.antiAWellRenderer.transform);
            blood.antiBClumps = CreateClumpCluster(blood.antiBWellRenderer.transform);
            blood.antiRhClumps = CreateClumpCluster(blood.antiRhWellRenderer.transform);

            // Station E: Forensic Math
            GameObject stE = new GameObject("StationE_ForensicMath");
            stE.transform.SetParent(root.transform, false); stE.transform.position = new Vector3(-0.30f, 0.92f, -0.35f);
            math = stE.AddComponent<ForensicMathCalculator>();
            SpawnGLB("Lab_Stations/ForensicThermometer.glb", stE.transform, new Vector3(-0.2f, 0, 0.05f), Vector3.zero, 1.5f);
            SpawnGLB("Lab_Stations/L_PhotoScaleRuler.glb", stE.transform, new Vector3(0.15f, 0, 0.05f), Vector3.zero, 1.5f);
            var dropObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dropObj.name = "EllipticalBloodDrop";
            dropObj.transform.SetParent(stE.transform, false);
            dropObj.transform.localPosition = new Vector3(0, 0.017f, 0);
            dropObj.transform.localScale = new Vector3(0.06f, 0.005f, 0.12f);
            dropObj.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.58f, 0.02f, 0.04f) };
            math.bloodDropMesh = dropObj.transform;
            math.angleTrajectoryRod = CreateLitBlock(stE.transform, "TrajectoryRod", new Vector3(0, 0.02f, 0), new Vector3(0.01f, 0.01f, 0.25f), Color.cyan).transform;

            // Station F: Fingerprint Matcher
            GameObject stF = new GameObject("StationF_Fingerprint");
            stF.transform.SetParent(root.transform, false); stF.transform.position = new Vector3(0.38f, 0.92f, -0.35f);
            fp = stF.AddComponent<FingerprintMatcher>();
            fp.magneticBrushTransform = SpawnGLB("Lab_Stations/MagneticPowderBrush.glb", stF.transform, new Vector3(-0.2f, 0, 0.05f), Vector3.zero, 1.5f).transform;
            fp.magnifyingLoupeTransform = SpawnGLB("Lab_Stations/MagnifyingLoupe.glb", stF.transform, new Vector3(0.2f, 0, 0.05f), Vector3.zero, 1.5f).transform;
            fp.latentPrintRenderer = CreateLitBlock(stF.transform, "PrintCard", new Vector3(0, 0.02f, 0), new Vector3(0.18f, 0.01f, 0.22f), new Color(0.2f, 0.25f, 0.35f)).GetComponent<Renderer>();
            fp.minutiaeMarkers = new Transform[3];
            for (int m = 0; m < 3; m++)
                fp.minutiaeMarkers[m] = CreateLitBlock(stF.transform, $"Minutia_{m}", new Vector3(-0.04f + m * 0.04f, 0.03f, -0.02f + m * 0.03f), new Vector3(0.02f, 0.02f, 0.02f), Color.yellow).transform;

            return root;
        }

        private static GameObject BuildInterrogationRoom(out Camera intCam)
        {
            GameObject root = new GameObject("InterrogationRoom_Root");
            GameObject camObj = new GameObject("InterrogationCamera");
            camObj.transform.SetParent(root.transform, false);
            camObj.transform.position = new Vector3(0, 1.45f, -1.65f);
            camObj.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
            intCam = camObj.AddComponent<Camera>();
            intCam.clearFlags = CameraClearFlags.SolidColor; intCam.backgroundColor = new Color(0.04f, 0.05f, 0.08f);
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            var lamp = new GameObject("InterrogationOverheadLamp").AddComponent<Light>();
            lamp.transform.SetParent(root.transform, false); lamp.transform.position = new Vector3(0, 2.55f, 0.25f);
            lamp.transform.rotation = Quaternion.Euler(82f, 0f, 0f);
            lamp.type = LightType.Spot; lamp.spotAngle = 62f; lamp.intensity = 4.8f; lamp.range = 8f;
            lamp.color = new Color(1f, 0.90f, 0.72f);
            lamp.shadows = LightShadows.Soft;
            lamp.shadowStrength = 0.82f;

            CreateNoirSpotLight(root.transform, "Interrogation_SteelRimLight", new Vector3(1.1f, 2.25f, 2.1f), new Vector3(26f, -148f, 0f), new Color(0.28f, 0.62f, 1.0f), 4.0f, 7.5f, 56f, true);

            CreateLitBlock(root.transform, "IntFloor", new Vector3(0, -0.05f, 0), new Vector3(6f, 0.1f, 6f), new Color(0.09f, 0.10f, 0.13f));
            SpawnGLB("Suspects_Board/Prop_InterrogationDesk.glb", root.transform, Vector3.zero, Vector3.zero, 1f);

            var ctrl = root.AddComponent<InterrogationController>();
            ctrl.interrogationCamera = intCam;
            ctrl.overheadLamp = lamp;
            ctrl.elenaModel = SpawnGLB("Suspects_Board/Suspect_DrElenaVance.glb", root.transform, new Vector3(0, 0, 0.68f), new Vector3(0, 180f, 0), 1f);
            ctrl.marcusModel = SpawnGLB("Suspects_Board/Suspect_MarcusCole.glb", root.transform, new Vector3(0, 0, 0.68f), new Vector3(0, 180f, 0), 1f);
            ctrl.liamModel = SpawnGLB("Suspects_Board/Suspect_LiamChen.glb", root.transform, new Vector3(0, 0, 0.68f), new Vector3(0, 180f, 0), 1f);
            ctrl.marcusModel.SetActive(false);
            ctrl.liamModel.SetActive(false);
            SpawnExtraSuspects(ctrl);

            return root;
        }

        private static readonly (string id, string glb)[] ExtraSuspects =
        {
            ("suspect_victoria", "Suspect_LadyVictoria"),
            ("suspect_julian", "Suspect_JulianMoreau"),
            ("suspect_claire", "Suspect_ClaireBeaumont"),
            ("suspect_nadia", "Suspect_NadiaOkafor"),
            ("suspect_viktor", "Suspect_ViktorKrol"),
            ("suspect_devon", "Suspect_DevonReyes"),
            ("suspect_meera", "Suspect_MeeraIyer"),
            ("suspect_anton", "Suspect_AntonBrandt"),
            ("suspect_rosa", "Suspect_RosaDelgado"),
            ("suspect_farah", "Suspect_FarahQureshi"),
            ("suspect_greta", "Suspect_GretaLindqvist"),
            ("suspect_ravi", "Suspect_RaviMenon"),
            ("suspect_kabir", "Suspect_KabirAnand"),
            ("suspect_tomas", "Suspect_TomasPereira"),
            ("suspect_grace", "Suspect_GraceWhitlock")
        };

        private static void SpawnExtraSuspects(InterrogationController ctrl)
        {
            foreach (var old in ctrl.extraSuspectModels)
                if (old != null && old.model != null) UnityEngine.Object.DestroyImmediate(old.model);
            ctrl.extraSuspectModels.Clear();

            foreach (var (id, glb) in ExtraSuspects)
            {
                var model = SpawnGLB($"Suspects_Board/{glb}.glb", ctrl.transform, new Vector3(0, 0, 0.68f), new Vector3(0, 180f, 0), 1f);
                model.SetActive(false);
                ctrl.extraSuspectModels.Add(new SuspectModelEntry { suspectId = id, model = model });
            }
        }

        /// <summary>
        /// Updates only the interrogation suspects in the open scene, without rebuilding the rest of it.
        /// </summary>
        [MenuItem("ForensicLab/Refresh Interrogation Suspects")]
        public static void RefreshInterrogationSuspects()
        {
            var ctrl = UnityEngine.Object.FindFirstObjectByType<InterrogationController>(FindObjectsInactive.Include);
            if (ctrl == null)
            {
                Debug.LogError("No InterrogationController in the open scene.");
                return;
            }

            foreach (var model in new[] { ctrl.elenaModel, ctrl.marcusModel, ctrl.liamModel })
            {
                if (model == null) continue;
                string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(model);
                ProceduralPBRTextures.ApplyPBRToInstance(model, path);
            }

            SpawnExtraSuspects(ctrl);
            EditorUtility.SetDirty(ctrl);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(ctrl.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Re-applies every prop's own colours in the open scene, without rebuilding the rest of it.
        /// Renderers whose material was replaced by hand are left alone.
        /// </summary>
        [MenuItem("ForensicLab/Refresh Prop Colours")]
        public static void RefreshPropColours()
        {
            const string modelsFolder = "Assets/ForensicLab/Models/";
            var props = new System.Collections.Generic.HashSet<GameObject>();
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if (PrefabUtility.GetCorrespondingObjectFromSource(r) == null) continue;
                string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r);
                if (!path.StartsWith(modelsFolder) || path.Contains("/Suspect_")) continue;
                string current = AssetDatabase.GetAssetPath(r.sharedMaterial);
                if (!current.Contains("/PBR_Upgraded/") && !current.EndsWith(".glb")) continue;

                ProceduralPBRTextures.ApplyPBRToRenderer(r, path.Substring(modelsFolder.Length));
                props.Add(PrefabUtility.GetNearestPrefabInstanceRoot(r));
            }

            EditorSceneManager.MarkAllScenesDirty();
            AssetDatabase.SaveAssets();
            Debug.Log($"[ForensicLab] Refreshed the colours of {props.Count} props.");
        }

        private static GameObject BuildDeductionBoard(out Camera dedCam)
        {
            GameObject root = new GameObject("DeductionBoard_Root");
            GameObject camObj = new GameObject("DeductionCamera");
            camObj.transform.SetParent(root.transform, false);
            camObj.transform.position = new Vector3(0, 1.5f, -2.5f);
            dedCam = camObj.AddComponent<Camera>();
            dedCam.clearFlags = CameraClearFlags.SolidColor; dedCam.backgroundColor = new Color(0.05f, 0.06f, 0.09f);
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            CreateNoirSpotLight(root.transform, "Deduction_BoardKeySpot", new Vector3(-0.2f, 2.6f, -1.5f), new Vector3(24f, -10f, 0f), new Color(0.95f, 0.92f, 0.85f), 3.6f, 8f, 65f, true);

            SpawnGLB("Suspects_Board/Corkboard_Deduction.glb", root.transform, new Vector3(-0.8f, 0.8f, 0.5f), new Vector3(0, 180f, 0), 1f);
            root.AddComponent<DeductionBoardController>();
            return root;
        }

        private static GameObject SpawnGLB(string relPath, Transform parent, Vector3 localPos, Vector3 localEuler, float scale)
        {
            string fullPath = $"Assets/ForensicLab/Models/{relPath}";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fullPath);
            GameObject inst = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (prefab == null) inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(localEuler);
            inst.transform.localScale = Vector3.one * scale;
            ProceduralPBRTextures.ApplyPBRToInstance(inst, relPath);
            return inst;
        }

        private static Light CreateNoirSpotLight(Transform parent, string name, Vector3 localPos, Vector3 localEuler, Color color, float intensity, float range, float spotAngle, bool softShadows)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = spotAngle;
            l.shadows = softShadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.8f;
            l.shadowBias = 0.02f;
            l.shadowNormalBias = 0.4f;
            return l;
        }

        private static void SpawnGLBClue(string relPath, Transform parent, Vector3 localPos, Vector3 localEuler, float scale, string evidenceId)
        {
            GameObject inst = SpawnGLB(relPath, parent, localPos, localEuler, scale);
            // Ensure a BoxCollider exists for reliable Raycast inspection
            if (inst.GetComponentInChildren<Collider>() == null)
            {
                var col = inst.AddComponent<BoxCollider>();
                col.size = new Vector3(0.32f, 0.25f, 0.32f);
            }
            var ev = inst.AddComponent<EvidenceInteractable>();
            ev.evidenceId = evidenceId;
            ev.requiresLuminolReveal = false;
        }

        private static void BuildLabRoomEnclosure(Transform parent)
        {
            var room = new GameObject("ForensicLab_RoomEnclosure");
            room.transform.SetParent(parent, false);

            // Clinical tiled floor
            var floor = CreateLitBlock(room.transform, "LabRoom_Floor", new Vector3(-0.3f, -0.05f, -0.2f), new Vector3(7.5f, 0.1f, 6.5f), new Color(0.76f, 0.80f, 0.85f));
            floor.GetComponent<Renderer>().sharedMaterial = ProceduralPBRTextures.CreateUpgradedBlockMaterial("LabRoom_FloorMat", new Color(0.76f, 0.80f, 0.85f), PBRSurfaceKind.LabTiles, new Vector2(8f, 7f));

            // Clinical tiled back & side walls
            var tileMat = ProceduralPBRTextures.CreateUpgradedBlockMaterial("LabRoom_WallTiles", new Color(0.84f, 0.88f, 0.92f), PBRSurfaceKind.LabTiles, new Vector2(8f, 4f));
            var backWall = CreateLitBlock(room.transform, "LabRoom_BackWall", new Vector3(-0.3f, 1.6f, 1.85f), new Vector3(7.5f, 3.3f, 0.12f), new Color(0.84f, 0.88f, 0.92f));
            backWall.GetComponent<Renderer>().sharedMaterial = tileMat;

            var leftWall = CreateLitBlock(room.transform, "LabRoom_LeftWall", new Vector3(-3.2f, 1.6f, -0.2f), new Vector3(0.12f, 3.3f, 6.5f), new Color(0.82f, 0.86f, 0.90f));
            leftWall.GetComponent<Renderer>().sharedMaterial = tileMat;

            var rightWall = CreateLitBlock(room.transform, "LabRoom_RightWall", new Vector3(2.6f, 1.6f, -0.2f), new Vector3(0.12f, 3.3f, 6.5f), new Color(0.82f, 0.86f, 0.90f));
            rightWall.GetComponent<Renderer>().sharedMaterial = tileMat;

            // Clean lab ceiling + glowing overhead surgical light panels
            CreateLitBlock(room.transform, "LabRoom_Ceiling", new Vector3(-0.3f, 3.15f, -0.2f), new Vector3(7.5f, 0.1f, 6.5f), new Color(0.72f, 0.76f, 0.82f));
            var surgicalMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(0.95f, 0.99f, 1.0f) };
            for (int i = -1; i <= 1; i++)
            {
                var panel = CreateLitBlock(room.transform, $"SurgicalLightPanel_{i + 1}", new Vector3(-0.3f + i * 1.15f, 3.06f, -0.15f), new Vector3(0.85f, 0.04f, 0.36f), Color.white);
                panel.GetComponent<Renderer>().sharedMaterial = surgicalMat;
            }

            // Side Counter + Glass Fume Cabinet + Microscope & Centrifuge Props
            var backCounter = CreateLitBlock(room.transform, "BackEquipmentCounter", new Vector3(-0.3f, 0.45f, 1.35f), new Vector3(4.2f, 0.90f, 0.70f), new Color(0.24f, 0.29f, 0.36f));
            Object.DestroyImmediate(backCounter.GetComponent<Collider>());

            // Glass Fume Cabinet on back-left
            var fumeHood = SpawnGLB("Environment/FumeHood_Broken.glb", room.transform, new Vector3(-1.75f, 0.90f, 1.25f), new Vector3(0f, 180f, 0f), 0.95f);
            var fumeLight = new GameObject("FumeHoodLight").AddComponent<Light>();
            fumeLight.transform.SetParent(fumeHood.transform, false);
            fumeLight.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            fumeLight.type = LightType.Point; fumeLight.color = new Color(0.78f, 0.94f, 1f); fumeLight.intensity = 1.8f; fumeLight.range = 2.5f;

            // Translucent glass sash in front of fume cabinet
            var glassSash = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glassSash.name = "FumeCabinetGlassSash";
            glassSash.transform.SetParent(room.transform, false);
            glassSash.transform.localPosition = new Vector3(-1.75f, 1.45f, 0.92f);
            glassSash.transform.localScale = new Vector3(0.92f, 0.65f, 0.015f);
            Object.DestroyImmediate(glassSash.GetComponent<Collider>());
            var glassMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            glassMat.SetFloat("_Surface", 1f);
            glassMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glassMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glassMat.SetInt("_ZWrite", 0);
            glassMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glassMat.renderQueue = 3000;
            glassMat.color = new Color(0.65f, 0.88f, 0.98f, 0.25f);
            glassMat.SetFloat("_Smoothness", 0.95f);
            glassSash.GetComponent<Renderer>().sharedMaterial = glassMat;

            SpawnGLB("Environment/Prop_Microscope.glb", room.transform, new Vector3(0.35f, 0.90f, 1.25f), new Vector3(0f, 165f, 0f), 1.15f);
            SpawnGLB("Environment/Prop_Centrifuge.glb", room.transform, new Vector3(1.05f, 0.90f, 1.25f), new Vector3(0f, 195f, 0f), 1.15f);
            SpawnGLB("Environment/LabSafetyProps.glb", room.transform, new Vector3(-0.45f, 0.90f, 1.32f), Vector3.zero, 1.0f);
        }

        private static GameObject CreateLitBlock(Transform parent, string name, Vector3 localPos, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos; go.transform.localScale = scale;
            bool isFloor = name.EndsWith("Floor", System.StringComparison.OrdinalIgnoreCase);
            Material mat;
            if (isFloor)
            {
                mat = ProceduralPBRTextures.CreateUpgradedBlockMaterial($"Floor_{name}", color, PBRSurfaceKind.LabTiles, new Vector2(4f, 4f));
            }
            else
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = color;
            }
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateClumpCluster(Transform parent)
        {
            GameObject cluster = new GameObject("AgglutinationClumps"); cluster.transform.SetParent(parent, false);
            var clumpMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.30f, 0.01f, 0.02f) };
            clumpMat.SetFloat("_Smoothness", 0.35f);
            for (int i = 0; i < 12; i++)
            {
                var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dot.transform.SetParent(cluster.transform, false);
                float angle = (i / 12f) * Mathf.PI * 2f;
                float rad = (i % 3 == 0) ? 0.14f : 0.28f;
                dot.transform.localPosition = new Vector3(Mathf.Cos(angle) * rad, 0.65f, Mathf.Sin(angle) * rad);
                float sz = 0.14f + (i % 3) * 0.04f;
                dot.transform.localScale = new Vector3(sz, 0.55f, sz);
                dot.GetComponent<Renderer>().sharedMaterial = clumpMat;
                Object.DestroyImmediate(dot.GetComponent<Collider>());
            }
            cluster.SetActive(false);
            return cluster;
        }

        private static Texture2D _softParticleTex;

        private static Texture2D GetSoftParticleTexture()
        {
            if (_softParticleTex != null) return _softParticleTex;
            const int size = 64;
            _softParticleTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            _softParticleTex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x / (float)(size - 1)) * 2f - 1f;
                    float dy = (y / (float)(size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a *= a;
                    _softParticleTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            _softParticleTex.Apply();
            return _softParticleTex;
        }

        private static ParticleSystem CreateParticleSystem(Transform parent, string name, Color color, float size, float speed, bool loop)
        {
            GameObject go = new GameObject(name); go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.startColor = color; main.startSize = size; main.startSpeed = speed; main.startLifetime = 0.65f; main.loop = loop; main.playOnAwake = false;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 12f; shape.radius = 0.02f;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.maxParticleSize = 0.055f;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;

            Shader spriteShader = Shader.Find("Sprites/Default");
            Material mat;
            if (spriteShader != null)
            {
                mat = new Material(spriteShader) { mainTexture = GetSoftParticleTexture(), color = color };
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            else
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { mainTexture = GetSoftParticleTexture(), color = color };
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", GetSoftParticleTexture());
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            psr.sharedMaterial = mat;
            return ps;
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
