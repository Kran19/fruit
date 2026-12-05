using System.Collections.Generic;
using FruitSlash.Core;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Minimalist high-readability Gameplay HUD keeping the central slicing arena unobstructed.
    /// Displays Score, Best Score, Lives OR Timer, Pause Button, Combo badge, Power-Up bar, and Challenge Objective.
    /// </summary>
    public class GameplayHUDView : MonoBehaviour
    {
        private GameObject _root;
        private Text _scoreText;
        private Text _bestText;
        private Text _modeTagText;
        private Text _timerText;
        private GameObject _timerBadge;
        private GameObject _livesContainer;
        private readonly List<Image> _heartIcons = new List<Image>(5);

        private GameObject _powerUpBanner;
        private Text _powerUpText;
        private GameObject _challengeBanner;
        private Text _challengeText;

        private Image _screenFlash;
        private float _flashAlpha;
        private Color _flashColor = Color.white;
        private float _scorePopScale = 1f;

        private Sprite _heartFull;
        private Sprite _heartEmpty;

        public void Build(Transform parent)
        {
            _heartFull = UIStyleHelper.LoadIcon("heart");
            _heartEmpty = UIStyleHelper.LoadIcon("heart_empty");

            var rt = UIStyleHelper.CreateFullStretch(parent, "GameplayHUD");
            _root = rt.gameObject;

            // Screen flash overlay (non-blocking raycast)
            var flashGo = new GameObject("ScreenFlash", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            flashGo.transform.SetParent(rt, false);
            var frt = flashGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            _screenFlash = flashGo.GetComponent<Image>();
            _screenFlash.color = Color.clear;
            _screenFlash.raycastTarget = false;

            // === TOP-LEFT: LARGE SCORE + BEST SCORE ===
            var scoreBox = new GameObject("ScoreBox", typeof(RectTransform));
            scoreBox.transform.SetParent(rt, false);
            var sbrt = scoreBox.GetComponent<RectTransform>();
            sbrt.anchorMin = new Vector2(0f, 1f);
            sbrt.anchorMax = new Vector2(0f, 1f);
            sbrt.pivot = new Vector2(0f, 1f);
            sbrt.anchoredPosition = new Vector2(36f, -24f);
            sbrt.sizeDelta = new Vector2(360f, 155f);

            _scoreText = UIStyleHelper.CreateLabel(sbrt, "Score", "0", 86, UITheme.ElectricYellow, TextAnchor.UpperLeft, FontStyle.Bold, true, true);
            var scrt = _scoreText.GetComponent<RectTransform>();
            scrt.anchorMin = Vector2.zero;
            scrt.anchorMax = Vector2.one;
            scrt.offsetMin = Vector2.zero;
            scrt.offsetMax = Vector2.zero;

            _bestText = UIStyleHelper.CreateLabel(sbrt, "Best", "BEST 0", 28, UITheme.CyberCyan, TextAnchor.LowerLeft, FontStyle.Bold, true, false);
            var btrt = _bestText.GetComponent<RectTransform>();
            btrt.anchorMin = new Vector2(0f, 0f);
            btrt.anchorMax = new Vector2(1f, 0.36f);
            btrt.offsetMin = new Vector2(4f, 0f);
            btrt.offsetMax = Vector2.zero;

            // === TOP-CENTER: MODE TAG + LIVES OR TIMER ===
            var centerBox = new GameObject("CenterStatus", typeof(RectTransform));
            centerBox.transform.SetParent(rt, false);
            var cbrt = centerBox.GetComponent<RectTransform>();
            cbrt.anchorMin = new Vector2(0.5f, 1f);
            cbrt.anchorMax = new Vector2(0.5f, 1f);
            cbrt.pivot = new Vector2(0.5f, 1f);
            cbrt.anchoredPosition = new Vector2(0f, -24f);
            cbrt.sizeDelta = new Vector2(360f, 155f);

            _modeTagText = UIStyleHelper.CreateLabel(cbrt, "ModeTag", "CLASSIC", 24, UITheme.TextSecondary, TextAnchor.UpperCenter, FontStyle.Bold, true, false);
            var mtrt = _modeTagText.GetComponent<RectTransform>();
            mtrt.anchorMin = new Vector2(0f, 0.72f);
            mtrt.anchorMax = new Vector2(1f, 1f);
            mtrt.offsetMin = Vector2.zero;
            mtrt.offsetMax = Vector2.zero;

            // Timer badge
            var timerPill = UIStyleHelper.CreatePanel(cbrt, "TimerPill", UITheme.CardSurface, UIStyleHelper.PillSprite);
            timerPill.anchoredPosition = new Vector2(0f, -18f);
            timerPill.sizeDelta = new Vector2(210f, 76f);
            _timerBadge = timerPill.gameObject;

            _timerText = UIStyleHelper.CreateLabel(timerPill, "TimerTxt", "60", 48, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
            var ttrt = _timerText.GetComponent<RectTransform>();
            ttrt.anchorMin = Vector2.zero;
            ttrt.anchorMax = Vector2.one;
            ttrt.offsetMin = Vector2.zero;
            ttrt.offsetMax = Vector2.zero;

            // Lives hearts container
            var livesGo = new GameObject("LivesContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            livesGo.transform.SetParent(cbrt, false);
            var lrt = livesGo.GetComponent<RectTransform>();
            lrt.anchoredPosition = new Vector2(0f, -16f);
            lrt.sizeDelta = new Vector2(310f, 64f);
            var hlg = livesGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            _livesContainer = livesGo;

            for (int i = 0; i < 5; i++)
            {
                var h = UIStyleHelper.CreateImage(livesGo.transform, "Heart_" + i, _heartFull, Color.white);
                h.GetComponent<RectTransform>().sizeDelta = new Vector2(52f, 52f);
                _heartIcons.Add(h);
            }

            // === TOP-RIGHT: PAUSE BUTTON ===
            var pauseBtn = UIStyleHelper.CreateCircleIconButton(rt, "PauseBtn", UIStyleHelper.LoadIcon("pause"), UITheme.CardSurfaceLight, 96f,
                () => GameManager.Instance.PauseGame());
            var pbrt = pauseBtn.GetComponent<RectTransform>();
            pbrt.anchorMin = new Vector2(1f, 1f);
            pbrt.anchorMax = new Vector2(1f, 1f);
            pbrt.anchoredPosition = new Vector2(-78f, -78f);

            // === COMPACT POWER-UP BANNER (just below top bar) ===
            var puPill = UIStyleHelper.CreatePanel(rt, "PowerUpBanner", UITheme.CyberCyan, UIStyleHelper.PillSprite);
            puPill.anchorMin = new Vector2(0.5f, 1f);
            puPill.anchorMax = new Vector2(0.5f, 1f);
            puPill.anchoredPosition = new Vector2(0f, -196f);
            puPill.sizeDelta = new Vector2(440f, 62f);
            _powerUpBanner = puPill.gameObject;
            _powerUpText = UIStyleHelper.CreateLabel(puPill, "PUTxt", "FREEZE! 5.0s", 30, UITheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold, false, false);
            var putrt = _powerUpText.GetComponent<RectTransform>();
            putrt.anchorMin = Vector2.zero;
            putrt.anchorMax = Vector2.one;
            putrt.offsetMin = Vector2.zero;
            putrt.offsetMax = Vector2.zero;
            _powerUpBanner.SetActive(false);

            // === COMPACT CHALLENGE OBJECTIVE PILL ===
            var chPill = UIStyleHelper.CreatePanel(rt, "ChallengeBanner", UITheme.CardSurface, UIStyleHelper.PillSprite);
            chPill.anchorMin = new Vector2(0.5f, 1f);
            chPill.anchorMax = new Vector2(0.5f, 1f);
            chPill.anchoredPosition = new Vector2(0f, -196f);
            chPill.sizeDelta = new Vector2(760f, 62f);
            _challengeBanner = chPill.gameObject;
            _challengeText = UIStyleHelper.CreateLabel(chPill, "ChTxt", "", 26, UITheme.ElectricYellow, TextAnchor.MiddleCenter, FontStyle.Bold, false, false);
            var chtrt = _challengeText.GetComponent<RectTransform>();
            chtrt.anchorMin = Vector2.zero;
            chtrt.anchorMax = Vector2.one;
            chtrt.offsetMin = new Vector2(20f, 0f);
            chtrt.offsetMax = new Vector2(-20f, 0f);
            _challengeBanner.SetActive(false);

            SubscribeEvents();
            _root.SetActive(false);
        }

        private void SubscribeEvents()
        {
            GameEvents.OnScoreChanged += OnScoreChanged;
            GameEvents.OnLivesChanged += OnLivesChanged;
            GameEvents.OnTimerChanged += OnTimerChanged;
            GameEvents.OnPowerUpChanged += OnPowerUpChanged;
            GameEvents.OnChallengeObjectiveChanged += OnChallengeObjectiveChanged;
            GameEvents.OnBombSliced += OnBombSliced;
            GameEvents.OnFruitMissed += OnFruitMissed;
        }

        private void OnDestroy()
        {
            GameEvents.OnScoreChanged -= OnScoreChanged;
            GameEvents.OnLivesChanged -= OnLivesChanged;
            GameEvents.OnTimerChanged -= OnTimerChanged;
            GameEvents.OnPowerUpChanged -= OnPowerUpChanged;
            GameEvents.OnChallengeObjectiveChanged -= OnChallengeObjectiveChanged;
            GameEvents.OnBombSliced -= OnBombSliced;
            GameEvents.OnFruitMissed -= OnFruitMissed;
        }

        public void Show()
        {
            _root.SetActive(true);
            var gm = GameManager.Instance;
            var mc = gm.ModeController;
            _modeTagText.text = mc.ActiveChallenge != null
                ? $"LVL {mc.ActiveChallenge.LevelIndex} • {mc.ActiveChallenge.Title.ToUpper()}"
                : mc.ModeConfig.DisplayName;

            bool showTimer = mc.ActiveChallenge != null || mc.ModeConfig.UseTimer;
            bool showLives = mc.ActiveChallenge != null || mc.ModeConfig.UseLives;
            _timerBadge.SetActive(showTimer);
            _livesContainer.SetActive(showLives && !showTimer);
            if (showLives && showTimer)
            {
                // Challenge shows both timer & lives cleanly side-by-side by shifting lives below timer
                _livesContainer.SetActive(true);
                _livesContainer.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -86f);
            }
            else
            {
                _livesContainer.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -16f);
            }

            _challengeBanner.SetActive(mc.ActiveChallenge != null);
            _powerUpBanner.SetActive(false);
            _flashAlpha = 0f;
            _screenFlash.color = Color.clear;
        }

        public void Hide() => _root.SetActive(false);

        private void OnScoreChanged(int score, int best)
        {
            if (_scoreText != null)
            {
                _scoreText.text = score.ToString("N0");
                _scorePopScale = 1.24f;
            }
            if (_bestText != null)
            {
                _bestText.text = $"BEST {best:N0}";
            }
        }

        private void OnLivesChanged(int current, int max)
        {
            for (int i = 0; i < _heartIcons.Count; i++)
            {
                bool visible = i < max;
                _heartIcons[i].gameObject.SetActive(visible);
                if (visible)
                {
                    _heartIcons[i].sprite = i < current ? _heartFull : _heartEmpty;
                }
            }
        }

        private void OnTimerChanged(float remaining, float total)
        {
            if (_timerText == null) return;
            int secs = Mathf.CeilToInt(remaining);
            _timerText.text = secs.ToString();
            _timerText.color = secs <= 10 ? UITheme.WatermelonRed : Color.white;
        }

        private void OnPowerUpChanged(PowerUpType type, float remaining)
        {
            if (_powerUpBanner == null) return;
            if (type == PowerUpType.None || remaining <= 0f)
            {
                _powerUpBanner.SetActive(false);
                return;
            }

            _powerUpBanner.SetActive(true);
            var img = _powerUpBanner.GetComponent<Image>();
            switch (type)
            {
                case PowerUpType.Freeze:
                    img.color = UITheme.CyberCyan;
                    _powerUpText.text = $"FREEZE TIME!  {remaining:0.0}s";
                    break;
                case PowerUpType.Frenzy:
                    img.color = UITheme.NeonViolet;
                    _powerUpText.text = $"FRUIT FRENZY!  {remaining:0.0}s";
                    break;
                case PowerUpType.DoublePoints:
                    img.color = UITheme.ElectricYellow;
                    _powerUpText.text = $"2X DOUBLE SCORE!  {remaining:0.0}s";
                    break;
            }
        }

        private void OnChallengeObjectiveChanged(int current, int target, string label)
        {
            if (_challengeBanner == null || _challengeText == null) return;
            _challengeBanner.SetActive(true);
            _challengeText.text = label;
            _challengeText.color = current >= target ? UITheme.FreshLime : UITheme.ElectricYellow;
        }

        private void OnBombSliced(Vector2 pos, BombRuleType rule)
        {
            _flashColor = rule == BombRuleType.InstantGameOver ? Color.white : UITheme.WatermelonRed;
            _flashAlpha = rule == BombRuleType.InstantGameOver ? 0.85f : 0.45f;
        }

        private void OnFruitMissed(string fruitId, Vector2 pos)
        {
            _flashColor = UITheme.WatermelonRed;
            _flashAlpha = 0.28f;
        }

        private void Update()
        {
            if (!_root.activeSelf) return;
            float dt = Time.unscaledDeltaTime;

            if (_scorePopScale > 1.001f && _scoreText != null)
            {
                _scorePopScale = Mathf.Lerp(_scorePopScale, 1f, dt * 14f);
                _scoreText.rectTransform.localScale = Vector3.one * _scorePopScale;
            }

            if (_flashAlpha > 0.001f)
            {
                _flashAlpha = Mathf.Max(0f, _flashAlpha - dt * 2.2f);
                _screenFlash.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, _flashAlpha);
            }
        }
    }
}
