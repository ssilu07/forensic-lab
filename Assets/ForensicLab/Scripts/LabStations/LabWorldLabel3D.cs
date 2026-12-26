using ForensicLab.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ForensicLab.LabStations
{
    /// <summary>
    /// Crisp, billboarded 3D world-space floating label above lab equipment.
    /// Automatically hides when another station is active to keep the workbench clutter-free,
    /// and displays a pulsing "NEXT" badge when targeted by the Current Step Spotlight.
    /// </summary>
    public class LabWorldLabel3D : MonoBehaviour
    {
        public LabStationType ownerStation;
        public string equipmentName = "Equipment";
        public Vector3 localOffset = new Vector3(0f, 0.22f, 0f);
        public Color accentColor = new Color(0.18f, 0.88f, 0.96f, 1f);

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

        public void BuildUI()
        {
            if (_canvas != null) return;

            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 20;

            var rt = GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(240f, 44f);
            // Compensate for parent scale so label size stays consistent in world space
            Vector3 lossy = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            float invX = 1f / Mathf.Max(0.1f, Mathf.Abs(lossy.x));
            float invY = 1f / Mathf.Max(0.1f, Mathf.Abs(lossy.y));
            float invZ = 1f / Mathf.Max(0.1f, Mathf.Abs(lossy.z));
            transform.localScale = new Vector3(0.00125f * invX, 0.00125f * invY, 0.00125f * invZ);

            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _canvasGroup.interactable = false;
            _canvasGroup.blocksRaycasts = false;

            var bgGo = new GameObject("PillBg", typeof(RectTransform), typeof(Image), typeof(Outline));
            bgGo.transform.SetParent(transform, false);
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
            _labelText.fontStyle = FontStyle.Bold;
            _labelText.alignment = TextAnchor.MiddleCenter;
            _labelText.color = new Color(0.94f, 0.98f, 1f, 1f);
            _labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _labelText.verticalOverflow = VerticalWrapMode.Overflow;
            _labelText.raycastTarget = false;

            // Optional "NEXT" step badge above the pill
            _nextBadge = new GameObject("NextStepBadge", typeof(RectTransform), typeof(Image), typeof(Outline));
            _nextBadge.transform.SetParent(transform, false);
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
            _nextBadgeText.fontStyle = FontStyle.Bold;
            _nextBadgeText.alignment = TextAnchor.MiddleCenter;
            _nextBadgeText.color = new Color(0.05f, 0.07f, 0.10f, 1f);
            _nextBadgeText.raycastTarget = false;

            _nextBadge.SetActive(false);
        }

        public void SetText(string newText)
        {
            equipmentName = newText;
            if (_labelText != null) _labelText.text = newText;
        }

        public void SetHighlighted(bool highlighted, string stepPrompt = null)
        {
            _isHighlighted = highlighted;
            if (_nextBadge != null)
            {
                _nextBadge.SetActive(highlighted);
                if (highlighted && _nextBadgeText != null)
                    _nextBadgeText.text = string.IsNullOrEmpty(stepPrompt) ? "▼ NEXT STEP" : $"▼ {stepPrompt}";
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
            var gm = GameStateManager.Instance;
            bool visible = gm == null || (gm.currentPhase == GamePhase.ForensicLabState && gm.activeLabStation == ownerStation);
            if (_canvas != null) _canvas.enabled = visible;
            if (!visible) return;

            Camera cam = gm != null && gm.forensicLabCamera != null ? gm.forensicLabCamera : Camera.main;
            if (cam != null)
            {
                transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position, cam.transform.up);
            }

            if (_isHighlighted)
            {
                _pulseTimer += Time.deltaTime * 4f;
                float bob = Mathf.Sin(_pulseTimer) * 0.012f;
                transform.localPosition = localOffset + new Vector3(0f, bob, 0f);
                if (_bgOutline != null)
                {
                    float a = 0.65f + 0.35f * Mathf.Sin(_pulseTimer * 1.5f);
                    _bgOutline.effectColor = new Color(1f, 0.80f, 0.18f, a);
                }
            }
            else
            {
                transform.localPosition = localOffset;
            }
        }

        private static Font GetBuiltinFont()
        {
            var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }
    }
}
