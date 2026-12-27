using System;
using ForensicLab.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForensicLab.CrimeScene
{
    /// <summary>
    /// Lifts a clicked 3D clue into a Close-Up Studio Inspection rig in front of the camera,
    /// allowing 360-degree drag rotation and reading its handwritten/printed statement.
    /// </summary>
    public class ItemInspectionController : MonoBehaviour
    {
        public static ItemInspectionController Instance { get; private set; }

        [Header("Inspection Rig")]
        public Camera inspectionCamera;
        public Transform inspectAnchor;
        public Light inspectKeyLight;

        public bool IsInspecting { get; private set; }
        public EvidenceItemData CurrentEvidence { get; private set; }

        public event Action<EvidenceItemData> OnInspectionOpened;
        public event Action OnInspectionClosed;

        private GameObject _clonedPreview;
        private EvidenceInteractable _sourceInteractable;
        private bool _dragging = false;
        private Vector2 _lastPointer;

        private void Awake()
        {
            Instance = this;
        }

        public void OpenInspection(EvidenceItemData data, EvidenceInteractable source)
        {
            if (data == null || source == null) return;
            CloseInspection();

            CurrentEvidence = data;
            _sourceInteractable = source;
            IsInspecting = true;

            if (inspectAnchor != null)
            {
                // The card covers the lower half of a portrait screen, and the right half of a landscape one
                inspectAnchor.localPosition = Screen.height > Screen.width ? new Vector3(0f, 0.27f, 1.25f) : new Vector3(-0.28f, -0.02f, 1.15f);
                _clonedPreview = Instantiate(source.gameObject, inspectAnchor);
                // Strip runtime colliders/interactables from the preview clone
                foreach (var col in _clonedPreview.GetComponentsInChildren<Collider>()) Destroy(col);
                foreach (var ev in _clonedPreview.GetComponentsInChildren<EvidenceInteractable>()) Destroy(ev);

                _clonedPreview.transform.localPosition = Vector3.zero;
                _clonedPreview.transform.localRotation = Quaternion.Euler(18f, 25f, 0f);

                // Normalize scale to ~0.48m max dimension for crisp framing
                Bounds b = CalculateBounds(_clonedPreview);
                float maxDim = Mathf.Max(0.05f, b.size.x, b.size.y, b.size.z);
                float norm = 0.48f / maxDim;
                _clonedPreview.transform.localScale *= norm;
            }

            if (inspectKeyLight != null) inspectKeyLight.enabled = true;
            ForensicAudioManager.Instance?.PlayUVClick();
            OnInspectionOpened?.Invoke(data);
        }

        public void CloseInspection()
        {
            if (_clonedPreview != null)
            {
                Destroy(_clonedPreview);
                _clonedPreview = null;
            }
            IsInspecting = false;
            CurrentEvidence = null;
            _sourceInteractable = null;
            if (inspectKeyLight != null) inspectKeyLight.enabled = false;
            OnInspectionClosed?.Invoke();
        }

        public EvidenceInteractable GetSourceInteractable() => _sourceInteractable;

        private void Update()
        {
            if (!IsInspecting || _clonedPreview == null) return;

            // Pointer covers both mouse and touchscreen
            var pointer = Pointer.current;
            if (pointer != null)
            {
                if (pointer.press.wasPressedThisFrame)
                {
                    _dragging = true;
                    _lastPointer = pointer.position.ReadValue();
                }
                else if (pointer.press.wasReleasedThisFrame)
                {
                    _dragging = false;
                }

                if (_dragging)
                {
                    Vector2 pos = pointer.position.ReadValue();
                    Vector2 delta = pos - _lastPointer;
                    _lastPointer = pos;
                    _clonedPreview.transform.Rotate(Vector3.up, -delta.x * 0.45f, Space.World);
                    _clonedPreview.transform.Rotate(Vector3.right, delta.y * 0.45f, Space.World);
                    return;
                }
            }

            // Gentle idle turntable rotation
            _clonedPreview.transform.Rotate(Vector3.up, 22f * Time.deltaTime, Space.World);
        }

        private static Bounds CalculateBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.2f);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }
    }
}
