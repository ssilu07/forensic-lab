using System;
using System.Collections;
using System.Collections.Generic;
using ForensicLab.Core;
using UnityEngine;

namespace ForensicLab.Deduction
{
    public enum InterrogationTopic
    {
        EightPM,
        FumeHood
    }

    /// <summary>
    /// 3D Suspect Interrogation Room controller.
    /// Drives procedural suspect breathing, camera-facing head tracking, nervous/sweating recoil,
    /// dramatic camera framing, and branching interrogation questions to uncover motives.
    /// </summary>
    public class InterrogationController : MonoBehaviour
    {
        public static InterrogationController Instance { get; private set; }

        [Header("3D Suspect Models")]
        public GameObject elenaModel;
        public GameObject marcusModel;
        public GameObject liamModel;

        [Header("Cinematic Framing")]
        public Camera interrogationCamera;
        public Light overheadLamp;
        public float cameraSwayAmplitude = 0.12f;
        public float cameraSwaySpeed = 0.45f;

        [Header("Aspect-Ratio Responsive Framing")]
        public float landscapeFov = 48f;
        public float landscapePullInZ = 0.34f;
        public float landscapeViewportHorizontalShift = 0.24f;
        public float portraitTargetHorizontalFov = 44f;
        public float minPortraitFov = 56f;
        public float maxPortraitFov = 64f;
        public float portraitPullbackZ = 0.04f;
        public float portraitViewportVerticalShift = 0.20f;
        public float framingAdaptSpeed = 8f;

        public string activeSuspectId = "suspect_elena";

        public event Action<string, string, bool> OnDialogueUpdated;
        public event Action<string, string> OnMotiveUncovered;

        private readonly Dictionary<string, GameObject> _models = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, SuspectProceduralAnimator> _animators = new Dictionary<string, SuspectProceduralAnimator>();
        private readonly Dictionary<string, List<string>> _uncoveredMotives = new Dictionary<string, List<string>>();
        private readonly HashSet<string> _askedTopics = new HashSet<string>();

        private Vector3 _camBasePos;
        private Quaternion _camBaseRot;
        private bool _camPoseCaptured;
        private float _currentFov = 50f;
        private float _currentPullbackZ;
        private float _currentVerticalShift;
        private float _currentHorizontalShift;
        private float _lastAspect = -1f;
        private float _zoomImpulseTimer;
        private Color _lampBaseColor = new Color(1f, 0.90f, 0.72f);
        private float _lampBaseIntensity = 3.5f;
        private Coroutine _lampFlashRoutine;

        private void Awake()
        {
            Instance = this;
            ResolveSceneReferences();
            RegisterModels();
        }

        private void ResolveSceneReferences()
        {
            if (interrogationCamera == null)
            {
                interrogationCamera = GetComponentInChildren<Camera>(true);
                if (interrogationCamera == null && GameStateManager.Instance != null)
                    interrogationCamera = GameStateManager.Instance.interrogationCamera;
            }

            if (interrogationCamera != null && !_camPoseCaptured)
            {
                _camBasePos = interrogationCamera.transform.localPosition;
                _camBaseRot = interrogationCamera.transform.localRotation;
                _currentFov = landscapeFov;
                _camPoseCaptured = true;
            }

            if (overheadLamp == null)
            {
                overheadLamp = GetComponentInChildren<Light>(true);
            }

            if (overheadLamp != null)
            {
                _lampBaseColor = overheadLamp.color;
                _lampBaseIntensity = overheadLamp.intensity;
            }
        }

        private void RegisterModels()
        {
            _models.Clear();
            RegisterSuspectModel("suspect_elena", elenaModel);
            RegisterSuspectModel("suspect_marcus", marcusModel);
            RegisterSuspectModel("suspect_liam", liamModel);
        }

        private void RegisterSuspectModel(string suspectId, GameObject model)
        {
            if (model == null) return;
            _models[suspectId] = model;

            var anim = model.GetComponent<SuspectProceduralAnimator>();
            if (anim == null) anim = model.AddComponent<SuspectProceduralAnimator>();
            anim.targetCamera = interrogationCamera;
            _animators[suspectId] = anim;
        }

        private void Update()
        {
            if (GameStateManager.Instance != null &&
                GameStateManager.Instance.currentPhase != GamePhase.InterrogationState)
            {
                return;
            }

            UpdateCinematicCamera();
        }

        private float GetCurrentAspect()
        {
            if (interrogationCamera != null && interrogationCamera.pixelHeight > 0)
                return (float)interrogationCamera.pixelWidth / interrogationCamera.pixelHeight;
            if (Screen.height > 0)
                return (float)Screen.width / Screen.height;
            return 16f / 9f;
        }

        private void UpdateCinematicCamera(bool instant = false)
        {
            if (interrogationCamera == null) return;
            if (!_camPoseCaptured)
            {
                _camBasePos = interrogationCamera.transform.localPosition;
                _camBaseRot = interrogationCamera.transform.localRotation;
                _currentFov = landscapeFov;
                _camPoseCaptured = true;
            }

            float aspect = Mathf.Max(0.35f, GetCurrentAspect());
            bool isPortrait = aspect < 1.0f;
            _lastAspect = aspect;

            float desiredFov;
            float desiredPullbackZ;
            float desiredVerticalShift;
            float desiredHorizontalShift;

            if (isPortrait)
            {
                // Portrait: frame suspect large and unobstructed in the upper half above the bottom dialogue panel
                float requiredVerticalFov = Camera.HorizontalToVerticalFieldOfView(portraitTargetHorizontalFov, aspect);
                desiredFov = Mathf.Clamp(requiredVerticalFov, minPortraitFov, maxPortraitFov);

                float narrowBoost = Mathf.Clamp01((0.75f - aspect) / 0.35f);
                desiredPullbackZ = portraitPullbackZ + narrowBoost * 0.14f;
                desiredVerticalShift = portraitViewportVerticalShift;
                desiredHorizontalShift = 0f;
            }
            else
            {
                // Landscape: pull closer and shift look target right so the 3D suspect is framed large on the left side
                desiredFov = landscapeFov;
                desiredPullbackZ = -landscapePullInZ;
                desiredVerticalShift = 0.03f;
                desiredHorizontalShift = landscapeViewportHorizontalShift;
            }

            float blend = instant ? 1f : Mathf.Clamp01(Time.deltaTime * framingAdaptSpeed);
            _currentFov = Mathf.Lerp(_currentFov, desiredFov, blend);
            _currentPullbackZ = Mathf.Lerp(_currentPullbackZ, desiredPullbackZ, blend);
            _currentVerticalShift = Mathf.Lerp(_currentVerticalShift, desiredVerticalShift, blend);
            _currentHorizontalShift = Mathf.Lerp(_currentHorizontalShift, desiredHorizontalShift, blend);
            interrogationCamera.fieldOfView = _currentFov;

            float swayScale = isPortrait ? 0.55f : 0.85f;
            float swayX = Mathf.Sin(Time.time * cameraSwaySpeed) * (cameraSwayAmplitude * swayScale);
            float swayY = Mathf.Cos(Time.time * cameraSwaySpeed * 0.7f) * 0.025f;

            float zoomZ = 0f;
            if (_zoomImpulseTimer > 0f)
            {
                _zoomImpulseTimer = Mathf.Max(0f, _zoomImpulseTimer - Time.deltaTime);
                float t = _zoomImpulseTimer / 1.4f;
                zoomZ = Mathf.Sin(t * Mathf.PI) * 0.24f;
            }

            Vector3 targetPos = _camBasePos + new Vector3(swayX, swayY, zoomZ - _currentPullbackZ);
            interrogationCamera.transform.localPosition = targetPos;

            // Keep suspect's head & upper torso framed large in the upper area (Portrait) or left area (Landscape)
            Vector3 suspectFocus = new Vector3(0f, 1.32f, 0.68f);
            float dist = Vector3.Distance(targetPos, suspectFocus);
            float halfFrustumHeight = dist * Mathf.Tan(_currentFov * 0.5f * Mathf.Deg2Rad);
            float halfFrustumWidth = halfFrustumHeight * aspect;
            Vector3 lookPoint = suspectFocus
                - Vector3.up * (2f * _currentVerticalShift * halfFrustumHeight)
                + Vector3.right * (2f * _currentHorizontalShift * halfFrustumWidth);

            Vector3 dir = (lookPoint - targetPos).normalized;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                interrogationCamera.transform.localRotation = targetRot;
            }
        }

        public void SelectSuspect(string suspectId)
        {
            ResolveSceneReferences();
            RegisterModels();
            activeSuspectId = suspectId;
            UpdateCinematicCamera(instant: true);

            foreach (var kv in _models)
            {
                if (kv.Value != null) kv.Value.SetActive(kv.Key == suspectId);
            }

            var sus = GetSuspect(suspectId);
            if (sus != null)
            {
                if (_animators.TryGetValue(suspectId, out var anim) && anim != null)
                {
                    anim.targetCamera = interrogationCamera;
                    anim.SetNervous(sus.alibiBroken);
                }

                string line = sus.alibiBroken
                    ? $"[ALIBI BROKEN] {sus.alibiBrokenExplanation}"
                    : $"\"{sus.alibiStatement}\"";
                OnDialogueUpdated?.Invoke(sus.fullName, line, sus.alibiBroken);
            }
        }

        public void AskBranchingQuestion(InterrogationTopic topic)
        {
            var sus = GetSuspect(activeSuspectId);
            if (sus == null) return;

            string topicKey = $"{sus.suspectId}:{topic}";
            bool firstTime = _askedTopics.Add(topicKey);
            if (firstTime)
            {
                GameStateManager.Instance?.AddXP(25);
            }

            ForensicAudioManager.Instance?.PlayUVClick();

            GetBranchingResponse(sus.suspectId, topic, out string responseLine, out string motiveTag, out bool makesNervous);

            if (!string.IsNullOrEmpty(motiveTag))
            {
                RecordMotive(sus.suspectId, motiveTag);
            }

            if (makesNervous && _animators.TryGetValue(sus.suspectId, out var anim) && anim != null)
            {
                anim.SetNervous(true);
            }

            OnDialogueUpdated?.Invoke(sus.fullName, responseLine, sus.alibiBroken);
        }

        public void AskAbout8PM() => AskBranchingQuestion(InterrogationTopic.EightPM);
        public void AskAboutFumeHood() => AskBranchingQuestion(InterrogationTopic.FumeHood);

        private static void GetBranchingResponse(
            string suspectId,
            InterrogationTopic topic,
            out string line,
            out string motiveTag,
            out bool makesNervous)
        {
            motiveTag = null;
            makesNervous = false;

            switch (suspectId)
            {
                case "suspect_elena":
                    if (topic == InterrogationTopic.EightPM)
                    {
                        line = "\"Fine—Sterling confronted me at 8:00 PM about my failed catalyst assay! I walked out at 8:05 PM because I couldn't risk a grant audit, NOT at 9:00 PM!\"";
                        motiveTag = "Motive: Grant Audit & Failed Assay Cover-up";
                        makesNervous = true;
                    }
                    else
                    {
                        line = "\"The Fume Hood? When I left around 8:00 PM, Marcus Cole was arguing with Sterling by the hood, holding a heavy toolkit and Copper(II) neutralizer.\"";
                        motiveTag = "Intel: Saw Marcus Cole near Fume Hood at 8:00 PM";
                    }
                    break;

                case "suspect_marcus":
                    if (topic == InterrogationTopic.EightPM)
                    {
                        line = "\"At 8:00 PM I was on the loading dock—someone must've cloned my #409 badge! Look, Sterling was about to cancel my safety contract, okay? That doesn't make me a thief!\"";
                        motiveTag = "Motive: Contractor Retainer Cancellation & Debt";
                        makesNervous = true;
                    }
                    else
                    {
                        line = "\"I barely touched the Fume Hood—everyone knows that tempered glass latch jams from the left! And any turquoise dust there is just standard lab neutralizer...\"";
                        motiveTag = "Slip-up: Insider knowledge of jammed Fume Hood latch";
                        makesNervous = true;
                    }
                    break;

                case "suspect_liam":
                    if (topic == InterrogationTopic.EightPM)
                    {
                        line = "\"At 8:00 PM I was in the library annex, fuming because Sterling cut my name off the catalyst patent! I wanted the trials delayed, not the formula stolen.\"";
                        motiveTag = "Motive: Patent Authorship Dispute";
                    }
                    else
                    {
                        line = "\"I left the warning note at 5:00 PM, but around 8:10 PM I saw someone in heavy rubber safety boots wiping down the Fume Hood threshold before slipping out.\"";
                        motiveTag = "Intel: Saw rubber safety boots at Fume Hood (8:10 PM)";
                    }
                    break;

                default:
                    line = "\"I have nothing else to say, Detective.\"";
                    break;
            }
        }

        private void RecordMotive(string suspectId, string motiveTag)
        {
            if (!_uncoveredMotives.TryGetValue(suspectId, out var list))
            {
                list = new List<string>();
                _uncoveredMotives[suspectId] = list;
            }

            if (!list.Contains(motiveTag))
            {
                list.Add(motiveTag);
                OnMotiveUncovered?.Invoke(suspectId, motiveTag);
            }
        }

        public string GetUncoveredMotivesSummary(string suspectId)
        {
            if (_uncoveredMotives.TryGetValue(suspectId, out var list) && list.Count > 0)
            {
                return string.Join(" | ", list);
            }
            return "No extra motives uncovered yet — ask branching questions!";
        }

        public bool HasUncoveredAnyMotive()
        {
            return _askedTopics.Count > 0;
        }

        public bool PresentEvidence(string evidenceId)
        {
            var gm = GameStateManager.Instance;
            if (gm == null) return false;
            var ev = gm.GetEvidence(evidenceId);
            var sus = GetSuspect(activeSuspectId);
            if (ev == null || sus == null) return false;

            bool match = (!string.IsNullOrEmpty(ev.linkedSuspectId) && ev.linkedSuspectId == sus.suspectId);
            if (match)
            {
                sus.alibiBroken = true;
                gm.AddXP(150);
                DeductionBoardController.Instance?.RegisterDirectLink(ev.evidenceId, sus.suspectId, true);
                ForensicAudioManager.Instance?.PlayEvidenceMatched();
                ForensicAudioManager.Instance?.PlayRecoilSting();

                if (_animators.TryGetValue(sus.suspectId, out var anim) && anim != null)
                {
                    anim.TriggerAlibiBrokenRecoil();
                }

                _zoomImpulseTimer = 1.4f;
                TriggerLampTensionFlash();

                OnDialogueUpdated?.Invoke(sus.fullName, $"OBJECTION! ALIBI BROKEN!\n\"{sus.alibiBrokenExplanation}\"", true);
                return true;
            }

            gm.ResetCombo();
            ForensicAudioManager.Instance?.PlayPenalty();
            OnDialogueUpdated?.Invoke(sus.fullName, $"\"That '{ev.title}' has nothing to do with me, Detective!\"", false);
            return false;
        }

        private void TriggerLampTensionFlash()
        {
            if (overheadLamp == null || !gameObject.activeInHierarchy) return;
            if (_lampFlashRoutine != null) StopCoroutine(_lampFlashRoutine);
            _lampFlashRoutine = StartCoroutine(LampTensionFlashRoutine());
        }

        private IEnumerator LampTensionFlashRoutine()
        {
            Color tensionRed = new Color(1f, 0.35f, 0.28f);
            float duration = 0.65f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float pulse = Mathf.Sin((t / duration) * Mathf.PI);
                overheadLamp.color = Color.Lerp(_lampBaseColor, tensionRed, pulse * 0.8f);
                overheadLamp.intensity = Mathf.Lerp(_lampBaseIntensity, _lampBaseIntensity * 1.45f, pulse);
                yield return null;
            }
            overheadLamp.color = _lampBaseColor;
            overheadLamp.intensity = _lampBaseIntensity;
            _lampFlashRoutine = null;
        }

        public void ResetInterrogationState()
        {
            _uncoveredMotives.Clear();
            _askedTopics.Clear();
            _zoomImpulseTimer = 0f;
            foreach (var anim in _animators.Values)
            {
                if (anim != null) anim.ResetState();
            }
        }

        private SuspectProfile GetSuspect(string id)
        {
            var c = GameStateManager.Instance?.activeCase;
            if (c == null) return null;
            foreach (var s in c.suspects)
                if (s.suspectId == id) return s;
            return null;
        }
    }
}
