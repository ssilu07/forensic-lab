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
    /// The three crime scene rooms of one case, stored under the location keys "lab4b" (main room), "vault" and "dock".
    /// </summary>
    [Serializable]
    public class CaseLocationSet
    {
        public string caseId;
        public GameObject mainRoot;
        public GameObject vaultRoot;
        public GameObject dockRoot;
        public string mainTab;
        public string vaultTab;
        public string dockTab;
        [Tooltip("Where the player should spray Luminol, used in hints: \"near ...\"")]
        public string luminolSpot;

        public GameObject GetRoot(string key) => key == "vault" ? vaultRoot : key == "dock" ? dockRoot : mainRoot;
        public string GetTab(string key) => key == "vault" ? vaultTab : key == "dock" ? dockTab : mainTab;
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

        [Header("3 Crime Scene Locations (Case 01, and any case without its own rooms)")]
        public GameObject lab4bLocationRoot;
        public GameObject vaultLocationRoot;
        public GameObject dockLocationRoot;
        public string activeLocationKey = "lab4b";
        [Tooltip("Rooms of the other cases. Built by ForensicLab > Build Case Locations.")]
        public List<CaseLocationSet> extraCaseLocations = new List<CaseLocationSet>();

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
        public event Action OnCaseResumed;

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
            SaveCase();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60; // phones default to 30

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
            if (campaignCases.Count >= CaseDataSO.AllCaseIds.Length) return;

            campaignCases.Clear();
            foreach (string id in CaseDataSO.AllCaseIds)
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

            // Cases added in an update open for players who had already solved the one before
            foreach (string id in _completedCaseIds)
            {
                string next = CaseDataSO.GetNextCaseId(id);
                if (next != null) _unlockedCaseIds.Add(next);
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
            _unlockedCaseIds.UnionWith(CaseDataSO.AllCaseIds);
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
            // A fresh copy: playing must never write into the case asset
            activeCase = ScriptableObject.CreateInstance<CaseDataSO>();
            activeCase.InitializePilotCase01();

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

        /// <summary>Starts a case from the beginning. A save of this case is lost.</summary>
        public void StartCase(string caseId, DifficultyMode mode) => BeginCase(caseId, mode, null);

        /// <summary>Continues a saved case. Returns false if there is no usable save.</summary>
        public bool ResumeCase(string caseId)
        {
            var save = CaseSave.Load(caseId);
            if (save == null || !IsCaseUnlocked(caseId)) return false;
            BeginCase(caseId, save.mode, save);
            return true;
        }

        private void BeginCase(string caseId, DifficultyMode mode, CaseSave save)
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
            caseStartTime = Time.realtimeSinceStartup;
            _caseRunning = false; // nothing is saved until the case is fully set up
            if (save != null) ApplySave(save);

            OnXPChanged?.Invoke(xp, combo);
            OnCaseChanged?.Invoke(activeCase);
            var interrogation = ForensicLab.Deduction.InterrogationController.Instance;
            var board = ForensicLab.Deduction.DeductionBoardController.Instance;
            interrogation?.ResetInterrogationState();
            board?.ClearAllLinks();
            SetCrimeSceneLocation("lab4b");

            if (save == null)
            {
                CaseSave.Delete(caseId);
                TransitionToPhase(GamePhase.CrimeSceneExplorationState);
                ForensicLab.CrimeScene.CaseBriefingIntroController.Instance?.PlayIntro();
            }
            else
            {
                interrogation?.ReadFrom(save);
                foreach (string entry in save.links)
                {
                    string[] p = entry.Split('|');
                    if (p.Length == 3) board?.RegisterDirectLink(p[0], p[1], p[2] == "1");
                }
                OnCaseResumed?.Invoke();
                TransitionToPhase(GetCollectedCount() < GetTotalEvidenceCount()
                    ? GamePhase.CrimeSceneExplorationState
                    : GamePhase.ForensicLabState);
            }
            _caseRunning = true;
        }

        // ------------------------------------------------------------------ Saving a case in progress

        private bool _caseRunning;
        private float _pausedAt = -1f;

        /// <summary>Stores the case in progress. Called after every step that counts.</summary>
        public void SaveCase()
        {
            if (!_caseRunning || activeCase == null) return;
            var interrogation = ForensicLab.Deduction.InterrogationController.Instance;
            bool started = GetCollectedCount() > 0 || (interrogation != null && interrogation.HasUncoveredAnyMotive());
            if (!started) return;

            var save = new CaseSave
            {
                caseId = activeCase.caseId, mode = difficultyMode, xp = xp, combo = combo,
                wrongAccusations = wrongAccusationPenalties, wrongGuesses = wrongGuessPenalties, hints = hintsUsed,
                quizCorrect = quizCorrectCount, quizAttempted = quizAttemptedCount, quizBonusXp = quizBonusXpEarned,
                elapsedSeconds = (_pausedAt >= 0f ? _pausedAt : Time.realtimeSinceStartup) - caseStartTime,
                quizzes = new List<string>(_completedQuizzes)
            };
            foreach (var item in activeCase.evidenceItems)
            {
                if (item.isCollected) save.collected.Add(item.evidenceId);
                if (item.isAnalyzed) save.analyzed.Add($"{item.evidenceId}|{item.linkedSuspectId}");
            }
            foreach (var s in activeCase.suspects)
                if (s.alibiBroken) save.brokenAlibis.Add(s.suspectId);

            interrogation?.WriteTo(save);
            var board = ForensicLab.Deduction.DeductionBoardController.Instance;
            if (board != null)
                foreach (var link in board.activeLinks)
                    save.links.Add($"{link.evidenceId}|{link.suspectId}|{(link.isScientificallyValid ? 1 : 0)}");
            save.Store();
        }

        private void ApplySave(CaseSave save)
        {
            xp = save.xp;
            combo = Mathf.Max(1, save.combo);
            wrongAccusationPenalties = save.wrongAccusations;
            wrongGuessPenalties = save.wrongGuesses;
            hintsUsed = save.hints;
            quizCorrectCount = save.quizCorrect;
            quizAttemptedCount = save.quizAttempted;
            quizBonusXpEarned = save.quizBonusXp;
            _completedQuizzes.UnionWith(save.quizzes);
            caseStartTime = Time.realtimeSinceStartup - Mathf.Max(0f, save.elapsedSeconds);

            foreach (string id in save.collected)
                if (_evidenceLookup.TryGetValue(id, out var item)) item.isCollected = true;
            foreach (string entry in save.analyzed)
            {
                string[] p = entry.Split('|');
                if (!_evidenceLookup.TryGetValue(p[0], out var item)) continue;
                item.isAnalyzed = true;
                if (p.Length > 1 && p[1].Length > 0) item.linkedSuspectId = p[1];
            }
            foreach (var s in activeCase.suspects)
                s.alibiBroken = save.brokenAlibis.Contains(s.suspectId);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _pausedAt = Time.realtimeSinceStartup;
                SaveCase();
            }
            else if (_pausedAt >= 0f)
            {
                caseStartTime += Time.realtimeSinceStartup - _pausedAt; // time in the background does not count
                _pausedAt = -1f;
            }
        }

        private void OnApplicationQuit() => SaveCase();

        public void OpenCaseSelectLobby()
        {
            SaveCase();
            _caseRunning = false;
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
            if (item.noLabNeeded) item.isAnalyzed = true;
            ForensicAudioManager.Instance?.PlayEvidenceTagged();
            OnEvidenceCollected?.Invoke(item);
            SaveCase();
            return true;
        }

        /// <summary>A lab test only counts for a clue that was tagged at the crime scene.</summary>
        public bool IsReadyForLab(string evidenceId, out string message)
        {
            message = null;
            if (!_evidenceLookup.TryGetValue(evidenceId, out var item) || item.isCollected) return true;
            message = $"Nothing to test yet! Tag \"{item.title}\" at the crime scene first ({item.locationName}).";
            return false;
        }

        public bool CompleteEvidenceAnalysis(string evidenceId, string linkedSuspectId = null)
        {
            if (!_evidenceLookup.TryGetValue(evidenceId, out var item)) return false;

            if (!item.isCollected) return false;
            bool firstTime = !item.isAnalyzed;
            item.isAnalyzed = true;
            if (!string.IsNullOrEmpty(linkedSuspectId))
            {
                item.linkedSuspectId = linkedSuspectId;
            }

            if (firstTime)
            {
                xp += 50;
                OnXPChanged?.Invoke(xp, combo);
            }
            ForensicAudioManager.Instance?.PlayEvidenceMatched();
            OnEvidenceAnalyzed?.Invoke(item);
            SaveCase();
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
            SaveCase();
            ForensicAudioManager.Instance?.PlayPenalty();
            OnVerdictSubmitted?.Invoke(false, "Insufficient or contradictory scientific proof! Review your lab findings.");
        }

        public void SolveCase(string summary)
        {
            if (activeCase != null)
            {
                _completedCaseIds.Add(activeCase.caseId);
                string next = CaseDataSO.GetNextCaseId(activeCase.caseId);
                if (next != null) _unlockedCaseIds.Add(next);
                _caseRunning = false;
                CaseSave.Delete(activeCase.caseId);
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
            GameObject current = ActiveLocationRoot;
            foreach (var room in new[] { lab4bLocationRoot, vaultLocationRoot, dockLocationRoot })
                if (room != null) room.SetActive(room == current);
            foreach (var set in extraCaseLocations)
                foreach (var room in new[] { set.mainRoot, set.vaultRoot, set.dockRoot })
                    if (room != null) room.SetActive(room == current);
            OnLocationChanged?.Invoke(locationKey);
        }

        /// <summary>The room the player is in: the active case's own room, or Case 01's if the case has none.</summary>
        public GameObject ActiveLocationRoot => ActiveLocations.GetRoot(activeLocationKey);

        public CaseLocationSet ActiveLocations
        {
            get
            {
                string id = activeCase != null ? activeCase.caseId : null;
                foreach (var set in extraCaseLocations)
                    if (set.caseId == id && set.mainRoot != null) return set;

                return new CaseLocationSet
                {
                    caseId = "CASE-01",
                    mainRoot = lab4bLocationRoot, vaultRoot = vaultLocationRoot, dockRoot = dockLocationRoot,
                    mainTab = "LAB 4B", vaultTab = "COLD VAULT", dockTab = "LOADING DOCK",
                    luminolSpot = "the Fume Hood"
                };
            }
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
