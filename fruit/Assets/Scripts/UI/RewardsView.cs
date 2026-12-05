using System;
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
    /// Rewards: a 7-day daily treat calendar (offline, local date) and a row of milestone
    /// chests. Claiming pops and spins the chest open, bursts sparkles and flies coins
    /// into the wallet.
    /// </summary>
    public class RewardsView : MonoBehaviour
    {
        private class DayTile
        {
            public RectTransform Root;
            public Image Fill;
            public Image Check;
            public Image Glow;
            public TextMeshProUGUI Day;
            public RectTransform Icon;
        }

        private class ChestCard
        {
            public RewardDefinitionSO Def;
            public RectTransform Root;
            public RectTransform ChestRt;
            public Image Chest;
            public RectTransform BarFill;
            public TextMeshProUGUI Progress;
            public JuicyButton Button;
            public bool Ready;
        }

        private GameObject _root;
        private TextMeshProUGUI _walletText;
        private RectTransform _wallet;
        private RectTransform _walletIcon;
        private readonly List<DayTile> _days = new List<DayTile>(7);
        private readonly List<ChestCard> _chests = new List<ChestCard>();
        private TextMeshProUGUI _dailyHint;
        private ScrollRect _chestScroll;

        public void Build(UIRoots roots)
        {
            var rt = UIStyleHelper.Stretch(roots.Safe, "Rewards");
            _root = rt.gameObject;

            var ribbon = UIStyleHelper.Ribbon(rt, "Header", "REWARDS", UITheme.JuicyOrange, 560f);
            ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, 1f);
            ribbon.anchoredPosition = new Vector2(-120f, -90f);

            _walletText = UIStyleHelper.Counter(rt, "Wallet", UIStyleHelper.UISprite("ic_coin"), "0", new Vector2(250f, 90f), out _wallet, out _walletIcon);
            _wallet.anchorMin = _wallet.anchorMax = new Vector2(1f, 1f);
            _wallet.anchoredPosition = new Vector2(-155f, -86f);

            BuildCalendar(rt);
            BuildChests(rt);
            _root.SetActive(false);
        }

        private void BuildCalendar(RectTransform rt)
        {
            var card = UIStyleHelper.Card(rt, "Daily", new Vector2(1000f, 820f));
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
            card.pivot = new Vector2(0.5f, 1f);
            card.anchoredPosition = new Vector2(0f, -190f);

            var title = UIStyleHelper.MakeText(card, "Title", "DAILY TREATS", 52, TextStyle.Display, UITheme.InkBrown);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(40f, -62f);
            title.rectTransform.sizeDelta = new Vector2(700f, 70f);
            var cal = UIStyleHelper.MakeImage(card, "CalIcon", UIStyleHelper.UISprite("ic_calendar"), Color.white, false, false, true);
            cal.rectTransform.anchorMin = cal.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            cal.rectTransform.anchoredPosition = new Vector2(-240f, -62f);
            cal.rectTransform.sizeDelta = new Vector2(90f, 90f);

            _dailyHint = UIStyleHelper.MakeText(card, "Hint", "", 28, TextStyle.Body, UITheme.MutedBrown);
            _dailyHint.rectTransform.anchorMin = _dailyHint.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _dailyHint.rectTransform.anchoredPosition = new Vector2(0f, -122f);
            _dailyHint.rectTransform.sizeDelta = new Vector2(900f, 40f);

            for (int i = 0; i < 7; i++)
            {
                bool big = i == 6;
                Vector2 size = big ? new Vector2(440f, 270f) : new Vector2(205f, 270f);
                Vector2 pos;
                if (i < 4) pos = new Vector2(-342f + i * 228f, -305f);
                else if (i < 6) pos = new Vector2(-342f + (i - 4) * 228f, -600f);
                else pos = new Vector2(228f, -600f);
                _days.Add(BuildDay(card, i, size, pos, big));
            }
        }

        private DayTile BuildDay(RectTransform parent, int index, Vector2 size, Vector2 pos, bool big)
        {
            var root = UIStyleHelper.Rect(parent, "Day" + (index + 1));
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.anchoredPosition = pos;
            root.sizeDelta = size;

            var glow = UIStyleHelper.MakeImage(root, "Glow", UIStyleHelper.UISprite("fx_sunburst"), new Color(1f, 0.9f, 0.4f, 0.9f));
            glow.rectTransform.sizeDelta = size * 1.6f;

            var tile = UIStyleHelper.Card(root, "Tile", size, UITheme.CreamDeep, 5f, false);
            UIStyleHelper.Fill(tile);
            var fill = tile.Find("Fill").GetComponent<Image>();

            var day = UIStyleHelper.MakeText(tile, "Day", "DAY " + (index + 1), 30, TextStyle.Display, UITheme.InkBrown);
            day.rectTransform.anchorMin = new Vector2(0f, 1f);
            day.rectTransform.anchorMax = new Vector2(1f, 1f);
            day.rectTransform.pivot = new Vector2(0.5f, 1f);
            day.rectTransform.sizeDelta = new Vector2(0f, 46f);
            day.rectTransform.anchoredPosition = new Vector2(0f, -12f);

            var icon = UIStyleHelper.MakeImage(tile, "Icon", UIStyleHelper.UISprite(big ? "ic_chest_closed" : "ic_coin"), Color.white, false, false, true);
            icon.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            icon.rectTransform.sizeDelta = big ? new Vector2(150f, 150f) : new Vector2(110f, 110f);

            var amount = UIStyleHelper.MakeText(tile, "Amount", "+" + DailyRewardCalendar.Rewards[index], 36, TextStyle.StickerSmall, Color.white);
            UIStyleHelper.GradientText(amount, UITheme.HeroYellow, UITheme.HeroOrange);
            amount.rectTransform.anchorMin = new Vector2(0f, 0f);
            amount.rectTransform.anchorMax = new Vector2(1f, 0f);
            amount.rectTransform.pivot = new Vector2(0.5f, 0f);
            amount.rectTransform.sizeDelta = new Vector2(0f, 50f);
            amount.rectTransform.anchoredPosition = new Vector2(0f, 12f);

            var check = UIStyleHelper.MakeImage(tile, "Check", UIStyleHelper.UISprite("ic_check"), UITheme.FreshLime, false, false, true);
            check.rectTransform.sizeDelta = new Vector2(120f, 120f);

            var btn = root.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = tile.Find("Outline").GetComponent<Image>();
            int captured = index;
            btn.onClick.AddListener(() => OnDayTapped(captured));

            return new DayTile { Root = root, Fill = fill, Check = check, Glow = glow, Day = day, Icon = icon.rectTransform };
        }

        private void BuildChests(RectTransform rt)
        {
            var title = UIStyleHelper.MakeText(rt, "ChestTitle", "MILESTONE CHESTS", 46, TextStyle.Sticker, Color.white);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -1070f);
            title.rectTransform.sizeDelta = new Vector2(900f, 64f);

            var viewImg = UIStyleHelper.MakeImage(rt, "ChestViewport", null, new Color(1f, 1f, 1f, 0f), true);
            var viewport = viewImg.rectTransform;
            viewport.anchorMin = new Vector2(0f, 1f);
            viewport.anchorMax = new Vector2(1f, 1f);
            viewport.pivot = new Vector2(0.5f, 1f);
            viewport.sizeDelta = new Vector2(0f, 470f);
            viewport.anchoredPosition = new Vector2(0f, -1110f);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = UIStyleHelper.Rect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            var layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 30f;
            layout.padding = new RectOffset(40, 40, 30, 40);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            _chestScroll = viewport.gameObject.AddComponent<ScrollRect>();
            _chestScroll.content = content;
            _chestScroll.viewport = viewport;
            _chestScroll.vertical = false;
            _chestScroll.horizontal = true;
            _chestScroll.movementType = ScrollRect.MovementType.Elastic;

            var rewards = GameDatabase.Instance.Rewards;
            for (int i = 0; i < rewards.Count; i++) _chests.Add(BuildChest(content, rewards[i]));
        }

        private ChestCard BuildChest(RectTransform content, RewardDefinitionSO def)
        {
            var card = UIStyleHelper.Card(content, "Chest_" + def.Id, new Vector2(300f, 400f));

            var chest = UIStyleHelper.MakeImage(card, "Chest", UIStyleHelper.UISprite("ic_chest_closed"), Color.white, false, false, true);
            chest.rectTransform.anchorMin = chest.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            chest.rectTransform.anchoredPosition = new Vector2(0f, -100f);
            chest.rectTransform.sizeDelta = new Vector2(150f, 150f);

            var title = UIStyleHelper.MakeText(card, "Title", def.Title.ToUpper(), 28, TextStyle.Display, UITheme.InkBrown, TextAlignmentOptions.Center, true);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -200f);
            title.rectTransform.sizeDelta = new Vector2(270f, 40f);

            var fill = UIStyleHelper.JuiceBar(card, "Bar", new Vector2(250f, 30f), UITheme.Lime.Top, UITheme.Lime.Bottom, out RectTransform barRoot);
            barRoot.anchorMin = barRoot.anchorMax = new Vector2(0.5f, 1f);
            barRoot.anchoredPosition = new Vector2(0f, -248f);
            var prog = UIStyleHelper.MakeText(card, "Progress", "", 22, TextStyle.Body, UITheme.MutedBrown);
            prog.rectTransform.anchorMin = prog.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            prog.rectTransform.anchoredPosition = new Vector2(0f, -282f);
            prog.rectTransform.sizeDelta = new Vector2(270f, 30f);

            var refs = new ChestCard { Def = def, Root = card, ChestRt = chest.rectTransform, Chest = chest, BarFill = fill, Progress = prog };
            refs.Button = UIStyleHelper.MakeButton(card, "Claim", "+" + def.CoinReward, UITheme.Sun, new Vector2(240f, 80f),
                () => ClaimChest(refs), new ButtonOptions { Sound = UiSound.Coin, Icon = UIStyleHelper.UISprite("ic_coin"), FontSize = 34 });
            var brt = (RectTransform)refs.Button.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 60f);
            return refs;
        }

        // ---------------------------------------------------------------- behaviour
        private void OnDayTapped(int index)
        {
            var save = SaveManager.Instance;
            var state = save.GetDailyState(DateTime.Now);
            if (!state.CanClaimToday || index != state.TodayIndex)
            {
                AudioManager.Instance?.PlayUi(UiSound.Pop, -0.2f);
                UIAnim.Shake(_days[index].Root, 10f, 0.25f);
                return;
            }

            int before = save.Data.Coins;
            int coins = save.TryClaimDaily(DateTime.Now);
            if (coins <= 0) return;

            var tile = _days[index];
            AudioManager.Instance?.PlayUi(index == 6 ? UiSound.Chest : UiSound.Coin);
            if (index == 6) tile.Icon.GetComponent<Image>().sprite = UIStyleHelper.UISprite("ic_chest_open");
            UIAnim.Punch(tile.Root, 0.25f, 0.35f);
            UIJuiceFX.Instance?.Sparkles(tile.Root, UITheme.HeroYellow, 12, 140f);
            FlyCoinsToWallet(tile.Root, before, coins);
            RefreshCalendar();
            UIManager.Instance?.RefreshNavBadges();
        }

        private void ClaimChest(ChestCard c)
        {
            if (!c.Ready) return;
            var save = SaveManager.Instance;
            int before = save.Data.Coins;
            if (!save.TryClaimReward(c.Def.Id, c.Def.CoinReward)) return;

            AudioManager.Instance?.PlayUi(UiSound.Chest);
            if (!UIAnim.ReducedMotion)
            {
                UIAnim.Run(c.ChestRt, UIAnim.ChScale, 0.7f, t =>
                {
                    float pop = t < 0.4f ? Mathf.Lerp(1f, 1.4f, UIAnim.OutBack(t / 0.4f)) : Mathf.Lerp(1.4f, 1f, UIAnim.OutCubic((t - 0.4f) / 0.6f));
                    float spin = Mathf.Sin(t * Mathf.PI * 4f) * 18f * (1f - t);
                    c.ChestRt.localScale = new Vector3(pop, pop, 1f);
                    c.ChestRt.localRotation = Quaternion.Euler(0f, 0f, spin);
                    if (t >= 0.35f && c.Chest.sprite != UIStyleHelper.UISprite("ic_chest_open"))
                        c.Chest.sprite = UIStyleHelper.UISprite("ic_chest_open");
                    if (t >= 1f) c.ChestRt.localRotation = Quaternion.identity;
                });
            }
            UIJuiceFX.Instance?.Sparkles(c.ChestRt, UITheme.HeroYellow, 16, 160f);
            UIJuiceFX.Instance?.Burst(UIJuiceFX.Instance.ToLocal(c.ChestRt), UITheme.HeroYellow, 14, 900f);
            FlyCoinsToWallet(c.ChestRt, before, c.Def.CoinReward);
            RefreshChests();
            UIManager.Instance?.RefreshNavBadges();
        }

        private void FlyCoinsToWallet(RectTransform from, int before, int amount)
        {
            int shown = before;
            int n = Mathf.Clamp(amount / 25, 4, 10);
            int arrived = 0;
            _walletText.text = before.ToString("N0");
            if (UIJuiceFX.Instance == null)
            {
                _walletText.text = (before + amount).ToString("N0");
                return;
            }
            UIJuiceFX.Instance.FlyCoins(from, _walletIcon, n, () =>
            {
                arrived++;
                shown = arrived >= n ? before + amount : Mathf.Min(before + amount, shown + amount / n);
                if (_walletText != null) _walletText.text = shown.ToString("N0");
                UIAnim.Punch(_wallet, 0.15f, 0.2f);
                AudioManager.Instance?.PlayUi(UiSound.Coin);
            });
        }

        private void RefreshCalendar()
        {
            var state = SaveManager.Instance.GetDailyState(DateTime.Now);
            for (int i = 0; i < _days.Count; i++)
            {
                var d = _days[i];
                bool claimed = i < state.ClaimedInCycle;
                bool today = state.CanClaimToday && i == state.TodayIndex;
                d.Check.gameObject.SetActive(claimed);
                d.Glow.gameObject.SetActive(today);
                d.Fill.color = today ? UITheme.Cream : claimed ? UITheme.CreamShade : UITheme.CreamDeep;
                d.Day.text = today ? "TODAY!" : "DAY " + (i + 1);
                d.Day.color = today ? UITheme.WatermelonRed : UITheme.InkBrown;
                if (i == 6) d.Icon.GetComponent<Image>().sprite = UIStyleHelper.UISprite(claimed ? "ic_chest_open" : "ic_chest_closed");
            }

            _dailyHint.text = state.CanClaimToday
                ? (state.StreakWasReset ? "Streak restarted. Tap today's treat!" : "Tap today's treat to claim it!")
                : "Come back tomorrow for the next treat.";
        }

        private void RefreshChests()
        {
            var save = SaveManager.Instance;
            for (int i = 0; i < _chests.Count; i++)
            {
                var c = _chests[i];
                int value = save.Data.GetStatValue(c.Def.StatType);
                bool claimed = save.IsRewardClaimed(c.Def.Id);
                c.Ready = !claimed && value >= c.Def.TargetValue;
                UIStyleHelper.SetBar(c.BarFill, Mathf.Clamp01(value / (float)Mathf.Max(1, c.Def.TargetValue)));
                c.Progress.text = claimed ? "Claimed" : $"{Mathf.Min(value, c.Def.TargetValue)} / {c.Def.TargetValue}";
                c.Chest.sprite = UIStyleHelper.UISprite(claimed ? "ic_chest_open" : "ic_chest_closed");
                c.Chest.color = claimed ? new Color(1f, 1f, 1f, 0.6f) : Color.white;
                if (claimed)
                {
                    c.Button.ApplyStyle(UITheme.CreamBtn);
                    c.Button.SetLabel("DONE");
                    c.Button.SetIcon(UIStyleHelper.UISprite("ic_check"));
                    c.Button.Sound = UiSound.Pop;
                }
                else
                {
                    c.Button.ApplyStyle(c.Ready ? UITheme.Sun : UITheme.Disabled);
                    c.Button.SetLabel("+" + c.Def.CoinReward);
                    c.Button.SetIcon(UIStyleHelper.UISprite("ic_coin"));
                    c.Button.Sound = c.Ready ? UiSound.Coin : UiSound.Pop;
                }
            }
        }

        public void Show()
        {
            _root.SetActive(true);
            _walletText.text = SaveManager.Instance.Data.Coins.ToString("N0");
            RefreshCalendar();
            RefreshChests();
            for (int i = 0; i < _days.Count; i++) UIAnim.PopIn(_days[i].Root, 0.4f, 0.04f * i);
            _chestScroll.horizontalNormalizedPosition = 0f;
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        private void Update()
        {
            if (_root == null || !_root.activeSelf || UIAnim.ReducedMotion) return;
            float t = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _days.Count; i++)
            {
                if (_days[i].Glow.gameObject.activeSelf)
                {
                    _days[i].Glow.rectTransform.Rotate(0f, 0f, -40f * dt);
                    _days[i].Icon.anchoredPosition = new Vector2(0f, 6f + Mathf.Abs(Mathf.Sin(t * 4f)) * 14f);
                }
            }
            for (int i = 0; i < _chests.Count; i++)
            {
                if (_chests[i].Ready)
                {
                    float b = Mathf.Abs(Mathf.Sin(t * 4f + i)) * 12f;
                    _chests[i].ChestRt.anchoredPosition = new Vector2(0f, -100f + b);
                }
            }
        }
    }
}
