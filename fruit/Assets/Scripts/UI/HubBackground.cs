using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Full-screen animated gradient behind every hub screen. Each screen picks its own warm
    /// palette; colours cross-fade and gently breathe. Optional sprite overlay (e.g. a map sea)
    /// and a slowly rotating sunburst.
    /// </summary>
    public class HubBackground : MonoBehaviour
    {
        private Image _gradientImg;
        private UIGradient _gradient;
        private Image _sprite;
        private RectTransform _sunburst;
        private Image _sunburstImg;

        private Color _top, _mid, _bottom;
        private Color _fromTop, _fromMid, _fromBottom;
        private Color _toTop, _toMid, _toBottom;
        private float _blend = 1f;

        public void Build(RectTransform layer)
        {
            _gradientImg = UIStyleHelper.MakeImage(layer, "Gradient", null, Color.white);
            UIStyleHelper.Fill(_gradientImg.rectTransform);
            _gradient = _gradientImg.gameObject.AddComponent<UIGradient>();

            _sprite = UIStyleHelper.MakeImage(layer, "Sprite", null, Color.white);
            UIStyleHelper.Fill(_sprite.rectTransform);
            _sprite.gameObject.SetActive(false);

            _sunburstImg = UIStyleHelper.MakeImage(layer, "Sunburst", UIStyleHelper.UISprite("fx_sunburst"), new Color(1f, 1f, 1f, 0.16f));
            _sunburst = _sunburstImg.rectTransform;
            _sunburst.anchorMin = _sunburst.anchorMax = new Vector2(0.5f, 0.78f);
            _sunburst.sizeDelta = new Vector2(2200f, 2200f);

            SetPalette(UITheme.SunsetTop, UITheme.SunsetMid, UITheme.SunsetBottom, true);
        }

        public void SetPalette(Color top, Color mid, Color bottom, bool instant = false, Sprite sprite = null, float sunburstAlpha = 0.16f)
        {
            _fromTop = _top; _fromMid = _mid; _fromBottom = _bottom;
            _toTop = top; _toMid = mid; _toBottom = bottom;
            _blend = instant ? 1f : 0f;
            if (instant) { _top = top; _mid = mid; _bottom = bottom; Apply(0f); }

            _sprite.sprite = sprite;
            _sprite.gameObject.SetActive(sprite != null);
            _sunburstImg.color = new Color(1f, 1f, 1f, sunburstAlpha);
        }

        public void SetVisible(bool visible)
        {
            gameObject.SetActive(visible);
        }

        private void Apply(float breathe)
        {
            Color top = Color.Lerp(_top, Color.white, breathe * 0.06f);
            _gradient.SetColors(top, _mid, _bottom);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_blend < 1f)
            {
                _blend = Mathf.Min(1f, _blend + dt * 3f);
                _top = Color.Lerp(_fromTop, _toTop, _blend);
                _mid = Color.Lerp(_fromMid, _toMid, _blend);
                _bottom = Color.Lerp(_fromBottom, _toBottom, _blend);
            }

            bool reduced = UIAnim.ReducedMotion;
            float breathe = reduced ? 0f : (Mathf.Sin(Time.unscaledTime * 0.6f) * 0.5f + 0.5f);
            Apply(breathe);
            if (!reduced) _sunburst.Rotate(0f, 0f, -6f * dt);
        }
    }
}
