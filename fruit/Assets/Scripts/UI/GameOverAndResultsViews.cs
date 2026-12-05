using System.Collections;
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
    /// Game over: a big fruit drops in and cracks apart as the title pops. Results: a cream
    /// card slides up with a ribbon header, stars thud in with shake and sparkles, a trophy and
    /// fruit confetti celebrate new records, and coins fly into the wallet as they count up.
    /// </summary>
    public class GameOverAndResultsViews : MonoBehaviour
    {
        private GameObject _bannerRoot;
        private Image _bannerDim;
        private RectTransform _bannerFruit;
        private Image _bannerFruitImg;
        private TextMeshProUGUI _bannerTitle;
        private TextMeshProUGUI _bannerSub;

        private GameObject _resultsRoot;
        private RectTransform _card;
        private RectTransform _ribbon;
        private Image _ribbonImg;
        private TextMeshProUGUI _ribbonTitle;
        private RectTransform _starsRow;
        private readonly RectTransform[] _stars = new RectTransform[3];
        private readonly Image[] _starImgs = new Image[3];
        private RectTransform _trophy;
        private RectTransform _modeArt;
        private Image _modeArtImg;
        private TextMeshProUGUI _scoreLabel;
        private TextMeshProUGUI _score;
        private TextMeshProUGUI _best;
        private TextMeshProUGUI _statFruits, _statCombo, _statAccuracy, _statTime;
        private TextMeshProUGUI _coinsEarned;
        private RectTransform _coinsRow;
        private TextMeshProUGUI _walletText;
        private RectTransform _walletIcon;
        private RectTransform _wallet;
        private JuicyButton _next;
        private JuicyButton _retry;
        private JuicyButton _home;
        private System.Action _nextAction;
        private int _walletShown;

        public void Build(UIRoots roots)
        {
            BuildBanner(roots);
            BuildResults(roots);
        }

        private void BuildBanner(UIRoots roots)
        {
            var root = UIStyleHelper.Stretch(roots.OverlaySafe, "GameOverBanner");
            _bannerRoot = root.gameObject;

            _bannerDim = UIStyleHelper.MakeImage(root, "Dim", null, new Color(0.23f, 0.12f, 0.07f, 0.5f), true);
            var drt = _bannerDim.rectTransform;
            drt.anchorMin = new Vector2(-1f, -1f);
            drt.anchorMax = new Vector2(2f, 2f);
            drt.offsetMin = drt.offsetMax = Vector2.zero;

            _bannerFruitImg = UIStyleHelper.MakeImage(root, "Fruit", UIStyleHelper.Fruit("watermelon"), Color.white, false, false, true);
            _bannerFruit = _bannerFruitImg.rectTransform;
            _bannerFruit.anchoredPosition = new Vector2(0f, 160f);
            _bannerFruit.sizeDelta = new Vector2(420f, 420f);

            _bannerTitle = UIStyleHelper.HeroText(root, "Title", "GAME OVER", 130);
            _bannerTitle.rectTransform.anchoredPosition = new Vector2(0f, -150f);
            _bannerTitle.rectTransform.sizeDelta = new Vector2(1000f, 170f);
            _bannerTitle.enableAutoSizing = true;
            _bannerTitle.fontSizeMax = 130;
            _bannerTitle.fontSizeMin = 60;

            _bannerSub = UIStyleHelper.MakeText(root, "Sub", "", 42, TextStyle.Sticker, Color.white);
            _bannerSub.rectTransform.anchoredPosition = new Vector2(0f, -270f);
            _bannerSub.rectTransform.sizeDelta = new Vector2(900f, 70f);

            _bannerRoot.SetActive(false);
        }

        private void BuildResults(UIRoots roots)
        {
            var root = UIStyleHelper.Stretch(roots.OverlaySafe, "Results");
            _resultsRoot = root.gameObject;

            var dim = UIStyleHelper.MakeImage(root, "Dim", null, new Color(0.23f, 0.12f, 0.07f, 0.55f), true);
            var drt = dim.rectTransform;
            drt.anchorMin = new Vector2(-1f, -1f);
            drt.anchorMax = new Vector2(2f, 2f);
            drt.offsetMin = drt.offsetMax = Vector2.zero;

            _card = UIStyleHelper.Card(root, "Card", new Vector2(940f, 1420f));
            _card.anchoredPosition = new Vector2(0f, -40f);

            _ribbonImg = UIStyleHelper.MakeImage(_card, "Ribbon", UIStyleHelper.UISprite("ribbon"), UITheme.WatermelonRed, false, true);
            _ribbon = _ribbonImg.rectTransform;
            _ribbon.anchorMin = _ribbon.anchorMax = new Vector2(0.5f, 1f);
            _ribbon.anchoredPosition = new Vector2(0f, 10f);
            _ribbon.sizeDelta = new Vector2(860f, 180f);
            _ribbonTitle = UIStyleHelper.MakeText(_ribbon, "Title", "RESULTS", 74, TextStyle.Sticker, Color.white, TextAlignmentOptions.Center, true);
            var trt = _ribbonTitle.rectTransform;
            trt.anchorMin = new Vector2(0.15f, 0.3f);
            trt.anchorMax = new Vector2(0.85f, 0.96f);
            trt.offsetMin = trt.offsetMax = Vector2.zero;

            // Wallet (coins fly here)
            _walletText = UIStyleHelper.Counter(root, "Wallet", UIStyleHelper.UISprite("ic_coin"), "0", new Vector2(250f, 88f), out _wallet, out _walletIcon);
            _wallet.anchorMin = _wallet.anchorMax = new Vector2(1f, 1f);
            _wallet.anchoredPosition = new Vector2(-155f, -70f);

            // Stars (challenge) / trophy (records)
            _starsRow = UIStyleHelper.Rect(_card, "Stars");
            _starsRow.anchorMin = _starsRow.anchorMax = new Vector2(0.5f, 1f);
            _starsRow.anchoredPosition = new Vector2(0f, -210f);
            _starsRow.sizeDelta = new Vector2(600f, 180f);
            for (int i = 0; i < 3; i++)
            {
                var s = UIStyleHelper.MakeImage(_starsRow, "Star" + i, UIStyleHelper.UISprite("ic_star_empty"), Color.white, false, false, true);
                _starImgs[i] = s;
                _stars[i] = s.rectTransform;
                _stars[i].anchoredPosition = new Vector2((i - 1) * 190f, i == 1 ? 20f : -10f);
                _stars[i].sizeDelta = i == 1 ? new Vector2(190f, 190f) : new Vector2(160f, 160f);
            }

            var trophy = UIStyleHelper.MakeImage(_card, "Trophy", UIStyleHelper.UISprite("ic_trophy"), Color.white, false, false, true);
            _trophy = trophy.rectTransform;
            _trophy.anchorMin = _trophy.anchorMax = new Vector2(0.5f, 1f);
            _trophy.anchoredPosition = new Vector2(0f, -215f);
            _trophy.sizeDelta = new Vector2(210f, 210f);

            _modeArtImg = UIStyleHelper.MakeImage(_card, "ModeArt", UIStyleHelper.Fruit("watermelon"), Color.white, false, false, true);
            _modeArt = _modeArtImg.rectTransform;
            _modeArt.anchorMin = _modeArt.anchorMax = new Vector2(0.5f, 1f);
            _modeArt.anchoredPosition = new Vector2(0f, -215f);
            _modeArt.sizeDelta = new Vector2(200f, 200f);

            _scoreLabel = UIStyleHelper.MakeText(_card, "ScoreLabel", "SCORE", 34, TextStyle.Display, UITheme.MutedBrown);
            Place(_scoreLabel.rectTransform, -350f, new Vector2(600f, 50f));
            _score = UIStyleHelper.HeroText(_card, "Score", "0", 156);
            Place(_score.rectTransform, -455f, new Vector2(880f, 174f));
            _best = UIStyleHelper.MakeText(_card, "Best", "", 38, TextStyle.Display, UITheme.InkBrown);
            Place(_best.rectTransform, -558f, new Vector2(800f, 52f));

            _statFruits = Stat(_card, "FRUITS", new Vector2(-220f, -692f));
            _statCombo = Stat(_card, "BEST COMBO", new Vector2(220f, -692f));
            _statAccuracy = Stat(_card, "ACCURACY", new Vector2(-220f, -860f));
            _statTime = Stat(_card, "TIME", new Vector2(220f, -860f));

            // High-contrast treasure coin bar: deep espresso pill + gold rim + bright gold sticker numbers.
            _coinsRow = UIStyleHelper.Card(_card, "Coins", new Vector2(580f, 110f), UITheme.CocoaPill, 6f, false, UITheme.RarityLegendary);
            _coinsRow.anchorMin = _coinsRow.anchorMax = new Vector2(0.5f, 1f);
            _coinsRow.anchoredPosition = new Vector2(0f, -1005f);
            var coinIcon = UIStyleHelper.MakeImage(_coinsRow, "Icon", UIStyleHelper.UISprite("ic_coin"), Color.white, false, false, true);
            coinIcon.rectTransform.anchorMin = coinIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            coinIcon.rectTransform.anchoredPosition = new Vector2(72f, 0f);
            coinIcon.rectTransform.sizeDelta = new Vector2(108f, 108f);
            _coinsEarned = UIStyleHelper.MakeText(_coinsRow, "Value", "+0", 64, TextStyle.Sticker, Color.white);
            UIStyleHelper.GradientText(_coinsEarned, UITheme.HeroYellow, UITheme.HeroOrange);
            UIStyleHelper.Fill(_coinsEarned.rectTransform);
            _coinsEarned.rectTransform.offsetMin = new Vector2(120f, 0f);

            _next = UIStyleHelper.MakeButton(_card, "Next", "NEXT LEVEL", UITheme.Lime, new Vector2(760f, 120f),
                () => _nextAction?.Invoke(), new ButtonOptions { Sound = UiSound.Play, Burst = true, Icon = UIStyleHelper.UISprite("ic_play") });
            Place((RectTransform)_next.transform, -1148f, new Vector2(760f, 120f));

            _retry = UIStyleHelper.MakeButton(_card, "Retry", "RETRY", UITheme.Lime, new Vector2(400f, 128f),
                () => GameManager.Instance.RetryCurrentMode(),
                new ButtonOptions { Sound = UiSound.Play, Burst = true, Breathing = true, Icon = UIStyleHelper.UISprite("ic_retry") });
            Place((RectTransform)_retry.transform, -1302f, new Vector2(400f, 128f));
            ((RectTransform)_retry.transform).anchoredPosition = new Vector2(-215f, -1302f);

            _home = UIStyleHelper.MakeButton(_card, "Home", "HOME", UITheme.CreamBtn, new Vector2(400f, 128f),
                () => GameManager.Instance.ReturnToMainMenu(), new ButtonOptions { Sound = UiSound.Back, Icon = UIStyleHelper.UISprite("ic_home") });
            Place((RectTransform)_home.transform, -1302f, new Vector2(400f, 128f));
            ((RectTransform)_home.transform).anchoredPosition = new Vector2(215f, -1302f);
            _home.IconImage.color = UITheme.InkBrown;

            _resultsRoot.SetActive(false);
        }

        private static void Place(RectTransform rt, float y, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = size;
        }

        private static TextMeshProUGUI Stat(RectTransform parent, string label, Vector2 pos)
        {
            var tile = UIStyleHelper.Card(parent, "Stat_" + label, new Vector2(400f, 150f), UITheme.CreamDeep, 5f, false, UITheme.WoodBrown);
            tile.anchorMin = tile.anchorMax = new Vector2(0.5f, 1f);
            tile.anchoredPosition = pos;
            var l = UIStyleHelper.MakeText(tile, "Label", label, 30, TextStyle.Display, UITheme.MutedBrown);
            l.rectTransform.anchorMin = new Vector2(0f, 0.60f);
            l.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            l.rectTransform.offsetMin = l.rectTransform.offsetMax = Vector2.zero;
            var v = UIStyleHelper.MakeText(tile, "Value", "0", 64, TextStyle.Display, UITheme.InkBrown, TextAlignmentOptions.Center, true);
            v.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            v.rectTransform.anchorMax = new Vector2(1f, 0.64f);
            v.rectTransform.offsetMin = v.rectTransform.offsetMax = Vector2.zero;
            return v;
        }

        // ---------------------------------------------------------------- banner
        public void ShowBanner(MatchResultData r)
        {
            _bannerRoot.SetActive(true);
            _resultsRoot.SetActive(false);

            string fruit = "watermelon";
            if (r.Mode == GameModeType.Challenge && r.ChallengeCompleted)
            {
                _bannerTitle.text = $"LEVEL {r.ChallengeLevelIndex} COMPLETE!";
                _bannerSub.text = $"{r.ChallengeStars} STAR{(r.ChallengeStars == 1 ? "" : "S")}!";
                fruit = "golden_star";
            }
            else if (r.EndedByBomb)
            {
                _bannerTitle.text = "BOOM!";
                _bannerSub.text = "You sliced a bomb";
            }
            else if (r.Mode == GameModeType.Arcade || r.Mode == GameModeType.Zen || (r.Mode == GameModeType.Challenge && r.TimeSurvivedSeconds > 0f && !r.ChallengeCompleted))
            {
                _bannerTitle.text = "TIME'S UP!";
                _bannerSub.text = r.IsNewRecord ? "New best score!" : "Juicy slicing!";
                fruit = "orange";
            }
            else
            {
                _bannerTitle.text = "GAME OVER";
                _bannerSub.text = r.IsNewRecord ? "New best score!" : "So close!";
            }

            bool bombEnd = r.EndedByBomb;
            _bannerFruitImg.sprite = bombEnd ? Res("FruitSlash/Art/Bombs/bomb_whole") : UIStyleHelper.Fruit(fruit);
            StopAllCoroutines();
            StartCoroutine(BannerRoutine(fruit, bombEnd));
        }

        private static Sprite Res(string path) => UIStyleHelper.Res(path);

        private IEnumerator BannerRoutine(string fruit, bool bomb)
        {
            _bannerFruitImg.enabled = true;
            _bannerFruit.localScale = Vector3.one;
            _bannerFruit.localRotation = Quaternion.identity;
            _bannerTitle.rectTransform.localScale = Vector3.zero;
            _bannerSub.rectTransform.localScale = Vector3.zero;

            UIAnim.MoveFrom(_bannerFruit, new Vector2(0f, 1100f), 0.45f, 0f, UIAnim.OutBounce);
            yield return Wait(0.5f);

            // Crack apart
            AudioManager.Instance?.PlayUi(bomb ? UiSound.Thud : UiSound.Crack);
            var fx = UIJuiceFX.Instance;
            if (fx != null)
            {
                Vector2 p = fx.ToLocal(_bannerFruit);
                if (!bomb)
                {
                    _bannerFruitImg.enabled = false;
                    fx.Tumble(UIStyleHelper.Fruit(fruit, "left"), p, 420f, new Vector2(-520f, 700f), 160f, 1.2f);
                    fx.Tumble(UIStyleHelper.Fruit(fruit, "right"), p, 420f, new Vector2(520f, 700f), -160f, 1.2f);
                }
                var def = GameDatabase.Instance.GetFruitById(fruit);
                fx.Burst(p, bomb ? UITheme.JuicyOrange : (def != null ? def.JuiceColor : UITheme.WatermelonRed), 26, 1300f);
            }
            if (bomb) UIAnim.Shake(_bannerFruit, 30f, 0.4f);

            UIAnim.PopIn(_bannerTitle.rectTransform, 0.5f);
            UIAnim.PopIn(_bannerSub.rectTransform, 0.4f, 0.18f);
        }

        // ---------------------------------------------------------------- results
        public void ShowResults(MatchResultData r)
        {
            _bannerRoot.SetActive(false);
            _resultsRoot.SetActive(true);

            bool challenge = r.Mode == GameModeType.Challenge;
            int totalLevels = GameDatabase.Instance.ChallengeLevels.Count;
            if (challenge)
            {
                _ribbonTitle.text = r.ChallengeCompleted
                    ? (r.ChallengeLevelIndex >= totalLevels ? "ALL LEVELS CLEAR!" : $"LEVEL {r.ChallengeLevelIndex} CLEAR!")
                    : $"LEVEL {r.ChallengeLevelIndex} FAILED";
                _ribbonImg.color = r.ChallengeCompleted ? UITheme.FreshLime : UITheme.JuicyOrange;
            }
            else
            {
                _ribbonTitle.text = r.IsNewRecord ? "NEW RECORD!" : "RESULTS";
                _ribbonImg.color = r.IsNewRecord ? UITheme.RarityLegendary : UITheme.WatermelonRed;
            }

            _starsRow.gameObject.SetActive(challenge);
            _trophy.gameObject.SetActive(false);
            bool showArt = !challenge && !r.IsNewRecord;
            _modeArt.gameObject.SetActive(showArt);
            if (showArt)
            {
                var modeCfg = GameDatabase.Instance.GetModeConfig(r.Mode);
                _modeArtImg.sprite = UIStyleHelper.Res(modeCfg != null ? modeCfg.CardArtPath : "FruitSlash/Art/Fruits/watermelon_whole");
                UIAnim.PopIn(_modeArt, 0.5f, 0.45f);
            }
            for (int i = 0; i < 3; i++)
            {
                _starImgs[i].sprite = UIStyleHelper.UISprite("ic_star_empty");
                _stars[i].localScale = Vector3.one;
            }

            int best = Mathf.Max(r.PreviousBestScore, r.FinalScore);
            _best.text = challenge ? $"Goal  {GameDatabase.Instance.GetChallengeLevel(r.ChallengeLevelIndex).TargetScore:N0}" : $"Best  {best:N0}";
            _statFruits.text = r.FruitsSliced.ToString("N0");
            _statCombo.text = r.HighestCombo > 0 ? $"x{r.HighestCombo}" : "-";
            _statAccuracy.text = $"{r.AccuracyPercent:0}%";
            _statTime.text = $"{r.TimeSurvivedSeconds:0}s";
            _score.text = "0";
            _coinsEarned.text = "+0";

            int total = SaveManager.Instance.Data.Coins;
            _walletShown = Mathf.Max(0, total - r.CoinsEarned);
            _walletText.text = _walletShown.ToString("N0");

            if (challenge && r.ChallengeCompleted)
            {
                _next.gameObject.SetActive(true);
                if (r.ChallengeLevelIndex < totalLevels)
                {
                    _next.ApplyStyle(UITheme.Lime);
                    _next.SetLabel($"NEXT LEVEL ({r.ChallengeLevelIndex + 1})");
                    _next.SetIcon(UIStyleHelper.UISprite("ic_play"));
                    _next.Breathing = true;
                    _nextAction = () => GameManager.Instance.StartNextChallenge();
                }
                else
                {
                    _next.ApplyStyle(UITheme.Sun);
                    _next.SetLabel("LEVEL MAP");
                    _next.SetIcon(UIStyleHelper.UISprite("ic_map"));
                    _next.Breathing = true;
                    _nextAction = () => GameManager.Instance.SetState(GameState.ChallengeSelect);
                }
                _retry.ApplyStyle(UITheme.Orange);
                _retry.Breathing = false;
            }
            else if (!challenge)
            {
                int nextLvl = GameManager.Instance != null ? GameManager.Instance.GetCurrentUnlockedChallengeLevel() : 1;
                _next.gameObject.SetActive(true);
                _next.ApplyStyle(UITheme.Violet);
                _next.SetLabel($"PLAY LEVEL {nextLvl}");
                _next.SetIcon(UIStyleHelper.UISprite("ic_play"));
                _next.Breathing = false;
                _nextAction = () => GameManager.Instance.StartCurrentChallengeLevel();

                _retry.ApplyStyle(UITheme.Lime);
                _retry.Breathing = true;
            }
            else
            {
                _next.gameObject.SetActive(false);
                _next.Breathing = false;
                _nextAction = null;

                _retry.ApplyStyle(UITheme.Lime);
                _retry.Breathing = true;
            }

            StopAllCoroutines();
            StartCoroutine(ResultsRoutine(r));
        }

        private IEnumerator ResultsRoutine(MatchResultData r)
        {
            UIAnim.MoveFrom(_card, new Vector2(0f, -1900f), 0.55f, 0f, t => UIAnim.OutBack(t, 1.3f));
            UIAnim.PopIn(_ribbon, 0.45f, 0.35f);
            yield return Wait(0.55f);

            // Score count-up
            float t = 0f;
            const float countTime = 0.8f;
            while (t < countTime)
            {
                t += Time.unscaledDeltaTime;
                float e = UIAnim.OutCubic(Mathf.Clamp01(t / countTime));
                _score.text = Mathf.RoundToInt(r.FinalScore * e).ToString("N0");
                yield return null;
            }
            _score.text = r.FinalScore.ToString("N0");
            UIAnim.Punch(_score.rectTransform, 0.2f, 0.3f);

            // Stars thud in one by one
            if (r.Mode == GameModeType.Challenge)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (i >= r.ChallengeStars) break;
                    _starImgs[i].sprite = UIStyleHelper.UISprite("ic_star");
                    StarThud(_stars[i]);
                    yield return Wait(0.32f);
                }
                if (r.ChallengeCompleted)
                {
                    UIJuiceFX.Instance?.Confetti(44);
                    AudioManager.Instance?.PlayUi(UiSound.Confetti);
                }
            }
            else if (r.IsNewRecord)
            {
                _trophy.gameObject.SetActive(true);
                UIAnim.MoveFrom(_trophy, new Vector2(0f, 900f), 0.55f, 0f, UIAnim.OutBounce);
                yield return Wait(0.5f);
                UIAnim.Shake(_card, 16f, 0.3f);
                UIJuiceFX.Instance?.Confetti(52);
                UIJuiceFX.Instance?.Sparkles(_trophy, UITheme.HeroYellow, 14, 160f);
                AudioManager.Instance?.PlayUi(UiSound.Confetti);
            }

            // Coins count up while flying into the wallet
            int earned = r.CoinsEarned;
            int coinsToFly = Mathf.Clamp(earned / 10, 4, 12);
            int perCoin = Mathf.Max(1, earned / coinsToFly);
            int startWallet = _walletShown;
            int arrived = 0;
            UIJuiceFX.Instance?.FlyCoins(_coinsRow, _walletIcon, coinsToFly, () =>
            {
                arrived++;
                _walletShown = arrived >= coinsToFly ? startWallet + earned : Mathf.Min(startWallet + earned, _walletShown + perCoin);
                if (_walletText != null) _walletText.text = _walletShown.ToString("N0");
                UIAnim.Punch(_wallet, 0.15f, 0.2f);
                AudioManager.Instance?.PlayUi(UiSound.Coin);
            });

            t = 0f;
            while (t < 0.9f)
            {
                t += Time.unscaledDeltaTime;
                _coinsEarned.text = "+" + Mathf.RoundToInt(earned * UIAnim.OutCubic(Mathf.Clamp01(t / 0.9f)));
                yield return null;
            }
            _coinsEarned.text = "+" + earned;
            if (UIJuiceFX.Instance == null) _walletText.text = (startWallet + earned).ToString("N0");
        }

        private void StarThud(RectTransform star)
        {
            AudioManager.Instance?.PlayUi(UiSound.Thud);
            UIAnim.Shake(_card, 22f, 0.28f);
            UIJuiceFX.Instance?.Sparkles(star, UITheme.HeroYellow, 10, 110f);
            if (UIAnim.ReducedMotion) return;
            UIAnim.Run(star, UIAnim.ChScale, 0.35f, t =>
            {
                float s = Mathf.Lerp(2.4f, 1f, UIAnim.OutBack(t, 1.4f));
                float squash = t > 0.35f ? Mathf.Sin((t - 0.35f) / 0.65f * Mathf.PI) * 0.2f : 0f;
                star.localScale = new Vector3(s * (1f + squash), s * (1f - squash), 1f);
            });
        }

        private static IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        public void HideAll()
        {
            StopAllCoroutines();
            if (_bannerRoot != null) _bannerRoot.SetActive(false);
            if (_resultsRoot != null) _resultsRoot.SetActive(false);
        }
    }
}
