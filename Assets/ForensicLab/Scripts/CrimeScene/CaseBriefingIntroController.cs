using System;
using System.Collections;
using ForensicLab.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForensicLab.CrimeScene
{
    /// <summary>
    /// Plays a cinematic Case Briefing Intro camera fly-through of the active case's main room
    /// with typewriter subtitle narration and procedural noir synth audio.
    /// </summary>
    public class CaseBriefingIntroController : MonoBehaviour
    {
        public static CaseBriefingIntroController Instance { get; private set; }

        [Header("References")]
        public Camera targetCamera;
        public CrimeSceneToolController toolController;

        [Header("Timing")]
        public float introDuration = 12.0f;
        [Tooltip("Characters revealed per second during typewriter narration.")]
        public float typewriterCharsPerSecond = 62f;

        public bool IsPlaying { get; private set; }

        public event Action OnIntroStarted;
        public event Action<string> OnSubtitleChanged;
        public event Action OnIntroFinished;

        private struct FlyWaypoint
        {
            public Vector3 position;
            public Vector3 lookTarget;
        }

        private static readonly FlyWaypoint[] Lab4bFlight = new FlyWaypoint[]
        {
            new FlyWaypoint { position = new Vector3(3.10f, 2.45f, -2.50f), lookTarget = new Vector3(0.15f, 0.70f, 0.70f) },
            new FlyWaypoint { position = new Vector3(-0.35f, 1.35f, -0.35f), lookTarget = new Vector3(-1.65f, 0.75f, 2.15f) },
            new FlyWaypoint { position = new Vector3(-1.45f, 1.15f, 0.90f), lookTarget = new Vector3(-1.85f, 0.45f, 2.25f) },
            new FlyWaypoint { position = new Vector3(0.00f, 1.65f, -3.00f), lookTarget = new Vector3(0.00f, 1.12f, 0.00f) }
        };

        // The other main rooms are all 9.2 m wide with their main table at z = 1.2
        private static readonly FlyWaypoint[] RoomFlight = new FlyWaypoint[]
        {
            new FlyWaypoint { position = new Vector3(2.90f, 2.60f, -3.10f), lookTarget = new Vector3(-0.40f, 0.90f, 1.60f) },
            new FlyWaypoint { position = new Vector3(-2.20f, 2.00f, -2.30f), lookTarget = new Vector3(0.20f, 0.90f, 1.30f) },
            new FlyWaypoint { position = new Vector3(0.00f, 1.50f, -1.00f), lookTarget = new Vector3(0.00f, 0.85f, 1.10f) },
            new FlyWaypoint { position = new Vector3(0.00f, 1.65f, -3.00f), lookTarget = new Vector3(0.00f, 1.12f, 0.00f) }
        };

        private FlyWaypoint[] _waypoints = Lab4bFlight;
        private string[] _narrationBeats = { string.Empty };

        private Coroutine _introRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (toolController == null) toolController = FindAnyObjectByType<CrimeSceneToolController>();
            if (targetCamera == null && toolController != null) targetCamera = toolController.sceneCamera;
            if (targetCamera == null) targetCamera = GameStateManager.Instance?.crimeSceneCamera;
        }

        public void PlayIntro()
        {
            if (targetCamera == null && toolController != null) targetCamera = toolController.sceneCamera;
            if (targetCamera == null) targetCamera = GameStateManager.Instance?.crimeSceneCamera;
            if (targetCamera == null) return;

            var c = GameStateManager.Instance?.activeCase;
            if (c == null || c.briefingBeats == null || c.briefingBeats.Length == 0) return;
            _narrationBeats = c.briefingBeats;
            _waypoints = c.caseId == "CASE-01" ? Lab4bFlight : RoomFlight;

            if (_introRoutine != null) StopCoroutine(_introRoutine);
            _introRoutine = StartCoroutine(RunFlyThroughRoutine());
        }

        public void SkipIntro()
        {
            if (!IsPlaying) return;
            if (_introRoutine != null)
            {
                StopCoroutine(_introRoutine);
                _introRoutine = null;
            }
            FinishIntro();
        }

        private void Update()
        {
            if (!IsPlaying || Keyboard.current == null) return;
            if (Keyboard.current.spaceKey.wasPressedThisFrame) // the back button is handled by the HUD
            {
                SkipIntro();
            }
        }

        private IEnumerator RunFlyThroughRoutine()
        {
            IsPlaying = true;
            OnIntroStarted?.Invoke();
            ForensicAudioManager.Instance?.PlayBriefingNoirIntro();

            float elapsed = 0f;
            int currentBeat = -1;
            float typeTimer = 0f;
            int revealedChars = 0;
            int tickCounter = 0;

            while (elapsed < introDuration)
            {
                if (GameStateManager.Instance != null &&
                    GameStateManager.Instance.currentPhase != GamePhase.CrimeSceneExplorationState)
                {
                    FinishIntro();
                    yield break;
                }

                elapsed += Time.deltaTime;
                float norm = Mathf.Clamp01(elapsed / introDuration);

                // Smooth 3-segment camera interpolation
                float segFloat = norm * (_waypoints.Length - 1);
                int segIdx = Mathf.Min(_waypoints.Length - 2, Mathf.FloorToInt(segFloat));
                float segT = Mathf.SmoothStep(0f, 1f, segFloat - segIdx);

                Vector3 pos = Vector3.Lerp(_waypoints[segIdx].position, _waypoints[segIdx + 1].position, segT);
                Vector3 look = Vector3.Lerp(_waypoints[segIdx].lookTarget, _waypoints[segIdx + 1].lookTarget, segT);

                targetCamera.transform.position = pos;
                Vector3 dir = (look - pos).normalized;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    targetCamera.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                }

                // Typewriter subtitle beat
                int beatIdx = Mathf.Clamp(Mathf.FloorToInt(norm * _narrationBeats.Length), 0, _narrationBeats.Length - 1);
                if (beatIdx != currentBeat)
                {
                    currentBeat = beatIdx;
                    revealedChars = 0;
                    typeTimer = 0f;
                    OnSubtitleChanged?.Invoke(string.Empty);
                }

                string fullLine = _narrationBeats[currentBeat];
                if (revealedChars < fullLine.Length)
                {
                    typeTimer += Time.deltaTime;
                    float rate = Mathf.Max(40f, typewriterCharsPerSecond);
                    int targetChars = Mathf.Min(fullLine.Length, Mathf.FloorToInt(typeTimer * rate));
                    // Guarantee full sentence finishes well before the beat transitions
                    float beatSpan = introDuration / Mathf.Max(1, _narrationBeats.Length);
                    float beatElapsed = elapsed - (currentBeat * beatSpan);
                    if (beatElapsed >= beatSpan * 0.65f)
                    {
                        targetChars = fullLine.Length;
                    }
                    if (targetChars > revealedChars)
                    {
                        revealedChars = targetChars;
                        OnSubtitleChanged?.Invoke(fullLine.Substring(0, revealedChars));
                        tickCounter++;
                        if (tickCounter % 3 == 0)
                        {
                            ForensicAudioManager.Instance?.PlayTypewriterTick();
                        }
                    }
                }

                yield return null;
            }

            _introRoutine = null;
            FinishIntro();
        }

        private void FinishIntro()
        {
            IsPlaying = false;
            ForensicAudioManager.Instance?.StopBriefingNoirIntro();

            if (targetCamera != null)
            {
                targetCamera.transform.position = new Vector3(0f, 1.65f, -3.0f);
                targetCamera.transform.rotation = Quaternion.Euler(10f, 0f, 0f);
            }

            if (toolController != null)
            {
                toolController.SyncCameraOrientation();
            }

            OnSubtitleChanged?.Invoke(string.Empty);
            OnIntroFinished?.Invoke();
        }
    }
}
