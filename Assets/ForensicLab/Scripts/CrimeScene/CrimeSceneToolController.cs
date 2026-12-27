using System;
using System.Collections.Generic;
using ForensicLab.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ForensicLab.CrimeScene
{
    public enum CrimeSceneTool
    {
        Flashlight,
        UVLight,
        LuminolSpray,
        EvidenceCamera,
        LaserTrajectory
    }

    /// <summary>
    /// Handles 3D crime scene navigation, raycast inspection, UV/Luminol shader synchronization,
    /// numbered 3D Evidence Marker placement, and 3D Ballistics Laser Trajectory reconstruction.
    /// </summary>
    public class CrimeSceneToolController : MonoBehaviour
    {
        [Header("References")]
        public Camera sceneCamera;
        public Light flashlightSpot;
        public ParticleSystem luminolMistParticles;
        public LineRenderer laserTrajectoryLine;
        public Transform shooterOriginIndicator;

        [Header("UV & Flashlight Settings")]
        public float uvSpotAngle = 28f;
        public float uvRange = 14f;
        public Color normalLightColor = new Color(1f, 0.95f, 0.85f);
        public Color uvLightColor = new Color(0.38f, 0.15f, 1f);

        [Header("Volumetric UV Cone & Dust Motes")]
        public MeshRenderer volumetricConeRenderer;
        public ParticleSystem beamDustParticles;
        public Color uvConeColor = new Color(0.45f, 0.20f, 1.0f, 0.24f);
        public Color normalConeColor = new Color(1.0f, 0.95f, 0.85f, 0.08f);

        [Header("Navigation")]
        public float moveSpeed = 3.2f;
        public float lookSensitivity = 0.18f;
        public Vector2 roomBoundsX = new Vector2(-4.2f, 4.2f);
        public Vector2 roomBoundsZ = new Vector2(-4.2f, 4.2f);

        [Header("Mobile / Touch Virtual Joysticks")]
        public bool forceShowVirtualJoysticks = false;
        public float lookJoystickSpeed = 140f;
        public float joystickRadius = 62f;

        [Header("Aspect-Ratio Responsive Framing")]
        public float landscapeFov = 60f;
        public float portraitTargetHorizontalFov = 54f;
        public float minPortraitFov = 66f;
        public float maxPortraitFov = 80f;

        [Header("State")]
        public CrimeSceneTool activeTool = CrimeSceneTool.Flashlight;
        public float luminolTimerRemaining = 0f;

        public event Action<CrimeSceneTool> OnToolChanged;
        public event Action<EvidenceItemData, int> OnEvidenceTaggedWithPhoto;
        public event Action<string> OnStatusMessage;
        public event Action<float> OnLuminolTimerUpdated;
        public event Action<Vector3, float> OnBallisticsCalculated;

        private readonly List<EvidenceInteractable> _interactables = new List<EvidenceInteractable>();
        private readonly List<Transform> _ballisticsPoints = new List<Transform>();
        private int _nextMarkerNumber = 1;
        private float _yaw = 0f;
        private float _pitch = 10f;
        private bool _isDraggingLook = false;
        private Vector2 _lastPointerPos;

        private GameObject _joystickRoot;
        private RectTransform _joystickSafeArea;
        private RectTransform _moveJoystickRect;
        private RectTransform _lookJoystickRect;
        private VirtualJoystick _moveJoystick;
        private VirtualJoystick _lookJoystick;
        private bool _touchDetected;
        private Sprite _circleSprite;
        private Sprite _ringSprite;
        private int _lastJoyScreenW;
        private int _lastJoyScreenH;
        private Rect _lastJoySafeArea;

        private Material _volumetricConeMat;
        private Material _dustMat;
        private ParticleSystemRenderer _dustRenderer;
        private static Texture2D _softParticleTex;
        private float _lastSceneAspect = -1f;

        private static readonly int LightPosProp = Shader.PropertyToID("_LightPos");
        private static readonly int LightDirProp = Shader.PropertyToID("_LightDir");
        private static readonly int SpotAngleProp = Shader.PropertyToID("_SpotAngle");
        private static readonly int UVActiveProp = Shader.PropertyToID("_UVActive");
        private static readonly int BeamBaseColorProp = Shader.PropertyToID("_BaseColor");
        private static readonly int BeamIntensityProp = Shader.PropertyToID("_Intensity");

        private void Awake()
        {
            if (sceneCamera == null) sceneCamera = GetComponentInChildren<Camera>();
            if (sceneCamera != null) landscapeFov = sceneCamera.fieldOfView;
            EnsureVolumetricBeamRig();
            RefreshInteractables();
        }

        private void Start()
        {
            SyncCameraOrientation();
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnCaseChanged += _ => ResetSceneToolsForNewCase();
                _currentRoom = GameStateManager.Instance.ActiveLocationRoot;
                GameStateManager.Instance.OnLocationChanged += OnRoomChanged;
                GameStateManager.Instance.OnCaseResumed += RestoreTaggedEvidence;
            }
            SelectTool(CrimeSceneTool.Flashlight);
            BuildVirtualJoysticks();
            UpdateJoystickVisibility();

            var intro = CaseBriefingIntroController.Instance ?? GetComponent<CaseBriefingIntroController>();
            if (intro == null)
            {
                intro = gameObject.AddComponent<CaseBriefingIntroController>();
            }
            intro.targetCamera = sceneCamera;
            intro.toolController = this;
            if (GameStateManager.Instance != null && GameStateManager.Instance.currentPhase == GamePhase.CrimeSceneExplorationState)
            {
                intro.PlayIntro();
            }
        }

        private GameObject _currentRoom;

        /// <summary>Entering another room starts at its entrance, without the laser line of the previous room.</summary>
        private void OnRoomChanged(string _)
        {
            var room = GameStateManager.Instance.ActiveLocationRoot;
            if (room == _currentRoom) return;
            _currentRoom = room;

            _ballisticsPoints.Clear();
            if (laserTrajectoryLine != null) laserTrajectoryLine.enabled = false;
            if (shooterOriginIndicator != null) shooterOriginIndicator.gameObject.SetActive(false);
            if (sceneCamera != null)
            {
                sceneCamera.transform.SetPositionAndRotation(new Vector3(0f, 1.65f, -3.0f), Quaternion.Euler(10f, 0f, 0f));
                SyncCameraOrientation();
            }
        }

        public bool RoomHasBallisticsPoints()
        {
            foreach (var item in _interactables)
                if (item != null && item.isBallisticsImpactPoint && item.gameObject.activeInHierarchy) return true;
            return false;
        }

        public void ResetSceneToolsForNewCase()
        {
            luminolTimerRemaining = 0f;
            OnLuminolTimerUpdated?.Invoke(0f);
            _nextMarkerNumber = 1;
            _ballisticsPoints.Clear();
            if (laserTrajectoryLine != null) laserTrajectoryLine.enabled = false;
            if (shooterOriginIndicator != null) shooterOriginIndicator.gameObject.SetActive(false);

            RefreshInteractables();
            foreach (var item in _interactables)
            {
                if (item != null) item.ResetForNewCase();
            }

            foreach (var marker in FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (marker != null && marker.name.StartsWith("EvidenceMarker_"))
                {
                    Destroy(marker.gameObject);
                }
            }
            SelectTool(CrimeSceneTool.Flashlight);
        }

        /// <summary>Puts the numbered markers back beside the clues that were tagged before the case was saved.</summary>
        private void RestoreTaggedEvidence()
        {
            var gm = GameStateManager.Instance;
            foreach (string key in new[] { "lab4b", "vault", "dock" })
            {
                GameObject room = gm.ActiveLocations.GetRoot(key);
                if (room == null) continue;
                foreach (var item in room.GetComponentsInChildren<EvidenceInteractable>(true))
                {
                    var data = string.IsNullOrEmpty(item.evidenceId) ? null : gm.GetEvidence(item.evidenceId);
                    if (data == null || !data.isCollected || item.isTagged) continue;
                    item.isTagged = true;
                    Transform at = item.markerSpawnPoint != null ? item.markerSpawnPoint : item.transform;
                    SpawnYellowEvidenceMarker(at.position, _nextMarkerNumber++, room.transform);
                }
            }
        }

        public void SyncCameraOrientation()
        {
            if (sceneCamera == null) return;
            Vector3 euler = sceneCamera.transform.eulerAngles;
            _yaw = euler.y;
            _pitch = euler.x > 180f ? euler.x - 360f : euler.x;
        }

        public void RefreshInteractables()
        {
            _interactables.Clear();
            // Include inactive: only one crime scene location is active at a time
            _interactables.AddRange(FindObjectsByType<EvidenceInteractable>(FindObjectsInactive.Include));
        }

        public void SelectTool(CrimeSceneTool tool)
        {
            activeTool = tool;
            UpdateFlashlightState();

            if (ForensicAudioManager.Instance != null)
            {
                if (tool == CrimeSceneTool.UVLight)
                {
                    ForensicAudioManager.Instance.PlayUVClick();
                    ForensicAudioManager.Instance.SetUVHumLoop(true);
                }
                else
                {
                    ForensicAudioManager.Instance.SetUVHumLoop(false);
                    if (tool == CrimeSceneTool.Flashlight)
                        ForensicAudioManager.Instance.PlayUVClick();
                }
            }

            OnToolChanged?.Invoke(tool);
        }

        private void UpdateFlashlightState()
        {
            bool uvOn = activeTool == CrimeSceneTool.UVLight;
            bool normalOn = activeTool == CrimeSceneTool.Flashlight;
            bool beamActive = uvOn || normalOn;

            if (flashlightSpot != null)
            {
                flashlightSpot.enabled = beamActive;
                flashlightSpot.color = uvOn ? uvLightColor : normalLightColor;
                flashlightSpot.intensity = uvOn ? 5.8f : 3.4f;
                flashlightSpot.spotAngle = uvOn ? uvSpotAngle : 42f;
                flashlightSpot.range = uvRange;
            }

            if (volumetricConeRenderer != null)
            {
                volumetricConeRenderer.enabled = beamActive;
                if (_volumetricConeMat == null)
                    _volumetricConeMat = volumetricConeRenderer.material;

                if (_volumetricConeMat != null)
                {
                    _volumetricConeMat.SetColor(BeamBaseColorProp, uvOn ? uvConeColor : normalConeColor);
                    _volumetricConeMat.SetFloat(BeamIntensityProp, uvOn ? 1.55f : 0.65f);
                }
            }

            if (beamDustParticles != null)
            {
                var main = beamDustParticles.main;
                main.startColor = uvOn
                    ? new Color(0.58f, 0.42f, 1f, 0.38f)
                    : new Color(1f, 0.96f, 0.88f, 0.16f);

                if (_dustMat != null)
                {
                    Color tint = uvOn
                        ? new Color(0.70f, 0.52f, 1f, 0.42f)
                        : new Color(1f, 0.96f, 0.88f, 0.18f);
                    _dustMat.color = tint;
                    if (_dustMat.HasProperty("_BaseColor")) _dustMat.SetColor("_BaseColor", tint);
                }

                if (beamActive && !beamDustParticles.isPlaying)
                    beamDustParticles.Play();
                else if (!beamActive && beamDustParticles.isPlaying)
                    beamDustParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void EnsureVolumetricBeamRig()
        {
            Transform anchor = flashlightSpot != null
                ? flashlightSpot.transform
                : (sceneCamera != null ? sceneCamera.transform : transform);

            if (volumetricConeRenderer == null)
            {
                GameObject coneObj = new GameObject("UV_VolumetricBeamCone");
                coneObj.transform.SetParent(anchor, false);
                coneObj.transform.localPosition = new Vector3(0.14f, -0.14f, 0.25f);
                coneObj.transform.localRotation = Quaternion.Euler(0f, -1.2f, 0f);

                var mf = coneObj.AddComponent<MeshFilter>();
                mf.sharedMesh = CreateVolumetricConeMesh(32, 7.2f, 0.045f, 1.85f);

                volumetricConeRenderer = coneObj.AddComponent<MeshRenderer>();
                volumetricConeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                volumetricConeRenderer.receiveShadows = false;

                Shader beamShader = Shader.Find("ForensicLab/URP_VolumetricBeam");
                if (beamShader == null) beamShader = Shader.Find("Universal Render Pipeline/Unlit");
                _volumetricConeMat = new Material(beamShader);
                _volumetricConeMat.SetColor(BeamBaseColorProp, uvConeColor);
                volumetricConeRenderer.sharedMaterial = _volumetricConeMat;
            }
            else
            {
                _volumetricConeMat = volumetricConeRenderer.material;
            }

            if (beamDustParticles == null)
            {
                GameObject dustObj = new GameObject("UV_BeamDustMotes");
                dustObj.transform.SetParent(anchor, false);
                dustObj.transform.localPosition = new Vector3(0.14f, -0.14f, 1.05f);

                beamDustParticles = dustObj.AddComponent<ParticleSystem>();
                var main = beamDustParticles.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(2.0f, 3.6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.14f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.005f, 0.014f);
                main.maxParticles = 48;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.loop = true;
                main.playOnAwake = false;

                var emission = beamDustParticles.emission;
                emission.rateOverTime = 12f;

                var shape = beamDustParticles.shape;
                shape.shapeType = ParticleSystemShapeType.ConeVolume;
                shape.angle = uvSpotAngle * 0.42f;
                shape.radius = 0.08f;
                shape.length = 5.4f;

                var noise = beamDustParticles.noise;
                noise.enabled = true;
                noise.strength = 0.10f;
                noise.frequency = 0.40f;
                noise.scrollSpeed = 0.16f;

                var colOverLifetime = beamDustParticles.colorOverLifetime;
                colOverLifetime.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.25f), new GradientAlphaKey(0.65f, 0.75f), new GradientAlphaKey(0f, 1f) }
                );
                colOverLifetime.color = grad;

                _dustRenderer = dustObj.GetComponent<ParticleSystemRenderer>();
                _dustRenderer.maxParticleSize = 0.03f;
                _dustRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _dustRenderer.receiveShadows = false;
                _dustMat = CreateSoftParticleMaterial(new Color(1f, 0.96f, 0.88f, 0.18f));
                _dustRenderer.sharedMaterial = _dustMat;
            }
            else
            {
                _dustRenderer = beamDustParticles.GetComponent<ParticleSystemRenderer>();
                if (_dustRenderer != null)
                {
                    _dustRenderer.maxParticleSize = 0.03f;
                    _dustMat = CreateSoftParticleMaterial(new Color(1f, 0.96f, 0.88f, 0.18f));
                    _dustRenderer.sharedMaterial = _dustMat;
                }
            }

            // Ensure scene-placed LuminolMist never renders as opaque white squares
            if (luminolMistParticles != null)
            {
                var mistMain = luminolMistParticles.main;
                mistMain.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.048f);
                var mistRenderer = luminolMistParticles.GetComponent<ParticleSystemRenderer>();
                if (mistRenderer != null)
                {
                    mistRenderer.maxParticleSize = 0.055f;
                    mistRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mistRenderer.receiveShadows = false;
                    mistRenderer.sharedMaterial = CreateSoftParticleMaterial(new Color(0.3f, 0.85f, 1f, 0.42f));
                }
            }
        }

        /// <summary>Gives a particle system the soft round sprite; without a texture particles draw as hard squares.</summary>
        internal static void MakeParticlesSoft(ParticleSystem particles)
        {
            if (particles == null) return;
            var r = particles.GetComponent<ParticleSystemRenderer>();
            if (r != null) r.sharedMaterial = CreateSoftParticleMaterial(Color.white); // tint comes from startColor
        }

        private static Material CreateSoftParticleMaterial(Color baseColor)
        {
            if (_softParticleTex == null)
            {
                _softParticleTex = CreateSoftCircleParticleTexture(64);
            }

            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
            {
                var mat = new Material(spriteShader);
                mat.mainTexture = _softParticleTex;
                mat.color = baseColor;
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                return mat;
            }

            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var fallback = new Material(pShader != null ? pShader : Shader.Find("Universal Render Pipeline/Unlit"));
            fallback.mainTexture = _softParticleTex;
            if (fallback.HasProperty("_BaseMap")) fallback.SetTexture("_BaseMap", _softParticleTex);
            fallback.color = baseColor;
            if (fallback.HasProperty("_BaseColor")) fallback.SetColor("_BaseColor", baseColor);
            fallback.SetFloat("_Surface", 1f);
            fallback.SetFloat("_Blend", 0f);
            fallback.SetFloat("_AlphaClip", 0f);
            fallback.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            fallback.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            fallback.SetInt("_ZWrite", 0);
            fallback.SetOverrideTag("RenderType", "Transparent");
            fallback.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            fallback.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return fallback;
        }

        private static Mesh CreateVolumetricConeMesh(int segments, float length, float nearRadius, float farRadius)
        {
            Mesh mesh = new Mesh { name = "VolumetricUVCone" };
            int ringCount = 2;
            int vertCount = (segments + 1) * ringCount;
            Vector3[] verts = new Vector3[vertCount];
            Vector3[] normals = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[segments * 6];

            float slope = (farRadius - nearRadius) / length;
            for (int r = 0; r < ringCount; r++)
            {
                float t = r;
                float z = t * length;
                float radius = Mathf.Lerp(nearRadius, farRadius, t);
                for (int s = 0; s <= segments; s++)
                {
                    float angle = (s / (float)segments) * Mathf.PI * 2f;
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);
                    int idx = r * (segments + 1) + s;

                    verts[idx] = new Vector3(cos * radius, sin * radius, z);
                    normals[idx] = new Vector3(cos, sin, -slope).normalized;
                    uvs[idx] = new Vector2(s / (float)segments, t);
                }
            }

            int ti = 0;
            for (int s = 0; s < segments; s++)
            {
                int a = s;
                int b = s + 1;
                int c = (segments + 1) + s;
                int d = (segments + 1) + s + 1;

                tris[ti++] = a;
                tris[ti++] = c;
                tris[ti++] = b;

                tris[ti++] = b;
                tris[ti++] = c;
                tris[ti++] = d;
            }

            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Texture2D CreateSoftCircleParticleTexture(int size = 64)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x / (float)(size - 1)) * 2f - 1f;
                    float dy = (y / (float)(size - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        private void Update()
        {
            if (!_touchDetected && Touchscreen.current != null)
            {
                foreach (var t in Touchscreen.current.touches)
                {
                    if (t.press.isPressed)
                    {
                        _touchDetected = true;
                        break;
                    }
                }
            }

            bool introPlaying = CaseBriefingIntroController.Instance != null && CaseBriefingIntroController.Instance.IsPlaying;
            bool canExplore = (GameStateManager.Instance == null ||
                               GameStateManager.Instance.currentPhase == GamePhase.CrimeSceneExplorationState) &&
                              (ItemInspectionController.Instance == null ||
                               !ItemInspectionController.Instance.IsInspecting) &&
                              !introPlaying;

            UpdateAspectRatioCameraFraming();
            if (Screen.width != _lastJoyScreenW || Screen.height != _lastJoyScreenH || Screen.safeArea != _lastJoySafeArea)
            {
                ApplyResponsiveJoystickLayout();
            }

            UpdateJoystickVisibility(canExplore);
            if (!canExplore)
            {
                if (introPlaying) SyncUVShaderUniforms();
                return;
            }

            if (luminolTimerRemaining > 0f)
            {
                luminolTimerRemaining = Mathf.Max(0f, luminolTimerRemaining - Time.deltaTime);
                OnLuminolTimerUpdated?.Invoke(luminolTimerRemaining);

                if (luminolTimerRemaining <= 0f && GameStateManager.Instance != null && GameStateManager.Instance.IsProMode)
                {
                    foreach (var item in _interactables)
                    {
                        if (item != null && item.requiresLuminolReveal && !item.isTagged)
                        {
                            item.ClearLuminolSpray();
                        }
                    }
                    OnStatusMessage?.Invoke("Luminol chemiluminescence decayed after 25s (Pro CSI Mode)! Re-spray Luminol to continue.");
                }
            }

            HandleMovement();
            HandleLookAndInteraction();
            SyncUVShaderUniforms();
        }

        private void UpdateAspectRatioCameraFraming()
        {
            if (sceneCamera == null) return;
            float aspect = sceneCamera.pixelHeight > 0
                ? (float)sceneCamera.pixelWidth / sceneCamera.pixelHeight
                : (Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f);
            aspect = Mathf.Max(0.35f, aspect);

            float targetFov = aspect < 1.0f
                ? Mathf.Clamp(Camera.HorizontalToVerticalFieldOfView(portraitTargetHorizontalFov, aspect), minPortraitFov, maxPortraitFov)
                : landscapeFov;

            if (_lastSceneAspect < 0f)
            {
                sceneCamera.fieldOfView = targetFov;
            }
            else if (Mathf.Abs(sceneCamera.fieldOfView - targetFov) > 0.05f)
            {
                sceneCamera.fieldOfView = Mathf.Lerp(sceneCamera.fieldOfView, targetFov, Time.deltaTime * 8f);
            }
            _lastSceneAspect = aspect;
        }

        private void HandleMovement()
        {
            if (sceneCamera == null) return;

            Vector3 move = Vector3.zero;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) move += sceneCamera.transform.forward;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) move -= sceneCamera.transform.forward;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) move += sceneCamera.transform.right;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) move -= sceneCamera.transform.right;
            }

            if (_moveJoystick != null && _moveJoystick.InputVector.sqrMagnitude > 0.001f)
            {
                Vector2 joy = _moveJoystick.InputVector;
                move += sceneCamera.transform.forward * joy.y + sceneCamera.transform.right * joy.x;
            }

            move.y = 0f;
            float mag = Mathf.Clamp01(move.magnitude);
            if (mag > 0.01f)
            {
                Vector3 pos = sceneCamera.transform.position + move.normalized * (moveSpeed * mag * Time.deltaTime);
                pos.x = Mathf.Clamp(pos.x, roomBoundsX.x, roomBoundsX.y);
                pos.z = Mathf.Clamp(pos.z, roomBoundsZ.x, roomBoundsZ.y);
                sceneCamera.transform.position = pos;
            }
        }

        private void HandleLookAndInteraction()
        {
            if (sceneCamera == null) return;

            if (_lookJoystick != null && _lookJoystick.InputVector.sqrMagnitude > 0.001f)
            {
                ApplyLookDelta(_lookJoystick.InputVector * (lookJoystickSpeed * Time.deltaTime));
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 pos = mouse.position.ReadValue();

                // Right-click drag to look around
                if (mouse.rightButton.wasPressedThisFrame)
                {
                    _isDraggingLook = true;
                    _lastPointerPos = pos;
                }
                else if (mouse.rightButton.wasReleasedThisFrame)
                {
                    _isDraggingLook = false;
                }

                if (_isDraggingLook)
                {
                    Vector2 delta = pos - _lastPointerPos;
                    _lastPointerPos = pos;
                    ApplyLookDelta(delta);
                }

                // Left-click to use active tool (ignore UI clicks)
                if (mouse.leftButton.wasPressedThisFrame && !IsPointerOverUI())
                {
                    UseToolAtScreenPoint(pos);
                }
            }

            var touch = Touchscreen.current;
            if (touch != null)
            {
                foreach (var t in touch.touches)
                {
                    int touchId = t.touchId.ReadValue();
                    if ((_moveJoystick != null && _moveJoystick.IsTrackingPointer(touchId)) ||
                        (_lookJoystick != null && _lookJoystick.IsTrackingPointer(touchId)))
                    {
                        continue;
                    }

                    if (t.press.wasPressedThisFrame && !IsPointerOverUI(touchId))
                    {
                        UseToolAtScreenPoint(t.position.ReadValue());
                    }
                    else if (t.press.isPressed && !IsPointerOverUI(touchId))
                    {
                        Vector2 delta = t.delta.ReadValue();
                        if (delta.sqrMagnitude > 4f)
                        {
                            ApplyLookDelta(delta * 0.65f);
                        }
                    }
                }
            }
        }

        private void ApplyLookDelta(Vector2 delta)
        {
            _yaw += delta.x * lookSensitivity;
            _pitch = Mathf.Clamp(_pitch - delta.y * lookSensitivity, -65f, 70f);
            sceneCamera.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private void SyncUVShaderUniforms()
        {
            if (sceneCamera == null) return;

            Vector3 lightPos = flashlightSpot != null ? flashlightSpot.transform.position : sceneCamera.transform.position;
            Vector3 lightDir = flashlightSpot != null ? flashlightSpot.transform.forward : sceneCamera.transform.forward;
            float uvActive = activeTool == CrimeSceneTool.UVLight ? 1f : 0f;

            Shader.SetGlobalVector(LightPosProp, new Vector4(lightPos.x, lightPos.y, lightPos.z, 1f));
            Shader.SetGlobalVector(LightDirProp, new Vector4(lightDir.x, lightDir.y, lightDir.z, 0f));
            Shader.SetGlobalFloat(SpotAngleProp, uvSpotAngle);
            Shader.SetGlobalFloat(UVActiveProp, uvActive);

            foreach (var item in _interactables)
            {
                if (item == null || !item.requiresLuminolReveal) continue;
                Material mat = item.GetRuntimeMaterial();
                if (mat != null)
                {
                    mat.SetVector(LightPosProp, new Vector4(lightPos.x, lightPos.y, lightPos.z, 1f));
                    mat.SetVector(LightDirProp, new Vector4(lightDir.x, lightDir.y, lightDir.z, 0f));
                    mat.SetFloat(SpotAngleProp, uvSpotAngle);
                    mat.SetFloat(UVActiveProp, uvActive);
                }

                // Auto-discover when UV light illuminates a Luminol-sprayed stain
                if (uvActive > 0.5f && item.isLuminolSprayed && !item.isDiscovered)
                {
                    Vector3 toItem = item.transform.position - lightPos;
                    float angle = Vector3.Angle(lightDir, toItem);
                    if (toItem.magnitude <= uvRange && angle <= uvSpotAngle * 0.55f)
                    {
                        item.MarkDiscoveredByUV();
                        OnStatusMessage?.Invoke("Luminol fluorescence revealed latent blood trail! Use Camera to tag.");
                    }
                }
            }
        }

        public void UseToolAtScreenPoint(Vector2 screenPoint)
        {
            if (sceneCamera == null) return;
            Ray ray = sceneCamera.ScreenPointToRay(screenPoint);

            if (activeTool == CrimeSceneTool.LuminolSpray)
            {
                TriggerLuminolSpray(ray);
                return;
            }

            if (!Physics.Raycast(ray, out RaycastHit hit, 18f)) return;

            var interactable = hit.collider.GetComponentInParent<EvidenceInteractable>();
            if (interactable == null) return;

            switch (activeTool)
            {
                case CrimeSceneTool.EvidenceCamera:
                    TryTagEvidence(interactable);
                    break;
                case CrimeSceneTool.LaserTrajectory:
                    TryAddBallisticsPoint(interactable);
                    break;
                case CrimeSceneTool.Flashlight:
                case CrimeSceneTool.UVLight:
                    if (interactable.requiresLuminolReveal && !interactable.isLuminolSprayed)
                    {
                        OnStatusMessage?.Invoke("Nothing visible yet. Try spraying Luminol Reagent first!");
                    }
                    else
                    {
                        var ev = GameStateManager.Instance?.GetEvidence(interactable.evidenceId);
                        if (ev != null)
                        {
                            ItemInspectionController.Instance?.OpenInspection(ev, interactable);
                            OnStatusMessage?.Invoke($"Inspecting: {ev.title} — Rotate 3D item or Tag & Bag.");
                        }
                    }
                    break;
            }
        }

        private void TriggerLuminolSpray(Ray ray)
        {
            ForensicAudioManager.Instance?.PlayLuminolSpray();
            if (luminolMistParticles != null)
            {
                luminolMistParticles.transform.position = ray.origin + ray.direction * 0.7f;
                luminolMistParticles.transform.rotation = Quaternion.LookRotation(ray.direction);
                luminolMistParticles.Play();
            }

            // Spray affects any Luminol-reactive surface near the raycast hit
            if (Physics.Raycast(ray, out RaycastHit hit, 10f))
            {
                int sprayed = 0;
                foreach (var item in _interactables)
                {
                    if (item != null && item.requiresLuminolReveal && item.gameObject.activeInHierarchy &&
                        Vector3.Distance(item.transform.position, hit.point) <= 2.4f)
                    {
                        item.ApplyLuminolSpray();
                        sprayed++;
                    }
                }

                if (sprayed > 0)
                {
                    luminolTimerRemaining = 25f;
                    OnLuminolTimerUpdated?.Invoke(luminolTimerRemaining);
                }

                OnStatusMessage?.Invoke(sprayed > 0
                    ? "Luminol reagent applied (25s glow window)! Switch to UV Light to reveal chemiluminescence."
                    : $"Luminol sprayed, no reaction here. Aim at the floor near {GameStateManager.Instance?.ActiveLocations.luminolSpot} and inspect with UV Light.");
            }
            else
            {
                OnStatusMessage?.Invoke($"The spray hit nothing. Aim at the floor near {GameStateManager.Instance?.ActiveLocations.luminolSpot}.");
            }
        }

        public void TryTagEvidence(EvidenceInteractable interactable)
        {
            if (interactable.isTagged)
            {
                OnStatusMessage?.Invoke("Evidence already tagged and bagged.");
                return;
            }

            if (interactable.requiresLuminolReveal && !interactable.isDiscovered)
            {
                OnStatusMessage?.Invoke("Latent stain not yet revealed! Spray Luminol and shine UV Light first.");
                return;
            }

            if (string.IsNullOrEmpty(interactable.evidenceId))
            {
                OnStatusMessage?.Invoke("Ballistics reference point noted. Use Laser Trajectory tool here.");
                return;
            }

            bool collected = GameStateManager.Instance != null && GameStateManager.Instance.CollectEvidence(interactable.evidenceId);
            if (!collected) return;

            interactable.isTagged = true;
            int markerNum = _nextMarkerNumber++;
            SpawnYellowEvidenceMarker(interactable.markerSpawnPoint.position, markerNum);

            var data = GameStateManager.Instance.GetEvidence(interactable.evidenceId);
            OnEvidenceTaggedWithPhoto?.Invoke(data, markerNum);
            OnStatusMessage?.Invoke($"Evidence #{markerNum:00} tagged: {data?.title}");
        }

        private void TryAddBallisticsPoint(EvidenceInteractable interactable)
        {
            if (!interactable.isBallisticsImpactPoint)
            {
                OnStatusMessage?.Invoke("Select a bullet/glass impact point to reconstruct trajectory.");
                return;
            }

            if (!_ballisticsPoints.Contains(interactable.transform))
            {
                _ballisticsPoints.Add(interactable.transform);
                ForensicAudioManager.Instance?.PlayLaserBeep();
            }

            if (_ballisticsPoints.Count < 2)
            {
                OnStatusMessage?.Invoke("Impact Point 1 locked. Now tap the second impact point.");
                return;
            }

            Transform pA = _ballisticsPoints[0];
            Transform pB = _ballisticsPoints[1];
            Vector3 p1 = pA.position;
            Vector3 p2 = pB.position;

            // Ensure p1 -> p2 points from terminal impact back toward entry/shooter
            if (pA.GetComponent<EvidenceInteractable>().ballisticsPointIndex <
                pB.GetComponent<EvidenceInteractable>().ballisticsPointIndex)
            {
                (p1, p2) = (p2, p1);
            }

            Vector3 backDir = (p2 - p1).normalized;
            // Trace backward 3.8m from entry point to approximate shooter standing position
            Vector3 shooterHandPos = p2 + backDir * 3.8f;
            float standingHeightM = Mathf.Clamp(shooterHandPos.y + 0.28f, 1.45f, 2.05f);

            if (laserTrajectoryLine != null)
            {
                laserTrajectoryLine.enabled = true;
                laserTrajectoryLine.positionCount = 3;
                laserTrajectoryLine.SetPosition(0, p1);
                laserTrajectoryLine.SetPosition(1, p2);
                laserTrajectoryLine.SetPosition(2, shooterHandPos);
            }

            if (shooterOriginIndicator != null)
            {
                shooterOriginIndicator.gameObject.SetActive(true);
                shooterOriginIndicator.position = new Vector3(shooterHandPos.x, 0.05f, shooterHandPos.z);
            }

            ForensicAudioManager.Instance?.PlayEvidenceMatched();
            OnBallisticsCalculated?.Invoke(shooterHandPos, standingHeightM);

            var gm = GameStateManager.Instance;
            if (gm?.activeCase != null && gm.activeCase.hasDualAngleBallistics)
            {
                float primaryElevDeg = Mathf.Atan2(Mathf.Abs(p2.y - p1.y), Vector2.Distance(new Vector2(p1.x, p1.z), new Vector2(p2.x, p2.z))) * Mathf.Rad2Deg;
                float azimuthDeg = Mathf.Atan2(backDir.x, backDir.z) * Mathf.Rad2Deg;
                OnStatusMessage?.Invoke($"Dual-Angle Ballistics Locked! Elevation: {primaryElevDeg:F1} deg | Azimuth: {azimuthDeg:F1} deg | Est. Height: {standingHeightM:F2}m. Which suspect is that tall?");
            }
            else
            {
                OnStatusMessage?.Invoke($"Ballistics Laser Locked! Shooter pos ({shooterHandPos.x:F1}, {shooterHandPos.z:F1}), Est. Height: {standingHeightM:F2}m. Which suspect is that tall?");
            }
        }

        private void SpawnYellowEvidenceMarker(Vector3 worldPos, int number, Transform room = null)
        {
            GameObject marker = new GameObject($"EvidenceMarker_{number:00}");
            if (room == null && _currentRoom != null) room = _currentRoom.transform;
            if (room != null) marker.transform.SetParent(room, false); // hidden with its room
            marker.transform.position = worldPos + Vector3.up * 0.14f;

            // Yellow A-frame tent geometry
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(marker.transform, false);
            body.transform.localScale = new Vector3(0.14f, 0.16f, 0.10f);
            body.transform.localRotation = Quaternion.Euler(0f, 15f, 0f);
            Destroy(body.GetComponent<Collider>());

            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = new Color(1f, 0.85f, 0.05f);
            mat.SetFloat("_Smoothness", 0.4f);
            body.GetComponent<Renderer>().material = mat;

            // 3D number label
            GameObject labelObj = new GameObject("NumberLabel");
            labelObj.transform.SetParent(marker.transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 0.13f, 0f);
            var tm = labelObj.AddComponent<TextMesh>();
            tm.text = number.ToString("00");
            tm.fontSize = 36;
            tm.characterSize = 0.03f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.black;
        }

        private static bool IsPointerOverUI(int pointerId = -1)
        {
            if (EventSystem.current == null) return false;
            return pointerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(pointerId)
                : EventSystem.current.IsPointerOverGameObject();
        }

        private bool ShouldShowJoysticks()
        {
            if (forceShowVirtualJoysticks || Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld)
            {
                return true;
            }
            return _touchDetected;
        }

        private void UpdateJoystickVisibility(bool canExplore = true)
        {
            if (_joystickRoot == null) return;
            bool visible = canExplore && ShouldShowJoysticks();
            if (_joystickRoot.activeSelf != visible)
            {
                _joystickRoot.SetActive(visible);
            }
        }

        private void BuildVirtualJoysticks()
        {
            var canvasObj = new GameObject("TouchJoystickCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObj.transform.SetParent(transform, false);

            var canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;

            var scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _joystickRoot = new GameObject("DualVirtualJoysticks", typeof(RectTransform));
            _joystickRoot.transform.SetParent(canvasObj.transform, false);
            var rootRt = _joystickRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var safeGo = new GameObject("JoystickSafeArea", typeof(RectTransform));
            safeGo.transform.SetParent(_joystickRoot.transform, false);
            _joystickSafeArea = safeGo.GetComponent<RectTransform>();
            _joystickSafeArea.anchorMin = Vector2.zero;
            _joystickSafeArea.anchorMax = Vector2.one;
            _joystickSafeArea.offsetMin = Vector2.zero;
            _joystickSafeArea.offsetMax = Vector2.zero;

            _ringSprite = CreateRingSprite(128, new Color(0f, 0.94f, 1f, 0.72f), new Color(0.05f, 0.08f, 0.13f, 0.55f));
            _circleSprite = CreateDiscSprite(96, new Color(0f, 0.94f, 1f, 0.9f));

            _moveJoystick = CreateJoystickWidget(
                _joystickSafeArea,
                "MoveJoystick",
                "MOVE",
                new Vector2(0f, 0f),
                new Vector2(115f, 246f),
                new Color(0f, 0.94f, 1f, 0.88f),
                out _moveJoystickRect);

            _lookJoystick = CreateJoystickWidget(
                _joystickSafeArea,
                "LookJoystick",
                "LOOK",
                new Vector2(1f, 0f),
                new Vector2(-115f, 246f),
                new Color(1f, 0.78f, 0.12f, 0.88f),
                out _lookJoystickRect);

            ApplyResponsiveJoystickLayout();
        }

        private void ApplyResponsiveJoystickLayout()
        {
            if (_joystickSafeArea == null) return;

            _lastJoyScreenW = Screen.width;
            _lastJoyScreenH = Screen.height;
            _lastJoySafeArea = Screen.safeArea;

            float sw = Mathf.Max(1f, Screen.width);
            float sh = Mathf.Max(1f, Screen.height);
            Rect sa = Screen.safeArea;

            _joystickSafeArea.anchorMin = new Vector2(sa.xMin / sw, sa.yMin / sh);
            _joystickSafeArea.anchorMax = new Vector2(sa.xMax / sw, sa.yMax / sh);
            _joystickSafeArea.offsetMin = Vector2.zero;
            _joystickSafeArea.offsetMax = Vector2.zero;

            bool isPortrait = sh > sw;
            float diameter = isPortrait ? 148f : 156f;
            float radius = diameter * 0.40f;
            float sideMargin = isPortrait ? 26f : 42f;
            float toolBarClearance = isPortrait ? 156f : 139f; // ForensicHUDController.BottomToolBarClearance on this canvas' scale
            float gapAboveToolBar = isPortrait ? 28f : 26f;
            float labelReserve = 30f;

            float centerY = toolBarClearance + gapAboveToolBar + labelReserve + diameter * 0.5f;
            float centerX = sideMargin + diameter * 0.5f;

            if (_moveJoystickRect != null)
            {
                _moveJoystickRect.sizeDelta = new Vector2(diameter, diameter);
                _moveJoystickRect.anchoredPosition = new Vector2(centerX, centerY);
            }
            if (_lookJoystickRect != null)
            {
                _lookJoystickRect.sizeDelta = new Vector2(diameter, diameter);
                _lookJoystickRect.anchoredPosition = new Vector2(-centerX, centerY);
            }

            _moveJoystick?.SetRadius(radius);
            _lookJoystick?.SetRadius(radius);
        }

        private VirtualJoystick CreateJoystickWidget(
            Transform parent,
            string name,
            string label,
            Vector2 anchor,
            Vector2 anchoredPos,
            Color accentColor,
            out RectTransform baseRt)
        {
            float diameter = joystickRadius * 2.5f;
            var baseGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(VirtualJoystick));
            baseGo.transform.SetParent(parent, false);

            baseRt = baseGo.GetComponent<RectTransform>();
            baseRt.anchorMin = anchor;
            baseRt.anchorMax = anchor;
            baseRt.pivot = new Vector2(0.5f, 0.5f);
            baseRt.anchoredPosition = anchoredPos;
            baseRt.sizeDelta = new Vector2(diameter, diameter);

            var baseImg = baseGo.GetComponent<Image>();
            baseImg.sprite = _ringSprite;
            baseImg.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.85f);
            baseImg.raycastTarget = true;

            var knobGo = new GameObject("Knob", typeof(RectTransform), typeof(Image));
            knobGo.transform.SetParent(baseGo.transform, false);
            var knobRt = knobGo.GetComponent<RectTransform>();
            knobRt.anchorMin = new Vector2(0.5f, 0.5f);
            knobRt.anchorMax = new Vector2(0.5f, 0.5f);
            knobRt.pivot = new Vector2(0.5f, 0.5f);
            knobRt.sizeDelta = new Vector2(diameter * 0.42f, diameter * 0.42f);

            var knobImg = knobGo.GetComponent<Image>();
            knobImg.sprite = _circleSprite;
            knobImg.color = accentColor;
            knobImg.raycastTarget = false;

            // Subtle high-contrast pill label cleanly below the ring
            var labelBg = new GameObject("LabelPill", typeof(RectTransform), typeof(Image));
            labelBg.transform.SetParent(baseGo.transform, false);
            var labelBgRt = labelBg.GetComponent<RectTransform>();
            labelBgRt.anchorMin = new Vector2(0.5f, 0f);
            labelBgRt.anchorMax = new Vector2(0.5f, 0f);
            labelBgRt.pivot = new Vector2(0.5f, 1f);
            labelBgRt.anchoredPosition = new Vector2(0f, -4f);
            labelBgRt.sizeDelta = new Vector2(96f, 26f);
            var bgImg = labelBg.GetComponent<Image>();
            bgImg.color = new Color(0.04f, 0.07f, 0.12f, 0.72f);
            bgImg.raycastTarget = false;

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(labelBg.transform, false);
            var labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;

            var txt = labelGo.GetComponent<Text>();
            txt.font = ForensicLab.UI.UITheme.Medium;
            txt.text = label;
            txt.fontSize = 16;
            txt.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.96f);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            var shadow = labelGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            var joy = baseGo.GetComponent<VirtualJoystick>();
            joy.Initialize(baseRt, knobRt, joystickRadius);
            return joy;
        }

        private static Sprite CreateRingSprite(int size, Color ringColor, Color fillColor)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = size * 0.5f;
            float outerR = half - 2f;
            float innerR = outerR - 4.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > outerR)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (r >= innerR)
                    {
                        float aa = Mathf.Clamp01(outerR - r + 0.5f);
                        tex.SetPixel(x, y, new Color(ringColor.r, ringColor.g, ringColor.b, ringColor.a * aa));
                    }
                    else
                    {
                        tex.SetPixel(x, y, fillColor);
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateDiscSprite(int size, Color color)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = size * 0.5f;
            float radius = half - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float aa = Mathf.Clamp01(radius - r + 0.5f);
                    tex.SetPixel(x, y, new Color(color.r, color.g, color.b, color.a * aa));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            private RectTransform _background;
            private RectTransform _handle;
            private float _radius;
            private int _activePointerId = int.MinValue;

            public Vector2 InputVector { get; private set; }

            public void Initialize(RectTransform background, RectTransform handle, float radius)
            {
                _background = background;
                _handle = handle;
                _radius = Mathf.Max(20f, radius);
            }

            public void SetRadius(float radius)
            {
                _radius = Mathf.Max(20f, radius);
            }

            public bool IsTrackingPointer(int pointerId)
            {
                return _activePointerId != int.MinValue && _activePointerId == pointerId;
            }

            public void OnPointerDown(PointerEventData eventData)
            {
                if (_activePointerId != int.MinValue) return;
                _activePointerId = eventData.pointerId;
                UpdateStick(eventData);
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (eventData.pointerId != _activePointerId) return;
                UpdateStick(eventData);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (eventData.pointerId != _activePointerId) return;
                ResetStick();
            }

            public void OnPointerCancel(PointerEventData eventData)
            {
                if (eventData.pointerId != _activePointerId) return;
                ResetStick();
            }

            private void OnDisable()
            {
                ResetStick();
            }

            private void UpdateStick(PointerEventData eventData)
            {
                if (_background == null || _handle == null) return;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_background, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
                {
                    return;
                }

                Vector2 clamped = Vector2.ClampMagnitude(localPt, _radius);
                _handle.anchoredPosition = clamped;
                Vector2 normalized = clamped / _radius;
                InputVector = normalized.magnitude < 0.08f ? Vector2.zero : normalized;
            }

            private void ResetStick()
            {
                _activePointerId = int.MinValue;
                InputVector = Vector2.zero;
                if (_handle != null) _handle.anchoredPosition = Vector2.zero;
            }
        }
    }
}
