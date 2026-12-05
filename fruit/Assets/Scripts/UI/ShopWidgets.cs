using FruitSlash.Audio;
using FruitSlash.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>Looping live preview: a blade streak slashes across a fruit, which splits and reforms.</summary>
    public class BladePreviewWidget : MonoBehaviour
    {
        private RectTransform _streak;
        private Image _fruit;
        private RectTransform _left;
        private RectTransform _right;
        private float _t;
        private float _offset;
        private bool _split;

        public static BladePreviewWidget Create(RectTransform area, BladeDefinitionSO blade, string fruitId)
        {
            var w = area.gameObject.AddComponent<BladePreviewWidget>();
            var mask = area.gameObject.AddComponent<RectMask2D>();
            mask.padding = new Vector4(8f, 8f, 8f, 8f);

            w._fruit = UIStyleHelper.MakeImage(area, "Fruit", UIStyleHelper.Fruit(fruitId), Color.white, false, false, true);
            w._fruit.rectTransform.sizeDelta = new Vector2(190f, 190f);
            var l = UIStyleHelper.MakeImage(area, "L", UIStyleHelper.Fruit(fruitId, "left"), Color.white, false, false, true);
            var r = UIStyleHelper.MakeImage(area, "R", UIStyleHelper.Fruit(fruitId, "right"), Color.white, false, false, true);
            w._left = l.rectTransform;
            w._right = r.rectTransform;
            w._left.sizeDelta = w._right.sizeDelta = new Vector2(190f, 190f);
            w._left.gameObject.SetActive(false);
            w._right.gameObject.SetActive(false);

            var streak = UIStyleHelper.MakeImage(area, "Streak", UIStyleHelper.UISprite("fx_slash_streak"), Color.white);
            w._streak = streak.rectTransform;
            w._streak.sizeDelta = new Vector2(420f, 70f);
            w._streak.localRotation = Quaternion.Euler(0f, 0f, 28f);
            var grad = streak.gameObject.AddComponent<UIGradient>();
            grad.Horizontal = true; // left = tail, right = bright head
            grad.SetColors(new Color(blade.TailColor.r, blade.TailColor.g, blade.TailColor.b, 0.05f), blade.MidColor, blade.HeadColor);
            w._offset = Random.Range(0f, 1.6f);
            return w;
        }

        private void Update()
        {
            if (_streak == null) return;
            if (UIAnim.ReducedMotion)
            {
                _streak.gameObject.SetActive(false);
                return;
            }

            _t += Time.unscaledDeltaTime;
            float cycle = (_t + _offset) % 1.8f;
            float k = Mathf.Clamp01(cycle / 0.35f);
            Vector2 dir = new Vector2(Mathf.Cos(28f * Mathf.Deg2Rad), Mathf.Sin(28f * Mathf.Deg2Rad));
            _streak.gameObject.SetActive(cycle < 0.5f);
            _streak.anchoredPosition = Vector2.Lerp(-dir * 420f, dir * 420f, k);
            var img = _streak.GetComponent<Image>();
            img.color = new Color(1f, 1f, 1f, cycle < 0.35f ? 1f : Mathf.Clamp01(1f - (cycle - 0.35f) / 0.15f));

            if (cycle >= 0.18f && cycle < 1.2f)
            {
                if (!_split)
                {
                    _split = true;
                    _fruit.enabled = false;
                    _left.gameObject.SetActive(true);
                    _right.gameObject.SetActive(true);
                }
                float s = (cycle - 0.18f);
                Vector2 n = new Vector2(-dir.y, dir.x);
                _left.anchoredPosition = n * (s * 90f) + Vector2.down * (s * s * 120f);
                _right.anchoredPosition = -n * (s * 90f) + Vector2.down * (s * s * 120f);
                _left.localRotation = Quaternion.Euler(0f, 0f, 28f + s * 40f);
                _right.localRotation = Quaternion.Euler(0f, 0f, 28f - s * 40f);
            }
            else if (_split && cycle >= 1.2f)
            {
                _split = false;
                _left.gameObject.SetActive(false);
                _right.gameObject.SetActive(false);
                _fruit.enabled = true;
                UIAnim.PopIn(_fruit.rectTransform, 0.35f);
            }
        }
    }

    /// <summary>Drag across this area to slice a bobbing fruit with the previewed blade.</summary>
    public class TrySliceArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private RectTransform _rt;
        private UITrailGraphic _trail;
        private Image _fruit;
        private BladeDefinitionSO _blade;
        private string _fruitId = "watermelon";
        private float _respawnAt = -1f;
        private Vector2 _last;
        private static readonly string[] FruitIds = { "watermelon", "orange", "kiwi", "pineapple", "dragonfruit", "lemon", "apple", "mango" };

        public static TrySliceArea Create(RectTransform area)
        {
            var a = area.gameObject.AddComponent<TrySliceArea>();
            a._rt = area;
            var trailGo = new GameObject("Trail", typeof(RectTransform), typeof(CanvasRenderer), typeof(UITrailGraphic));
            trailGo.transform.SetParent(area, false);
            a._trail = trailGo.GetComponent<UITrailGraphic>();
            UIStyleHelper.Fill(a._trail.rectTransform);
            a._trail.raycastTarget = false;
            a._trail.Width = 46f;
            a._fruit = UIStyleHelper.MakeImage(area, "Fruit", UIStyleHelper.Fruit("watermelon"), Color.white, false, false, true);
            a._fruit.rectTransform.sizeDelta = new Vector2(210f, 210f);
            a._fruit.transform.SetSiblingIndex(trailGo.transform.GetSiblingIndex());
            return a;
        }

        public void SetBlade(BladeDefinitionSO blade)
        {
            _blade = blade;
            _trail.SetColors(blade.HeadColor, blade.MidColor, blade.TailColor);
            _trail.Clear();
            Respawn();
        }

        private void Respawn()
        {
            _fruitId = FruitIds[Random.Range(0, FruitIds.Length)];
            _fruit.sprite = UIStyleHelper.Fruit(_fruitId);
            _fruit.enabled = true;
            _respawnAt = -1f;
            UIAnim.PopIn(_fruit.rectTransform, 0.4f);
        }

        private Vector2 Local(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rt, e.position, e.pressEventCamera, out Vector2 p);
            return p;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _trail.Clear();
            _last = Local(eventData);
            _trail.AddPoint(_last);
        }

        public void OnDrag(PointerEventData eventData)
        {
            Vector2 p = Local(eventData);
            _trail.AddPoint(p);
            if (_fruit.enabled && SegmentHitsFruit(_last, p))
            {
                Slice(p - _last);
            }
            _last = p;
        }

        public void OnPointerUp(PointerEventData eventData) { }

        private bool SegmentHitsFruit(Vector2 a, Vector2 b)
        {
            Vector2 c = _fruit.rectTransform.anchoredPosition;
            float r = 90f;
            Vector2 ab = b - a;
            float len = ab.sqrMagnitude;
            float t = len > 0.001f ? Mathf.Clamp01(Vector2.Dot(c - a, ab) / len) : 0f;
            return ((a + ab * t) - c).sqrMagnitude <= r * r;
        }

        private void Slice(Vector2 dir)
        {
            _fruit.enabled = false;
            _respawnAt = Time.unscaledTime + 0.8f;
            var def = GameDatabase.Instance.GetFruitById(_fruitId);
            AudioManager.Instance?.PlayFruitSlice(def, _blade != null ? _blade.SlicePitchOffset : 0f);
            var fx = UIJuiceFX.Instance;
            if (fx == null) return;
            Vector2 p = fx.ToLocal(_fruit.rectTransform);
            Vector2 n = new Vector2(-dir.y, dir.x).normalized;
            fx.Tumble(UIStyleHelper.Fruit(_fruitId, "left"), p, 210f, n * 420f + Vector2.up * 380f, 240f, 0.8f);
            fx.Tumble(UIStyleHelper.Fruit(_fruitId, "right"), p, 210f, -n * 420f + Vector2.up * 380f, -240f, 0.8f);
            fx.Burst(p, def != null ? def.JuiceColor : UITheme.WatermelonRed, 14, 900f);
        }

        private void Update()
        {
            if (_respawnAt > 0f && Time.unscaledTime >= _respawnAt) Respawn();
            if (_fruit != null && _fruit.enabled && !UIAnim.ReducedMotion)
            {
                _fruit.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Sin(Time.unscaledTime * 2.2f) * 18f);
            }
        }
    }
}
