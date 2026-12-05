using System;
using System.Collections.Generic;
using FruitSlash.Core;
using FruitSlash.Persistence;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Pooled screen-space UI particles: juice droplet bursts, fruit-piece confetti,
    /// coins that fly into a wallet, and sparkles. Counts scale with Graphics Quality and
    /// drop sharply with Reduced Motion.
    /// </summary>
    public class UIJuiceFX : MonoBehaviour
    {
        private enum Mode { Physics, FlyTo }

        private class Particle
        {
            public Image Image;
            public RectTransform Rect;
            public Mode Mode;
            public Vector2 Velocity;
            public float Angular;
            public float Gravity;
            public float Age;
            public float Life;
            public float StartScale;
            public float EndScale;
            public Color Color;
            public bool FadeOut;
            public Vector2 From;
            public Vector2 Control;
            public RectTransform Target;
            public Action OnArrive;
        }

        public static UIJuiceFX Instance { get; private set; }

        private RectTransform _layer;
        private readonly Stack<Particle> _pool = new Stack<Particle>(64);
        private readonly List<Particle> _active = new List<Particle>(96);
        private Sprite[] _confetti;
        private Sprite _drop;
        private Sprite _sparkle;
        private Sprite _coin;
        private Sprite _circle;

        public void Initialize(RectTransform layer)
        {
            Instance = this;
            _layer = layer;
            _drop = UIStyleHelper.UISprite("fx_drop");
            _sparkle = UIStyleHelper.UISprite("fx_sparkle");
            _coin = UIStyleHelper.UISprite("ic_coin");
            _circle = UIStyleHelper.Circle;
            _confetti = new[]
            {
                UIStyleHelper.UISprite("fx_confetti_melon"),
                UIStyleHelper.UISprite("fx_confetti_orange"),
                UIStyleHelper.UISprite("fx_confetti_kiwi"),
                UIStyleHelper.UISprite("fx_confetti_lemon"),
                UIStyleHelper.UISprite("fx_confetti_berry")
            };
            for (int i = 0; i < 40; i++) _pool.Push(Create());
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private Particle Create()
        {
            var img = UIStyleHelper.MakeImage(_layer, "P", null, Color.white, false, false, true);
            img.gameObject.SetActive(false);
            return new Particle { Image = img, Rect = img.rectTransform };
        }

        private static float QualityScale
        {
            get
            {
                var s = SaveManager.Instance.Data.Settings;
                float q = s.GraphicsQuality == (int)GraphicsQualityLevel.Low ? 0.45f : s.GraphicsQuality == (int)GraphicsQualityLevel.Medium ? 0.75f : 1f;
                return s.ReducedMotion ? q * 0.35f : q;
            }
        }

        private Particle Spawn(Sprite sprite, Vector2 pos, float size, Color color)
        {
            var p = _pool.Count > 0 ? _pool.Pop() : Create();
            p.Image.sprite = sprite;
            p.Image.color = color;
            p.Color = color;
            p.Rect.sizeDelta = new Vector2(size, size);
            p.Rect.anchoredPosition = pos;
            p.Rect.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
            p.Rect.localScale = Vector3.one;
            p.Rect.SetAsLastSibling();
            p.Image.gameObject.SetActive(true);
            p.Age = 0f;
            p.Target = null;
            p.OnArrive = null;
            p.FadeOut = true;
            _active.Add(p);
            return p;
        }

        public Vector2 ToLocal(RectTransform rt)
        {
            if (rt == null || _layer == null) return Vector2.zero;
            Vector3 world = rt.TransformPoint(rt.rect.center);
            return _layer.InverseTransformPoint(world);
        }

        public Vector2 ScreenToLocal(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screen, null, out Vector2 local);
            return local;
        }

        public void BurstAtScreen(Vector2 screenPos, Color color, int count = 12) => Burst(ScreenToLocal(screenPos), color, count);

        public void BurstAt(RectTransform rt, Color color, int count = 14, float speed = 900f) => Burst(ToLocal(rt), color, count, speed);

        /// <summary>Juice droplets spraying outward under gravity.</summary>
        public void Burst(Vector2 local, Color color, int count = 14, float speed = 900f)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt(count * QualityScale));
            for (int i = 0; i < n; i++)
            {
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                var p = Spawn(UnityEngine.Random.value < 0.7f ? _drop : _circle, local, UnityEngine.Random.Range(22f, 44f), color);
                p.Mode = Mode.Physics;
                p.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f + 0.45f) * UnityEngine.Random.Range(speed * 0.4f, speed);
                p.Angular = UnityEngine.Random.Range(-360f, 360f);
                p.Gravity = 2400f;
                p.Life = UnityEngine.Random.Range(0.45f, 0.8f);
                p.StartScale = 1f;
                p.EndScale = 0.3f;
            }
        }

        public void Sparkles(RectTransform at, Color color, int count = 10, float radius = 120f)
        {
            Vector2 c = ToLocal(at);
            int n = Mathf.Max(3, Mathf.RoundToInt(count * QualityScale));
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n + UnityEngine.Random.Range(-0.2f, 0.2f);
                var p = Spawn(_sparkle, c, UnityEngine.Random.Range(36f, 70f), color);
                p.Mode = Mode.Physics;
                p.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius * UnityEngine.Random.Range(2.2f, 3.6f);
                p.Angular = UnityEngine.Random.Range(-200f, 200f);
                p.Gravity = 0f;
                p.Life = UnityEngine.Random.Range(0.4f, 0.65f);
                p.StartScale = 1.2f;
                p.EndScale = 0f;
            }
        }

        /// <summary>Fruit-piece confetti raining from the top of the screen.</summary>
        public void Confetti(int count = 46)
        {
            Rect r = _layer.rect;
            int n = Mathf.Max(6, Mathf.RoundToInt(count * QualityScale));
            for (int i = 0; i < n; i++)
            {
                var sprite = _confetti[UnityEngine.Random.Range(0, _confetti.Length)];
                var start = new Vector2(UnityEngine.Random.Range(r.xMin, r.xMax), r.yMax + UnityEngine.Random.Range(20f, 400f));
                var p = Spawn(sprite, start, UnityEngine.Random.Range(48f, 84f), Color.white);
                p.Mode = Mode.Physics;
                p.Velocity = new Vector2(UnityEngine.Random.Range(-160f, 160f), UnityEngine.Random.Range(-500f, -150f));
                p.Angular = UnityEngine.Random.Range(-280f, 280f);
                p.Gravity = 700f;
                p.Life = UnityEngine.Random.Range(2.2f, 3.2f);
                p.StartScale = 1f;
                p.EndScale = 0.9f;
            }
        }

        /// <summary>Coins arc from one rect into another; onEachArrive fires per coin.</summary>
        public void FlyCoins(RectTransform from, RectTransform to, int count, Action onEachArrive)
        {
            if (from == null || to == null) return;
            Vector2 a = ToLocal(from);
            int n = Mathf.Clamp(count, 1, 14);
            for (int i = 0; i < n; i++)
            {
                var p = Spawn(_coin, a + UnityEngine.Random.insideUnitCircle * 40f, 64f, Color.white);
                p.Mode = Mode.FlyTo;
                p.From = p.Rect.anchoredPosition;
                p.Target = to;
                Vector2 b = ToLocal(to);
                p.Control = (p.From + b) * 0.5f + new Vector2(UnityEngine.Random.Range(-260f, 260f), UnityEngine.Random.Range(120f, 380f));
                p.Life = 0.55f + i * 0.06f;
                p.Age = -i * 0.05f;
                p.FadeOut = false;
                p.StartScale = 1f;
                p.EndScale = 0.7f;
                p.OnArrive = onEachArrive;
                p.Rect.localRotation = Quaternion.identity;
            }
        }

        /// <summary>A sprite (e.g. a fruit half) that tumbles away and fades.</summary>
        public void Tumble(Sprite sprite, Vector2 local, float size, Vector2 velocity, float angular, float life = 0.9f)
        {
            var p = Spawn(sprite, local, size, Color.white);
            p.Rect.localRotation = Quaternion.identity;
            p.Mode = Mode.Physics;
            p.Velocity = velocity;
            p.Angular = angular;
            p.Gravity = 2600f;
            p.Life = life;
            p.StartScale = 1f;
            p.EndScale = 0.85f;
        }

        public void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--) Release(i);
        }

        private void Release(int index)
        {
            var p = _active[index];
            _active.RemoveAt(index);
            p.Image.gameObject.SetActive(false);
            p.OnArrive = null;
            p.Target = null;
            _pool.Push(p);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var p = _active[i];
                p.Age += dt;
                if (p.Age < 0f)
                {
                    p.Image.enabled = false;
                    continue;
                }
                p.Image.enabled = true;

                float t = Mathf.Clamp01(p.Age / p.Life);
                if (p.Mode == Mode.Physics)
                {
                    p.Velocity.y -= p.Gravity * dt;
                    p.Rect.anchoredPosition += p.Velocity * dt;
                    p.Rect.Rotate(0f, 0f, p.Angular * dt);
                }
                else
                {
                    Vector2 b = p.Target != null ? ToLocal(p.Target) : p.From;
                    float e = UIAnim.InOutSine(t);
                    Vector2 q0 = Vector2.Lerp(p.From, p.Control, e);
                    Vector2 q1 = Vector2.Lerp(p.Control, b, e);
                    p.Rect.anchoredPosition = Vector2.Lerp(q0, q1, e);
                }

                p.Rect.localScale = Vector3.one * Mathf.Lerp(p.StartScale, p.EndScale, t);
                if (p.FadeOut)
                {
                    Color c = p.Color;
                    c.a *= t > 0.6f ? 1f - (t - 0.6f) / 0.4f : 1f;
                    p.Image.color = c;
                }

                if (t >= 1f)
                {
                    var cb = p.OnArrive;
                    Release(i);
                    cb?.Invoke();
                }
            }
        }
    }
}
