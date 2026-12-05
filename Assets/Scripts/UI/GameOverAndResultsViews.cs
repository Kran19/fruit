using System.Collections;
using FruitSlash.Core;
using FruitSlash.Data;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    public class GameOverAndResultsViews : MonoBehaviour
    {
        private GameObject _bannerRoot;
        private Text _bannerTitle;
        private Text _bannerSub;
        private RectTransform _bannerCard;

        private GameObject _resultsRoot;
        private Text _modeTitleText;
        private Text _finalScoreText;
        private Text _bestScoreText;
        private GameObject _newRecordBadge;
        private Text _statsSlicedText;
        private Text _statsComboText;
        private Text _statsAccuracyText;
        private Text _statsTimeText;
        private Text _coinsEarnedText;
        private GameObject _starsRow;
        private Image[] _starIcons = new Image[3];
        private GameObject _nextLevelBtnGo;

        private Sprite _starFull;
        private Sprite _starEmpty;

        public void Build(Transform parent)
        {
            _starFull = UIStyleHelper.LoadIcon("star");
            _starEmpty = UIStyleHelper.LoadIcon("star_empty");
            BuildBanner(parent);
            BuildResults(parent);
        }

        private void BuildBanner(Transform parent)
        {
            var overlay = UIStyleHelper.CreatePanel(parent, "GameOverBanner", UITheme.OverlayScrim);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = Vector2.zero;
            overlay.offsetMax = Vector2.zero;
            _bannerRoot = overlay.gameObject;

            _bannerCard = UIStyleHelper.CreatePanel(overlay, "BannerCard", UITheme.CardSurface);
            _bannerCard.sizeDelta = new Vector2(820f, 340f);

            _bannerTitle = UIStyleHelper.CreateLabel(_bannerCard, "Title", "GAME OVER!", 78, UITheme.WatermelonRed, TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
            _bannerTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 40f);
            _bannerTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 120f);

            _bannerSub = UIStyleHelper.CreateLabel(_bannerCard, "Sub", "CALCULATING RESULTS...", 30, UITheme.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Bold, false, false);
            _bannerSub.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -72f);
            _bannerSub.GetComponent<RectTransform>().sizeDelta = new Vector2(720f, 60f);

            _bannerRoot.SetActive(false);
        }

        private void BuildResults(Transform parent)
        {
            var overlay = UIStyleHelper.CreatePanel(parent, "ResultsScreen", new Color(0.035f, 0.050f, 0.130f, 0.96f));
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = Vector2.zero;
            overlay.offsetMax = Vector2.zero;
            _resultsRoot = overlay.gameObject;

            var card = UIStyleHelper.CreatePanel(overlay, "ResultsCard", UITheme.CardSurface);
            card.sizeDelta = new Vector2(900f, 1340f);

            _modeTitleText = UIStyleHelper.CreateLabel(card, "ModeHeader", "CLASSIC RESULTS", 44, UITheme.CyberCyan, TextAnchor.MiddleCenter, FontStyle.Bold, true, false);
            _modeTitleText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 580f);
            _modeTitleText.GetComponent<RectTransform>().sizeDelta = new Vector2(800f, 64f);

            // NEW RECORD CELEBRATION BADGE
            var nrPill = UIStyleHelper.CreatePanel(card, "NewRecordBadge", UITheme.ElectricYellow, UIStyleHelper.PillSprite);
            nrPill.anchoredPosition = new Vector2(0f, 505f);
            nrPill.sizeDelta = new Vector2(460f, 66f);
            var nrTxt = UIStyleHelper.CreateLabel(nrPill, "NRTxt", "★  NEW HIGH SCORE!  ★", 30, UITheme.DeepNavy, TextAnchor.MiddleCenter, FontStyle.Bold, false, false);
            nrTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 60f);
            _newRecordBadge = nrPill.gameObject;

            // Challenge Stars Row
            var starsGo = new GameObject("StarsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            starsGo.transform.SetParent(card, false);
            var srt = starsGo.GetComponent<RectTransform>();
            srt.anchoredPosition = new Vector2(0f, 505f);
            srt.sizeDelta = new Vector2(360f, 96f);
            var hlg = starsGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 24f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            for (int i = 0; i < 3; i++)
            {
                var st = UIStyleHelper.CreateImage(starsGo.transform, "Star_" + i, _starEmpty, Color.white);
                st.GetComponent<RectTransform>().sizeDelta = new Vector2(88f, 88f);
                _starIcons[i] = st;
            }
            _starsRow = starsGo;

            // Final Score Hero Number
            var scoreLbl = UIStyleHelper.CreateLabel(card, "ScoreLbl", "FINAL SCORE", 28, UITheme.TextSecondary, TextAnchor.MiddleCenter, FontStyle.Bold, false, false);
            scoreLbl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 415f);
            scoreLbl.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 44f);

            _finalScoreText = UIStyleHelper.CreateLabel(card, "FinalScore", "0", 122, UITheme.ElectricYellow, TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
            _finalScoreText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 322f);
            _finalScoreText.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 140f);

            _bestScoreText = UIStyleHelper.CreateLabel(card, "BestScore", "BEST RECORD: 0", 32, UITheme.FreshLime, TextAnchor.MiddleCenter, FontStyle.Bold, false, false);
            _bestScoreText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 224f);
            _bestScoreText.GetComponent<RectTransform>().sizeDelta = new Vector2(680f, 50f);

            // 2x2 Stats Grid
            _statsSlicedText = CreateStatBox(card, "FRUITS SLICED", new Vector2(-210f, 70f), UITheme.WatermelonRed);
            _statsComboText = CreateStatBox(card, "HIGHEST COMBO", new Vector2(210f, 70f), UITheme.JuicyOrange);
            _statsAccuracyText = CreateStatBox(card, "ACCURACY", new Vector2(-210f, -108f), UITheme.FreshLime);
            _statsTimeText = CreateStatBox(card, "TIME SURVIVED", new Vector2(210f, -108f), UITheme.CyberCyan);

            // Coins Earned Pill
            var coinPanel = UIStyleHelper.CreatePanel(card, "CoinsEarnedPanel", UITheme.CardSurfaceLight, UIStyleHelper.PillSprite);
            coinPanel.anchoredPosition = new Vector2(0f, -278f);
            coinPanel.sizeDelta = new Vector2(620f, 108f);

            var coinIc = UIStyleHelper.CreateImage(coinPanel, "CoinIcon", UIStyleHelper.LoadIcon("coin"), Color.white);
            var cirt = coinIc.GetComponent<RectTransform>();
            cirt.anchorMin = new Vector2(0f, 0.5f);
            cirt.anchorMax = new Vector2(0f, 0.5f);
            cirt.anchoredPosition = new Vector2(68f, 0f);
            cirt.sizeDelta = new Vector2(72f, 72f);

            _coinsEarnedText = UIStyleHelper.CreateLabel(coinPanel, "CoinsTxt", "+0 COINS EARNED", 38, UITheme.ElectricYellow, TextAnchor.MiddleCenter, FontStyle.Bold, true, false);
            var ctrt = _coinsEarnedText.GetComponent<RectTransform>();
            ctrt.anchorMin = Vector2.zero;
            ctrt.anchorMax = Vector2.one;
            ctrt.offsetMin = new Vector2(90f, 0f);
            ctrt.offsetMax = new Vector2(-24f, 0f);

            // Action Buttons
            var nextBtn = UIStyleHelper.CreateGlossyButton(card, "NextLevelBtn", "NEXT CHALLENGE", UITheme.CyberCyan, UITheme.DeepNavy, 36,
                new Vector2(740f, 108f), () => GameManager.Instance.StartNextChallenge());
            nextBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -415f);
            _nextLevelBtnGo = nextBtn.gameObject;

            var retryBtn = UIStyleHelper.CreateGlossyButton(card, "RetryBtn", "RETRY", UITheme.FreshLime, UITheme.DeepNavy, 40,
                new Vector2(360f, 122f), () => GameManager.Instance.RetryCurrentMode(), breathing: true, icon: UIStyleHelper.LoadIcon("retry"));
            retryBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-195f, -558f);

            var homeBtn = UIStyleHelper.CreateGlossyButton(card, "HomeBtn", "HOME", UITheme.CardSurfaceLight, Color.white, 38,
                new Vector2(360f, 122f), () => GameManager.Instance.ReturnToMainMenu(), isBack: true, icon: UIStyleHelper.LoadIcon("home"));
            homeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(195f, -558f);

            _resultsRoot.SetActive(false);
        }

        private Text CreateStatBox(Transform parent, string label, Vector2 pos, Color accent)
        {
            var box = UIStyleHelper.CreatePanel(parent, "Stat_" + label, UITheme.DeepNavy);
            box.anchoredPosition = pos;
            box.sizeDelta = new Vector2(392f, 152f);

            var lbl = UIStyleHelper.CreateLabel(box, "Lbl", label, 22, UITheme.TextSecondary, TextAnchor.UpperCenter, FontStyle.Bold, false, false);
            var lrt = lbl.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0f, 0.56f);
            lrt.anchorMax = new Vector2(1f, 0.90f);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            var val = UIStyleHelper.CreateLabel(box, "Val", "0", 52, accent, TextAnchor.LowerCenter, FontStyle.Bold, true, false);
            var vrt = val.GetComponent<RectTransform>();
            vrt.anchorMin = new Vector2(0f, 0.12f);
            vrt.anchorMax = new Vector2(1f, 0.68f);
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = Vector2.zero;
            return val;
        }

        public void ShowBanner(MatchResultData result)
        {
            _bannerRoot.SetActive(true);
            _resultsRoot.SetActive(false);

            if (result.Mode == GameModeType.Challenge && result.ChallengeCompleted)
            {
                _bannerTitle.text = "LEVEL COMPLETE!";
                _bannerTitle.color = UITheme.FreshLime;
                _bannerSub.text = $"{result.ChallengeStars} STARS EARNED!";
            }
            else if (result.EndedByBomb)
            {
                _bannerTitle.text = "BOOM!";
                _bannerTitle.color = UITheme.WatermelonRed;
                _bannerSub.text = "YOU SLICED A BOMB!";
            }
            else if (result.Mode == GameModeType.Arcade || result.Mode == GameModeType.Zen)
            {
                _bannerTitle.text = "TIME'S UP!";
                _bannerTitle.color = UITheme.ElectricYellow;
                _bannerSub.text = "GREAT SLICING!";
            }
            else
            {
                _bannerTitle.text = "GAME OVER";
                _bannerTitle.color = UITheme.WatermelonRed;
                _bannerSub.text = "TALLYING YOUR SCORE...";
            }

            StopAllCoroutines();
            StartCoroutine(BannerPopRoutine());
        }

        public void ShowResults(MatchResultData result)
        {
            _bannerRoot.SetActive(false);
            _resultsRoot.SetActive(true);

            bool isChallenge = result.Mode == GameModeType.Challenge;
            _modeTitleText.text = isChallenge
                ? $"CHALLENGE LVL {result.ChallengeLevelIndex} • {(result.ChallengeCompleted ? "CLEARED!" : "TRY AGAIN")}"
                : $"{result.Mode.ToString().ToUpper()} RESULTS";

            _newRecordBadge.SetActive(result.IsNewRecord);
            _starsRow.SetActive(isChallenge);
            if (isChallenge)
            {
                for (int i = 0; i < 3; i++)
                    _starIcons[i].sprite = i < result.ChallengeStars ? _starFull : _starEmpty;
            }

            int best = Mathf.Max(result.PreviousBestScore, result.FinalScore);
            _bestScoreText.text = $"BEST RECORD: {best:N0}";
            _statsSlicedText.text = result.FruitsSliced.ToString("N0");
            _statsComboText.text = result.HighestCombo > 0 ? $"{result.HighestCombo}x" : "-";
            _statsAccuracyText.text = $"{result.AccuracyPercent:0}%";
            _statsTimeText.text = $"{result.TimeSurvivedSeconds:0.0}s";

            bool hasNextChallenge = isChallenge && result.ChallengeCompleted &&
                                    result.ChallengeLevelIndex < GameDatabase.Instance.ChallengeLevels.Count;
            _nextLevelBtnGo.SetActive(hasNextChallenge);

            StopAllCoroutines();
            StartCoroutine(ScoreCountUpRoutine(result));
        }

        public void HideAll()
        {
            StopAllCoroutines();
            _bannerRoot.SetActive(false);
            _resultsRoot.SetActive(false);
        }

        private IEnumerator BannerPopRoutine()
        {
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 0.35f);
                float s = u < 0.65f ? Mathf.Lerp(0.4f, 1.12f, u / 0.65f) : Mathf.Lerp(1.12f, 1f, (u - 0.65f) / 0.35f);
                _bannerCard.localScale = Vector3.one * s;
                yield return null;
            }
            _bannerCard.localScale = Vector3.one;
        }

        private IEnumerator ScoreCountUpRoutine(MatchResultData result)
        {
            float elapsed = 0f;
            float dur = 0.85f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / dur), 3f);
                _finalScoreText.text = Mathf.RoundToInt(result.FinalScore * t).ToString("N0");
                _coinsEarnedText.text = $"+{Mathf.RoundToInt(result.CoinsEarned * t)} COINS EARNED";
                yield return null;
            }

            _finalScoreText.text = result.FinalScore.ToString("N0");
            _coinsEarnedText.text = $"+{result.CoinsEarned} COINS EARNED";

            // Gentle celebration pulse on New Record badge
            while (result.IsNewRecord && _resultsRoot.activeSelf)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.06f;
                _newRecordBadge.transform.localScale = Vector3.one * s;
                yield return null;
            }
        }
    }
}
