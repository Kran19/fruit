using System;
using FruitSlash.Audio;
using FruitSlash.Core;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Fruit-slice wipe between screens: two juicy halves close along a diagonal, the screen
    /// swaps underneath while a glowing slash flashes across the cut, then the halves fly apart.
    /// Reduced Motion swaps instantly.
    /// </summary>
    public class ScreenTransitionController : MonoBehaviour
    {
        private const float Angle = -24f;
        private const float CloseTime = 0.2f;
        private const float OpenTime = 0.3f;

        private RectTransform _wipe;
        private RectTransform _halfA;
        private RectTransform _halfB;
        private RectTransform _slash;
        private Image _slashImg;
        private CanvasGroup _group;
        private float _travel;

        private enum Phase { Idle, Closing, Flash, Opening }
        private Phase _phase = Phase.Idle;
        private float _t;
        private Action _midpoint;
        private bool _runAgain;

        public bool IsBusy => _phase != Phase.Idle;

        public void Build(RectTransform layer)
        {
            _group = layer.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;

            _wipe = UIStyleHelper.Rect(layer, "Wipe");
            UIStyleHelper.Place(_wipe, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            _wipe.localRotation = Quaternion.Euler(0f, 0f, Angle);

            _halfA = BuildHalf("HalfA", new Vector2(0.5f, 0f), UITheme.SunsetTop, UITheme.SunsetMid, true);
            _halfB = BuildHalf("HalfB", new Vector2(0.5f, 1f), UITheme.SunsetMid, UITheme.SunsetBottom, false);

            _slashImg = UIStyleHelper.MakeImage(_wipe, "Slash", UIStyleHelper.UISprite("fx_slash_streak"), Color.white);
            _slash = _slashImg.rectTransform;
            _slash.sizeDelta = new Vector2(3200f, 90f);
            _slash.localScale = new Vector3(0f, 1f, 1f);

            SetOpen(1f);
            layer.gameObject.SetActive(true);
            _wipe.gameObject.SetActive(false);
        }

        private RectTransform BuildHalf(string name, Vector2 pivot, Color top, Color bottom, bool upper)
        {
            var img = UIStyleHelper.MakeImage(_wipe, name, null, Color.white);
            var rt = img.rectTransform;
            rt.pivot = pivot;
            rt.sizeDelta = new Vector2(5200f, 3000f);
            rt.anchoredPosition = Vector2.zero;
            UIStyleHelper.AddGradient(img, top, bottom);

            // Cream rind band + ink line along the cut edge, like a sliced fruit.
            var band = UIStyleHelper.MakeImage(rt, "Rind", null, UITheme.Cream);
            var brt = band.rectTransform;
            brt.anchorMin = new Vector2(0f, upper ? 0f : 1f);
            brt.anchorMax = new Vector2(1f, upper ? 0f : 1f);
            brt.pivot = new Vector2(0.5f, upper ? 0f : 1f);
            brt.sizeDelta = new Vector2(0f, 26f);
            var ink = UIStyleHelper.MakeImage(rt, "Ink", null, UITheme.InkBrown);
            var irt = ink.rectTransform;
            irt.anchorMin = brt.anchorMin;
            irt.anchorMax = brt.anchorMax;
            irt.pivot = brt.pivot;
            irt.sizeDelta = new Vector2(0f, 8f);

            // Seeds pattern for character.
            for (int i = 0; i < 26; i++)
            {
                var seed = UIStyleHelper.MakeImage(rt, "Seed", UIStyleHelper.UISprite("fx_drop"), new Color(1f, 1f, 1f, 0.16f), false, false, true);
                var srt = seed.rectTransform;
                srt.anchorMin = srt.anchorMax = new Vector2(0.5f, upper ? 0f : 1f);
                float x = (i % 13 - 6) * 210f + (i / 13) * 100f;
                float y = (upper ? 1f : -1f) * (160f + (i / 13) * 260f + (i % 3) * 50f);
                srt.anchoredPosition = new Vector2(x, y);
                srt.sizeDelta = new Vector2(60f, 60f);
                srt.localRotation = Quaternion.Euler(0f, 0f, i * 37f);
            }
            return rt;
        }

        private void SetOpen(float amount)
        {
            if (_halfA == null) return;
            if (_travel <= 0f) _travel = 2600f;
            _halfA.anchoredPosition = new Vector2(0f, _travel * amount);
            _halfB.anchoredPosition = new Vector2(0f, -_travel * amount);
        }

        /// <summary>Plays the wipe; midpoint runs while the screen is fully covered.</summary>
        public void Play(Action midpoint)
        {
            if (UIAnim.ReducedMotion)
            {
                midpoint?.Invoke();
                return;
            }

            switch (_phase)
            {
                case Phase.Idle:
                    _midpoint = midpoint;
                    StartClosing();
                    break;
                case Phase.Closing:
                    _midpoint = midpoint; // latest target wins
                    break;
                default:
                    _midpoint = midpoint;
                    _runAgain = true;
                    break;
            }
        }

        private void StartClosing()
        {
            _phase = Phase.Closing;
            _t = 0f;
            _wipe.gameObject.SetActive(true);
            _group.blocksRaycasts = true;
            _slash.localScale = new Vector3(0f, 1f, 1f);
            AudioManager.Instance?.PlayUi(UiSound.Transition);
        }

        private void Update()
        {
            if (_phase == Phase.Idle) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _t += dt;

            switch (_phase)
            {
                case Phase.Closing:
                {
                    float k = Mathf.Clamp01(_t / CloseTime);
                    SetOpen(1f - UIAnim.InCubic(k));
                    if (k >= 1f)
                    {
                        var mid = _midpoint;
                        _midpoint = null;
                        mid?.Invoke();
                        _phase = Phase.Flash;
                        _t = 0f;
                    }
                    break;
                }
                case Phase.Flash:
                {
                    float k = Mathf.Clamp01(_t / 0.12f);
                    _slash.localScale = new Vector3(UIAnim.OutCubic(k), 1f, 1f);
                    _slashImg.color = new Color(1f, 1f, 0.92f, 1f);
                    if (k >= 1f)
                    {
                        _phase = Phase.Opening;
                        _t = 0f;
                    }
                    break;
                }
                case Phase.Opening:
                {
                    float k = Mathf.Clamp01(_t / OpenTime);
                    SetOpen(UIAnim.OutCubic(k));
                    _slashImg.color = new Color(1f, 1f, 0.92f, 1f - k);
                    if (k >= 1f)
                    {
                        if (_runAgain)
                        {
                            _runAgain = false;
                            StartClosing();
                        }
                        else
                        {
                            _phase = Phase.Idle;
                            _wipe.gameObject.SetActive(false);
                            _group.blocksRaycasts = false;
                        }
                    }
                    break;
                }
            }
        }
    }
}
