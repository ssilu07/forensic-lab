using System.Collections;
using ForensicLab.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ForensicLab.UI
{
    /// <summary>
    /// Tactile mobile-first button juice: spring press-down (1.0 -> 0.92 + 4px drop),
    /// overshoot bounce-back (1.03 -> 1.0), click-flash overlay, and tactile audio click.
    /// </summary>
    [DisallowMultipleComponent]
    public class TactileGameButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool playClickSound = true;

        private RectTransform _rt;
        private UnityEngine.UI.Button _button;
        private UnityEngine.UI.Image _flashOverlay;
        private Coroutine _animRoutine;
        private Coroutine _flashRoutine;
        private bool _isPressed;
        private float _appliedYOffset;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _button = GetComponent<UnityEngine.UI.Button>();
            EnsureFlashOverlay();
        }

        private void OnDisable()
        {
            _isPressed = false;
            if (_animRoutine != null) { StopCoroutine(_animRoutine); _animRoutine = null; }
            if (_flashRoutine != null) { StopCoroutine(_flashRoutine); _flashRoutine = null; }
            if (_rt != null)
            {
                _rt.localScale = Vector3.one;
                ApplyYOffset(0f);
            }
            if (_flashOverlay != null)
            {
                Color c = _flashOverlay.color;
                c.a = 0f;
                _flashOverlay.color = c;
            }
        }

        private void EnsureFlashOverlay()
        {
            if (_flashOverlay != null) return;
            Transform existing = transform.Find("ClickFlashOverlay");
            if (existing != null)
            {
                _flashOverlay = existing.GetComponent<UnityEngine.UI.Image>();
                return;
            }

            var go = new GameObject("ClickFlashOverlay", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(transform, false);
            go.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true; // otherwise it pushes the label aside
            go.transform.SetAsLastSibling();

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _flashOverlay = go.GetComponent<UnityEngine.UI.Image>();
            _flashOverlay.raycastTarget = false;
            var parentImg = GetComponent<UnityEngine.UI.Image>();
            if (parentImg != null && parentImg.sprite != null)
            {
                _flashOverlay.sprite = parentImg.sprite;
                _flashOverlay.type = parentImg.type;
            }
            _flashOverlay.color = new Color(1f, 1f, 1f, 0f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable) return;
            _isPressed = true;
            EnsureFlashOverlay();
            StartAnim(AnimatePressDown());
            TriggerFlash(0.28f, 0.10f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isPressed) return;
            _isPressed = false;

            if (playClickSound)
                ForensicAudioManager.Instance?.PlayButtonClick();

            StartAnim(AnimateReleaseBounce());
            TriggerFlash(0.45f, 0.16f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isPressed) return;
            _isPressed = false;
            StartAnim(AnimateCancelReturn());
        }

        private void StartAnim(IEnumerator routine)
        {
            if (!gameObject.activeInHierarchy) return;
            if (_animRoutine != null) StopCoroutine(_animRoutine);
            _animRoutine = StartCoroutine(routine);
        }

        private void TriggerFlash(float peakAlpha, float duration)
        {
            if (!gameObject.activeInHierarchy || _flashOverlay == null) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(AnimateFlash(peakAlpha, duration));
        }

        private IEnumerator AnimatePressDown()
        {
            float startScale = _rt.localScale.x;
            float startY = _appliedYOffset;
            const float dur = 0.065f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - (1f - t) * (1f - t);
                float s = Mathf.Lerp(startScale, 0.92f, ease);
                _rt.localScale = new Vector3(s, s, 1f);
                ApplyYOffset(Mathf.Lerp(startY, -4f, ease));
                yield return null;
            }
            _rt.localScale = new Vector3(0.92f, 0.92f, 1f);
            ApplyYOffset(-4f);
            _animRoutine = null;
        }

        private IEnumerator AnimateReleaseBounce()
        {
            float startScale = _rt.localScale.x;
            float startY = _appliedYOffset;

            // Phase 1: Overshoot 0.92 -> 1.03
            const float dur1 = 0.085f;
            float elapsed = 0f;
            while (elapsed < dur1)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur1);
                float ease = 1f - (1f - t) * (1f - t);
                float s = Mathf.Lerp(startScale, 1.03f, ease);
                _rt.localScale = new Vector3(s, s, 1f);
                ApplyYOffset(Mathf.Lerp(startY, 0f, ease));
                yield return null;
            }

            // Phase 2: Settle 1.03 -> 1.00
            const float dur2 = 0.075f;
            elapsed = 0f;
            while (elapsed < dur2)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur2);
                float ease = t * t * (3f - 2f * t);
                float s = Mathf.Lerp(1.03f, 1.0f, ease);
                _rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            _rt.localScale = Vector3.one;
            ApplyYOffset(0f);
            _animRoutine = null;
        }

        private IEnumerator AnimateCancelReturn()
        {
            float startScale = _rt.localScale.x;
            float startY = _appliedYOffset;
            const float dur = 0.08f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float s = Mathf.Lerp(startScale, 1.0f, t);
                _rt.localScale = new Vector3(s, s, 1f);
                ApplyYOffset(Mathf.Lerp(startY, 0f, t));
                yield return null;
            }
            _rt.localScale = Vector3.one;
            ApplyYOffset(0f);
            _animRoutine = null;
        }

        private IEnumerator AnimateFlash(float peakAlpha, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Color c = _flashOverlay.color;
                c.a = Mathf.Lerp(peakAlpha, 0f, t);
                _flashOverlay.color = c;
                yield return null;
            }
            Color done = _flashOverlay.color;
            done.a = 0f;
            _flashOverlay.color = done;
            _flashRoutine = null;
        }

        private void ApplyYOffset(float targetOffset)
        {
            if (_rt == null) return;
            float delta = targetOffset - _appliedYOffset;
            if (Mathf.Abs(delta) > 0.0001f)
            {
                Vector3 pos = _rt.localPosition;
                pos.y += delta;
                _rt.localPosition = pos;
                _appliedYOffset = targetOffset;
            }
        }
    }
}
