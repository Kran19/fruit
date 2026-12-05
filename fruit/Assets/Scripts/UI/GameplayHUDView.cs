using System.Collections.Generic;
using FruitSlash.Audio;
using FruitSlash.Core;
using FruitSlash.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Minimal sticker-style HUD that keeps the centre free: big score with a juice bar that
    /// charges toward the next level, strawberry lives that split in half when lost, an
    /// orange-slice radial timer, a stacking combo badge with screen-edge glow, and a small
    /// semi-transparent pause button.
    /// </summary>
    public class GameplayHUDView : MonoBehaviour
    {
        private const float ComboHoldSeconds = 3.2f;

        private GameObject _root;
        private TextMeshProUGUI _score;
        private TextMeshProUGUI _best;
        private RectTransform _scoreRt;
        private RectTransform _barFill;
        private RectTransform _barRoot;
        private TextMeshProUGUI _levelLabel;
        private int _juiceLevel = -1;

        private RectTransform _timerRoot;
        private Image _timerSlice;
        private TextMeshProUGUI _timerText;
        private int _lastTimerSecond = -1;

        private RectTransform _livesRoot;
        private readonly List<Image> _lifeFull = new List<Image>(5);
        private readonly List<Image> _lifeEmpty = new List<Image>(5);
        private int _shownLives = -1;

        private RectTransform _comboRoot;
        private RectTransform _comboBurst;
        private TextMeshProUGUI _comboCount;
        private TextMeshProUGUI _comboLabel;
        private float _comboUntil = -1f;
        private bool _comboVisible;

        private Image _edgeGlow;
        private float _edgeAlpha;
        private Color _edgeColor = Color.white;
        private Image _flash;
        private float _flashAlpha;

        private RectTransform _powerRoot;
        private TextMeshProUGUI _powerText;
        private Image _powerIcon;
        private RectTransform _objectiveRoot;
        private TextMeshProUGUI _objectiveText;

        private int[] _levelThresholds;

        public void Build(UIRoots roots)
        {
            var popups = roots.Popups;
            _edgeGlow = UIStyleHelper.MakeImage(popups, "EdgeGlow", UIStyleHelper.UISprite("fx_edge_glow"), Color.clear, false, true);
            UIStyleHelper.Fill(_edgeGlow.rectTransform);
            _edgeGlow.pixelsPerUnitMultiplier = 0.6f;
            _flash = UIStyleHelper.MakeImage(popups, "Flash", null, Color.clear);
            UIStyleHelper.Fill(_flash.rectTransform);

            var rt = UIStyleHelper.Stretch(roots.Safe, "HUD");
            _root = rt.gameObject;

            BuildScore(rt);
            BuildTimer(rt);
            BuildLives(rt);
            BuildPause(rt);
            BuildCombo(rt);
            BuildPills(rt);

            var tiers = GameDatabase.Instance.DifficultyProfile.Tiers;
            _levelThresholds = new int[tiers.Length];
            for (int i = 0; i < tiers.Length; i++) _levelThresholds[i] = tiers[i].MinScore;

            GameEvents.OnScoreChanged += OnScoreChanged;
            GameEvents.OnLivesChanged += OnLivesChanged;
            GameEvents.OnTimerChanged += OnTimerChanged;
            GameEvents.OnPowerUpChanged += OnPowerUpChanged;
            GameEvents.OnChallengeObjectiveChanged += OnObjectiveChanged;
            GameEvents.OnComboTriggered += OnCombo;
            GameEvents.OnBombSliced += OnBomb;
            GameEvents.OnFruitMissed += OnMiss;
            GameEvents.OnStateChanged += OnStateChanged;

            _root.SetActive(false);
        }

        private void OnStateChanged(GameState from, GameState to)
        {
            if (to == GameState.GameOverBanner) BreakCombo();
        }

        private void OnDestroy()
        {
            GameEvents.OnScoreChanged -= OnScoreChanged;
            GameEvents.OnLivesChanged -= OnLivesChanged;
            GameEvents.OnTimerChanged -= OnTimerChanged;
            GameEvents.OnPowerUpChanged -= OnPowerUpChanged;
            GameEvents.OnChallengeObjectiveChanged -= OnObjectiveChanged;
            GameEvents.OnComboTriggered -= OnCombo;
            GameEvents.OnBombSliced -= OnBomb;
            GameEvents.OnFruitMissed -= OnMiss;
            GameEvents.OnStateChanged -= OnStateChanged;
        }

        private void BuildScore(RectTransform rt)
        {
            var box = UIStyleHelper.Rect(rt, "ScoreBox");
            box.anchorMin = box.anchorMax = new Vector2(0f, 1f);
            box.pivot = new Vector2(0f, 1f);
            box.anchoredPosition = new Vector2(34f, -20f);
            box.sizeDelta = new Vector2(420f, 230f);

            _score = UIStyleHelper.HeroText(box, "Score", "0", 120, TextAlignmentOptions.TopLeft);
            _scoreRt = _score.rectTransform;
            _scoreRt.anchorMin = new Vector2(0f, 1f);
            _scoreRt.anchorMax = new Vector2(1f, 1f);
            _scoreRt.pivot = new Vector2(0.1f, 0.6f);
            _scoreRt.sizeDelta = new Vector2(0f, 140f);
            _scoreRt.anchoredPosition = new Vector2(0f, -70f);

            _levelLabel = UIStyleHelper.MakeText(box, "Level", "LV 1", 28, TextStyle.StickerSmall, Color.white, TextAlignmentOptions.Left);
            var lrt = _levelLabel.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0f, 1f);
            lrt.pivot = new Vector2(0f, 0.5f);
            lrt.anchoredPosition = new Vector2(4f, -162f);
            lrt.sizeDelta = new Vector2(90f, 40f);

            _barFill = UIStyleHelper.JuiceBar(box, "JuiceBar", new Vector2(270f, 34f), UITheme.HeroYellow, UITheme.HeroOrange, out _barRoot);
            _barRoot.anchorMin = _barRoot.anchorMax = new Vector2(0f, 1f);
            _barRoot.pivot = new Vector2(0f, 0.5f);
            _barRoot.anchoredPosition = new Vector2(96f, -162f);

            _best = UIStyleHelper.MakeText(box, "Best", "BEST 0", 28, TextStyle.StickerSmall, Color.white, TextAlignmentOptions.Left);
            var brt = _best.rectTransform;
            brt.anchorMin = brt.anchorMax = new Vector2(0f, 1f);
            brt.pivot = new Vector2(0f, 0.5f);
            brt.anchoredPosition = new Vector2(4f, -206f);
            brt.sizeDelta = new Vector2(380f, 40f);
        }

        private void BuildTimer(RectTransform rt)
        {
            _timerRoot = UIStyleHelper.Rect(rt, "Timer");
            _timerRoot.anchorMin = _timerRoot.anchorMax = new Vector2(0.5f, 1f);
            _timerRoot.anchoredPosition = new Vector2(0f, -110f);
            _timerRoot.sizeDelta = new Vector2(176f, 176f);

            var disc = UIStyleHelper.MakeImage(_timerRoot, "Disc", UIStyleHelper.UISprite("timer_disc"), Color.white, false, false, true);
            UIStyleHelper.Fill(disc.rectTransform);
            _timerSlice = UIStyleHelper.MakeImage(_timerRoot, "Slice", UIStyleHelper.UISprite("ic_orange_slice"), Color.white, false, false, true);
            UIStyleHelper.Fill(_timerSlice.rectTransform, 4f);
            _timerSlice.type = Image.Type.Filled;
            _timerSlice.fillMethod = Image.FillMethod.Radial360;
            _timerSlice.fillOrigin = (int)Image.Origin360.Top;
            _timerSlice.fillClockwise = false;

            _timerText = UIStyleHelper.MakeText(_timerRoot, "Seconds", "60", 64, TextStyle.Sticker, Color.white);
            UIStyleHelper.Fill(_timerText.rectTransform);
        }

        private void BuildLives(RectTransform rt)
        {
            _livesRoot = UIStyleHelper.Rect(rt, "Lives");
            _livesRoot.anchorMin = _livesRoot.anchorMax = new Vector2(0.5f, 1f);
            _livesRoot.anchoredPosition = new Vector2(0f, -78f);
            _livesRoot.sizeDelta = new Vector2(440f, 96f);

            var berry = UIStyleHelper.Fruit("strawberry");
            for (int i = 0; i < 5; i++)
            {
                var slot = UIStyleHelper.Rect(_livesRoot, "Slot" + i);
                slot.sizeDelta = new Vector2(88f, 88f);
                var empty = UIStyleHelper.MakeImage(slot, "Empty", berry, new Color(0.23f, 0.12f, 0.07f, 0.35f), false, false, true);
                UIStyleHelper.Fill(empty.rectTransform);
                var full = UIStyleHelper.MakeImage(slot, "Full", berry, Color.white, false, false, true);
                UIStyleHelper.Fill(full.rectTransform);
                _lifeEmpty.Add(empty);
                _lifeFull.Add(full);
            }
        }

        private void BuildPause(RectTransform rt)
        {
            var pause = UIStyleHelper.IconButton(rt, "Pause", UIStyleHelper.UISprite("ic_pause"), UITheme.CreamBtn, 84f,
                () => GameManager.Instance.PauseGame(), UiSound.Pop);
            var prt = (RectTransform)pause.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(1f, 1f);
            prt.anchoredPosition = new Vector2(-70f, -70f);
            pause.IconImage.color = UITheme.InkBrown;
            pause.GetComponent<CanvasGroup>().alpha = 0.7f;
        }

        private void BuildCombo(RectTransform rt)
        {
            _comboRoot = UIStyleHelper.Rect(rt, "ComboBadge");
            _comboRoot.anchorMin = _comboRoot.anchorMax = new Vector2(1f, 1f);
            _comboRoot.anchoredPosition = new Vector2(-130f, -230f);
            _comboRoot.sizeDelta = new Vector2(220f, 170f);

            var burst = UIStyleHelper.MakeImage(_comboRoot, "Burst", UIStyleHelper.UISprite("fx_sunburst"), Color.white);
            _comboBurst = burst.rectTransform;
            _comboBurst.sizeDelta = new Vector2(300f, 300f);

            _comboCount = UIStyleHelper.MakeText(_comboRoot, "Count", "x3", 92, TextStyle.Hero, Color.white);
            _comboCount.rectTransform.anchoredPosition = new Vector2(0f, 18f);
            _comboCount.rectTransform.sizeDelta = new Vector2(240f, 110f);

            _comboLabel = UIStyleHelper.MakeText(_comboRoot, "Label", "NICE!", 30, TextStyle.StickerSmall, Color.white, TextAlignmentOptions.Center, true);
            _comboLabel.rectTransform.anchoredPosition = new Vector2(0f, -54f);
            _comboLabel.rectTransform.sizeDelta = new Vector2(260f, 44f);

            _comboRoot.gameObject.SetActive(false);
        }

        private void BuildPills(RectTransform rt)
        {
            _powerRoot = UIStyleHelper.Card(rt, "PowerUp", new Vector2(470f, 78f), UITheme.Cream, 5f, false);
            _powerRoot.anchorMin = _powerRoot.anchorMax = new Vector2(0.5f, 1f);
            _powerRoot.anchoredPosition = new Vector2(0f, -258f);
            _powerIcon = UIStyleHelper.MakeImage(_powerRoot, "Icon", null, Color.white, false, false, true);
            _powerIcon.rectTransform.anchorMin = _powerIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _powerIcon.rectTransform.anchoredPosition = new Vector2(46f, 0f);
            _powerIcon.rectTransform.sizeDelta = new Vector2(84f, 84f);
            _powerText = UIStyleHelper.MakeText(_powerRoot, "Text", "", 30, TextStyle.Display, UITheme.InkBrown, TextAlignmentOptions.Center, true);
            UIStyleHelper.Fill(_powerText.rectTransform);
            _powerText.rectTransform.offsetMin = new Vector2(90f, 0f);
            _powerRoot.gameObject.SetActive(false);

            _objectiveRoot = UIStyleHelper.Card(rt, "Objective", new Vector2(640f, 70f), UITheme.Cream, 5f, false);
            _objectiveRoot.anchorMin = _objectiveRoot.anchorMax = new Vector2(0.5f, 1f);
            _objectiveRoot.anchoredPosition = new Vector2(0f, -300f);
            _objectiveText = UIStyleHelper.MakeText(_objectiveRoot, "Text", "", 28, TextStyle.Display, UITheme.InkBrown, TextAlignmentOptions.Center, true);
            UIStyleHelper.Fill(_objectiveText.rectTransform, 8f);
            _objectiveRoot.gameObject.SetActive(false);
        }

        public void Show()
        {
            bool wasHidden = !_root.activeSelf;
            _root.SetActive(true);
            if (!wasHidden) return;

            var mc = GameManager.Instance.ModeController;
            bool timer = mc.ActiveChallenge != null || (mc.ModeConfig != null && mc.ModeConfig.UseTimer);
            bool lives = mc.ActiveChallenge != null || (mc.ModeConfig != null && mc.ModeConfig.UseLives);
            _timerRoot.gameObject.SetActive(timer);
            _livesRoot.gameObject.SetActive(lives);
            _livesRoot.anchoredPosition = new Vector2(0f, timer ? -240f : -78f);
            _objectiveRoot.anchoredPosition = new Vector2(0f, timer && lives ? -330f : -258f);
            _objectiveRoot.gameObject.SetActive(mc.ActiveChallenge != null);
            _powerRoot.gameObject.SetActive(false);
            _comboRoot.gameObject.SetActive(false);
            _comboVisible = false;
            _comboUntil = -1f;
            _shownLives = -1;
            _juiceLevel = -1;
            _lastTimerSecond = -1;
            _edgeAlpha = 0f;
            _flashAlpha = 0f;
            _edgeGlow.color = Color.clear;
            _flash.color = Color.clear;

            UIAnim.MoveFrom((RectTransform)_score.transform.parent, new Vector2(-500f, 0f), 0.45f);
            if (timer) UIAnim.PopIn(_timerRoot, 0.45f, 0.1f);
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
            if (_edgeGlow != null) _edgeGlow.color = Color.clear;
            if (_flash != null) _flash.color = Color.clear;
            _edgeAlpha = 0f;
            _flashAlpha = 0f;
        }

        // ---------------------------------------------------------------- events
        private void OnScoreChanged(int score, int best)
        {
            if (_score == null) return;
            _score.text = score.ToString("N0");
            _best.text = $"BEST {best:N0}";
            if (_root.activeSelf) UIAnim.Punch(_scoreRt, 0.16f, 0.25f);
            UpdateJuiceBar(score);
        }

        private void UpdateJuiceBar(int score)
        {
            var mc = GameManager.Instance != null ? GameManager.Instance.ModeController : null;
            if (mc != null && mc.ActiveChallenge != null)
            {
                int target = Mathf.Max(1, mc.ActiveChallenge.TargetScore);
                UIStyleHelper.SetBar(_barFill, Mathf.Clamp01(score / (float)target));
                _levelLabel.text = $"LV {mc.ActiveChallenge.LevelIndex}";
                return;
            }

            int level = 0;
            for (int i = 0; i < _levelThresholds.Length; i++)
                if (score >= _levelThresholds[i]) level = i;

            int lo, hi;
            if (level < _levelThresholds.Length - 1)
            {
                lo = _levelThresholds[level];
                hi = _levelThresholds[level + 1];
            }
            else
            {
                int last = _levelThresholds[_levelThresholds.Length - 1];
                int extra = (score - last) / 250;
                level += extra;
                lo = last + extra * 250;
                hi = lo + 250;
            }

            UIStyleHelper.SetBar(_barFill, (score - lo) / (float)Mathf.Max(1, hi - lo));
            if (level != _juiceLevel)
            {
                bool levelUp = _juiceLevel >= 0 && level > _juiceLevel;
                _juiceLevel = level;
                _levelLabel.text = $"LV {level + 1}";
                if (levelUp && UIJuiceFX.Instance != null)
                {
                    UIAnim.Punch(_barRoot, 0.3f, 0.35f);
                    UIJuiceFX.Instance.Sparkles(_barRoot, UITheme.HeroYellow, 10, 80f);
                    AudioManager.Instance?.PlayUi(UiSound.Pop, 0.2f);
                }
            }
        }

        private void OnLivesChanged(int current, int max)
        {
            for (int i = 0; i < _lifeFull.Count; i++)
            {
                bool slot = i < max;
                var slotRt = (RectTransform)_lifeFull[i].transform.parent;
                slotRt.gameObject.SetActive(slot);
                slotRt.anchoredPosition = new Vector2((i - (max - 1) * 0.5f) * 92f, 0f);
                bool alive = i < current;
                bool wasAlive = _shownLives < 0 || i < _shownLives;
                _lifeFull[i].enabled = alive;
                if (!alive && wasAlive && _shownLives >= 0 && slot) SplitLife(slotRt);
            }
            _shownLives = current;
        }

        private void SplitLife(RectTransform slot)
        {
            var fx = UIJuiceFX.Instance;
            if (fx == null) return;
            Vector2 p = fx.ToLocal(slot);
            fx.Tumble(UIStyleHelper.Fruit("strawberry", "left"), p, 88f, new Vector2(-260f, 420f), 300f, 1.1f);
            fx.Tumble(UIStyleHelper.Fruit("strawberry", "right"), p, 88f, new Vector2(260f, 420f), -300f, 1.1f);
            fx.Burst(p, UITheme.WatermelonRed, 10, 600f);
            UIAnim.Shake(_livesRoot, 14f, 0.3f);
        }

        private void OnTimerChanged(float remaining, float total)
        {
            if (_timerSlice == null || total <= 0f) return;
            _timerSlice.fillAmount = Mathf.Clamp01(remaining / total);
            int secs = Mathf.CeilToInt(remaining);
            bool danger = secs <= 10;
            _timerText.text = secs.ToString();
            _timerSlice.color = danger ? new Color(1f, 0.55f, 0.55f) : Color.white;
            _timerText.color = danger ? new Color(1f, 0.85f, 0.85f) : Color.white;
            if (danger && secs != _lastTimerSecond && secs > 0)
            {
                UIAnim.Shake(_timerRoot, 12f, 0.25f);
                UIAnim.Punch(_timerText.rectTransform, 0.25f, 0.25f);
            }
            _lastTimerSecond = secs;
        }

        private void OnPowerUpChanged(PowerUpType type, float remaining)
        {
            if (_powerRoot == null) return;
            bool on = type != PowerUpType.None && remaining > 0f;
            if (on && !_powerRoot.gameObject.activeSelf)
            {
                _powerRoot.gameObject.SetActive(true);
                UIAnim.PopIn(_powerRoot, 0.4f);
            }
            else if (!on)
            {
                _powerRoot.gameObject.SetActive(false);
                return;
            }

            switch (type)
            {
                case PowerUpType.Freeze:
                    _powerIcon.sprite = UIStyleHelper.Fruit("ice_berry");
                    _powerText.text = $"FREEZE!  {remaining:0.0}s";
                    break;
                case PowerUpType.Frenzy:
                    _powerIcon.sprite = UIStyleHelper.Fruit("frenzy_berry");
                    _powerText.text = $"FRENZY!  {remaining:0.0}s";
                    break;
                case PowerUpType.DoublePoints:
                    _powerIcon.sprite = UIStyleHelper.Fruit("golden_star");
                    _powerText.text = $"2X SCORE!  {remaining:0.0}s";
                    break;
            }
        }

        private void OnObjectiveChanged(int current, int target, string label)
        {
            if (_objectiveRoot == null) return;
            _objectiveRoot.gameObject.SetActive(true);
            _objectiveText.text = label;
            _objectiveText.color = current >= target ? new Color(0.14f, 0.55f, 0.07f) : UITheme.InkBrown;
        }

        private void OnCombo(ComboEventArgs args)
        {
            if (_comboRoot == null || !_root.activeSelf) return;
            _comboCount.text = "x" + args.FruitCount;
            UIStyleHelper.GradientText(_comboCount, Color.Lerp(args.TierColor, Color.white, 0.5f), args.TierColor);
            _comboLabel.text = args.Label;
            _comboBurst.GetComponent<Image>().color = new Color(args.TierColor.r, args.TierColor.g, args.TierColor.b, 0.55f);
            _comboUntil = Time.unscaledTime + ComboHoldSeconds;

            if (!_comboVisible)
            {
                _comboVisible = true;
                _comboRoot.gameObject.SetActive(true);
                UIAnim.PopIn(_comboRoot, 0.4f);
            }
            else
            {
                UIAnim.Punch(_comboRoot, 0.28f, 0.3f);
            }

            _edgeColor = args.TierColor;
            _edgeAlpha = 0.9f;
            UIJuiceFX.Instance?.Sparkles(_comboRoot, args.TierColor, 8, 90f);
        }

        private void BreakCombo()
        {
            if (!_comboVisible) return;
            _comboVisible = false;
            _comboUntil = -1f;
            UIAnim.PopOut(_comboRoot, 0.22f, () => { if (_comboRoot != null) _comboRoot.gameObject.SetActive(false); });
        }

        private void OnBomb(Vector2 pos, BombRuleType rule)
        {
            _flashAlpha = rule == BombRuleType.InstantGameOver ? 0.85f : 0.45f;
            _edgeColor = UITheme.WatermelonRed;
            _edgeAlpha = 1f;
            BreakCombo();
        }

        private void OnMiss(string fruitId, Vector2 pos)
        {
            _edgeColor = UITheme.WatermelonRed;
            _edgeAlpha = Mathf.Max(_edgeAlpha, 0.7f);
            BreakCombo();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_edgeAlpha > 0.001f)
            {
                _edgeAlpha = Mathf.Max(0f, _edgeAlpha - dt * 1.3f);
                _edgeGlow.color = new Color(_edgeColor.r, _edgeColor.g, _edgeColor.b, _edgeAlpha);
            }
            else if (_edgeGlow.color.a > 0f) _edgeGlow.color = Color.clear;

            if (_flashAlpha > 0.001f)
            {
                _flashAlpha = Mathf.Max(0f, _flashAlpha - dt * 2.2f);
                _flash.color = new Color(1f, 0.97f, 0.9f, _flashAlpha);
            }
            else if (_flash.color.a > 0f) _flash.color = Color.clear;

            if (_root == null || !_root.activeSelf) return;
            if (_comboVisible)
            {
                if (!UIAnim.ReducedMotion) _comboBurst.Rotate(0f, 0f, -60f * dt);
                if (Time.unscaledTime > _comboUntil && GameManager.Instance.CurrentState == GameState.Playing) BreakCombo();
            }
        }
    }
}
