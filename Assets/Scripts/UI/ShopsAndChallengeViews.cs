using System.Collections.Generic;
using FruitSlash.Audio;
using FruitSlash.Core;
using FruitSlash.Data;
using FruitSlash.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Houses Blade Collection Shop, Background Theme Selector, Challenge Level Selector (10 levels),
    /// and Offline Milestone Rewards screen — all working 100% offline with instant coin persistence.
    /// </summary>
    public class ShopsAndChallengeViews : MonoBehaviour
    {
        private GameObject _bladeShopRoot;
        private Text _bladeCoinText;
        private Transform _bladeListContent;

        private GameObject _bgShopRoot;
        private Text _bgCoinText;
        private Transform _bgListContent;

        private GameObject _challengeRoot;
        private Transform _challengeListContent;

        private GameObject _rewardsRoot;
        private Text _rewardsCoinText;
        private Transform _rewardsListContent;

        public void Build(Transform parent)
        {
            (_bladeShopRoot, _bladeCoinText, _bladeListContent) = BuildScrollScreen(parent, "BladeShopScreen", "BLADE COLLECTION", true);
            (_bgShopRoot, _bgCoinText, _bgListContent) = BuildScrollScreen(parent, "BackgroundShopScreen", "ARENA THEMES", true);
            (_challengeRoot, _, _challengeListContent) = BuildScrollScreen(parent, "ChallengeSelectScreen", "CHALLENGE LEVELS", false);
            (_rewardsRoot, _rewardsCoinText, _rewardsListContent) = BuildScrollScreen(parent, "RewardsScreen", "ARCADE REWARDS", true);
            HideAll();
        }

        private (GameObject, Text, Transform) BuildScrollScreen(Transform parent, string name, string titleText, bool showCoins)
        {
            var rootRt = UIStyleHelper.CreatePanel(parent, name, new Color(0.043f, 0.063f, 0.149f, 0.96f));
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var backBtn = UIStyleHelper.CreateGlossyButton(rootRt, "BackBtn", "BACK", UITheme.CardSurfaceLight, Color.white, 26,
                new Vector2(170f, 76f), () => GameManager.Instance.SetState(GameState.MainMenu), isBack: true);
            var brt = backBtn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 1f);
            brt.anchorMax = new Vector2(0f, 1f);
            brt.anchoredPosition = new Vector2(118f, -86f);

            var title = UIStyleHelper.CreateLabel(rootRt, "Title", titleText, 48, UITheme.ElectricYellow, TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
            var trt = title.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 1f);
            trt.anchorMax = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -86f);
            trt.sizeDelta = new Vector2(560f, 74f);

            Text coinTxt = null;
            if (showCoins)
            {
                var coinPill = UIStyleHelper.CreatePanel(rootRt, "CoinPill", UITheme.CardSurface, UIStyleHelper.PillSprite);
                coinPill.anchorMin = new Vector2(1f, 1f);
                coinPill.anchorMax = new Vector2(1f, 1f);
                coinPill.anchoredPosition = new Vector2(-132f, -86f);
                coinPill.sizeDelta = new Vector2(210f, 74f);
                coinTxt = UIStyleHelper.CreateLabel(coinPill, "CoinVal", "0", 30, UITheme.ElectricYellow, TextAnchor.MiddleCenter, FontStyle.Bold, false, false);
                coinTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(190f, 64f);
            }

            // ScrollRect container
            var scrollGo = new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            scrollGo.transform.SetParent(rootRt, false);
            var scrt = scrollGo.GetComponent<RectTransform>();
            scrt.anchorMin = new Vector2(0.04f, 0.03f);
            scrt.anchorMax = new Vector2(0.96f, 0.89f);
            scrt.offsetMin = Vector2.zero;
            scrt.offsetMax = Vector2.zero;
            var maskImg = scrollGo.GetComponent<Image>();
            maskImg.color = new Color(1f, 1f, 1f, 0.01f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = false;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            var crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 24f;
            vlg.padding = new RectOffset(12, 12, 16, 40);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = crt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 35f;

            return (rootRt.gameObject, coinTxt, contentGo.transform);
        }

        public void ShowBladeShop()
        {
            HideAll();
            _bladeShopRoot.SetActive(true);
            RebuildBladeList();
        }

        public void ShowBackgroundShop()
        {
            HideAll();
            _bgShopRoot.SetActive(true);
            RebuildBackgroundList();
        }

        public void ShowChallengeSelect()
        {
            HideAll();
            _challengeRoot.SetActive(true);
            RebuildChallengeList();
        }

        public void ShowRewards()
        {
            HideAll();
            _rewardsRoot.SetActive(true);
            RebuildRewardsList();
        }

        public void HideAll()
        {
            _bladeShopRoot.SetActive(false);
            _bgShopRoot.SetActive(false);
            _challengeRoot.SetActive(false);
            _rewardsRoot.SetActive(false);
        }

        private void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                Destroy(t.GetChild(i).gameObject);
        }

        private void RebuildBladeList()
        {
            ClearChildren(_bladeListContent);
            var save = SaveManager.Instance;
            _bladeCoinText.text = $"{save.Data.Coins:N0} C";

            var blades = GameDatabase.Instance.Blades;
            for (int i = 0; i < blades.Count; i++)
            {
                var blade = blades[i];
                bool unlocked = save.IsBladeUnlocked(blade.Id);
                bool equipped = save.Data.EquippedBladeId == blade.Id;

                var card = UIStyleHelper.CreatePanel(_bladeListContent, "Blade_" + blade.Id, equipped ? UITheme.CardSurfaceLight : UITheme.CardSurface);
                var le = card.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 220f;

                // Visual Slash Preview Strip (Tail -> Mid -> Head color gradient blocks)
                var prevBg = UIStyleHelper.CreatePanel(card, "PreviewBar", UITheme.DeepNavy, UIStyleHelper.PillSprite);
                prevBg.anchorMin = new Vector2(0f, 0.5f);
                prevBg.anchorMax = new Vector2(0f, 0.5f);
                prevBg.pivot = new Vector2(0f, 0.5f);
                prevBg.anchoredPosition = new Vector2(26f, 0f);
                prevBg.sizeDelta = new Vector2(180f, 150f);

                var midSwatch = UIStyleHelper.CreatePanel(prevBg, "MidSwatch", blade.MidColor, UIStyleHelper.PillSprite);
                midSwatch.sizeDelta = new Vector2(142f, 36f);
                midSwatch.localRotation = Quaternion.Euler(0f, 0f, 32f);

                var headSwatch = UIStyleHelper.CreatePanel(prevBg, "HeadSwatch", blade.HeadColor, UIStyleHelper.PillSprite);
                headSwatch.sizeDelta = new Vector2(118f, 16f);
                headSwatch.localRotation = Quaternion.Euler(0f, 0f, 32f);

                // Info text
                var title = UIStyleHelper.CreateLabel(card, "Name", blade.DisplayName.ToUpper(), 36, blade.MidColor, TextAnchor.MiddleLeft, FontStyle.Bold, true, false);
                var trt = title.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 0.55f);
                trt.anchorMax = new Vector2(0.72f, 0.92f);
                trt.offsetMin = new Vector2(232f, 0f);
                trt.offsetMax = Vector2.zero;

                var desc = UIStyleHelper.CreateLabel(card, "Desc", blade.Description, 23, UITheme.TextSecondary, TextAnchor.UpperLeft, FontStyle.Normal, false, false);
                var drt = desc.GetComponent<RectTransform>();
                drt.anchorMin = new Vector2(0f, 0.12f);
                drt.anchorMax = new Vector2(0.72f, 0.54f);
                drt.offsetMin = new Vector2(232f, 0f);
                drt.offsetMax = Vector2.zero;

                // Action button
                string btnLabel = equipped ? "EQUIPPED" : (unlocked ? "EQUIP" : $"{blade.Cost} C");
                Color btnColor = equipped ? UITheme.FreshLime : (unlocked ? UITheme.CyberCyan : (save.Data.Coins >= blade.Cost ? UITheme.ElectricYellow : UITheme.Charcoal));
                Color txtColor = equipped || unlocked || save.Data.Coins >= blade.Cost ? UITheme.DeepNavy : UITheme.TextSecondary;

                var capturedBlade = blade;
                var btn = UIStyleHelper.CreateGlossyButton(card, "ActionBtn", btnLabel, btnColor, txtColor, 28,
                    new Vector2(215f, 96f), () =>
                    {
                        if (save.IsBladeUnlocked(capturedBlade.Id))
                        {
                            save.SelectBlade(capturedBlade.Id);
                            RebuildBladeList();
                        }
                        else if (save.TryUnlockBlade(capturedBlade.Id, capturedBlade.Cost))
                        {
                            AudioManager.Instance?.PlayReward();
                            RebuildBladeList();
                        }
                    });
                var brt = btn.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(1f, 0.5f);
                brt.anchorMax = new Vector2(1f, 0.5f);
                brt.anchoredPosition = new Vector2(-130f, 0f);
            }
        }

        private void RebuildBackgroundList()
        {
            ClearChildren(_bgListContent);
            var save = SaveManager.Instance;
            _bgCoinText.text = $"{save.Data.Coins:N0} C";

            var bgs = GameDatabase.Instance.Backgrounds;
            for (int i = 0; i < bgs.Count; i++)
            {
                var bg = bgs[i];
                bool unlocked = save.IsBackgroundUnlocked(bg.Id);
                bool equipped = save.Data.EquippedBackgroundId == bg.Id;

                var card = UIStyleHelper.CreatePanel(_bgListContent, "Bg_" + bg.Id, equipped ? UITheme.CardSurfaceLight : UITheme.CardSurface);
                var le = card.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 230f;

                // Live thumbnail preview
                var thumb = UIStyleHelper.CreateImage(card, "Thumb", bg.GetSprite(), Color.white);
                var thrt = thumb.GetComponent<RectTransform>();
                thrt.anchorMin = new Vector2(0f, 0.5f);
                thrt.anchorMax = new Vector2(0f, 0.5f);
                thrt.pivot = new Vector2(0f, 0.5f);
                thrt.anchoredPosition = new Vector2(28f, 0f);
                thrt.sizeDelta = new Vector2(118f, 186f);

                var title = UIStyleHelper.CreateLabel(card, "Name", bg.DisplayName.ToUpper(), 34, bg.AccentSecondary, TextAnchor.MiddleLeft, FontStyle.Bold, true, false);
                var trt = title.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 0.55f);
                trt.anchorMax = new Vector2(0.72f, 0.90f);
                trt.offsetMin = new Vector2(174f, 0f);
                trt.offsetMax = Vector2.zero;

                var desc = UIStyleHelper.CreateLabel(card, "Desc", bg.Description, 23, UITheme.TextSecondary, TextAnchor.UpperLeft, FontStyle.Normal, false, false);
                var drt = desc.GetComponent<RectTransform>();
                drt.anchorMin = new Vector2(0f, 0.12f);
                drt.anchorMax = new Vector2(0.72f, 0.54f);
                drt.offsetMin = new Vector2(174f, 0f);
                drt.offsetMax = Vector2.zero;

                string btnLabel = equipped ? "ACTIVE" : (unlocked ? "USE" : $"{bg.Cost} C");
                Color btnColor = equipped ? UITheme.FreshLime : (unlocked ? UITheme.CyberCyan : (save.Data.Coins >= bg.Cost ? UITheme.ElectricYellow : UITheme.Charcoal));
                Color txtColor = equipped || unlocked || save.Data.Coins >= bg.Cost ? UITheme.DeepNavy : UITheme.TextSecondary;

                var capturedBg = bg;
                var btn = UIStyleHelper.CreateGlossyButton(card, "ActionBtn", btnLabel, btnColor, txtColor, 28,
                    new Vector2(210f, 96f), () =>
                    {
                        if (save.IsBackgroundUnlocked(capturedBg.Id))
                        {
                            save.SelectBackground(capturedBg.Id);
                            RebuildBackgroundList();
                        }
                        else if (save.TryUnlockBackground(capturedBg.Id, capturedBg.Cost))
                        {
                            AudioManager.Instance?.PlayReward();
                            RebuildBackgroundList();
                        }
                    });
                var brt = btn.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(1f, 0.5f);
                brt.anchorMax = new Vector2(1f, 0.5f);
                brt.anchoredPosition = new Vector2(-128f, 0f);
            }
        }

        private void RebuildChallengeList()
        {
            ClearChildren(_challengeListContent);
            var save = SaveManager.Instance.Data;
            var levels = GameDatabase.Instance.ChallengeLevels;
            var starFull = UIStyleHelper.LoadIcon("star");
            var starEmpty = UIStyleHelper.LoadIcon("star_empty");
            var lockIcon = UIStyleHelper.LoadIcon("lock");

            for (int i = 0; i < levels.Count; i++)
            {
                var lvl = levels[i];
                bool unlocked = lvl.LevelIndex <= save.HighestUnlockedChallenge;
                var progress = save.GetOrCreateChallengeEntry(lvl.LevelIndex);

                var card = UIStyleHelper.CreatePanel(_challengeListContent, $"Lvl_{lvl.LevelIndex}", unlocked ? UITheme.CardSurface : UITheme.Charcoal);
                var le = card.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 205f;

                var numBadge = UIStyleHelper.CreatePanel(card, "Badge", unlocked ? UITheme.CyberCyan : UITheme.DeepNavy, UIStyleHelper.CircleSprite);
                numBadge.anchorMin = new Vector2(0f, 0.5f);
                numBadge.anchorMax = new Vector2(0f, 0.5f);
                numBadge.anchoredPosition = new Vector2(78f, 0f);
                numBadge.sizeDelta = new Vector2(106f, 106f);
                UIStyleHelper.CreateLabel(numBadge, "Num", lvl.LevelIndex.ToString(), 44, unlocked ? UITheme.DeepNavy : UITheme.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Bold, false, false)
                    .GetComponent<RectTransform>().sizeDelta = new Vector2(96f, 96f);

                var title = UIStyleHelper.CreateLabel(card, "Title", lvl.Title.ToUpper(), 34, unlocked ? Color.white : UITheme.TextSecondary, TextAnchor.MiddleLeft, FontStyle.Bold, false, false);
                var trt = title.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 0.58f);
                trt.anchorMax = new Vector2(0.72f, 0.92f);
                trt.offsetMin = new Vector2(154f, 0f);
                trt.offsetMax = Vector2.zero;

                var obj = UIStyleHelper.CreateLabel(card, "Obj", $"{lvl.GetObjectiveSummary()} • +{lvl.RewardCoins}C", 23, UITheme.ElectricYellow, TextAnchor.MiddleLeft, FontStyle.Normal, false, false);
                var ort = obj.GetComponent<RectTransform>();
                ort.anchorMin = new Vector2(0f, 0.30f);
                ort.anchorMax = new Vector2(0.72f, 0.58f);
                ort.offsetMin = new Vector2(154f, 0f);
                ort.offsetMax = Vector2.zero;

                // Stars row
                for (int s = 0; s < 3; s++)
                {
                    var st = UIStyleHelper.CreateImage(card, "Star_" + s, s < progress.Stars ? starFull : starEmpty, Color.white);
                    var srt = st.GetComponent<RectTransform>();
                    srt.anchorMin = new Vector2(0f, 0.14f);
                    srt.anchorMax = new Vector2(0f, 0.14f);
                    srt.anchoredPosition = new Vector2(174f + s * 46f, 8f);
                    srt.sizeDelta = new Vector2(38f, 38f);
                }

                int capturedIdx = lvl.LevelIndex;
                var btn = UIStyleHelper.CreateGlossyButton(card, "PlayBtn", unlocked ? "PLAY" : "LOCKED",
                    unlocked ? UITheme.FreshLime : UITheme.DeepNavy,
                    unlocked ? UITheme.DeepNavy : UITheme.TextSecondary, 28,
                    new Vector2(196f, 92f),
                    unlocked ? () => GameManager.Instance.StartGame(GameModeType.Challenge, capturedIdx) : (System.Action)null,
                    icon: unlocked ? null : lockIcon);
                btn.interactable = unlocked;
                var brt = btn.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(1f, 0.5f);
                brt.anchorMax = new Vector2(1f, 0.5f);
                brt.anchoredPosition = new Vector2(-124f, 0f);
            }
        }

        private void RebuildRewardsList()
        {
            ClearChildren(_rewardsListContent);
            var save = SaveManager.Instance;
            _rewardsCoinText.text = $"{save.Data.Coins:N0} C";

            var rewards = GameDatabase.Instance.Rewards;
            for (int i = 0; i < rewards.Count; i++)
            {
                var r = rewards[i];
                int current = save.Data.GetStatValue(r.StatType);
                bool claimed = save.IsRewardClaimed(r.Id);
                bool ready = !claimed && current >= r.TargetValue;

                var card = UIStyleHelper.CreatePanel(_rewardsListContent, "Reward_" + r.Id, ready ? UITheme.CardSurfaceLight : UITheme.CardSurface);
                var le = card.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 190f;

                var title = UIStyleHelper.CreateLabel(card, "Title", r.Title.ToUpper(), 34, ready ? UITheme.ElectricYellow : Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, false, false);
                var trt = title.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0f, 0.55f);
                trt.anchorMax = new Vector2(0.70f, 0.90f);
                trt.offsetMin = new Vector2(36f, 0f);
                trt.offsetMax = Vector2.zero;

                int shown = Mathf.Min(current, r.TargetValue);
                var desc = UIStyleHelper.CreateLabel(card, "Desc", $"{r.Description}  ({shown}/{r.TargetValue})", 24, UITheme.TextSecondary, TextAnchor.MiddleLeft, FontStyle.Normal, false, false);
                var drt = desc.GetComponent<RectTransform>();
                drt.anchorMin = new Vector2(0f, 0.14f);
                drt.anchorMax = new Vector2(0.70f, 0.54f);
                drt.offsetMin = new Vector2(36f, 0f);
                drt.offsetMax = Vector2.zero;

                string btnText = claimed ? "CLAIMED" : (ready ? $"CLAIM +{r.CoinReward}" : $"+{r.CoinReward} C");
                Color btnColor = claimed ? UITheme.Charcoal : (ready ? UITheme.FreshLime : UITheme.DeepNavy);
                Color txtColor = ready ? UITheme.DeepNavy : UITheme.TextSecondary;

                var capturedR = r;
                var btn = UIStyleHelper.CreateGlossyButton(card, "ClaimBtn", btnText, btnColor, txtColor, 26,
                    new Vector2(230f, 92f),
                    ready ? () =>
                    {
                        if (save.TryClaimReward(capturedR.Id, capturedR.CoinReward))
                        {
                            AudioManager.Instance?.PlayReward();
                            RebuildRewardsList();
                        }
                    } : (System.Action)null);
                btn.interactable = ready;
                var brt = btn.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(1f, 0.5f);
                brt.anchorMax = new Vector2(1f, 0.5f);
                brt.anchoredPosition = new Vector2(-136f, 0f);
            }
        }
    }
}
