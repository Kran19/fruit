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
    /// Persistent 4-tab bottom bar for hub screens. The active tab rises into a glowing bubble;
    /// the Rewards gift bounces with a badge whenever something can be claimed.
    /// </summary>
    public class BottomNavView : MonoBehaviour
    {
        private class Tab
        {
            public GameState State;
            public RectTransform Root;
            public RectTransform Bubble;
            public RectTransform IconRt;
            public TextMeshProUGUI Label;
            public float Raise;
        }

        private GameObject _root;
        private readonly List<Tab> _tabs = new List<Tab>(4);
        private GameState _active = GameState.MainMenu;
        private RectTransform _rewardsBadge;
        private bool _hasClaimable;

        public void Build(RectTransform safe)
        {
            var bar = UIStyleHelper.Card(safe, "BottomNav", new Vector2(1000f, 150f), UITheme.Cream, 6f, true);
            bar.anchorMin = new Vector2(0.5f, 0f);
            bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.anchoredPosition = new Vector2(0f, 18f);
            _root = bar.gameObject;

            AddTab(bar, 0, "HOME", "ic_home", GameState.MainMenu);
            AddTab(bar, 1, "BLADES", "ic_blade", GameState.BladeShop);
            AddTab(bar, 2, "THEMES", "ic_palette", GameState.BackgroundShop);
            var rewards = AddTab(bar, 3, "REWARDS", "ic_gift", GameState.Rewards);

            var badge = UIStyleHelper.MakeImage(rewards.Root, "Badge", UIStyleHelper.Circle, UITheme.InkBrown);
            _rewardsBadge = badge.rectTransform;
            _rewardsBadge.anchoredPosition = new Vector2(46f, 52f);
            _rewardsBadge.sizeDelta = new Vector2(42f, 42f);
            var badgeFill = UIStyleHelper.MakeImage(_rewardsBadge, "Fill", UIStyleHelper.Circle, UITheme.WatermelonRed);
            UIStyleHelper.Fill(badgeFill.rectTransform, 5f);
            var bang = UIStyleHelper.MakeText(_rewardsBadge, "Bang", "!", 30, TextStyle.StickerSmall, Color.white);
            UIStyleHelper.Fill(bang.rectTransform);

            _root.SetActive(false);
        }

        private Tab AddTab(RectTransform bar, int index, string label, string icon, GameState state)
        {
            var root = UIStyleHelper.Rect(bar, "Tab_" + label);
            root.anchorMin = root.anchorMax = new Vector2((index + 0.5f) / 4f, 0.5f);
            root.sizeDelta = new Vector2(230f, 150f);

            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            var btn = root.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = hit;
            btn.onClick.AddListener(() =>
            {
                if (GameManager.Instance.CurrentState == state) return;
                AudioManager.Instance?.PlayUi(UiSound.Tab);
                GameManager.Instance.SetState(state);
            });

            var bubbleOutline = UIStyleHelper.MakeImage(root, "Bubble", UIStyleHelper.Circle, UITheme.InkBrown);
            var bubble = bubbleOutline.rectTransform;
            bubble.sizeDelta = new Vector2(140f, 140f);
            var bubbleFill = UIStyleHelper.MakeImage(bubble, "Fill", UIStyleHelper.Circle, Color.white);
            UIStyleHelper.Fill(bubbleFill.rectTransform, 7f);
            UIStyleHelper.AddGradient(bubbleFill, UITheme.HeroYellow, UITheme.HeroOrange);
            var glow = UIStyleHelper.MakeImage(bubble, "Glow", UIStyleHelper.UISprite("fx_sunburst"), new Color(1f, 0.95f, 0.6f, 0.75f));
            glow.rectTransform.sizeDelta = new Vector2(260f, 260f);
            glow.transform.SetAsFirstSibling();

            var ic = UIStyleHelper.MakeImage(root, "Icon", UIStyleHelper.UISprite(icon), Color.white, false, false, true);
            ic.rectTransform.sizeDelta = new Vector2(92f, 92f);

            var text = UIStyleHelper.MakeText(root, "Label", label, 26, TextStyle.Display, UITheme.MutedBrown);
            var trt = text.rectTransform;
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 0f);
            trt.pivot = new Vector2(0.5f, 0f);
            trt.sizeDelta = new Vector2(0f, 40f);
            trt.anchoredPosition = new Vector2(0f, 12f);

            var tab = new Tab { State = state, Root = root, Bubble = bubble, IconRt = ic.rectTransform, Label = text };
            _tabs.Add(tab);
            return tab;
        }

        public void Show(GameState active)
        {
            bool wasHidden = !_root.activeSelf;
            _root.SetActive(true);
            _active = active;
            RefreshBadge();
            if (wasHidden) UIAnim.MoveFrom((RectTransform)_root.transform, new Vector2(0f, -220f), 0.4f);
            for (int i = 0; i < _tabs.Count; i++)
            {
                bool on = _tabs[i].State == active;
                _tabs[i].Label.color = on ? UITheme.WatermelonRed : UITheme.MutedBrown;
                if (on && !UIAnim.ReducedMotion) UIAnim.PopIn(_tabs[i].Bubble, 0.4f);
            }
        }

        public void Hide()
        {
            _root.SetActive(false);
        }

        public void RefreshBadge()
        {
            var save = SaveManager.Instance;
            bool claimable = save.GetDailyState(DateTime.Now).CanClaimToday;
            if (!claimable)
            {
                var rewards = GameDatabase.Instance.Rewards;
                for (int i = 0; i < rewards.Count; i++)
                {
                    if (!save.IsRewardClaimed(rewards[i].Id) && save.Data.GetStatValue(rewards[i].StatType) >= rewards[i].TargetValue)
                    {
                        claimable = true;
                        break;
                    }
                }
            }
            _hasClaimable = claimable;
            if (_rewardsBadge != null) _rewardsBadge.gameObject.SetActive(claimable);
        }

        private void Update()
        {
            if (_root == null || !_root.activeSelf) return;
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            bool reduced = UIAnim.ReducedMotion;

            for (int i = 0; i < _tabs.Count; i++)
            {
                var tab = _tabs[i];
                bool on = tab.State == _active;
                tab.Raise = Mathf.Lerp(tab.Raise, on ? 1f : 0f, Mathf.Clamp01(dt * 12f));
                tab.Bubble.gameObject.SetActive(tab.Raise > 0.05f);
                tab.Bubble.anchoredPosition = new Vector2(0f, Mathf.Lerp(10f, 46f, tab.Raise));
                if (tab.Raise > 0.05f && !on) tab.Bubble.localScale = Vector3.one * tab.Raise;

                float bounce = 0f;
                if (i == 3 && _hasClaimable && !reduced) bounce = Mathf.Abs(Mathf.Sin(t * 4f)) * 14f;
                tab.IconRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(18f, 46f, tab.Raise) + bounce);
                float s = Mathf.Lerp(1f, 1.18f, tab.Raise);
                tab.IconRt.localScale = new Vector3(s, s, 1f);
                tab.Bubble.GetChild(0).Rotate(0f, 0f, reduced ? 0f : -20f * dt);
            }
        }
    }
}
