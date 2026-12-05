using System.Collections.Generic;
using FruitSlash.Audio;
using FruitSlash.Core;
using FruitSlash.Data;
using FruitSlash.Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Challenge progression as a winding map of fruit islands rising from the bottom.
    /// Dotted paths link the islands; each shows its fruit, number and stars. Locked islands
    /// are greyed with a padlock; the current island bounces with a flag. Tapping an island
    /// opens a level card with goals and a PLAY button.
    /// </summary>
    public class ChallengeMapView : MonoBehaviour
    {
        private class Node
        {
            public ChallengeLevelSO Level;
            public RectTransform Root;
            public Image Island;
            public Image Fruit;
            public Image Lock;
            public Image[] Stars;
            public TextMeshProUGUI Number;
            public Vector2 Pos;
        }

        private const float StepY = 330f;
        private const float BaseY = 260f;

        private GameObject _root;
        private ScrollRect _scroll;
        private RectTransform _content;
        private readonly List<Node> _nodes = new List<Node>();
        private readonly List<Image> _pathDots = new List<Image>();
        private readonly List<int> _pathDotSegment = new List<int>();
        private RectTransform _flag;
        private TextMeshProUGUI _starsText;
        private Node _current;

        private GameObject _popup;
        private RectTransform _popupCard;
        private TextMeshProUGUI _popupTitle;
        private TextMeshProUGUI _popupName;
        private TextMeshProUGUI _popupGoals;
        private TextMeshProUGUI _popupReward;
        private Image _popupFruit;
        private readonly Image[] _popupStars = new Image[3];
        private int _popupLevel = 1;

        public void Build(UIRoots roots)
        {
            var rt = UIStyleHelper.Stretch(roots.Safe, "ChallengeMap");
            _root = rt.gameObject;

            var viewImg = UIStyleHelper.MakeImage(rt, "Viewport", null, new Color(1f, 1f, 1f, 0f), true);
            var viewport = viewImg.rectTransform;
            UIStyleHelper.Fill(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            var levels = GameDatabase.Instance.ChallengeLevels;
            float height = BaseY + StepY * levels.Count + 360f;
            _content = UIStyleHelper.Rect(viewport, "Content");
            _content.anchorMin = new Vector2(0f, 0f);
            _content.anchorMax = new Vector2(1f, 0f);
            _content.pivot = new Vector2(0.5f, 0f);
            _content.sizeDelta = new Vector2(0f, height);

            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.content = _content;
            _scroll.viewport = viewport;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 40f;

            // Sea decorations
            for (int i = 0; i < 26; i++)
            {
                var wave = UIStyleHelper.MakeImage(_content, "Wave", UIStyleHelper.UISprite("fx_slash_streak"), new Color(1f, 1f, 1f, 0.18f));
                wave.rectTransform.anchorMin = wave.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                wave.rectTransform.anchoredPosition = new Vector2(((i * 379) % 900) - 450f, 120f + i * (height / 26f));
                wave.rectTransform.sizeDelta = new Vector2(160f, 22f);
            }

            for (int i = 0; i < levels.Count; i++)
            {
                Vector2 pos = new Vector2(Mathf.Sin(i * 1.05f + 0.4f) * 270f, BaseY + i * StepY);
                if (i > 0) BuildPath(_nodes[i - 1].Pos, pos, i - 1);
                _nodes.Add(BuildNode(levels[i], pos));
            }

            var flag = UIStyleHelper.MakeImage(_content, "Flag", UIStyleHelper.UISprite("ic_map"), Color.white, false, false, true);
            _flag = flag.rectTransform;
            _flag.anchorMin = _flag.anchorMax = new Vector2(0.5f, 0f);
            _flag.sizeDelta = new Vector2(110f, 110f);

            // Header (fixed above the scroll)
            var back = UIStyleHelper.IconButton(rt, "Back", UIStyleHelper.UISprite("ic_back"), UITheme.CreamBtn, 96f,
                () => GameManager.Instance.SetState(GameState.MainMenu), UiSound.Back);
            var brt = (RectTransform)back.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0f, 1f);
            brt.anchoredPosition = new Vector2(84f, -84f);
            back.IconImage.color = UITheme.InkBrown;

            var ribbon = UIStyleHelper.Ribbon(rt, "Header", "LEVELS", UITheme.Aqua, 560f);
            ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, 1f);
            ribbon.anchoredPosition = new Vector2(10f, -90f);

            _starsText = UIStyleHelper.Counter(rt, "Stars", UIStyleHelper.UISprite("ic_star"), "0", new Vector2(220f, 88f), out RectTransform starsRoot, out _);
            starsRoot.anchorMin = starsRoot.anchorMax = new Vector2(1f, 1f);
            starsRoot.anchoredPosition = new Vector2(-140f, -86f);

            BuildPopup(roots);
            _root.SetActive(false);
        }

        private void BuildPath(Vector2 a, Vector2 b, int segment)
        {
            Vector2 ctrl = (a + b) * 0.5f + new Vector2((b.x - a.x) * -0.4f, 0f);
            const int dots = 7;
            for (int k = 1; k < dots; k++)
            {
                float t = k / (float)dots;
                Vector2 p = Vector2.Lerp(Vector2.Lerp(a, ctrl, t), Vector2.Lerp(ctrl, b, t), t);
                var dot = UIStyleHelper.MakeImage(_content, "Dot", UIStyleHelper.UISprite("map_dot"), Color.white);
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                dot.rectTransform.anchoredPosition = p;
                dot.rectTransform.sizeDelta = new Vector2(30f, 30f);
                _pathDots.Add(dot);
                _pathDotSegment.Add(segment);
            }
        }

        private Node BuildNode(ChallengeLevelSO level, Vector2 pos)
        {
            var root = UIStyleHelper.Rect(_content, "Island_" + level.LevelIndex);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
            root.anchoredPosition = pos;
            root.sizeDelta = new Vector2(320f, 300f);

            var island = UIStyleHelper.MakeImage(root, "Island", UIStyleHelper.UISprite("map_island"), Color.white, true, false, true);
            island.rectTransform.anchoredPosition = new Vector2(0f, -30f);
            island.rectTransform.sizeDelta = new Vector2(320f, 240f);

            string fruitId = string.IsNullOrEmpty(level.RequiredFruitId) ? (level.LevelIndex % 2 == 0 ? "lemon" : "mango") : level.RequiredFruitId;
            var fruit = UIStyleHelper.MakeImage(root, "Fruit", UIStyleHelper.Fruit(fruitId), Color.white, false, false, true);
            fruit.rectTransform.anchoredPosition = new Vector2(0f, 30f);
            fruit.rectTransform.sizeDelta = new Vector2(150f, 150f);

            var badge = UIStyleHelper.MakeImage(root, "Badge", UIStyleHelper.Circle, UITheme.InkBrown);
            badge.rectTransform.anchoredPosition = new Vector2(-104f, 50f);
            badge.rectTransform.sizeDelta = new Vector2(78f, 78f);
            var badgeFill = UIStyleHelper.MakeImage(badge.rectTransform, "Fill", UIStyleHelper.Circle, Color.white);
            UIStyleHelper.Fill(badgeFill.rectTransform, 6f);
            UIStyleHelper.AddGradient(badgeFill, UITheme.HeroYellow, UITheme.HeroOrange);
            var num = UIStyleHelper.MakeText(badge.rectTransform, "Num", level.LevelIndex.ToString(), 40, TextStyle.StickerSmall, Color.white);
            UIStyleHelper.Fill(num.rectTransform);

            var stars = new Image[3];
            for (int s = 0; s < 3; s++)
            {
                var st = UIStyleHelper.MakeImage(root, "Star" + s, UIStyleHelper.UISprite("ic_star_empty"), Color.white, false, false, true);
                st.rectTransform.anchoredPosition = new Vector2((s - 1) * 58f, s == 1 ? -112f : -100f);
                st.rectTransform.sizeDelta = new Vector2(62f, 62f);
                stars[s] = st;
            }

            var lk = UIStyleHelper.MakeImage(root, "Lock", UIStyleHelper.UISprite("ic_lock"), Color.white, false, false, true);
            lk.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            lk.rectTransform.sizeDelta = new Vector2(120f, 120f);

            var btn = root.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = island;
            int idx = level.LevelIndex;
            btn.onClick.AddListener(() => OnNodeTapped(idx));

            return new Node { Level = level, Root = root, Island = island, Fruit = fruit, Lock = lk, Stars = stars, Number = num, Pos = pos };
        }

        private void OnNodeTapped(int levelIndex)
        {
            var save = SaveManager.Instance.Data;
            var node = _nodes[levelIndex - 1];
            if (levelIndex > save.HighestUnlockedChallenge)
            {
                AudioManager.Instance?.PlayUi(UiSound.Back);
                UIAnim.Shake(node.Root, 16f, 0.3f);
                return;
            }
            AudioManager.Instance?.PlayUi(UiSound.Pop);
            UIAnim.Punch(node.Root, 0.15f, 0.25f);
            OpenPopup(node.Level);
        }

        // ---------------------------------------------------------------- popup
        private void BuildPopup(UIRoots roots)
        {
            var root = UIStyleHelper.Stretch(roots.OverlaySafe, "LevelPopup");
            _popup = root.gameObject;
            var dim = UIStyleHelper.MakeImage(root, "Dim", null, UITheme.Scrim, true);
            var drt = dim.rectTransform;
            drt.anchorMin = new Vector2(-1f, -1f);
            drt.anchorMax = new Vector2(2f, 2f);
            drt.offsetMin = drt.offsetMax = Vector2.zero;
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(ClosePopup);

            _popupCard = UIStyleHelper.Card(root, "Card", new Vector2(860f, 1000f));

            var ribbonImg = UIStyleHelper.MakeImage(_popupCard, "Ribbon", UIStyleHelper.UISprite("ribbon"), UITheme.Aqua, false, true);
            var ribbon = ribbonImg.rectTransform;
            ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, 1f);
            ribbon.anchoredPosition = new Vector2(0f, 10f);
            ribbon.sizeDelta = new Vector2(760f, 160f);
            _popupTitle = UIStyleHelper.MakeText(ribbon, "Title", "LEVEL 1", 64, TextStyle.Sticker, Color.white, TextAlignmentOptions.Center, true);
            _popupTitle.rectTransform.anchorMin = new Vector2(0.15f, 0.3f);
            _popupTitle.rectTransform.anchorMax = new Vector2(0.85f, 0.96f);
            _popupTitle.rectTransform.offsetMin = _popupTitle.rectTransform.offsetMax = Vector2.zero;

            _popupFruit = UIStyleHelper.MakeImage(_popupCard, "Fruit", UIStyleHelper.Fruit("watermelon"), Color.white, false, false, true);
            _popupFruit.rectTransform.anchorMin = _popupFruit.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _popupFruit.rectTransform.anchoredPosition = new Vector2(0f, -250f);
            _popupFruit.rectTransform.sizeDelta = new Vector2(220f, 220f);

            for (int s = 0; s < 3; s++)
            {
                var st = UIStyleHelper.MakeImage(_popupCard, "Star" + s, UIStyleHelper.UISprite("ic_star_empty"), Color.white, false, false, true);
                st.rectTransform.anchorMin = st.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                st.rectTransform.anchoredPosition = new Vector2((s - 1) * 110f, s == 1 ? -400f : -385f);
                st.rectTransform.sizeDelta = new Vector2(100f, 100f);
                _popupStars[s] = st;
            }

            _popupName = UIStyleHelper.MakeText(_popupCard, "Name", "", 54, TextStyle.Display, UITheme.InkBrown, TextAlignmentOptions.Center, true);
            _popupName.rectTransform.anchorMin = _popupName.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _popupName.rectTransform.anchoredPosition = new Vector2(0f, -500f);
            _popupName.rectTransform.sizeDelta = new Vector2(760f, 70f);

            _popupGoals = UIStyleHelper.MakeText(_popupCard, "Goals", "", 34, TextStyle.Body, UITheme.InkBrown);
            _popupGoals.rectTransform.anchorMin = _popupGoals.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _popupGoals.rectTransform.anchoredPosition = new Vector2(0f, -620f);
            _popupGoals.rectTransform.sizeDelta = new Vector2(740f, 160f);
            _popupGoals.lineSpacing = 6f;

            _popupReward = UIStyleHelper.MakeText(_popupCard, "Reward", "", 38, TextStyle.Display, UITheme.MutedBrown);
            _popupReward.rectTransform.anchorMin = _popupReward.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _popupReward.rectTransform.anchoredPosition = new Vector2(0f, -735f);
            _popupReward.rectTransform.sizeDelta = new Vector2(740f, 50f);

            var play = UIStyleHelper.MakeButton(_popupCard, "Play", "PLAY", UITheme.Lime, new Vector2(520f, 140f),
                () => GameManager.Instance.StartGame(GameModeType.Challenge, _popupLevel),
                new ButtonOptions { Sound = UiSound.Play, Burst = true, Breathing = true, Icon = UIStyleHelper.UISprite("ic_play") });
            var prt = (RectTransform)play.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(-60f, 110f);

            var close = UIStyleHelper.IconButton(_popupCard, "Close", UIStyleHelper.UISprite("ic_close"), UITheme.Berry, 120f, ClosePopup, UiSound.Back);
            var crt = (RectTransform)close.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0f);
            crt.anchoredPosition = new Vector2(290f, 112f);

            _popup.SetActive(false);
        }

        private void OpenPopup(ChallengeLevelSO level)
        {
            _popupLevel = level.LevelIndex;
            var entry = SaveManager.Instance.Data.GetOrCreateChallengeEntry(level.LevelIndex);
            _popupTitle.text = "LEVEL " + level.LevelIndex;
            _popupName.text = level.Title.ToUpper();
            string fruitId = string.IsNullOrEmpty(level.RequiredFruitId) ? (level.LevelIndex % 2 == 0 ? "lemon" : "mango") : level.RequiredFruitId;
            _popupFruit.sprite = UIStyleHelper.Fruit(fruitId);

            string goals = $"Score {level.TargetScore} points";
            if (!string.IsNullOrEmpty(level.RequiredFruitId) && level.RequiredFruitCount > 0)
                goals += $"\nSlice {level.RequiredFruitCount} {char.ToUpper(level.RequiredFruitId[0]) + level.RequiredFruitId.Substring(1)}s";
            goals += $"\n{Mathf.RoundToInt(level.TimeLimitSeconds)}s  •  {level.MaxMisses} misses allowed{(level.BombsEnabled ? "  •  bombs!" : "")}";
            _popupGoals.text = goals;
            _popupReward.text = $"Reward  +{level.RewardCoins} coins";
            for (int s = 0; s < 3; s++) _popupStars[s].sprite = UIStyleHelper.UISprite(s < entry.Stars ? "ic_star" : "ic_star_empty");

            _popup.SetActive(true);
            UIAnim.PopIn(_popupCard, 0.45f);
        }

        private void ClosePopup()
        {
            if (_popup == null || !_popup.activeSelf) return;
            UIAnim.PopOut(_popupCard, 0.18f, () =>
            {
                if (_popup == null) return;
                _popup.SetActive(false);
                _popupCard.localScale = Vector3.one;
            });
        }

        // ---------------------------------------------------------------- lifecycle
        public void Show()
        {
            _root.SetActive(true);
            _popup.SetActive(false);
            var save = SaveManager.Instance.Data;
            int totalStars = 0;
            _current = null;
            Node firstIncomplete = null;
            Node lastUnlocked = null;

            for (int i = 0; i < _nodes.Count; i++)
            {
                var n = _nodes[i];
                var entry = save.GetOrCreateChallengeEntry(n.Level.LevelIndex);
                totalStars += entry.Stars;
                bool unlocked = n.Level.LevelIndex <= save.HighestUnlockedChallenge;
                n.Island.color = unlocked ? Color.white : new Color(0.62f, 0.66f, 0.7f, 1f);
                n.Fruit.color = unlocked ? Color.white : new Color(0.35f, 0.35f, 0.4f, 0.55f);
                n.Lock.gameObject.SetActive(!unlocked);
                for (int s = 0; s < 3; s++)
                {
                    n.Stars[s].gameObject.SetActive(unlocked);
                    n.Stars[s].sprite = UIStyleHelper.UISprite(s < entry.Stars ? "ic_star" : "ic_star_empty");
                }
                if (unlocked)
                {
                    lastUnlocked = n;
                    if (!entry.Completed && firstIncomplete == null) firstIncomplete = n;
                }
            }

            _current = firstIncomplete ?? lastUnlocked;

            for (int d = 0; d < _pathDots.Count; d++)
            {
                bool lit = _pathDotSegment[d] + 2 <= save.HighestUnlockedChallenge;
                _pathDots[d].color = lit ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            }

            _starsText.text = $"{totalStars} / {_nodes.Count * 3}";
            if (_current == null && _nodes.Count > 0) _current = _nodes[0];

            // Scroll so the current island sits in the lower-middle of the screen.
            Canvas.ForceUpdateCanvases();
            float viewH = ((RectTransform)_scroll.viewport).rect.height;
            float contentH = _content.rect.height;
            float target = Mathf.Clamp(_current.Pos.y - viewH * 0.4f, 0f, Mathf.Max(0f, contentH - viewH));
            _scroll.verticalNormalizedPosition = contentH > viewH ? target / (contentH - viewH) : 0f;

            for (int i = 0; i < _nodes.Count; i++) UIAnim.PopIn(_nodes[i].Root, 0.45f, 0.03f * i);
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
            if (_popup != null) _popup.SetActive(false);
        }

        private void Update()
        {
            if (_root == null || !_root.activeSelf || _current == null) return;
            float t = Time.unscaledTime;
            float bob = UIAnim.ReducedMotion ? 0f : Mathf.Abs(Mathf.Sin(t * 3.2f)) * 26f;
            _flag.anchoredPosition = _current.Pos + new Vector2(70f, 150f + bob);
            if (!UIAnim.ReducedMotion)
            {
                for (int i = 0; i < _nodes.Count; i++)
                {
                    _nodes[i].Fruit.rectTransform.anchoredPosition = new Vector2(0f, 30f + Mathf.Sin(t * 1.8f + i) * 8f);
                }
            }
        }
    }
}
