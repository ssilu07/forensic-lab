using System;
using UnityEngine;
using UnityEngine.UI;

namespace ForensicLab.UI
{
    /// <summary>
    /// Dynamically applies Screen.safeArea to a child SafeAreaRoot container and adapts
    /// CanvasScaler settings between Portrait and Landscape orientations on mobile devices.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public class MobileSafeAreaFitter : MonoBehaviour
    {
        public static readonly Vector2 PortraitReferenceResolution = new Vector2(1080f, 1920f);
        public static readonly Vector2 LandscapeReferenceResolution = new Vector2(1920f, 1080f);
        public const float PortraitMatchWidthOrHeight = 0f;
        public const float LandscapeMatchWidthOrHeight = 0.5f;

        [SerializeField] private CanvasScaler _canvasScaler;
        [SerializeField] private RectTransform _safeAreaRoot;

        private Rect _lastSafeArea = new Rect(-1f, -1f, -1f, -1f);
        private Vector2Int _lastScreenSize = new Vector2Int(-1, -1);
        private bool _hasInitialized;

        /// <summary>
        /// True when the current viewport is Portrait (width &lt; height).
        /// </summary>
        public bool IsPortrait { get; private set; }

        /// <summary>
        /// The SafeArea-bounded RectTransform that all HUD panels should be parented under.
        /// </summary>
        public RectTransform SafeAreaRoot => _safeAreaRoot;

        /// <summary>
        /// Last applied screen safe area in screen pixels.
        /// </summary>
        public Rect LastSafeArea => _lastSafeArea;

        /// <summary>
        /// Last applied screen pixel dimensions.
        /// </summary>
        public Vector2Int LastScreenSize => _lastScreenSize;

        /// <summary>
        /// Invoked whenever orientation changes between Portrait (true) and Landscape (false).
        /// </summary>
        public event Action<bool> OnOrientationChanged;

        /// <summary>
        /// Invoked whenever screen size, safe area, or orientation changes.
        /// Parameters: (safeArea, isPortrait).
        /// </summary>
        public event Action<Rect, bool> OnLayoutMetricsChanged;

        private void Awake()
        {
            EnsureComponents();
        }

        private void Start()
        {
            RefreshLayout(forceNotify: true);
        }

        private void Update()
        {
            if (Screen.width != _lastScreenSize.x ||
                Screen.height != _lastScreenSize.y ||
                Screen.safeArea != _lastSafeArea)
            {
                RefreshLayout(forceNotify: false);
            }
        }

        /// <summary>
        /// Ensures a CanvasScaler and child SafeAreaRoot RectTransform exist and are configured.
        /// </summary>
        public RectTransform EnsureSafeAreaRoot(Transform canvasTransform = null)
        {
            Transform root = canvasTransform != null ? canvasTransform : transform;

            if (_canvasScaler == null)
            {
                _canvasScaler = root.GetComponent<CanvasScaler>();
                if (_canvasScaler == null)
                    _canvasScaler = root.gameObject.AddComponent<CanvasScaler>();
            }

            if (_safeAreaRoot == null)
            {
                Transform existing = root.Find("SafeAreaRoot");
                if (existing != null)
                {
                    _safeAreaRoot = existing as RectTransform;
                }
            }

            if (_safeAreaRoot == null)
            {
                var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform));
                safeGo.transform.SetParent(root, false);
                safeGo.transform.SetAsFirstSibling();
                _safeAreaRoot = safeGo.GetComponent<RectTransform>();
                _safeAreaRoot.anchorMin = Vector2.zero;
                _safeAreaRoot.anchorMax = Vector2.one;
                _safeAreaRoot.offsetMin = Vector2.zero;
                _safeAreaRoot.offsetMax = Vector2.zero;
                _safeAreaRoot.pivot = new Vector2(0.5f, 0.5f);
            }

            return _safeAreaRoot;
        }

        private void EnsureComponents()
        {
            EnsureSafeAreaRoot(transform);
        }

        /// <summary>
        /// Reads current Screen.width, Screen.height, and Screen.safeArea and applies layout.
        /// </summary>
        public void RefreshLayout(bool forceNotify = false)
        {
            ApplyMetrics(Screen.width, Screen.height, Screen.safeArea, forceNotify);
        }

        /// <summary>
        /// Applies explicit screen dimensions and safe area rect. Useful at runtime and for
        /// deterministic orientation/resolution layout verification.
        /// </summary>
        public void ApplyMetrics(int screenWidth, int screenHeight, Rect safeArea, bool forceNotify = false)
        {
            EnsureComponents();

            int width = Mathf.Max(1, screenWidth);
            int height = Mathf.Max(1, screenHeight);
            Rect validSafeArea = (safeArea.width > 0f && safeArea.height > 0f)
                ? safeArea
                : new Rect(0f, 0f, width, height);

            bool portrait = width < height;
            bool orientationChanged = !_hasInitialized || (portrait != IsPortrait);
            bool metricsChanged = !_hasInitialized ||
                                  width != _lastScreenSize.x ||
                                  height != _lastScreenSize.y ||
                                  validSafeArea != _lastSafeArea;

            _lastScreenSize = new Vector2Int(width, height);
            _lastSafeArea = validSafeArea;
            IsPortrait = portrait;
            _hasInitialized = true;

            // 1. Apply CanvasScaler orientation preset
            if (_canvasScaler != null)
            {
                _canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                if (portrait)
                {
                    _canvasScaler.referenceResolution = PortraitReferenceResolution;
                    _canvasScaler.matchWidthOrHeight = PortraitMatchWidthOrHeight;
                }
                else
                {
                    _canvasScaler.referenceResolution = LandscapeReferenceResolution;
                    _canvasScaler.matchWidthOrHeight = LandscapeMatchWidthOrHeight;
                }
            }

            // 2. Apply Screen.safeArea to SafeAreaRoot anchors
            if (_safeAreaRoot != null)
            {
                float invW = 1f / width;
                float invH = 1f / height;
                Vector2 anchorMin = new Vector2(
                    Mathf.Clamp01(validSafeArea.xMin * invW),
                    Mathf.Clamp01(validSafeArea.yMin * invH));
                Vector2 anchorMax = new Vector2(
                    Mathf.Clamp01(validSafeArea.xMax * invW),
                    Mathf.Clamp01(validSafeArea.yMax * invH));

                _safeAreaRoot.anchorMin = anchorMin;
                _safeAreaRoot.anchorMax = anchorMax;
                _safeAreaRoot.offsetMin = Vector2.zero;
                _safeAreaRoot.offsetMax = Vector2.zero;
            }

            if (orientationChanged || forceNotify)
            {
                OnOrientationChanged?.Invoke(IsPortrait);
            }

            if (metricsChanged || forceNotify)
            {
                OnLayoutMetricsChanged?.Invoke(validSafeArea, IsPortrait);
            }
        }
    }
}
