using System;
using System.Collections;
using ForensicLab.Core;
using UnityEngine;

namespace ForensicLab.UI
{
    /// <summary>
    /// Smooth spring pop-in (0.82 -> 1.04 -> 1.0) + CanvasGroup alpha fade (0 -> 1) over 0.22s,
    /// quick shrink-out on close, and optional dimmed backdrop overlay.
    /// </summary>
    [DisallowMultipleComponent]
    public class GamePopupAnimator : MonoBehaviour
    {
        public GameObject backdropOverlay;
        public float backdropAlpha = 0.80f;
        public bool playModalSound = true;

        private CanvasGroup _canvasGroup;
        private UnityEngine.UI.Image _backdropImage;
        private RectTransform _rt;
        private Coroutine _animRoutine;

        private void Awake()
        {
            EnsureComponents();
        }

        private void OnEnable()
        {
            EnsureComponents();
            if (_backdropImage != null) _backdropImage.enabled = true;
        }

        // A popup that is switched off without its closing animation must not leave the screen dark
        private void OnDisable()
        {
            _animRoutine = null;
            if (_backdropImage != null) _backdropImage.enabled = false;
        }

        private void EnsureComponents()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
                if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
            if (backdropOverlay != null && _backdropImage == null)
            {
                _backdropImage = backdropOverlay.GetComponent<UnityEngine.UI.Image>();
            }
        }

        public void OpenAnimated(bool playSound = true)
        {
            EnsureComponents();
            if (backdropOverlay != null) backdropOverlay.SetActive(true);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            if (playSound && playModalSound)
                ForensicAudioManager.Instance?.PlayModalOpen();

            if (!gameObject.activeInHierarchy)
            {
                _rt.localScale = Vector3.one;
                _canvasGroup.alpha = 1f;
                return;
            }

            if (_animRoutine != null) StopCoroutine(_animRoutine);
            _animRoutine = StartCoroutine(AnimateOpenRoutine());
        }

        public void CloseAnimated(bool playSound = true, Action onClosed = null)
        {
            EnsureComponents();
            if (!gameObject.activeSelf)
            {
                if (backdropOverlay != null) backdropOverlay.SetActive(false);
                onClosed?.Invoke();
                return;
            }

            if (playSound && playModalSound)
                ForensicAudioManager.Instance?.PlayModalClose();

            if (!gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
                if (backdropOverlay != null) backdropOverlay.SetActive(false);
                onClosed?.Invoke();
                return;
            }

            if (_animRoutine != null) StopCoroutine(_animRoutine);
            _animRoutine = StartCoroutine(AnimateCloseRoutine(onClosed));
        }

        private IEnumerator AnimateOpenRoutine()
        {
            const float totalDur = 0.22f;
            const float overshootSplit = 0.62f;
            float elapsed = 0f;

            _rt.localScale = new Vector3(0.82f, 0.82f, 1f);
            _canvasGroup.alpha = 0f;
            SetBackdropAlpha(0f);

            while (elapsed < totalDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / totalDur);

                float scale;
                if (t < overshootSplit)
                {
                    float p = t / overshootSplit;
                    float ease = 1f - (1f - p) * (1f - p);
                    scale = Mathf.Lerp(0.82f, 1.04f, ease);
                }
                else
                {
                    float p = (t - overshootSplit) / (1f - overshootSplit);
                    float ease = p * p * (3f - 2f * p);
                    scale = Mathf.Lerp(1.04f, 1.0f, ease);
                }

                _rt.localScale = new Vector3(scale, scale, 1f);
                _canvasGroup.alpha = Mathf.Clamp01(t / 0.7f);
                SetBackdropAlpha(Mathf.Lerp(0f, backdropAlpha, Mathf.Clamp01(t / 0.8f)));
                yield return null;
            }

            _rt.localScale = Vector3.one;
            _canvasGroup.alpha = 1f;
            SetBackdropAlpha(backdropAlpha);
            _animRoutine = null;
        }

        private IEnumerator AnimateCloseRoutine(Action onClosed)
        {
            const float totalDur = 0.14f;
            float startScale = _rt.localScale.x;
            float startAlpha = _canvasGroup.alpha;
            float elapsed = 0f;

            while (elapsed < totalDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / totalDur);
                float ease = t * t;
                float s = Mathf.Lerp(startScale, 0.84f, ease);
                _rt.localScale = new Vector3(s, s, 1f);
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, ease);
                SetBackdropAlpha(Mathf.Lerp(backdropAlpha, 0f, ease));
                yield return null;
            }

            _rt.localScale = Vector3.one;
            _canvasGroup.alpha = 0f;
            SetBackdropAlpha(0f);
            gameObject.SetActive(false);
            if (backdropOverlay != null) backdropOverlay.SetActive(false);
            _animRoutine = null;
            onClosed?.Invoke();
        }

        private void SetBackdropAlpha(float a)
        {
            if (_backdropImage == null) return;
            Color c = _backdropImage.color;
            c.a = a;
            _backdropImage.color = c;
        }
    }
}
