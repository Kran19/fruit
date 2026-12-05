using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Horizontal swipeable carousel that snaps to the nearest card, scales side cards down
    /// for depth, and reports the centred index. Works with unscaled time.
    /// </summary>
    [RequireComponent(typeof(ScrollRect))]
    public class SnapCarousel : MonoBehaviour, IBeginDragHandler, IEndDragHandler
    {
        public float ItemWidth = 600f;
        public float Spacing = 40f;
        public float SideScale = 0.84f;

        public event Action<int> OnIndexChanged;

        private ScrollRect _scroll;
        private RectTransform _viewport;
        private RectTransform _content;
        private readonly List<RectTransform> _items = new List<RectTransform>();
        private bool _dragging;
        private float _dragSuppressUntil;
        private int _index;
        private float _lastViewportWidth = -1f;

        public int CurrentIndex => _index;
        public int Count => _items.Count;
        public bool IsDraggingOrJustDragged => _dragging || Time.unscaledTime < _dragSuppressUntil;

        /// <summary>0..1 position across the carousel, for parallax.</summary>
        public float NormalizedPosition
        {
            get
            {
                if (_items.Count <= 1) return 0f;
                float step = ItemWidth + Spacing;
                return Mathf.Clamp01(-_content.anchoredPosition.x / (step * (_items.Count - 1)));
            }
        }

        public void Initialize(RectTransform viewport, RectTransform content)
        {
            _scroll = GetComponent<ScrollRect>();
            _viewport = viewport;
            _content = content;
            _scroll.horizontal = true;
            _scroll.vertical = false;
            _scroll.movementType = ScrollRect.MovementType.Unrestricted;
            _scroll.inertia = true;
            _scroll.decelerationRate = 0.12f;
            _scroll.viewport = viewport;
            _scroll.content = content;
            content.anchorMin = new Vector2(0.5f, 0.5f);
            content.anchorMax = new Vector2(0.5f, 0.5f);
            content.pivot = new Vector2(0.5f, 0.5f);
        }

        public void AddItem(RectTransform item)
        {
            item.SetParent(_content, false);
            item.anchorMin = item.anchorMax = new Vector2(0.5f, 0.5f);
            item.pivot = new Vector2(0.5f, 0.5f);
            _items.Add(item);
            Layout();
        }

        private void Layout()
        {
            float step = ItemWidth + Spacing;
            for (int i = 0; i < _items.Count; i++)
            {
                _items[i].anchoredPosition = new Vector2(i * step, 0f);
            }
            _content.sizeDelta = new Vector2(Mathf.Max(1f, step * _items.Count), _viewport != null ? _viewport.rect.height : 600f);
        }

        public void SnapTo(int index, bool instant = false)
        {
            index = Mathf.Clamp(index, 0, Mathf.Max(0, _items.Count - 1));
            bool changed = index != _index;
            _index = index;
            if (instant)
            {
                _content.anchoredPosition = new Vector2(-index * (ItemWidth + Spacing), 0f);
                _scroll.velocity = Vector2.zero;
            }
            if (changed) OnIndexChanged?.Invoke(_index);
        }

        public void Step(int delta)
        {
            SnapTo(_index + delta, false);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _dragging = true;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _dragging = false;
            _dragSuppressUntil = Time.unscaledTime + 0.15f;
            float step = ItemWidth + Spacing;
            float pos = -_content.anchoredPosition.x / step;
            float vx = _scroll.velocity.x;
            int target = Mathf.RoundToInt(pos);
            if (Mathf.Abs(vx) > 450f) target = vx < 0f ? Mathf.CeilToInt(pos) : Mathf.FloorToInt(pos);
            _scroll.velocity = Vector2.zero;
            SnapTo(target);
        }

        private void LateUpdate()
        {
            if (_content == null || _items.Count == 0) return;
            if (_viewport != null && !Mathf.Approximately(_viewport.rect.width, _lastViewportWidth))
            {
                _lastViewportWidth = _viewport.rect.width;
                Layout();
            }

            float step = ItemWidth + Spacing;
            if (!_dragging)
            {
                Vector2 p = _content.anchoredPosition;
                float targetX = -_index * step;
                p.x = Mathf.Lerp(p.x, targetX, Mathf.Clamp01(Time.unscaledDeltaTime * 12f));
                p.y = 0f;
                _content.anchoredPosition = p;
            }
            else
            {
                // Clamp elastic overscroll while dragging.
                Vector2 p = _content.anchoredPosition;
                float min = -(step * (_items.Count - 1)) - step * 0.35f;
                p.x = Mathf.Clamp(p.x, min, step * 0.35f);
                p.y = 0f;
                _content.anchoredPosition = p;
            }

            float center = -_content.anchoredPosition.x;
            for (int i = 0; i < _items.Count; i++)
            {
                float d = Mathf.Abs(_items[i].anchoredPosition.x - center) / step;
                float s = Mathf.Lerp(1f, SideScale, Mathf.Clamp01(d));
                _items[i].localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
