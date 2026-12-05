using System.Collections.Generic;
using FruitSlash.Core;
using TMPro;
using UnityEngine;

namespace FruitSlash.UI
{
    /// <summary>
    /// Pooled sticker-style floating text: "+12" on every slice, big squash-and-stretch combo
    /// callouts (NICE! ... LEGENDARY!), bomb and miss warnings. Positions are clamped away from
    /// screen edges and lifted above the slice point so they never cover incoming fruit.
    /// </summary>
    public class FloatingTextManager : MonoBehaviour
    {
        private class Popup
        {
            public RectTransform Rect;
            public TextMeshProUGUI Title;
            public TextMeshProUGUI Sub;
            public CanvasGroup Group;
            public float Age;
            public float Life;
            public Vector2 Start;
            public float Rise;
            public bool Big;
        }

        private RectTransform _layer;
        private Camera _camera;
        private readonly Stack<Popup> _pool = new Stack<Popup>(16);
        private readonly List<Popup> _active = new List<Popup>(16);

        public void Initialize(RectTransform layer, Camera cam)
        {
            _layer = layer;
            _camera = cam;
            for (int i = 0; i < 12; i++) _pool.Push(Create());

            GameEvents.OnFruitSliced += OnSliced;
            GameEvents.OnComboTriggered += OnCombo;
            GameEvents.OnBombSliced += OnBomb;
            GameEvents.OnFruitMissed += OnMiss;
        }

        private void OnDestroy()
        {
            GameEvents.OnFruitSliced -= OnSliced;
            GameEvents.OnComboTriggered -= OnCombo;
            GameEvents.OnBombSliced -= OnBomb;
            GameEvents.OnFruitMissed -= OnMiss;
        }

        private Popup Create()
        {
            var rt = UIStyleHelper.Rect(_layer, "Popup");
            rt.sizeDelta = new Vector2(620f, 200f);
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var title = UIStyleHelper.MakeText(rt, "Title", "", 60, TextStyle.Hero, Color.white);
            title.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            title.rectTransform.sizeDelta = new Vector2(620f, 110f);
            var sub = UIStyleHelper.MakeText(rt, "Sub", "", 34, TextStyle.Sticker, Color.white);
            sub.rectTransform.anchoredPosition = new Vector2(0f, -54f);
            sub.rectTransform.sizeDelta = new Vector2(620f, 50f);
            rt.gameObject.SetActive(false);
            return new Popup { Rect = rt, Title = title, Sub = sub, Group = group };
        }

        public void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                _active[i].Rect.gameObject.SetActive(false);
                _pool.Push(_active[i]);
            }
            _active.Clear();
        }

        private void OnSliced(FruitSlicedEventArgs a)
        {
            string label = a.IsBonus ? $"+{a.PointsAwarded} BONUS!" : $"+{a.PointsAwarded}";
            string sub = a.PowerUp != PowerUpType.None ? a.PowerUp.ToString().ToUpper() + "!" : "";
            Color c = Color.Lerp(a.JuiceColor, Color.white, 0.15f);
            Spawn(a.WorldPosition + new Vector2(0f, 0.45f), label, sub, Color.Lerp(c, Color.white, 0.55f), c, 54f, 0.8f, 120f, false);
        }

        private void OnCombo(ComboEventArgs a)
        {
            Spawn(a.CentroidWorldPos, a.Label, $"{a.FruitCount} FRUIT  +{a.BonusPoints}", Color.Lerp(a.TierColor, Color.white, 0.55f), a.TierColor, 88f, 1.3f, 140f, true);
        }

        private void OnBomb(Vector2 pos, BombRuleType rule)
        {
            string title = rule == BombRuleType.InstantGameOver ? "BOOM!" : "-10";
            Spawn(pos, title, rule == BombRuleType.InstantGameOver ? "" : "BOMB!", UITheme.HeroYellow, UITheme.WatermelonRed, 96f, 1.1f, 120f, true);
        }

        private void OnMiss(string id, Vector2 pos)
        {
            if (_camera == null) _camera = Camera.main;
            float halfH = _camera != null ? _camera.orthographicSize : 5.0f;
            float halfW = _camera != null ? halfH * _camera.aspect : 2.8f;
            float maxX = Mathf.Max(1.6f, halfW - 0.85f);
            float missY = -halfH + Mathf.Max(1.25f, halfH * 0.18f);
            Spawn(new Vector2(Mathf.Clamp(pos.x, -maxX, maxX), missY), "MISS!", "", Color.white, UITheme.WatermelonRed, 60f, 0.9f, 90f, false);
        }

        private void Spawn(Vector2 world, string title, string sub, Color top, Color bottom, float size, float life, float rise, bool big)
        {
            if (_layer == null) return;
            var p = _pool.Count > 0 ? _pool.Pop() : Create();
            Vector2 pos = WorldToLayer(world);
            Rect r = _layer.rect;
            pos.x = Mathf.Clamp(pos.x, r.xMin + 300f, r.xMax - 300f);
            pos.y = Mathf.Clamp(pos.y, r.yMin + 260f, r.yMax - 420f);

            p.Title.text = title;
            p.Title.fontSize = size;
            UIStyleHelper.GradientText(p.Title, top, bottom);
            p.Sub.text = sub;
            p.Sub.gameObject.SetActive(!string.IsNullOrEmpty(sub));
            p.Start = pos;
            p.Rect.anchoredPosition = pos;
            p.Age = 0f;
            p.Life = life;
            p.Rise = rise;
            p.Big = big;
            p.Group.alpha = 1f;
            p.Rect.localScale = Vector3.zero;
            p.Rect.SetAsLastSibling();
            p.Rect.gameObject.SetActive(true);
            _active.Add(p);
        }

        private Vector2 WorldToLayer(Vector2 world)
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return Vector2.zero;
            Vector3 vp = _camera.WorldToViewportPoint(new Vector3(world.x, world.y, 0f));
            Rect r = _layer.rect;
            return new Vector2((vp.x - 0.5f) * r.width, (vp.y - 0.5f) * r.height);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool reduced = UIAnim.ReducedMotion;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var p = _active[i];
                p.Age += dt;
                float t = p.Age / p.Life;
                if (t >= 1f)
                {
                    p.Rect.gameObject.SetActive(false);
                    _active.RemoveAt(i);
                    _pool.Push(p);
                    continue;
                }

                float sx, sy;
                if (reduced)
                {
                    sx = sy = 1f;
                }
                else
                {
                    float pop = Mathf.Clamp01(t / 0.25f);
                    float s = UIAnim.OutBack(pop, p.Big ? 2.6f : 1.8f);
                    float squash = Mathf.Sin(pop * Mathf.PI * 2.2f) * (p.Big ? 0.22f : 0.12f) * (1f - pop);
                    sx = s * (1f + squash);
                    sy = s * (1f - squash);
                }
                p.Rect.localScale = new Vector3(sx, sy, 1f);
                p.Rect.anchoredPosition = p.Start + new Vector2(0f, p.Rise * UIAnim.OutCubic(t));
                p.Group.alpha = t > 0.7f ? 1f - (t - 0.7f) / 0.3f : 1f;
            }
        }
    }
}
