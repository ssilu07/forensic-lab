using ForensicLab.Core;
using UnityEngine;

namespace ForensicLab.LabStations
{
    /// <summary>
    /// Renders a glowing, pulsing 3D spotlight ring and animated downward chevron
    /// on the exact 3D object the player should interact with next (Step 1 -> Step 2 -> Step 3).
    /// </summary>
    public class LabStepHighlighter : MonoBehaviour
    {
        public static LabStepHighlighter Instance { get; private set; }

        private LineRenderer _ringRenderer;
        private Transform _chevronTransform;
        private Material _ringMat;
        private Material _chevronMat;
        private Transform _currentTarget;
        private LabWorldLabel3D _currentLabel;
        private float _ringRadius = 0.10f;
        private float _pulse;

        private void Awake()
        {
            Instance = this;
            BuildVisuals();
            Hide();
        }

        private void BuildVisuals()
        {
            var ringGo = new GameObject("SpotlightRing");
            ringGo.transform.SetParent(transform, false);
            _ringRenderer = ringGo.AddComponent<LineRenderer>();
            _ringRenderer.useWorldSpace = false;
            _ringRenderer.loop = true;
            _ringRenderer.positionCount = 48;
            _ringRenderer.startWidth = 0.008f;
            _ringRenderer.endWidth = 0.008f;
            _ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _ringRenderer.receiveShadows = false;

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            _ringMat = new Material(unlit != null ? unlit : Shader.Find("Sprites/Default"));
            _ringMat.color = new Color(1f, 0.82f, 0.15f, 0.95f);
            _ringRenderer.sharedMaterial = _ringMat;

            // Floating downward pointer cone
            var chevGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            chevGo.name = "SpotlightChevron";
            chevGo.transform.SetParent(transform, false);
            chevGo.transform.localScale = new Vector3(0.022f, 0.018f, 0.022f);
            var col = chevGo.GetComponent<Collider>();
            if (col != null) Destroy(col);
            _chevronMat = new Material(unlit != null ? unlit : Shader.Find("Universal Render Pipeline/Lit"));
            _chevronMat.color = new Color(1f, 0.82f, 0.15f, 1f);
            chevGo.GetComponent<Renderer>().sharedMaterial = _chevronMat;
            _chevronTransform = chevGo.transform;
        }

        public void SetTarget(Transform target, string stepActionHint = "NEXT STEP", float customRadius = 0f)
        {
            if (_currentLabel != null)
            {
                _currentLabel.SetHighlighted(false);
                _currentLabel = null;
            }

            _currentTarget = target;
            if (target == null)
            {
                Hide();
                return;
            }

            _ringRadius = customRadius > 0.01f ? customRadius : EstimateRadius(target);
            _ringRenderer.gameObject.SetActive(true);

            _currentLabel = target.GetComponentInChildren<LabWorldLabel3D>(true);
            // A labelled object already gets a "▼" badge; the pointer would only cover the label text
            _chevronTransform.gameObject.SetActive(_currentLabel == null);
            if (_currentLabel != null)
            {
                _currentLabel.SetHighlighted(true, stepActionHint);
            }
        }

        public void Hide()
        {
            if (_currentLabel != null)
            {
                _currentLabel.SetHighlighted(false);
                _currentLabel = null;
            }
            _currentTarget = null;
            if (_ringRenderer != null) _ringRenderer.gameObject.SetActive(false);
            if (_chevronTransform != null) _chevronTransform.gameObject.SetActive(false);
        }

        private float EstimateRadius(Transform target)
        {
            var renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers == null || renderers.Length == 0) return 0.09f;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                if (renderers[i].GetComponentInParent<LabWorldLabel3D>() != null) continue;
                b.Encapsulate(renderers[i].bounds);
            }
            float r = Mathf.Max(b.extents.x, b.extents.z);
            return Mathf.Clamp(r + 0.03f, 0.065f, 0.22f);
        }

        private void Update()
        {
            var gm = GameStateManager.Instance;
            if (gm != null && gm.currentPhase != GamePhase.ForensicLabState)
            {
                if (_ringRenderer != null && _ringRenderer.gameObject.activeSelf)
                {
                    _ringRenderer.gameObject.SetActive(false);
                    _chevronTransform.gameObject.SetActive(false);
                }
                return;
            }

            if (_currentTarget == null) return;
            if (!_ringRenderer.gameObject.activeSelf)
            {
                _ringRenderer.gameObject.SetActive(true);
                _chevronTransform.gameObject.SetActive(_currentLabel == null);
            }

            _pulse += Time.deltaTime * 4.5f;
            float scalePulse = 1f + 0.10f * Mathf.Sin(_pulse);
            float alpha = 0.65f + 0.35f * Mathf.Sin(_pulse);

            Vector3 center = _currentTarget.position;
            // Place ring near bench surface (y ~ 0.925) or slightly below target
            float benchY = Mathf.Clamp(center.y - 0.01f, 0.922f, center.y);
            transform.position = new Vector3(center.x, benchY, center.z);

            int count = _ringRenderer.positionCount;
            float r = _ringRadius * scalePulse;
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f;
                _ringRenderer.SetPosition(i, new Vector3(Mathf.Cos(ang) * r, 0.005f, Mathf.Sin(ang) * r));
            }

            Color c = Color.Lerp(new Color(0.18f, 0.90f, 1f), new Color(1f, 0.80f, 0.12f), 0.5f + 0.5f * Mathf.Sin(_pulse * 0.7f));
            c.a = alpha;
            if (_ringMat != null) _ringMat.color = c;
            if (_chevronMat != null) _chevronMat.color = c;

            if (_chevronTransform != null)
            {
                float bob = 0.14f + 0.025f * Mathf.Sin(_pulse * 1.4f);
                _chevronTransform.position = new Vector3(center.x, center.y + bob, center.z);
                _chevronTransform.Rotate(0f, Time.deltaTime * 90f, 0f, Space.Self);
            }
        }
    }
}
