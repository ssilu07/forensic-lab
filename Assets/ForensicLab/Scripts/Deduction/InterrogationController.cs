using System;
using System.Collections;
using System.Collections.Generic;
using ForensicLab.Core;
using UnityEngine;

namespace ForensicLab.Deduction
{
    public enum InterrogationTopic
    {
        /// <summary>When the incident happened (e.g. 8:00 PM in Case 01).</summary>
        IncidentTime,
        /// <summary>The key object or place of the crime (e.g. the Fume Hood in Case 01).</summary>
        KeyLocation
    }

    [Serializable]
    public class SuspectModelEntry
    {
        public string suspectId;
        public GameObject model;
    }

    /// <summary>
    /// 3D Suspect Interrogation Room controller.
    /// Drives procedural suspect breathing, camera-facing head tracking, nervous/sweating recoil,
    /// dramatic camera framing, and branching interrogation questions to uncover motives.
    /// </summary>
    public class InterrogationController : MonoBehaviour
    {
        private static InterrogationController _instance;

        /// <summary>Also finds the controller while the interrogation room is still switched off.</summary>
        public static InterrogationController Instance
        {
            get
            {
                if (_instance == null) _instance = FindAnyObjectByType<InterrogationController>(FindObjectsInactive.Include);
                return _instance;
            }
        }

        [Header("3D Suspect Models")]
        public GameObject elenaModel;
        public GameObject marcusModel;
        public GameObject liamModel;
        [Tooltip("Suspects of Case 02 and later")]
        public List<SuspectModelEntry> extraSuspectModels = new List<SuspectModelEntry>();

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
        private readonly HashSet<string> _rewardedEvidence = new HashSet<string>();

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
            _instance = this;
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
            foreach (var entry in extraSuspectModels)
            {
                if (entry != null) RegisterSuspectModel(entry.suspectId, entry.model);
            }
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

            string responseLine, motiveTag;
            bool makesNervous;
            if (!string.IsNullOrEmpty(sus.timeAnswer))
            {
                bool time = topic == InterrogationTopic.IncidentTime;
                responseLine = time ? sus.timeAnswer : sus.placeAnswer;
                motiveTag = time ? sus.timeMotive : sus.placeMotive;
                makesNervous = time ? sus.timeNervous : sus.placeNervous;
            }
            else
            {
                GetBranchingResponse(sus.suspectId, topic, out responseLine, out motiveTag, out makesNervous);
            }

            if (!string.IsNullOrEmpty(motiveTag))
            {
                RecordMotive(sus.suspectId, motiveTag);
            }

            if (makesNervous && _animators.TryGetValue(sus.suspectId, out var anim) && anim != null)
            {
                anim.SetNervous(true);
            }

            OnDialogueUpdated?.Invoke(sus.fullName, responseLine, sus.alibiBroken);
            GameStateManager.Instance?.SaveCase();
        }

        public void AskAboutIncidentTime() => AskBranchingQuestion(InterrogationTopic.IncidentTime);
        public void AskAboutKeyLocation() => AskBranchingQuestion(InterrogationTopic.KeyLocation);

        /// <summary>Button text for a question topic, worded for the active case.</summary>
        public static string GetTopicLabel(string caseId, InterrogationTopic topic)
        {
            bool time = topic == InterrogationTopic.IncidentTime;
            var c = GameStateManager.Instance?.activeCase;
            string own = c != null && c.caseId == caseId ? (time ? c.topicTimeLabel : c.topicPlaceLabel) : null;
            if (!string.IsNullOrEmpty(own)) return own;
            switch (caseId)
            {
                case "CASE-02": return time ? "ASK ABOUT 9:00 PM" : "ASK ABOUT DECANTER";
                case "CASE-03": return time ? "ASK ABOUT 8:15 PM" : "ASK ABOUT AIRLOCK";
                default: return time ? "ASK ABOUT 8:00 PM" : "ASK ABOUT FUME HOOD";
            }
        }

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
                    if (topic == InterrogationTopic.IncidentTime)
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
                    if (topic == InterrogationTopic.IncidentTime)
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
                    if (topic == InterrogationTopic.IncidentTime)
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

                case "suspect_victoria":
                    if (topic == InterrogationTopic.IncidentTime)
                    {
                        line = "\"Very well, I was not in the Atrium at 9:00 PM. I was on the phone with my bank. The gala fund is empty, and I invented the 9:30 toast so the donors would never find out.\"";
                        motiveTag = "Motive: Hiding the Bankrupt Gala Fund";
                        makesNervous = true;
                    }
                    else
                    {
                        line = "\"Only the sommelier handles the reserve decanter. Shortly before 9:00 PM I saw Julian leave the cellar with a napkin wrapped around a bleeding finger.\"";
                        motiveTag = "Intel: Saw Julian leave the cellar with a cut finger";
                    }
                    break;

                case "suspect_julian":
                    if (topic == InterrogationTopic.IncidentTime)
                    {
                        line = "\"I was in the kitchen at 9:00 PM, plating desserts! Yes, Lord Alistair was going to replace me after twenty years of service. I was furious, but anger is not poison!\"";
                        motiveTag = "Motive: About to be dismissed by Lord Alistair";
                        makesNervous = true;
                    }
                    else
                    {
                        line = "\"I never touched that decanter! And a bitter white powder would dissolve in red wine long before anyone noticed... I mean, that is what people are saying.\"";
                        motiveTag = "Slip-up: Knew the poison was a bitter white powder";
                        makesNervous = true;
                    }
                    break;

                case "suspect_claire":
                    if (topic == InterrogationTopic.IncidentTime)
                    {
                        line = "\"At 9:00 PM I was in the cloakroom, correcting the pledge ledger. Lord Alistair had ordered an audit for Monday, and I had moved some money without permission. That is all I was hiding!\"";
                        motiveTag = "Motive: Fear of the Monday Charity Audit";
                        makesNervous = true;
                    }
                    else
                    {
                        line = "\"I cared about who sat at Table 1, not what they drank. It was Julian who insisted that the reserve decanter be poured for Lord Alistair and nobody else.\"";
                        motiveTag = "Intel: Julian reserved the decanter for Lord Alistair only";
                    }
                    break;

                case "suspect_nadia":
                    if (topic == InterrogationTopic.IncidentTime)
                    {
                        line = "\"All right, I was not at my desk at 8:15 PM. I left early and my account stayed logged in until 10:15 PM. I had stored unregistered virus samples, and an inspection would end my career.\"";
                        motiveTag = "Motive: Hiding Unregistered Virus Samples";
                        makesNervous = true;
                    }
                    else
                    {
                        line = "\"The airlock was opened with the manual breach lever. My scientists are never taught that procedure. Only Viktor's security team practises it.\"";
                        motiveTag = "Intel: Only the security team knows the manual breach lever";
                    }
                    break;

                case "suspect_viktor":
                    if (topic == InterrogationTopic.IncidentTime)
                    {
                        line = "\"At 8:15 PM I was walking the outer fence, alone. Yes, the board was about to replace my whole team with a private contractor. Fifteen years of loyalty, for nothing! But I am no thief.\"";
                        motiveTag = "Motive: Security Team About to be Replaced";
                        makesNervous = true;
                    }
                    else
                    {
                        line = "\"I was never near the airlock. Besides, a small calcium charge only cracks the seal. The thief still had to pull the lever by hand... That is just my professional opinion.\"";
                        motiveTag = "Slip-up: Described the calcium charge and lever in detail";
                        makesNervous = true;
                    }
                    break;

                case "suspect_devon":
                    if (topic == InterrogationTopic.IncidentTime)
                    {
                        line = "\"At 8:15 PM I was in the cryo plant room, checking pressure gauges. I have worked double shifts for months without overtime pay. I complained about it, but I did not rob anyone!\"";
                        motiveTag = "Motive: Unpaid Overtime Dispute";
                    }
                    else
                    {
                        line = "\"Viktor called me and wanted cryo-sensor B2 switched off for \"scheduled venting\". Later I saw him in the security bay, brushing white dust off his boots.\"";
                        motiveTag = "Intel: Viktor asked for cryo-sensor B2 to be switched off";
                        makesNervous = true;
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
            if (ev == null || sus == null || !ev.isCollected || !ev.isAnalyzed) return false;

            bool match = (!string.IsNullOrEmpty(ev.linkedSuspectId) && ev.linkedSuspectId == sus.suspectId);
            if (match)
            {
                sus.alibiBroken = true;
                if (_rewardedEvidence.Add(ev.evidenceId)) gm.AddXP(150); // once per clue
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
            _rewardedEvidence.Clear();
            _zoomImpulseTimer = 0f;
            foreach (var anim in _animators.Values)
            {
                if (anim != null) anim.ResetState();
            }
        }

        public void WriteTo(CaseSave save)
        {
            save.askedTopics = new List<string>(_askedTopics);
            save.rewardedEvidence = new List<string>(_rewardedEvidence);
            foreach (var kv in _uncoveredMotives)
                foreach (string tag in kv.Value) save.motives.Add($"{kv.Key}|{tag}");
        }

        public void ReadFrom(CaseSave save)
        {
            _askedTopics.UnionWith(save.askedTopics);
            _rewardedEvidence.UnionWith(save.rewardedEvidence);
            foreach (string entry in save.motives)
            {
                int cut = entry.IndexOf('|');
                if (cut > 0) RecordMotive(entry.Substring(0, cut), entry.Substring(cut + 1));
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
