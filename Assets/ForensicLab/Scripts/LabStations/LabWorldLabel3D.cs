using System.Collections.Generic;
using ForensicLab.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ForensicLab.LabStations
{
    /// <summary>
    /// Crisp, camera-facing floating label for lab equipment. Labels keep one size on screen and
    /// move themselves clear of the HUD and of each other; a thin line then leads to the equipment.
    /// Automatically hides when another station is active to keep the workbench clutter-free,
    /// and displays a pulsing "NEXT" badge when targeted by the Current Step Spotlight.
    /// </summary>
    public class LabWorldLabel3D : MonoBehaviour
    {
        public LabStationType ownerStation;
        public string equipmentName = "Equipment";
        public Vector3 localOffset = new Vector3(0f, 0.22f, 0f);
        public Color accentColor = new Color(0.18f, 0.88f, 0.96f, 1f);

        /// <summary>Set by the HUD: adds the screen rects (pixels) that labels must stay clear of.</summary>
        public static System.Action<List<Rect>> CollectHudRects;

        private const float PillHeight = 44f;
        private const float BadgeTop = PillHeight * 0.62f; // the badge ends this far above the pill
        private static readonly List<LabWorldLabel3D> All = new List<LabWorldLabel3D>();
        private static readonly List<Rect> Blocked = new List<Rect>();
        private static readonly List<float> Xs = new List<float>();
        private static readonly List<float> Ys = new List<float>();
        private static int _layoutFrame = -1;

        private GameObject _view; // kept outside the equipment, whose scale would skew the text
        private RectTransform _viewRt;
        private RectTransform _leader;
        private Vector2 _shift;
        private bool _wasVisible;
        private Canvas _canvas;
        private CanvasGroup _canvasGroup;
        private Image _bgImage;
        private Outline _bgOutline;
        private Text _labelText;
        private GameObject _nextBadge;
        private Text _nextBadgeText;
        private bool _isHighlighted;
        private float _pulseTimer;

        public static LabWorldLabel3D Attach(Transform target, string labelText, Vector3 offset, LabStationType station, Color? accent = null)
        {
            if (target == null) return null;
            var existing = target.Find("WorldLabel3D");
            if (existing != null) DestroyImmediate(existing.gameObject);

            var go = new GameObject("WorldLabel3D");
            go.transform.SetParent(target, false);
            go.transform.localPosition = offset;

            var lbl = go.AddComponent<LabWorldLabel3D>();
            lbl.ownerStation = station;
            lbl.equipmentName = labelText;
            lbl.localOffset = offset;
            if (accent.HasValue) lbl.accentColor = accent.Value;
            lbl.BuildUI();
            // Awake has already built the UI with the default name and colour, so apply the real ones here.
            lbl.SetText(labelText);
            lbl._bgOutline.effectColor = new Color(lbl.accentColor.r, lbl.accentColor.g, lbl.accentColor.b, 0.75f);
            return lbl;
        }

        private void Awake()
        {
            if (_canvas == null) BuildUI();
        }

        private void OnEnable() => All.Add(this);

        private void OnDisable()
        {
            All.Remove(this);
            _wasVisible = false;
            if (_canvas != null) _canvas.enabled = false;
        }

        private void OnDestroy()
        {
            if (_view != null) Destroy(_view);
        }

        public void BuildUI()
        {
            if (_canvas != null) return;

            _view = new GameObject("WorldLabelView", typeof(RectTransform));
            _canvas = _view.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 20;
            _canvas.enabled = false;
            _view.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f; // sharp text close to the camera
            _viewRt = _view.GetComponent<RectTransform>();
            _viewRt.sizeDelta = new Vector2(240f, PillHeight);

            var leaderGo = new GameObject("Leader", typeof(RectTransform), typeof(Image));
            leaderGo.transform.SetParent(_view.transform, false);
            leaderGo.GetComponent<Image>().raycastTarget = false;
            _leader = leaderGo.GetComponent<RectTransform>();
            _leader.pivot = new Vector2(0f, 0.5f);
            leaderGo.SetActive(false);

            _canvasGroup = _view.AddComponent<CanvasGroup>();
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            var bgGo = new GameObject("PillBg", typeof(RectTransform), typeof(Image), typeof(Outline));
            bgGo.transform.SetParent(_view.transform, false);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            _bgImage = bgGo.GetComponent<Image>();
            _bgImage.color = new Color(0.04f, 0.08f, 0.14f, 0.88f);
            _bgImage.raycastTarget = false;

            _bgOutline = bgGo.GetComponent<Outline>();
            _bgOutline.effectColor = new Color(accentColor.r, accentColor.g, accentColor.b, 0.75f);
            _bgOutline.effectDistance = new Vector2(1.5f, -1.5f);

            var txtGo = new GameObject("LabelText", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(bgGo.transform, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0.05f, 0.05f);
            txtRt.anchorMax = new Vector2(0.95f, 0.95f);
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            _labelText = txtGo.GetComponent<Text>();
            _labelText.text = equipmentName;
            _labelText.font = GetBuiltinFont();
            _labelText.fontSize = 18;
            _labelText.fontStyle = FontStyle.Normal;
            _labelText.alignment = TextAnchor.MiddleCenter;
            _labelText.color = new Color(0.94f, 0.98f, 1f, 1f);
            _labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _labelText.verticalOverflow = VerticalWrapMode.Overflow;
            _labelText.raycastTarget = false;

            // Optional "NEXT" step badge above the pill
            _nextBadge = new GameObject("NextStepBadge", typeof(RectTransform), typeof(Image), typeof(Outline));
            _nextBadge.transform.SetParent(_view.transform, false);
            var nRt = _nextBadge.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0.15f, 1.05f);
            nRt.anchorMax = new Vector2(0.85f, 1.62f);
            nRt.offsetMin = Vector2.zero;
            nRt.offsetMax = Vector2.zero;
            _nextBadge.GetComponent<Image>().color = new Color(0.98f, 0.65f, 0.08f, 0.96f);
            _nextBadge.GetComponent<Image>().raycastTarget = false;
            _nextBadge.GetComponent<Outline>().effectColor = new Color(1f, 0.95f, 0.7f, 0.9f);

            var nTxtGo = new GameObject("NextText", typeof(RectTransform), typeof(Text));
            nTxtGo.transform.SetParent(_nextBadge.transform, false);
            var nTxtRt = nTxtGo.GetComponent<RectTransform>();
            nTxtRt.anchorMin = Vector2.zero;
            nTxtRt.anchorMax = Vector2.one;
            nTxtRt.offsetMin = Vector2.zero;
            nTxtRt.offsetMax = Vector2.zero;

            _nextBadgeText = nTxtGo.GetComponent<Text>();
            _nextBadgeText.text = "▼ NEXT STEP";
            _nextBadgeText.font = GetBuiltinFont();
            _nextBadgeText.fontSize = 14;
            _nextBadgeText.fontStyle = FontStyle.Normal;
            _nextBadgeText.alignment = TextAnchor.MiddleCenter;
            _nextBadgeText.color = new Color(0.05f, 0.07f, 0.10f, 1f);
            _nextBadgeText.raycastTarget = false;

            _nextBadge.SetActive(false);
        }

        public void SetText(string newText)
        {
            equipmentName = newText;
            if (_labelText == null) return;
            _labelText.text = newText;
            _viewRt.sizeDelta = new Vector2(Mathf.Max(110f, _labelText.preferredWidth + 32f), PillHeight);
        }

        public void SetHighlighted(bool highlighted, string stepPrompt = null)
        {
            _isHighlighted = highlighted;
            if (_nextBadge != null)
            {
                _nextBadge.SetActive(highlighted);
                if (highlighted && _nextBadgeText != null)
                {
                    _nextBadgeText.text = string.IsNullOrEmpty(stepPrompt) ? "▼ NEXT STEP" : $"▼ {stepPrompt}";
                    float half = _nextBadgeText.preferredWidth * 0.5f + 12f; // as wide as its text, on one line
                    var badge = _nextBadge.GetComponent<RectTransform>();
                    badge.anchorMin = new Vector2(0.5f, 1.05f);
                    badge.anchorMax = new Vector2(0.5f, 1.62f);
                    badge.offsetMin = new Vector2(-half, 0f);
                    badge.offsetMax = new Vector2(half, 0f);
                }
            }
            if (_bgOutline != null)
            {
                _bgOutline.effectColor = highlighted
                    ? new Color(1f, 0.78f, 0.15f, 1f)
                    : new Color(accentColor.r, accentColor.g, accentColor.b, 0.75f);
            }
        }

        private void LateUpdate()
        {
            if (_layoutFrame == Time.frameCount) return; // the first label each frame lays out all of them
            _layoutFrame = Time.frameCount;
            LayoutAll();
        }

        private static void LayoutAll()
        {
            var gm = GameStateManager.Instance;
            Camera cam = gm != null && gm.forensicLabCamera != null ? gm.forensicLabCamera : Camera.main;

            Blocked.Clear();
            CollectHudRects?.Invoke(Blocked);

            // Labels also stay off the equipment they point at (print, blood drop, wells...)
            foreach (var label in All)
            {
                if (!label.IsShown(gm, cam)) continue;
                Vector3 c = cam.WorldToScreenPoint(label.transform.parent.position);
                float half = PillHeight * 1.1f * PixelsPerUnit(cam);
                if (c.z > cam.nearClipPlane) Blocked.Add(new Rect(c.x - half, c.y - half, half * 2f, half * 2f));
            }

            // The next step's label picks its spot first
            foreach (var label in All) if (label._isHighlighted) label.Layout(gm, cam);
            foreach (var label in All) if (!label._isHighlighted) label.Layout(gm, cam);
        }

        private bool IsShown(GameStateManager gm, Camera cam) => cam != null &&
            (gm == null || (gm.currentPhase == GamePhase.ForensicLabState && gm.activeLabStation == ownerStation));

        private static float PixelsPerUnit(Camera cam) => 0.068f * Mathf.Min(cam.pixelWidth, cam.pixelHeight) / PillHeight;

        private void Layout(GameStateManager gm, Camera cam)
        {
            bool visible = IsShown(gm, cam);
            Transform target = transform.parent;
            Vector3 anchor = visible ? cam.WorldToScreenPoint(target.TransformPoint(localOffset)) : Vector3.zero;
            visible = visible && anchor.z > cam.nearClipPlane;
            _canvas.enabled = visible;
            if (!visible)
            {
                _wasVisible = false;
                return;
            }

            float pxPerUnit = PixelsPerUnit(cam);
            float gap = 6f * pxPerUnit;
            float top = _isHighlighted ? BadgeTop : 0f;
            float width = _viewRt.sizeDelta.x;
            if (_isHighlighted) width = Mathf.Max(width, _nextBadge.GetComponent<RectTransform>().rect.width);
            Vector2 size = new Vector2(width, PillHeight + top) * pxPerUnit;
            Vector2 toPill = new Vector2(0f, -top * 0.5f * pxPerUnit); // from the middle of the whole label to its pill

            Vector2 wanted = (Vector2)anchor - toPill;
            Vector2 spot = FindFreeSpot(wanted, size, gap, cam.pixelRect);
            Blocked.Add(new Rect(spot - size * 0.5f, size));

            // Glide when the free spot changes instead of jumping
            Vector2 shift = spot - wanted;
            _shift = _wasVisible ? Vector2.Lerp(_shift, shift, 1f - Mathf.Exp(-12f * Time.deltaTime)) : shift;
            _wasVisible = true;

            Vector2 pill = (Vector2)anchor + _shift;
            if (_isHighlighted)
            {
                _pulseTimer += Time.deltaTime * 4f;
                pill.y += Mathf.Sin(_pulseTimer) * gap * 0.4f;
                float a = 0.65f + 0.35f * Mathf.Sin(_pulseTimer * 1.5f);
                _bgOutline.effectColor = new Color(1f, 0.80f, 0.18f, a);
            }

            // Right in front of the camera, so equipment never hides the text
            float depth = cam.nearClipPlane + 0.05f;
            float worldPerPx = 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / cam.pixelHeight;
            _viewRt.SetPositionAndRotation(cam.ScreenToWorldPoint(new Vector3(pill.x, pill.y, depth)), cam.transform.rotation);
            _viewRt.localScale = Vector3.one * (pxPerUnit * worldPerPx);

            bool moved = _shift.magnitude > PillHeight * 0.6f * pxPerUnit;
            _leader.gameObject.SetActive(moved);
            if (moved)
            {
                Vector2 to = ((Vector2)cam.WorldToScreenPoint(target.position) - pill) / pxPerUnit;
                _leader.sizeDelta = new Vector2(to.magnitude, 2f);
                _leader.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg);
                Color c = _bgOutline.effectColor;
                c.a = 0.7f;
                _leader.GetComponent<Image>().color = c;
            }
        }

        /// <summary>Nearest centre to <paramref name="wanted"/> where the label touches neither the HUD nor a placed label.</summary>
        private static Vector2 FindFreeSpot(Vector2 wanted, Vector2 size, float gap, Rect screen)
        {
            Vector2 half = size * 0.5f + Vector2.one * gap;
            Vector2 min = screen.min + half, max = screen.max - half;
            Vector2 start = new Vector2(Mathf.Clamp(wanted.x, min.x, Mathf.Max(min.x, max.x)), Mathf.Clamp(wanted.y, min.y, Mathf.Max(min.y, max.y)));

            Xs.Clear();
            Ys.Clear();
            Xs.Add(start.x);
            Ys.Add(start.y);
            foreach (Rect b in Blocked)
            {
                Xs.Add(b.xMin - half.x);
                Xs.Add(b.xMax + half.x);
                Ys.Add(b.yMin - half.y);
                Ys.Add(b.yMax + half.y);
            }

            Vector2 best = start;
            float bestCost = float.MaxValue;
            foreach (float x in Xs)
            {
                if (x < min.x - 0.5f || x > max.x + 0.5f) continue;
                foreach (float y in Ys)
                {
                    if (y < min.y - 0.5f || y > max.y + 0.5f) continue;
                    var spot = new Vector2(x, y);
                    float cost = (spot - wanted).sqrMagnitude;
                    if (cost < bestCost && IsFree(spot, half))
                    {
                        best = spot;
                        bestCost = cost;
                    }
                }
            }
            return best;
        }

        private static bool IsFree(Vector2 c, Vector2 half)
        {
            foreach (Rect b in Blocked)
            {
                if (c.x + half.x > b.xMin + 0.5f && c.x - half.x < b.xMax - 0.5f &&
                    c.y + half.y > b.yMin + 0.5f && c.y - half.y < b.yMax - 0.5f) return false;
            }
            return true;
        }

        private static Font GetBuiltinFont()
        {
            return ForensicLab.UI.UITheme.Medium;
        }
    }
}
