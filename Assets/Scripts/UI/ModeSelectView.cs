using System.Collections.Generic;
using FruitSlash.Core;
using FruitSlash.Data;
using FruitSlash.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    public class ModeSelectView : MonoBehaviour
    {
        private GameObject _root;
        private readonly Dictionary<GameModeType, Text> _bestLabels = new Dictionary<GameModeType, Text>();

        public void Build(Transform parent)
        {
            var rt = UIStyleHelper.CreatePanel(parent, "ModeSelectScreen", new Color(0.043f, 0.063f, 0.149f, 0.96f));
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _root = rt.gameObject;

            var title = UIStyleHelper.CreateLabel(rt, "Title", "SELECT MODE", 58, UITheme.ElectricYellow, TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
            var trt = title.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 1f);
            trt.anchorMax = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -92f);
            trt.sizeDelta = new Vector2(700f, 80f);

            var backBtn = UIStyleHelper.CreateGlossyButton(rt, "BackBtn", "BACK", UITheme.CardSurfaceLight, Color.white, 28,
                new Vector2(180f, 78f), () => GameManager.Instance.SetState(GameState.MainMenu), isBack: true);
            var brt = backBtn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 1f);
            brt.anchorMax = new Vector2(0f, 1f);
            brt.anchoredPosition = new Vector2(126f, -92f);

            var modes = GameDatabase.Instance.Modes;
            float startY = 470f;
            float stepY = 236f;

            for (int i = 0; i < modes.Count; i++)
            {
                var mode = modes[i];
                var card = UIStyleHelper.CreatePanel(rt, "Card_" + mode.ModeType, UITheme.CardSurface);
                card.sizeDelta = new Vector2(920f, 206f);
                card.anchoredPosition = new Vector2(0f, startY - i * stepY);

                // Accent left stripe
                var stripe = UIStyleHelper.CreatePanel(card, "Accent", mode.AccentColor);
                stripe.anchorMin = new Vector2(0f, 0.08f);
                stripe.anchorMax = new Vector2(0f, 0.92f);
                stripe.pivot = new Vector2(0f, 0.5f);
                stripe.anchoredPosition = new Vector2(18f, 0f);
                stripe.sizeDelta = new Vector2(22f, 0f);

                var mTitle = UIStyleHelper.CreateLabel(card, "Name", mode.DisplayName, 44, mode.AccentColor, TextAnchor.MiddleLeft, FontStyle.Bold, true, false);
                var mtrt = mTitle.GetComponent<RectTransform>();
                mtrt.anchorMin = new Vector2(0f, 0.52f);
                mtrt.anchorMax = new Vector2(0.72f, 0.94f);
                mtrt.offsetMin = new Vector2(64f, 0f);
                mtrt.offsetMax = Vector2.zero;

                var mSub = UIStyleHelper.CreateLabel(card, "Sub", mode.Subtitle, 25, UITheme.TextSecondary, TextAnchor.MiddleLeft, FontStyle.Normal, false, false);
                var msrt = mSub.GetComponent<RectTransform>();
                msrt.anchorMin = new Vector2(0f, 0.28f);
                msrt.anchorMax = new Vector2(0.72f, 0.56f);
                msrt.offsetMin = new Vector2(64f, 0f);
                msrt.offsetMax = Vector2.zero;

                var bestTxt = UIStyleHelper.CreateLabel(card, "Best", "BEST: 0", 26, UITheme.ElectricYellow, TextAnchor.MiddleLeft, FontStyle.Bold, false, false);
                var btrt = bestTxt.GetComponent<RectTransform>();
                btrt.anchorMin = new Vector2(0f, 0.06f);
                btrt.anchorMax = new Vector2(0.72f, 0.30f);
                btrt.offsetMin = new Vector2(64f, 0f);
                btrt.offsetMax = Vector2.zero;
                _bestLabels[mode.ModeType] = bestTxt;

                var modeType = mode.ModeType;
                var playBtn = UIStyleHelper.CreateGlossyButton(card, "PlayBtn", modeType == GameModeType.Challenge ? "LEVELS" : "PLAY",
                    mode.AccentColor, modeType == GameModeType.ExtremeSurvival ? UITheme.DeepNavy : Color.white, 32,
                    new Vector2(210f, 108f), () =>
                    {
                        if (modeType == GameModeType.Challenge)
                            GameManager.Instance.SetState(GameState.ChallengeSelect);
                        else
                            GameManager.Instance.StartGame(modeType);
                    });
                var pbrt = playBtn.GetComponent<RectTransform>();
                pbrt.anchorMin = new Vector2(1f, 0.5f);
                pbrt.anchorMax = new Vector2(1f, 0.5f);
                pbrt.anchoredPosition = new Vector2(-132f, 0f);
            }

            _root.SetActive(false);
        }

        public void Show()
        {
            _root.SetActive(true);
            var save = SaveManager.Instance.Data;
            foreach (var kv in _bestLabels)
            {
                if (kv.Key == GameModeType.Challenge)
                {
                    int completed = save.GetStatValue(RewardStatType.ChallengesCompleted);
                    kv.Value.text = $"COMPLETED: {completed} / {GameDatabase.Instance.ChallengeLevels.Count}";
                }
                else
                {
                    kv.Value.text = $"BEST RECORD: {save.GetBestScore(kv.Key):N0}";
                }
            }
        }

        public void Hide() => _root.SetActive(false);
    }
}
