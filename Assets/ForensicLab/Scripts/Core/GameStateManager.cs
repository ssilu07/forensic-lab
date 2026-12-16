using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForensicLab.Core
{
    public enum GamePhase
    {
        CaseSelectLobbyState,
        CrimeSceneExplorationState,
        ForensicLabState,
        InterrogationState,
        DeductionBoardState,
        CaseResolutionState
    }

    /// <summary>
    /// Central State Machine, Multi-Case Campaign Manager, & Difficulty Controller for ForensicLab 3D.
    /// Manages transitions between Case Select Lobby, Crime Scene, 6-Station Lab, Interrogation, Deduction Board, and Resolution.
    /// </summary>
    public class GameStateManager : MonoBehaviour
    {
        public static GameStateManager Instance { get; private set; }

        private const string PrefUnlockedCasesKey = "ForensicLab_UnlockedCases";
        private const string PrefCompletedCasesKey = "ForensicLab_CompletedCases";

        [Header("Campaign & Active Case")]
        public List<CaseDataSO> campaignCases = new List<CaseDataSO>();
        public CaseDataSO activeCase;
        public DifficultyMode difficultyMode = DifficultyMode.GuidedStudent;

        [Header("Phase Roots & Cameras")]
        public GameObject crimeSceneRoot;
        public GameObject forensicLabRoot;
        public GameObject interrogationRoot;
        public GameObject deductionBoardRoot;
        public Camera crimeSceneCamera;
        public Camera forensicLabCamera;
        public Camera interrogationCamera;
        public Camera deductionBoardCamera;

        [Header("3 Crime Scene Locations")]
        public GameObject lab4bLocationRoot;
        public GameObject vaultLocationRoot;
        public GameObject dockLocationRoot;
        public string activeLocationKey = "lab4b";

        [Header("Current State")]
        public GamePhase currentPhase = GamePhase.CaseSelectLobbyState;
        public LabStationType activeLabStation = LabStationType.Chromatography;

        [Header("Scoring & Progression")]
        public int xp = 0;
        public int combo = 1;
        public int wrongAccusationPenalties = 0;
        public int wrongGuessPenalties = 0;
        public int hintsUsed = 0;
        public int quizCorrectCount = 0;
        public int quizAttemptedCount = 0;
        public int quizBonusXpEarned = 0;
        public float caseStartTime;

        public bool AreHintsEnabled => difficultyMode == DifficultyMode.GuidedStudent;
        public bool IsFormulaCoachEnabled => difficultyMode == DifficultyMode.GuidedStudent;
        public bool IsProMode => difficultyMode == DifficultyMode.ProCSI;
        public float LuminolDurationSeconds => 25f;

        public event Action<GamePhase> OnPhaseChanged;
        public event Action<CaseDataSO> OnCaseChanged;
        public event Action<DifficultyMode> OnDifficultyChanged;
        public event Action<string> OnLocationChanged;
        public event Action<int, int> OnXPChanged;
        public event Action<EvidenceItemData> OnEvidenceCollected;
        public event Action<EvidenceItemData> OnEvidenceAnalyzed;
        public event Action<LabStationType> OnLabStationChanged;
        public event Action<bool, string> OnVerdictSubmitted;

        private readonly Dictionary<string, EvidenceItemData> _evidenceLookup = new Dictionary<string, EvidenceItemData>();
        private readonly HashSet<string> _unlockedCaseIds = new HashSet<string> { "CASE-01" };
        private readonly HashSet<string> _completedCaseIds = new HashSet<string>();
        private readonly HashSet<string> _completedQuizzes = new HashSet<string>();

        public bool HasCompletedQuiz(string evidenceId)
        {
            return !string.IsNullOrEmpty(evidenceId) && _completedQuizzes.Contains(evidenceId);
        }

        public void RecordQuizResult(string evidenceId, bool isCorrect, int bonusXp)
        {
            if (string.IsNullOrEmpty(evidenceId) || !_completedQuizzes.Add(evidenceId))
                return;

            quizAttemptedCount++;
            if (isCorrect)
            {
                quizCorrectCount++;
                quizBonusXpEarned += bonusXp;
                xp += bonusXp;
                OnXPChanged?.Invoke(xp, combo);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            LoadCampaignProgress();
            EnsureCampaignCasesBuilt();
            EnsurePilotCaseLoaded();
            caseStartTime = Time.realtimeSinceStartup;
        }

        private void Start()
        {
            TransitionToPhase(GamePhase.CaseSelectLobbyState);
        }

        private void EnsureCampaignCasesBuilt()
        {
            if (campaignCases == null) campaignCases = new List<CaseDataSO>();
            if (campaignCases.Count >= 3) return;

            campaignCases.Clear();
            string[] ids = { "CASE-01", "CASE-02", "CASE-03" };
            foreach (string id in ids)
            {
                var c = ScriptableObject.CreateInstance<CaseDataSO>();
                c.InitializeByCaseId(id);
                campaignCases.Add(c);
            }
        }

        private void LoadCampaignProgress()
        {
            _unlockedCaseIds.Clear();
            _unlockedCaseIds.Add("CASE-01"); // Case 01 is always unlocked as the free pilot

            string unlockedRaw = PlayerPrefs.GetString(PrefUnlockedCasesKey, "CASE-01");
            foreach (string id in unlockedRaw.Split(','))
            {
                if (!string.IsNullOrWhiteSpace(id)) _unlockedCaseIds.Add(id.Trim());
            }

            _completedCaseIds.Clear();
            string completedRaw = PlayerPrefs.GetString(PrefCompletedCasesKey, "");
            foreach (string id in completedRaw.Split(','))
            {
                if (!string.IsNullOrWhiteSpace(id)) _completedCaseIds.Add(id.Trim());
            }
        }

        private void SaveCampaignProgress()
        {
            PlayerPrefs.SetString(PrefUnlockedCasesKey, string.Join(",", _unlockedCaseIds));
            PlayerPrefs.SetString(PrefCompletedCasesKey, string.Join(",", _completedCaseIds));
            PlayerPrefs.Save();
        }

        public bool IsCaseUnlocked(string caseId)
        {
            if (caseId == "CASE-01") return true;
            return _unlockedCaseIds.Contains(caseId);
        }

        public bool IsCaseCompleted(string caseId) => _completedCaseIds.Contains(caseId);

        public void UnlockAllCasesForPreview()
        {
            _unlockedCaseIds.Add("CASE-01");
            _unlockedCaseIds.Add("CASE-02");
            _unlockedCaseIds.Add("CASE-03");
            SaveCampaignProgress();
        }

        public CaseDataSO GetCampaignCase(string caseId)
        {
            EnsureCampaignCasesBuilt();
            foreach (var c in campaignCases)
            {
                if (c != null && c.caseId == caseId) return c;
            }
            return campaignCases[0];
        }

        public void SetDifficultyMode(DifficultyMode mode)
        {
            difficultyMode = mode;
            OnDifficultyChanged?.Invoke(mode);
        }

        public void EnsurePilotCaseLoaded()
        {
            if (activeCase == null)
            {
                activeCase = ScriptableObject.CreateInstance<CaseDataSO>();
                activeCase.InitializePilotCase01();
            }
            else if (activeCase.evidenceItems == null || activeCase.evidenceItems.Count == 0)
            {
                activeCase.InitializePilotCase01();
            }

            RebuildEvidenceLookup();
        }

        private void RebuildEvidenceLookup()
        {
            _evidenceLookup.Clear();
            if (activeCase == null) return;
            foreach (var item in activeCase.evidenceItems)
            {
                _evidenceLookup[item.evidenceId] = item;
            }
        }

        public void StartCase(string caseId, DifficultyMode mode)
        {
            if (!IsCaseUnlocked(caseId))
            {
                ForensicAudioManager.Instance?.PlayPenalty();
                return;
            }

            difficultyMode = mode;
            OnDifficultyChanged?.Invoke(mode);

            if (activeCase == null)
            {
                activeCase = ScriptableObject.CreateInstance<CaseDataSO>();
            }
            activeCase.InitializeByCaseId(caseId);
            RebuildEvidenceLookup();

            xp = 0;
            combo = 1;
            wrongAccusationPenalties = 0;
            wrongGuessPenalties = 0;
            hintsUsed = 0;
            quizCorrectCount = 0;
            quizAttemptedCount = 0;
            quizBonusXpEarned = 0;
            _completedQuizzes.Clear();
            quizCorrectCount = 0;
            quizAttemptedCount = 0;
            quizBonusXpEarned = 0;
            _completedQuizzes.Clear();
            caseStartTime = Time.realtimeSinceStartup;

            OnXPChanged?.Invoke(xp, combo);
            OnCaseChanged?.Invoke(activeCase);
            ForensicLab.Deduction.InterrogationController.Instance?.ResetInterrogationState();
            SetCrimeSceneLocation("lab4b");
            TransitionToPhase(GamePhase.CrimeSceneExplorationState);
            if (caseId == "CASE-01")
            {
                ForensicLab.CrimeScene.CaseBriefingIntroController.Instance?.PlayIntro();
            }
        }

        public void OpenCaseSelectLobby()
        {
            TransitionToPhase(GamePhase.CaseSelectLobbyState);
        }

        public void TransitionToPhase(GamePhase newPhase)
        {
            currentPhase = newPhase;

            bool isScenePhase = newPhase == GamePhase.CrimeSceneExplorationState || newPhase == GamePhase.CaseSelectLobbyState;
            if (crimeSceneRoot != null)
                crimeSceneRoot.SetActive(isScenePhase);
            if (forensicLabRoot != null)
                forensicLabRoot.SetActive(newPhase == GamePhase.ForensicLabState);
            if (interrogationRoot != null)
                interrogationRoot.SetActive(newPhase == GamePhase.InterrogationState);
            if (deductionBoardRoot != null)
                deductionBoardRoot.SetActive(newPhase == GamePhase.DeductionBoardState || newPhase == GamePhase.CaseResolutionState);

            SetCameraActive(crimeSceneCamera, isScenePhase);
            SetCameraActive(forensicLabCamera, newPhase == GamePhase.ForensicLabState);
            SetCameraActive(interrogationCamera, newPhase == GamePhase.InterrogationState);
            SetCameraActive(deductionBoardCamera, newPhase == GamePhase.DeductionBoardState || newPhase == GamePhase.CaseResolutionState);

            if (ForensicAudioManager.Instance != null)
            {
                if (newPhase != GamePhase.ForensicLabState)
                {
                    ForensicAudioManager.Instance.SetBunsenBurnerLoop(false);
                }
                if (newPhase != GamePhase.CrimeSceneExplorationState)
                {
                    ForensicAudioManager.Instance.SetUVHumLoop(false);
                }
            }

            OnPhaseChanged?.Invoke(newPhase);
        }

        private static void SetCameraActive(Camera cam, bool active)
        {
            if (cam == null) return;
            cam.enabled = active;
            var listener = cam.GetComponent<AudioListener>();
            if (listener != null) listener.enabled = active;
        }

        public void SelectLabStation(LabStationType station)
        {
            activeLabStation = station;
            if (currentPhase != GamePhase.ForensicLabState)
            {
                TransitionToPhase(GamePhase.ForensicLabState);
            }
            OnLabStationChanged?.Invoke(station);
        }

        public EvidenceItemData GetEvidence(string evidenceId)
        {
            _evidenceLookup.TryGetValue(evidenceId, out var item);
            return item;
        }

        public bool CollectEvidence(string evidenceId)
        {
            if (!_evidenceLookup.TryGetValue(evidenceId, out var item)) return false;
            if (item.isCollected) return false;

            item.isCollected = true;
            ForensicAudioManager.Instance?.PlayEvidenceTagged();
            OnEvidenceCollected?.Invoke(item);
            return true;
        }

        public bool CompleteEvidenceAnalysis(string evidenceId, string linkedSuspectId = null)
        {
            if (!_evidenceLookup.TryGetValue(evidenceId, out var item)) return false;

            if (!item.isCollected) item.isCollected = true;
            item.isAnalyzed = true;
            if (!string.IsNullOrEmpty(linkedSuspectId))
            {
                item.linkedSuspectId = linkedSuspectId;
            }

            ForensicAudioManager.Instance?.PlayEvidenceMatched();
            OnEvidenceAnalyzed?.Invoke(item);
            return true;
        }

        public string GetSuspectName(string suspectId)
        {
            if (activeCase == null || string.IsNullOrEmpty(suspectId)) return "Suspect";
            foreach (var s in activeCase.suspects)
            {
                if (s.suspectId == suspectId) return s.fullName;
            }
            return suspectId;
        }

        public int GetCollectedCount()
        {
            if (activeCase == null) return 0;
            int count = 0;
            foreach (var item in activeCase.evidenceItems)
                if (item.isCollected) count++;
            return count;
        }

        public int GetAnalyzedCount()
        {
            if (activeCase == null) return 0;
            int count = 0;
            foreach (var item in activeCase.evidenceItems)
                if (item.isAnalyzed) count++;
            return count;
        }

        public int GetTotalEvidenceCount() => activeCase != null ? activeCase.evidenceItems.Count : 0;

        public void RecordWrongGuessPenalty()
        {
            ForensicAudioManager.Instance?.PlayPenalty();
            if (!IsProMode) return;

            wrongGuessPenalties++;
            combo = 1;
            xp = Mathf.Max(0, xp - 25);
            OnXPChanged?.Invoke(xp, combo);
        }

        public void RecordWrongAccusation()
        {
            wrongAccusationPenalties++;
            if (IsProMode)
            {
                combo = 1;
                xp = Mathf.Max(0, xp - 50);
                OnXPChanged?.Invoke(xp, combo);
            }
            ForensicAudioManager.Instance?.PlayPenalty();
            OnVerdictSubmitted?.Invoke(false, "Insufficient or contradictory scientific proof! Review your lab findings.");
        }

        public void SolveCase(string summary)
        {
            if (activeCase != null)
            {
                _completedCaseIds.Add(activeCase.caseId);
                if (activeCase.caseId == "CASE-01") _unlockedCaseIds.Add("CASE-02");
                else if (activeCase.caseId == "CASE-02") _unlockedCaseIds.Add("CASE-03");
                SaveCampaignProgress();
            }

            ForensicAudioManager.Instance?.PlayCaseSolved();
            TransitionToPhase(GamePhase.CaseResolutionState);
            OnVerdictSubmitted?.Invoke(true, summary);
        }

        public float ComputeAccuracyScore()
        {
            float baseScore = 100f;
            float penalty = wrongAccusationPenalties * 15f + wrongGuessPenalties * 8f + hintsUsed * 5f;
            int total = Mathf.Max(1, GetTotalEvidenceCount());
            float completionRatio = (float)GetAnalyzedCount() / total;
            return Mathf.Clamp((baseScore * (0.4f + 0.6f * completionRatio)) - penalty, 10f, 100f);
        }

        public void SetCrimeSceneLocation(string locationKey)
        {
            activeLocationKey = locationKey;
            if (lab4bLocationRoot != null) lab4bLocationRoot.SetActive(locationKey == "lab4b");
            if (vaultLocationRoot != null) vaultLocationRoot.SetActive(locationKey == "vault");
            if (dockLocationRoot != null) dockLocationRoot.SetActive(locationKey == "dock");
            OnLocationChanged?.Invoke(locationKey);
        }

        public void AddXP(int basePts)
        {
            xp += basePts * combo;
            combo = Mathf.Min(4, combo + 1);
            OnXPChanged?.Invoke(xp, combo);
        }

        public void ResetCombo()
        {
            combo = 1;
            OnXPChanged?.Invoke(xp, combo);
        }

        public string GetRankTitle()
        {
            if (xp >= 900) return "CHIEF CSI";
            if (xp >= 500) return "SENIOR CSI";
            if (xp >= 200) return "LAB SPECIALIST";
            return "ROOKIE TECH";
        }

        public void RestartCase()
        {
            string id = activeCase != null ? activeCase.caseId : "CASE-01";
            StartCase(id, difficultyMode);
        }
    }
}
