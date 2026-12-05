using System.Collections.Generic;
using FruitSlash.Core;
using FruitSlash.Data;
using FruitSlash.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Juicy Neon Arcade Main Menu featuring animated logo bounce, floating/rotating decorative fruits,
    /// player profile & level, animated coin balance shine, breathing PLAY NOW hero CTA,
    /// Classic/Arcade/Zen/Challenge/Extreme mode selectors, Blade Shop, Themes, Rewards, and Settings.
    /// </summary>
    public class MainMenuView : MonoBehaviour
    {
        private class FloatingFruitDecor
        {
            public RectTransform Rect;
            public Vector2 BasePos;
            public float BobAmp;
            public float BobSpeed;
            public float Phase;
            public float SpinSpeed;
        }

        private GameObject _root;
        private RectTransform _logoRect;
        private Text _profileText;
        private Text _coinText;
        private RectTransform _coinShine;
        private GameObject _rewardDot;
        private readonly List<FloatingFruitDecor> _decors = new List<FloatingFruitDecor>(6);

        public void Build(Transform parent)
        {
            var rt = UIStyleHelper.CreateFullStretch(parent, "MainMenuScreen");
            _root = rt.gameObject;

            // === FLOATING & ROTATING FRUIT DECORATIONS (behind buttons) ===
            SpawnDecorFruit(rt, "watermelon", new Vector2(-395f, 470f), 175f, 22f, 1.8f, 0.2f, 28f);
            SpawnDecorFruit(rt, "orange", new Vector2(410f, 410f), 155f, 26f, 2.1f, 1.4f, -34f);
            SpawnDecorFruit(rt, "kiwi", new Vector2(-415f, -50f), 145f, 20f, 1.9f, 2.5f, 32f);
            SpawnDecorFruit(rt, "strawberry", new Vector2(420f, -120f), 140f, 24f, 2.3f, 3.8f, -26f);
            SpawnDecorFruit(rt, "pineapple", new Vector2(-380f, -640f), 165f, 18f, 1.7f, 4.9f, 20f);
            SpawnDecorFruit(rt, "dragonfruit", new Vector2(390f, -620f), 155f, 22f, 2.0f, 0.9f, -24f);

            // === TOP BAR: Profile & Level | Coin Balance | Settings ===
            var topBar = UIStyleHelper.CreateFullStretch(rt, "TopBar");
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.sizeDelta = new Vector2(0f, 140f);
            topBar.anchoredPosition = new Vector2(0f, -18f);

            // Profile pill (left)
            var profPill = UIStyleHelper.CreatePanel(topBar, "ProfilePill", UITheme.CardSurface, UIStyleHelper.PillSprite);
            profPill.anchorMin = new Vector2(0f, 0.5f);
            profPill.anchorMax = new Vector2(0f, 0.5f);
            profPill.pivot = new Vector2(0f, 0.5f);
            profPill.anchoredPosition = new Vector2(34f, 0f);
            profPill.sizeDelta = new Vector2(355f, 84f);

            var trophy = UIStyleHelper.CreateImage(profPill, "Icon", UIStyleHelper.LoadIcon("trophy"), Color.white);
            var trt = trophy.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0.5f);
            trt.anchorMax = new Vector2(0f, 0.5f);
            trt.anchoredPosition = new Vector2(46f, 0f);
            trt.sizeDelta = new Vector2(54f, 54f);

            _profileText = UIStyleHelper.CreateLabel(profPill, "ProfileTxt", "LVL 1 • NEON BLADE", 24, UITheme.TextPrimary, TextAnchor.MiddleLeft, FontStyle.Bold, false, false);
            var ptrt = _profileText.GetComponent<RectTransform>();
            ptrt.anchorMin = Vector2.zero;
            ptrt.anchorMax = Vector2.one;
            ptrt.offsetMin = new Vector2(86f, 0f);
            ptrt.offsetMax = new Vector2(-18f, 0f);

            // Coin balance pill (right-center)
            var coinPill = UIStyleHelper.CreatePanel(topBar, "CoinPill", UITheme.CardSurface, UIStyleHelper.PillSprite);
            coinPill.anchorMin = new Vector2(1f, 0.5f);
            coinPill.anchorMax = new Vector2(1f, 0.5f);
            coinPill.pivot = new Vector2(1f, 0.5f);
            coinPill.anchoredPosition = new Vector2(-142f, 0f);
            coinPill.sizeDelta = new Vector2(240f, 84f);

            var coinIcon = UIStyleHelper.CreateImage(coinPill, "CoinIcon", UIStyleHelper.LoadIcon("coin"), Color.white);
            var cirt = coinIcon.GetComponent<RectTransform>();
            cirt.anchorMin = new Vector2(0f, 0.5f);
            cirt.anchorMax = new Vector2(0f, 0.5f);
            cirt.anchoredPosition = new Vector2(44f, 0f);
            cirt.sizeDelta = new Vector2(56f, 56f);
            _coinShine = cirt;

            _coinText = UIStyleHelper.CreateLabel(coinPill, "CoinVal", "100", 34, UITheme.ElectricYellow, TextAnchor.MiddleLeft, FontStyle.Bold, true, false);
            var ctrt = _coinText.GetComponent<RectTransform>();
            ctrt.anchorMin = Vector2.zero;
            ctrt.anchorMax = Vector2.one;
            ctrt.offsetMin = new Vector2(84f, 0f);
            ctrt.offsetMax = new Vector2(-16f, 0f);

            // Settings circle button (top right)
            var settingsBtn = UIStyleHelper.CreateCircleIconButton(topBar, "SettingsBtn", UIStyleHelper.LoadIcon("settings"), UITheme.CardSurfaceLight, 88f,
                () => GameManager.Instance.SetState(GameState.Settings));
            var sbrt = settingsBtn.GetComponent<RectTransform>();
            sbrt.anchorMin = new Vector2(1f, 0.5f);
            sbrt.anchorMax = new Vector2(1f, 0.5f);
            sbrt.anchoredPosition = new Vector2(-74f, 0f);

            // === ANIMATED HERO LOGO ===
            var logoImg = UIStyleHelper.CreateImage(rt, "AnimatedLogo", Resources.Load<Sprite>("FruitSlash/Art/UI/ui_logo_badge"), Color.white);
            _logoRect = logoImg.GetComponent<RectTransform>();
            _logoRect.anchorMin = new Vector2(0.5f, 0.78f);
            _logoRect.anchorMax = new Vector2(0.5f, 0.78f);
            _logoRect.sizeDelta = new Vector2(780f, 300f);
            _logoRect.anchoredPosition = Vector2.zero;

            var logoTitle = UIStyleHelper.CreateLabel(_logoRect, "Title", "FRUIT SLASH", 86, UITheme.ElectricYellow, TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
            var ltrt = logoTitle.GetComponent<RectTransform>();
            ltrt.anchoredPosition = new Vector2(0f, 16f);
            ltrt.sizeDelta = new Vector2(740f, 120f);

            var logoTag = UIStyleHelper.CreateLabel(_logoRect, "Tag", "NEON ARCADE EDITION", 28, UITheme.CyberCyan, TextAnchor.MiddleCenter, FontStyle.Bold, true, false);
            var ltagRt = logoTag.GetComponent<RectTransform>();
            ltagRt.anchoredPosition = new Vector2(0f, -66f);
            ltagRt.sizeDelta = new Vector2(600f, 50f);

            // === HERO BREATHING PLAY NOW BUTTON ===
            var playBtn = UIStyleHelper.CreateGlossyButton(
                rt, "PlayNowBtn", "PLAY NOW", UITheme.FreshLime, UITheme.DeepNavy, 56,
                new Vector2(640f, 142f),
                () => GameManager.Instance.SetState(GameState.ModeSelect),
                breathing: true,
                icon: UIStyleHelper.LoadIcon("play"));
            var playRt = playBtn.GetComponent<RectTransform>();
            playRt.anchorMin = new Vector2(0.5f, 0.56f);
            playRt.anchorMax = new Vector2(0.5f, 0.56f);
            playRt.anchoredPosition = Vector2.zero;

            // === QUICK MODE CARDS GRID (Classic, Arcade, Zen, Challenge + Extreme Survival) ===
            var modesGrid = new GameObject("ModesGrid", typeof(RectTransform));
            modesGrid.transform.SetParent(rt, false);
            var mgrt = modesGrid.GetComponent<RectTransform>();
            mgrt.anchorMin = new Vector2(0.5f, 0.34f);
            mgrt.anchorMax = new Vector2(0.5f, 0.34f);
            mgrt.sizeDelta = new Vector2(880f, 370f);

            CreateQuickModeButton(mgrt, "CLASSIC", UITheme.WatermelonRed, new Vector2(-218f, 108f), new Vector2(416f, 112f),
                () => GameManager.Instance.StartGame(GameModeType.Classic));
            CreateQuickModeButton(mgrt, "ARCADE", UITheme.JuicyOrange, new Vector2(218f, 108f), new Vector2(416f, 112f),
                () => GameManager.Instance.StartGame(GameModeType.Arcade));
            CreateQuickModeButton(mgrt, "ZEN", UITheme.FreshLime, new Vector2(-218f, -18f), new Vector2(416f, 112f),
                () => GameManager.Instance.StartGame(GameModeType.Zen));
            CreateQuickModeButton(mgrt, "CHALLENGE", UITheme.CyberCyan, new Vector2(218f, -18f), new Vector2(416f, 112f),
                () => GameManager.Instance.SetState(GameState.ChallengeSelect));
            CreateQuickModeButton(mgrt, "EXTREME SURVIVAL  •  2X COINS", UITheme.ElectricYellow, new Vector2(0f, -142f), new Vector2(852f, 108f),
                () => GameManager.Instance.StartGame(GameModeType.ExtremeSurvival), darkText: true);

            // === BOTTOM NAV BAR: BLADES | THEMES | REWARDS ===
            var botBar = new GameObject("BottomNav", typeof(RectTransform));
            botBar.transform.SetParent(rt, false);
            var bbrt = botBar.GetComponent<RectTransform>();
            bbrt.anchorMin = new Vector2(0.5f, 0.09f);
            bbrt.anchorMax = new Vector2(0.5f, 0.09f);
            bbrt.sizeDelta = new Vector2(900f, 130f);

            var bladesBtn = UIStyleHelper.CreateGlossyButton(bbrt, "BladesBtn", "BLADES", UITheme.NeonViolet, Color.white, 30,
                new Vector2(276f, 110f), () => GameManager.Instance.SetState(GameState.BladeShop), icon: UIStyleHelper.LoadIcon("blade"));
            bladesBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-300f, 0f);

            var themesBtn = UIStyleHelper.CreateGlossyButton(bbrt, "ThemesBtn", "THEMES", UITheme.CardSurfaceLight, Color.white, 30,
                new Vector2(276f, 110f), () => GameManager.Instance.SetState(GameState.BackgroundShop), icon: UIStyleHelper.LoadIcon("palette"));
            themesBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 0f);

            var rewardsBtn = UIStyleHelper.CreateGlossyButton(bbrt, "RewardsBtn", "REWARDS", UITheme.JuicyOrange, Color.white, 30,
                new Vector2(276f, 110f), () => GameManager.Instance.SetState(GameState.Rewards), icon: UIStyleHelper.LoadIcon("gift"));
            rewardsBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(300f, 0f);

            // Claimable reward notification dot
            var dot = UIStyleHelper.CreateImage(rewardsBtn.transform, "RewardDot", UIStyleHelper.CircleSprite, UITheme.ElectricYellow);
            var drt = dot.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(1f, 1f);
            drt.anchorMax = new Vector2(1f, 1f);
            drt.anchoredPosition = new Vector2(-18f, -18f);
            drt.sizeDelta = new Vector2(32f, 32f);
            _rewardDot = dot.gameObject;

            _root.SetActive(false);
        }

        private void CreateQuickModeButton(Transform parent, string label, Color color, Vector2 pos, Vector2 size, System.Action onClick, bool darkText = false)
        {
            var btn = UIStyleHelper.CreateGlossyButton(parent, label + "Btn", label, color, darkText ? UITheme.DeepNavy : Color.white, 34, size, onClick);
            btn.GetComponent<RectTransform>().anchoredPosition = pos;
        }

        private void SpawnDecorFruit(Transform parent, string fruitId, Vector2 pos, float size, float amp, float speed, float phase, float spin)
        {
            var sp = Resources.Load<Sprite>($"FruitSlash/Art/Fruits/{fruitId}_whole");
            if (sp == null) return;
            var img = UIStyleHelper.CreateImage(parent, "Decor_" + fruitId, sp, new Color(1f, 1f, 1f, 0.88f));
            var rt = img.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            _decors.Add(new FloatingFruitDecor
            {
                Rect = rt,
                BasePos = pos,
                BobAmp = amp,
                BobSpeed = speed,
                Phase = phase,
                SpinSpeed = spin
            });
        }

        public void Show()
        {
            _root.SetActive(true);
            RefreshData();
        }

        public void Hide()
        {
            _root.SetActive(false);
        }

        public void RefreshData()
        {
            var save = SaveManager.Instance;
            if (_profileText != null)
            {
                _profileText.text = $"LVL {save.Data.GetPlayerLevel()} • {save.Data.PlayerName}";
            }
            if (_coinText != null)
            {
                _coinText.text = save.Data.Coins.ToString("N0");
            }
            if (_rewardDot != null)
            {
                bool hasClaimable = false;
                var rewards = GameDatabase.Instance.Rewards;
                for (int i = 0; i < rewards.Count; i++)
                {
                    var r = rewards[i];
                    if (!save.IsRewardClaimed(r.Id) && save.Data.GetStatValue(r.StatType) >= r.TargetValue)
                    {
                        hasClaimable = true;
                        break;
                    }
                }
                _rewardDot.SetActive(hasClaimable);
            }
        }

        private void Update()
        {
            if (!_root.activeSelf) return;
            bool reduced = SaveManager.Instance.Data.Settings.ReducedMotion;
            float t = Time.unscaledTime;

            // Animated logo bounce & subtle tilt
            if (_logoRect != null && !reduced)
            {
                float scale = 1f + Mathf.Sin(t * 2.6f) * 0.032f;
                _logoRect.localScale = Vector3.one * scale;
                _logoRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.4f) * 2.0f);
            }

            // Coin shine pulse
            if (_coinShine != null && !reduced)
            {
                float pulse = 1f + Mathf.Max(0f, Mathf.Sin(t * 3.5f)) * 0.14f;
                _coinShine.localScale = Vector3.one * pulse;
            }

            // Floating and rotating fruit decorations
            if (!reduced)
            {
                for (int i = 0; i < _decors.Count; i++)
                {
                    var d = _decors[i];
                    float yOff = Mathf.Sin(t * d.BobSpeed + d.Phase) * d.BobAmp;
                    d.Rect.anchoredPosition = d.BasePos + new Vector2(0f, yOff);
                    d.Rect.Rotate(0f, 0f, d.SpinSpeed * Time.unscaledDeltaTime);
                }
            }
        }
    }
}
