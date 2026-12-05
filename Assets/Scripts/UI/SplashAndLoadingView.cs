using System.Collections;
using FruitSlash.Core;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    public class SplashAndLoadingView : MonoBehaviour
    {
        private GameObject _splashRoot;
        private GameObject _loadingRoot;
        private RectTransform _splashLogo;
        private Image _loadingFill;
        private Text _tipText;

        private static readonly string[] Tips =
        {
            "TIP: Slice 3+ fruits in one swipe for huge Combo multipliers!",
            "TIP: Watch out for red-ringed bombs — slice around them!",
            "TIP: Unlock new Neon Blades to upgrade your slash visuals!",
            "TIP: Arcade Ice Berries freeze time and pause the countdown!",
            "TIP: Try Extreme Survival for 2x coins and intense 10-wave action!"
        };

        public void Build(Transform parent)
        {
            // === 1. SPLASH SCREEN ===
            var splashRt = UIStyleHelper.CreatePanel(parent, "SplashScreen", UITheme.DeepNavy);
            splashRt.anchorMin = Vector2.zero;
            splashRt.anchorMax = Vector2.one;
            splashRt.offsetMin = Vector2.zero;
            splashRt.offsetMax = Vector2.zero;
            _splashRoot = splashRt.gameObject;

            var badge = UIStyleHelper.CreateImage(splashRt, "LogoBadge", Resources.Load<Sprite>("FruitSlash/Art/UI/ui_logo_badge"), Color.white);
            _splashLogo = badge.GetComponent<RectTransform>();
            _splashLogo.sizeDelta = new Vector2(760f, 310f);
            _splashLogo.anchoredPosition = new Vector2(0f, 80f);

            var title = UIStyleHelper.CreateLabel(_splashLogo, "SplashTitle", "FRUIT SLASH", 86, UITheme.ElectricYellow, TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
            title.GetComponent<RectTransform>().sizeDelta = new Vector2(720f, 120f);

            var sub = UIStyleHelper.CreateLabel(splashRt, "SplashSub", "JUICY NEON ARCADE", 34, UITheme.CyberCyan, TextAnchor.MiddleCenter, FontStyle.Bold, true, false);
            var srt = sub.GetComponent<RectTransform>();
            srt.anchoredPosition = new Vector2(0f, -120f);
            srt.sizeDelta = new Vector2(680f, 60f);

            // === 2. LOADING SCREEN ===
            var loadRt = UIStyleHelper.CreatePanel(parent, "LoadingScreen", UITheme.DeepNavy);
            loadRt.anchorMin = Vector2.zero;
            loadRt.anchorMax = Vector2.one;
            loadRt.offsetMin = Vector2.zero;
            loadRt.offsetMax = Vector2.zero;
            _loadingRoot = loadRt.gameObject;

            var loadTitle = UIStyleHelper.CreateLabel(loadRt, "LoadingTitle", "SHARPENING BLADES...", 48, UITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
            var ltrt = loadTitle.GetComponent<RectTransform>();
            ltrt.anchoredPosition = new Vector2(0f, 110f);
            ltrt.sizeDelta = new Vector2(780f, 80f);

            var barBg = UIStyleHelper.CreatePanel(loadRt, "BarBg", UITheme.CardSurface, UIStyleHelper.PillSprite);
            barBg.sizeDelta = new Vector2(700f, 44f);
            barBg.anchoredPosition = new Vector2(0f, 10f);

            var fillGo = new GameObject("BarFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillGo.transform.SetParent(barBg, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.offsetMin = new Vector2(6f, 6f);
            fillRt.offsetMax = new Vector2(6f, -6f);
            _loadingFill = fillGo.GetComponent<Image>();
            _loadingFill.sprite = UIStyleHelper.PillSprite;
            _loadingFill.type = Image.Type.Sliced;
            _loadingFill.color = UITheme.FreshLime;

            _tipText = UIStyleHelper.CreateLabel(loadRt, "Tip", Tips[0], 28, UITheme.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Normal, false, false);
            var tipRt = _tipText.GetComponent<RectTransform>();
            tipRt.anchoredPosition = new Vector2(0f, -95f);
            tipRt.sizeDelta = new Vector2(820f, 90f);

            _splashRoot.SetActive(false);
            _loadingRoot.SetActive(false);
        }

        public void ShowSplash()
        {
            _splashRoot.SetActive(true);
            _loadingRoot.SetActive(false);
            StopAllCoroutines();
            StartCoroutine(SplashRoutine());
        }

        public void ShowLoading()
        {
            _splashRoot.SetActive(false);
            _loadingRoot.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(LoadingRoutine());
        }

        public void HideAll()
        {
            StopAllCoroutines();
            if (_splashRoot != null) _splashRoot.SetActive(false);
            if (_loadingRoot != null) _loadingRoot.SetActive(false);
        }

        private IEnumerator SplashRoutine()
        {
            float elapsed = 0f;
            float duration = 1.15f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / 0.55f);
                // Elastic scale pop & bounce
                float s = t < 0.7f
                    ? Mathf.Lerp(0.35f, 1.10f, t / 0.7f)
                    : Mathf.Lerp(1.10f, 1.0f, (t - 0.7f) / 0.3f);
                if (_splashLogo != null) _splashLogo.localScale = Vector3.one * s;
                yield return null;
            }
            GameManager.Instance.SetState(GameState.Loading);
        }

        private IEnumerator LoadingRoutine()
        {
            if (_tipText != null) _tipText.text = Tips[Random.Range(0, Tips.Length)];

            float elapsed = 0f;
            float duration = 0.85f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                if (_loadingFill != null)
                {
                    var rt = _loadingFill.rectTransform;
                    rt.anchorMax = new Vector2(Mathf.Max(0.06f, progress), 1f);
                }
                yield return null;
            }

            GameManager.Instance.SetState(GameState.MainMenu);
        }
    }
}
