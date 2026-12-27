using UnityEngine;

namespace ForensicLab.Deduction
{
    /// <summary>
    /// Drives procedural breathing, camera-facing head/gaze tracking, and a nervous/sweating
    /// recoil animation on 3D suspect GLB models in the Interrogation Room.
    /// </summary>
    public class SuspectProceduralAnimator : MonoBehaviour
    {
        [Header("Tracking")]
        public Camera targetCamera;
        public float headTurnSpeed = 4.5f;
        public float maxYawOffset = 20f;
        public float maxPitchOffset = 8f;

        [Header("Breathing")]
        public float calmBreathSpeed = 1.6f;
        public float nervousBreathSpeed = 3.8f;
        public float breathScaleAmplitude = 0.014f;

        [Header("State")]
        public bool isNervous;

        private Vector3 _baseLocalPos;
        private Quaternion _baseLocalRot;
        private Vector3 _baseLocalScale;
        private bool _poseCaptured;

        private Transform _headBone;
        private Quaternion _headBoneBaseRot;

        private float _breathPhase;
        private float _recoilTimer;
        private float _recoilDuration = 1.15f;
        private float _currentYawOffset;
        private float _currentPitchOffset;

        private ParticleSystem _sweatParticles;

        private void Awake()
        {
            CaptureRestPose();
            FindOptionalHeadBone();
            EnsureSweatParticles();
        }

        public void CaptureRestPose()
        {
            if (_poseCaptured) return;
            _baseLocalPos = transform.localPosition;
            _baseLocalRot = transform.localRotation;
            _baseLocalScale = transform.localScale;
            _poseCaptured = true;
            _breathPhase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void FindOptionalHeadBone()
        {
            foreach (var child in GetComponentsInChildren<Transform>(true))
            {
                if (child == transform) continue;
                string lower = child.name.ToLowerInvariant();
                if (lower.Contains("head") || lower.Contains("neck"))
                {
                    _headBone = child;
                    _headBoneBaseRot = child.localRotation;
                    break;
                }
            }
        }

        private void EnsureSweatParticles()
        {
            if (_sweatParticles != null) return;

            GameObject go = new GameObject("SweatDroplets");
            go.transform.SetParent(transform, false);
            // Model faces +Z local (rotated 180 deg in room), so forehead is slightly +Z local
            go.transform.localPosition = new Vector3(0.06f, 1.56f, 0.14f);

            _sweatParticles = go.AddComponent<ParticleSystem>();
            var main = _sweatParticles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.75f;
            main.startSpeed = 0.12f;
            main.startSize = 0.022f;
            main.gravityModifier = 0.45f;
            main.startColor = new Color(0.72f, 0.94f, 1.0f, 0.85f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = _sweatParticles.emission;
            emission.rateOverTime = 7f;

            var shape = _sweatParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.09f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh != null)
            {
                Material mat = new Material(sh);
                mat.color = new Color(0.72f, 0.94f, 1.0f, 0.85f);
                renderer.sharedMaterial = mat;
            }
            CrimeScene.CrimeSceneToolController.MakeParticlesSoft(_sweatParticles);

            _sweatParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void SetNervous(bool nervous)
        {
            isNervous = nervous;
            if (_sweatParticles == null) EnsureSweatParticles();

            if (nervous)
            {
                if (!_sweatParticles.isPlaying) _sweatParticles.Play();
            }
            else
            {
                if (_sweatParticles.isPlaying)
                    _sweatParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        public void TriggerAlibiBrokenRecoil()
        {
            CaptureRestPose();
            _recoilTimer = _recoilDuration;
            SetNervous(true);
        }

        public void ResetState()
        {
            CaptureRestPose();
            _recoilTimer = 0f;
            _currentYawOffset = 0f;
            _currentPitchOffset = 0f;
            SetNervous(false);
            transform.localPosition = _baseLocalPos;
            transform.localRotation = _baseLocalRot;
            transform.localScale = _baseLocalScale;
            if (_headBone != null) _headBone.localRotation = _headBoneBaseRot;
        }

        private void Update()
        {
            if (!_poseCaptured) CaptureRestPose();

            float dt = Time.deltaTime;
            float speed = isNervous ? nervousBreathSpeed : calmBreathSpeed;
            float ampScale = isNervous ? 1.65f : 1.0f;
            _breathPhase += dt * speed;

            // 1. Procedural Breathing (chest expansion + subtle vertical rise)
            float breath = Mathf.Sin(_breathPhase);
            float scaleY = 1f + breath * breathScaleAmplitude * ampScale;
            float scaleXZ = 1f + breath * (breathScaleAmplitude * 0.65f) * ampScale;
            transform.localScale = new Vector3(
                _baseLocalScale.x * scaleXZ,
                _baseLocalScale.y * scaleY,
                _baseLocalScale.z * scaleXZ);

            Vector3 posOffset = new Vector3(0f, Mathf.Max(0f, breath) * 0.006f * ampScale, 0f);
            float recoilPitch = 0f;

            // 2. Nervous / Sweating Recoil Impulse
            if (_recoilTimer > 0f)
            {
                _recoilTimer = Mathf.Max(0f, _recoilTimer - dt);
                float norm = _recoilTimer / _recoilDuration; // 1 -> 0
                float curve = Mathf.Sin(norm * Mathf.PI);      // smooth punch out & ease back
                float tremor = Mathf.Sin(Time.time * 38f) * 0.016f * norm;

                posOffset.z += curve * 0.16f; // Step back from desk (+Z in room)
                posOffset.x += tremor;
                recoilPitch = -curve * 11f;   // Lean backward
            }
            else if (isNervous)
            {
                // Subtle anxious fidget / micro-tremor
                posOffset.x += Mathf.Sin(Time.time * 22f) * 0.003f;
                posOffset.z += 0.05f; // Slightly pulled back defensively
            }

            transform.localPosition = _baseLocalPos + posOffset;

            // 3. Head-Turn Tracking Toward Camera
            float targetYaw = 0f;
            float targetPitch = 0f;
            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam != null)
            {
                Vector3 headWorldPos = transform.position + Vector3.up * 1.48f;
                Vector3 toCam = (cam.transform.position - headWorldPos).normalized;
                if (toCam.sqrMagnitude > 0.001f)
                {
                    Quaternion worldLook = Quaternion.LookRotation(toCam, Vector3.up);
                    Quaternion parentRot = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
                    Quaternion desiredLocal = Quaternion.Inverse(parentRot) * worldLook;
                    Quaternion delta = Quaternion.Inverse(_baseLocalRot) * desiredLocal;
                    Vector3 deltaEuler = delta.eulerAngles;
                    float yaw = deltaEuler.y > 180f ? deltaEuler.y - 360f : deltaEuler.y;
                    float pitch = deltaEuler.x > 180f ? deltaEuler.x - 360f : deltaEuler.x;

                    targetYaw = Mathf.Clamp(yaw, -maxYawOffset, maxYawOffset);
                    targetPitch = Mathf.Clamp(pitch, -maxPitchOffset, maxPitchOffset);
                }
            }

            if (isNervous)
            {
                // Periodic nervous glance-away
                float dart = Mathf.Sin(Time.time * 2.3f);
                if (dart > 0.65f) targetYaw += 8f;
            }

            _currentYawOffset = Mathf.Lerp(_currentYawOffset, targetYaw, dt * headTurnSpeed);
            _currentPitchOffset = Mathf.Lerp(_currentPitchOffset, targetPitch + recoilPitch, dt * headTurnSpeed);

            if (_headBone != null)
            {
                transform.localRotation = _baseLocalRot * Quaternion.Euler(recoilPitch, _currentYawOffset * 0.35f, 0f);
                _headBone.localRotation = _headBoneBaseRot * Quaternion.Euler(_currentPitchOffset - recoilPitch, _currentYawOffset * 0.65f, 0f);
            }
            else
            {
                transform.localRotation = _baseLocalRot * Quaternion.Euler(_currentPitchOffset, _currentYawOffset, 0f);
            }
        }
    }
}
