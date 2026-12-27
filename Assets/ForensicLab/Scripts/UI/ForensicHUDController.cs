using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ForensicLab.Core;
using ForensicLab.CrimeScene;
using ForensicLab.Deduction;
using ForensicLab.LabStations;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ForensicLab.UI
{
    /// <summary>
    /// Sleek Glassmorphic Detective HUD, 3-Location Switcher, Close-Up Inspection Card,
    /// 3D Interrogation UI, 6 Lab Station Controls, Deduction Board UI, and STEM Report Card.
    /// </summary>
    public class ForensicHUDController : MonoBehaviour
    {
        [Header("Scene & Station Controllers")]
        public CrimeSceneToolController toolController;
        public ChromatographyStation chromatographyStation;
        public FlameTestStation flameTestStation;
        public GelElectrophoresisStation gelStation;
        public BloodTypingStation bloodTypingStation;
        public ForensicMathCalculator mathCalculator;
        public FingerprintMatcher fingerprintMatcher;

        private Canvas _canvas;
        private MobileSafeAreaFitter _safeAreaFitter;
        private RectTransform _hudRoot;

        /// <summary>
        /// True when the HUD is currently laid out in Portrait orientation (width &lt; height).
        /// </summary>
        public bool IsPortrait => _safeAreaFitter != null ? _safeAreaFitter.IsPortrait : (Screen.width < Screen.height);

        /// <summary>
        /// The active safe-area and CanvasScaler manager attached to this HUD root.
        /// </summary>
        public MobileSafeAreaFitter SafeAreaFitter => _safeAreaFitter;

        /// <summary>
        /// Fired whenever screen orientation transitions between Portrait (true) and Landscape (false).
        /// </summary>
        public event System.Action<bool> OnOrientationChanged;

        // Top Bar (Adaptive Portrait 2-Row / Landscape 1-Row)
        private RectTransform _topBarRect;
        private VerticalLayoutGroup _topBarVlg;
        private RectTransform _topBarRow1;
        private HorizontalLayoutGroup _topBarRow1Hlg;
        private RectTransform _topBarRow2;
        private HorizontalLayoutGroup _topBarRow2Hlg;
        private Button _lobbyButton;
        private Button _soundButton;
        private LayoutElement _lobbyLayout;
        private LayoutElement _titleLayout;
        private GameObject _evidenceXpBadgeObj;
        private LayoutElement _evidenceXpBadgeLayout;
        private Text _evidenceXpBadgeText;
        private LayoutElement _rankLayout;
        private LayoutElement _evidenceCounterLayout;
        private Button _handbookButton;
        private LayoutElement _handbookLayout;
        private GameObject _statusBannerObj;
        private RectTransform _statusBannerRect;
        private LayoutElement[] _phaseButtonLayouts;
        private Text[] _phaseButtonLabels;
        private string _fullCaseTitleText = "CASE-01: THE MIDNIGHT LAB SABOTAGE";
        private bool _isBriefingIntroActive;

        // Responsive Layout Targets
        private RectTransform _locationBarRect;
        private RectTransform _interrogatePanelRect;
        private RectTransform _corkboardRect;
        private Text _caseTitleText;
        private Text _rankText;
        private Text _evidenceCounterText;
        private Text _statusBannerText;
        private Button[] _phaseButtons;

        // Phase Panels
        private GameObject _lobbyPanel;
        private GameObject _crimeScenePanel;
        private GameObject _labPanel;
        private GameObject _interrogatePanel;
        private GameObject _deductionPanel;
        private GameObject _resolutionPanel;

        // Case Select Lobby UI
        private Transform _lobbyCaseGrid;
        private ScrollRect _lobbyScroll;
        private string _restartArmedCaseId;
        private float LobbyCardWidth => IsPortrait ? 624f : 480f;
        private const float LobbyCardGap = 16f;
        private CardSnapScroll _lobbySnap;
        private HorizontalLayoutGroup _lobbyCaseLayout;
        private RawImage _lobbyBackdrop;
        private Text _lobbySolvedText;
        private RectTransform _lobbySolvedFill;
        private Transform _lobbyDots;
        private RectTransform _lobbyTitleRect, _lobbySubRect, _lobbyProgressRect, _lobbyModeRow, _lobbyModeDescRect, _lobbyFooterRow;
        private RectTransform _xpFill;
        private int _shownXp;
        private string _shownRank;
        private string _accuseArmedId;
        private LabStationType? _shownStation;
        private RawImage _polaroidPhoto;
        private RectTransform[] _resolutionButtons;
        private Button _guidedModeBtn;
        private Button _proModeBtn;
        private Text _lobbyModeDescText;

        // Collapsible Mission Log & Luminol Timer
        private GameObject _missionWidgetRoot;
        private RectTransform _missionPillRowRect;
        private Button _missionToggleBtn;
        private Text _missionToggleLabel;
        private RectTransform _missionCardRect;
        private CanvasGroup _missionCardCanvasGroup;
        private Text _missionLogText;
        private GameObject _hintBtnObj;
        private bool _missionLogExpanded;
        private float _missionExpandT;
        private float _missionExpandedHeight = 220f;
        private GameObject _luminolTimerPill;
        private Text _luminolTimerText;

        // Close-Up Item Inspection Panel
        private GameObject _inspectModal;
        private Text _inspectLocText;
        private Text _inspectTitleText;
        private Text _inspectWrittenText;
        private Text _inspectStatementText;
        private GameObject _inspectTagBtn;

        // Interrogation UI
        private RectTransform _interrogateSuspectContent;
        private readonly Dictionary<string, Button> _interrogateSuspectButtons = new Dictionary<string, Button>();
        private Text _interrogateDialogueText;
        private ScrollRect _interrogateDialogueScrollRect;
        private RectTransform _interrogateDialogueContent;
        private Text _interrogateMotiveText;
        private Button _togglePresentEvidenceBtn;
        private Text _togglePresentEvidenceLabel;
        private Text _askTimeLabel;
        private Text _askLocationLabel;
        private GameObject _confrontSectionGo;
        private LayoutElement _confrontSectionLayout;
        private ScrollRect _confrontScrollRect;
        private RectTransform _confrontContentRect;
        private Transform _confrontButtonRow;
        private bool _presentEvidenceOpen;
        private Coroutine _dialogueTypeRoutine;

        // Case Briefing Intro Overlay
        private GameObject _briefingIntroOverlay;
        private RectTransform _briefingTopBarRect;
        private RectTransform _briefingTopContentRect;
        private RectTransform _briefingBotBarRect;
        private RectTransform _briefingBotContentRect;
        private Text _briefingBadgeText;
        private Button _briefingSkipBtn;
        private Text _briefingSubtitleText;

        // Modals & Toasts
        private GameObject _handbookModal;
        private GameObject _evidenceBagModal;
        private GameObject _polaroidToast;
        private RectTransform _polaroidToastRect;
        private Text _polaroidTitleText;
        private Text _evidenceBagListText;
        private GameObject _gamePromptToast;
        private RectTransform _gamePromptToastRect;
        private Text _gamePromptTitleText;
        private Text _gamePromptBodyText;
        private Coroutine _gamePromptRoutine;

        // Interactive STEM Lab Manual & Exam Coach UI
        private RectTransform _handbookModalRect;
        private GameObject _handbookBackdrop;
        private RectTransform _manualHeaderRect;
        private Text _manualHeaderTitleText;
        private Text _manualHeaderSubtitleText;
        private RectTransform _manualCloseXRect;
        private RectTransform _manualTabsScrollRectTransform;
        private ScrollRect _manualTabsScrollRect;
        private RectTransform _manualTabsContentRect;
        private Button[] _manualTabButtons;
        private Text[] _manualTabLabels;
        private GameObject _manualPortraitTopicsRow;
        private RectTransform _manualPortraitTopicsRowRect;
        private ScrollRect _manualPortraitTopicsScrollRect;
        private Transform _manualPortraitTopicList;
        private RectTransform _manualPortraitTopicContentRect;
        private GameObject _manualBrowseContainer;
        private RectTransform _manualBrowseRect;
        private GameObject _manualLandscapeTopicCol;
        private RectTransform _manualLandscapeTopicColRect;
        private ScrollRect _manualLandscapeTopicScrollRect;
        private Transform _manualLandscapeTopicList;
        private RectTransform _manualLandscapeTopicContentRect;
        private RectTransform _manualDetailCardRect;
        private ScrollRect _manualDetailScrollRect;
        private RectTransform _manualDetailContentRect;
        private Text _manualTopicTitleText;
        private Text _manualCurriculumText;
        private Text _manualFormulaHeaderText;
        private Text _manualFormulaText;
        private Text _manualExplanationText;
        private Text _manualExamTipHeaderText;
        private Text _manualExamTipText;
        private GameObject _manualCoachContainer;
        private RectTransform _manualCoachRect;
        private ScrollRect _manualCoachScrollRect;
        private RectTransform _manualCoachContentRect;
        private RectTransform _manualFooterBtnRect;
        private Text _manualFooterBtnLabel;
        private int _activeManualTab = 0; // 0=Chem, 1=Bio, 2=PhysMath, 3=ExamCoach
        private int _selectedTopicIndex = 0;
        private bool _isManualPortrait = false;
        private Vector2Int _lastManualScreenSize = Vector2Int.zero;
        private Rect _lastManualSafeArea = Rect.zero;

        private Text _coachHeaderText;
        private Text _coachQuestionText;
        private Button[] _coachOptionButtons;
        private Text[] _coachOptionLabels;
        private LayoutElement[] _coachOptionLayouts;
        private Text _coachFeedbackText;
        private LayoutElement _coachNavRowLayout;
        private int _coachIndex = 0;
        private bool _coachAnswered = false;
        private int _coachScore = 0;
        private int _coachAttempted = 0;

        // 6-Station Conceptual STEM Pop-Quiz Modal
        private GameObject _popQuizModal;
        private Text _quizStationText;
        private Text _quizCurriculumText;
        private Text _quizQuestionText;
        private Button[] _quizOptionButtons;
        private Text[] _quizOptionLabels;
        private Text _quizFeedbackText;
        private Button _quizContinueButton;
        private Button _nextCaseButton;
        private StemQuizQuestion _activeQuiz;
        private bool _quizAnswered = false;

        // Lab Station Sub-Panels & Beginner Guidance UI
        private readonly Dictionary<LabStationType, GameObject> _stationPanels = new Dictionary<LabStationType, GameObject>();
        private readonly Dictionary<LabStationType, Button> _stationTabButtons = new Dictionary<LabStationType, Button>();
        private readonly List<Transform> _suspectMatchRows = new List<Transform>();
        private readonly List<System.Action<string>> _suspectMatchCallbacks = new List<System.Action<string>>();
        private Transform _interrogateSuspectRow;
        private GameObject _formulaCoachBanner;
        private Text _formulaCoachText;
        private Text _whatIsHappeningText;
        private Text _labAssistantTitle;
        private GameObject _whyMatterTooltip;
        private Text _whyMatterText;
        private Image[] _stepBadgeImages;
        private Text[] _stepBadgeLabels;
        private Text[] _stepTitleTexts;
        private RectTransform _mathTimelineMarker;
        private Text _mathTimelineLabel;
        private Text _chromInfoText;
        private Text _labFeedbackText;
        private Text _chromReadoutText;
        private Text _mathReadoutText;
        private Slider _rulerSlider;
        private Slider _spatterWidthSlider;
        private Slider _spatterLengthSlider;

        // Adaptive Portrait/Landscape Lab UI State
        private enum LabSheetState { Collapsed, Half, Expanded }
        private RectTransform _stationTabBarRect;
        private RectTransform _labControlSheetRect;
        private RectTransform _labHandleBarRect;
        private GameObject _labHandlePill;
        private Button _labSheetToggleBtn;
        private Text _labSheetToggleLabel;
        private Button _labSheetExpandBtn;
        private Text _labSheetExpandLabel;
        private GameObject _labScrollViewGo;
        private ScrollRect _labScrollRect;
        private RectTransform _labScrollContent;
        private Text _whatIsHappeningHeaderText;
        private LabSheetState _labSheetState = LabSheetState.Half;
        private bool _isPortraitLayout;
        private int _lastScreenWidth;
        private int _lastScreenHeight;
        private Coroutine _sheetAnimCoroutine;

        // Deduction UI
        private RectTransform _deductionColumnsRect;
        private RectTransform _deductionEvSectionRect;
        private RectTransform _deductionSusSectionRect;
        private ScrollRect _evidenceScrollRect;
        private ScrollRect _suspectScrollRect;
        private Transform _evidenceCardList;
        private Transform _suspectCardList;
        private Text _deductionFeedbackText;

        // Resolution UI (Teacher/Student Lab Report)
        private Text _resolutionGradeText;
        private Text _resolutionSummaryText;
        private Text _resolutionScoreText;
        private Text _copyReportBtnLabel;
        private string _lastGeneratedReportText;
        private RectTransform _confettiContainer;
        private Coroutine _confettiCoroutine;

        public const float ToolDockHeight = 104f;
        public const float BottomToolBarClearance = 12f + ToolDockHeight;
        private const float StationTabsHeight = 84f;
        private const float LocationBarHeight = 64f;
        private const float MissionRowHeight = 56f;

        private RectTransform _missionLogRect;
        private RectTransform _crimeSceneSafeArea;
        private RectTransform _toolDockRect;
        private RectTransform _luminolTimerRect;
        private RectTransform _locationContentRect;
        private RectTransform _toolContentRect;
        private Text _bagLabel;
        private readonly Dictionary<string, Button> _locationButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, Text> _locationButtonLabels = new Dictionary<string, Text>();
        private readonly Dictionary<CrimeSceneTool, Button> _toolButtons = new Dictionary<CrimeSceneTool, Button>();
        private readonly Dictionary<CrimeSceneTool, Text> _toolButtonLabels = new Dictionary<CrimeSceneTool, Text>();
        private Rect _lastSafeArea;

        private readonly Color _glassBg = new Color(0.05f, 0.08f, 0.13f, 0.96f);
        private readonly Color _glassBorder = new Color(0.0f, 0.94f, 1.0f, 0.45f);
        private readonly Color _accentCyan = new Color(0.0f, 0.94f, 1.0f, 1f);
        private readonly Color _accentAmber = new Color(1.0f, 0.78f, 0.12f, 1f);
        private readonly Color _accentGreen = new Color(0.18f, 0.92f, 0.52f, 1f);

        private void Start()
        {
            AutoFindControllers();
            BuildGlassmorphicHUD();
            SubscribeEvents();
            RefreshTopBar();
            RefreshMissionLog();
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            _lastSafeArea = Screen.safeArea;
            ApplyResponsiveLabLayout(force: true);
            ApplyResponsiveCrimeSceneLayout(force: true);
            ApplyResponsiveInterrogateLayout();
            OnCrimeSceneLocationChanged(GameStateManager.Instance != null ? GameStateManager.Instance.activeLocationKey : "lab4b");
            OnActiveToolChanged(toolController != null ? toolController.activeTool : CrimeSceneTool.Flashlight);
            OnPhaseChanged(GameStateManager.Instance != null
                ? GameStateManager.Instance.currentPhase
                : GamePhase.CrimeSceneExplorationState);
        }

        private void Update()
        {
            if (_handbookModal != null && _handbookModal.activeInHierarchy)
            {
                if (Screen.width != _lastManualScreenSize.x ||
                    Screen.height != _lastManualScreenSize.y ||
                    Screen.safeArea != _lastManualSafeArea)
                {
                    ApplyManualResponsiveLayout(forceRebuild: true);
                }
            }

            if (Screen.width != _lastScreenWidth ||
                Screen.height != _lastScreenHeight ||
                Screen.safeArea != _lastSafeArea)
            {
                _lastScreenWidth = Screen.width;
                _lastScreenHeight = Screen.height;
                _lastSafeArea = Screen.safeArea;
                ApplyResponsiveLabLayout(force: false);
                ApplyResponsiveCrimeSceneLayout(force: true);
                ApplyResponsiveInterrogateLayout();
            }

            UpdateMissionLogAnimation();
            if (_backPressed)
            {
                _backPressed = false;
                HandleBack();
            }
        }

        private InputAction _backAction;
        private bool _backPressed;

        // Android can send the back press and its release within one frame, which
        // wasPressedThisFrame does not see. An action is called for every press.
        private void OnEnable()
        {
            if (_backAction == null)
            {
                _backAction = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
                _backAction.performed += _ => _backPressed = true;
            }
            _backAction.Enable();
        }

        private void OnDisable() => _backAction?.Disable();

        private float _quitArmedUntil = -1f;

        /// <summary>The Android back button (Escape on a keyboard): closes what is on top, otherwise goes one step back.</summary>
        public void HandleBack()
        {
            var gm = GameStateManager.Instance;
            if (gm == null) return;

            if (_isBriefingIntroActive) { CaseBriefingIntroController.Instance?.SkipIntro(); return; }
            if (_popQuizModal != null && _popQuizModal.activeSelf)
            {
                if (_quizAnswered) CloseModal(_popQuizModal); // an open question has to be answered first
                return;
            }
            if (_handbookModal != null && _handbookModal.activeSelf) { CloseModal(_handbookModal); return; }
            if (_evidenceBagModal != null && _evidenceBagModal.activeSelf) { CloseModal(_evidenceBagModal); return; }
            if (_inspectModal != null && _inspectModal.activeSelf) { ItemInspectionController.Instance?.CloseInspection(); return; }

            switch (gm.currentPhase)
            {
                case GamePhase.CaseSelectLobbyState:
                    if (Time.realtimeSinceStartup < _quitArmedUntil)
                    {
                        _quitArmedUntil = -1f;
                        LeaveApp();
                        return;
                    }
                    _quitArmedUntil = Time.realtimeSinceStartup + 3f;
                    ShowGamePrompt("LEAVE FORENSICLAB?", "Press back again to close the app. Your progress is saved.", _accentAmber, 3f);
                    break;
                case GamePhase.CrimeSceneExplorationState:
                case GamePhase.CaseResolutionState:
                    gm.OpenCaseSelectLobby();
                    break;
                default:
                    gm.TransitionToPhase(GamePhase.CrimeSceneExplorationState);
                    break;
            }
        }

        // Application.Quit can freeze on the last frame on Android, so the app goes to
        // the background there, as Android itself does with the back button.
        private static void LeaveApp()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                activity.Call<bool>("moveTaskToBack", true);
#else
            Application.Quit();
#endif
        }

        private readonly List<Image> _soundIcons = new List<Image>();

        private Button CreateSoundButton(Transform parent, int fontSize)
        {
            var btn = CreateIconButton(parent, "SoundBtn", UIIcon.SoundOn, "", new Color(0.10f, 0.17f, 0.27f, 0.96f), _accentCyan, () =>
            {
                ForensicAudioManager.IsMuted = !ForensicAudioManager.IsMuted;
                RefreshSoundLabels();
            }, fontSize);
            _soundIcons.Add(btn.transform.Find("Icon").GetComponent<Image>());
            RefreshSoundLabels();
            return btn;
        }

        private void RefreshSoundLabels()
        {
            foreach (var icon in _soundIcons)
                if (icon != null) icon.sprite = UITheme.Icon(ForensicAudioManager.IsMuted ? UIIcon.SoundOff : UIIcon.SoundOn);
        }

        private void AutoFindControllers()
        {
            if (toolController == null) toolController = FindAnyObjectByType<CrimeSceneToolController>();
            if (chromatographyStation == null) chromatographyStation = FindAnyObjectByType<ChromatographyStation>();
            if (flameTestStation == null) flameTestStation = FindAnyObjectByType<FlameTestStation>();
            if (gelStation == null) gelStation = FindAnyObjectByType<GelElectrophoresisStation>();
            if (bloodTypingStation == null) bloodTypingStation = FindAnyObjectByType<BloodTypingStation>();
            if (mathCalculator == null) mathCalculator = FindAnyObjectByType<ForensicMathCalculator>();
            if (fingerprintMatcher == null) fingerprintMatcher = FindAnyObjectByType<FingerprintMatcher>();
        }

        private void SubscribeEvents()
        {
            if (GameStateManager.Instance != null)
            {
                GameStateManager.Instance.OnPhaseChanged += OnPhaseChanged;
                GameStateManager.Instance.OnCaseChanged += _ => OnActiveCaseChanged();
                GameStateManager.Instance.OnDifficultyChanged += _ => RefreshDifficultyDependentUI();
                GameStateManager.Instance.OnEvidenceCollected += _ => { RefreshTopBar(); RefreshMissionLog(); };
                GameStateManager.Instance.OnEvidenceAnalyzed += ev =>
                {
                    RefreshTopBar();
                    RefreshMissionLog();
                    RefreshDeductionBoard();
                    if (ev != null) TryShowStationPopQuiz(ev.evidenceId);
                };
                GameStateManager.Instance.OnXPChanged += (_, __) => RefreshTopBar();
                GameStateManager.Instance.OnLocationChanged += OnCrimeSceneLocationChanged;
                GameStateManager.Instance.OnLabStationChanged += OnLabStationChanged;
                GameStateManager.Instance.OnVerdictSubmitted += OnVerdictSubmitted;
            }

            if (toolController != null)
            {
                toolController.OnToolChanged += OnActiveToolChanged;
                toolController.OnStatusMessage += SetStatusBanner;
                toolController.OnEvidenceTaggedWithPhoto += ShowPolaroidToast;
                toolController.OnLuminolTimerUpdated += UpdateLuminolTimerUI;
            }

            if (ItemInspectionController.Instance != null)
            {
                ItemInspectionController.Instance.OnInspectionOpened += ShowInspectionCard;
                ItemInspectionController.Instance.OnInspectionClosed += HideInspectionCard;
            }

            if (InterrogationController.Instance != null)
            {
                InterrogationController.Instance.OnDialogueUpdated += OnInterrogationDialogue;
                InterrogationController.Instance.OnMotiveUncovered += (_, __) =>
                {
                    RefreshInterrogationMotiveLabel();
                    RefreshDeductionBoard();
                };
            }

            if (CaseBriefingIntroController.Instance != null)
            {
                CaseBriefingIntroController.Instance.OnIntroStarted += ShowBriefingIntroOverlay;
                CaseBriefingIntroController.Instance.OnSubtitleChanged += UpdateBriefingSubtitle;
                CaseBriefingIntroController.Instance.OnIntroFinished += HideBriefingIntroOverlay;
                if (CaseBriefingIntroController.Instance.IsPlaying)
                {
                    ShowBriefingIntroOverlay();
                }
            }

            if (chromatographyStation != null)
            {
                chromatographyStation.OnStationFeedback += SetLabFeedback;
                chromatographyStation.OnGuideStateChanged += RefreshLabGuideUI;
                chromatographyStation.OnRulerMeasured += (dPigment, dSolvent, rf) =>
                {
                    if (_rulerSlider != null) _rulerSlider.SetValueWithoutNotify(dPigment);
                    if (_chromReadoutText != null)
                        _chromReadoutText.text = $"2. Caliper D_pigment: {dPigment:F2} cm | D_solvent: {dSolvent:F2} cm | Rf = {rf:F2}";
                };
            }
            if (flameTestStation != null)
            {
                flameTestStation.OnStationFeedback += SetLabFeedback;
                flameTestStation.OnGuideStateChanged += RefreshLabGuideUI;
            }
            if (gelStation != null)
            {
                gelStation.OnStationFeedback += SetLabFeedback;
                gelStation.OnGuideStateChanged += RefreshLabGuideUI;
            }
            if (bloodTypingStation != null)
            {
                bloodTypingStation.OnStationFeedback += SetLabFeedback;
                bloodTypingStation.OnGuideStateChanged += RefreshLabGuideUI;
            }
            if (mathCalculator != null)
            {
                mathCalculator.OnStationFeedback += SetLabFeedback;
                mathCalculator.OnGuideStateChanged += RefreshLabGuideUI;
                mathCalculator.OnMeasurementsChanged += UpdateMathReadout;
            }
            if (fingerprintMatcher != null)
            {
                fingerprintMatcher.OnStationFeedback += SetLabFeedback;
                fingerprintMatcher.OnGuideStateChanged += RefreshLabGuideUI;
            }

            if (DeductionBoardController.Instance != null)
            {
                DeductionBoardController.Instance.OnLinksUpdated += () => { RefreshDeductionBoard(); RefreshMissionLog(); };
                DeductionBoardController.Instance.OnSelectionChanged += _ => RefreshDeductionBoard();
                DeductionBoardController.Instance.OnBoardFeedback += msg =>
                {
                    if (_deductionFeedbackText != null) _deductionFeedbackText.text = msg;
                };
            }
        }

        private void BuildGlassmorphicHUD()
        {
            _canvas = GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

            _safeAreaFitter = GetComponent<MobileSafeAreaFitter>();
            if (_safeAreaFitter == null) _safeAreaFitter = gameObject.AddComponent<MobileSafeAreaFitter>();
            _hudRoot = _safeAreaFitter.EnsureSafeAreaRoot(transform);
            _safeAreaFitter.RefreshLayout(forceNotify: false);
            _safeAreaFitter.OnOrientationChanged -= HandleOrientationChanged;
            _safeAreaFitter.OnOrientationChanged += HandleOrientationChanged;
            _safeAreaFitter.OnLayoutMetricsChanged -= HandleLayoutMetricsChanged;
            _safeAreaFitter.OnLayoutMetricsChanged += HandleLayoutMetricsChanged;

            BuildTopBar();
            BuildCrimeSceneDock();
            BuildLabPanel();
            BuildInterrogatePanel();
            BuildDeductionPanel();
            BuildMissionTracker();
            BuildInspectionModal();
            BuildFormulaHandbookModal();
            BuildPopQuizModal();
            BuildEvidenceBagModal();
            BuildPolaroidToast();
            BuildGamePromptToast();
            BuildResolutionPanel();
            BuildBriefingIntroOverlay();
            BuildCaseSelectLobbyPanel();

            ApplyTopBarLayout(IsPortrait);
            ApplyModalLayouts(IsPortrait);
            ApplyLobbyLayout(IsPortrait);
        }

        /// <summary>Popups use the width of a portrait screen, and stay compact in landscape.</summary>
        private void ApplyModalLayouts(bool isPortrait)
        {
            void Place(GameObject modal, Vector4 portrait, Vector4 landscape)
            {
                if (modal == null) return;
                Vector4 r = isPortrait ? portrait : landscape;
                SetRect(modal.GetComponent<RectTransform>(), new Vector2(r.x, r.y), new Vector2(r.z, r.w), Vector2.zero, Vector2.zero);
            }
            Place(_inspectModal, new Vector4(0.02f, 0.012f, 0.98f, 0.40f), new Vector4(0.50f, 0.10f, 0.97f, 0.80f));
            Place(_popQuizModal, new Vector4(0.02f, 0.12f, 0.98f, 0.88f), new Vector4(0.12f, 0.03f, 0.88f, 0.97f));
            Place(_evidenceBagModal, new Vector4(0.04f, 0.20f, 0.96f, 0.80f), new Vector4(0.24f, 0.03f, 0.76f, 0.97f));
            Place(_resolutionPanel, new Vector4(0.02f, 0.012f, 0.98f, 0.988f), new Vector4(0.05f, 0.03f, 0.95f, 0.97f));

            if (_resolutionButtons == null) return;
            for (int i = 0; i < _resolutionButtons.Length; i++)
            {
                if (isPortrait) // two rows of two
                {
                    float x = i % 2 == 0 ? 0.03f : 0.505f, y = i < 2 ? 0.078f : 0.015f;
                    SetRect(_resolutionButtons[i], new Vector2(x, y), new Vector2(x + 0.465f, y + 0.055f), Vector2.zero, Vector2.zero);
                }
                else
                {
                    float x = 0.03f + i * 0.2375f;
                    SetRect(_resolutionButtons[i], new Vector2(x, 0.03f), new Vector2(x + 0.2275f, 0.12f), Vector2.zero, Vector2.zero);
                }
            }
        }

        private void OnDestroy()
        {
            if (_safeAreaFitter != null)
            {
                _safeAreaFitter.OnOrientationChanged -= HandleOrientationChanged;
                _safeAreaFitter.OnLayoutMetricsChanged -= HandleLayoutMetricsChanged;
            }
        }

        private void HandleOrientationChanged(bool isPortrait)
        {
            ApplyTopBarLayout(isPortrait);
            RefreshTopBar();
            ApplyResponsiveLabLayout(force: true);
            ApplyResponsiveCrimeSceneLayout(force: true);
            ApplyResponsiveBriefingLayout();
            ApplyResponsiveInterrogateLayout();
            ApplyResponsiveDeductionLayout();
            ApplyModalLayouts(isPortrait);
            ApplyLobbyLayout(isPortrait);
            RefreshCaseSelectLobby();
            OnOrientationChanged?.Invoke(isPortrait);
        }

        private void HandleLayoutMetricsChanged(Rect safeArea, bool isPortrait)
        {
            ApplyEllipsizedTitle();
        }

        private static float GetTopBarBottomOffset(bool isPortrait) => isPortrait ? 156f : 84f;
        private static float GetBannerHeight(bool isPortrait) => isPortrait ? 56f : 44f;
        /// <summary>Distance from the top of the safe area to the first free line under the status banner.</summary>
        private static float GetBelowBanner(bool isPortrait) => GetTopBarBottomOffset(isPortrait) + 8f + GetBannerHeight(isPortrait) + 8f;

        private void BuildTopBar()
        {
            var bar = CreateGlassPanel(_hudRoot, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            _topBarRect = bar.GetComponent<RectTransform>();
            _topBarRect.pivot = new Vector2(0.5f, 1f);

            _topBarVlg = bar.AddComponent<VerticalLayoutGroup>();
            _topBarVlg.padding = new RectOffset(10, 10, 8, 8);
            _topBarVlg.spacing = 8f;
            _topBarVlg.childControlWidth = true;
            _topBarVlg.childControlHeight = true;
            _topBarVlg.childForceExpandWidth = true;
            _topBarVlg.childForceExpandHeight = false;
            _topBarVlg.childAlignment = TextAnchor.UpperCenter;

            // Row 1: Primary header row (Portrait: Lobby | Title | Ev&XP Badge | Manual; Landscape: single-row)
            var row1Go = new GameObject("TopBarRow1", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row1Go.transform.SetParent(bar.transform, false);
            _topBarRow1 = row1Go.GetComponent<RectTransform>();
            _topBarRow1Hlg = row1Go.GetComponent<HorizontalLayoutGroup>();
            _topBarRow1Hlg.spacing = 8f;
            _topBarRow1Hlg.childControlWidth = true;
            _topBarRow1Hlg.childControlHeight = true;
            _topBarRow1Hlg.childForceExpandWidth = false;
            _topBarRow1Hlg.childForceExpandHeight = true;
            _topBarRow1Hlg.childAlignment = TextAnchor.MiddleLeft;
            var row1Le = row1Go.GetComponent<LayoutElement>();
            row1Le.minHeight = 52f;
            row1Le.preferredHeight = 56f;

            // Row 2: Portrait phase navigation tabs (hidden in Landscape)
            var row2Go = new GameObject("TopBarRow2", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row2Go.transform.SetParent(bar.transform, false);
            _topBarRow2 = row2Go.GetComponent<RectTransform>();
            _topBarRow2Hlg = row2Go.GetComponent<HorizontalLayoutGroup>();
            _topBarRow2Hlg.spacing = 8f;
            _topBarRow2Hlg.childControlWidth = true;
            _topBarRow2Hlg.childControlHeight = true;
            _topBarRow2Hlg.childForceExpandWidth = true;
            _topBarRow2Hlg.childForceExpandHeight = true;
            _topBarRow2Hlg.childAlignment = TextAnchor.MiddleCenter;
            var row2Le = row2Go.GetComponent<LayoutElement>();
            row2Le.minHeight = 56f;
            row2Le.preferredHeight = 56f;

            // Lobby Button
            _lobbyButton = CreateIconButton(_topBarRow1, "LobbyBtn", UIIcon.Back, "", new Color(0.10f, 0.17f, 0.27f, 0.96f), _accentCyan, () =>
            {
                GameStateManager.Instance?.OpenCaseSelectLobby();
            }, 19);
            _lobbyLayout = _lobbyButton.gameObject.AddComponent<LayoutElement>();
            _lobbyLayout.minHeight = 48f;
            _lobbyLayout.minWidth = _lobbyLayout.preferredWidth = 60f;

            // Case Title (single-line with clean ellipsis truncation)
            _caseTitleText = CreateText(_topBarRow1, "CaseTitle", _fullCaseTitleText, 22, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            ConfigureSingleLineHeaderText(_caseTitleText, 22);
            _titleLayout = _caseTitleText.gameObject.AddComponent<LayoutElement>();
            _titleLayout.flexibleWidth = 1f;
            _titleLayout.minWidth = 120f;
            _titleLayout.minHeight = 48f;

            // Portrait Compact Evidence & XP Badge Pill
            _evidenceXpBadgeObj = CreateGlassPanel(_topBarRow1, "EvidenceXpBadge", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, amberBorder: true);
            _evidenceXpBadgeObj.GetComponent<Image>().color = new Color(0.08f, 0.14f, 0.22f, 0.94f);
            _evidenceXpBadgeLayout = _evidenceXpBadgeObj.AddComponent<LayoutElement>();
            _evidenceXpBadgeLayout.minWidth = _evidenceXpBadgeLayout.preferredWidth = 136f;
            _evidenceXpBadgeLayout.minHeight = 48f;
            CreateIcon(_evidenceXpBadgeObj.transform, UIIcon.Star, _accentAmber, new Vector2(0f, 0.5f), new Vector2(24f, 4f), 24f);
            _evidenceXpBadgeText = CreateText(_evidenceXpBadgeObj.transform, "BadgeLabel", "0 XP", 22, FontStyle.Bold, _accentAmber, TextAnchor.MiddleCenter);
            ConfigureSingleLineHeaderText(_evidenceXpBadgeText, 22);
            SetRect(_evidenceXpBadgeText.rectTransform, Vector2.zero, Vector2.one, new Vector2(38f, 10f), new Vector2(-8f, -2f));
            _xpFill = CreateBar(_evidenceXpBadgeObj.transform, _accentAmber, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 8f), new Vector2(-12f, 13f));

            // Landscape Rank / Mode Readout
            _rankText = CreateText(_topBarRow1, "RankText", "GUIDED | ROOKIE TECH | 0 XP", 17, FontStyle.Bold, _accentAmber, TextAnchor.MiddleCenter);
            ConfigureSingleLineHeaderText(_rankText, 17);
            _rankLayout = _rankText.gameObject.AddComponent<LayoutElement>();
            _rankLayout.minWidth = 200f;
            _rankLayout.preferredWidth = 236f;
            _rankLayout.minHeight = 48f;

            // Landscape Evidence Counter Readout
            _evidenceCounterText = CreateText(_topBarRow1, "Counter", "0/8 Tagged | 0/8 Analyzed", 17, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            ConfigureSingleLineHeaderText(_evidenceCounterText, 17);
            _evidenceCounterLayout = _evidenceCounterText.gameObject.AddComponent<LayoutElement>();
            _evidenceCounterLayout.minWidth = 216f;
            _evidenceCounterLayout.preferredWidth = 244f;
            _evidenceCounterLayout.minHeight = 48f;

            // 4 Phase Navigation Tabs (reparented between Row 2 in Portrait and Row 1 in Landscape)
            _phaseButtons = new Button[4];
            _phaseButtonLayouts = new LayoutElement[4];
            _phaseButtonLabels = new Text[4];
            string[] phaseLabels = { "SCENE", "LAB", "SUSPECTS", "DEDUCE" };
            UIIcon[] phaseIcons = { UIIcon.Scene, UIIcon.Lab, UIIcon.Suspect, UIIcon.Board };
            GamePhase[] phases = { GamePhase.CrimeSceneExplorationState, GamePhase.ForensicLabState, GamePhase.InterrogationState, GamePhase.DeductionBoardState };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var btn = CreateIconButton(_topBarRow2, $"PhaseBtn_{i}", phaseIcons[i], phaseLabels[i], new Color(0.12f, 0.20f, 0.30f, 0.95f), Color.white, () =>
                {
                    GameStateManager.Instance?.TransitionToPhase(phases[idx]);
                }, 20, isTabButton: true);
                var lbl = btn.GetComponentInChildren<Text>();
                ConfigureSingleLineHeaderText(lbl, 20);
                var le = btn.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 48f;
                _phaseButtons[i] = btn;
                _phaseButtonLayouts[i] = le;
                _phaseButtonLabels[i] = lbl;
            }

            // Lab Manual Button
            _handbookButton = CreateIconButton(_topBarRow1, "HandbookBtn", UIIcon.Book, "", new Color(0.10f, 0.17f, 0.27f, 0.96f), _accentCyan, () =>
            {
                if (_handbookModal != null)
                {
                    bool next = !_handbookModal.activeSelf;
                    if (next)
                    {
                        if (_handbookBackdrop != null) _handbookBackdrop.transform.SetAsLastSibling();
                        OpenModal(_handbookModal);
                        ApplyManualResponsiveLayout(forceRebuild: true);
                        SelectManualTab(_activeManualTab);
                    }
                    else
                    {
                        CloseModal(_handbookModal);
                    }
                }
            }, 19);
            _handbookLayout = _handbookButton.gameObject.AddComponent<LayoutElement>();
            _handbookLayout.minHeight = 48f;
            _handbookLayout.minWidth = _handbookLayout.preferredWidth = 60f;

            _soundButton = CreateSoundButton(_topBarRow1, 17);
            var soundLayout = _soundButton.gameObject.AddComponent<LayoutElement>();
            soundLayout.minWidth = 60f;
            soundLayout.preferredWidth = 60f;
            soundLayout.minHeight = 48f;

            // Status Toast Banner (strictly below TopBar in both Portrait & Landscape)
            _statusBannerObj = CreateGlassPanel(_hudRoot, "StatusBanner", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            _statusBannerRect = _statusBannerObj.GetComponent<RectTransform>();
            _statusBannerRect.pivot = new Vector2(0.5f, 1f);
            string initialExploreHint = IsMobileOrTouchDevice()
                ? "Explore the Crime Scene: Swipe to Look, Tap Clues to Inspect 3D!"
                : "Explore the Crime Scene: Right-Drag to Look, WASD to Move, Click Clues to Inspect 3D!";
            _statusBannerText = CreateText(_statusBannerObj.transform, "StatusText", initialExploreHint, 20, FontStyle.Normal, new Color(0.90f, 0.96f, 1f), TextAnchor.MiddleCenter);
            _statusBannerText.resizeTextForBestFit = true;
            _statusBannerText.resizeTextMinSize = 14;
            _statusBannerText.resizeTextMaxSize = 20;
            _statusBannerText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _statusBannerText.verticalOverflow = VerticalWrapMode.Truncate;
            SetRect(_statusBannerText.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f));
        }

        private static void ConfigureSingleLineHeaderText(Text txt, int fontSize)
        {
            if (txt == null) return;
            txt.resizeTextForBestFit = false;
            txt.fontSize = fontSize;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>
        /// Reflows the Top Header Bar and Status Toast Banner cleanly for Portrait (2-row) or Landscape (1-row).
        /// </summary>
        public void ApplyTopBarLayout(bool isPortrait)
        {
            if (_topBarRect == null || _topBarRow1 == null || _topBarRow2 == null) return;

            const float topMargin = 8f;
            const float horizontalMargin = 12f;
            const float bannerGap = 8f;
            float bannerHeight = GetBannerHeight(isPortrait);

            if (isPortrait)
            {
                const float portraitBarHeight = 148f; // 8 top + 60 row1 + 8 gap + 64 row2 + 8 bottom
                _topBarRect.anchorMin = new Vector2(0f, 1f);
                _topBarRect.anchorMax = new Vector2(1f, 1f);
                _topBarRect.pivot = new Vector2(0.5f, 1f);
                _topBarRect.offsetMin = new Vector2(horizontalMargin, -(topMargin + portraitBarHeight));
                _topBarRect.offsetMax = new Vector2(-horizontalMargin, -topMargin);

                var row1Le = _topBarRow1.GetComponent<LayoutElement>();
                if (row1Le != null) { row1Le.minHeight = 60f; row1Le.preferredHeight = 60f; }
                var row2Le = _topBarRow2.GetComponent<LayoutElement>();
                if (row2Le != null) { row2Le.minHeight = 64f; row2Le.preferredHeight = 64f; }

                _topBarRow2.gameObject.SetActive(true);
                if (_evidenceXpBadgeObj != null) _evidenceXpBadgeObj.SetActive(true);
                if (_rankText != null) _rankText.gameObject.SetActive(false);
                if (_evidenceCounterText != null) _evidenceCounterText.gameObject.SetActive(false);

                for (int i = 0; i < 4; i++)
                {
                    if (_phaseButtons[i] == null) continue;
                    _phaseButtons[i].transform.SetParent(_topBarRow2, false);
                    _phaseButtons[i].transform.SetSiblingIndex(i);
                    if (_phaseButtonLayouts[i] != null)
                    {
                        _phaseButtonLayouts[i].minWidth = 0f;
                        _phaseButtonLayouts[i].preferredWidth = -1f;
                        _phaseButtonLayouts[i].flexibleWidth = 1f;
                        _phaseButtonLayouts[i].minHeight = 52f;
                    }
                }

                // Position Status Toast Banner strictly below the 2-row Portrait header
                if (_statusBannerRect != null)
                {
                    float bannerTop = topMargin + portraitBarHeight + bannerGap;
                    _statusBannerRect.anchorMin = new Vector2(0f, 1f);
                    _statusBannerRect.anchorMax = new Vector2(1f, 1f);
                    _statusBannerRect.pivot = new Vector2(0.5f, 1f);
                    _statusBannerRect.offsetMin = new Vector2(horizontalMargin, -(bannerTop + bannerHeight));
                    _statusBannerRect.offsetMax = new Vector2(-horizontalMargin, -bannerTop);
                }
            }
            else
            {
                const float landscapeBarHeight = 76f; // 8 top + 60 row1 + 8 bottom
                _topBarRect.anchorMin = new Vector2(0f, 1f);
                _topBarRect.anchorMax = new Vector2(1f, 1f);
                _topBarRect.pivot = new Vector2(0.5f, 1f);
                _topBarRect.offsetMin = new Vector2(horizontalMargin, -(topMargin + landscapeBarHeight));
                _topBarRect.offsetMax = new Vector2(-horizontalMargin, -topMargin);

                var row1Le = _topBarRow1.GetComponent<LayoutElement>();
                if (row1Le != null) { row1Le.minHeight = 60f; row1Le.preferredHeight = 60f; }

                _topBarRow2.gameObject.SetActive(false);
                if (_evidenceXpBadgeObj != null) _evidenceXpBadgeObj.SetActive(false);
                if (_rankText != null) _rankText.gameObject.SetActive(true);
                if (_evidenceCounterText != null) _evidenceCounterText.gameObject.SetActive(true);

                float[] minWidths = { 122f, 102f, 182f, 162f };
                float[] prefWidths = { 134f, 114f, 194f, 174f };
                for (int i = 0; i < 4; i++)
                {
                    if (_phaseButtons[i] == null) continue;
                    _phaseButtons[i].transform.SetParent(_topBarRow1, false);
                    if (_phaseButtonLayouts[i] != null)
                    {
                        _phaseButtonLayouts[i].minWidth = minWidths[i];
                        _phaseButtonLayouts[i].preferredWidth = prefWidths[i];
                        _phaseButtonLayouts[i].flexibleWidth = 0f;
                        _phaseButtonLayouts[i].minHeight = 48f;
                    }
                }
                if (_handbookButton != null) _handbookButton.transform.SetAsLastSibling();
                if (_soundButton != null) _soundButton.transform.SetAsLastSibling();

                // Position Status Toast Banner strictly below the single-row Landscape header
                if (_statusBannerRect != null)
                {
                    float bannerTop = topMargin + landscapeBarHeight + bannerGap;
                    _statusBannerRect.anchorMin = new Vector2(0.285f, 1f);
                    _statusBannerRect.anchorMax = new Vector2(0.985f, 1f);
                    _statusBannerRect.pivot = new Vector2(0.5f, 1f);
                    _statusBannerRect.offsetMin = new Vector2(0f, -(bannerTop + bannerHeight));
                    _statusBannerRect.offsetMax = new Vector2(0f, -bannerTop);
                }
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_topBarRect);
            ApplyEllipsizedTitle();
            UpdateHeaderAndBannerVisibility();
        }

        /// <summary>Popups that belong to a case must not stay open when the player leaves it.</summary>
        private void HideCasePopups()
        {
            foreach (var popup in new[] { _popQuizModal, _evidenceBagModal, _handbookModal, _gamePromptToast })
                if (popup != null) popup.SetActive(false);
            ItemInspectionController.Instance?.CloseInspection();
        }

        private void ApplyEllipsizedTitle()
        {
            if (_caseTitleText == null) return;
            string source = string.IsNullOrEmpty(_fullCaseTitleText) ? "FORENSICLAB" : _fullCaseTitleText;
            float maxWidth = _caseTitleText.rectTransform.rect.width - 8f;
            if (maxWidth <= 20f)
            {
                maxWidth = IsPortrait ? 430f : 320f;
            }

            var genSettings = _caseTitleText.GetGenerationSettings(new Vector2(maxWidth, 48f));
            genSettings.horizontalOverflow = HorizontalWrapMode.Overflow;
            var generator = _caseTitleText.cachedTextGeneratorForLayout;
            float fullWidth = generator.GetPreferredWidth(source, genSettings) / Mathf.Max(0.01f, _caseTitleText.pixelsPerUnit);

            if (fullWidth <= maxWidth || source.Length <= 4)
            {
                _caseTitleText.text = source;
                return;
            }

            int low = 1;
            int high = source.Length - 1;
            int best = 1;
            while (low <= high)
            {
                int mid = (low + high) / 2;
                string candidate = source.Substring(0, mid).TrimEnd() + "...";
                float w = generator.GetPreferredWidth(candidate, genSettings) / Mathf.Max(0.01f, _caseTitleText.pixelsPerUnit);
                if (w <= maxWidth)
                {
                    best = mid;
                    low = mid + 1;
                }
                else
                {
                    high = mid - 1;
                }
            }

            int colon = source.IndexOf(':'); // "CASE-05" says more than "CASE-05: T..."
            _caseTitleText.text = colon > 0 && best < colon + 8 ? source.Substring(0, colon) : source.Substring(0, best).TrimEnd() + "...";
        }

        private void UpdateHeaderAndBannerVisibility()
        {
            bool fullScreen = GameStateManager.Instance != null &&
                           GameStateManager.Instance.currentPhase is GamePhase.CaseSelectLobbyState or GamePhase.CaseResolutionState;
            bool showChrome = !fullScreen && !_isBriefingIntroActive;
            if (_topBarRect != null) _topBarRect.gameObject.SetActive(showChrome);
            if (_statusBannerObj != null) _statusBannerObj.SetActive(showChrome);
            if (!showChrome || _topBarRect == null) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_topBarRect); // the title has no width while the bar is hidden
            ApplyEllipsizedTitle();
        }

        private void BuildMissionTracker()
        {
            // Default to collapsed compact pill on mobile & desktop so it never blocks the 3D view
            _missionLogExpanded = false;
            _missionExpandT = 0f;

            var widgetGo = new GameObject("MissionLog", typeof(RectTransform));
            widgetGo.transform.SetParent(_hudRoot, false);
            _missionWidgetRoot = widgetGo;
            _missionLogRect = widgetGo.GetComponent<RectTransform>();
            _missionLogRect.anchorMin = new Vector2(0f, 1f);
            _missionLogRect.anchorMax = new Vector2(0f, 1f);
            _missionLogRect.pivot = new Vector2(0f, 1f);
            _missionLogRect.anchoredPosition = new Vector2(14f, -172f);
            _missionLogRect.sizeDelta = new Vector2(340f, MissionRowHeight);

            // Compact top-left pill row: [ MISSION 0/8 ▾ ] [ HINT ]
            var pillRow = new GameObject("MissionPillRow", typeof(RectTransform));
            pillRow.transform.SetParent(widgetGo.transform, false);
            _missionPillRowRect = pillRow.GetComponent<RectTransform>();
            _missionPillRowRect.anchorMin = new Vector2(0f, 1f);
            _missionPillRowRect.anchorMax = new Vector2(1f, 1f);
            _missionPillRowRect.pivot = new Vector2(0f, 1f);
            _missionPillRowRect.anchoredPosition = Vector2.zero;
            _missionPillRowRect.sizeDelta = new Vector2(0f, MissionRowHeight);

            _missionToggleBtn = CreateButton(pillRow.transform, "MissionTogglePill", "MISSION 0/8 ▾", new Color(0.07f, 0.13f, 0.22f, 0.96f), _accentAmber, ToggleMissionLog, 20);
            SetRect(_missionToggleBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0.67f, 1f), Vector2.zero, Vector2.zero);
            _missionToggleLabel = _missionToggleBtn.GetComponentInChildren<Text>();

            var hintBtn = CreateIconButton(pillRow.transform, "HintBtn", UIIcon.Hint, "HINT", new Color(0.42f, 0.30f, 0.06f, 0.96f), _accentAmber, TriggerSmartHint, 19);
            SetRect(hintBtn.GetComponent<RectTransform>(), new Vector2(0.64f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            _hintBtnObj = hintBtn.gameObject;

            // Smoothly expandable Mission Log Card below the pill row (with readable font & vertical scroll)
            var cardObj = CreateGlassPanel(widgetGo.transform, "MissionLogCard", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -54f), new Vector2(0f, 0f), amberBorder: true);
            cardObj.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.14f, 0.96f);
            _missionCardRect = cardObj.GetComponent<RectTransform>();
            _missionCardRect.pivot = new Vector2(0.5f, 1f);
            cardObj.AddComponent<RectMask2D>();
            _missionCardCanvasGroup = cardObj.AddComponent<CanvasGroup>();
            _missionCardCanvasGroup.alpha = 0f;
            _missionCardCanvasGroup.blocksRaycasts = false;
            _missionCardCanvasGroup.interactable = false;

            var hdr = CreateText(cardObj.transform, "MHdr", "CSI MISSION LOG", 20, FontStyle.Bold, _accentAmber, TextAnchor.MiddleLeft);
            hdr.resizeTextForBestFit = true; hdr.resizeTextMinSize = 15; hdr.resizeTextMaxSize = 20;
            SetRect(hdr.rectTransform, new Vector2(0.05f, 0.79f), new Vector2(0.72f, 0.96f), Vector2.zero, Vector2.zero);

            var hideBtn = CreateButton(cardObj.transform, "CollapseMissionBtn", "HIDE ▴", new Color(0.12f, 0.20f, 0.30f, 0.95f), _accentCyan, () => SetMissionLogExpanded(false), 16);
            SetRect(hideBtn.GetComponent<RectTransform>(), new Vector2(0.73f, 0.80f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero);

            var scrollGo = new GameObject("MissionScroll", typeof(RectTransform), typeof(ScrollRect));
            scrollGo.transform.SetParent(cardObj.transform, false);
            SetRect(scrollGo.GetComponent<RectTransform>(), new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.77f), Vector2.zero, Vector2.zero);
            var scrollRect = scrollGo.GetComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 24f;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(scrollGo.transform, false);
            SetRect(viewport.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            scrollRect.viewport = viewport.GetComponent<RectTransform>();

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var contentRt = content.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;
            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(6, 6, 4, 6);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = contentRt;

            _missionLogText = CreateText(content.transform, "MBody", "", 20, FontStyle.Normal, new Color(0.90f, 0.96f, 1f), TextAnchor.UpperLeft);
            _missionLogText.lineSpacing = 1.2f;
            var bodyFitter = _missionLogText.gameObject.AddComponent<ContentSizeFitter>();
            bodyFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            cardObj.SetActive(false);
        }

        private void ToggleMissionLog()
        {
            SetMissionLogExpanded(!_missionLogExpanded);
        }

        private void SetMissionLogExpanded(bool expanded)
        {
            _missionLogExpanded = expanded;
            if (expanded && _missionCardRect != null && !_missionCardRect.gameObject.activeSelf)
            {
                _missionCardRect.gameObject.SetActive(true);
            }
            RefreshMissionLog();
        }

        private void UpdateMissionLogAnimation()
        {
            if (_missionCardRect == null || _missionCardCanvasGroup == null) return;
            float target = _missionLogExpanded ? 1f : 0f;
            if (Mathf.Approximately(_missionExpandT, target))
            {
                if (!_missionLogExpanded && _missionCardRect.gameObject.activeSelf)
                    _missionCardRect.gameObject.SetActive(false);
                return;
            }

            _missionExpandT = Mathf.MoveTowards(_missionExpandT, target, Time.unscaledDeltaTime * 5.2f);
            float eased = 1f - Mathf.Pow(1f - _missionExpandT, 3f);

            float pillH = _missionPillRowRect != null ? _missionPillRowRect.sizeDelta.y : 48f;
            _missionCardRect.anchoredPosition = new Vector2(0f, -(pillH + 6f));
            _missionCardRect.sizeDelta = new Vector2(0f, _missionExpandedHeight * eased);
            _missionCardCanvasGroup.alpha = eased;

            bool interactive = _missionExpandT > 0.25f;
            _missionCardCanvasGroup.blocksRaycasts = interactive;
            _missionCardCanvasGroup.interactable = interactive;

            if (_missionExpandT <= 0.001f && !_missionLogExpanded)
            {
                _missionCardRect.gameObject.SetActive(false);
            }
        }

        private void BuildCrimeSceneDock()
        {
            _crimeScenePanel = new GameObject("CrimeScenePanel", typeof(RectTransform));
            _crimeScenePanel.transform.SetParent(_hudRoot, false);
            SetRect(_crimeScenePanel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var safeGo = new GameObject("CrimeSceneSafeArea", typeof(RectTransform));
            safeGo.transform.SetParent(_crimeScenePanel.transform, false);
            _crimeSceneSafeArea = safeGo.GetComponent<RectTransform>();
            SetRect(_crimeSceneSafeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 1. Room Switcher Bar (the labels follow the active case, see RefreshLocationTabs)
            // Horizontal ScrollRect + auto-sized 1-line pill buttons inside Safe Area
            var locBar = CreateGlassPanel(_crimeSceneSafeArea, "LocationBar", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 66f));
            _locationBarRect = locBar.GetComponent<RectTransform>();
            _locationBarRect.pivot = new Vector2(0f, 1f);
            _locationContentRect = CreateEvenStrip(locBar.transform, "LocationTabs", 6f, 6);

            _locationButtons.Clear();
            _locationButtonLabels.Clear();
            var locs = new (string label, string key)[] { ("LAB 4B", "lab4b"), ("COLD VAULT", "vault"), ("LOADING DOCK", "dock") };
            for (int i = 0; i < locs.Length; i++)
            {
                var entry = locs[i];
                var lb = CreateButton(
                    _locationContentRect,
                    $"Loc_{entry.key}",
                    entry.label,
                    new Color(0.11f, 0.18f, 0.28f, 0.95f),
                    new Color(0.86f, 0.94f, 1f, 0.95f),
                    () =>
                    {
                        GameStateManager.Instance?.SetCrimeSceneLocation(entry.key);
                        SetStatusBanner($"Entered {_locationButtonLabels[entry.key].text}. Tap clues to inspect!");
                    },
                    20,
                    isTabButton: true);
                var labelTxt = lb.GetComponentInChildren<Text>();
                ShareWidth(lb);
                _locationButtons[entry.key] = lb;
                _locationButtonLabels[entry.key] = labelTxt;
            }

            // Luminol 25s Timer Pill (positioned cleanly above Bottom Tool Bar / Joysticks)
            _luminolTimerPill = CreateGlassPanel(_crimeSceneSafeArea, "LuminolTimer", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 126f), new Vector2(460f, 48f));
            _luminolTimerRect = _luminolTimerPill.GetComponent<RectTransform>();
            _luminolTimerRect.pivot = new Vector2(0.5f, 0f);
            _luminolTimerText = CreateText(_luminolTimerPill.transform, "LTimerTxt", "LUMINOL CHEMILUMINESCENCE: 25.0s", 20, FontStyle.Bold, _accentCyan, TextAnchor.MiddleCenter);
            _luminolTimerText.resizeTextForBestFit = true;
            _luminolTimerText.resizeTextMinSize = 15;
            _luminolTimerText.resizeTextMaxSize = 20;
            SetRect(_luminolTimerText.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 4f), new Vector2(-12f, -4f));
            _luminolTimerPill.SetActive(false);

            // 2. Bottom Forensic Tool Bar (Touch-friendly Horizontal ScrollRect above Bottom Safe Area)
            var dock = CreateGlassPanel(_crimeSceneSafeArea, "ToolDock", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 94f));
            _toolDockRect = dock.GetComponent<RectTransform>();
            _toolDockRect.pivot = new Vector2(0.5f, 0f);
            _toolContentRect = CreateEvenStrip(dock.transform, "Tools", 6f, 7);

            _toolButtons.Clear();
            _toolButtonLabels.Clear();
            var tools = new (string label, UIIcon icon, CrimeSceneTool tool)[]
            {
                ("TORCH", UIIcon.Flashlight, CrimeSceneTool.Flashlight),
                ("UV", UIIcon.UV, CrimeSceneTool.UVLight),
                ("LUMINOL", UIIcon.Spray, CrimeSceneTool.LuminolSpray),
                ("CAMERA", UIIcon.Camera, CrimeSceneTool.EvidenceCamera),
                ("LASER", UIIcon.Laser, CrimeSceneTool.LaserTrajectory)
            };
            foreach (var entry in tools)
            {
                var btn = CreateIconButton(_toolContentRect, $"Tool_{entry.tool}", entry.icon, entry.label, new Color(0.10f, 0.16f, 0.25f, 0.96f), Color.white,
                    () => toolController?.SelectTool(entry.tool), 18, iconOnTop: true);
                ShareWidth(btn);
                _toolButtons[entry.tool] = btn;
                _toolButtonLabels[entry.tool] = btn.GetComponentInChildren<Text>();
            }

            var bagBtn = CreateIconButton(_toolContentRect, "EvidenceBagBtn", UIIcon.Bag, "BAG", new Color(0.30f, 0.21f, 0.06f, 0.98f), _accentAmber, ToggleEvidenceBag, 18, iconOnTop: true);
            ShareWidth(bagBtn);
            _bagLabel = bagBtn.GetComponentInChildren<Text>();
        }

        private void RefreshLocationTabs()
        {
            var gm = GameStateManager.Instance;
            if (gm == null) return;
            var rooms = gm.ActiveLocations;
            foreach (var kv in _locationButtonLabels)
                if (kv.Value != null) kv.Value.text = rooms.GetTab(kv.Key);
        }

        private void OnCrimeSceneLocationChanged(string locKey)
        {
            if (string.IsNullOrEmpty(locKey)) locKey = "lab4b";
            foreach (var kv in _locationButtons)
                SetTabActive(kv.Value, string.Equals(kv.Key, locKey, System.StringComparison.OrdinalIgnoreCase));
        }

        private void OnActiveToolChanged(CrimeSceneTool activeTool)
        {
            foreach (var kv in _toolButtons) SetTabActive(kv.Value, kv.Key == activeTool);
        }

        private void ApplyResponsiveCrimeSceneLayout(bool force)
        {
            if (_crimeSceneSafeArea == null) return;

            _crimeSceneSafeArea.anchorMin = Vector2.zero;
            _crimeSceneSafeArea.anchorMax = Vector2.one;
            _crimeSceneSafeArea.offsetMin = Vector2.zero;
            _crimeSceneSafeArea.offsetMax = Vector2.zero;

            bool isPortrait = IsPortrait;
            float belowTopBar = GetTopBarBottomOffset(isPortrait) + 8f;
            float bannerHeight = GetBannerHeight(isPortrait);
            GamePhase currentPhase = GameStateManager.Instance != null
                ? GameStateManager.Instance.currentPhase
                : GamePhase.CrimeSceneExplorationState;

            if (isPortrait)
            {
                // StatusBanner strictly below the 2-row Portrait TopBar
                if (_statusBannerRect != null)
                {
                    _statusBannerRect.anchorMin = new Vector2(0f, 1f);
                    _statusBannerRect.anchorMax = new Vector2(1f, 1f);
                    _statusBannerRect.pivot = new Vector2(0.5f, 1f);
                    _statusBannerRect.offsetMin = new Vector2(12f, -(belowTopBar + bannerHeight));
                    _statusBannerRect.offsetMax = new Vector2(-12f, -belowTopBar);
                }

                float afterBanner = belowTopBar + bannerHeight + 8f;

                // Portrait: Room Switcher spans full width cleanly below StatusBanner
                if (_locationBarRect != null)
                {
                    _locationBarRect.anchorMin = new Vector2(0f, 1f);
                    _locationBarRect.anchorMax = new Vector2(1f, 1f);
                    _locationBarRect.pivot = new Vector2(0.5f, 1f);
                    _locationBarRect.offsetMin = new Vector2(12f, -(afterBanner + LocationBarHeight));
                    _locationBarRect.offsetMax = new Vector2(-12f, -afterBanner);
                }

                // Collapsible MissionLog Pill tucked cleanly below LocationBar / StationTabs / StatusBanner
                if (_missionLogRect != null)
                {
                    float missionTop = currentPhase == GamePhase.CrimeSceneExplorationState
                        ? afterBanner + LocationBarHeight + 8f
                        : (currentPhase == GamePhase.ForensicLabState ? afterBanner + StationTabsHeight + 8f : afterBanner + 4f);
                    _missionLogRect.anchorMin = new Vector2(0f, 1f);
                    _missionLogRect.anchorMax = new Vector2(0f, 1f);
                    _missionLogRect.pivot = new Vector2(0f, 1f);
                    _missionLogRect.anchoredPosition = new Vector2(12f, -missionTop);
                    _missionLogRect.sizeDelta = new Vector2(340f, MissionRowHeight);
                    _missionExpandedHeight = 224f;
                }

                // Bottom Tool Bar: full width with comfortable margins above Bottom Safe Area
                if (_toolDockRect != null)
                {
                    _toolDockRect.anchorMin = new Vector2(0f, 0f);
                    _toolDockRect.anchorMax = new Vector2(1f, 0f);
                    _toolDockRect.pivot = new Vector2(0.5f, 0f);
                    _toolDockRect.offsetMin = new Vector2(12f, 12f);
                    _toolDockRect.offsetMax = new Vector2(-12f, BottomToolBarClearance);
                }

                // Luminol Timer cleanly above joysticks in Portrait
                if (_luminolTimerRect != null)
                {
                    _luminolTimerRect.anchorMin = new Vector2(0.5f, 0f);
                    _luminolTimerRect.anchorMax = new Vector2(0.5f, 0f);
                    _luminolTimerRect.pivot = new Vector2(0.5f, 0f);
                    _luminolTimerRect.anchoredPosition = new Vector2(0f, BottomToolBarClearance + 180f);
                    _luminolTimerRect.sizeDelta = new Vector2(460f, 48f);
                }
            }
            else
            {
                // Landscape: Room Switcher on left below TopBar, StatusBanner to its right
                float locBarWidth = 740f; // fits the three tabs of every case
                if (_locationBarRect != null)
                {
                    _locationBarRect.anchorMin = new Vector2(0f, 1f);
                    _locationBarRect.anchorMax = new Vector2(0f, 1f);
                    _locationBarRect.pivot = new Vector2(0f, 1f);
                    _locationBarRect.anchoredPosition = new Vector2(14f, -belowTopBar);
                    _locationBarRect.sizeDelta = new Vector2(locBarWidth, 64f);
                }

                if (_statusBannerRect != null)
                {
                    if (currentPhase == GamePhase.CrimeSceneExplorationState)
                    {
                        _statusBannerRect.anchorMin = new Vector2(0f, 1f);
                        _statusBannerRect.anchorMax = new Vector2(1f, 1f);
                        _statusBannerRect.pivot = new Vector2(0.5f, 1f);
                        _statusBannerRect.offsetMin = new Vector2(14f + locBarWidth + 14f, -(belowTopBar + 52f));
                        _statusBannerRect.offsetMax = new Vector2(-14f, -belowTopBar);
                    }
                    else
                    {
                        _statusBannerRect.anchorMin = new Vector2(0.285f, 1f);
                        _statusBannerRect.anchorMax = new Vector2(0.985f, 1f);
                        _statusBannerRect.pivot = new Vector2(0.5f, 1f);
                        _statusBannerRect.offsetMin = new Vector2(0f, -(belowTopBar + bannerHeight));
                        _statusBannerRect.offsetMax = new Vector2(0f, -belowTopBar);
                    }
                }

                if (_missionLogRect != null)
                {
                    float missionTop = currentPhase == GamePhase.CrimeSceneExplorationState
                        ? belowTopBar + 64f + 10f
                        : belowTopBar + 4f;
                    _missionLogRect.anchorMin = new Vector2(0f, 1f);
                    _missionLogRect.anchorMax = new Vector2(0f, 1f);
                    _missionLogRect.pivot = new Vector2(0f, 1f);
                    _missionLogRect.anchoredPosition = new Vector2(14f, -missionTop);
                    _missionLogRect.sizeDelta = new Vector2(340f, MissionRowHeight);
                    _missionExpandedHeight = 220f;
                }

                // Bottom Tool Bar: cleanly spaced horizontal dock above Bottom Safe Area
                if (_toolDockRect != null)
                {
                    _toolDockRect.anchorMin = new Vector2(0.5f, 0f);
                    _toolDockRect.anchorMax = new Vector2(0.5f, 0f);
                    _toolDockRect.pivot = new Vector2(0.5f, 0f);
                    _toolDockRect.offsetMin = new Vector2(-450f, 12f);
                    _toolDockRect.offsetMax = new Vector2(450f, BottomToolBarClearance);
                }

                if (_luminolTimerRect != null)
                {
                    _luminolTimerRect.anchorMin = new Vector2(0.5f, 0f);
                    _luminolTimerRect.anchorMax = new Vector2(0.5f, 0f);
                    _luminolTimerRect.pivot = new Vector2(0.5f, 0f);
                    _luminolTimerRect.anchoredPosition = new Vector2(0f, BottomToolBarClearance + 14f);
                    _luminolTimerRect.sizeDelta = new Vector2(460f, 48f);
                }
            }

            if (_locationContentRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_locationContentRect);
            if (_toolContentRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_toolContentRect);
        }

        private void BuildInspectionModal()
        {
            _inspectModal = CreateGlassPanel(_hudRoot, "InspectCard", new Vector2(0.50f, 0.18f), new Vector2(0.96f, 0.80f), Vector2.zero, Vector2.zero, amberBorder: true);
            AttachPopupAnimator(_inspectModal, withBackdrop: true).backdropAlpha = 0.25f; // the 3D item must stay visible

            _inspectModal.GetComponent<Image>().color = new Color(0.04f, 0.07f, 0.12f, 1f);
            var info = new GameObject("Info", typeof(RectTransform), typeof(VerticalLayoutGroup));
            info.transform.SetParent(_inspectModal.transform, false);
            SetRect(info.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(28f, 112f), new Vector2(-28f, -26f));
            var infoLayout = info.GetComponent<VerticalLayoutGroup>();
            infoLayout.spacing = 14f;
            infoLayout.childControlWidth = infoLayout.childControlHeight = true;
            infoLayout.childForceExpandHeight = false;

            _inspectLocText = CreateText(info.transform, "Loc", "LOCATION", 20, FontStyle.Bold, _accentCyan, TextAnchor.MiddleLeft);

            _inspectTitleText = CreateText(info.transform, "Title", "Evidence Item", 30, FontStyle.Bold, _accentAmber, TextAnchor.MiddleLeft);

            _inspectWrittenText = CreateText(info.transform, "Written", "", 21, FontStyle.Italic, new Color(1f, 0.96f, 0.82f), TextAnchor.UpperLeft);

            _inspectStatementText = CreateText(info.transform, "Statement", "", 20, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);

            var tagBtn = CreateIconButton(_inspectModal.transform, "TagBtn", UIIcon.Bag, "TAG & BAG", new Color(0.10f, 0.56f, 0.36f), Color.white, () =>
            {
                var src = ItemInspectionController.Instance?.GetSourceInteractable();
                if (src != null) toolController?.TryTagEvidence(src);
                ItemInspectionController.Instance?.CloseInspection();
            }, 21);
            SetRect(tagBtn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0.34f, 0f), new Vector2(24f, 22f), new Vector2(-6f, 94f));
            _inspectTagBtn = tagBtn.gameObject;

            var labBtn = CreateIconButton(_inspectModal.transform, "OpenLabBtn", UIIcon.Lab, "TO LAB", new Color(0.45f, 0.32f, 0.08f), _accentAmber, () =>
            {
                var ev = ItemInspectionController.Instance?.CurrentEvidence;
                ItemInspectionController.Instance?.CloseInspection();
                if (ev != null) GameStateManager.Instance?.SelectLabStation(ev.targetStation);
            }, 21);
            SetRect(labBtn.GetComponent<RectTransform>(), new Vector2(0.34f, 0f), new Vector2(0.67f, 0f), new Vector2(6f, 22f), new Vector2(-6f, 94f));

            var closeBtn = CreateButton(_inspectModal.transform, "PutDownBtn", "PUT DOWN", new Color(0.22f, 0.26f, 0.34f), Color.white, () => ItemInspectionController.Instance?.CloseInspection(), 21);
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.67f, 0f), new Vector2(1f, 0f), new Vector2(6f, 22f), new Vector2(-24f, 94f));

            _inspectModal.SetActive(false);
        }

        private ScrollRect CreateVerticalScrollContainer(
            Transform parent,
            string name,
            float spacing,
            int padLeft,
            int padRight,
            int padTop,
            int padBottom,
            out RectTransform contentRect)
        {
            var scrollGo = new GameObject(name, typeof(RectTransform), typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);
            SetRect(scrollGo.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var viewportRt = viewportGo.GetComponent<RectTransform>();
            SetRect(viewportRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var vpImg = viewportGo.GetComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0f);
            vpImg.raycastTarget = true;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);
            contentRect = contentGo.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(padLeft, padRight, padTop, padBottom);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = viewportRt;
            sr.content = contentRect;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.elasticity = 0.08f;
            sr.inertia = true;
            sr.decelerationRate = 0.135f;
            sr.scrollSensitivity = 32f;
            return sr;
        }

        private void BuildInterrogatePanel()
        {
            _interrogatePanel = CreateGlassPanel(_hudRoot, "InterrogateOverlay", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.48f), Vector2.zero, Vector2.zero);
            _interrogatePanel.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.14f, 0.92f);
            _interrogatePanelRect = _interrogatePanel.GetComponent<RectTransform>();

            var rootVlg = _interrogatePanel.AddComponent<VerticalLayoutGroup>();
            rootVlg.padding = new RectOffset(14, 14, 12, 12);
            rootVlg.spacing = 10f;
            rootVlg.childAlignment = TextAnchor.UpperCenter;
            rootVlg.childControlWidth = true;
            rootVlg.childControlHeight = true;
            rootVlg.childForceExpandWidth = true;
            rootVlg.childForceExpandHeight = false;

            // 1. Suspect Selector Strip (Horizontal ScrollRect)
            var susBar = CreateGlassPanel(_interrogatePanel.transform, "SuspectTabBar", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            susBar.GetComponent<Image>().color = new Color(0.06f, 0.11f, 0.19f, 0.90f);
            AddLayoutElement(susBar, minHeight: 72f, preferredHeight: 72f);
            _interrogateSuspectContent = CreateEvenStrip(susBar.transform, "SuspectTabs", 6f, 6);
            RefreshInterrogateSuspectButtons();

            // 2. Uncovered Motive Summary Strip (auto-wraps cleanly)
            var motiveBox = CreateGlassPanel(_interrogatePanel.transform, "MotiveBanner", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, amberBorder: true);
            motiveBox.GetComponent<Image>().color = new Color(0.07f, 0.13f, 0.20f, 0.92f);
            var motiveVlg = motiveBox.AddComponent<VerticalLayoutGroup>();
            motiveVlg.padding = new RectOffset(12, 12, 6, 6);
            motiveVlg.childControlWidth = true;
            motiveVlg.childControlHeight = true;
            motiveVlg.childForceExpandWidth = true;
            motiveVlg.childForceExpandHeight = false;
            AddLayoutElement(motiveBox, minHeight: 46f);

            _interrogateMotiveText = CreateText(motiveBox.transform, "MotiveSummary", "No extra motives uncovered yet — ask branching questions!", 20, FontStyle.Normal, _accentAmber, TextAnchor.MiddleLeft);
            _interrogateMotiveText.resizeTextForBestFit = false;
            _interrogateMotiveText.lineSpacing = 1.15f;
            AddLayoutElement(_interrogateMotiveText.gameObject, minHeight: 30f);

            // 3. Suspect Dialogue Box (Vertical ScrollRect so long replies never clip)
            var dialogueBox = CreateGlassPanel(_interrogatePanel.transform, "DialogueBox", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dialogueBox.GetComponent<Image>().color = new Color(0.03f, 0.06f, 0.12f, 0.90f);
            var dialogueLe = dialogueBox.AddComponent<LayoutElement>();
            dialogueLe.minHeight = 96f;
            dialogueLe.flexibleHeight = 1.0f;

            _interrogateDialogueScrollRect = CreateVerticalScrollContainer(dialogueBox.transform, "DialogueScroll", spacing: 6f, padLeft: 14, padRight: 14, padTop: 10, padBottom: 10, out _interrogateDialogueContent);
            _interrogateDialogueText = CreateText(_interrogateDialogueContent, "Dialogue", "Select a suspect, ask branching questions, or present analyzed lab evidence to break their alibi!", 22, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            _interrogateDialogueText.resizeTextForBestFit = false;
            _interrogateDialogueText.lineSpacing = 1.18f;
            var dlgFitter = _interrogateDialogueText.gameObject.AddComponent<ContentSizeFitter>();
            dlgFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 4. Dialogue Choices Strip (Horizontal ScrollRect with large touch-friendly buttons)
            var choicesBar = CreateGlassPanel(_interrogatePanel.transform, "DialogueChoicesBar", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            choicesBar.GetComponent<Image>().color = new Color(0.06f, 0.11f, 0.18f, 0.88f);
            AddLayoutElement(choicesBar, minHeight: 148f, preferredHeight: 148f).flexibleHeight = 0f;
            var choicesVlg = choicesBar.AddComponent<VerticalLayoutGroup>();
            choicesVlg.padding = new RectOffset(8, 8, 8, 8);
            choicesVlg.spacing = 8f;
            choicesVlg.childControlWidth = choicesVlg.childControlHeight = true;
            choicesVlg.childForceExpandHeight = false;
            var askRow = CreateRow(choicesBar.transform, "AskRow", 62f, 8f).transform;

            _askTimeLabel = CreateButton(askRow, "Ask_IncidentTime", "ASK ABOUT 8:00 PM", new Color(0.14f, 0.28f, 0.44f), _accentCyan, () =>
            {
                _presentEvidenceOpen = false;
                InterrogationController.Instance?.AskAboutIncidentTime();
                RefreshInterrogationMotiveLabel();
                RefreshInterrogationButtons();
            }, 20).GetComponentInChildren<Text>();

            _askLocationLabel = CreateButton(askRow, "Ask_KeyLocation", "ASK ABOUT FUME HOOD", new Color(0.14f, 0.28f, 0.44f), _accentCyan, () =>
            {
                _presentEvidenceOpen = false;
                InterrogationController.Instance?.AskAboutKeyLocation();
                RefreshInterrogationMotiveLabel();
                RefreshInterrogationButtons();
            }, 20).GetComponentInChildren<Text>();

            _togglePresentEvidenceBtn = CreateButton(choicesBar.transform, "Toggle_PresentEvidence", "PRESENT EVIDENCE ▸", new Color(0.46f, 0.26f, 0.06f), _accentAmber, () =>
            {
                _presentEvidenceOpen = !_presentEvidenceOpen;
                RefreshInterrogationButtons();
                if (_presentEvidenceOpen && GameStateManager.Instance?.activeCase != null)
                {
                    bool anyAnalyzed = false;
                    foreach (var ev in GameStateManager.Instance.activeCase.evidenceItems)
                    {
                        if (ev.isAnalyzed) { anyAnalyzed = true; break; }
                    }
                    if (!anyAnalyzed && _interrogateDialogueText != null)
                    {
                        _interrogateDialogueText.text = "No analyzed lab evidence yet! Analyze clues in the 6 Lab Stations first, then present them here.";
                        LayoutRebuilder.ForceRebuildLayoutImmediate(_interrogateDialogueContent);
                    }
                }
            }, 20);
            _togglePresentEvidenceLabel = _togglePresentEvidenceBtn.GetComponentInChildren<Text>();
            AddLayoutElement(_togglePresentEvidenceBtn.gameObject, minHeight: 62f, preferredHeight: 62f);

            // 5. Suspect Evidence Cards Drawer (Vertical ScrollRect when "PRESENT EVIDENCE" is open)
            _confrontSectionGo = CreateGlassPanel(_interrogatePanel.transform, "ConfrontEvidenceDrawer", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, amberBorder: true);
            _confrontSectionGo.GetComponent<Image>().color = new Color(0.05f, 0.10f, 0.16f, 0.96f);
            _confrontSectionLayout = _confrontSectionGo.AddComponent<LayoutElement>();
            _confrontSectionLayout.minHeight = 148f;
            _confrontSectionLayout.preferredHeight = 185f;
            _confrontSectionLayout.flexibleHeight = 0.65f;

            _confrontScrollRect = CreateVerticalScrollContainer(_confrontSectionGo.transform, "ConfrontEvidenceScroll", spacing: 10f, padLeft: 10, padRight: 10, padTop: 8, padBottom: 10, out _confrontContentRect);
            _confrontButtonRow = _confrontContentRect;
            _confrontSectionGo.SetActive(false);
        }

        private void ApplyResponsiveInterrogateLayout()
        {
            if (_interrogatePanelRect == null) return;

            var canvasRt = transform as RectTransform;
            float sw = Mathf.Max(1f, Screen.width);
            float sh = Mathf.Max(1f, Screen.height);
            Rect sa = Screen.safeArea;

            Vector2 safeMin = new Vector2(sa.xMin / sw, sa.yMin / sh);
            Vector2 safeMax = new Vector2(sa.xMax / sw, sa.yMax / sh);
            bool isPortrait = sh > sw;

            float canvasH = canvasRt != null && canvasRt.rect.height > 1f ? canvasRt.rect.height : (isPortrait ? 1920f : 1080f);

            // The panel lies in the safe area already, so it needs no insets of its own
            const float leftSafeInset = 0f, rightSafeInset = 0f, bottomSafeInset = 0f;
            canvasH *= safeMax.y - safeMin.y;
            float topClearance = GetBelowBanner(isPortrait);

            if (isPortrait)
            {
                // Portrait: Bottom ~48% of Safe Area, leaving upper half clear for large 3D suspect
                float safeHeight = canvasH - topClearance - bottomSafeInset;
                float panelHeight = Mathf.Clamp(safeHeight * 0.55f, 560f, canvasH * 0.56f);
                _interrogatePanelRect.anchorMin = new Vector2(0f, 0f);
                _interrogatePanelRect.anchorMax = new Vector2(1f, 0f);
                _interrogatePanelRect.pivot = new Vector2(0.5f, 0f);
                _interrogatePanelRect.offsetMin = new Vector2(leftSafeInset + 12f, bottomSafeInset + 12f);
                _interrogatePanelRect.offsetMax = new Vector2(-(rightSafeInset + 12f), bottomSafeInset + 12f + panelHeight);

                if (_confrontSectionLayout != null)
                {
                    _confrontSectionLayout.minHeight = 148f;
                    _confrontSectionLayout.preferredHeight = 190f;
                }
            }
            else
            {
                // Landscape: Right-docked 52% width, leaving left ~46% clear for large 3D suspect
                _interrogatePanelRect.anchorMin = new Vector2(0.46f, 0f);
                _interrogatePanelRect.anchorMax = new Vector2(1f, 1f);
                _interrogatePanelRect.pivot = new Vector2(1f, 0.5f);
                _interrogatePanelRect.offsetMin = new Vector2(8f, bottomSafeInset + 14f);
                _interrogatePanelRect.offsetMax = new Vector2(-(rightSafeInset + 16f), -topClearance);

                if (_confrontSectionLayout != null)
                {
                    _confrontSectionLayout.minHeight = 150f;
                    _confrontSectionLayout.preferredHeight = 180f;
                }
            }

            if (_interrogateSuspectContent != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_interrogateSuspectContent);
            if (_interrogateDialogueContent != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_interrogateDialogueContent);
            if (_confrontContentRect != null && _presentEvidenceOpen) LayoutRebuilder.ForceRebuildLayoutImmediate(_confrontContentRect);
        }

        private void RefreshInterrogationMotiveLabel()
        {
            if (_interrogateMotiveText == null || InterrogationController.Instance == null) return;
            _interrogateMotiveText.text = InterrogationController.Instance.GetUncoveredMotivesSummary(InterrogationController.Instance.activeSuspectId);
        }

        private void RefreshInterrogateSuspectButtons()
        {
            if (_interrogateSuspectContent == null || GameStateManager.Instance?.activeCase == null) return;
            foreach (Transform c in _interrogateSuspectContent) Destroy(c.gameObject);
            _interrogateSuspectButtons.Clear();

            string caseId = GameStateManager.Instance.activeCase.caseId;
            if (_askTimeLabel != null) _askTimeLabel.text = InterrogationController.GetTopicLabel(caseId, InterrogationTopic.IncidentTime);
            if (_askLocationLabel != null) _askLocationLabel.text = InterrogationController.GetTopicLabel(caseId, InterrogationTopic.KeyLocation);

            var suspects = GameStateManager.Instance.activeCase.suspects;
            string activeId = InterrogationController.Instance != null ? InterrogationController.Instance.activeSuspectId : string.Empty;
            for (int i = 0; i < suspects.Count; i++)
            {
                var s = suspects[i];
                bool isSelected = s.suspectId == activeId;
                var btn = CreateButton(_interrogateSuspectContent, $"Int_{s.suspectId}", s.fullName, Color.white, Color.white, () =>
                {
                    _presentEvidenceOpen = false;
                    InterrogationController.Instance?.SelectSuspect(s.suspectId);
                    RefreshInterrogateSuspectButtons();
                    RefreshInterrogationMotiveLabel();
                    RefreshInterrogationButtons();
                }, 20, isTabButton: true);
                ShareWidth(btn);
                SetTabActive(btn, isSelected);
                _interrogateSuspectButtons[s.suspectId] = btn;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(_interrogateSuspectContent);
        }

        private void RefreshInterrogationButtons()
        {
            if (_togglePresentEvidenceLabel != null)
            {
                _togglePresentEvidenceLabel.text = _presentEvidenceOpen ? "HIDE EVIDENCE ▾" : "PRESENT EVIDENCE ▸";
            }
            if (_togglePresentEvidenceBtn != null)
            {
                var img = _togglePresentEvidenceBtn.GetComponent<Image>();
                if (img != null)
                    img.color = _presentEvidenceOpen ? new Color(0.62f, 0.36f, 0.08f, 1f) : new Color(0.46f, 0.26f, 0.06f, 0.98f);
            }

            if (_confrontSectionGo != null)
                _confrontSectionGo.SetActive(_presentEvidenceOpen);

            if (_confrontButtonRow == null || GameStateManager.Instance?.activeCase == null) return;
            foreach (Transform c in _confrontButtonRow) Destroy(c.gameObject);

            if (!_presentEvidenceOpen) return;

            int count = 0;
            foreach (var ev in GameStateManager.Instance.activeCase.evidenceItems)
            {
                if (!ev.isAnalyzed) continue;
                count++;
                string label = string.IsNullOrEmpty(ev.labResultSummary)
                    ? $"PRESENT: {ev.title}"
                    : $"PRESENT: {ev.title} — {ev.labResultSummary}";
                var btn = CreateButton(_confrontButtonRow, $"Pres_{ev.evidenceId}", label, new Color(0.36f, 0.23f, 0.06f, 0.96f), Color.white, () =>
                {
                    InterrogationController.Instance?.PresentEvidence(ev.evidenceId);
                }, 20);
                var txt = btn.GetComponentInChildren<Text>();
                if (txt != null)
                {
                    txt.alignment = TextAnchor.MiddleLeft;
                    txt.resizeTextForBestFit = true;
                    txt.resizeTextMinSize = 16;
                    txt.resizeTextMaxSize = 20;
                    SetRect(txt.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 8f), new Vector2(-16f, -8f));
                }
                AddLayoutElement(btn.gameObject, minHeight: 64f, preferredHeight: 68f);
            }

            if (count == 0)
            {
                var emptyLbl = CreateText(_confrontButtonRow, "NoEvidenceNote", "No analyzed lab evidence yet! Analyze clues in the Lab Stations first, then present them here.", 19, FontStyle.Italic, _accentAmber, TextAnchor.MiddleCenter);
                emptyLbl.resizeTextForBestFit = false;
                AddLayoutElement(emptyLbl.gameObject, minHeight: 68f, preferredHeight: 72f);
            }

            if (_confrontContentRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_confrontContentRect);
            if (_confrontScrollRect != null) _confrontScrollRect.verticalNormalizedPosition = 1f;
        }

        private void OnInterrogationDialogue(string suspectName, string line, bool broken)
        {
            if (_interrogateDialogueText != null)
            {
                string full = $"{suspectName}: {line}";
                if (_dialogueTypeRoutine != null) StopCoroutine(_dialogueTypeRoutine);
                if (gameObject.activeInHierarchy)
                    _dialogueTypeRoutine = StartCoroutine(TypeDialogueRoutine(full, broken));
                else
                    _interrogateDialogueText.text = full;
            }
            RefreshInterrogationMotiveLabel();
            RefreshMissionLog();
        }

        private IEnumerator TypeDialogueRoutine(string fullText, bool broken)
        {
            _interrogateDialogueText.color = broken ? new Color(1f, 0.45f, 0.42f) : Color.white;
            _interrogateDialogueText.text = string.Empty;
            int len = fullText.Length;
            float elapsed = 0f;
            float charsPerSec = 68f;
            int shown = 0;

            while (shown < len)
            {
                elapsed += Time.deltaTime;
                int next = Mathf.Min(len, Mathf.FloorToInt(elapsed * charsPerSec));
                if (next > shown)
                {
                    shown = next;
                    _interrogateDialogueText.text = fullText.Substring(0, shown);
                    if (_interrogateDialogueContent != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_interrogateDialogueContent);
                    if (_interrogateDialogueScrollRect != null) _interrogateDialogueScrollRect.verticalNormalizedPosition = 0f;
                }
                yield return null;
            }
            _interrogateDialogueText.text = fullText;
            if (_interrogateDialogueContent != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_interrogateDialogueContent);
            _dialogueTypeRoutine = null;
        }

        private static bool IsMobileOrTouchDevice()
        {
            return Application.isMobilePlatform || Input.touchSupported || Screen.height > Screen.width;
        }

        private static string GetWhatIsHappeningHeaderText()
        {
            return IsMobileOrTouchDevice()
                ? "WHAT IS HAPPENING?  (Tap/Drag 3D Tools • Swipe to Orbit • Pinch to Zoom)"
                : "WHAT IS HAPPENING?  (Drag 3D tools  |  Right-Drag to Orbit  |  Scroll to Zoom)";
        }

        private void BuildLabPanel()
        {
            _labPanel = new GameObject("ForensicLabPanel", typeof(RectTransform));
            LabWorldLabel3D.CollectHudRects = CollectLabHudRects;
            _labPanel.transform.SetParent(_hudRoot, false);
            SetRect(_labPanel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 1. Horizontal Scrollable Station Selector Bar (auto-sized non-wrapping pill buttons)
            var tabBar = CreateGlassPanel(_labPanel.transform, "StationTabs", new Vector2(0.280f, 1f), new Vector2(0.985f, 1f), Vector2.zero, Vector2.zero);
            _stationTabBarRect = tabBar.GetComponent<RectTransform>();
            SetRect(_stationTabBarRect, new Vector2(0.280f, 1f), new Vector2(0.985f, 1f), new Vector2(0f, -220f), new Vector2(0f, -152f));

            var tabStrip = CreateEvenStrip(tabBar.transform, "StationTabStrip", 5f, 6);
            var stations = new (string label, UIIcon icon, LabStationType type)[]
            {
                ("INK", UIIcon.Strip, LabStationType.Chromatography),
                ("FLAME", UIIcon.Flame, LabStationType.FlameTest),
                ("DNA", UIIcon.Dna, LabStationType.GelElectrophoresis),
                ("BLOOD", UIIcon.Drop, LabStationType.BloodTyping),
                ("TIME", UIIcon.Clock, LabStationType.ForensicMath),
                ("PRINTS", UIIcon.Fingerprint, LabStationType.FingerprintMatcher)
            };
            _stationTabButtons.Clear();
            foreach (var st in stations)
            {
                var btn = CreateIconButton(tabStrip, $"Tab_{st.type}", st.icon, st.label, Color.white, Color.white,
                    () => GameStateManager.Instance?.SelectLabStation(st.type), 16, iconOnTop: true, isTabButton: true);
                ShareWidth(btn);
                _stationTabButtons[st.type] = btn;
            }
            ShareWidth(CreateIconButton(tabStrip, "ResetCamBtn", UIIcon.Reset, "VIEW", new Color(0.10f, 0.22f, 0.30f, 0.95f), _accentCyan,
                () => ForensicLabCameraController.Instance?.ResetView(), 16, iconOnTop: true));

            // 2. Unified Adaptive Lab Controls Panel (Bottom Sheet in Portrait / Right Docked Panel in Landscape)
            var controlCard = CreateGlassPanel(_labPanel.transform, "LabControlCard", new Vector2(0.635f, 0.02f), new Vector2(0.985f, 1f), Vector2.zero, Vector2.zero);
            controlCard.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.14f, 0.94f);
            _labControlSheetRect = controlCard.GetComponent<RectTransform>();

            // Top Drag / Toggle Handle Bar (fixed at top of sheet, always reachable)
            var handleBar = new GameObject("SheetHandleBar", typeof(RectTransform), typeof(Image));
            handleBar.transform.SetParent(controlCard.transform, false);
            handleBar.GetComponent<Image>().color = new Color(0.07f, 0.13f, 0.22f, 0.98f);
            _labHandleBarRect = handleBar.GetComponent<RectTransform>();
            SetRect(_labHandleBarRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, -66f), new Vector2(-4f, -4f));

            var dragHandle = handleBar.AddComponent<LabSheetDragHandle>();
            dragHandle.Init(this);

            // Subtle centered pill grabber (visible in Portrait)
            _labHandlePill = new GameObject("DragPill", typeof(RectTransform), typeof(Image));
            _labHandlePill.transform.SetParent(handleBar.transform, false);
            var pillImg = _labHandlePill.GetComponent<Image>();
            pillImg.sprite = ProceduralUITextures.GetPillBadgeSprite();
            pillImg.type = Image.Type.Sliced;
            pillImg.color = new Color(0.45f, 0.85f, 1f, 0.65f);
            pillImg.raycastTarget = false;
            var pillRt = _labHandlePill.GetComponent<RectTransform>();
            pillRt.anchorMin = new Vector2(0.5f, 1f);
            pillRt.anchorMax = new Vector2(0.5f, 1f);
            pillRt.pivot = new Vector2(0.5f, 1f);
            pillRt.anchoredPosition = new Vector2(0f, -4f);
            pillRt.sizeDelta = new Vector2(72f, 6f);

            _labSheetToggleBtn = CreateButton(handleBar.transform, "SheetToggleBtn", "▼ Minimize", new Color(0.11f, 0.24f, 0.38f, 0.96f), _accentCyan, OnLabSheetToggleClicked, 20);
            _labSheetToggleLabel = _labSheetToggleBtn.GetComponentInChildren<Text>();
            SetRect(_labSheetToggleBtn.GetComponent<RectTransform>(), new Vector2(0.02f, 0.14f), new Vector2(0.65f, 0.84f), Vector2.zero, Vector2.zero);

            _labSheetExpandBtn = CreateButton(handleBar.transform, "SheetExpandBtn", "▲ Expand", new Color(0.16f, 0.28f, 0.42f, 0.96f), _accentAmber, OnLabSheetExpandClicked, 19);
            _labSheetExpandLabel = _labSheetExpandBtn.GetComponentInChildren<Text>();
            SetRect(_labSheetExpandBtn.GetComponent<RectTransform>(), new Vector2(0.67f, 0.14f), new Vector2(0.98f, 0.84f), Vector2.zero, Vector2.zero);

            // Unified Vertical ScrollRect for Steps + Station Controls + Feedback + Formula Coach + What Is Happening
            _labScrollViewGo = new GameObject("LabScrollView", typeof(RectTransform), typeof(ScrollRect));
            _labScrollViewGo.transform.SetParent(controlCard.transform, false);
            SetRect(_labScrollViewGo.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(6f, 8f), new Vector2(-6f, -70f));

            _labScrollRect = _labScrollViewGo.GetComponent<ScrollRect>();
            _labScrollRect.horizontal = false;
            _labScrollRect.vertical = true;
            _labScrollRect.movementType = ScrollRect.MovementType.Elastic;
            _labScrollRect.elasticity = 0.1f;
            _labScrollRect.inertia = true;
            _labScrollRect.decelerationRate = 0.135f;
            _labScrollRect.scrollSensitivity = 36f;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewport.transform.SetParent(_labScrollViewGo.transform, false);
            SetRect(viewport.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var vpImg = viewport.GetComponent<Image>();
            vpImg.color = Color.white;
            vpImg.raycastTarget = true;
            viewport.GetComponent<Mask>().showMaskGraphic = false;
            _labScrollRect.viewport = viewport.GetComponent<RectTransform>();

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            _labScrollContent = content.GetComponent<RectTransform>();
            _labScrollContent.anchorMin = new Vector2(0f, 1f);
            _labScrollContent.anchorMax = new Vector2(1f, 1f);
            _labScrollContent.pivot = new Vector2(0.5f, 1f);
            _labScrollContent.anchoredPosition = Vector2.zero;
            _labScrollContent.sizeDelta = Vector2.zero;

            var contentVlg = content.GetComponent<VerticalLayoutGroup>();
            contentVlg.padding = new RectOffset(10, 10, 8, 22);
            contentVlg.spacing = 12f;
            contentVlg.childAlignment = TextAnchor.UpperCenter;
            contentVlg.childControlWidth = true;
            contentVlg.childControlHeight = true;
            contentVlg.childForceExpandWidth = true;
            contentVlg.childForceExpandHeight = false;

            var contentFitter = content.GetComponent<ContentSizeFitter>();
            contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _labScrollRect.content = _labScrollContent;

            // Section A: Lab Assistant Header + "WHY THIS MATTERS?" Button
            var assistantRow = CreateRow(_labScrollContent, "AssistantHeaderRow", 54f, 10f);
            _labAssistantTitle = CreateText(assistantRow.transform, "AssistantTitle", "LAB ASSISTANT", 22, FontStyle.Bold, _accentAmber, TextAnchor.MiddleLeft);
            _labAssistantTitle.resizeTextForBestFit = true; _labAssistantTitle.resizeTextMinSize = 17; _labAssistantTitle.resizeTextMaxSize = 22;
            AddLayoutElement(_labAssistantTitle.gameObject, minHeight: 52f, preferredHeight: 54f, flexibleWidth: 1.4f);

            var whyBtn = CreateButton(assistantRow.transform, "WhyMatterBtn", "WHY THIS MATTERS?", new Color(0.14f, 0.24f, 0.36f, 0.95f), _accentCyan, () =>
            {
                if (_whyMatterTooltip == null) return;
                if (_whyMatterTooltip.activeSelf) CloseModal(_whyMatterTooltip);
                else OpenModal(_whyMatterTooltip);
            }, 19);
            AddLayoutElement(whyBtn.gameObject, minWidth: 165f, minHeight: 52f, preferredHeight: 54f, flexibleWidth: 0.9f);

            // Section B: 3 Large Numbered Steps (1, 2, 3) Progress Tracker
            var stepsBox = CreateGlassPanel(_labScrollContent, "StepsTracker", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            stepsBox.GetComponent<Image>().color = new Color(0.06f, 0.11f, 0.19f, 0.94f);
            var stepsVlg = stepsBox.AddComponent<VerticalLayoutGroup>();
            stepsVlg.padding = new RectOffset(10, 10, 10, 10);
            stepsVlg.spacing = 8f;
            stepsVlg.childControlWidth = true;
            stepsVlg.childControlHeight = true;
            stepsVlg.childForceExpandWidth = true;
            stepsVlg.childForceExpandHeight = false;

            _stepBadgeImages = new Image[3];
            _stepBadgeLabels = new Text[3];
            _stepTitleTexts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                var stepRow = CreateRow(stepsBox.transform, $"StepRow_{i}", 44f, 10f);
                stepRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false; // keeps the number badges round

                var badgeGo = new GameObject($"StepBadge_{i}", typeof(RectTransform), typeof(Image));
                badgeGo.transform.SetParent(stepRow.transform, false);
                _stepBadgeImages[i] = badgeGo.GetComponent<Image>();
                _stepBadgeImages[i].sprite = ProceduralUITextures.GetPillBadgeSprite();
                _stepBadgeImages[i].type = Image.Type.Sliced;
                _stepBadgeImages[i].color = new Color(0.16f, 0.22f, 0.30f);
                AddLayoutElement(badgeGo, minWidth: 42f, preferredWidth: 42f, minHeight: 40f, preferredHeight: 42f, flexibleWidth: 0f);

                _stepBadgeLabels[i] = CreateText(badgeGo.transform, "Num", $"{i + 1}", 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                SetRect(_stepBadgeLabels[i].rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                _stepTitleTexts[i] = CreateText(stepRow.transform, $"StepTitle_{i}", $"Step {i + 1}", 20, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
                _stepTitleTexts[i].resizeTextForBestFit = false;
                AddLayoutElement(_stepTitleTexts[i].gameObject, minHeight: 40f, flexibleWidth: 1f);
            }

            // Section C: All 6 Station Control Sub-Panels (only active station is visible)
            BuildStationAControls(_labScrollContent);
            BuildStationBControls(_labScrollContent);
            BuildStationCControls(_labScrollContent);
            BuildStationDControls(_labScrollContent);
            BuildStationEControls(_labScrollContent);
            BuildStationFControls(_labScrollContent);

            // Section D: Live Station Feedback Strip
            var feedbackBox = CreateGlassPanel(_labScrollContent, "LabFeedbackBox", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            feedbackBox.GetComponent<Image>().color = new Color(0.05f, 0.10f, 0.17f, 0.92f);
            var fbVlg = feedbackBox.AddComponent<VerticalLayoutGroup>();
            fbVlg.padding = new RectOffset(12, 12, 10, 10);
            fbVlg.childControlWidth = true; fbVlg.childControlHeight = true;
            fbVlg.childForceExpandWidth = true; fbVlg.childForceExpandHeight = false;

            _labFeedbackText = CreateText(feedbackBox.transform, "LabFeedback", "Follow Step 1 on the highlighted 3D equipment.", 20, FontStyle.Italic, _accentCyan, TextAnchor.MiddleLeft);
            _labFeedbackText.resizeTextForBestFit = false;
            AddLayoutElement(_labFeedbackText.gameObject, minHeight: 34f);

            // Section E: Formula Coach Card (inside unified scroll view)
            _formulaCoachBanner = CreateGlassPanel(_labScrollContent, "FormulaCoachBanner", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, amberBorder: true);
            _formulaCoachBanner.GetComponent<Image>().color = new Color(0.06f, 0.18f, 0.22f, 0.92f);
            var coachVlg = _formulaCoachBanner.AddComponent<VerticalLayoutGroup>();
            coachVlg.padding = new RectOffset(12, 12, 10, 10);
            coachVlg.childControlWidth = true; coachVlg.childControlHeight = true;
            coachVlg.childForceExpandWidth = true; coachVlg.childForceExpandHeight = false;

            _formulaCoachText = CreateText(_formulaCoachBanner.transform, "CoachText", "FORMULA COACH: Rf = D_pigment / D_solvent", 20, FontStyle.Normal, _accentAmber, TextAnchor.MiddleLeft);
            _formulaCoachText.resizeTextForBestFit = false;
            AddLayoutElement(_formulaCoachText.gameObject, minHeight: 36f);

            // Section F: "WHAT IS HAPPENING?" Live Explanation Card (inside unified scroll view)
            var happeningBanner = CreateGlassPanel(_labScrollContent, "WhatIsHappeningBanner", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            happeningBanner.GetComponent<Image>().color = new Color(0.04f, 0.12f, 0.20f, 0.94f);
            var hapVlg = happeningBanner.AddComponent<VerticalLayoutGroup>();
            hapVlg.padding = new RectOffset(12, 12, 10, 12);
            hapVlg.spacing = 6f;
            hapVlg.childControlWidth = true; hapVlg.childControlHeight = true;
            hapVlg.childForceExpandWidth = true; hapVlg.childForceExpandHeight = false;

            _whatIsHappeningHeaderText = CreateText(happeningBanner.transform, "HapHeader", GetWhatIsHappeningHeaderText(), 19, FontStyle.Bold, _accentCyan, TextAnchor.MiddleLeft);
            _whatIsHappeningHeaderText.resizeTextForBestFit = false;
            AddLayoutElement(_whatIsHappeningHeaderText.gameObject, minHeight: 28f);

            _whatIsHappeningText = CreateText(happeningBanner.transform, "HapBody", "Select a station step above or interact with the highlighted 3D equipment!", 20, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            _whatIsHappeningText.resizeTextForBestFit = false;
            AddLayoutElement(_whatIsHappeningText.gameObject, minHeight: 44f);

            // 1-Click "Why Does This Matter?" Popover Card (parented to _labPanel so it never clips inside ScrollRect)
            _whyMatterTooltip = CreateGlassPanel(_labPanel.transform, "WhyMatterTooltip", new Vector2(0.06f, 0.5f), new Vector2(0.94f, 0.5f), Vector2.zero, new Vector2(0f, 270f), amberBorder: true);
            _whyMatterTooltip.GetComponent<Image>().color = new Color(0.05f, 0.15f, 0.24f, 1f);
            AttachPopupAnimator(_whyMatterTooltip, withBackdrop: true);
            var wtHdr = CreateText(_whyMatterTooltip.transform, "WtHdr", "WHY THIS MATTERS IN FORENSICS", 22, FontStyle.Bold, _accentAmber, TextAnchor.MiddleLeft);
            wtHdr.resizeTextForBestFit = true; wtHdr.resizeTextMinSize = 17; wtHdr.resizeTextMaxSize = 22;
            SetRect(wtHdr.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(28f, -78f), new Vector2(-92f, -18f));
            var wtClose = CreateButton(_whyMatterTooltip.transform, "CloseWhy", "X", new Color(0.45f, 0.15f, 0.18f), Color.white, () => CloseModal(_whyMatterTooltip), 22);
            SetRect(wtClose.GetComponent<RectTransform>(), Vector2.one, Vector2.one, new Vector2(-78f, -76f), new Vector2(-18f, -16f));
            _whyMatterText = CreateText(_whyMatterTooltip.transform, "WtBody", "", 21, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            _whyMatterText.resizeTextForBestFit = true; _whyMatterText.resizeTextMinSize = 16; _whyMatterText.resizeTextMaxSize = 21;
            SetRect(_whyMatterText.rectTransform, Vector2.zero, Vector2.one, new Vector2(28f, 20f), new Vector2(-28f, -90f));
            _whyMatterTooltip.SetActive(false);
        }

        private static LayoutElement AddLayoutElement(GameObject go, float minWidth = -1f, float preferredWidth = -1f, float minHeight = -1f, float preferredHeight = -1f, float flexibleWidth = -1f)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            if (minWidth >= 0f) le.minWidth = minWidth;
            if (preferredWidth >= 0f) le.preferredWidth = preferredWidth;
            if (minHeight >= 0f) le.minHeight = minHeight;
            if (preferredHeight >= 0f) le.preferredHeight = preferredHeight;
            if (flexibleWidth >= 0f) le.flexibleWidth = flexibleWidth;
            return le;
        }

        private static GameObject CreateRow(Transform parent, string name, float height, float spacing = 10f)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(parent, false);
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            AddLayoutElement(row, minHeight: height, preferredHeight: height);
            return row;
        }

        private GameObject CreateStationSubPanel(Transform parent, LabStationType type, string title)
        {
            var panel = new GameObject($"Sub_{type}", typeof(RectTransform), typeof(VerticalLayoutGroup));
            panel.transform.SetParent(parent, false);
            var vlg = panel.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(2, 2, 2, 4);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var hdr = CreateText(panel.transform, "Header", title, 21, FontStyle.Bold, _accentAmber, TextAnchor.MiddleLeft);
            hdr.resizeTextForBestFit = false;
            AddLayoutElement(hdr.gameObject, minHeight: 34f);

            _stationPanels[type] = panel;
            return panel;
        }

        private void BuildStationAControls(Transform parent)
        {
            var p = CreateStationSubPanel(parent, LabStationType.Chromatography, "STATION A: PAPER CHROMATOGRAPHY (Rf = D_pigment / D_solvent)");

            var row1 = CreateRow(p.transform, "ActionRow", 64f, 10f);
            CreateButton(row1.transform, "DipBtn", "1. DIP STRIPS IN SOLVENT", new Color(0.12f, 0.35f, 0.52f), Color.white, () => chromatographyStation?.DipStripsInSolvent(), 20);
            CreateButton(row1.transform, "ResetBtn", "RESET STRIPS", new Color(0.25f, 0.25f, 0.3f), Color.white, () => chromatographyStation?.ResetStation(), 20);

            _chromReadoutText = CreateText(p.transform, "ChromReadout", "2. Digital Ruler: 5.0 cm | Solvent Front: 0.0 cm | Rf = 0.00", 20, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            _chromReadoutText.resizeTextForBestFit = false;
            AddLayoutElement(_chromReadoutText.gameObject, minHeight: 34f);

            var slider = CreateSlider(p.transform, "RulerSlider", 0.5f, 10.0f, 5.0f, val =>
            {
                chromatographyStation?.SetRulerPositionCm(val);
                if (chromatographyStation != null && _chromReadoutText != null)
                    _chromReadoutText.text = $"2. Ruler D_pigment: {val:F2} cm | D_solvent: {chromatographyStation.currentSolventCm:F2} cm | Rf = {chromatographyStation.GetCalculatedRf():F2}";
            });
            _rulerSlider = slider;
            AddLayoutElement(slider.gameObject, minHeight: 54f, preferredHeight: 56f);

            _chromInfoText = CreateText(p.transform, "Info", "Crime Note Rf Profile: Cyan 0.82 | Magenta 0.56 | Yellow 0.34 | Black 0.14\n3. Select Matching Suspect Pen:", 20, FontStyle.Normal, new Color(0.85f, 0.92f, 1f), TextAnchor.MiddleLeft);
            _chromInfoText.resizeTextForBestFit = false;
            AddLayoutElement(_chromInfoText.gameObject, minHeight: 46f);

            AddSuspectMatchRow(p.transform, id => chromatographyStation?.SubmitPenMatch(id));
        }

        private void BuildStationBControls(Transform parent)
        {
            var p = CreateStationSubPanel(parent, LabStationType.FlameTest, "STATION B: TOXICOLOGY FLAME & ACID TEST");

            var row1 = CreateRow(p.transform, "Row1", 64f, 10f);
            CreateButton(row1.transform, "BurnerBtn", "1. TOGGLE BURNER", new Color(0.12f, 0.35f, 0.55f), Color.white, () => flameTestStation?.ToggleBurner(), 20);
            CreateButton(row1.transform, "DipLoopBtn", "2. DIP IN POWDER", new Color(0.18f, 0.28f, 0.42f), Color.white, () => flameTestStation?.DipWireLoopInPowder(), 20);

            var b3 = CreateButton(p.transform, "FlameBtn", "3. HOLD LOOP IN FLAME", new Color(0.55f, 0.26f, 0.10f), Color.white, () => flameTestStation?.HoldLoopOverFlame(), 20);
            AddLayoutElement(b3.gameObject, minHeight: 64f, preferredHeight: 64f);

            var row3 = CreateRow(p.transform, "Row3", 64f, 10f);
            CreateButton(row3.transform, "LitmusBtn", "4. TEST pH LITMUS", new Color(0.22f, 0.32f, 0.24f), Color.white, () => flameTestStation?.TestLitmusPH(), 20);
            CreateButton(row3.transform, "AcidBtn", "5. DROP HCl ACID", new Color(0.32f, 0.24f, 0.42f), Color.white, () => flameTestStation?.DropHydrochloricAcid(), 20);

            var lbl = CreateText(p.transform, "IonLbl", "6. Identify Cation from Flame Emission:", 20, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            lbl.resizeTextForBestFit = false;
            AddLayoutElement(lbl.gameObject, minHeight: 34f);

            var ionRow1 = CreateRow(p.transform, "IonRow1", 64f, 10f);
            CreateButton(ionRow1.transform, "Ion_0", "Na+ (Yellow)", new Color(0.14f, 0.22f, 0.32f), Color.white, () => flameTestStation?.SubmitIonIdentification(ChemicalIonType.Sodium_Na), 20);
            CreateButton(ionRow1.transform, "Ion_1", "Cu2+ (Green)", new Color(0.14f, 0.22f, 0.32f), Color.white, () => flameTestStation?.SubmitIonIdentification(ChemicalIonType.Copper_Cu), 20);

            var ionRow2 = CreateRow(p.transform, "IonRow2", 64f, 10f);
            CreateButton(ionRow2.transform, "Ion_2", "K+ (Lilac)", new Color(0.14f, 0.22f, 0.32f), Color.white, () => flameTestStation?.SubmitIonIdentification(ChemicalIonType.Potassium_K), 20);
            CreateButton(ionRow2.transform, "Ion_3", "Ca2+ (Red)", new Color(0.14f, 0.22f, 0.32f), Color.white, () => flameTestStation?.SubmitIonIdentification(ChemicalIonType.Calcium_Ca), 20);
        }

        private void BuildStationCControls(Transform parent)
        {
            var p = CreateStationSubPanel(parent, LabStationType.GelElectrophoresis, "STATION C: DNA GEL ELECTROPHORESIS");

            var b1 = CreateButton(p.transform, "PipetteBtn", "1. MICROPIPETTE LOAD WELLS", new Color(0.14f, 0.34f, 0.52f), Color.white, () => gelStation?.LoadSamplesWithMicropipette(), 20);
            AddLayoutElement(b1.gameObject, minHeight: 64f, preferredHeight: 64f);

            var row2 = CreateRow(p.transform, "PowerUVRow", 64f, 10f);
            CreateButton(row2.transform, "PowerBtn", "2. TOGGLE 100V DC", new Color(0.55f, 0.22f, 0.15f), Color.white, () => gelStation?.TogglePowerSupply100V(), 20);
            CreateButton(row2.transform, "UVBtn", "3. UV TRANSILLUMINATOR", new Color(0.32f, 0.16f, 0.56f), Color.white, () => gelStation?.ToggleUVTransilluminator(), 20);

            var lbl = CreateText(p.transform, "DnaLbl", "Smaller bp fragments migrate faster toward (+) Red Anode.\n4. Select Suspect Matching Crime Scene DNA:", 20, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            lbl.resizeTextForBestFit = false;
            AddLayoutElement(lbl.gameObject, minHeight: 46f);

            AddSuspectMatchRow(p.transform, id => gelStation?.SubmitDnaMatch(id));
        }

        private void BuildStationDControls(Transform parent)
        {
            var p = CreateStationSubPanel(parent, LabStationType.BloodTyping, "STATION D: BLOOD TYPING & SEROLOGY");

            var dropRow = CreateRow(p.transform, "AntiSeraRow", 64f, 8f);
            CreateButton(dropRow.transform, "AntiA", "DROP ANTI-A", new Color(0.45f, 0.12f, 0.16f), Color.white, () => bloodTypingStation?.DropBloodOnAntiA(), 20);
            CreateButton(dropRow.transform, "AntiB", "DROP ANTI-B", new Color(0.14f, 0.30f, 0.52f), Color.white, () => bloodTypingStation?.DropBloodOnAntiB(), 20);
            CreateButton(dropRow.transform, "AntiRh", "DROP ANTI-Rh", new Color(0.28f, 0.34f, 0.18f), Color.white, () => bloodTypingStation?.DropBloodOnAntiRh(), 20);

            var lbl = CreateText(p.transform, "SeroLbl", "Clumping = Antigen Present | Smooth = Absent.\nDeduce Crime Scene Blood Type:", 20, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            lbl.resizeTextForBestFit = false;
            AddLayoutElement(lbl.gameObject, minHeight: 46f);

            // All 8 ABO/Rh types, so every case's answer is selectable (Case 03 is A-)
            var types = (BloodTypeEnum[])System.Enum.GetValues(typeof(BloodTypeEnum));
            var btRowA = CreateRow(p.transform, "BloodTypeRowA", 64f, 8f);
            var btRowB = CreateRow(p.transform, "BloodTypeRowB", 64f, 8f);
            for (int i = 0; i < types.Length; i++)
            {
                var t = types[i];
                var btRow = i < 4 ? btRowA : btRowB;
                CreateButton(btRow.transform, $"BT_{i}", FormatBloodType(t), new Color(0.16f, 0.22f, 0.32f), Color.white, () => bloodTypingStation?.SubmitBloodTypeDeduction(t), 22);
            }
        }

        private void BuildStationEControls(Transform parent)
        {
            var p = CreateStationSubPanel(parent, LabStationType.ForensicMath, "STATION E: SPATTER & NEWTON'S COOLING");

            _mathReadoutText = CreateText(p.transform, "MathReadout", "", 20, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
            _mathReadoutText.resizeTextForBestFit = false;
            AddLayoutElement(_mathReadoutText.gameObject, minHeight: 74f);

            var wLbl = CreateText(p.transform, "WLbl", "Spatter Width (W mm):", 19, FontStyle.Bold, new Color(0.80f, 0.92f, 1f), TextAnchor.MiddleLeft);
            wLbl.resizeTextForBestFit = false;
            AddLayoutElement(wLbl.gameObject, minHeight: 26f);

            var wSlider = CreateSlider(p.transform, "WSlider", 4.0f, 22.0f, ForensicMathCalculator.StartWidthMm, val => { mathCalculator?.SetSpatterWidth(val); UpdateMathReadout(); });
            _spatterWidthSlider = wSlider;
            AddLayoutElement(wSlider.gameObject, minHeight: 54f, preferredHeight: 56f);

            var lLbl = CreateText(p.transform, "LLbl", "Spatter Length (L mm):", 19, FontStyle.Bold, new Color(0.80f, 0.92f, 1f), TextAnchor.MiddleLeft);
            lLbl.resizeTextForBestFit = false;
            AddLayoutElement(lLbl.gameObject, minHeight: 26f);

            var lSlider = CreateSlider(p.transform, "LSlider", 10.0f, 35.0f, ForensicMathCalculator.StartLengthMm, val => { mathCalculator?.SetSpatterLength(val); UpdateMathReadout(); });
            _spatterLengthSlider = lSlider;
            AddLayoutElement(lSlider.gameObject, minHeight: 54f, preferredHeight: 56f);

            // Live Visual Timeline Clock (6:00 PM -> 12:00 AM) showing Newton's Law of Cooling
            var timelineBox = CreateGlassPanel(p.transform, "CoolingTimelineClock", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            timelineBox.GetComponent<Image>().color = new Color(0.06f, 0.14f, 0.22f, 0.92f);
            AddLayoutElement(timelineBox, minHeight: 92f, preferredHeight: 96f);

            _mathTimelineLabel = CreateText(timelineBox.transform, "TimelineLbl", "COOLING TIMELINE: 6:00 PM ---- [ATTACK ~8:00 PM] ---- 11:30 PM", 19, FontStyle.Bold, _accentCyan, TextAnchor.MiddleCenter);
            _mathTimelineLabel.resizeTextForBestFit = true; _mathTimelineLabel.resizeTextMinSize = 14; _mathTimelineLabel.resizeTextMaxSize = 19;
            SetRect(_mathTimelineLabel.rectTransform, new Vector2(0.02f, 0.50f), new Vector2(0.98f, 0.95f), Vector2.zero, Vector2.zero);

            var trackBg = new GameObject("TrackBg", typeof(RectTransform), typeof(Image));
            trackBg.transform.SetParent(timelineBox.transform, false);
            SetRect(trackBg.GetComponent<RectTransform>(), new Vector2(0.06f, 0.20f), new Vector2(0.94f, 0.40f), Vector2.zero, Vector2.zero);
            trackBg.GetComponent<Image>().color = new Color(0.15f, 0.22f, 0.32f);

            var markerGo = new GameObject("IncidentMarker", typeof(RectTransform), typeof(Image));
            markerGo.transform.SetParent(trackBg.transform, false);
            _mathTimelineMarker = markerGo.GetComponent<RectTransform>();
            SetRect(_mathTimelineMarker, new Vector2(0.30f, -0.4f), new Vector2(0.36f, 1.4f), Vector2.zero, Vector2.zero);
            markerGo.GetComponent<Image>().color = _accentAmber;

            var verifyBtn = CreateButton(p.transform, "VerifyMathBtn", "VERIFY ANGLE & BREAK ALIBI", new Color(0.12f, 0.45f, 0.30f), Color.white, () => mathCalculator?.SubmitMathAnalysis(), 21);
            AddLayoutElement(verifyBtn.gameObject, minHeight: 64f, preferredHeight: 64f);
            UpdateMathReadout();
        }

        private void UpdateMathReadout()
        {
            if (mathCalculator == null || _mathReadoutText == null) return;
            if (_spatterWidthSlider != null) _spatterWidthSlider.SetValueWithoutNotify(mathCalculator.measuredWidthMm);
            if (_spatterLengthSlider != null) _spatterLengthSlider.SetValueWithoutNotify(mathCalculator.measuredLengthMm);
            var mp = GameStateManager.Instance?.activeCase?.mathParams;
            float targetW = mp != null ? mp.spatterWidthMm : 11.5f;
            float targetL = mp != null ? mp.spatterLengthMm : 23.0f;
            float envT = mp != null ? mp.ambientTempC : 20.0f;
            float bodyT = mp != null ? mp.bodyCoreTempC : 31.2f;
            string incidentTime = mathCalculator.GetFormattedIncidentTime();
            float elapsed = mathCalculator.CalculateElapsedHoursSinceIncident();

            _mathReadoutText.text =
                $"Target: {targetW:F1}x{targetL:F1}mm | Calipers: W={mathCalculator.measuredWidthMm:F1}mm, L={mathCalculator.measuredLengthMm:F1}mm\n" +
                $"Impact Angle theta = arcsin(W/L) = {mathCalculator.CalculateImpactAngleDegrees():F1} deg\n" +
                $"Cooling (T_env={envT:F1}C, T_body={bodyT:F1}C): t = {elapsed:F2}h -> ~{incidentTime}";

            if (_mathTimelineLabel != null)
            {
                _mathTimelineLabel.text = $"TIMELINE: 6:00 PM  ->  ATTACK ~{incidentTime}  ->  FOUND {ForensicMathCalculator.FormatHour24(mathCalculator.discoveryHour24)}";
            }
            if (_mathTimelineMarker != null)
            {
                // Map 18:00 (6 PM) .. 24:00 (12 AM) onto [0..1]
                float incidentHr = mathCalculator.discoveryHour24 - elapsed;
                float norm = Mathf.Clamp01((incidentHr - 18f) / 6f);
                SetRect(_mathTimelineMarker, new Vector2(Mathf.Clamp(norm - 0.03f, 0f, 0.94f), -0.4f), new Vector2(Mathf.Clamp(norm + 0.03f, 0.06f, 1f), 1.4f), Vector2.zero, Vector2.zero);
            }
        }

        private void BuildStationFControls(Transform parent)
        {
            var p = CreateStationSubPanel(parent, LabStationType.FingerprintMatcher, "STATION F: DIGITAL FINGERPRINT AFIS MATCHER");

            var row1 = CreateRow(p.transform, "DustLiftRow", 64f, 10f);
            CreateButton(row1.transform, "DustBtn", "1. DUST POWDER", new Color(0.18f, 0.28f, 0.42f), Color.white, () => fingerprintMatcher?.DustWithMagneticPowder(), 20);
            CreateButton(row1.transform, "LiftBtn", "2. LIFT WITH TAPE", new Color(0.14f, 0.34f, 0.46f), Color.white, () => fingerprintMatcher?.LiftWithTape(), 20);

            var minRow = CreateRow(p.transform, "MinutiaeRow", 64f, 8f);
            string[] minLabels = { "3a. BIFURCATION", "3b. RIDGE END", "3c. LOOP/WHORL" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                CreateButton(minRow.transform, $"Min_{i}", minLabels[i], new Color(0.22f, 0.30f, 0.20f), Color.white, () => fingerprintMatcher?.ToggleMinutiaePoint(idx), 19);
            }

            var lbl = CreateText(p.transform, "AfisLbl", "4. Run AFIS Database Match against Suspects:", 20, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            lbl.resizeTextForBestFit = false;
            AddLayoutElement(lbl.gameObject, minHeight: 34f);

            AddSuspectMatchRow(p.transform, id => fingerprintMatcher?.SubmitAfisMatch(id));
        }

        private void AddSuspectMatchRow(Transform parent, System.Action<string> onSelect)
        {
            var row = CreateRow(parent, "SuspectMatchRow", 64f, 8f);
            _suspectMatchRows.Add(row.transform);
            _suspectMatchCallbacks.Add(onSelect);
            PopulateSuspectMatchRow(row.transform, onSelect);
        }

        private void PopulateSuspectMatchRow(Transform row, System.Action<string> onSelect)
        {
            if (row == null) return;
            foreach (Transform c in row) Destroy(c.gameObject);

            var activeCase = GameStateManager.Instance?.activeCase;
            if (activeCase != null && activeCase.suspects != null && activeCase.suspects.Count > 0)
            {
                for (int i = 0; i < activeCase.suspects.Count; i++)
                {
                    var s = activeCase.suspects[i];
                    var btn = CreateButton(row, $"SuspectBtn_{s.suspectId}", s.fullName, new Color(0.12f, 0.24f, 0.36f), Color.white, () => onSelect?.Invoke(s.suspectId), 20);
                    AddLayoutElement(btn.gameObject, minHeight: 54f, preferredHeight: 64f);
                }
            }
        }

        private void OnLabSheetToggleClicked()
        {
            if (_isPortraitLayout)
            {
                SetLabSheetState(_labSheetState == LabSheetState.Collapsed ? LabSheetState.Half : LabSheetState.Collapsed, instant: false);
            }
            else
            {
                SetLabSheetState(_labSheetState == LabSheetState.Collapsed ? LabSheetState.Half : LabSheetState.Collapsed, instant: false);
            }
        }

        private void OnLabSheetExpandClicked()
        {
            if (!_isPortraitLayout) return;
            SetLabSheetState(_labSheetState == LabSheetState.Expanded ? LabSheetState.Half : LabSheetState.Expanded, instant: false);
        }

        private void ApplyResponsiveLabLayout(bool force)
        {
            bool portrait = Screen.height > Screen.width;
            bool orientationChanged = force || (portrait != _isPortraitLayout);
            _isPortraitLayout = portrait;

            if (_whatIsHappeningHeaderText != null)
                _whatIsHappeningHeaderText.text = GetWhatIsHappeningHeaderText();

            if (_stationTabBarRect != null)
            {
                float belowTopBar = GetTopBarBottomOffset(_isPortraitLayout) + 8f;

                if (_isPortraitLayout)
                {
                    // Full-width horizontal pill bar cleanly below StatusBanner (44f + 8f gap)
                    float tabTop = GetBelowBanner(true);
                    SetRect(_stationTabBarRect, new Vector2(0.015f, 1f), new Vector2(0.985f, 1f), new Vector2(0f, -(tabTop + StationTabsHeight)), new Vector2(0f, -tabTop));
                }
                else
                {
                    // Docked to the right of MissionLog and below StatusBanner
                    float tabTop = belowTopBar + 52f;
                    SetRect(_stationTabBarRect, new Vector2(0.280f, 1f), new Vector2(0.985f, 1f), new Vector2(0f, -(tabTop + StationTabsHeight)), new Vector2(0f, -tabTop));
                }
            }

            if (orientationChanged && !_isPortraitLayout && _labSheetState == LabSheetState.Expanded)
            {
                _labSheetState = LabSheetState.Half;
            }

            SetLabSheetState(_labSheetState, instant: true);
        }

        /// <summary>Screen areas that the floating 3D lab labels keep clear of.</summary>
        private void CollectLabHudRects(List<Rect> rects)
        {
            AddScreenRect(rects, _topBarRect);
            AddScreenRect(rects, _statusBannerObj != null ? _statusBannerObj.transform as RectTransform : null);
            AddScreenRect(rects, _stationTabBarRect);
            AddScreenRect(rects, _missionPillRowRect);
            AddScreenRect(rects, _labControlSheetRect);
        }

        private static readonly Vector3[] ScreenCorners = new Vector3[4];

        private static void AddScreenRect(List<Rect> rects, RectTransform rt)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) return;
            rt.GetWorldCorners(ScreenCorners); // the HUD canvas is a screen overlay, so these are pixels
            rects.Add(Rect.MinMaxRect(ScreenCorners[0].x, ScreenCorners[0].y, ScreenCorners[2].x, ScreenCorners[2].y));
        }

        private void SetLabSheetState(LabSheetState state, bool instant)
        {
            _labSheetState = state;
            if (_labControlSheetRect == null) return;

            bool collapsed = state == LabSheetState.Collapsed;
            if (_labScrollViewGo != null) _labScrollViewGo.SetActive(!collapsed);
            if (_labHandlePill != null) _labHandlePill.SetActive(_isPortraitLayout);
            if (_labSheetExpandBtn != null) _labSheetExpandBtn.gameObject.SetActive(_isPortraitLayout);

            Vector2 targetAnchorMin, targetAnchorMax, targetOffsetMin, targetOffsetMax;

            if (_isPortraitLayout)
            {
                if (_labHandleBarRect != null)
                    SetRect(_labHandleBarRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, -66f), new Vector2(-4f, -4f));
                if (_labScrollViewGo != null)
                    SetRect(_labScrollViewGo.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(6f, 8f), new Vector2(-6f, -70f));

                if (state == LabSheetState.Collapsed)
                {
                    targetAnchorMin = new Vector2(0.015f, 0.01f);
                    targetAnchorMax = new Vector2(0.985f, 0.01f);
                    targetOffsetMin = Vector2.zero;
                    targetOffsetMax = new Vector2(0f, 74f);
                    if (_labSheetToggleLabel != null) _labSheetToggleLabel.text = "▲ Lab Controls";
                    if (_labSheetExpandLabel != null) _labSheetExpandLabel.text = "▲ Expand";
                }
                else if (state == LabSheetState.Expanded)
                {
                    targetAnchorMin = new Vector2(0.015f, 0.01f);
                    targetAnchorMax = new Vector2(0.985f, 0.66f);
                    targetOffsetMin = Vector2.zero;
                    targetOffsetMax = Vector2.zero;
                    if (_labSheetToggleLabel != null) _labSheetToggleLabel.text = "▼ Minimize";
                    if (_labSheetExpandLabel != null) _labSheetExpandLabel.text = "▼ Shrink";
                }
                else
                {
                    // Default Half Bottom Sheet (~42% height, leaving top ~57% clear for 3D lab station)
                    targetAnchorMin = new Vector2(0.015f, 0.01f);
                    targetAnchorMax = new Vector2(0.985f, 0.43f);
                    targetOffsetMin = Vector2.zero;
                    targetOffsetMax = Vector2.zero;
                    if (_labSheetToggleLabel != null) _labSheetToggleLabel.text = "▼ Minimize";
                    if (_labSheetExpandLabel != null) _labSheetExpandLabel.text = "▲ Expand";
                }

                if (_labSheetToggleBtn != null)
                    SetRect(_labSheetToggleBtn.GetComponent<RectTransform>(), new Vector2(0.02f, 0.12f), new Vector2(0.66f, 0.80f), Vector2.zero, Vector2.zero);
                if (_labSheetExpandBtn != null)
                    SetRect(_labSheetExpandBtn.GetComponent<RectTransform>(), new Vector2(0.68f, 0.12f), new Vector2(0.98f, 0.80f), Vector2.zero, Vector2.zero);
            }
            else
            {
                // Landscape: Right-docked panel (~35% width, leaving left ~63.5% clear for 3D workbench)
                if (_labHandleBarRect != null)
                    SetRect(_labHandleBarRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, -58f), new Vector2(-4f, -4f));
                if (_labScrollViewGo != null)
                    SetRect(_labScrollViewGo.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(6f, 8f), new Vector2(-6f, -62f));
                if (_labSheetToggleBtn != null)
                    SetRect(_labSheetToggleBtn.GetComponent<RectTransform>(), new Vector2(0.03f, 0.12f), new Vector2(0.97f, 0.88f), Vector2.zero, Vector2.zero);

                if (collapsed)
                {
                    targetAnchorMin = new Vector2(0.815f, 1f);
                    targetAnchorMax = new Vector2(0.985f, 1f);
                    targetOffsetMin = new Vector2(0f, -310f);
                    targetOffsetMax = new Vector2(0f, -244f);
                    if (_labSheetToggleLabel != null) _labSheetToggleLabel.text = "▲ Lab Controls";
                }
                else
                {
                    targetAnchorMin = new Vector2(0.635f, 0.02f);
                    targetAnchorMax = new Vector2(0.985f, 1f);
                    targetOffsetMin = Vector2.zero;
                    targetOffsetMax = new Vector2(0f, -244f);
                    if (_labSheetToggleLabel != null) _labSheetToggleLabel.text = "▼ Minimize";
                }
            }

            if (_sheetAnimCoroutine != null)
            {
                StopCoroutine(_sheetAnimCoroutine);
                _sheetAnimCoroutine = null;
            }

            if (instant || !gameObject.activeInHierarchy)
            {
                SetRect(_labControlSheetRect, targetAnchorMin, targetAnchorMax, targetOffsetMin, targetOffsetMax);
                if (!collapsed && _labScrollContent != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(_labScrollContent);
            }
            else
            {
                _sheetAnimCoroutine = StartCoroutine(AnimateSheetRectRoutine(targetAnchorMin, targetAnchorMax, targetOffsetMin, targetOffsetMax, !collapsed));
            }
        }

        private IEnumerator AnimateSheetRectRoutine(Vector2 targetMin, Vector2 targetMax, Vector2 targetOffMin, Vector2 targetOffMax, bool rebuildAfter)
        {
            Vector2 startMin = _labControlSheetRect.anchorMin;
            Vector2 startMax = _labControlSheetRect.anchorMax;
            Vector2 startOffMin = _labControlSheetRect.offsetMin;
            Vector2 startOffMax = _labControlSheetRect.offsetMax;

            const float duration = 0.18f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                SetRect(
                    _labControlSheetRect,
                    Vector2.Lerp(startMin, targetMin, t),
                    Vector2.Lerp(startMax, targetMax, t),
                    Vector2.Lerp(startOffMin, targetOffMin, t),
                    Vector2.Lerp(startOffMax, targetOffMax, t));
                yield return null;
            }

            SetRect(_labControlSheetRect, targetMin, targetMax, targetOffMin, targetOffMax);
            if (rebuildAfter && _labScrollContent != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_labScrollContent);
            _sheetAnimCoroutine = null;
        }

        private void OnPortraitSheetDragged(float deltaScreenY)
        {
            if (!_isPortraitLayout || _labControlSheetRect == null || Screen.height <= 0) return;
            if (_sheetAnimCoroutine != null) { StopCoroutine(_sheetAnimCoroutine); _sheetAnimCoroutine = null; }

            if (_labScrollViewGo != null && !_labScrollViewGo.activeSelf)
                _labScrollViewGo.SetActive(true);

            float currentTop = _labControlSheetRect.anchorMax.y;
            if (_labControlSheetRect.offsetMax.y > 1f)
            {
                currentTop = Mathf.Clamp01(_labControlSheetRect.anchorMin.y + _labControlSheetRect.offsetMax.y / Mathf.Max(1f, Screen.height));
                _labControlSheetRect.offsetMax = Vector2.zero;
            }

            float nextTop = Mathf.Clamp(currentTop + deltaScreenY / Screen.height, 0.08f, 0.68f);
            _labControlSheetRect.anchorMin = new Vector2(0.015f, 0.01f);
            _labControlSheetRect.anchorMax = new Vector2(0.985f, nextTop);
            _labControlSheetRect.offsetMin = Vector2.zero;
            _labControlSheetRect.offsetMax = Vector2.zero;
        }

        private void OnPortraitSheetDragEnded()
        {
            if (!_isPortraitLayout || _labControlSheetRect == null) return;
            float top = _labControlSheetRect.anchorMax.y;
            if (top < 0.22f)
                SetLabSheetState(LabSheetState.Collapsed, instant: false);
            else if (top > 0.54f)
                SetLabSheetState(LabSheetState.Expanded, instant: false);
            else
                SetLabSheetState(LabSheetState.Half, instant: false);
        }

        private class LabSheetDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            private ForensicHUDController _hud;

            public void Init(ForensicHUDController hud) => _hud = hud;

            public void OnBeginDrag(PointerEventData eventData) { }

            public void OnDrag(PointerEventData eventData)
            {
                _hud?.OnPortraitSheetDragged(eventData.delta.y);
            }

            public void OnEndDrag(PointerEventData eventData)
            {
                _hud?.OnPortraitSheetDragEnded();
            }
        }

        private void BuildDeductionPanel()
        {
            _deductionPanel = new GameObject("DeductionPanel", typeof(RectTransform));
            _deductionPanel.transform.SetParent(_hudRoot, false);
            SetRect(_deductionPanel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var board = CreateGlassPanel(_deductionPanel.transform, "CorkboardUI", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.855f), Vector2.zero, Vector2.zero);
            board.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.14f, 0.90f);
            _corkboardRect = board.GetComponent<RectTransform>();

            var hdr = CreateText(board.transform, "BoardHeader", "Tap analyzed evidence, then tap a suspect", 24, FontStyle.Bold, _accentAmber, TextAnchor.MiddleCenter);
            hdr.resizeTextForBestFit = true; hdr.resizeTextMinSize = 16; hdr.resizeTextMaxSize = 24;
            SetRect(hdr.rectTransform, new Vector2(0.02f, 0.92f), new Vector2(0.98f, 0.99f), Vector2.zero, Vector2.zero);

            // Columns container (Side-by-side in Landscape, Stacked vertically in Portrait)
            var colsObj = new GameObject("ColumnsContainer", typeof(RectTransform));
            colsObj.transform.SetParent(board.transform, false);
            _deductionColumnsRect = colsObj.GetComponent<RectTransform>();
            SetRect(_deductionColumnsRect, new Vector2(0.02f, 0.10f), new Vector2(0.98f, 0.91f), Vector2.zero, Vector2.zero);

            // Section 1: Evidence Cards Vertical ScrollRect
            var evSection = CreateGlassPanel(_deductionColumnsRect, "EvidenceSection", new Vector2(0f, 0f), new Vector2(0.47f, 1f), Vector2.zero, Vector2.zero);
            evSection.GetComponent<Image>().color = new Color(0.03f, 0.06f, 0.11f, 0.72f);
            _deductionEvSectionRect = evSection.GetComponent<RectTransform>();

            var evHdr = CreateText(evSection.transform, "EvHdr", "1. EVIDENCE", 19, FontStyle.Bold, _accentCyan, TextAnchor.MiddleLeft);
            evHdr.resizeTextForBestFit = true; evHdr.resizeTextMinSize = 14; evHdr.resizeTextMaxSize = 19;
            SetRect(evHdr.rectTransform, new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.99f), Vector2.zero, Vector2.zero);

            var evScrollHost = new GameObject("EvidenceScrollHost", typeof(RectTransform));
            evScrollHost.transform.SetParent(evSection.transform, false);
            SetRect(evScrollHost.GetComponent<RectTransform>(), new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.89f), Vector2.zero, Vector2.zero);
            _evidenceScrollRect = CreateVerticalScrollContainer(evScrollHost.transform, "EvidenceScroll", spacing: 10f, padLeft: 8, padRight: 8, padTop: 6, padBottom: 10, out RectTransform evContentRt);
            _evidenceCardList = evContentRt;

            // Section 2: Suspects & Accusation Cards Vertical ScrollRect
            var susSection = CreateGlassPanel(_deductionColumnsRect, "SuspectSection", new Vector2(0.49f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            susSection.GetComponent<Image>().color = new Color(0.03f, 0.06f, 0.11f, 0.72f);
            _deductionSusSectionRect = susSection.GetComponent<RectTransform>();

            var susHdr = CreateText(susSection.transform, "SusHdr", "2. SUSPECTS", 19, FontStyle.Bold, _accentAmber, TextAnchor.MiddleLeft);
            susHdr.resizeTextForBestFit = true; susHdr.resizeTextMinSize = 14; susHdr.resizeTextMaxSize = 19;
            SetRect(susHdr.rectTransform, new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.99f), Vector2.zero, Vector2.zero);

            var susScrollHost = new GameObject("SuspectScrollHost", typeof(RectTransform));
            susScrollHost.transform.SetParent(susSection.transform, false);
            SetRect(susScrollHost.GetComponent<RectTransform>(), new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.89f), Vector2.zero, Vector2.zero);
            _suspectScrollRect = CreateVerticalScrollContainer(susScrollHost.transform, "SuspectScroll", spacing: 12f, padLeft: 8, padRight: 8, padTop: 6, padBottom: 10, out RectTransform susContentRt);
            _suspectCardList = susContentRt;

            _deductionFeedbackText = CreateText(board.transform, "DeductionFeedback", "Tap an analyzed evidence card to start linking.", 20, FontStyle.Bold, _accentCyan, TextAnchor.MiddleCenter);
            _deductionFeedbackText.resizeTextForBestFit = true; _deductionFeedbackText.resizeTextMinSize = 15; _deductionFeedbackText.resizeTextMaxSize = 20;
            SetRect(_deductionFeedbackText.rectTransform, new Vector2(0.03f, 0.015f), new Vector2(0.97f, 0.095f), Vector2.zero, Vector2.zero);
        }

        private void ApplyResponsiveDeductionLayout()
        {
            if (_corkboardRect == null) return;

            bool isPortrait = Screen.height > Screen.width;
            // The panel lies in the safe area already, so it needs no insets of its own
            const float leftSafeInset = 0f, rightSafeInset = 0f, bottomSafeInset = 0f;
            float topClearance = GetBelowBanner(isPortrait);

            _corkboardRect.anchorMin = Vector2.zero;
            _corkboardRect.anchorMax = Vector2.one;
            _corkboardRect.offsetMin = new Vector2(leftSafeInset + (isPortrait ? 12f : 20f), bottomSafeInset + (isPortrait ? 12f : 16f));
            _corkboardRect.offsetMax = new Vector2(-(rightSafeInset + (isPortrait ? 12f : 20f)), -topClearance);

            if (_deductionEvSectionRect != null && _deductionSusSectionRect != null)
            {
                if (isPortrait)
                {
                    // Portrait: stack Evidence Cards (top 44%) over Suspects & Accusation (bottom 54%)
                    SetRect(_deductionEvSectionRect, new Vector2(0f, 0.56f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                    SetRect(_deductionSusSectionRect, new Vector2(0f, 0f), new Vector2(1f, 0.54f), Vector2.zero, Vector2.zero);
                }
                else
                {
                    // Landscape: side-by-side Evidence Cards (left 46%) and Suspects & Accusation (right 52%)
                    SetRect(_deductionEvSectionRect, new Vector2(0f, 0f), new Vector2(0.46f, 1f), Vector2.zero, Vector2.zero);
                    SetRect(_deductionSusSectionRect, new Vector2(0.48f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                }
            }

            if (_evidenceCardList is RectTransform evRt) LayoutRebuilder.ForceRebuildLayoutImmediate(evRt);
            if (_suspectCardList is RectTransform susRt) LayoutRebuilder.ForceRebuildLayoutImmediate(susRt);
        }

        private void RefreshDeductionBoard()
        {
            if (_evidenceCardList == null || _suspectCardList == null || GameStateManager.Instance?.activeCase == null) return;

            float prevEvScroll = _evidenceScrollRect != null ? _evidenceScrollRect.verticalNormalizedPosition : 1f;
            float prevSusScroll = _suspectScrollRect != null ? _suspectScrollRect.verticalNormalizedPosition : 1f;

            foreach (Transform child in _evidenceCardList) Destroy(child.gameObject);
            foreach (Transform child in _suspectCardList) Destroy(child.gameObject);

            var activeCase = GameStateManager.Instance.activeCase;
            string selectedEvId = DeductionBoardController.Instance != null ? DeductionBoardController.Instance.selectedEvidenceId : null;

            foreach (var ev in activeCase.evidenceItems)
            {
                bool isSelected = !string.IsNullOrEmpty(selectedEvId) && selectedEvId == ev.evidenceId;
                string status = isSelected
                    ? "[SELECTED — TAP A SUSPECT]"
                    : (ev.isAnalyzed ? "[ANALYZED]" : (ev.isCollected ? "[TAGGED — RUN LAB]" : "[NOT COLLECTED]"));
                Color bg = isSelected
                    ? new Color(0.10f, 0.44f, 0.58f, 1f)
                    : (ev.isAnalyzed ? new Color(0.08f, 0.28f, 0.24f, 0.96f) : new Color(0.14f, 0.16f, 0.22f, 0.92f));
                Color titleColor = isSelected ? _accentAmber : Color.white;

                var evBtn = CreateButton(
                    _evidenceCardList,
                    $"EvCard_{ev.evidenceId}",
                    $"{ev.title} {status}\n{(ev.isAnalyzed ? ev.labResultSummary : ev.description)}",
                    bg,
                    titleColor,
                    () => DeductionBoardController.Instance?.SelectEvidenceCard(ev.evidenceId),
                    20);
                var evTxt = evBtn.GetComponentInChildren<Text>();
                if (evTxt != null)
                {
                    evTxt.alignment = TextAnchor.MiddleLeft;
                    evTxt.lineSpacing = 1.15f;
                    evTxt.resizeTextForBestFit = true;
                    evTxt.resizeTextMinSize = 15;
                    evTxt.resizeTextMaxSize = 20;
                    SetRect(evTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 10f), new Vector2(-16f, -10f));
                }
                AddLayoutElement(evBtn.gameObject, minHeight: 104f, preferredHeight: 112f);
            }

            foreach (var sus in activeCase.suspects)
            {
                int linkCount = DeductionBoardController.Instance != null ? DeductionBoardController.Instance.GetValidLinksForSuspect(sus.suspectId) : 0;
                var card = CreateGlassPanel(_suspectCardList, $"SusCard_{sus.suspectId}", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, amberBorder: sus.alibiBroken);
                card.GetComponent<Image>().color = sus.alibiBroken
                    ? new Color(0.16f, 0.10f, 0.14f, 0.96f)
                    : new Color(0.07f, 0.12f, 0.20f, 0.95f);
                AddLayoutElement(card, minHeight: 168f, preferredHeight: 176f);

                string alibiStatus = sus.alibiBroken ? "ALIBI BROKEN!" : $"Alibi: {sus.alibiTime}";
                string motiveInfo = InterrogationController.Instance != null
                    ? InterrogationController.Instance.GetUncoveredMotivesSummary(sus.suspectId)
                    : string.Empty;
                string cardBody = string.IsNullOrEmpty(motiveInfo)
                    ? $"{sus.fullName} ({sus.role})\n{alibiStatus}  |  Verified Links: {linkCount}\n\"{sus.alibiStatement}\""
                    : $"{sus.fullName} ({sus.role})\n{alibiStatus}  |  Verified Links: {linkCount}\n{motiveInfo}";

                var linkBtn = CreateButton(card.transform, "LinkBtn", cardBody, new Color(0.13f, 0.19f, 0.30f, 0.96f), Color.white, () => DeductionBoardController.Instance?.ConnectToSuspect(sus.suspectId), 19);
                var linkTxt = linkBtn.GetComponentInChildren<Text>();
                if (linkTxt != null)
                {
                    linkTxt.alignment = TextAnchor.UpperLeft;
                    linkTxt.lineSpacing = 1.15f;
                    linkTxt.resizeTextForBestFit = true;
                    linkTxt.resizeTextMinSize = 15;
                    linkTxt.resizeTextMaxSize = 19;
                    SetRect(linkTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 10f), new Vector2(-14f, -10f));
                }
                SetRect(linkBtn.GetComponent<RectTransform>(), new Vector2(0.02f, 0.08f), new Vector2(0.70f, 0.92f), Vector2.zero, Vector2.zero);

                bool armed = _accuseArmedId == sus.suspectId;
                var accuseBtn = CreateButton(card.transform, "AccuseBtn", armed ? "TAP AGAIN\nTO ACCUSE" : "ACCUSE", armed ? new Color(0.86f, 0.40f, 0.08f, 1f) : new Color(0.62f, 0.13f, 0.18f, 0.98f), Color.white, () =>
                {
                    if (_accuseArmedId == sus.suspectId)
                    {
                        _accuseArmedId = null;
                        DeductionBoardController.Instance?.AccuseSuspect(sus.suspectId);
                    }
                    else
                    {
                        _accuseArmedId = sus.suspectId; // a wrong accusation costs points, so one tap is not enough
                    }
                    RefreshDeductionBoard();
                }, 22);
                SetRect(accuseBtn.GetComponent<RectTransform>(), new Vector2(0.72f, 0.12f), new Vector2(0.98f, 0.88f), Vector2.zero, Vector2.zero);
            }

            if (_evidenceCardList is RectTransform evContentRt) LayoutRebuilder.ForceRebuildLayoutImmediate(evContentRt);
            if (_suspectCardList is RectTransform susContentRt) LayoutRebuilder.ForceRebuildLayoutImmediate(susContentRt);
            if (_evidenceScrollRect != null) _evidenceScrollRect.verticalNormalizedPosition = Mathf.Clamp01(prevEvScroll);
            if (_suspectScrollRect != null) _suspectScrollRect.verticalNormalizedPosition = Mathf.Clamp01(prevSusScroll);
        }

        private void BuildFormulaHandbookModal()
        {
            _handbookModal = CreateGlassPanel(_hudRoot, "FormulaHandbookModal", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), Vector2.zero, Vector2.zero);
            var modalImg = _handbookModal.GetComponent<Image>();
            modalImg.color = new Color(0.04f, 0.07f, 0.12f, 1f);
            modalImg.raycastTarget = true;
            _handbookModalRect = _handbookModal.GetComponent<RectTransform>();

            var popupAnim = AttachPopupAnimator(_handbookModal, withBackdrop: true);
            _handbookBackdrop = popupAnim.backdropOverlay;

            // 1. Top Header (Title + Compact Subtitle + Top-Right "✕" Close Button)
            var headerObj = new GameObject("ManualHeader", typeof(RectTransform));
            headerObj.transform.SetParent(_handbookModal.transform, false);
            _manualHeaderRect = headerObj.GetComponent<RectTransform>();

            _manualHeaderTitleText = CreateText(headerObj.transform, "Title", "STEM LAB MANUAL & EXAM COACH", 32, FontStyle.Bold, _accentCyan, TextAnchor.MiddleLeft);
            _manualHeaderTitleText.resizeTextForBestFit = true;
            _manualHeaderTitleText.resizeTextMinSize = 20;
            _manualHeaderTitleText.resizeTextMaxSize = 32;
            SetRect(_manualHeaderTitleText.rectTransform, new Vector2(0f, 0.42f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(-90f, 0f));

            _manualHeaderSubtitleText = CreateText(headerObj.transform, "Subtitle", "CBSE / NCERT / AP", 21, FontStyle.Bold, _accentAmber, TextAnchor.MiddleLeft);
            _manualHeaderSubtitleText.resizeTextForBestFit = false;
            SetRect(_manualHeaderSubtitleText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.44f), new Vector2(0f, 0f), new Vector2(-90f, 0f));

            var closeXBtn = CreateButton(headerObj.transform, "CloseXBtn", "✕", new Color(0.30f, 0.13f, 0.18f, 0.96f), Color.white, () => CloseModal(_handbookModal), 30);
            var closeXLabel = closeXBtn.GetComponentInChildren<Text>();
            if (closeXLabel != null)
            {
                closeXLabel.resizeTextForBestFit = false;
                closeXLabel.fontSize = 30;
            }
            _manualCloseXRect = closeXBtn.GetComponent<RectTransform>();
            _manualCloseXRect.anchorMin = new Vector2(1f, 0.5f);
            _manualCloseXRect.anchorMax = new Vector2(1f, 0.5f);
            _manualCloseXRect.pivot = new Vector2(1f, 0.5f);
            _manualCloseXRect.anchoredPosition = Vector2.zero;
            _manualCloseXRect.sizeDelta = new Vector2(72f, 72f);

            // 2. Row 2: Horizontal ScrollRect for Category Tabs (single-line pill buttons)
            _manualTabsScrollRect = CreateManualScrollView(_handbookModal.transform, "ManualTabsScroll", horizontal: true, vertical: false, out _manualTabsContentRect);
            _manualTabsScrollRectTransform = _manualTabsScrollRect.GetComponent<RectTransform>();
            var tabsHlg = _manualTabsContentRect.GetComponent<HorizontalLayoutGroup>();
            tabsHlg.spacing = 14f;
            tabsHlg.padding = new RectOffset(2, 10, 4, 4);

            string[] tabNames = { "CHEMISTRY", "BIOLOGY", "PHYSICS & MATH", "EXAM COACH" };
            _manualTabButtons = new Button[4];
            _manualTabLabels = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var tabBtn = CreateManualPillButton(_manualTabsContentRect, $"ManualTab_{i}", tabNames[i], new Color(0.10f, 0.18f, 0.28f, 0.96f), Color.white, () => SelectManualTab(idx), 23, isTabButton: true, minWidth: 165f, horizontalPad: 64f);
                _manualTabButtons[i] = tabBtn;
                _manualTabLabels[i] = tabBtn.GetComponentInChildren<Text>();
            }

            // 3. Row 3 (Portrait Only): Horizontal ScrollRect for Topic Pills
            _manualPortraitTopicsScrollRect = CreateManualScrollView(_handbookModal.transform, "ManualPortraitTopicsScroll", horizontal: true, vertical: false, out _manualPortraitTopicContentRect);
            _manualPortraitTopicsRow = _manualPortraitTopicsScrollRect.gameObject;
            _manualPortraitTopicsRowRect = _manualPortraitTopicsScrollRect.GetComponent<RectTransform>();
            var pTopicHlg = _manualPortraitTopicContentRect.GetComponent<HorizontalLayoutGroup>();
            pTopicHlg.spacing = 12f;
            pTopicHlg.padding = new RectOffset(2, 10, 4, 4);
            _manualPortraitTopicList = _manualPortraitTopicContentRect;

            // 4. Main Browse Container (Portrait: full-width vertical ScrollRect | Landscape: 2-column scrollable topic list + scrollable detail area)
            _manualBrowseContainer = new GameObject("ManualBrowseContainer", typeof(RectTransform));
            _manualBrowseContainer.transform.SetParent(_handbookModal.transform, false);
            _manualBrowseRect = _manualBrowseContainer.GetComponent<RectTransform>();

            // 4a. Landscape Left Topic Column (Scrollable)
            _manualLandscapeTopicCol = CreateGlassPanel(_manualBrowseContainer.transform, "TopicListCol", new Vector2(0f, 0f), new Vector2(0.33f, 1f), Vector2.zero, Vector2.zero);
            _manualLandscapeTopicCol.GetComponent<Image>().color = new Color(0.05f, 0.09f, 0.16f, 0.94f);
            _manualLandscapeTopicColRect = _manualLandscapeTopicCol.GetComponent<RectTransform>();

            _manualLandscapeTopicScrollRect = CreateManualScrollView(_manualLandscapeTopicCol.transform, "TopicListScroll", horizontal: false, vertical: true, out _manualLandscapeTopicContentRect);
            SetRect(_manualLandscapeTopicScrollRect.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-10f, -10f));
            var lTopicVlg = _manualLandscapeTopicContentRect.GetComponent<VerticalLayoutGroup>();
            lTopicVlg.spacing = 12f;
            lTopicVlg.padding = new RectOffset(6, 6, 8, 12);
            _manualLandscapeTopicList = _manualLandscapeTopicContentRect;

            // 4b. Detail Card with Vertical ScrollRect + ContentSizeFitter
            var detailCard = CreateGlassPanel(_manualBrowseContainer.transform, "TopicDetailCard", new Vector2(0.33f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            detailCard.GetComponent<Image>().color = new Color(0.05f, 0.09f, 0.16f, 0.95f);
            _manualDetailCardRect = detailCard.GetComponent<RectTransform>();

            _manualDetailScrollRect = CreateManualScrollView(detailCard.transform, "DetailScroll", horizontal: false, vertical: true, out _manualDetailContentRect);
            SetRect(_manualDetailScrollRect.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(14f, 14f), new Vector2(-14f, -14f));
            var detailVlg = _manualDetailContentRect.GetComponent<VerticalLayoutGroup>();
            detailVlg.spacing = 20f;
            detailVlg.padding = new RectOffset(14, 14, 14, 28);

            _manualCurriculumText = CreateScrollableText(_manualDetailContentRect, "CurriculumTag", "", 22, FontStyle.Bold, _accentAmber, 1.15f);
            _manualTopicTitleText = CreateScrollableText(_manualDetailContentRect, "TopicTitle", "", 34, FontStyle.Bold, Color.white, 1.12f);

            // Formula Card (auto-sizes vertically via VerticalLayoutGroup)
            var formulaBox = CreateGlassPanel(_manualDetailContentRect, "FormulaBox", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, amberBorder: false);
            formulaBox.GetComponent<Image>().color = new Color(0.04f, 0.16f, 0.25f, 0.96f);
            var formulaVlg = formulaBox.AddComponent<VerticalLayoutGroup>();
            formulaVlg.padding = new RectOffset(22, 22, 18, 18);
            formulaVlg.spacing = 8f;
            formulaVlg.childControlWidth = true;
            formulaVlg.childControlHeight = true;
            formulaVlg.childForceExpandWidth = true;
            formulaVlg.childForceExpandHeight = false;

            _manualFormulaHeaderText = CreateScrollableText(formulaBox.transform, "FormulaHeader", "KEY FORMULA / EQUATION", 18, FontStyle.Bold, new Color(0.55f, 0.88f, 0.98f), 1.1f);
            _manualFormulaText = CreateScrollableText(formulaBox.transform, "FormulaText", "", 26, FontStyle.Bold, _accentCyan, 1.22f);

            // Readable Explanation Body
            _manualExplanationText = CreateScrollableText(_manualDetailContentRect, "ExplanationText", "", 25, FontStyle.Normal, new Color(0.92f, 0.96f, 1f), 1.28f);

            // Exam Tip Callout Box (auto-sizes vertically via VerticalLayoutGroup)
            var tipBox = CreateGlassPanel(_manualDetailContentRect, "ExamTipBox", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, amberBorder: true);
            tipBox.GetComponent<Image>().color = new Color(0.18f, 0.14f, 0.04f, 0.94f);
            var tipVlg = tipBox.AddComponent<VerticalLayoutGroup>();
            tipVlg.padding = new RectOffset(22, 22, 18, 18);
            tipVlg.spacing = 8f;
            tipVlg.childControlWidth = true;
            tipVlg.childControlHeight = true;
            tipVlg.childForceExpandWidth = true;
            tipVlg.childForceExpandHeight = false;

            _manualExamTipHeaderText = CreateScrollableText(tipBox.transform, "ExamTipHeader", "AP / CBSE EXAM TIP", 18, FontStyle.Bold, _accentAmber, 1.1f);
            _manualExamTipText = CreateScrollableText(tipBox.transform, "ExamTipText", "", 23, FontStyle.Italic, new Color(1f, 0.94f, 0.72f), 1.24f);

            // 5. Interactive Exam Coach Drill Container (Vertical ScrollRect so long questions/options/feedback never clip)
            _manualCoachContainer = CreateGlassPanel(_handbookModal.transform, "ManualCoachContainer", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _manualCoachContainer.GetComponent<Image>().color = new Color(0.05f, 0.09f, 0.16f, 0.95f);
            _manualCoachRect = _manualCoachContainer.GetComponent<RectTransform>();

            _manualCoachScrollRect = CreateManualScrollView(_manualCoachContainer.transform, "CoachScroll", horizontal: false, vertical: true, out _manualCoachContentRect);
            SetRect(_manualCoachScrollRect.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(14f, 14f), new Vector2(-14f, -14f));
            var coachVlg = _manualCoachContentRect.GetComponent<VerticalLayoutGroup>();
            coachVlg.spacing = 16f;
            coachVlg.padding = new RectOffset(14, 14, 14, 28);

            _coachHeaderText = CreateScrollableText(_manualCoachContentRect, "CoachHdr", "", 21, FontStyle.Bold, _accentAmber, 1.15f);
            _coachQuestionText = CreateScrollableText(_manualCoachContentRect, "CoachQ", "", 27, FontStyle.Bold, Color.white, 1.20f);

            _coachOptionButtons = new Button[4];
            _coachOptionLabels = new Text[4];
            _coachOptionLayouts = new LayoutElement[4];
            for (int i = 0; i < 4; i++)
            {
                int optIdx = i;
                var optBtn = CreateButton(_manualCoachContentRect, $"CoachOpt_{i}", "", new Color(0.11f, 0.19f, 0.30f, 0.96f), Color.white, () => AnswerCoachQuestion(optIdx), 22);
                var optLe = optBtn.gameObject.AddComponent<LayoutElement>();
                optLe.minHeight = 76f;
                optLe.preferredHeight = 76f;
                _coachOptionButtons[i] = optBtn;
                _coachOptionLayouts[i] = optLe;
                _coachOptionLabels[i] = optBtn.GetComponentInChildren<Text>();
                if (_coachOptionLabels[i] != null)
                {
                    _coachOptionLabels[i].alignment = TextAnchor.MiddleLeft;
                    _coachOptionLabels[i].resizeTextForBestFit = false;
                    _coachOptionLabels[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                    _coachOptionLabels[i].verticalOverflow = VerticalWrapMode.Overflow;
                    SetRect(_coachOptionLabels[i].rectTransform, Vector2.zero, Vector2.one, new Vector2(20f, 10f), new Vector2(-20f, -10f));
                }
            }

            var feedbackBox = CreateGlassPanel(_manualCoachContentRect, "CoachFeedbackBox", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, amberBorder: false);
            feedbackBox.GetComponent<Image>().color = new Color(0.04f, 0.14f, 0.22f, 0.94f);
            var fbVlg = feedbackBox.AddComponent<VerticalLayoutGroup>();
            fbVlg.padding = new RectOffset(20, 20, 16, 16);
            fbVlg.childControlWidth = true;
            fbVlg.childControlHeight = true;
            fbVlg.childForceExpandWidth = true;
            fbVlg.childForceExpandHeight = false;
            _coachFeedbackText = CreateScrollableText(feedbackBox.transform, "CoachFeedback", "Select an answer above to check your CBSE / AP exam readiness.", 22, FontStyle.Normal, _accentCyan, 1.22f);

            var navRow = new GameObject("CoachNavRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            navRow.transform.SetParent(_manualCoachContentRect, false);
            var navHlg = navRow.GetComponent<HorizontalLayoutGroup>();
            navHlg.spacing = 16f;
            navHlg.childControlWidth = true;
            navHlg.childControlHeight = true;
            navHlg.childForceExpandWidth = true;
            navHlg.childForceExpandHeight = true;
            _coachNavRowLayout = navRow.AddComponent<LayoutElement>();
            _coachNavRowLayout.minHeight = 68f;
            _coachNavRowLayout.preferredHeight = 68f;

            var prevBtn = CreateButton(navRow.transform, "PrevQ", "< PREV QUESTION", new Color(0.18f, 0.24f, 0.34f), Color.white, () => StepCoachQuestion(-1), 22);
            var prevLbl = prevBtn.GetComponentInChildren<Text>();
            if (prevLbl != null) { prevLbl.resizeTextForBestFit = true; prevLbl.resizeTextMinSize = 18; prevLbl.resizeTextMaxSize = 23; }

            var nextBtn = CreateButton(navRow.transform, "NextQ", "NEXT QUESTION >", new Color(0.12f, 0.42f, 0.48f), Color.white, () => StepCoachQuestion(1), 22);
            var nextLbl = nextBtn.GetComponentInChildren<Text>();
            if (nextLbl != null) { nextLbl.resizeTextForBestFit = true; nextLbl.resizeTextMinSize = 18; nextLbl.resizeTextMaxSize = 23; }

            // 6. Fixed Footer ("CLOSE LAB MANUAL" anchored above bottom Safe Area)
            var closeBtn = CreateButton(_handbookModal.transform, "CloseBtn", "CLOSE LAB MANUAL", new Color(0.16f, 0.32f, 0.44f, 0.98f), Color.white, () => CloseModal(_handbookModal), 24);
            _manualFooterBtnRect = closeBtn.GetComponent<RectTransform>();
            _manualFooterBtnLabel = closeBtn.GetComponentInChildren<Text>();
            if (_manualFooterBtnLabel != null) _manualFooterBtnLabel.resizeTextForBestFit = false;

            ApplyManualResponsiveLayout(forceRebuild: false);
            SelectManualTab(0);
            _handbookModal.SetActive(false);
        }

        private ScrollRect CreateManualScrollView(Transform parent, string name, bool horizontal, bool vertical, out RectTransform contentRect)
        {
            var scrollGo = new GameObject(name, typeof(RectTransform), typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);
            var scroll = scrollGo.GetComponent<ScrollRect>();
            scroll.horizontal = horizontal;
            scroll.vertical = vertical;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.1f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.135f;
            scroll.scrollSensitivity = 35f;

            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var viewportRt = viewportGo.GetComponent<RectTransform>();
            SetRect(viewportRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var viewportImg = viewportGo.GetComponent<Image>();
            viewportImg.color = Color.clear;
            viewportImg.raycastTarget = true;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);
            contentRect = contentGo.GetComponent<RectTransform>();
            var csf = contentGo.GetComponent<ContentSizeFitter>();

            if (horizontal && !vertical)
            {
                contentRect.anchorMin = new Vector2(0f, 0f);
                contentRect.anchorMax = new Vector2(0f, 1f);
                contentRect.pivot = new Vector2(0f, 0.5f);
                contentRect.anchoredPosition = Vector2.zero;
                contentRect.sizeDelta = Vector2.zero;

                var hlg = contentGo.AddComponent<HorizontalLayoutGroup>();
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = true;

                csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
            }
            else
            {
                contentRect.anchorMin = new Vector2(0f, 1f);
                contentRect.anchorMax = new Vector2(1f, 1f);
                contentRect.pivot = new Vector2(0.5f, 1f);
                contentRect.anchoredPosition = Vector2.zero;
                contentRect.sizeDelta = Vector2.zero;

                var vlg = contentGo.AddComponent<VerticalLayoutGroup>();
                vlg.childAlignment = TextAnchor.UpperLeft;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            scroll.viewport = viewportRt;
            scroll.content = contentRect;
            return scroll;
        }

        private Text CreateScrollableText(Transform parent, string name, string content, int fontSize, FontStyle style, Color color, float lineSpacing)
        {
            var txt = CreateText(parent, name, content, fontSize, style, color, TextAnchor.UpperLeft);
            txt.resizeTextForBestFit = false;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.lineSpacing = lineSpacing;
            return txt;
        }

        private Button CreateManualPillButton(Transform parent, string name, string label, Color bgColor, Color textColor, UnityEngine.Events.UnityAction onClick, int fontSize, bool isTabButton, float minWidth, float horizontalPad)
        {
            var btn = CreateButton(parent, name, label, bgColor, textColor, onClick, fontSize, isTabButton: isTabButton);
            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = ProceduralUITextures.GetPillBadgeSprite();
                img.type = Image.Type.Sliced;
            }

            var txt = btn.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.resizeTextForBestFit = false;
                txt.fontSize = fontSize;
                txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                txt.verticalOverflow = VerticalWrapMode.Overflow;
                txt.alignment = TextAnchor.MiddleCenter;
                SetRect(txt.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            }

            var le = btn.gameObject.AddComponent<LayoutElement>();
            float width = txt != null ? Mathf.Max(minWidth, Mathf.Ceil(txt.preferredWidth) + horizontalPad) : minWidth;
            le.minWidth = width;
            le.preferredWidth = width;
            le.flexibleWidth = 0f;
            return btn;
        }

        private void ApplyManualResponsiveLayout(bool forceRebuild)
        {
            if (_handbookModalRect == null) return;

            int sw = Mathf.Max(1, Screen.width);
            int sh = Mathf.Max(1, Screen.height);
            Rect safe = Screen.safeArea;
            _lastManualScreenSize = new Vector2Int(sw, sh);
            _lastManualSafeArea = safe;

            bool isPortrait = sh > sw;
            _isManualPortrait = isPortrait;

            // The parent lies in the safe area already, so only outer margins (dimmed backdrop remains full-screen behind it)
            float outerX = isPortrait ? 16f : 44f;
            float outerY = isPortrait ? 18f : 26f;
            SetRect(_handbookModalRect, Vector2.zero, Vector2.one, new Vector2(outerX, outerY), new Vector2(-outerX, -outerY));

            float padX = isPortrait ? 18f : 28f;
            float topPad = isPortrait ? 13f : 14f;
            float headerH = isPortrait ? 83f : 86f;
            float gap = isPortrait ? 10f : 12f;
            float tabsH = isPortrait ? 61f : 64f;
            float topicRowH = 60f;
            float footerH = isPortrait ? 66f : 64f;
            float botPad = isPortrait ? 14f : 14f;

            // Top Header
            if (_manualHeaderRect != null)
            {
                SetRect(_manualHeaderRect, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(padX, -(topPad + headerH)),
                    new Vector2(-padX, -topPad));
            }
            if (_manualHeaderTitleText != null)
            {
                _manualHeaderTitleText.resizeTextMaxSize = isPortrait ? 26 : 30;
                _manualHeaderTitleText.resizeTextMinSize = isPortrait ? 18 : 22;
                _manualHeaderTitleText.fontSize = isPortrait ? 26 : 30;
                SetRect(_manualHeaderTitleText.rectTransform, new Vector2(0f, 0.42f), new Vector2(1f, 1f),
                    Vector2.zero, new Vector2(isPortrait ? -70f : -78f, 0f));
            }
            if (_manualHeaderSubtitleText != null)
            {
                _manualHeaderSubtitleText.fontSize = isPortrait ? 17 : 19;
                SetRect(_manualHeaderSubtitleText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.44f),
                    Vector2.zero, new Vector2(isPortrait ? -70f : -78f, 0f));
            }
            if (_manualCloseXRect != null)
            {
                float closeSz = isPortrait ? 58f : 62f;
                _manualCloseXRect.sizeDelta = new Vector2(closeSz, closeSz);
            }

            // Row 2: Category Tabs Horizontal ScrollRect
            float tabsTop = topPad + headerH + gap;
            if (_manualTabsScrollRectTransform != null)
            {
                SetRect(_manualTabsScrollRectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(padX, -(tabsTop + tabsH)),
                    new Vector2(-padX, -tabsTop));
            }

            int tabFont = isPortrait ? 17 : 21;
            if (_manualTabButtons != null && _manualTabLabels != null)
            {
                for (int i = 0; i < _manualTabButtons.Length; i++)
                {
                    if (_manualTabButtons[i] == null || _manualTabLabels[i] == null) continue;
                    _manualTabLabels[i].fontSize = tabFont;
                    var le = _manualTabButtons[i].GetComponent<LayoutElement>();
                    if (le != null)
                    {
                        float w = isPortrait
                            ? (_handbookModalRect.rect.width - 2f * padX - 12f - 3f * 14f) / 4f // all four fit
                            : Mathf.Max(165f, Mathf.Ceil(_manualTabLabels[i].preferredWidth) + 60f);
                        le.minWidth = w;
                        le.preferredWidth = w;
                    }
                }
            }

            // Row 3: Portrait Topic Pills Horizontal ScrollRect (only in Portrait + Subject tabs)
            bool isCoach = _activeManualTab == 3;
            bool showPortraitTopicRow = isPortrait && !isCoach;
            if (_manualPortraitTopicsRow != null)
                _manualPortraitTopicsRow.SetActive(showPortraitTopicRow);

            float topicRowTop = tabsTop + tabsH + gap;
            if (_manualPortraitTopicsRowRect != null)
            {
                SetRect(_manualPortraitTopicsRowRect, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(padX, -(topicRowTop + topicRowH)),
                    new Vector2(-padX, -topicRowTop));
            }

            // Main Body Vertical Bounds
            float browseTop = showPortraitTopicRow ? (topicRowTop + topicRowH + gap) : (tabsTop + tabsH + gap);
            float coachTop = tabsTop + tabsH + gap;
            float bodyBottom = botPad + footerH + gap;

            if (_manualBrowseRect != null)
            {
                SetRect(_manualBrowseRect, Vector2.zero, Vector2.one,
                    new Vector2(padX, bodyBottom),
                    new Vector2(-padX, -browseTop));
            }
            if (_manualCoachRect != null)
            {
                SetRect(_manualCoachRect, Vector2.zero, Vector2.one,
                    new Vector2(padX, bodyBottom),
                    new Vector2(-padX, -coachTop));
            }

            // Browse Columns: Portrait = Single-Column Full-Width | Landscape = 2-Column (Left Topic List + Right Detail)
            if (_manualLandscapeTopicCol != null)
                _manualLandscapeTopicCol.SetActive(!isPortrait);

            if (_manualLandscapeTopicColRect != null)
            {
                SetRect(_manualLandscapeTopicColRect, new Vector2(0f, 0f), new Vector2(0.33f, 1f),
                    Vector2.zero, new Vector2(-10f, 0f));
            }
            if (_manualDetailCardRect != null)
            {
                if (isPortrait)
                {
                    SetRect(_manualDetailCardRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                }
                else
                {
                    SetRect(_manualDetailCardRect, new Vector2(0.33f, 0f), new Vector2(1f, 1f),
                        new Vector2(10f, 0f), Vector2.zero);
                }
            }

            // Typography tuned for crystal-clear mobile readability in both Portrait & Landscape
            if (_manualCurriculumText != null) _manualCurriculumText.fontSize = isPortrait ? 18 : 20;
            if (_manualTopicTitleText != null) _manualTopicTitleText.fontSize = isPortrait ? 29 : 32;
            if (_manualFormulaHeaderText != null) _manualFormulaHeaderText.fontSize = isPortrait ? 14 : 17;
            if (_manualFormulaText != null) _manualFormulaText.fontSize = isPortrait ? 22 : 24;
            if (_manualExplanationText != null) _manualExplanationText.fontSize = isPortrait ? 21 : 23;
            if (_manualExamTipHeaderText != null) _manualExamTipHeaderText.fontSize = isPortrait ? 14 : 17;
            if (_manualExamTipText != null) _manualExamTipText.fontSize = isPortrait ? 19 : 22;

            if (_coachHeaderText != null) _coachHeaderText.fontSize = isPortrait ? 18 : 20;
            if (_coachQuestionText != null) _coachQuestionText.fontSize = isPortrait ? 23 : 26;
            if (_coachFeedbackText != null) _coachFeedbackText.fontSize = isPortrait ? 19 : 21;
            if (_coachOptionLabels != null && _coachOptionLayouts != null)
            {
                for (int i = 0; i < _coachOptionLabels.Length; i++)
                {
                    if (_coachOptionLabels[i] != null) _coachOptionLabels[i].fontSize = isPortrait ? 18 : 21;
                    if (_coachOptionLayouts[i] != null)
                    {
                        float h = isPortrait ? 74f : 72f;
                        _coachOptionLayouts[i].minHeight = h;
                        _coachOptionLayouts[i].preferredHeight = h;
                    }
                }
            }
            if (_coachNavRowLayout != null)
            {
                float navH = isPortrait ? 62f : 64f;
                _coachNavRowLayout.minHeight = navH;
                _coachNavRowLayout.preferredHeight = navH;
            }

            // Refresh Portrait topic pill widths in case orientation/DPI changed
            if (_manualPortraitTopicList != null && showPortraitTopicRow)
            {
                for (int i = 0; i < _manualPortraitTopicList.childCount; i++)
                {
                    var child = _manualPortraitTopicList.GetChild(i);
                    if (!child.gameObject.activeSelf) continue;
                    var lbl = child.GetComponentInChildren<Text>();
                    var le = child.GetComponent<LayoutElement>();
                    if (lbl != null && le != null)
                    {
                        lbl.fontSize = 19;
                        float w = Mathf.Max(150f, Mathf.Ceil(lbl.preferredWidth) + 56f);
                        le.minWidth = w;
                        le.preferredWidth = w;
                    }
                }
            }

            // Footer: Full-width in Portrait, centered wide button in Landscape, anchored above bottom Safe Area
            if (_manualFooterBtnRect != null)
            {
                if (isPortrait)
                {
                    SetRect(_manualFooterBtnRect, new Vector2(0f, 0f), new Vector2(1f, 0f),
                        new Vector2(padX, botPad),
                        new Vector2(-padX, botPad + footerH));
                }
                else
                {
                    SetRect(_manualFooterBtnRect, new Vector2(0.32f, 0f), new Vector2(0.68f, 0f),
                        new Vector2(0f, botPad),
                        new Vector2(0f, botPad + footerH));
                }
            }
            if (_manualFooterBtnLabel != null)
                _manualFooterBtnLabel.fontSize = isPortrait ? 21 : 22;

            if (forceRebuild)
            {
                RebuildManualLayouts();
            }
        }

        private void RebuildManualLayouts(bool resetDetailScroll = false, bool resetCoachScroll = false, bool resetTopicScroll = false)
        {
            Canvas.ForceUpdateCanvases();
            if (_manualTabsContentRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(_manualTabsContentRect);
            if (_manualPortraitTopicContentRect != null && _manualPortraitTopicsRow != null && _manualPortraitTopicsRow.activeInHierarchy)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_manualPortraitTopicContentRect);
            if (_manualLandscapeTopicContentRect != null && _manualLandscapeTopicCol != null && _manualLandscapeTopicCol.activeInHierarchy)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_manualLandscapeTopicContentRect);
            if (_manualDetailContentRect != null && _manualBrowseContainer != null && _manualBrowseContainer.activeInHierarchy)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_manualDetailContentRect);
                for (int i = 0; i < _manualDetailContentRect.childCount; i++)
                {
                    var childRt = _manualDetailContentRect.GetChild(i) as RectTransform;
                    if (childRt != null && childRt.GetComponent<LayoutGroup>() != null)
                        LayoutRebuilder.ForceRebuildLayoutImmediate(childRt);
                }
                LayoutRebuilder.ForceRebuildLayoutImmediate(_manualDetailContentRect);
            }
            if (_manualCoachContentRect != null && _manualCoachContainer != null && _manualCoachContainer.activeInHierarchy)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_manualCoachContentRect);
                for (int i = 0; i < _manualCoachContentRect.childCount; i++)
                {
                    var childRt = _manualCoachContentRect.GetChild(i) as RectTransform;
                    if (childRt != null && childRt.GetComponent<LayoutGroup>() != null)
                        LayoutRebuilder.ForceRebuildLayoutImmediate(childRt);
                }
                LayoutRebuilder.ForceRebuildLayoutImmediate(_manualCoachContentRect);
            }

            if (resetTopicScroll)
            {
                if (_manualPortraitTopicsScrollRect != null) _manualPortraitTopicsScrollRect.horizontalNormalizedPosition = 0f;
                if (_manualLandscapeTopicScrollRect != null) _manualLandscapeTopicScrollRect.verticalNormalizedPosition = 1f;
            }
            if (resetDetailScroll && _manualDetailScrollRect != null)
                _manualDetailScrollRect.verticalNormalizedPosition = 1f;
            if (resetCoachScroll && _manualCoachScrollRect != null)
                _manualCoachScrollRect.verticalNormalizedPosition = 1f;
        }

        private void SelectManualTab(int tabIndex)
        {
            _activeManualTab = tabIndex;
            _selectedTopicIndex = 0;

            if (_manualTabButtons != null)
            {
                for (int i = 0; i < _manualTabButtons.Length; i++)
                {
                    if (_manualTabButtons[i] == null) continue;
                    var img = _manualTabButtons[i].GetComponent<Image>();
                    if (img != null)
                        img.color = (i == tabIndex) ? new Color(0.08f, 0.50f, 0.62f, 1f) : new Color(0.10f, 0.18f, 0.28f, 0.96f);
                }
            }

            bool isCoach = tabIndex == 3;
            if (_manualBrowseContainer != null) _manualBrowseContainer.SetActive(!isCoach);
            if (_manualCoachContainer != null) _manualCoachContainer.SetActive(isCoach);

            ApplyManualResponsiveLayout(forceRebuild: false);

            if (isCoach)
            {
                RefreshCoachQuestion();
                return;
            }

            StemSubject subject = tabIndex switch
            {
                0 => StemSubject.Chemistry,
                1 => StemSubject.Biology,
                _ => StemSubject.PhysicsMath
            };
            PopulateManualTopics(subject, resetTopicScroll: true);
        }

        private void PopulateManualTopics(StemSubject subject, bool resetTopicScroll = false)
        {
            if (_manualPortraitTopicList != null)
            {
                for (int i = _manualPortraitTopicList.childCount - 1; i >= 0; i--)
                {
                    var child = _manualPortraitTopicList.GetChild(i);
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }
            if (_manualLandscapeTopicList != null)
            {
                for (int i = _manualLandscapeTopicList.childCount - 1; i >= 0; i--)
                {
                    var child = _manualLandscapeTopicList.GetChild(i);
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }

            var entries = StemCurriculumData.GetManualEntries(subject);
            for (int i = 0; i < entries.Count; i++)
            {
                int idx = i;
                var entry = entries[i];
                bool isSelected = i == _selectedTopicIndex;
                Color bg = isSelected ? new Color(0.10f, 0.46f, 0.58f, 1f) : new Color(0.12f, 0.19f, 0.29f, 0.94f);
                Color txtColor = isSelected ? Color.white : new Color(0.86f, 0.93f, 1f);

                // Portrait Horizontal Pill Button (single-line, never squeezes or wraps awkwardly)
                if (_manualPortraitTopicList != null)
                {
                    CreateManualPillButton(_manualPortraitTopicList, $"PTopic_{i}", entry.title, bg, txtColor, () =>
                    {
                        _selectedTopicIndex = idx;
                        PopulateManualTopics(subject, resetTopicScroll: false);
                    }, 23, isTabButton: true, minWidth: 200f, horizontalPad: 56f);
                }

                // Landscape Vertical Topic List Button (generous height, readable wrapped text)
                if (_manualLandscapeTopicList != null)
                {
                    var btn = CreateButton(_manualLandscapeTopicList, $"LTopic_{i}", entry.title, bg, txtColor, () =>
                    {
                        _selectedTopicIndex = idx;
                        PopulateManualTopics(subject, resetTopicScroll: false);
                    }, 21, isTabButton: true);
                    var lbl = btn.GetComponentInChildren<Text>();
                    if (lbl != null)
                    {
                        lbl.resizeTextForBestFit = false;
                        lbl.fontSize = 21;
                        lbl.alignment = TextAnchor.MiddleLeft;
                        lbl.horizontalOverflow = HorizontalWrapMode.Wrap;
                        SetRect(lbl.rectTransform, Vector2.zero, Vector2.one, new Vector2(18f, 8f), new Vector2(-18f, -8f));
                    }
                    var le = btn.gameObject.AddComponent<LayoutElement>();
                    le.minHeight = 74f;
                    le.preferredHeight = 76f;
                }
            }

            if (entries.Count > 0)
            {
                int safeIdx = Mathf.Clamp(_selectedTopicIndex, 0, entries.Count - 1);
                var active = entries[safeIdx];
                if (_manualCurriculumText != null) _manualCurriculumText.text = active.curriculumTag.ToUpperInvariant();
                if (_manualTopicTitleText != null) _manualTopicTitleText.text = active.title;
                if (_manualFormulaText != null) _manualFormulaText.text = active.formulaOrEquation;
                if (_manualExplanationText != null) _manualExplanationText.text = active.explanation;
                if (_manualExamTipText != null) _manualExamTipText.text = active.examTip;
            }

            RebuildManualLayouts(resetDetailScroll: true, resetTopicScroll: resetTopicScroll);
        }

        private void StepCoachQuestion(int delta)
        {
            var all = StemCurriculumData.GetAllCoachEntries();
            if (all.Count == 0) return;
            _coachIndex = (_coachIndex + delta + all.Count) % all.Count;
            RefreshCoachQuestion();
        }

        private void RefreshCoachQuestion()
        {
            var all = StemCurriculumData.GetAllCoachEntries();
            if (all.Count == 0) return;
            _coachIndex = Mathf.Clamp(_coachIndex, 0, all.Count - 1);
            var q = all[_coachIndex];
            _coachAnswered = false;

            if (_coachHeaderText != null)
                _coachHeaderText.text = $"DRILL {_coachIndex + 1}/{all.Count}  |  {q.curriculumTag}  |  COACH SCORE: {_coachScore}/{_coachAttempted}";
            if (_coachQuestionText != null)
                _coachQuestionText.text = q.coachQuestion;
            if (_coachFeedbackText != null)
            {
                _coachFeedbackText.color = _accentCyan;
                _coachFeedbackText.text = "Select an option to verify your understanding.";
            }

            for (int i = 0; i < 4; i++)
            {
                if (_coachOptionButtons[i] == null) continue;
                _coachOptionButtons[i].interactable = true;
                _coachOptionButtons[i].GetComponent<Image>().color = new Color(0.11f, 0.19f, 0.30f, 0.96f);
                if (_coachOptionLabels[i] != null)
                    _coachOptionLabels[i].text = $"{(char)('A' + i)})  {q.coachOptions[i]}";
            }

            RebuildManualLayouts(resetCoachScroll: true);
        }

        private void AnswerCoachQuestion(int selectedIndex)
        {
            if (_coachAnswered) return;
            var all = StemCurriculumData.GetAllCoachEntries();
            if (all.Count == 0) return;
            var q = all[_coachIndex];
            _coachAnswered = true;
            _coachAttempted++;

            bool correct = selectedIndex == q.coachCorrectIndex;
            if (correct)
            {
                _coachScore++;
                ForensicAudioManager.Instance?.PlayEvidenceMatched();
            }
            else
            {
                ForensicAudioManager.Instance?.PlayPenalty();
            }

            for (int i = 0; i < 4; i++)
            {
                if (_coachOptionButtons[i] == null) continue;
                _coachOptionButtons[i].interactable = false;
                if (i == q.coachCorrectIndex)
                    _coachOptionButtons[i].GetComponent<Image>().color = new Color(0.10f, 0.48f, 0.28f, 1f);
                else if (i == selectedIndex)
                    _coachOptionButtons[i].GetComponent<Image>().color = new Color(0.56f, 0.16f, 0.18f, 1f);
            }

            if (_coachHeaderText != null)
                _coachHeaderText.text = $"DRILL {_coachIndex + 1}/{all.Count}  |  {q.curriculumTag}  |  COACH SCORE: {_coachScore}/{_coachAttempted}";
            if (_coachFeedbackText != null)
            {
                _coachFeedbackText.color = correct ? _accentGreen : _accentAmber;
                _coachFeedbackText.text = (correct ? "CORRECT! " : "REVIEW CONCEPT: ") + q.coachSolution;
            }

            RebuildManualLayouts();
        }

        private void BuildPopQuizModal()
        {
            _popQuizModal = CreateGlassPanel(_hudRoot, "StemPopQuizModal", new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.90f), Vector2.zero, Vector2.zero, amberBorder: true);
            _popQuizModal.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.14f, 1f);
            AttachPopupAnimator(_popQuizModal, withBackdrop: true);

            var badge = CreateText(_popQuizModal.transform, "QuizBadge", "STEM POP-QUIZ  |  +100 BONUS XP", 20, FontStyle.Bold, _accentAmber, TextAnchor.MiddleRight);
            SetRect(badge.rectTransform, new Vector2(0.56f, 0.90f), new Vector2(0.96f, 0.97f), Vector2.zero, Vector2.zero);

            _quizStationText = CreateText(_popQuizModal.transform, "QuizStation", "LAB STATION CHECK", 24, FontStyle.Bold, _accentCyan, TextAnchor.MiddleLeft);
            SetRect(_quizStationText.rectTransform, new Vector2(0.04f, 0.90f), new Vector2(0.56f, 0.97f), Vector2.zero, Vector2.zero);

            _quizCurriculumText = CreateText(_popQuizModal.transform, "QuizCurr", "", 20, FontStyle.Italic, new Color(0.76f, 0.88f, 1f), TextAnchor.MiddleLeft);
            SetRect(_quizCurriculumText.rectTransform, new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.90f), Vector2.zero, Vector2.zero);

            _quizQuestionText = CreateText(_popQuizModal.transform, "QuizQuestion", "", 26, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
            _quizQuestionText.resizeTextForBestFit = true; _quizQuestionText.resizeTextMinSize = 20; _quizQuestionText.resizeTextMaxSize = 26;
            SetRect(_quizQuestionText.rectTransform, new Vector2(0.04f, 0.67f), new Vector2(0.96f, 0.83f), Vector2.zero, Vector2.zero);

            _quizOptionButtons = new Button[4];
            _quizOptionLabels = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                int optIdx = i;
                var btn = CreateButton(_popQuizModal.transform, $"QuizOpt_{i}", "", new Color(0.11f, 0.19f, 0.30f, 0.96f), Color.white, () => OnPopQuizOptionSelected(optIdx), 20);
                float yTop = 0.65f - i * 0.102f;
                SetRect(btn.GetComponent<RectTransform>(), new Vector2(0.04f, yTop - 0.088f), new Vector2(0.96f, yTop), Vector2.zero, Vector2.zero);
                _quizOptionButtons[i] = btn;
                _quizOptionLabels[i] = btn.GetComponentInChildren<Text>();
                if (_quizOptionLabels[i] != null) { _quizOptionLabels[i].alignment = TextAnchor.MiddleLeft; }
            }

            var expBox = CreateGlassPanel(_popQuizModal.transform, "ExplanationBox", new Vector2(0.04f, 0.13f), new Vector2(0.96f, 0.25f), Vector2.zero, Vector2.zero);
            expBox.GetComponent<Image>().color = new Color(0.06f, 0.11f, 0.18f, 0.95f);
            _quizFeedbackText = CreateText(expBox.transform, "QuizFeedback", "Choose the best scientific answer to earn +100 Bonus XP!", 20, FontStyle.Normal, _accentCyan, TextAnchor.MiddleLeft);
            _quizFeedbackText.resizeTextForBestFit = true; _quizFeedbackText.resizeTextMinSize = 16; _quizFeedbackText.resizeTextMaxSize = 20;
            SetRect(_quizFeedbackText.rectTransform, new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f), Vector2.zero, Vector2.zero);

            _quizContinueButton = CreateButton(_popQuizModal.transform, "QuizContinueBtn", "CONTINUE INVESTIGATION", new Color(0.12f, 0.45f, 0.32f), Color.white, () =>
            {
                CloseModal(_popQuizModal);
            }, 22);
            SetRect(_quizContinueButton.GetComponent<RectTransform>(), new Vector2(0.30f, 0.025f), new Vector2(0.70f, 0.115f), Vector2.zero, Vector2.zero);
            _quizContinueButton.gameObject.SetActive(false);

            _popQuizModal.SetActive(false);
        }

        private void TryShowStationPopQuiz(string evidenceId)
        {
            if (_popQuizModal == null || GameStateManager.Instance == null) return;
            if (GameStateManager.Instance.HasCompletedQuiz(evidenceId)) return;

            var quiz = StemCaseQuizzes.Get(GameStateManager.Instance.activeCase?.caseId, evidenceId);
            if (quiz == null) return;

            _activeQuiz = quiz;
            _quizAnswered = false;
            if (_quizStationText != null) _quizStationText.text = quiz.stationLabel;
            if (_quizCurriculumText != null) _quizCurriculumText.text = quiz.curriculumTag;
            if (_quizQuestionText != null) _quizQuestionText.text = quiz.question;
            if (_quizFeedbackText != null)
            {
                _quizFeedbackText.color = _accentCyan;
                _quizFeedbackText.text = "Select your answer to earn +100 Bonus XP (or review the scientific explanation).";
            }

            for (int i = 0; i < 4; i++)
            {
                if (_quizOptionButtons[i] == null) continue;
                _quizOptionButtons[i].interactable = true;
                _quizOptionButtons[i].GetComponent<Image>().color = new Color(0.11f, 0.19f, 0.30f, 0.96f);
                if (_quizOptionLabels[i] != null && i < quiz.options.Length)
                    _quizOptionLabels[i].text = "  " + quiz.options[i];
            }

            if (_quizContinueButton != null) _quizContinueButton.gameObject.SetActive(false);
            OpenModal(_popQuizModal);
        }

        private void OnPopQuizOptionSelected(int selectedIndex)
        {
            if (_quizAnswered || _activeQuiz == null) return;
            _quizAnswered = true;

            bool isCorrect = selectedIndex == _activeQuiz.correctIndex;
            GameStateManager.Instance?.RecordQuizResult(_activeQuiz.evidenceId, isCorrect, 100);

            if (isCorrect)
            {
                ForensicAudioManager.Instance?.PlayEvidenceMatched();
                SetStatusBanner($"POP-QUIZ CORRECT! +100 Bonus XP ({_activeQuiz.stationLabel})");
            }
            else
            {
                ForensicAudioManager.Instance?.PlayPenalty();
                SetStatusBanner($"Review scientific explanation for {_activeQuiz.stationLabel}.");
            }

            for (int i = 0; i < 4; i++)
            {
                if (_quizOptionButtons[i] == null) continue;
                _quizOptionButtons[i].interactable = false;
                if (i == _activeQuiz.correctIndex)
                    _quizOptionButtons[i].GetComponent<Image>().color = new Color(0.10f, 0.48f, 0.28f, 1f);
                else if (i == selectedIndex)
                    _quizOptionButtons[i].GetComponent<Image>().color = new Color(0.56f, 0.16f, 0.18f, 1f);
            }

            if (_quizFeedbackText != null)
            {
                _quizFeedbackText.color = isCorrect ? _accentGreen : _accentAmber;
                _quizFeedbackText.text = isCorrect
                    ? $"CORRECT! +100 BONUS XP AWARDED!\n{_activeQuiz.scientificExplanation}"
                    : $"INCORRECT — SCIENTIFIC EXPLANATION:\n{_activeQuiz.scientificExplanation}";
            }

            if (_quizContinueButton != null) _quizContinueButton.gameObject.SetActive(true);
            RefreshTopBar();
        }

        private void BuildEvidenceBagModal()
        {
            _evidenceBagModal = CreateGlassPanel(_hudRoot, "EvidenceBagModal", new Vector2(0.18f, 0.16f), new Vector2(0.82f, 0.84f), Vector2.zero, Vector2.zero, amberBorder: true);
            _evidenceBagModal.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.14f, 1f);
            AttachPopupAnimator(_evidenceBagModal, withBackdrop: true);

            var title = CreateText(_evidenceBagModal.transform, "Title", "EVIDENCE BAG", 28, FontStyle.Bold, _accentAmber, TextAnchor.MiddleCenter);
            SetRect(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(28f, -80f), new Vector2(-28f, -20f));
            _evidenceBagListText = CreateText(_evidenceBagModal.transform, "List", "", 21, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            _evidenceBagListText.lineSpacing = 1.15f;
            SetRect(_evidenceBagListText.rectTransform, Vector2.zero, Vector2.one, new Vector2(36f, 106f), new Vector2(-36f, -92f));
            var closeBtn = CreateButton(_evidenceBagModal.transform, "CloseBag", "CLOSE", new Color(0.25f, 0.25f, 0.32f), Color.white, () => CloseModal(_evidenceBagModal), 22);
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.25f, 0f), new Vector2(0.75f, 0f), new Vector2(0f, 24f), new Vector2(0f, 92f));
            _evidenceBagModal.SetActive(false);
        }

        private void ToggleEvidenceBag()
        {
            if (_evidenceBagModal == null) return;
            bool next = !_evidenceBagModal.activeSelf;
            if (!next)
            {
                CloseModal(_evidenceBagModal);
                return;
            }
            if (GameStateManager.Instance?.activeCase != null)
            {
                var sb = new System.Text.StringBuilder();
                foreach (var ev in GameStateManager.Instance.activeCase.evidenceItems)
                {
                    string state = ev.isAnalyzed ? "<color=#3DDC97>ANALYZED</color>" : ev.isCollected ? "<color=#FFC83D>TAGGED</color>" : "<color=#7F93A8>NOT FOUND YET</color>";
                    sb.AppendLine($"{ev.title}\n<size=17>{state}  <color=#8FA6BC>{ev.locationName}</color></size>{(IsPortrait ? "\n" : "")}"); // landscape has no room for gaps
                }
                _evidenceBagListText.text = sb.ToString();
            }
            OpenModal(_evidenceBagModal);
        }

        private void BuildPolaroidToast()
        {
            _polaroidToast = CreateGlassPanel(_hudRoot, "PolaroidToast", new Vector2(0.73f, 0.54f), new Vector2(0.97f, 0.83f), Vector2.zero, Vector2.zero);
            _polaroidToastRect = _polaroidToast.GetComponent<RectTransform>();
            _polaroidToast.GetComponent<Image>().color = new Color(0.96f, 0.96f, 0.94f, 0.97f);
            AttachPopupAnimator(_polaroidToast, withBackdrop: false);
            var photoFrame = new GameObject("PhotoDark", typeof(RectTransform), typeof(RawImage));
            photoFrame.transform.SetParent(_polaroidToast.transform, false);
            _polaroidPhoto = photoFrame.GetComponent<RawImage>();
            SetRect(photoFrame.GetComponent<RectTransform>(), new Vector2(0.08f, 0.30f), new Vector2(0.92f, 0.92f), Vector2.zero, Vector2.zero);
            _polaroidTitleText = CreateText(_polaroidToast.transform, "PolaroidCaption", "EVIDENCE #01", 20, FontStyle.Bold, Color.black, TextAnchor.MiddleCenter);
            _polaroidTitleText.resizeTextForBestFit = true; _polaroidTitleText.resizeTextMinSize = 15; _polaroidTitleText.resizeTextMaxSize = 20;
            SetRect(_polaroidTitleText.rectTransform, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.27f), Vector2.zero, Vector2.zero);
            _polaroidToast.SetActive(false);
        }

        private void ShowPolaroidToast(EvidenceItemData data, int markerNum)
        {
            if (_polaroidToast == null || data == null) return;
            if (CaseBriefingIntroController.Instance != null && CaseBriefingIntroController.Instance.IsPlaying) return;
            StartCoroutine(TakePolaroid(data, markerNum));
        }

        private IEnumerator TakePolaroid(EvidenceItemData data, int markerNum)
        {
            yield return null; // the item held up for inspection is gone from the next frame on
            EvidenceInteractable item = null;
            foreach (var candidate in FindObjectsByType<EvidenceInteractable>(FindObjectsInactive.Exclude))
                if (candidate.evidenceId == data.evidenceId) item = candidate;
            var cam = toolController != null ? toolController.sceneCamera : null;
            if (cam != null && item != null && _polaroidPhoto != null)
            {
                var photo = _polaroidPhoto.texture as RenderTexture;
                if (photo == null) _polaroidPhoto.texture = photo = new RenderTexture(384, 280, 24);
                Transform t = cam.transform;
                Vector3 pos = t.position;
                Quaternion rot = t.rotation;
                float fov = cam.fieldOfView;
                var bounds = item.TryGetComponent<Collider>(out var col) ? col.bounds : new Bounds(item.transform.position, Vector3.one * 0.3f);
                float distance = Mathf.Clamp(bounds.extents.magnitude * 3.2f, 0.7f, Vector3.Distance(pos, bounds.center));
                t.position = bounds.center + (pos - bounds.center).normalized * distance;
                t.LookAt(bounds.center);
                cam.fieldOfView = 40f;
                cam.targetTexture = photo;
                cam.Render();
                cam.targetTexture = null;
                cam.fieldOfView = fov;
                t.SetPositionAndRotation(pos, rot);
            }

            ApplyResponsiveToastsLayout();
            _polaroidTitleText.text = $"EVIDENCE #{markerNum:00}\n{data.title}";
            OpenModal(_polaroidToast);
            StopCoroutine(nameof(HidePolaroidAfterDelay));
            StartCoroutine(nameof(HidePolaroidAfterDelay));
        }

        private IEnumerator HidePolaroidAfterDelay()
        {
            yield return new WaitForSeconds(3.0f);
            if (_polaroidToast != null) CloseModal(_polaroidToast);
        }

        private void BuildGamePromptToast()
        {
            _gamePromptToast = CreateGlassPanel(_hudRoot, "GamePromptToast", new Vector2(0.24f, 0.65f), new Vector2(0.76f, 0.83f), Vector2.zero, Vector2.zero, amberBorder: true);
            _gamePromptToastRect = _gamePromptToast.GetComponent<RectTransform>();
            _gamePromptToast.GetComponent<Image>().color = new Color(0.04f, 0.09f, 0.16f, 1f);
            var anim = AttachPopupAnimator(_gamePromptToast, withBackdrop: false);
            anim.playModalSound = false;

            _gamePromptTitleText = CreateText(_gamePromptToast.transform, "PromptTitle", "SMART HINT", 22, FontStyle.Bold, _accentAmber, TextAnchor.MiddleLeft);
            SetRect(_gamePromptTitleText.rectTransform, new Vector2(0.04f, 0.68f), new Vector2(0.74f, 0.94f), Vector2.zero, Vector2.zero);

            var dismissBtn = CreateButton(_gamePromptToast.transform, "DismissPromptBtn", "GOT IT", new Color(0.14f, 0.34f, 0.46f), Color.white, () =>
            {
                if (_gamePromptRoutine != null) { StopCoroutine(_gamePromptRoutine); _gamePromptRoutine = null; }
                CloseModal(_gamePromptToast);
            }, 20);
            SetRect(dismissBtn.GetComponent<RectTransform>(), new Vector2(0.76f, 0.66f), new Vector2(0.97f, 0.95f), Vector2.zero, Vector2.zero);

            _gamePromptBodyText = CreateText(_gamePromptToast.transform, "PromptBody", "", 21, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            _gamePromptBodyText.resizeTextForBestFit = true; _gamePromptBodyText.resizeTextMinSize = 16; _gamePromptBodyText.resizeTextMaxSize = 21;
            SetRect(_gamePromptBodyText.rectTransform, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.64f), Vector2.zero, Vector2.zero);

            _gamePromptToast.SetActive(false);
        }

        private void ApplyResponsiveToastsLayout()
        {
            bool isPortrait = Screen.height > Screen.width;
            var safeArea = _hudRoot != null ? _hudRoot.rect : default;
            float topClearance = GetBelowBanner(isPortrait) + (isPortrait ? LocationBarHeight + 8f : 0f);

            if (_gamePromptToastRect != null)
            {
                _gamePromptToastRect.anchorMin = new Vector2(0f, 1f);
                _gamePromptToastRect.anchorMax = new Vector2(1f, 1f);
                _gamePromptToastRect.pivot = new Vector2(0.5f, 1f);
                float sideMargin = isPortrait ? 12f : Mathf.Max(240f, safeArea.width * 0.22f);
                const float toastHeight = 150f;
                _gamePromptToastRect.offsetMin = new Vector2(sideMargin, -(topClearance + toastHeight));
                _gamePromptToastRect.offsetMax = new Vector2(-sideMargin, -topClearance);
            }

            if (_polaroidToastRect != null)
            {
                _polaroidToastRect.anchorMin = new Vector2(1f, 1f);
                _polaroidToastRect.anchorMax = new Vector2(1f, 1f);
                _polaroidToastRect.pivot = new Vector2(1f, 1f);
                float width = isPortrait ? 300f : 360f;
                float height = isPortrait ? 250f : 290f;
                _polaroidToastRect.anchoredPosition = new Vector2(-18f, -topClearance);
                _polaroidToastRect.sizeDelta = new Vector2(width, height);
            }
        }

        private void ShowGamePrompt(string title, string message, Color accentColor, float autoHideSeconds = 6.5f)
        {
            SetStatusBanner(message);
            if (_gamePromptToast == null) return;
            if (CaseBriefingIntroController.Instance != null && CaseBriefingIntroController.Instance.IsPlaying) return;
            ApplyResponsiveToastsLayout();
            if (_gamePromptTitleText != null)
            {
                _gamePromptTitleText.text = title;
                _gamePromptTitleText.color = accentColor;
            }
            if (_gamePromptBodyText != null) _gamePromptBodyText.text = message;

            var img = _gamePromptToast.GetComponent<Image>();
            if (img != null) img.sprite = ProceduralUITextures.GetGlassPanelSprite(accentColor == _accentAmber);

            OpenModal(_gamePromptToast);
            if (_gamePromptRoutine != null) StopCoroutine(_gamePromptRoutine);
            if (gameObject.activeInHierarchy)
                _gamePromptRoutine = StartCoroutine(AutoHideGamePromptRoutine(autoHideSeconds));
        }

        private IEnumerator AutoHideGamePromptRoutine(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (_gamePromptToast != null && _gamePromptToast.activeSelf)
                CloseModal(_gamePromptToast);
            _gamePromptRoutine = null;
        }

        private void BuildResolutionPanel()
        {
            _resolutionPanel = CreateGlassPanel(_hudRoot, "ResolutionPanel", new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.96f), Vector2.zero, Vector2.zero, amberBorder: true);
            _resolutionPanel.GetComponent<Image>().color = new Color(0.04f, 0.07f, 0.12f, 1f);
            AttachPopupAnimator(_resolutionPanel, withBackdrop: true);

            var hdr = CreateText(_resolutionPanel.transform, "ResHeader", "CASE SOLVED!", 30, FontStyle.Bold, _accentGreen, TextAnchor.MiddleLeft);
            hdr.resizeTextForBestFit = true; hdr.resizeTextMinSize = 22; hdr.resizeTextMaxSize = 30;
            SetRect(hdr.rectTransform, new Vector2(0.04f, 0.89f), new Vector2(0.75f, 0.97f), Vector2.zero, Vector2.zero);

            var gradePill = CreateGlassPanel(_resolutionPanel.transform, "GradePill", new Vector2(0.77f, 0.89f), new Vector2(0.96f, 0.97f), Vector2.zero, Vector2.zero, amberBorder: true);
            gradePill.GetComponent<Image>().color = new Color(0.08f, 0.28f, 0.22f, 0.95f);
            _resolutionGradeText = CreateText(gradePill.transform, "GradeText", "GRADE: A+", 28, FontStyle.Bold, _accentAmber, TextAnchor.MiddleCenter);
            SetRect(_resolutionGradeText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            _resolutionScoreText = CreateText(_resolutionPanel.transform, "ScoreText", "ACCURACY: 100%", 22, FontStyle.Bold, _accentCyan, TextAnchor.MiddleLeft);
            _resolutionScoreText.resizeTextForBestFit = true; _resolutionScoreText.resizeTextMinSize = 17; _resolutionScoreText.resizeTextMaxSize = 22;
            SetRect(_resolutionScoreText.rectTransform, new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.88f), Vector2.zero, Vector2.zero);

            // Scrollable Lab Report Body
            var scrollPanel = CreateGlassPanel(_resolutionPanel.transform, "ReportScrollPanel", new Vector2(0.04f, 0.145f), new Vector2(0.96f, 0.81f), Vector2.zero, Vector2.zero);
            scrollPanel.GetComponent<Image>().color = new Color(0.03f, 0.05f, 0.10f, 0.94f);
            var scrollRect = scrollPanel.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.scrollSensitivity = 28f;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(scrollPanel.transform, false);
            SetRect(viewport.GetComponent<RectTransform>(), new Vector2(0.01f, 0.02f), new Vector2(0.99f, 0.98f), Vector2.zero, Vector2.zero);
            scrollRect.viewport = viewport.GetComponent<RectTransform>();

            var content = new GameObject("ReportContent", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0, 1); cRt.anchorMax = new Vector2(1, 1); cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = new Vector2(0, 0);
            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 12, 12);
            vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = cRt;

            _resolutionSummaryText = CreateText(content.transform, "SummaryText", "", 20, FontStyle.Normal, new Color(0.92f, 0.96f, 1f), TextAnchor.UpperLeft);
            var summaryFitter = _resolutionSummaryText.gameObject.AddComponent<ContentSizeFitter>();
            summaryFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            // Shadow and outline multiply the letters of this long text past Unity's limit of 65,000 vertices
            foreach (var effect in _resolutionSummaryText.GetComponents<Shadow>()) DestroyImmediate(effect);

            var copyBtn = CreateButton(_resolutionPanel.transform, "CopyReportBtn", "COPY LAB REPORT", new Color(0.14f, 0.34f, 0.48f), _accentCyan, CopyLabReportToClipboard, 22);
            _copyReportBtnLabel = copyBtn.GetComponentInChildren<Text>();

            var replayBtn = CreateButton(_resolutionPanel.transform, "ReplayBtn", "REPLAY CASE", new Color(0.12f, 0.45f, 0.32f), Color.white, () =>
            {
                DeductionBoardController.Instance?.ClearAllLinks();
                GameStateManager.Instance?.RestartCase();
            }, 22);

            var lobbyBtn = CreateButton(_resolutionPanel.transform, "ResLobbyBtn", "ALL CASES", new Color(0.16f, 0.26f, 0.46f), _accentAmber, () =>
            {
                DeductionBoardController.Instance?.ClearAllLinks();
                GameStateManager.Instance?.OpenCaseSelectLobby();
            }, 22);

            _nextCaseButton = CreateButton(_resolutionPanel.transform, "NextCaseBtn", "NEXT CASE >", new Color(0.50f, 0.34f, 0.06f), Color.white, () =>
            {
                var gm = GameStateManager.Instance;
                string next = gm != null ? CaseDataSO.GetNextCaseId(gm.activeCase.caseId) : null;
                if (next != null) gm.StartCase(next, gm.difficultyMode);
            }, 22);

            _resolutionButtons = new[] { copyBtn, replayBtn, lobbyBtn, _nextCaseButton }.Select(b => b.GetComponent<RectTransform>()).ToArray();

            var confObj = new GameObject("ConfettiContainer", typeof(RectTransform));
            confObj.transform.SetParent(_resolutionPanel.transform, false);
            _confettiContainer = confObj.GetComponent<RectTransform>();
            SetRect(_confettiContainer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _resolutionPanel.SetActive(false);
        }

        private void OnVerdictSubmitted(bool solved, string message)
        {
            if (!solved) { ShowGamePrompt("DEDUCTION CHECK", message, _accentAmber); return; }
            if (_resolutionPanel == null) return;

            OpenModal(_resolutionPanel);
            var gm = GameStateManager.Instance;
            if (_nextCaseButton != null) _nextCaseButton.gameObject.SetActive(gm != null && CaseDataSO.GetNextCaseId(gm.activeCase.caseId) != null);
            float score = gm != null ? gm.ComputeAccuracyScore() : 100f;
            int xp = gm != null ? gm.xp : 0;
            int quizCorrect = gm != null ? gm.quizCorrectCount : 0;
            int quizBonus = gm != null ? gm.quizBonusXpEarned : 0;
            float elapsedSec = gm != null ? Mathf.Max(0f, Time.realtimeSinceStartup - gm.caseStartTime) : 0f;
            int mins = Mathf.FloorToInt(elapsedSec / 60f);
            int secs = Mathf.FloorToInt(elapsedSec % 60f);

            string grade = score >= 95f ? "A+" : (score >= 88f ? "A" : (score >= 75f ? "B" : "C"));
            if (_resolutionGradeText != null) _resolutionGradeText.text = $"GRADE: {grade}";
            if (_resolutionScoreText != null)
                _resolutionScoreText.text = $"ACCURACY: {score:F1}%   |   TOTAL XP: {xp} (Quiz Bonus: +{quizBonus})   |   POP-QUIZ: {quizCorrect}/6   |   TIME: {mins}m {secs:00}s";

            _lastGeneratedReportText = BuildTeacherStudentLabReport(message, score, grade, mins, secs);
            if (_resolutionSummaryText != null) _resolutionSummaryText.text = _lastGeneratedReportText;
            if (_copyReportBtnLabel != null) _copyReportBtnLabel.text = "COPY LAB REPORT";

            if (_confettiCoroutine != null) StopCoroutine(_confettiCoroutine);
            _confettiCoroutine = StartCoroutine(PlayConfettiBurst());
        }

        private static string FormatBloodType(BloodTypeEnum t) =>
            t.ToString().Replace("_Negative", "-").Replace("_Positive", "+");

        private static string FormatIon(ChemicalIonType ion) => ion switch
        {
            ChemicalIonType.Sodium_Na => "Na+",
            ChemicalIonType.Copper_Cu => "Cu2+",
            ChemicalIonType.Potassium_K => "K+",
            ChemicalIonType.Calcium_Ca => "Ca2+",
            _ => ion.ToString()
        };

        private string BuildTeacherStudentLabReport(string verdictMessage, float overallAccuracy, string grade, int mins, int secs)
        {
            var gm = GameStateManager.Instance;
            var activeCase = gm != null ? gm.activeCase : null;
            int collected = gm != null ? gm.GetCollectedCount() : 0;
            int analyzed = gm != null ? gm.GetAnalyzedCount() : 0;
            int totalEv = gm != null ? gm.GetTotalEvidenceCount() : 8;
            int penalties = gm != null ? gm.wrongAccusationPenalties : 0;
            int hints = gm != null ? gm.hintsUsed : 0;
            int quizCorrect = gm != null ? gm.quizCorrectCount : 0;
            int quizAttempted = gm != null ? gm.quizAttemptedCount : 0;
            int quizBonus = gm != null ? gm.quizBonusXpEarned : 0;
            float evidencePct = totalEv > 0 ? (analyzed * 100f / totalEv) : 100f;

            // Measured vs Expected values from Station Controllers
            float measRf = chromatographyStation != null ? chromatographyStation.GetCalculatedRf() : 0f;
            float measSolvent = chromatographyStation != null ? chromatographyStation.currentSolventCm : 0f;
            float expRfCyan = (activeCase != null && activeCase.chromatographyParams.crimeNoteRf.Length > 0)
                ? activeCase.chromatographyParams.crimeNoteRf[0] : 0.82f;

            float measW = mathCalculator != null ? mathCalculator.measuredWidthMm : 11.5f;
            float measL = mathCalculator != null ? mathCalculator.measuredLengthMm : 23.0f;
            float measTheta = mathCalculator != null ? mathCalculator.CalculateImpactAngleDegrees() : 30.0f;
            float measCoolT = mathCalculator != null ? mathCalculator.CalculateElapsedHoursSinceIncident() : 3.64f;
            string measTime = mathCalculator != null ? mathCalculator.GetFormattedIncidentTime() : "7:52 PM";

            float expW = activeCase != null ? activeCase.mathParams.spatterWidthMm : 11.5f;
            float expL = activeCase != null ? activeCase.mathParams.spatterLengthMm : 23.0f;
            float expTheta = Mathf.Asin(Mathf.Clamp(expW / Mathf.Max(0.01f, expL), 0f, 1f)) * Mathf.Rad2Deg;
            float thetaDelta = Mathf.Abs(measTheta - expTheta);

            // Expected values come from the active case, so the report is right for every case
            var c = activeCase != null ? activeCase : ScriptableObject.CreateInstance<CaseDataSO>();
            string SuspectName(string id) => gm != null ? gm.GetSuspectName(id) : id;
            string expRfProfile = string.Join(", ", System.Array.ConvertAll(c.chromatographyParams.crimeNoteRf, v => v.ToString("F2")));
            float expCoolT = ForensicMathCalculator.CalculateElapsedHours(c.mathParams.bodyCoreTempC, c.mathParams.ambientTempC, c.mathParams.coolingConstantK);
            string expTime = ForensicMathCalculator.FormatHour24(c.mathParams.discoveryHour24 - expCoolT);
            string flameColor = FlameTestStation.GetIonColorDescription(c.toxicologyParams.mysteryIon);
            bool fizzes = c.toxicologyParams.fizzesWithAcid;
            string acidResult = fizzes ? "CO2 Evolved" : "No Gas";
            string dnaProfile = "n/a";
            foreach (var s in c.suspects)
            {
                if (s.suspectId == c.dnaMatchingSuspectId) dnaProfile = string.Join(", ", s.dnaFragmentSizesBp);
            }
            string Sign(bool positive) => positive ? "(+)" : "(-)";
            string slideResult = $"Anti-A {Sign(BloodTypingStation.HasAntigenA(c.sceneBloodType))}, Anti-B {Sign(BloodTypingStation.HasAntigenB(c.sceneBloodType))}, Anti-Rh {Sign(BloodTypingStation.HasAntigenRh(c.sceneBloodType))}";

            float samplePh = c.toxicologyParams.samplePh;
            bool litmusDone = flameTestStation != null && flameTestStation.litmusTested;
            bool flameDone = flameTestStation != null && flameTestStation.flameTested;
            bool acidDone = flameTestStation != null && flameTestStation.acidTested;
            bool dnaDone = gelStation != null && gelStation.migrationComplete;
            bool bloodDone = bloodTypingStation != null && bloodTypingStation.antiATested && bloodTypingStation.antiBTested && bloodTypingStation.antiRhTested;
            bool afisDone = fingerprintMatcher != null && System.Array.TrueForAll(fingerprintMatcher.minutiaeAligned, m => m);

            // The stations start empty after a saved case is continued, but the evidence was analyzed
            const string Earlier = "not measured in this session";
            string Result(bool doneNow, string value, string evidenceId) =>
                doneNow ? value : (gm?.GetEvidence(evidenceId)?.isAnalyzed == true ? Earlier : "Pending");
            string rfResult = Result(measSolvent > 0.01f, $"Ruler Rf = {measRf:F2} (Solvent Front = {measSolvent:F2} cm)", "ev_ransom_note");
            bool measuredDrop = Mathf.Abs(measW - expW) <= ForensicMathCalculator.ToleranceMm && Mathf.Abs(measL - expL) <= ForensicMathCalculator.ToleranceMm;
            string mathResult = Result(measuredDrop, $"W={measW:F1} mm, L={measL:F1} mm -> theta = {measTheta:F1} deg | Cooling t = {measCoolT:F2} h (~{measTime})", "ev_spatter_cooling");
            string deltaResult = measuredDrop ? $" (Delta = {thetaDelta:F1} deg)" : "";

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("========================================");
            sb.AppendLine("  FORENSICLAB 3D — TEACHER / STUDENT STEM LAB REPORT");
            sb.AppendLine($"  Case: {(activeCase != null ? activeCase.caseId + " — " + activeCase.caseTitle : "CASE-01")}");
            sb.AppendLine($"  Rank: {(gm != null ? gm.GetRankTitle() : "CSI")}  |  Grade: {grade} ({overallAccuracy:F1}%)  |  Elapsed: {mins}m {secs:00}s");
            sb.AppendLine("========================================");
            sb.AppendLine();
            sb.AppendLine("1. ACCURACY BREAKDOWN");
            sb.AppendLine($"   • Evidence Collection & Lab Completion : {collected}/{totalEv} Tagged | {analyzed}/{totalEv} Analyzed ({evidencePct:F0}%)");
            sb.AppendLine($"   • Conceptual STEM Pop-Quizzes          : {quizCorrect}/6 Correct ({quizAttempted} Attempted) -> +{quizBonus} Bonus XP");
            sb.AppendLine($"   • Deduction Precision Penalties        : {penalties} Wrong Accusation(s) (-{penalties * 15}%), {hints} Smart Hint(s) (-{hints * 5}%)");
            sb.AppendLine($"   • Final Weighted Lab Accuracy          : {overallAccuracy:F1}%");
            sb.AppendLine();
            sb.AppendLine("2. FORMULAS USED & MEASURED vs EXPECTED SCIENTIFIC VALUES");
            sb.AppendLine("   [A] PAPER CHROMATOGRAPHY (CBSE / AP Chemistry)");
            sb.AppendLine("       Formula  : Rf = D_pigment / D_solvent");
            sb.AppendLine($"       Measured : {rfResult}");
            sb.AppendLine($"       Expected : Crime Note Cyan Rf = {expRfCyan:F2} | Profile [{expRfProfile}] ({SuspectName(c.chromatographyParams.matchingSuspectId)})");
            sb.AppendLine();
            sb.AppendLine("   [B] TOXICOLOGY FLAME & ACID TEST (CBSE / AP Chemistry)");
            sb.AppendLine("       Formula  : Delta E = hc/lambda  |  CO3^2-(s) + 2H+(aq) -> H2O(l) + CO2(g)");
            sb.AppendLine($"       Measured : Flame={Result(flameDone, flameColor, "ev_copper_powder")}, pH={Result(litmusDone, samplePh.ToString("F1"), "ev_copper_powder")}, HCl Fizz={Result(acidDone, acidResult, "ev_copper_powder")}");
            sb.AppendLine($"       Expected : {FormatIon(c.toxicologyParams.mysteryIon)} ({flameColor}), pH {samplePh:F1}, {(fizzes ? "Vigorous CO2 Effervescence" : "No Effervescence")} ({SuspectName(c.toxicologyParams.matchingSuspectId)})");
            sb.AppendLine();
            sb.AppendLine("   [C] DNA GEL ELECTROPHORESIS (CBSE Class 12 Biotech / AP Biology)");
            sb.AppendLine("       Formula  : Migration v ~ 1 / log10(bp) under 100V DC ((-) Cathode -> (+) Anode)");
            sb.AppendLine($"       Measured : 100V Migration={Result(dnaDone, "Complete (4 bands resolved)", "ev_dna_swab")}");
            sb.AppendLine($"       Expected : [{dnaProfile}] bp — smallest fragment fastest toward Anode ({SuspectName(c.dnaMatchingSuspectId)})");
            sb.AppendLine();
            sb.AppendLine("   [D] SEROLOGY & BLOOD TYPING (CBSE / AP Biology)");
            sb.AppendLine("       Formula  : Agglutination = RBC Surface Antigen + Antisera (Anti-A, Anti-B, Anti-Rh)");
            sb.AppendLine($"       Measured : Slide Assay={Result(bloodDone, slideResult, "ev_luminol_blood")}");
            sb.AppendLine($"       Expected : Blood Type {FormatBloodType(c.sceneBloodType)} ({SuspectName(c.serologyMatchingSuspectId)})");
            sb.AppendLine();
            sb.AppendLine("   [E] BLOOD SPATTER & NEWTON'S LAW OF COOLING (CBSE / AP Physics & Calculus)");
            sb.AppendLine("       Formulas : theta = arcsin(W / L)  |  t = -ln((T_body - T_env) / (37.0 - T_env)) / k");
            sb.AppendLine($"       Measured : {mathResult}");
            sb.AppendLine($"       Expected : W={expW:F1} mm, L={expL:F1} mm -> theta = {expTheta:F1} deg{deltaResult} | t = {expCoolT:F2} h (~{expTime})");
            sb.AppendLine();
            sb.AppendLine("   [F] AFIS FINGERPRINT MATCHER (Forensic Biology)");
            sb.AppendLine("       Formula  : 3-Point Minutiae Spatial Alignment (Bifurcation, Ridge Ending, Loop)");
            sb.AppendLine($"       Measured : Lift & Alignment={Result(afisDone, "3/3 Minutiae Verified", "ev_fingerprint_beaker")}");
            sb.AppendLine($"       Expected : 100% AFIS Match -> {SuspectName(c.afisMatchingSuspectId)}");
            sb.AppendLine();
            sb.AppendLine("3. CASE VERDICT SUMMARY");
            sb.AppendLine($"   {verdictMessage}");
            return sb.ToString();
        }

        private void CopyLabReportToClipboard()
        {
            if (string.IsNullOrEmpty(_lastGeneratedReportText)) return;
            GUIUtility.systemCopyBuffer = _lastGeneratedReportText;
            if (_copyReportBtnLabel != null) _copyReportBtnLabel.text = "COPIED TO CLIPBOARD!";
            ShowGamePrompt("LAB REPORT COPIED", "Teacher/Student Lab Report copied to clipboard!", _accentGreen, 4.0f);
        }

        private IEnumerator PlayConfettiBurst()
        {
            if (_confettiContainer == null) yield break;
            foreach (Transform c in _confettiContainer) Destroy(c.gameObject);

            Color[] colors = { _accentCyan, _accentAmber, _accentGreen, new Color(1f, 0.35f, 0.65f, 1f), Color.white };
            var pieces = new List<(RectTransform rt, Vector2 vel, float spin)>();
            for (int i = 0; i < 36; i++)
            {
                var piece = new GameObject($"Confetti_{i}", typeof(RectTransform), typeof(Image));
                piece.transform.SetParent(_confettiContainer, false);
                var img = piece.GetComponent<Image>();
                img.color = colors[i % colors.Length];
                img.raycastTarget = false;

                var rt = piece.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.85f);
                rt.anchorMax = new Vector2(0.5f, 0.85f);
                rt.sizeDelta = new Vector2(Random.Range(8f, 14f), Random.Range(12f, 20f));
                rt.anchoredPosition = new Vector2(Random.Range(-220f, 220f), Random.Range(-30f, 30f));

                pieces.Add((rt, new Vector2(Random.Range(-280f, 280f), Random.Range(80f, 320f)), Random.Range(-320f, 320f)));
            }

            float elapsed = 0f;
            while (elapsed < 2.2f)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                for (int i = 0; i < pieces.Count; i++)
                {
                    var p = pieces[i];
                    if (p.rt == null) continue;
                    p.vel.y -= 520f * dt;
                    p.rt.anchoredPosition += p.vel * dt;
                    p.rt.Rotate(0f, 0f, p.spin * dt);
                    pieces[i] = p;
                }
                yield return null;
            }

            foreach (var p in pieces)
                if (p.rt != null) Destroy(p.rt.gameObject);
        }

        private void ShowInspectionCard(EvidenceItemData data)
        {
            if (_inspectModal == null || data == null) return;
            _inspectLocText.text = data.locationName;
            _inspectTitleText.text = data.title;
            _inspectWrittenText.text = data.writtenContent;
            _inspectStatementText.text = data.description;
            if (_inspectTagBtn != null) _inspectTagBtn.SetActive(!data.isCollected);
            OpenModal(_inspectModal);
        }

        private void HideInspectionCard()
        {
            if (_inspectModal != null) CloseModal(_inspectModal);
        }

        private void UpdateLuminolTimerUI(float remaining)
        {
            if (_luminolTimerPill == null) return;
            _luminolTimerPill.SetActive(remaining > 0.01f);
            if (_luminolTimerText != null) _luminolTimerText.text = $"LUMINOL GLOW  {remaining:F1}s";
        }

        private void TriggerSmartHint()
        {
            var gm = GameStateManager.Instance;
            if (gm == null || gm.activeCase == null) return;
            if (!gm.AreHintsEnabled)
            {
                ShowGamePrompt("PRO CSI MODE", "Smart Hints are disabled! Rely on your Lab Manual & forensic observations.", _accentAmber);
                return;
            }
            gm.hintsUsed++;

            foreach (var ev in gm.activeCase.evidenceItems)
            {
                if (!ev.isCollected)
                {
                    gm.TransitionToPhase(GamePhase.CrimeSceneExplorationState);
                    gm.SetCrimeSceneLocation(ev.locationKey);
                    if (ev.evidenceId == "ev_luminol_blood")
                        ShowGamePrompt("SMART HINT — LUMINOL GUIDE", $"1) Select LUMINOL SPRAY & tap the floor near {gm.ActiveLocations.luminolSpot} (25s timer).\n2) Switch to UV LIGHT. 3) Tap glowing trail & TAG.", _accentAmber);
                    else
                        ShowGamePrompt($"SMART HINT — {ev.locationName}", $"Tap \"{ev.title}\" to inspect & tag!" + (toolController != null && toolController.RoomHasBallisticsPoints() ? " (Also connect the 2 Red Ballistics points with LASER TRAJECTORY.)" : ""), _accentAmber);
                    return;
                }
            }

            foreach (var ev in gm.activeCase.evidenceItems)
            {
                if (!ev.isAnalyzed)
                {
                    gm.SelectLabStation(ev.targetStation);
                    ShowGamePrompt($"LAB HINT — STATION {ev.targetStation}", $"Analyze \"{ev.title}\" at Station {ev.targetStation}!", _accentCyan);
                    return;
                }
            }

            string culpritName = gm.GetSuspectName(gm.activeCase.primaryCulpritId);
            gm.TransitionToPhase(GamePhase.DeductionBoardState);
            ShowGamePrompt("FINAL DEDUCTION HINT", $"Link {gm.activeCase.requiredLinksToSolve}+ analyzed clues to {culpritName} and tap ACCUSE!", _accentGreen);
        }

        private void RefreshMissionLog()
        {
            var gm = GameStateManager.Instance;
            if (gm == null) return;
            int col = gm.GetCollectedCount(), ana = gm.GetAnalyzedCount(), tot = gm.GetTotalEvidenceCount();
            bool interrogated = InterrogationController.Instance != null && InterrogationController.Instance.HasUncoveredAnyMotive();

            if (_bagLabel != null) _bagLabel.text = $"BAG {col}/{tot}";
            if (_missionToggleLabel != null)
            {
                bool inScene = gm.currentPhase == GamePhase.CrimeSceneExplorationState;
                int displayCount = inScene ? col : ana;
                string arrow = _missionLogExpanded ? "▴" : "▾";
                _missionToggleLabel.text = $"{(inScene ? "CLUES" : "TESTS")} {displayCount}/{tot} {arrow}";
            }

            if (_missionToggleBtn != null)
            {
                var rt = _missionToggleBtn.GetComponent<RectTransform>();
                if (rt != null)
                {
                    float xMax = gm.AreHintsEnabled ? 0.62f : 1f;
                    SetRect(rt, new Vector2(0f, 0f), new Vector2(xMax, 1f), Vector2.zero, Vector2.zero);
                }
            }

            if (_missionLogText != null)
            {
                _missionLogText.text =
                    $"{(tot > 0 && col >= tot ? "[✓]" : "[ ]")} Tag Clues ({col}/{tot})\n" +
                    $"{(tot > 0 && ana >= tot ? "[✓]" : "[ ]")} Run Lab Tests ({ana}/{tot})\n" +
                    $"{(interrogated ? "[✓]" : "[ ]")} Interrogate Suspects\n" +
                    $"[ ] Accuse Culprit on Board";
            }
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.CaseSelectLobbyState) HideCasePopups();
            else if (_gamePromptToast != null) _gamePromptToast.SetActive(false); // it was about the last screen
            if (_lobbyPanel != null) _lobbyPanel.SetActive(phase == GamePhase.CaseSelectLobbyState);
            if (_crimeScenePanel != null) _crimeScenePanel.SetActive(phase == GamePhase.CrimeSceneExplorationState);
            if (_labPanel != null) _labPanel.SetActive(phase == GamePhase.ForensicLabState);
            if (_interrogatePanel != null) _interrogatePanel.SetActive(phase == GamePhase.InterrogationState);
            if (_deductionPanel != null) _deductionPanel.SetActive(phase == GamePhase.DeductionBoardState);
            if (_resolutionPanel != null) _resolutionPanel.SetActive(phase == GamePhase.CaseResolutionState);

            bool introPlaying = CaseBriefingIntroController.Instance != null && CaseBriefingIntroController.Instance.IsPlaying;
            bool showChrome = !introPlaying && phase != GamePhase.CaseSelectLobbyState && phase != GamePhase.CaseResolutionState;
            if (_topBarRect != null) _topBarRect.gameObject.SetActive(showChrome);
            if (_statusBannerRect != null) _statusBannerRect.gameObject.SetActive(showChrome);

            bool showMission = !introPlaying && (phase == GamePhase.CrimeSceneExplorationState || phase == GamePhase.ForensicLabState);
            if (_missionWidgetRoot != null) _missionWidgetRoot.SetActive(showMission);
            if (!showMission && _missionLogExpanded) SetMissionLogExpanded(false);

            ApplyResponsiveCrimeSceneLayout(force: true);
            ApplyResponsiveToastsLayout();
            RefreshMissionLog();

            if (_phaseButtons != null)
            {
                GamePhase[] phases = { GamePhase.CrimeSceneExplorationState, GamePhase.ForensicLabState, GamePhase.InterrogationState, GamePhase.DeductionBoardState };
                for (int i = 0; i < _phaseButtons.Length && i < phases.Length; i++) SetTabActive(_phaseButtons[i], phases[i] == phase);
            }

            _accuseArmedId = null;
            switch (phase) // the last message was about another screen
            {
                case GamePhase.CrimeSceneExplorationState: SetStatusBanner("Look around the scene. Tap a clue to inspect it."); break;
                case GamePhase.ForensicLabState: SetStatusBanner("Pick a station and test the clues you tagged."); break;
                case GamePhase.InterrogationState: SetStatusBanner("Question the suspects. Use lab results to break an alibi."); break;
                case GamePhase.DeductionBoardState: SetStatusBanner("Link the evidence to a suspect, then accuse."); break;
            }

            if (phase != GamePhase.CrimeSceneExplorationState)
            {
                HideBriefingIntroOverlay();
            }

            UpdateHeaderAndBannerVisibility();

            if (phase == GamePhase.CaseSelectLobbyState)
            {
                _restartArmedCaseId = null;
                RefreshCaseSelectLobby();
                ScrollLobbyToCurrentCase();
            }
            else if (phase == GamePhase.ForensicLabState)
            {
                ApplyResponsiveLabLayout(force: true);
                OnLabStationChanged(GameStateManager.Instance != null ? GameStateManager.Instance.activeLabStation : LabStationType.Chromatography);
            }
            else if (phase == GamePhase.InterrogationState)
            {
                _presentEvidenceOpen = false;
                var firstSuspect = GameStateManager.Instance?.activeCase?.suspects != null && GameStateManager.Instance.activeCase.suspects.Count > 0
                    ? GameStateManager.Instance.activeCase.suspects[0].suspectId
                    : "suspect_elena";
                InterrogationController.Instance?.SelectSuspect(firstSuspect);
                ApplyResponsiveInterrogateLayout();
                RefreshInterrogateSuspectButtons();
                RefreshInterrogationMotiveLabel();
                RefreshInterrogationButtons();
            }
            else if (phase == GamePhase.DeductionBoardState)
            {
                ApplyResponsiveDeductionLayout();
                RefreshDeductionBoard();
            }
        }

        private void BuildBriefingIntroOverlay()
        {
            _briefingIntroOverlay = new GameObject("BriefingIntroOverlay", typeof(RectTransform));
            _briefingIntroOverlay.transform.SetParent(transform, false);
            SetRect(_briefingIntroOverlay.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Top Cinema Letterbox Bar (extends to top screen edge; inner content stays strictly inside Safe Area)
            var topBar = new GameObject("TopLetterbox", typeof(RectTransform), typeof(Image));
            topBar.transform.SetParent(_briefingIntroOverlay.transform, false);
            topBar.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.04f, 0.94f);
            _briefingTopBarRect = topBar.GetComponent<RectTransform>();

            var topContent = new GameObject("TopSafeContent", typeof(RectTransform));
            topContent.transform.SetParent(topBar.transform, false);
            _briefingTopContentRect = topContent.GetComponent<RectTransform>();

            _briefingBadgeText = CreateText(topContent.transform, "BriefingBadge", "PILOT CASE 01 // LAB 4B — CASE BRIEFING", 22, FontStyle.Bold, _accentCyan, TextAnchor.MiddleLeft);
            _briefingBadgeText.resizeTextForBestFit = true;
            _briefingBadgeText.resizeTextMinSize = 15;
            _briefingBadgeText.resizeTextMaxSize = 23;
            _briefingBadgeText.horizontalOverflow = HorizontalWrapMode.Wrap;
            SetRect(_briefingBadgeText.rectTransform, new Vector2(0f, 0.05f), new Vector2(0.68f, 0.95f), Vector2.zero, new Vector2(-12f, 0f));

            // Dedicated Top-Right Corner Skip Button inside Safe Area (zero collision with subtitles)
            _briefingSkipBtn = CreateButton(topContent.transform, "SkipIntroBtn", "SKIP INTRO >>", new Color(0.14f, 0.24f, 0.38f, 0.98f), _accentAmber, () =>
            {
                CaseBriefingIntroController.Instance?.SkipIntro();
            }, 21);
            SetRect(_briefingSkipBtn.GetComponent<RectTransform>(), new Vector2(0.70f, 0.06f), new Vector2(1f, 0.94f), Vector2.zero, Vector2.zero);

            // Bottom Cinema Letterbox Bar + Full-Width Multi-Line Typewriter Subtitle Box
            var botBar = new GameObject("BottomLetterbox", typeof(RectTransform), typeof(Image));
            botBar.transform.SetParent(_briefingIntroOverlay.transform, false);
            botBar.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.04f, 0.95f);
            _briefingBotBarRect = botBar.GetComponent<RectTransform>();

            var botContent = new GameObject("BottomSafeContent", typeof(RectTransform));
            botContent.transform.SetParent(botBar.transform, false);
            _briefingBotContentRect = botContent.GetComponent<RectTransform>();

            _briefingSubtitleText = CreateText(botContent.transform, "SubtitleText", "", 26, FontStyle.Normal, new Color(0.96f, 0.98f, 1f), TextAnchor.MiddleCenter);
            _briefingSubtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _briefingSubtitleText.verticalOverflow = VerticalWrapMode.Overflow;
            _briefingSubtitleText.lineSpacing = 1.18f;
            _briefingSubtitleText.resizeTextForBestFit = true;
            _briefingSubtitleText.resizeTextMinSize = 20;
            _briefingSubtitleText.resizeTextMaxSize = 27;
            SetRect(_briefingSubtitleText.rectTransform, Vector2.zero, Vector2.one, new Vector2(18f, 10f), new Vector2(-18f, -10f));

            ApplyResponsiveBriefingLayout();
            _briefingIntroOverlay.SetActive(false);
        }

        private void ApplyResponsiveBriefingLayout()
        {
            if (_briefingIntroOverlay == null) return;

            var canvasRt = transform as RectTransform;
            float sw = Mathf.Max(1f, Screen.width);
            float sh = Mathf.Max(1f, Screen.height);
            Rect sa = Screen.safeArea;

            Vector2 safeMin = new Vector2(sa.xMin / sw, sa.yMin / sh);
            Vector2 safeMax = new Vector2(sa.xMax / sw, sa.yMax / sh);
            bool isPortrait = sh > sw;

            float canvasW = canvasRt != null && canvasRt.rect.width > 1f ? canvasRt.rect.width : (isPortrait ? 1080f : 1920f);
            float canvasH = canvasRt != null && canvasRt.rect.height > 1f ? canvasRt.rect.height : (isPortrait ? 1920f : 1080f);

            float leftSafeInset = safeMin.x * canvasW;
            float rightSafeInset = (1f - safeMax.x) * canvasW;
            float bottomSafeInset = safeMin.y * canvasH;
            float topSafeInset = (1f - safeMax.y) * canvasH;

            float topContentHeight = isPortrait ? 72f : 68f;
            float topBarTotalHeight = topSafeInset + topContentHeight + 16f;
            if (_briefingTopBarRect != null)
            {
                _briefingTopBarRect.anchorMin = new Vector2(0f, 1f);
                _briefingTopBarRect.anchorMax = new Vector2(1f, 1f);
                _briefingTopBarRect.pivot = new Vector2(0.5f, 1f);
                _briefingTopBarRect.anchoredPosition = Vector2.zero;
                _briefingTopBarRect.sizeDelta = new Vector2(0f, topBarTotalHeight);
            }
            if (_briefingTopContentRect != null)
            {
                _briefingTopContentRect.anchorMin = Vector2.zero;
                _briefingTopContentRect.anchorMax = Vector2.one;
                _briefingTopContentRect.offsetMin = new Vector2(leftSafeInset + 20f, 8f);
                _briefingTopContentRect.offsetMax = new Vector2(-(rightSafeInset + 20f), -(topSafeInset + 8f));
            }

            if (_briefingBadgeText != null && _briefingSkipBtn != null)
            {
                float skipShare = isPortrait ? 0.34f : 0.20f;
                SetRect(_briefingBadgeText.rectTransform, new Vector2(0f, 0.05f), new Vector2(1f - skipShare - 0.02f, 0.95f), Vector2.zero, Vector2.zero);
                SetRect(_briefingSkipBtn.GetComponent<RectTransform>(), new Vector2(1f - skipShare, 0.06f), new Vector2(1f, 0.94f), Vector2.zero, Vector2.zero);
            }

            float botContentHeight = isPortrait ? 228f : 158f;
            float botBarTotalHeight = bottomSafeInset + botContentHeight + 24f;
            if (_briefingBotBarRect != null)
            {
                _briefingBotBarRect.anchorMin = new Vector2(0f, 0f);
                _briefingBotBarRect.anchorMax = new Vector2(1f, 0f);
                _briefingBotBarRect.pivot = new Vector2(0.5f, 0f);
                _briefingBotBarRect.anchoredPosition = Vector2.zero;
                _briefingBotBarRect.sizeDelta = new Vector2(0f, botBarTotalHeight);
            }
            if (_briefingBotContentRect != null)
            {
                float horizPad = isPortrait ? 24f : 48f;
                _briefingBotContentRect.anchorMin = Vector2.zero;
                _briefingBotContentRect.anchorMax = Vector2.one;
                _briefingBotContentRect.offsetMin = new Vector2(leftSafeInset + horizPad, bottomSafeInset + 14f);
                _briefingBotContentRect.offsetMax = new Vector2(-(rightSafeInset + horizPad), -10f);
            }

            if (_briefingSubtitleText != null)
            {
                _briefingSubtitleText.resizeTextMinSize = isPortrait ? 20 : 19;
                _briefingSubtitleText.resizeTextMaxSize = isPortrait ? 28 : 25;
            }
        }

        private void ShowBriefingIntroOverlay()
        {
            _isBriefingIntroActive = true;
            var briefed = GameStateManager.Instance?.activeCase;
            if (_briefingBadgeText != null && briefed != null && briefed.evidenceItems.Count > 0)
                _briefingBadgeText.text = $"CASE {briefed.caseNumber:00} // {briefed.evidenceItems[0].locationName.ToUpperInvariant()} — CASE BRIEFING";
            if (_briefingIntroOverlay != null)
            {
                ApplyResponsiveBriefingLayout();
                _briefingIntroOverlay.SetActive(true);
                _briefingIntroOverlay.transform.SetAsLastSibling();
            }
            if (_crimeScenePanel != null) _crimeScenePanel.SetActive(false);
            if (_topBarRect != null) _topBarRect.gameObject.SetActive(false);
            if (_statusBannerRect != null) _statusBannerRect.gameObject.SetActive(false);
            if (_missionWidgetRoot != null) _missionWidgetRoot.SetActive(false);
            if (_gamePromptToast != null && _gamePromptToast.activeSelf)
            {
                if (_gamePromptRoutine != null) { StopCoroutine(_gamePromptRoutine); _gamePromptRoutine = null; }
                _gamePromptToast.SetActive(false);
            }
            if (_polaroidToast != null && _polaroidToast.activeSelf)
            {
                StopCoroutine(nameof(HidePolaroidAfterDelay));
                _polaroidToast.SetActive(false);
            }
        }

        private void UpdateBriefingSubtitle(string text)
        {
            if (_briefingSubtitleText != null) _briefingSubtitleText.text = text;
        }

        private void HideBriefingIntroOverlay()
        {
            _isBriefingIntroActive = false;
            if (_briefingIntroOverlay != null) _briefingIntroOverlay.SetActive(false);

            var gm = GameStateManager.Instance;
            GamePhase p = gm != null ? gm.currentPhase : GamePhase.CrimeSceneExplorationState;
            bool showChrome = p != GamePhase.CaseSelectLobbyState && p != GamePhase.CaseResolutionState;

            if (_topBarRect != null) _topBarRect.gameObject.SetActive(showChrome);
            if (_statusBannerRect != null) _statusBannerRect.gameObject.SetActive(showChrome);

            if (_crimeScenePanel != null && p == GamePhase.CrimeSceneExplorationState)
            {
                _crimeScenePanel.SetActive(true);
            }
            if (_missionWidgetRoot != null)
            {
                _missionWidgetRoot.SetActive(p == GamePhase.CrimeSceneExplorationState || p == GamePhase.ForensicLabState);
            }
            UpdateHeaderAndBannerVisibility();
        }

        private void OnLabStationChanged(LabStationType station)
        {
            foreach (var kv in _stationPanels)
                if (kv.Value != null) kv.Value.SetActive(kv.Key == station);
            foreach (var kv in _stationTabButtons) SetTabActive(kv.Value, kv.Key == station);
            if (_shownStation != station)
            {
                _shownStation = station; // the last message was about another station
                if (_labFeedbackText != null) _labFeedbackText.text = "Follow Step 1 on the highlighted 3D equipment.";
            }
            if (_whyMatterTooltip != null) _whyMatterTooltip.SetActive(false);
            if (station == LabStationType.ForensicMath) UpdateMathReadout();
            UpdateFormulaCoachBanner(station);
            RefreshLabGuideUI();
            if (_labScrollContent != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_labScrollContent);
            if (_labScrollRect != null && _labScrollContent != null)
            {
                // Not verticalNormalizedPosition: the first time the lab opens the sizes are not final yet
                _labScrollRect.StopMovement();
                _labScrollContent.anchoredPosition = Vector2.zero;
            }
        }

        private void RefreshLabGuideUI()
        {
            var gm = GameStateManager.Instance;
            if (gm == null || gm.currentPhase != GamePhase.ForensicLabState)
            {
                LabStepHighlighter.Instance?.Hide();
                return;
            }

            ILabStationGuided guided = gm.activeLabStation switch
            {
                LabStationType.Chromatography => chromatographyStation,
                LabStationType.FlameTest => flameTestStation,
                LabStationType.GelElectrophoresis => gelStation,
                LabStationType.BloodTyping => bloodTypingStation,
                LabStationType.ForensicMath => mathCalculator,
                LabStationType.FingerprintMatcher => fingerprintMatcher,
                _ => chromatographyStation
            };

            if (guided == null) return;
            var snap = guided.GetGuideSnapshot();

            if (_labAssistantTitle != null) _labAssistantTitle.text = $"LAB ASSISTANT: {snap.stationTitle.ToUpperInvariant()}";
            if (_whatIsHappeningText != null) _whatIsHappeningText.text = snap.whatIsHappening;
            if (_whyMatterText != null) _whyMatterText.text = snap.whyDoesThisMatter;

            if (_stepBadgeImages != null && _stepTitleTexts != null && snap.stepTitles != null)
            {
                for (int i = 0; i < 3 && i < snap.stepTitles.Length; i++)
                {
                    bool done = i < snap.activeStepIndex;
                    bool active = i == snap.activeStepIndex;

                    _stepBadgeImages[i].color = done
                        ? new Color(0.10f, 0.68f, 0.38f)
                        : (active ? new Color(0.95f, 0.62f, 0.10f) : new Color(0.16f, 0.22f, 0.30f));

                    if (_stepBadgeLabels != null && i < _stepBadgeLabels.Length)
                        _stepBadgeLabels[i].text = done ? "✓" : $"{i + 1}";

                    _stepTitleTexts[i].text = snap.stepTitles[i];
                    _stepTitleTexts[i].color = done
                        ? new Color(0.55f, 0.96f, 0.72f)
                        : (active ? Color.white : new Color(0.62f, 0.70f, 0.80f));
                }
            }

            LabStepHighlighter.Instance?.SetTarget(snap.targetObject, snap.targetActionHint);
            if (_labScrollContent != null) LayoutRebuilder.MarkLayoutForRebuild(_labScrollContent);
        }

        private void UpdateFormulaCoachBanner(LabStationType station)
        {
            if (_formulaCoachBanner == null || _formulaCoachText == null) return;
            bool coachEnabled = GameStateManager.Instance == null || GameStateManager.Instance.IsFormulaCoachEnabled;
            _formulaCoachBanner.SetActive(coachEnabled);
            if (!coachEnabled) return;

            _formulaCoachText.text = station switch
            {
                LabStationType.Chromatography => "FORMULA COACH: Rf = D_pigment / D_solvent  |  Compare Cyan, Magenta, Yellow & Black band heights.",
                LabStationType.FlameTest => "FORMULA COACH: Na+ Yellow | Cu2+ Emerald Green | K+ Lilac | Ca2+ Brick Red  |  pH < 7 Acidic, pH > 7 Alkaline.",
                LabStationType.GelElectrophoresis => "FORMULA COACH: Smaller bp DNA fragments migrate faster toward the (+) Red Anode.",
                LabStationType.BloodTyping => "FORMULA COACH: Agglutination = Antigen Present (Anti-A, Anti-B, Anti-Rh D-factor).",
                LabStationType.ForensicMath => "FORMULA COACH: theta = arcsin(W / L)  |  T(t) = T_env + (37.0 - T_env) * e^(-kt).",
                LabStationType.FingerprintMatcher => "FORMULA COACH: Align all 3 AFIS minutiae (Bifurcation, Ridge Ending, Loop/Whorl) before matching.",
                _ => "FORMULA COACH: Guided Student Mode Active."
            };
            if (_labScrollContent != null) LayoutRebuilder.MarkLayoutForRebuild(_labScrollContent);
        }

        private void RefreshTopBar()
        {
            var gm = GameStateManager.Instance;
            if (gm == null) return;
            if (gm.activeCase != null)
            {
                _fullCaseTitleText = $"{gm.activeCase.caseId}: {gm.activeCase.caseTitle.ToUpperInvariant()}";
                ApplyEllipsizedTitle();
            }
            int collected = gm.GetCollectedCount();
            int analyzed = gm.GetAnalyzedCount();
            int total = gm.GetTotalEvidenceCount();
            if (_evidenceCounterText != null)
                _evidenceCounterText.text = $"{collected}/{total} Tagged | {analyzed}/{total} Analyzed";
            if (_rankText != null)
            {
                string modeBadge = gm.IsProMode ? "PRO CSI" : "GUIDED";
                _rankText.text = $"{modeBadge} | {gm.GetRankTitle()} | {gm.xp} XP";
            }
            if (_evidenceXpBadgeText != null) _evidenceXpBadgeText.text = $"{gm.xp} XP";
            RefreshXp(gm);
            RefreshDifficultyDependentUI();
        }

        private void RefreshXp(GameStateManager gm)
        {
            int[] ranks = { 0, 200, 500, 900 }; // see GameStateManager.GetRankTitle
            int next = 1;
            while (next < ranks.Length && gm.xp >= ranks[next]) next++;
            float t = next == ranks.Length ? 1f : Mathf.InverseLerp(ranks[next - 1], ranks[next], gm.xp);
            if (_xpFill != null) _xpFill.anchorMax = new Vector2(t, 1f);

            int gained = gm.xp - _shownXp;
            string rank = gm.GetRankTitle();
            bool promoted = _shownRank != null && rank != _shownRank;
            _shownXp = gm.xp;
            _shownRank = rank;
            if (gained <= 0 || gm.currentPhase == GamePhase.CaseSelectLobbyState || !gameObject.activeInHierarchy) return;
            StartCoroutine(XpPopRoutine(gained));
            if (promoted) ShowGamePrompt("PROMOTED!", $"You are now a {rank}. Keep going, investigator!", _accentAmber);
        }

        /// <summary>"+50 XP" jumps up in the middle of the screen, then flies into the XP counter.</summary>
        private IEnumerator XpPopRoutine(int gained)
        {
            var txt = CreateText(_hudRoot, "XpPop", $"+{gained} XP", 54, FontStyle.Bold, _accentAmber, TextAnchor.MiddleCenter);
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rt = txt.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.6f);
            rt.sizeDelta = new Vector2(300f, 70f);
            Vector3 start = rt.position;
            Transform goal = _evidenceXpBadgeObj.activeInHierarchy ? _evidenceXpBadgeObj.transform : _rankText.transform;
            for (float t = 0f; t < 1.15f; t += Time.unscaledDeltaTime)
            {
                float grow = Mathf.Clamp01(t / 0.18f), fly = Mathf.Clamp01((t - 0.65f) / 0.5f);
                fly *= fly;
                float scale = Mathf.Lerp(0.3f, 1.2f, grow) - 0.2f * Mathf.Clamp01((t - 0.18f) / 0.12f);
                rt.localScale = Vector3.one * Mathf.Lerp(scale, 0.35f, fly);
                rt.position = Vector3.Lerp(start, goal.position, fly);
                yield return null;
            }
            Destroy(txt.gameObject);
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
            {
                goal.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(t / 0.25f * Mathf.PI));
                yield return null;
            }
            goal.localScale = Vector3.one;
        }

        private void RefreshDifficultyDependentUI()
        {
            var gm = GameStateManager.Instance;
            if (gm == null) return;
            if (_hintBtnObj != null) _hintBtnObj.SetActive(gm.AreHintsEnabled);
            RefreshMissionLog();
            UpdateFormulaCoachBanner(gm.activeLabStation);
        }

        private void OnActiveCaseChanged()
        {
            var gm = GameStateManager.Instance;
            if (gm?.activeCase == null) return;

            if (_chromInfoText != null && gm.activeCase.chromatographyParams?.crimeNoteRf != null && gm.activeCase.chromatographyParams.crimeNoteRf.Length >= 4)
            {
                float[] rf = gm.activeCase.chromatographyParams.crimeNoteRf;
                _chromInfoText.text = $"Crime Note Rf Profile: Cyan {rf[0]:F2} | Magenta {rf[1]:F2} | Yellow {rf[2]:F2} | Black {rf[3]:F2}\n3. Select Matching Suspect Pen:";
            }

            for (int i = 0; i < _suspectMatchRows.Count; i++)
            {
                PopulateSuspectMatchRow(_suspectMatchRows[i], _suspectMatchCallbacks[i]);
            }
            RefreshLocationTabs();
            RefreshInterrogateSuspectButtons();
            RefreshTopBar();
            RefreshMissionLog();
            RefreshDeductionBoard();
            if (_deductionFeedbackText != null) _deductionFeedbackText.text = "Tap an analyzed evidence card to start linking.";
            UpdateMathReadout();
            SetStatusBanner($"Loaded {gm.activeCase.caseId}: {gm.activeCase.caseTitle} ({(gm.IsProMode ? "Pro CSI Mode" : "Guided Student Mode")}).");
        }

        private void BuildCaseSelectLobbyPanel()
        {
            _lobbyPanel = new GameObject("CaseSelectLobbyPanel", typeof(RectTransform));
            _lobbyPanel.transform.SetParent(_hudRoot, false);
            SetRect(_lobbyPanel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // The backdrop reaches past the safe area, so the 3D scene never shows at the screen edges
            var bleed = new GameObject("LobbyBackdrop", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            bleed.transform.SetParent(_lobbyPanel.transform, false);
            bleed.GetComponent<Image>().color = new Color(0.02f, 0.035f, 0.065f, 1f);
            SetRect(bleed.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(-300f, -300f), new Vector2(300f, 300f));
            _lobbyBackdrop = CreateCoverPhoto(bleed.transform, new Color(0.30f, 0.42f, 0.55f, 0.55f));
            var shade = new GameObject("Shade", typeof(RectTransform), typeof(Image));
            shade.transform.SetParent(bleed.transform, false);
            shade.GetComponent<Image>().sprite = UITheme.FadeUp;
            shade.GetComponent<Image>().color = new Color(0.02f, 0.035f, 0.065f, 1f);
            shade.GetComponent<Image>().raycastTarget = false;
            SetRect(shade.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var title = CreateText(_lobbyPanel.transform, "LobbyHeader", "FORENSIC<color=#00F0FF>LAB</color>", 64, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            _lobbyTitleRect = title.rectTransform;
            var sub = CreateText(_lobbyPanel.transform, "LobbySub", "C R I M E   S C E N E   U N I T", 18, FontStyle.Bold, _accentAmber, TextAnchor.MiddleCenter);
            _lobbySubRect = sub.rectTransform;

            var progress = CreateGlassPanel(_lobbyPanel.transform, "CampaignProgress", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, amberBorder: true);
            _lobbyProgressRect = progress.GetComponent<RectTransform>();
            CreateIcon(progress.transform, UIIcon.Star, _accentAmber, new Vector2(0f, 0.5f), new Vector2(30f, 0f), 30f);
            _lobbySolvedText = CreateText(progress.transform, "SolvedText", "", 20, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            SetRect(_lobbySolvedText.rectTransform, Vector2.zero, Vector2.one, new Vector2(56f, 16f), new Vector2(-14f, -2f));
            _lobbySolvedFill = CreateBar(progress.transform, _accentAmber, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(56f, 11f), new Vector2(-16f, 17f));

            _lobbyModeRow = CreateEvenStrip(_lobbyPanel.transform, "ModeRow", 10f, 0);
            _guidedModeBtn = CreateIconButton(_lobbyModeRow, "GuidedModeBtn", UIIcon.Hint, "GUIDED", Color.white, Color.white, () =>
            {
                GameStateManager.Instance?.SetDifficultyMode(DifficultyMode.GuidedStudent);
                RefreshCaseSelectLobby();
            }, 24, isTabButton: true);
            ShareWidth(_guidedModeBtn);
            _proModeBtn = CreateIconButton(_lobbyModeRow, "ProModeBtn", UIIcon.Star, "PRO CSI", Color.white, Color.white, () =>
            {
                GameStateManager.Instance?.SetDifficultyMode(DifficultyMode.ProCSI);
                RefreshCaseSelectLobby();
            }, 24, isTabButton: true);
            ShareWidth(_proModeBtn);
            _lobbyModeDescText = CreateText(_lobbyPanel.transform, "ModeDesc", "", 18, FontStyle.Normal, new Color(0.76f, 0.85f, 0.94f), TextAnchor.MiddleCenter);
            _lobbyModeDescRect = _lobbyModeDescText.rectTransform;

            var scrollObj = new GameObject("LobbyCaseScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect), typeof(CardSnapScroll));
            scrollObj.transform.SetParent(_lobbyPanel.transform, false);
            scrollObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f); // catches swipes between the cards
            var gridObj = new GameObject("LobbyCaseGrid", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            gridObj.transform.SetParent(scrollObj.transform, false);
            gridObj.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var gridRt = gridObj.GetComponent<RectTransform>();
            gridRt.anchorMin = new Vector2(0f, 0f); gridRt.anchorMax = new Vector2(0f, 1f); gridRt.pivot = new Vector2(0f, 0.5f);
            gridRt.offsetMin = Vector2.zero; gridRt.offsetMax = Vector2.zero;
            _lobbyScroll = scrollObj.GetComponent<ScrollRect>();
            _lobbyScroll.horizontal = true; _lobbyScroll.vertical = false; _lobbyScroll.scrollSensitivity = 40f;
            _lobbyScroll.viewport = scrollObj.GetComponent<RectTransform>();
            _lobbyScroll.content = gridRt;
            _lobbyCaseLayout = gridObj.GetComponent<HorizontalLayoutGroup>();
            _lobbyCaseLayout.spacing = LobbyCardGap;
            _lobbyCaseLayout.childControlWidth = _lobbyCaseLayout.childControlHeight = true;
            _lobbyCaseLayout.childForceExpandWidth = false; _lobbyCaseLayout.childForceExpandHeight = true;
            _lobbyCaseGrid = gridObj.transform;
            _lobbySnap = scrollObj.GetComponent<CardSnapScroll>();
            _lobbySnap.OnIndexChanged += OnLobbyCardChanged;

            var dots = new GameObject("LobbyDots", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            dots.transform.SetParent(_lobbyPanel.transform, false);
            var dotsLayout = dots.GetComponent<HorizontalLayoutGroup>();
            dotsLayout.spacing = 10f; dotsLayout.childAlignment = TextAnchor.MiddleCenter;
            dotsLayout.childControlWidth = dotsLayout.childControlHeight = false;
            dotsLayout.childForceExpandWidth = dotsLayout.childForceExpandHeight = false;
            _lobbyDots = dots.transform;

            var footer = new GameObject("LobbyFooter", typeof(RectTransform));
            footer.transform.SetParent(_lobbyPanel.transform, false);
            _lobbyFooterRow = footer.GetComponent<RectTransform>();
            var unlockAllBtn = CreateIconButton(footer.transform, "UnlockAllBtn", UIIcon.Lock, "TEACHER: UNLOCK ALL CASES", new Color(0.09f, 0.14f, 0.22f, 0.96f), new Color(0.68f, 0.79f, 0.90f), () =>
            {
                GameStateManager.Instance?.UnlockAllCasesForPreview();
                RefreshCaseSelectLobby();
            }, 18);
            SetRect(unlockAllBtn.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-76f, 0f));
            var soundBtn = CreateSoundButton(footer.transform, 20);
            SetRect(soundBtn.GetComponent<RectTransform>(), new Vector2(1f, 0f), Vector2.one, new Vector2(-66f, 0f), Vector2.zero);

            ApplyLobbyLayout(IsPortrait);
            RefreshCaseSelectLobby();
        }

        /// <summary>Portrait: everything in one column. Landscape: title and modes on the left, the case files on the right.</summary>
        private void ApplyLobbyLayout(bool isPortrait)
        {
            if (_lobbyPanel == null) return;
            float right = isPortrait ? 1f : 0.32f;
            void Top(RectTransform rt, float top, float height) =>
                SetRect(rt, new Vector2(0f, 1f), new Vector2(right, 1f), new Vector2(24f, -(top + height)), new Vector2(-24f, -top));
            Top(_lobbyTitleRect, 18f, 74f);
            Top(_lobbySubRect, 90f, 26f);
            Top(_lobbyProgressRect, 130f, 60f);
            Top(_lobbyModeRow, 204f, 66f);
            Top(_lobbyModeDescRect, 274f, isPortrait ? 30f : 56f);
            SetRect(_lobbyFooterRow, Vector2.zero, new Vector2(right, 0f), new Vector2(24f, 16f), new Vector2(-24f, 74f));

            var scroll = _lobbyScroll.GetComponent<RectTransform>();
            var dots = (RectTransform)_lobbyDots;
            if (isPortrait)
            {
                SetRect(scroll, Vector2.zero, Vector2.one, new Vector2(0f, 122f), new Vector2(0f, -318f));
                SetRect(dots, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, 88f), new Vector2(0f, 112f));
            }
            else
            {
                SetRect(scroll, new Vector2(right, 0f), Vector2.one, new Vector2(0f, 52f), new Vector2(0f, -18f));
                SetRect(dots, new Vector2(right, 0f), new Vector2(1f, 0f), new Vector2(0f, 16f), new Vector2(0f, 40f));
            }
            int side = isPortrait ? 48 : 16;
            _lobbyCaseLayout.padding = new RectOffset(side, side, 0, 0);
            _lobbySnap.step = LobbyCardWidth + LobbyCardGap;
        }

        private void OnLobbyCardChanged(int index)
        {
            var gm = GameStateManager.Instance;
            if (gm == null || index >= gm.campaignCases.Count) return;
            SetCoverPhoto(_lobbyBackdrop, UITheme.CaseArt(gm.campaignCases[index].caseId));
            for (int i = 0; i < _lobbyDots.childCount; i++)
                _lobbyDots.GetChild(i).GetComponent<Image>().color = i == index ? _accentCyan : new Color(1f, 1f, 1f, 0.25f);
        }

        /// <summary>A photo that fills its parent and keeps its proportions. The parent must cut off what sticks out.</summary>
        private static RawImage CreateCoverPhoto(Transform parent, Color tint)
        {
            var go = new GameObject("Photo", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
            go.transform.SetParent(parent, false);
            var photo = go.GetComponent<RawImage>();
            photo.color = tint;
            photo.raycastTarget = false;
            go.GetComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            return photo;
        }

        private static void SetCoverPhoto(RawImage photo, Texture2D art)
        {
            photo.enabled = art != null;
            photo.texture = art;
            if (art != null) photo.GetComponent<AspectRatioFitter>().aspectRatio = (float)art.width / art.height;
        }

        /// <summary>Brings the first unsolved case into view.</summary>
        private void ScrollLobbyToCurrentCase()
        {
            var gm = GameStateManager.Instance;
            if (_lobbySnap == null || gm == null) return;
            int index = gm.campaignCases.FindIndex(c => c != null && gm.IsCaseUnlocked(c.caseId) && !gm.IsCaseCompleted(c.caseId));
            Canvas.ForceUpdateCanvases();
            _lobbySnap.JumpTo(Mathf.Max(0, index));
        }

        private void RefreshCaseSelectLobby()
        {
            var gm = GameStateManager.Instance;
            if (_lobbyCaseGrid == null || gm == null) return;

            bool isPro = gm.IsProMode;
            SetTabActive(_guidedModeBtn, !isPro);
            SetTabActive(_proModeBtn, isPro);
            if (isPro) _proModeBtn.GetComponent<Image>().color = new Color(0.62f, 0.14f, 0.22f);
            _lobbyModeDescText.text = isPro
                ? "No hints. A wrong guess costs 25 XP."
                : "Hints and the formula coach help you along.";

            int solved = gm.campaignCases.Count(c => c != null && gm.IsCaseCompleted(c.caseId));
            _lobbySolvedText.text = $"CASES SOLVED  {solved} / {gm.campaignCases.Count}";
            _lobbySolvedFill.anchorMax = new Vector2(solved / (float)Mathf.Max(1, gm.campaignCases.Count), 1f);

            foreach (Transform c in _lobbyCaseGrid) Destroy(c.gameObject);
            foreach (var c in gm.campaignCases)
                if (c != null) CreateLobbyCard(gm, c);

            while (_lobbyDots.childCount < gm.campaignCases.Count)
            {
                var dot = new GameObject("Dot", typeof(RectTransform), typeof(Image));
                dot.transform.SetParent(_lobbyDots, false);
                dot.GetComponent<Image>().sprite = ProceduralUITextures.GetPillBadgeSprite();
                dot.GetComponent<RectTransform>().sizeDelta = new Vector2(14f, 14f);
            }
            _lobbySnap.count = gm.campaignCases.Count;
            OnLobbyCardChanged(_lobbySnap.Index);
        }

        private void CreateLobbyCard(GameStateManager gm, CaseDataSO c)
        {
            bool unlocked = gm.IsCaseUnlocked(c.caseId);
            bool completed = gm.IsCaseCompleted(c.caseId);
            var save = unlocked ? CaseSave.Load(c.caseId) : null;
            var cardColor = new Color(0.045f, 0.075f, 0.125f, 1f);
            bool portrait = IsPortrait;
            float split = portrait ? 0.37f : 0.56f; // photo above, text below
            float tagsHeight = portrait ? 28f : 40f;

            var card = CreateGlassPanel(_lobbyCaseGrid, $"LobbyCard_{c.caseId}", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, amberBorder: save != null);
            card.GetComponent<Image>().color = cardColor;
            AddLayoutElement(card, minWidth: LobbyCardWidth, preferredWidth: LobbyCardWidth);

            var frame = new GameObject("PhotoFrame", typeof(RectTransform), typeof(RectMask2D));
            frame.transform.SetParent(card.transform, false);
            SetRect(frame.GetComponent<RectTransform>(), new Vector2(0f, split), Vector2.one, new Vector2(8f, 0f), new Vector2(-8f, -8f));
            SetCoverPhoto(CreateCoverPhoto(frame.transform, unlocked ? Color.white : new Color(0.22f, 0.25f, 0.30f)), UITheme.CaseArt(c.caseId));
            var fade = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            fade.transform.SetParent(frame.transform, false);
            fade.GetComponent<Image>().sprite = UITheme.FadeUp;
            fade.GetComponent<Image>().color = cardColor;
            fade.GetComponent<Image>().raycastTarget = false;
            SetRect(fade.GetComponent<RectTransform>(), Vector2.zero, new Vector2(1f, 0.7f), Vector2.zero, Vector2.zero);
            if (!unlocked) CreateIcon(frame.transform, UIIcon.Lock, new Color(0.80f, 0.86f, 0.92f, 0.9f), new Vector2(0.5f, 0.62f), Vector2.zero, 84f);

            // Status, stamped across the corner of the file
            string status = save != null ? "IN PROGRESS" : completed ? "SOLVED" : unlocked ? "NEW CASE" : "LOCKED";
            Color ink = save != null ? _accentAmber : completed ? _accentGreen : unlocked ? _accentCyan : new Color(0.70f, 0.74f, 0.80f);
            var stamp = CreateGlassPanel(card.transform, "Stamp", Vector2.one, Vector2.one, new Vector2(-104f, -44f), new Vector2(164f, 42f), amberBorder: save != null);
            stamp.GetComponent<Image>().color = new Color(0.03f, 0.05f, 0.09f, 0.92f);
            stamp.transform.localRotation = Quaternion.Euler(0f, 0f, -5f);
            var stampText = CreateText(stamp.transform, "StampText", status, 20, FontStyle.Bold, ink, TextAnchor.MiddleCenter);
            SetRect(stampText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var number = CreateText(card.transform, "Number", $"CASE FILE {c.caseNumber:00}", 22, FontStyle.Bold, _accentAmber, TextAnchor.LowerLeft);
            SetRect(number.rectTransform, new Vector2(0f, split), new Vector2(1f, split), new Vector2(26f, 56f), new Vector2(-26f, 88f));
            var title = CreateText(card.transform, "Title", c.caseTitle, 40, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 24; title.resizeTextMaxSize = 40;
            title.verticalOverflow = VerticalWrapMode.Truncate; // lets the best fit shrink it
            SetRect(title.rectTransform, new Vector2(0f, split), new Vector2(1f, split), new Vector2(26f, 2f), new Vector2(-26f, 56f));

            var tags = CreateText(card.transform, "Tags", c.caseTagline.Replace("Free Pilot • ", ""), 18, FontStyle.Bold, _accentCyan, TextAnchor.UpperLeft);
            tags.resizeTextForBestFit = true; tags.resizeTextMinSize = 14; tags.resizeTextMaxSize = 18;
            tags.verticalOverflow = VerticalWrapMode.Truncate;
            SetRect(tags.rectTransform, new Vector2(0f, split), new Vector2(1f, split), new Vector2(26f, -(4f + tagsHeight)), new Vector2(-26f, -4f));
            var brief = CreateText(card.transform, "Brief", c.briefing, 22, FontStyle.Normal, new Color(0.82f, 0.88f, 0.95f), TextAnchor.UpperLeft);
            brief.resizeTextForBestFit = true; brief.resizeTextMinSize = 14; brief.resizeTextMaxSize = 22;
            brief.verticalOverflow = VerticalWrapMode.Truncate;
            brief.lineSpacing = 1.12f;
            SetRect(brief.rectTransform, Vector2.zero, new Vector2(1f, split), new Vector2(26f, save != null ? 166f : 124f), new Vector2(-26f, -(12f + tagsHeight)));

            if (save != null)
            {
                int total = c.evidenceItems.Count;
                var clues = CreateText(card.transform, "Clues", $"CLUES {save.collected.Count}/{total}     TESTS {save.analyzed.Count}/{total}     {save.xp} XP", 18, FontStyle.Bold, _accentAmber, TextAnchor.MiddleLeft);
                SetRect(clues.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(26f, 132f), new Vector2(-26f, 160f));
                var fill = CreateBar(card.transform, _accentAmber, Vector2.zero, new Vector2(1f, 0f), new Vector2(26f, 122f), new Vector2(-26f, 128f));
                fill.anchorMax = new Vector2((save.collected.Count + save.analyzed.Count) / (2f * Mathf.Max(1, total)), 1f);
            }

            string caseId = c.caseId;
            var play = CreateIconButton(card.transform, $"Launch_{caseId}", unlocked ? UIIcon.Play : UIIcon.Lock,
                save != null ? "CONTINUE" : completed ? "PLAY AGAIN" : unlocked ? "START CASE" : $"SOLVE CASE {c.caseNumber - 1:00} FIRST",
                unlocked ? new Color(0.06f, 0.62f, 0.42f) : new Color(0.13f, 0.17f, 0.23f), unlocked ? Color.white : new Color(0.62f, 0.68f, 0.76f), () =>
            {
                if (gm.IsCaseUnlocked(caseId) && !gm.ResumeCase(caseId))
                    gm.StartCase(caseId, gm.difficultyMode);
            }, unlocked ? 28 : 20);
            play.interactable = unlocked;
            SetRect(play.GetComponent<RectTransform>(), Vector2.zero, new Vector2(1f, 0f), new Vector2(20f, 20f), new Vector2(save != null ? -178f : -20f, 104f));
            if (unlocked && !completed)
            {
                var glow = new GameObject("Glow", typeof(RectTransform), typeof(Image), typeof(UIPulse));
                glow.transform.SetParent(play.transform, false);
                var glowImage = glow.GetComponent<Image>();
                glowImage.sprite = ProceduralUITextures.GetRaisedButtonSprite();
                glowImage.type = Image.Type.Sliced;
                glowImage.raycastTarget = false;
                glow.GetComponent<UIPulse>().low = 0f;
                glow.GetComponent<UIPulse>().high = 0.16f;
                SetRect(glow.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            if (save == null) return;
            bool armed = _restartArmedCaseId == caseId;
            var restart = CreateButton(card.transform, $"Restart_{caseId}", armed ? "TAP AGAIN\nTO ERASE" : "START\nOVER",
                armed ? new Color(0.62f, 0.14f, 0.18f) : new Color(0.12f, 0.18f, 0.28f), Color.white, () =>
            {
                if (_restartArmedCaseId == caseId)
                {
                    gm.StartCase(caseId, gm.difficultyMode);
                    return;
                }
                _restartArmedCaseId = caseId;
                RefreshCaseSelectLobby();
            }, 18);
            SetRect(restart.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-168f, 20f), new Vector2(-20f, 104f));
        }

        private void SetStatusBanner(string msg) { if (_statusBannerText != null) _statusBannerText.text = msg; }
        private void SetLabFeedback(string msg)
        {
            if (_labFeedbackText != null) _labFeedbackText.text = msg;
            if (_labScrollContent != null) LayoutRebuilder.MarkLayoutForRebuild(_labScrollContent);
        }

        private GameObject CreateGlassPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, bool amberBorder = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = ProceduralUITextures.GetGlassPanelSprite(amberBorder);
            img.type = Image.Type.Sliced;
            img.color = _glassBg;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.anchoredPosition = anchoredPos; rt.sizeDelta = sizeDelta;
            return go;
        }

        private GamePopupAnimator AttachPopupAnimator(GameObject modal, bool withBackdrop = true)
        {
            var anim = modal.GetComponent<GamePopupAnimator>();
            if (anim == null) anim = modal.AddComponent<GamePopupAnimator>();
            if (withBackdrop && modal.transform.parent != null)
            {
                var bgGo = new GameObject($"{modal.name}_Backdrop", typeof(RectTransform), typeof(Image));
                bgGo.transform.SetParent(modal.transform.parent, false);
                bgGo.transform.SetSiblingIndex(modal.transform.GetSiblingIndex());
                var rt = bgGo.GetComponent<RectTransform>();
                SetRect(rt, Vector2.zero, Vector2.one, new Vector2(-300f, -300f), new Vector2(300f, 300f)); // also behind the status bar
                var img = bgGo.GetComponent<Image>();
                img.color = new Color(0.01f, 0.02f, 0.05f, 0f);
                img.raycastTarget = true;
                bgGo.SetActive(false);
                anim.backdropOverlay = bgGo;
            }
            return anim;
        }

        private static void OpenModal(GameObject modal)
        {
            if (modal == null) return;
            var anim = modal.GetComponent<GamePopupAnimator>();
            if (anim != null) anim.OpenAnimated();
            else modal.SetActive(true);
        }

        private static void CloseModal(GameObject modal)
        {
            if (modal == null) return;
            var anim = modal.GetComponent<GamePopupAnimator>();
            if (anim != null) anim.CloseAnimated();
            else modal.SetActive(false);
        }

        private Text CreateText(Transform parent, string name, string content, int size, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            bool bold = style == FontStyle.Bold || style == FontStyle.BoldAndItalic;
            txt.font = !bold ? UITheme.Regular : size >= 26 ? UITheme.Bold : UITheme.Medium; // real weights, not a smeared copy
            txt.fontStyle = style == FontStyle.Italic ? FontStyle.Italic : FontStyle.Normal;
            txt.text = content; txt.fontSize = size; txt.color = color; txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap; txt.verticalOverflow = VerticalWrapMode.Overflow;

            float lum = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
            if (lum > 0.30f)
            {
                var shadow = go.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
                shadow.effectDistance = new Vector2(1f, -1f);
            }
            return txt;
        }

        private Button CreateButton(Transform parent, string name, string label, Color bgColor, Color textColor, UnityEngine.Events.UnityAction onClick, int fontSize = 21, bool isTabButton = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = ProceduralUITextures.GetRaisedButtonSprite();
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            var btn = go.GetComponent<Button>();
            var tactile = go.AddComponent<TactileGameButton>();
            if (isTabButton)
            {
                tactile.playClickSound = false;
                btn.onClick.AddListener(() => ForensicAudioManager.Instance?.PlayTabSwitch());
            }
            if (onClick != null) btn.onClick.AddListener(onClick);

            var txt = CreateText(go.transform, "Label", label, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 13;
            txt.resizeTextMaxSize = fontSize;
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, new Vector2(8, 5), new Vector2(-8, -4));
            return btn;
        }

        private Image CreateIcon(Transform parent, UIIcon icon, Color color, Vector2 anchor, Vector2 position, float size)
        {
            var go = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = UITheme.Icon(icon);
            img.color = color;
            img.raycastTarget = false;
            img.preserveAspect = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(size, size);
            return img;
        }

        /// <summary>A button with an icon above or left of its label. With an empty label the icon is centred.</summary>
        private Button CreateIconButton(Transform parent, string name, UIIcon icon, string label, Color bgColor, Color color, UnityEngine.Events.UnityAction onClick, int fontSize, bool iconOnTop = false, bool isTabButton = false)
        {
            var btn = CreateButton(parent, name, label, bgColor, color, onClick, fontSize, isTabButton);
            var text = btn.GetComponentInChildren<Text>().rectTransform;
            if (string.IsNullOrEmpty(label))
            {
                CreateIcon(btn.transform, icon, color, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), 30f);
            }
            else if (iconOnTop)
            {
                CreateIcon(btn.transform, icon, color, new Vector2(0.5f, 0.64f), Vector2.zero, 34f);
                SetRect(text, new Vector2(0f, 0f), new Vector2(1f, 0.40f), new Vector2(2f, 5f), new Vector2(-2f, 0f));
            }
            else
            {
                CreateIcon(btn.transform, icon, color, new Vector2(0f, 0.5f), new Vector2(26f, 1f), 26f);
                text.offsetMin = new Vector2(42f, 5f);
            }
            return btn;
        }

        /// <summary>The selected tab or tool is lit and underlined, the others are dim.</summary>
        private void SetTabActive(Button btn, bool active)
        {
            if (btn == null) return;
            btn.GetComponent<Image>().color = active ? new Color(0.04f, 0.46f, 0.62f, 1f) : new Color(0.09f, 0.14f, 0.22f, 0.96f);
            Color ink = active ? Color.white : new Color(0.68f, 0.79f, 0.90f, 1f);
            btn.GetComponentInChildren<Text>().color = ink;
            var icon = btn.transform.Find("Icon");
            if (icon != null) icon.GetComponent<Image>().color = ink;
            var bar = btn.transform.Find("ActiveBar");
            if (bar == null)
            {
                var go = new GameObject("ActiveBar", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(btn.transform, false);
                go.GetComponent<Image>().color = _accentCyan;
                go.GetComponent<Image>().raycastTarget = false;
                SetRect(go.GetComponent<RectTransform>(), new Vector2(0.22f, 0f), new Vector2(0.78f, 0f), new Vector2(0f, 3f), new Vector2(0f, 6f));
                bar = go.transform;
            }
            bar.gameObject.SetActive(active);
        }

        /// <summary>A row that always shows all of its buttons, each with the same width. Add them with ShareWidth.</summary>
        private RectTransform CreateEvenStrip(Transform parent, string name, float spacing, int pad)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.padding = new RectOffset(pad, pad, pad, pad);
            hlg.childControlWidth = hlg.childControlHeight = true;
            hlg.childForceExpandWidth = hlg.childForceExpandHeight = true;
            var rt = go.GetComponent<RectTransform>();
            SetRect(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return rt;
        }

        private static void ShareWidth(Button btn) => AddLayoutElement(btn.gameObject, minWidth: 0f, preferredWidth: 0f, flexibleWidth: 1f);

        /// <summary>A thin progress bar. Set anchorMax.x of the result to the progress, 0 to 1.</summary>
        private RectTransform CreateBar(Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform Part(Transform p, string name, Color c)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(p, false);
                var img = go.GetComponent<Image>();
                img.color = c;
                img.raycastTarget = false;
                return go.GetComponent<RectTransform>();
            }
            var track = Part(parent, "Bar", new Color(1f, 1f, 1f, 0.14f));
            SetRect(track, anchorMin, anchorMax, offsetMin, offsetMax);
            var fill = Part(track, "Fill", color);
            SetRect(fill, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            return fill;
        }

        private Slider CreateSlider(Transform parent, string name, float min, float max, float val, UnityEngine.Events.UnityAction<float> onChanged)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            var bgImg = bg.GetComponent<Image>();
            bgImg.sprite = ProceduralUITextures.GetPillBadgeSprite();
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(0.15f, 0.22f, 0.30f, 1f);
            SetRect(bg.GetComponent<RectTransform>(), new Vector2(0, 0.41f), new Vector2(1, 0.59f), Vector2.zero, Vector2.zero);
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            var slideArea = new GameObject("HandleArea", typeof(RectTransform));
            slideArea.transform.SetParent(go.transform, false);
            SetRect(slideArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-16f, 0f));
            handle.transform.SetParent(slideArea.transform, false);
            var hImg = handle.GetComponent<Image>();
            hImg.sprite = ProceduralUITextures.GetRaisedButtonSprite();
            hImg.type = Image.Type.Sliced;
            hImg.color = _accentCyan;
            var hrt = handle.GetComponent<RectTransform>(); hrt.sizeDelta = new Vector2(32f, -14f); // the slider stretches it to its own height
            var slider = go.GetComponent<Slider>(); slider.minValue = min; slider.maxValue = max; slider.value = val;
            slider.targetGraphic = hImg; slider.handleRect = hrt; slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        }
    }
}
