using System.Collections.Generic;
using FruitSlash.Core;
using FruitSlash.Pooling;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Pooled animated floating score popups (+10, -10 BOMB!) and Juicy Neon Combo callouts
    /// (NICE! -> LEGENDARY!) with scale pop, bounce, glow, and edge-clamped layout to avoid blocking fruit.
    /// </summary>
    public class FloatingTextManager : MonoBehaviour
    {
        private class PopupItem : MonoBehaviour
        {
            public RectTransform Rect;
            public Text TitleText;
            public Text SubText;
            public Image GlowBackdrop;
            public CanvasGroup Group;
            public float Age;
            public float Lifetime;
            public Vector2 StartAnchoredPos;
            public float RiseDistance;
            public bool IsCombo;
        }

        private RectTransform _container;
        private Camera _worldCamera;
        private ObjectPool<PopupItem> _pool;
        private readonly List<PopupItem> _active = new List<PopupItem>(24);

        public void Initialize(RectTransform container, Camera worldCamera)
        {
            _container = container;
            _worldCamera = worldCamera;
            _pool = new ObjectPool<PopupItem>(CreatePopup, _container, 16);

            GameEvents.OnFruitSliced += HandleFruitSliced;
            GameEvents.OnComboTriggered += HandleComboTriggered;
            GameEvents.OnBombSliced += HandleBombSliced;
            GameEvents.OnFruitMissed += HandleFruitMissed;
        }

        private void OnDestroy()
        {
            GameEvents.OnFruitSliced -= HandleFruitSliced;
            GameEvents.OnComboTriggered -= HandleComboTriggered;
            GameEvents.OnBombSliced -= HandleBombSliced;
            GameEvents.OnFruitMissed -= HandleFruitMissed;
        }

        private PopupItem CreatePopup()
        {
            var go = new GameObject("FloatingPopup", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(_container, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(460f, 150f);

            var glow = UIStyleHelper.CreateImage(go.transform, "Glow", Resources.Load<Sprite>("FruitSlash/Art/VFX/vfx_glow"), Color.clear);
            var grt = glow.GetComponent<RectTransform>();
            grt.anchorMin = Vector2.zero;
            grt.anchorMax = Vector2.one;
            grt.offsetMin = new Vector2(-40f, -20f);
            grt.offsetMax = new Vector2(40f, 20f);

            var title = UIStyleHelper.CreateLabel(go.transform, "Title", "", 48, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
            var trt = title.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0.32f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            var sub = UIStyleHelper.CreateLabel(go.transform, "Sub", "", 30, UITheme.ElectricYellow, TextAnchor.MiddleCenter, FontStyle.Bold, true, true);
            var srt = sub.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(1f, 0.42f);
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;

            var item = go.AddComponent<PopupItem>();
            item.Rect = rt;
            item.TitleText = title;
            item.SubText = sub;
            item.GlowBackdrop = glow;
            item.Group = go.GetComponent<CanvasGroup>();
            item.Group.blocksRaycasts = false;
            item.Group.interactable = false;
            return item;
        }

        public void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                _pool.Release(_active[i]);
            _active.Clear();
        }

        private void HandleFruitSliced(FruitSlicedEventArgs args)
        {
            string label = args.IsBonus ? $"+{args.PointsAwarded} BONUS!" : $"+{args.PointsAwarded}";
            string sub = args.PowerUp != PowerUpType.None ? args.PowerUp.ToString().ToUpper() + "!" : "";
            Color col = args.IsBonus ? UITheme.ElectricYellow : Color.Lerp(args.JuiceColor, Color.white, 0.25f);
            Spawn(args.WorldPosition, label, sub, col, 46, 0.80f, 110f, false);
        }

        private void HandleComboTriggered(ComboEventArgs args)
        {
            string title = $"{args.FruitCount}x {args.Label}";
            string sub = $"+{args.BonusPoints} PTS  ({args.Multiplier:0.#}x)";
            Spawn(args.CentroidWorldPos, title, sub, args.TierColor, 58, 1.35f, 130f, true);
        }

        private void HandleBombSliced(Vector2 pos, BombRuleType rule)
        {
            string title = rule == BombRuleType.InstantGameOver ? "BOOM!" : "-10 BOMB!";
            Spawn(pos, title, "", UITheme.WatermelonRed, 62, 1.15f, 120f, true);
        }

        private void HandleFruitMissed(string fruitId, Vector2 pos)
        {
            Vector2 clampedWorld = new Vector2(Mathf.Clamp(pos.x, -1.8f, 1.8f), -3.8f);
            Spawn(clampedWorld, "MISSED!", "-1 LIFE", UITheme.WatermelonRed, 44, 0.95f, 80f, false);
        }

        private void Spawn(Vector2 worldPos, string title, string sub, Color color, int fontSize, float lifetime, float rise, bool isCombo)
        {
            if (_pool == null || _container == null) return;
            var item = _pool.Get();
            Vector2 anchored = WorldToCanvasAnchored(worldPos);
            // Clamp inside safe container bounds so callouts never clip off screen
            Vector2 half = _container.rect.size * 0.5f;
            anchored.x = Mathf.Clamp(anchored.x, -half.x + 210f, half.x - 210f);
            anchored.y = Mathf.Clamp(anchored.y, -half.y + 180f, half.y - 240f);

            item.StartAnchoredPos = anchored;
            item.Rect.anchoredPosition = anchored;
            item.TitleText.text = title;
            item.TitleText.fontSize = fontSize;
            item.TitleText.color = color;
            item.SubText.text = sub;
            item.SubText.gameObject.SetActive(!string.IsNullOrEmpty(sub));
            item.GlowBackdrop.color = isCombo ? new Color(color.r, color.g, color.b, 0.36f) : Color.clear;
            item.Age = 0f;
            item.Lifetime = lifetime;
            item.RiseDistance = rise;
            item.IsCombo = isCombo;
            item.Group.alpha = 1f;
            item.Rect.localScale = Vector3.one * 0.35f;
            _active.Add(item);
        }

        private Vector2 WorldToCanvasAnchored(Vector2 worldPos)
        {
            if (_worldCamera == null) _worldCamera = Camera.main;
            if (_worldCamera == null || _container == null) return Vector2.zero;
            Vector3 vp = _worldCamera.WorldToViewportPoint(new Vector3(worldPos.x, worldPos.y, 0f));
            Rect r = _container.rect;
            return new Vector2((vp.x - 0.5f) * r.width, (vp.y - 0.5f) * r.height);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var p = _active[i];
                p.Age += dt;
                if (p.Age >= p.Lifetime)
                {
                    _active.RemoveAt(i);
                    _pool.Release(p);
                    continue;
                }

                float t = p.Age / p.Lifetime;
                // Elastic pop-in
                float scale;
                if (t < 0.16f)
                {
                    float u = t / 0.16f;
                    scale = Mathf.Lerp(0.35f, p.IsCombo ? 1.22f : 1.12f, u);
                }
                else if (t < 0.30f)
                {
                    float u = (t - 0.16f) / 0.14f;
                    scale = Mathf.Lerp(p.IsCombo ? 1.22f : 1.12f, 1.0f, u);
                }
                else
                {
                    scale = 1.0f;
                }

                p.Rect.localScale = Vector3.one * scale;
                p.Rect.anchoredPosition = p.StartAnchoredPos + new Vector2(0f, p.RiseDistance * (1f - (1f - t) * (1f - t)));
                p.Group.alpha = t > 0.65f ? Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f) : 1f;
            }
        }
    }
}
