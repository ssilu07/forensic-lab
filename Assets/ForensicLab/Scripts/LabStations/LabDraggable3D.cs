using System;
using ForensicLab.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ForensicLab.LabStations
{
    public enum LabDragMode
    {
        PlaneXZ,
        PlaneXY,
        CameraPlane,
        AxisX,
        AxisY,
        AxisZ,
        ClickOnly
    }

    /// <summary>
    /// Reusable 3D pointer drag & click interaction component for Forensic Lab props.
    /// Uses the New Input System (Pointer.current) and respects uGUI EventSystem blocking.
    /// </summary>
    public class LabDraggable3D : MonoBehaviour
    {
        [Header("Interaction Mode")]
        public LabDragMode dragMode = LabDragMode.PlaneXZ;
        public bool interactable = true;
        public float dragLiftY = 0.04f;
        public float returnSpeed = 10f;
        public bool returnToRestOnRelease = false;

        [Header("Local Position Clamping")]
        public bool clampLocalBounds = false;
        public Vector3 localMin = new Vector3(-0.45f, -0.1f, -0.45f);
        public Vector3 localMax = new Vector3(0.45f, 0.45f, 0.45f);

        [Header("Hover Feedback")]
        public bool highlightOnHover = true;
        public float hoverScaleMultiplier = 1.04f;

        public bool IsDragging { get; private set; }
        public bool IsHovered { get; private set; }
        public Vector3 RestLocalPosition { get; private set; }
        public Quaternion RestLocalRotation { get; private set; }

        public event Action OnDragStarted;
        public event Action<Vector3> OnDragMoved;
        public event Action<Vector3> OnDragEnded;
        public event Action OnClicked;
        public event Action<bool> OnHoverChanged;

        private static LabDraggable3D _activeDrag;
        public static bool IsAnyDragging => _activeDrag != null;

        private Plane _dragPlane;
        private Vector3 _dragOffset;
        private Vector3 _pressWorldPos;
        private Vector2 _pressScreenPos;
        private float _dragDistanceMoved;
        private Vector3 _baseLocalScale;
        private bool _restCaptured;
        private Collider[] _colliders;

        private void Awake()
        {
            CaptureRestPose();
            EnsureCollider();
        }

        public void CaptureRestPose()
        {
            RestLocalPosition = transform.localPosition;
            RestLocalRotation = transform.localRotation;
            _baseLocalScale = transform.localScale;
            _restCaptured = true;
        }

        public void SetRestPose(Vector3 localPos, Quaternion localRot)
        {
            RestLocalPosition = localPos;
            RestLocalRotation = localRot;
            _restCaptured = true;
        }

        public void EnsureCollider(float minSize = 0.045f)
        {
            _colliders = GetComponentsInChildren<Collider>(true);
            if (_colliders == null || _colliders.Length == 0)
            {
                EnsureColliderForObject(gameObject, minSize);
                _colliders = GetComponentsInChildren<Collider>(true);
            }
        }

        public static Collider EnsureColliderForObject(GameObject target, float minSize = 0.045f)
        {
            if (target == null) return null;
            var existing = target.GetComponentInChildren<Collider>(true);
            if (existing != null) return existing;

            var renderers = target.GetComponentsInChildren<Renderer>(true);
            var box = target.AddComponent<BoxCollider>();
            if (renderers != null && renderers.Length > 0)
            {
                Bounds worldBounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    worldBounds.Encapsulate(renderers[i].bounds);
                }

                Vector3 localCenter = target.transform.InverseTransformPoint(worldBounds.center);
                Vector3 lossy = target.transform.lossyScale;
                Vector3 localSize = new Vector3(
                    Mathf.Max(minSize, worldBounds.size.x / Mathf.Max(0.001f, Mathf.Abs(lossy.x))),
                    Mathf.Max(minSize, worldBounds.size.y / Mathf.Max(0.001f, Mathf.Abs(lossy.y))),
                    Mathf.Max(minSize, worldBounds.size.z / Mathf.Max(0.001f, Mathf.Abs(lossy.z)))
                );
                box.center = localCenter;
                box.size = localSize;
            }
            else
            {
                box.size = Vector3.one * minSize;
            }
            return box;
        }

        private Camera GetActiveCamera()
        {
            var gsm = GameStateManager.Instance;
            if (gsm != null && gsm.forensicLabCamera != null && gsm.forensicLabCamera.enabled)
                return gsm.forensicLabCamera;
            if (Camera.main != null && Camera.main.enabled)
                return Camera.main;
            return Camera.current;
        }

        private bool IsPointerOverThis(Camera cam, Vector2 screenPos)
        {
            if (cam == null) return false;
            Ray ray = cam.ScreenPointToRay(screenPos);
            RaycastHit[] hits = Physics.RaycastAll(ray, 25f);
            if (hits == null || hits.Length == 0) return false;

            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                if (h.collider == null) continue;
                var draggable = h.collider.GetComponentInParent<LabDraggable3D>();
                if (draggable != null)
                {
                    return draggable == this;
                }
            }
            return false;
        }

        private void Update()
        {
            if (!interactable)
            {
                if (IsDragging) EndDrag();
                SetHovered(false);
                return;
            }

            var pointer = Pointer.current;
            if (pointer == null) return;

            Camera cam = GetActiveCamera();
            if (cam == null) return;

            Vector2 screenPos = pointer.position.ReadValue();
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (!IsDragging)
            {
                bool hoveredNow = !IsAnyDragging && !overUI && IsPointerOverThis(cam, screenPos);
                SetHovered(hoveredNow);

                if (hoveredNow && pointer.press.wasPressedThisFrame)
                {
                    BeginDrag(cam, screenPos);
                }
                else if (returnToRestOnRelease && _restCaptured)
                {
                    transform.localPosition = Vector3.Lerp(transform.localPosition, RestLocalPosition, Time.deltaTime * returnSpeed);
                    transform.localRotation = Quaternion.Slerp(transform.localRotation, RestLocalRotation, Time.deltaTime * returnSpeed);
                }
            }
            else
            {
                if (pointer.press.isPressed)
                {
                    ContinueDrag(cam, screenPos);
                }
                else
                {
                    EndDrag();
                }
            }
        }

        private void BeginDrag(Camera cam, Vector2 screenPos)
        {
            _activeDrag = this;
            IsDragging = true;
            _pressScreenPos = screenPos;
            _pressWorldPos = transform.position;
            _dragDistanceMoved = 0f;

            Vector3 planeNormal = dragMode switch
            {
                LabDragMode.PlaneXZ => Vector3.up,
                LabDragMode.PlaneXY => -cam.transform.forward,
                LabDragMode.AxisY => -cam.transform.forward,
                LabDragMode.AxisX => Vector3.up,
                LabDragMode.AxisZ => Vector3.up,
                _ => -cam.transform.forward
            };

            if (dragMode == LabDragMode.AxisY)
            {
                // Vertical plane facing camera horizontally so Y movement is crisp
                Vector3 horizFwd = new Vector3(cam.transform.forward.x, 0f, cam.transform.forward.z);
                planeNormal = horizFwd.sqrMagnitude > 0.001f ? -horizFwd.normalized : Vector3.back;
            }

            Vector3 planeOrigin = transform.position;
            if (dragMode == LabDragMode.PlaneXZ)
                planeOrigin += Vector3.up * dragLiftY;

            _dragPlane = new Plane(planeNormal, planeOrigin);

            Ray ray = cam.ScreenPointToRay(screenPos);
            if (_dragPlane.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                _dragOffset = transform.position - hitPoint;
                if (dragMode == LabDragMode.PlaneXZ)
                    _dragOffset.y = dragLiftY;
            }
            else
            {
                _dragOffset = Vector3.zero;
            }

            if (dragMode == LabDragMode.PlaneXZ && dragLiftY > 0f)
            {
                Vector3 p = transform.position;
                p.y = planeOrigin.y;
                transform.position = p;
            }

            OnDragStarted?.Invoke();
        }

        private void ContinueDrag(Camera cam, Vector2 screenPos)
        {
            if (dragMode == LabDragMode.ClickOnly) return;

            Ray ray = cam.ScreenPointToRay(screenPos);
            if (!_dragPlane.Raycast(ray, out float enter)) return;

            Vector3 targetWorld = ray.GetPoint(enter) + _dragOffset;
            Vector3 finalWorld = transform.position;

            switch (dragMode)
            {
                case LabDragMode.PlaneXZ:
                    finalWorld = new Vector3(targetWorld.x, _pressWorldPos.y + dragLiftY, targetWorld.z);
                    break;
                case LabDragMode.PlaneXY:
                case LabDragMode.CameraPlane:
                    finalWorld = targetWorld;
                    break;
                case LabDragMode.AxisX:
                    finalWorld = new Vector3(targetWorld.x, _pressWorldPos.y, _pressWorldPos.z);
                    break;
                case LabDragMode.AxisY:
                    finalWorld = new Vector3(_pressWorldPos.x, targetWorld.y, _pressWorldPos.z);
                    break;
                case LabDragMode.AxisZ:
                    finalWorld = new Vector3(_pressWorldPos.x, _pressWorldPos.y, targetWorld.z);
                    break;
            }

            transform.position = finalWorld;

            if (clampLocalBounds)
            {
                Vector3 lp = transform.localPosition;
                lp.x = Mathf.Clamp(lp.x, localMin.x, localMax.x);
                lp.y = Mathf.Clamp(lp.y, localMin.y, localMax.y);
                lp.z = Mathf.Clamp(lp.z, localMin.z, localMax.z);
                transform.localPosition = lp;
            }

            _dragDistanceMoved = Mathf.Max(_dragDistanceMoved, Vector2.Distance(_pressScreenPos, screenPos));
            OnDragMoved?.Invoke(transform.position);
        }

        private void EndDrag()
        {
            if (_activeDrag == this) _activeDrag = null;
            IsDragging = false;

            if (_dragDistanceMoved < 8f)
            {
                OnClicked?.Invoke();
            }
            OnDragEnded?.Invoke(transform.position);
        }

        private void SetHovered(bool hovered)
        {
            if (IsHovered == hovered) return;
            IsHovered = hovered;
            if (highlightOnHover && _restCaptured)
            {
                transform.localScale = hovered ? _baseLocalScale * hoverScaleMultiplier : _baseLocalScale;
            }
            OnHoverChanged?.Invoke(hovered);
        }

        private void OnDisable()
        {
            if (_activeDrag == this) _activeDrag = null;
            IsDragging = false;
            SetHovered(false);
        }
    }
}
