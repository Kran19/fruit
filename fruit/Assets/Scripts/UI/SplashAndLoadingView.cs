using System.Collections;
using FruitSlash.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>Sunset splash with the sliced wordmark dropping in, then a juice-fill loading bar.</summary>
    public class SplashAndLoadingView : MonoBehaviour
    {
        private static readonly string[] Tips =
        {
            "Slice 3 or more fruit in one swipe for a combo!",
            "Bombs glow red. Swipe around them.",
            "Tap the fruit on the menu. They slice too!",
            "Ice Berries freeze the Arcade timer.",
            "Come back daily for bigger treats.",
            "Extreme mode pays double coins."
        };

        private GameObject _root;
        private RectTransform _logo;
        private RectTransform _sunburst;
        private RectTransform _barRoot;
        private RectTransform _barFill;
        private RectTransform _spinner;
        private TextMeshProUGUI _tip;
        private TextMeshProUGUI _tagline;

        public void Build(RectTransform layer)
        {
            var root = UIStyleHelper.Stretch(layer, "SplashLoading");
            _root = root.gameObject;

            var bg = UIStyleHelper.MakeImage(root, "Bg", null, Color.white, true);
            UIStyleHelper.Fill(bg.rectTransform);
            bg.gameObject.AddComponent<UIGradient>().SetColors(UITheme.SunsetTop, UITheme.SunsetMid, UITheme.SunsetBottom);

            var sb = UIStyleHelper.MakeImage(root, "Sunburst", UIStyleHelper.UISprite("fx_sunburst"), new Color(1f, 1f, 1f, 0.2f));
            _sunburst = sb.rectTransform;
            _sunburst.anchoredPosition = new Vector2(0f, 160f);
            _sunburst.sizeDelta = new Vector2(2200f, 2200f);

            var logo = UIStyleHelper.MakeImage(root, "Logo", UIStyleHelper.UISprite("logo_wordmark"), Color.white, false, false, true);
            _logo = logo.rectTransform;
            _logo.anchoredPosition = new Vector2(0f, 180f);
            _logo.sizeDelta = new Vector2(820f, 574f);

            _tagline = UIStyleHelper.MakeText(root, "Tagline", "SLICE  •  SPLASH  •  SMILE", 40, TextStyle.Sticker, Color.white);
            _tagline.rectTransform.anchoredPosition = new Vector2(0f, -170f);
            _tagline.rectTransform.sizeDelta = new Vector2(900f, 70f);

            _barFill = UIStyleHelper.JuiceBar(root, "LoadBar", new Vector2(700f, 54f), UITheme.Lime.Top, UITheme.Lime.Bottom, out _barRoot);
            _barRoot.anchoredPosition = new Vector2(0f, -330f);

            var spin = UIStyleHelper.MakeImage(root, "Spinner", UIStyleHelper.UISprite("ic_orange_slice"), Color.white, false, false, true);
            _spinner = spin.rectTransform;
            _spinner.anchoredPosition = new Vector2(-390f, -330f);
            _spinner.sizeDelta = new Vector2(110f, 110f);

            _tip = UIStyleHelper.MakeText(root, "Tip", Tips[0], 32, TextStyle.BodyOutline, Color.white);
            _tip.rectTransform.anchoredPosition = new Vector2(0f, -440f);
            _tip.rectTransform.sizeDelta = new Vector2(860f, 120f);

            _root.SetActive(false);
        }

        public void ShowSplash()
        {
            _root.SetActive(true);
            _barRoot.gameObject.SetActive(false);
            _spinner.gameObject.SetActive(false);
            _tip.gameObject.SetActive(false);
            _tagline.gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(SplashRoutine());
        }

        public void ShowLoading()
        {
            _root.SetActive(true);
            _barRoot.gameObject.SetActive(true);
            _spinner.gameObject.SetActive(true);
            _tip.gameObject.SetActive(true);
            _tip.text = Tips[Random.Range(0, Tips.Length)];
            StopAllCoroutines();
            StartCoroutine(LoadingRoutine());
        }

        public void HideAll()
        {
            StopAllCoroutines();
            if (_root != null) _root.SetActive(false);
        }

        private void Update()
        {
            if (_root == null || !_root.activeSelf || UIAnim.ReducedMotion) return;
            _sunburst.Rotate(0f, 0f, -10f * Time.unscaledDeltaTime);
            _spinner.Rotate(0f, 0f, -200f * Time.unscaledDeltaTime);
        }

        private IEnumerator SplashRoutine()
        {
            _logo.localScale = Vector3.one;
            UIAnim.MoveFrom(_logo, new Vector2(0f, 900f), 0.6f, 0.05f, UIAnim.OutBounce);
            UIAnim.PopIn(_tagline.rectTransform, 0.4f, 0.55f);
            float t = 0f;
            while (t < 1.4f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            GameManager.Instance.SetState(GameState.Loading);
        }

        private IEnumerator LoadingRoutine()
        {
            float t = 0f;
            const float duration = 0.9f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                UIStyleHelper.SetBar(_barFill, Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            UIStyleHelper.SetBar(_barFill, 1f);
            GameManager.Instance.SetState(GameState.MainMenu);
        }
    }
}
