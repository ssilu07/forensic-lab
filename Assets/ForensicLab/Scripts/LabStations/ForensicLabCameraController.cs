using System.Collections.Generic;
using ForensicLab.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ForensicLab.LabStations
{
    /// <summary>
    /// Smoothly glides and zooms the Lab Camera to frame each active Station (A-F)
    /// in the unobstructed left/center 62% of the screen, with right-drag orbit & scroll zoom.
    /// </summary>
    public class ForensicLabCameraController : MonoBehaviour
    {
        public static ForensicLabCameraController Instance { get; private set; }

        [System.Serializable]
        public struct StationViewPreset
        {
            public LabStationType station;
            public Vector3 lookTarget;
            public float yaw;
            public float pitch;
            public float distance;
        }

        [Header("Transition & Orbit Settings")]
        public float transitionSmoothTime = 0.35f;
        public float orbitSensitivity = 0.25f;
        public float zoomSensitivity = 0.12f;
        public float minDistance = 0.45f;
        public float maxDistance = 1.85f;

        [Header("Aspect-Ratio Responsive Framing")]
        public float landscapeFov = 58f;
        public float portraitTargetHorizontalFov = 50f;
        public float minPortraitFov = 64f;
        public float maxPortraitFov = 78f;
        public float portraitDistanceMultiplier = 1.24f;
        public float portraitViewportVerticalShift = 0.16f;
        public float landscapeRightPanelOffsetX = 0.12f;
        public float framingAdaptSpeed = 8f;

        private readonly Dictionary<LabStationType, StationViewPreset> _presets = new Dictionary<LabStationType, StationViewPreset>();
        private Camera _camera;
        private LabStationType _activeStation = LabStationType.Chromatography;
        private Vector3 _currentTarget;
        private Vector3 _desiredTarget;
        private Vector3 _targetVelocity;
        private float _currentYaw;
        private float _desiredYaw;
        private float _currentPitch = 28f;
        private float _desiredPitch = 28f;
        private float _currentDist = 0.85f;
        private float _desiredDist = 0.85f;
        private float _userZoomOffset;
        private float _currentFov = 58f;
        private float _desiredFov = 58f;
        private float _currentVerticalShift;
        private float _desiredVerticalShift;
        private float _lastAspect = -1f;
        private bool _isPortrait;
        private bool _isOrbiting;
        private Vector2 _lastPointerPos;

        private void Awake()
        {
            Instance = this;
            _camera = GetComponent<Camera>();
            if (_camera != null)
            {
                landscapeFov = _camera.fieldOfView;
                _currentFov = landscapeFov;
                _desiredFov = landscapeFov;
            }
            InitDefaultPresets();
        }

        private void Start()
        {
            var gm = GameStateManager.Instance;
            if (gm != null)
            {
                gm.OnLabStationChanged += FocusOnStation;
                gm.OnPhaseChanged += phase =>
                {
                    if (phase == GamePhase.ForensicLabState)
                    {
                        FocusOnStation(gm.activeLabStation, true);
                    }
                };
                FocusOnStation(gm.activeLabStation, true);
            }
            else
            {
                FocusOnStation(LabStationType.Chromatography, true);
            }
        }

        private void InitDefaultPresets()
        {
            // Base look targets are centered on each 3D station workbench mat.
            // In Landscape (aspect >= 1.0), landscapeRightPanelOffsetX shifts +X so the station sits
            // in the unobstructed left/center 62% beside the right-side Lab Assistant card.
            // In Portrait (aspect < 1.0), horizontal offset is 0 so the station is centered in the upper 55-60%.
            _presets[LabStationType.Chromatography] = new StationViewPreset
            {
                station = LabStationType.Chromatography,
                lookTarget = new Vector3(-1.14f, 1.06f, 0.00f),
                yaw = 8f,
                pitch = 22f,
                distance = 0.78f
            };
            _presets[LabStationType.FlameTest] = new StationViewPreset
            {
                station = LabStationType.FlameTest,
                lookTarget = new Vector3(-0.45f, 1.05f, 0.04f),
                yaw = 6f,
                pitch = 24f,
                distance = 0.78f
            };
            _presets[LabStationType.GelElectrophoresis] = new StationViewPreset
            {
                station = LabStationType.GelElectrophoresis,
                lookTarget = new Vector3(0.25f, 1.00f, 0.00f),
                yaw = 4f,
                pitch = 30f,
                distance = 0.82f
            };
            _presets[LabStationType.BloodTyping] = new StationViewPreset
            {
                station = LabStationType.BloodTyping,
                lookTarget = new Vector3(-1.00f, 0.96f, -0.34f),
                yaw = 6f,
                pitch = 36f,
                distance = 0.70f
            };
            _presets[LabStationType.ForensicMath] = new StationViewPreset
            {
                station = LabStationType.ForensicMath,
                lookTarget = new Vector3(-0.30f, 0.96f, -0.34f),
                yaw = 4f,
                pitch = 34f,
                distance = 0.72f
            };
            _presets[LabStationType.FingerprintMatcher] = new StationViewPreset
            {
                station = LabStationType.FingerprintMatcher,
                lookTarget = new Vector3(0.38f, 0.96f, -0.34f),
                yaw = 4f,
                pitch = 36f,
                distance = 0.70f
            };
        }

        public void FocusOnStation(LabStationType station) => FocusOnStation(station, false);

        public void FocusOnStation(LabStationType station, bool instant)
        {
            _activeStation = station;
            _userZoomOffset = 0f;
            if (!_presets.TryGetValue(station, out var preset))
                preset = _presets[LabStationType.Chromatography];

            _desiredYaw = preset.yaw;
            _desiredPitch = preset.pitch;
            ApplyAspectFramingForStation(preset, instant);

            if (instant)
            {
                _currentTarget = _desiredTarget;
                _currentYaw = _desiredYaw;
                _currentPitch = _desiredPitch;
                _currentDist = _desiredDist;
                _currentFov = _desiredFov;
                _currentVerticalShift = _desiredVerticalShift;
                ApplyTransform();
            }
        }

        public void ResetView()
        {
            var gm = GameStateManager.Instance;
            FocusOnStation(gm != null ? gm.activeLabStation : _activeStation, false);
        }

        private float GetCurrentAspect()
        {
            if (_camera != null && _camera.pixelHeight > 0)
                return (float)_camera.pixelWidth / _camera.pixelHeight;
            if (Screen.height > 0)
                return (float)Screen.width / Screen.height;
            return 16f / 9f;
        }

        private void ApplyAspectFramingForStation(StationViewPreset preset, bool snap)
        {
            float aspect = Mathf.Max(0.35f, GetCurrentAspect());
            _lastAspect = aspect;
            _isPortrait = aspect < 1.0f;

            if (_isPortrait)
            {
                // Widen vertical FOV so narrow portrait screens preserve horizontal visibility without clipping edges
                float requiredVerticalFov = Camera.HorizontalToVerticalFieldOfView(portraitTargetHorizontalFov, aspect);
                _desiredFov = Mathf.Clamp(requiredVerticalFov, minPortraitFov, maxPortraitFov);

                // Scale distance smoothly for ultra-tall phones (e.g., 9:19.5) vs standard 9:16
                float narrowBoost = Mathf.Clamp01((0.75f - aspect) / 0.35f);
                float distScale = portraitDistanceMultiplier + narrowBoost * 0.14f;
                _desiredDist = Mathf.Clamp(preset.distance * distScale + _userZoomOffset, minDistance, maxDistance);

                // Center horizontally (no right-panel X offset) and lift subject into upper 55-60% of viewport
                _desiredTarget = preset.lookTarget;
                _desiredVerticalShift = portraitViewportVerticalShift;
            }
            else
            {
                // Landscape: cinematic widescreen framing with subject framed cleanly beside the right panel
                _desiredFov = landscapeFov;
                _desiredDist = Mathf.Clamp(preset.distance + _userZoomOffset, minDistance, maxDistance);
                _desiredTarget = preset.lookTarget + new Vector3(landscapeRightPanelOffsetX, 0f, 0f);
                _desiredVerticalShift = 0f;
            }

            if (snap)
            {
                _currentFov = _desiredFov;
                _currentVerticalShift = _desiredVerticalShift;
                if (_camera != null) _camera.fieldOfView = _currentFov;
            }
        }

        private void Update()
        {
            var gm = GameStateManager.Instance;
            if (gm != null && gm.currentPhase != GamePhase.ForensicLabState) return;

            float aspect = GetCurrentAspect();
            if (Mathf.Abs(aspect - _lastAspect) > 0.005f)
            {
                if (_presets.TryGetValue(_activeStation, out var activePreset))
                {
                    ApplyAspectFramingForStation(activePreset, false);
                }
            }

            HandleOrbitAndZoom();

            float dt = Time.deltaTime;
            _currentTarget = Vector3.SmoothDamp(_currentTarget, _desiredTarget, ref _targetVelocity, transitionSmoothTime);
            _currentYaw = Mathf.LerpAngle(_currentYaw, _desiredYaw, dt * framingAdaptSpeed);
            _currentPitch = Mathf.Lerp(_currentPitch, _desiredPitch, dt * framingAdaptSpeed);
            _currentDist = Mathf.Lerp(_currentDist, _desiredDist, dt * framingAdaptSpeed);
            _currentFov = Mathf.Lerp(_currentFov, _desiredFov, dt * framingAdaptSpeed);
            _currentVerticalShift = Mathf.Lerp(_currentVerticalShift, _desiredVerticalShift, dt * framingAdaptSpeed);

            if (_camera != null)
            {
                _camera.fieldOfView = _currentFov;
            }

            ApplyTransform();
        }

        private void HandleOrbitAndZoom()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (overUI && !_isOrbiting) return;

            // Right mouse button or middle mouse button to orbit
            bool orbitButtonPressed = mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame;
            bool orbitButtonHeld = mouse.rightButton.isPressed || mouse.middleButton.isPressed;

            if (orbitButtonPressed)
            {
                _isOrbiting = true;
                _lastPointerPos = mouse.position.ReadValue();
            }
            else if (!orbitButtonHeld)
            {
                _isOrbiting = false;
            }

            if (_isOrbiting)
            {
                Vector2 pos = mouse.position.ReadValue();
                Vector2 delta = pos - _lastPointerPos;
                _lastPointerPos = pos;

                _desiredYaw += delta.x * orbitSensitivity;
                _desiredPitch = Mathf.Clamp(_desiredPitch - delta.y * orbitSensitivity, 12f, 65f);
            }

            float scrollY = mouse.scroll.ReadValue().y;
            if (!overUI && Mathf.Abs(scrollY) > 0.01f)
            {
                float nextDist = Mathf.Clamp(_desiredDist - Mathf.Sign(scrollY) * zoomSensitivity, minDistance, maxDistance);
                _userZoomOffset += (nextDist - _desiredDist);
                _desiredDist = nextDist;
            }
        }

        private void ApplyTransform()
        {
            Quaternion rot = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -_currentDist);

            // Vertical viewport shift: moving the effective look point downward along camera-up
            // places the 3D station cleanly in the upper 55-60% of the portrait screen above bottom controls.
            Vector3 effectiveTarget = _currentTarget;
            if (Mathf.Abs(_currentVerticalShift) > 0.0001f)
            {
                float halfFrustumHeight = _currentDist * Mathf.Tan(_currentFov * 0.5f * Mathf.Deg2Rad);
                Vector3 camUp = rot * Vector3.up;
                effectiveTarget -= camUp * (2f * _currentVerticalShift * halfFrustumHeight);
            }

            transform.position = effectiveTarget + offset;
            transform.rotation = rot;
        }
    }
}
