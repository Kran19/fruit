using System.Collections.Generic;
using FruitSlash.Core;
using FruitSlash.Data;
using FruitSlash.Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Tropical Juice Bar main menu: animated sunset, a big watermelon half peeking from the
    /// bottom, parallax leaves, tappable toy fruits, the sliced wordmark, a swipeable carousel
    /// of fruit mode cards, and a giant PLAY pill with a spinning orange slice.
    /// </summary>
    public class MainMenuView : MonoBehaviour
    {
        private static int _lastModeIndex;

        private GameObject _root;
        private GameObject _decor;
        private RectTransform _logo;
        private RectTransform _watermelon;
        private readonly List<RectTransform> _leaves = new List<RectTransform>(4);
        private readonly List<Vector2> _leafBase = new List<Vector2>(4);
        private readonly List<RectTransform> _cardArt = new List<RectTransform>(5);
        private readonly List<Image> _dots = new List<Image>(5);
        private readonly List<TextMeshProUGUI> _bestLabels = new List<TextMeshProUGUI>(5);

        private TextMeshProUGUI _levelText;
        private TextMeshProUGUI _nameText;
        private RectTransform _xpFill;
        private TextMeshProUGUI _coinText;
        private RectTransform _coinIcon;
        private RectTransform _coinCounter;
        private SnapCarousel _carousel;
        private JuicyButton _play;
        private JuicyButton _prevBtn;
        private JuicyButton _nextBtn;
        private RectTransform _carouselRoot;
        private RectTransform _topBar;
        private float _coinSpinT = -1f;
        private float _nextCoinSpin;
        private List<GameModeConfigSO> _modes;

        public RectTransform CoinIcon => _coinIcon;

        public void Build(UIRoots roots)
        {
            _modes = GameDatabase.Instance.Modes;
            BuildDecor(roots.Background);

            var rt = UIStyleHelper.Stretch(roots.Safe, "MainMenu");
            _root = rt.gameObject;

            BuildTopBar(rt);

            // Sliced wordmark logo
            var logoImg = UIStyleHelper.MakeImage(rt, "Logo", UIStyleHelper.UISprite("logo_wordmark"), Color.white, false, false, true);
            _logo = logoImg.rectTransform;
            _logo.anchorMin = _logo.anchorMax = new Vector2(0.5f, 1f);
            _logo.anchoredPosition = new Vector2(0f, -440f);
            _logo.sizeDelta = new Vector2(700f, 490f);

            BuildCarousel(rt);
            BuildPlayButton(rt);

            _root.SetActive(false);
            _decor.SetActive(false);
        }

        private void BuildDecor(RectTransform bg)
        {
            var d = UIStyleHelper.Stretch(bg, "MenuDecor");
            _decor = d.gameObject;

            var melon = UIStyleHelper.MakeImage(d, "WatermelonHalf", UIStyleHelper.UISprite("menu_watermelon_half"), Color.white, false, false, true);
            _watermelon = melon.rectTransform;
            _watermelon.anchorMin = _watermelon.anchorMax = new Vector2(0.5f, 0f);
            _watermelon.pivot = new Vector2(0.5f, 1f);
            _watermelon.sizeDelta = new Vector2(1320f, 825f);
            _watermelon.anchoredPosition = new Vector2(0f, 470f);

            AddLeaf(d, "leaf_monstera", new Vector2(0f, 1f), new Vector2(40f, -60f), 150f);
            AddLeaf(d, "leaf_broad", new Vector2(1f, 1f), new Vector2(-30f, -110f), -150f);
            AddLeaf(d, "leaf_broad", new Vector2(0f, 0f), new Vector2(10f, 300f), 40f);
            AddLeaf(d, "leaf_monstera", new Vector2(1f, 0f), new Vector2(-10f, 340f), -35f);

            // Toy fruits around the logo — tap to slice!
            var toys = UIStyleHelper.Rect(d, "Toys");
            toys.anchorMin = toys.anchorMax = new Vector2(0.5f, 1f);
            toys.sizeDelta = Vector2.zero;
            MenuToyFruit.Create(toys, "strawberry", new Vector2(-445f, -300f), 150f, 18f);
            MenuToyFruit.Create(toys, "lemon", new Vector2(450f, -330f), 150f, -22f);
            MenuToyFruit.Create(toys, "kiwi", new Vector2(-455f, -640f), 140f, 26f);
            MenuToyFruit.Create(toys, "apple", new Vector2(455f, -690f), 145f, -16f);
        }

        private void AddLeaf(RectTransform parent, string sprite, Vector2 anchor, Vector2 pos, float rot)
        {
            var leaf = UIStyleHelper.MakeImage(parent, "Leaf", UIStyleHelper.UISprite(sprite), Color.white, false, false, true);
            var lrt = leaf.rectTransform;
            lrt.anchorMin = lrt.anchorMax = anchor;
            lrt.anchoredPosition = pos;
            lrt.sizeDelta = new Vector2(560f, 560f);
            lrt.localRotation = Quaternion.Euler(0f, 0f, rot);
            _leaves.Add(lrt);
            _leafBase.Add(pos);
        }

        private void BuildTopBar(RectTransform rt)
        {
            _topBar = UIStyleHelper.Rect(rt, "TopBar");
            _topBar.anchorMin = new Vector2(0f, 1f);
            _topBar.anchorMax = new Vector2(1f, 1f);
            _topBar.pivot = new Vector2(0.5f, 1f);
            _topBar.sizeDelta = new Vector2(0f, 130f);
            _topBar.anchoredPosition = new Vector2(0f, -24f);

            // Profile card
            var prof = UIStyleHelper.Card(_topBar, "Profile", new Vector2(430f, 112f), UITheme.Cream, 5f, false);
            prof.anchorMin = prof.anchorMax = new Vector2(0f, 0.5f);
            prof.pivot = new Vector2(0f, 0.5f);
            prof.anchoredPosition = new Vector2(30f, 0f);

            var avatarRing = UIStyleHelper.MakeImage(prof, "AvatarRing", UIStyleHelper.Circle, UITheme.InkBrown);
            avatarRing.rectTransform.anchorMin = avatarRing.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            avatarRing.rectTransform.anchoredPosition = new Vector2(58f, 0f);
            avatarRing.rectTransform.sizeDelta = new Vector2(100f, 100f);
            var avatar = UIStyleHelper.MakeImage(avatarRing.rectTransform, "Avatar", UIStyleHelper.Circle, UITheme.HeroYellow);
            UIStyleHelper.Fill(avatar.rectTransform, 6f);
            UIStyleHelper.AddGradient(avatar, UITheme.HeroYellow, UITheme.HeroOrange);
            var face = UIStyleHelper.MakeImage(avatar.rectTransform, "Face", UIStyleHelper.Fruit("strawberry"), Color.white, false, false, true);
            UIStyleHelper.Fill(face.rectTransform, 6f);

            _levelText = UIStyleHelper.MakeText(prof, "Level", "LVL 1", 34, TextStyle.StickerSmall, Color.white, TextAlignmentOptions.Left);
            UIStyleHelper.GradientText(_levelText, UITheme.HeroYellow, UITheme.HeroOrange);
            var lrt = _levelText.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0.5f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.offsetMin = new Vector2(120f, 0f);
            lrt.offsetMax = new Vector2(-12f, -6f);

            _nameText = UIStyleHelper.MakeText(prof, "Name", "NEON BLADE", 24, TextStyle.Body, UITheme.InkBrown, TextAlignmentOptions.Right, true);
            var nrt = _nameText.rectTransform;
            nrt.anchorMin = new Vector2(0f, 0.5f);
            nrt.anchorMax = new Vector2(1f, 1f);
            nrt.offsetMin = new Vector2(200f, 0f);
            nrt.offsetMax = new Vector2(-18f, -8f);

            _xpFill = UIStyleHelper.JuiceBar(prof, "XP", new Vector2(280f, 30f), UITheme.Lime.Top, UITheme.Lime.Bottom, out RectTransform xpRoot);
            xpRoot.anchorMin = xpRoot.anchorMax = new Vector2(0f, 0.5f);
            xpRoot.pivot = new Vector2(0f, 0.5f);
            xpRoot.anchoredPosition = new Vector2(120f, -24f);

            // Coins
            _coinText = UIStyleHelper.Counter(_topBar, "Coins", UIStyleHelper.UISprite("ic_coin"), "0", new Vector2(250f, 90f), out _coinCounter, out _coinIcon);
            _coinCounter.anchorMin = _coinCounter.anchorMax = new Vector2(1f, 0.5f);
            _coinCounter.pivot = new Vector2(1f, 0.5f);
            _coinCounter.anchoredPosition = new Vector2(-150f, 0f);

            var settings = UIStyleHelper.IconButton(_topBar, "Settings", UIStyleHelper.UISprite("ic_settings"), UITheme.CreamBtn, 100f,
                () => GameManager.Instance.SetState(GameState.Settings));
            var srt = (RectTransform)settings.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(1f, 0.5f);
            srt.anchoredPosition = new Vector2(-82f, 4f);
            settings.IconImage.color = UITheme.InkBrown;
        }

        private void BuildCarousel(RectTransform rt)
        {
            _carouselRoot = UIStyleHelper.Rect(rt, "ModeCarousel");
            _carouselRoot.anchorMin = new Vector2(0f, 0f);
            _carouselRoot.anchorMax = new Vector2(1f, 0f);
            _carouselRoot.pivot = new Vector2(0.5f, 0f);
            _carouselRoot.sizeDelta = new Vector2(0f, 660f);
            _carouselRoot.anchoredPosition = new Vector2(0f, 460f);

            var viewportImg = UIStyleHelper.MakeImage(_carouselRoot, "Viewport", null, new Color(1f, 1f, 1f, 0f), true);
            var viewport = viewportImg.rectTransform;
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(0f, 50f);
            viewport.offsetMax = Vector2.zero;
            viewport.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(60, 0);

            var content = UIStyleHelper.Rect(viewport, "Content");
            var scroll = _carouselRoot.gameObject.AddComponent<ScrollRect>();
            _carousel = _carouselRoot.gameObject.AddComponent<SnapCarousel>();
            _carousel.ItemWidth = 600f;
            _carousel.Spacing = 34f;
            _carousel.Initialize(viewport, content);

            for (int i = 0; i < _modes.Count; i++)
            {
                _carousel.AddItem(BuildModeCard(_modes[i], i));
            }

            // Page dots (clickable for instant jump to any of the 5 modes)
            var dots = UIStyleHelper.Rect(_carouselRoot, "Dots");
            dots.anchorMin = dots.anchorMax = new Vector2(0.5f, 0f);
            dots.anchoredPosition = new Vector2(0f, 22f);
            dots.sizeDelta = new Vector2(440f, 48f);
            for (int i = 0; i < _modes.Count; i++)
            {
                var dot = UIStyleHelper.MakeImage(dots, "Dot", UIStyleHelper.Circle, Color.white, true);
                dot.rectTransform.anchoredPosition = new Vector2((i - (_modes.Count - 1) * 0.5f) * 52f, 0f);
                dot.rectTransform.sizeDelta = new Vector2(24f, 24f);
                var dotBtn = dot.gameObject.AddComponent<Button>();
                dotBtn.transition = Selectable.Transition.None;
                dotBtn.targetGraphic = dot;
                int capturedDot = i;
                dotBtn.onClick.AddListener(() =>
                {
                    FruitSlash.Audio.AudioManager.Instance?.PlayUi(UiSound.Pop);
                    _carousel.SnapTo(capturedDot);
                });
                _dots.Add(dot);
            }

            // Left / Right mode arrows for effortless one-tap mode switching on mobile & desktop
            _prevBtn = UIStyleHelper.IconButton(_carouselRoot, "PrevMode", UIStyleHelper.UISprite("ic_back"), UITheme.CreamBtn, 86f,
                () => _carousel.Step(-1), UiSound.Pop);
            var prt = (RectTransform)_prevBtn.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = new Vector2(-362f, 24f);
            _prevBtn.IconImage.color = UITheme.InkBrown;

            _nextBtn = UIStyleHelper.IconButton(_carouselRoot, "NextMode", UIStyleHelper.UISprite("ic_back"), UITheme.CreamBtn, 86f,
                () => _carousel.Step(1), UiSound.Pop);
            var nrt = (RectTransform)_nextBtn.transform;
            nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0.5f);
            nrt.anchoredPosition = new Vector2(362f, 24f);
            _nextBtn.IconImage.color = UITheme.InkBrown;
            _nextBtn.IconImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);

            _carousel.OnIndexChanged += OnModeIndexChanged;
            _carousel.SnapTo(_lastModeIndex, true);

            var levelMap = UIStyleHelper.MakeButton(rt, "LevelMap", "LEVEL MAP", UITheme.AquaBtn, new Vector2(230f, 70f),
                () => GameManager.Instance.SetState(GameState.ChallengeSelect), new ButtonOptions { FontSize = 26, Sound = UiSound.Pop });
            var mrt = (RectTransform)levelMap.transform;
            mrt.anchorMin = mrt.anchorMax = new Vector2(0f, 0f);
            mrt.anchoredPosition = new Vector2(150f, 1150f);

            var allModes = UIStyleHelper.MakeButton(rt, "AllModes", "ALL MODES", UITheme.CreamBtn, new Vector2(230f, 70f),
                () => GameManager.Instance.SetState(GameState.ModeSelect), new ButtonOptions { FontSize = 28, Sound = UiSound.Pop });
            var art = (RectTransform)allModes.transform;
            art.anchorMin = art.anchorMax = new Vector2(1f, 0f);
            art.anchoredPosition = new Vector2(-150f, 1150f);
        }

        private RectTransform BuildModeCard(GameModeConfigSO mode, int index)
        {
            var holder = UIStyleHelper.Rect(transform, "Card_" + mode.ModeType);
            holder.sizeDelta = new Vector2(600f, 560f);

            var card = UIStyleHelper.Card(holder, "Card", new Vector2(600f, 500f));
            card.anchoredPosition = new Vector2(0f, -30f);

            var blob = UIStyleHelper.MakeImage(card, "Blob", UIStyleHelper.Circle, new Color(mode.AccentColor.r, mode.AccentColor.g, mode.AccentColor.b, 0.22f));
            blob.rectTransform.anchoredPosition = new Vector2(0f, 120f);
            blob.rectTransform.sizeDelta = new Vector2(360f, 360f);

            var art = UIStyleHelper.MakeImage(holder, "Art", UIStyleHelper.Res(mode.CardArtPath), Color.white, false, false, true);
            art.rectTransform.anchoredPosition = new Vector2(0f, 120f);
            art.rectTransform.sizeDelta = new Vector2(330f, 330f);
            _cardArt.Add(art.rectTransform);

            var title = UIStyleHelper.MakeText(card, "Title", mode.DisplayName, 70, TextStyle.Hero, Color.white, TextAlignmentOptions.Center, true);
            UIStyleHelper.GradientText(title, Color.Lerp(mode.AccentColor, Color.white, 0.45f), mode.AccentColor);
            title.rectTransform.anchoredPosition = new Vector2(0f, -95f);
            title.rectTransform.sizeDelta = new Vector2(540f, 90f);

            var sub = UIStyleHelper.MakeText(card, "Sub", mode.Subtitle, 30, TextStyle.Body, UITheme.InkBrown, TextAlignmentOptions.Center, true);
            sub.rectTransform.anchoredPosition = new Vector2(0f, -160f);
            sub.rectTransform.sizeDelta = new Vector2(520f, 50f);

            var best = UIStyleHelper.MakeText(card, "Best", "", 28, TextStyle.Display, UITheme.MutedBrown, TextAlignmentOptions.Center, true);
            best.rectTransform.anchoredPosition = new Vector2(0f, -210f);
            best.rectTransform.sizeDelta = new Vector2(520f, 40f);
            _bestLabels.Add(best);

            var btn = holder.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            var hit = holder.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            btn.targetGraphic = hit;
            int captured = index;
            btn.onClick.AddListener(() =>
            {
                if (_carousel.IsDraggingOrJustDragged) return;
                if (_carousel.CurrentIndex == captured) LaunchSelected();
                else
                {
                    FruitSlash.Audio.AudioManager.Instance?.PlayUi(UiSound.Pop);
                    _carousel.SnapTo(captured);
                }
            });
            return holder;
        }

        private void BuildPlayButton(RectTransform rt)
        {
            _play = UIStyleHelper.MakeButton(rt, "PlayButton", "PLAY", UITheme.Lime, new Vector2(860f, 176f), LaunchSelected,
                new ButtonOptions
                {
                    Icon = UIStyleHelper.UISprite("ic_orange_slice"),
                    SpinIcon = true,
                    Breathing = true,
                    Burst = true,
                    Sound = UiSound.Play,
                    FontSize = 84,
                    SubLabel = "LEVEL 1",
                    IconScale = 0.8f
                });
            var prt = (RectTransform)_play.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0f, 330f);
        }

        private void OnModeIndexChanged(int index)
        {
            _lastModeIndex = index;
            if (_play != null && _play.SubLabel != null && index < _modes.Count)
            {
                var mode = _modes[index];
                if (mode.ModeType == GameModeType.Challenge && GameManager.Instance != null)
                    _play.SubLabel.text = $"LEVEL {GameManager.Instance.GetCurrentUnlockedChallengeLevel()}";
                else
                    _play.SubLabel.text = mode.DisplayName;
            }
            for (int i = 0; i < _dots.Count; i++)
            {
                bool on = i == index;
                _dots[i].color = on ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                _dots[i].rectTransform.sizeDelta = on ? new Vector2(30f, 30f) : new Vector2(18f, 18f);
            }
            if (_prevBtn != null) _prevBtn.SetInteractable(index > 0);
            if (_nextBtn != null) _nextBtn.SetInteractable(index < _modes.Count - 1);
        }

        private void LaunchSelected()
        {
            int i = Mathf.Clamp(_carousel.CurrentIndex, 0, _modes.Count - 1);
            var mode = _modes[i].ModeType;
            if (mode == GameModeType.Challenge) GameManager.Instance.StartCurrentChallengeLevel();
            else GameManager.Instance.StartGame(mode);
        }

        public void Show()
        {
            _root.SetActive(true);
            _decor.SetActive(true);
            RefreshData();
            OnModeIndexChanged(_carousel.CurrentIndex);

            UIAnim.PopIn(_logo, 0.55f, 0.05f);
            UIAnim.MoveFrom(_topBar, new Vector2(0f, 220f), 0.45f, 0.05f);
            UIAnim.MoveFrom(_carouselRoot, new Vector2(1200f, 0f), 0.55f, 0.12f);
            UIAnim.PopIn((RectTransform)_play.transform, 0.5f, 0.25f);
            UIAnim.MoveFrom(_watermelon, new Vector2(0f, -500f), 0.6f, 0.1f);
        }

        public void Hide()
        {
            _root.SetActive(false);
            _decor.SetActive(false);
        }

        public void RefreshData()
        {
            var data = SaveManager.Instance.Data;
            int level = data.GetPlayerLevel();
            _levelText.text = $"LVL {level}";
            _nameText.text = data.PlayerName;

            int xpIntoLevel = data.PlayerXp;
            for (int l = 1; l < level; l++) xpIntoLevel -= SaveData.GetXpForNextLevel(l);
            UIStyleHelper.SetBar(_xpFill, xpIntoLevel / (float)SaveData.GetXpForNextLevel(level));
            _coinText.text = data.Coins.ToString("N0");

            for (int i = 0; i < _modes.Count && i < _bestLabels.Count; i++)
            {
                var m = _modes[i].ModeType;
                if (m == GameModeType.Challenge)
                {
                    int curLvl = GameManager.Instance != null ? GameManager.Instance.GetCurrentUnlockedChallengeLevel() : 1;
                    _bestLabels[i].text = $"LEVEL {curLvl}  •  {data.GetStatValue(RewardStatType.ChallengesCompleted)}/{GameDatabase.Instance.ChallengeLevels.Count} CLEARED";
                }
                else
                    _bestLabels[i].text = $"BEST  {data.GetBestScore(m):N0}";
            }
        }

        private void Update()
        {
            if (_root == null || !_root.activeSelf) return;
            if (UIAnim.ReducedMotion) return;

            float t = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;

            if (_logo.localScale.x > 0.99f && _logo.localScale.x < 1.1f)
            {
                float s = 1f + Mathf.Sin(t * 2.2f) * 0.025f;
                _logo.localScale = new Vector3(s, s, 1f);
            }
            _logo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * 2.2f);

            float parallax = _carousel != null ? (_carousel.NormalizedPosition - 0.5f) : 0f;
            for (int i = 0; i < _leaves.Count; i++)
            {
                float depth = i < 2 ? 50f : 80f;
                _leaves[i].anchoredPosition = _leafBase[i] + new Vector2(-parallax * depth, Mathf.Sin(t * 0.9f + i) * 8f);
                float baseRot = i == 0 ? 150f : i == 1 ? -150f : i == 2 ? 40f : -35f;
                _leaves[i].localRotation = Quaternion.Euler(0f, 0f, baseRot + Mathf.Sin(t * 1.1f + i * 1.7f) * 4f);
            }

            for (int i = 0; i < _cardArt.Count; i++)
            {
                _cardArt[i].anchoredPosition = new Vector2(0f, 120f + Mathf.Sin(t * 2f + i) * 10f);
                _cardArt[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.4f + i) * 5f);
            }

            // Coin shine: a quick 3D-looking spin every ~4 seconds.
            if (_coinSpinT < 0f && t >= _nextCoinSpin)
            {
                _coinSpinT = 0f;
                _nextCoinSpin = t + 4f;
            }
            if (_coinSpinT >= 0f)
            {
                _coinSpinT += dt / 0.6f;
                float sx = Mathf.Abs(Mathf.Cos(_coinSpinT * Mathf.PI * 2f));
                _coinIcon.localScale = new Vector3(Mathf.Max(0.08f, sx), 1f, 1f);
                if (_coinSpinT >= 1f)
                {
                    _coinSpinT = -1f;
                    _coinIcon.localScale = Vector3.one;
                }
            }
        }
    }
}
