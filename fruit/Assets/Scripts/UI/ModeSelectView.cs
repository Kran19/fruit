using System.Collections.Generic;
using FruitSlash.Core;
using FruitSlash.Data;
using FruitSlash.Persistence;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>"All modes" list: cream cards with large fruit art, rules, best score and PLAY.</summary>
    public class ModeSelectView : MonoBehaviour
    {
        private GameObject _root;
        private readonly Dictionary<GameModeType, TextMeshProUGUI> _best = new Dictionary<GameModeType, TextMeshProUGUI>();
        private readonly List<RectTransform> _cards = new List<RectTransform>();

        public void Build(UIRoots roots)
        {
            var rt = UIStyleHelper.Stretch(roots.Safe, "ModeSelect");
            _root = rt.gameObject;

            var back = UIStyleHelper.IconButton(rt, "Back", UIStyleHelper.UISprite("ic_back"), UITheme.CreamBtn, 96f,
                () => GameManager.Instance.SetState(GameState.MainMenu), UiSound.Back);
            var brt = (RectTransform)back.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0f, 1f);
            brt.anchoredPosition = new Vector2(84f, -84f);
            back.IconImage.color = UITheme.InkBrown;

            var ribbon = UIStyleHelper.Ribbon(rt, "Header", "ALL MODES", UITheme.WatermelonRed, 680f);
            ribbon.anchorMin = ribbon.anchorMax = new Vector2(0.5f, 1f);
            ribbon.anchoredPosition = new Vector2(30f, -90f);

            var modes = GameDatabase.Instance.Modes;
            for (int i = 0; i < modes.Count; i++)
            {
                var mode = modes[i];
                var card = UIStyleHelper.Card(rt, "Mode_" + mode.ModeType, new Vector2(960f, 270f));
                card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
                card.anchoredPosition = new Vector2(0f, -330f - i * 300f);
                _cards.Add(card);

                var blob = UIStyleHelper.MakeImage(card, "Blob", UIStyleHelper.Circle, new Color(mode.AccentColor.r, mode.AccentColor.g, mode.AccentColor.b, 0.25f));
                blob.rectTransform.anchorMin = blob.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                blob.rectTransform.anchoredPosition = new Vector2(150f, 0f);
                blob.rectTransform.sizeDelta = new Vector2(230f, 230f);
                var art = UIStyleHelper.MakeImage(card, "Art", UIStyleHelper.Res(mode.CardArtPath), Color.white, false, false, true);
                art.rectTransform.anchorMin = art.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                art.rectTransform.anchoredPosition = new Vector2(150f, 6f);
                art.rectTransform.sizeDelta = new Vector2(250f, 250f);

                var title = UIStyleHelper.MakeText(card, "Title", mode.DisplayName, 56, TextStyle.Sticker, Color.white, TextAlignmentOptions.Left, true);
                UIStyleHelper.GradientText(title, Color.Lerp(mode.AccentColor, Color.white, 0.45f), mode.AccentColor);
                Anchor(title.rectTransform, 0.29f, 0.56f, 0.72f, 0.94f);

                var sub = UIStyleHelper.MakeText(card, "Sub", mode.Subtitle, 28, TextStyle.Body, UITheme.InkBrown, TextAlignmentOptions.Left, true);
                Anchor(sub.rectTransform, 0.29f, 0.3f, 0.72f, 0.58f);

                var best = UIStyleHelper.MakeText(card, "Best", "", 26, TextStyle.Display, UITheme.MutedBrown, TextAlignmentOptions.Left, true);
                Anchor(best.rectTransform, 0.29f, 0.08f, 0.72f, 0.32f);
                _best[mode.ModeType] = best;

                var type = mode.ModeType;
                var play = UIStyleHelper.MakeButton(card, "Play", type == GameModeType.Challenge ? "MAP" : "PLAY",
                    type == GameModeType.Challenge ? UITheme.Violet : UITheme.Lime, new Vector2(220f, 110f), () =>
                    {
                        if (type == GameModeType.Challenge) GameManager.Instance.SetState(GameState.ChallengeSelect);
                        else GameManager.Instance.StartGame(type);
                    }, new ButtonOptions { Sound = UiSound.Play, Burst = true });
                var prt = (RectTransform)play.transform;
                prt.anchorMin = prt.anchorMax = new Vector2(1f, 0.5f);
                prt.anchoredPosition = new Vector2(-140f, 4f);
            }

            _root.SetActive(false);
        }

        private static void Anchor(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public void Show()
        {
            _root.SetActive(true);
            var data = SaveManager.Instance.Data;
            foreach (var kv in _best)
            {
                kv.Value.text = kv.Key == GameModeType.Challenge
                    ? $"{data.GetStatValue(RewardStatType.ChallengesCompleted)} / {GameDatabase.Instance.ChallengeLevels.Count} levels cleared"
                    : $"Best  {data.GetBestScore(kv.Key):N0}";
            }
            for (int i = 0; i < _cards.Count; i++)
            {
                UIAnim.MoveFrom(_cards[i], new Vector2(i % 2 == 0 ? -1200f : 1200f, 0f), 0.5f, 0.05f + i * 0.06f);
            }
        }

        public void Hide() => _root.SetActive(false);
    }
}
