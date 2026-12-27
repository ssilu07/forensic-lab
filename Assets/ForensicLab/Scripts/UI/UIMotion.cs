using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ForensicLab.UI
{
    /// <summary>Breathes the alpha of a graphic, to draw the eye to the next thing to press.</summary>
    public class UIPulse : MonoBehaviour
    {
        public float low = 0.10f, high = 0.65f, speed = 3.2f;
        private Graphic _graphic;

        private void Awake() => _graphic = GetComponent<Graphic>();

        private void Update()
        {
            Color c = _graphic.color;
            c.a = Mathf.Lerp(low, high, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed));
            _graphic.color = c;
        }
    }

    /// <summary>Lets a row of cards come to rest on one card, never between two.</summary>
    [RequireComponent(typeof(ScrollRect))]
    public class CardSnapScroll : MonoBehaviour, IBeginDragHandler, IEndDragHandler
    {
        /// <summary>Width of one card plus the gap after it.</summary>
        public float step = 100f;
        public int count = 1;
        public int Index { get; private set; }
        public event System.Action<int> OnIndexChanged;

        private ScrollRect _scroll;
        private bool _dragging;
        private float _dragStartX;

        private void Awake() => _scroll = GetComponent<ScrollRect>();

        public void JumpTo(int index)
        {
            SetIndex(index);
            _scroll.velocity = Vector2.zero;
            _scroll.content.anchoredPosition = new Vector2(TargetX, _scroll.content.anchoredPosition.y);
        }

        private float TargetX
        {
            get
            {
                float hidden = Mathf.Max(0f, _scroll.content.rect.width - _scroll.viewport.rect.width);
                return -Mathf.Min(hidden, Index * step);
            }
        }

        private void SetIndex(int index)
        {
            Index = Mathf.Clamp(index, 0, Mathf.Max(0, count - 1));
            OnIndexChanged?.Invoke(Index);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            _dragging = true;
            _dragStartX = _scroll.content.anchoredPosition.x;
        }

        public void OnEndDrag(PointerEventData e)
        {
            _dragging = false;
            float moved = _scroll.content.anchoredPosition.x - _dragStartX;
            int cards = Mathf.RoundToInt(-moved / step);
            if (cards == 0 && Mathf.Abs(moved) > step * 0.12f) cards = moved < 0f ? 1 : -1; // a flick moves one card
            SetIndex(Index + cards);
        }

        private void LateUpdate()
        {
            if (_dragging) return;
            var content = _scroll.content;
            float x = content.anchoredPosition.x;
            if (Mathf.Abs(x - TargetX) < 0.1f) return;
            _scroll.velocity = Vector2.zero;
            content.anchoredPosition = new Vector2(Mathf.Lerp(x, TargetX, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime)), content.anchoredPosition.y);
        }
    }
}
