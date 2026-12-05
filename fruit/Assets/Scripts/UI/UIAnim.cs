using System;
using System.Collections;
using System.Collections.Generic;
using FruitSlash.Persistence;
using UnityEngine;

namespace FruitSlash.UI
{
    /// <summary>
    /// Lightweight unscaled-time tween system for UI juice (works while the game is paused).
    /// Every motion helper respects the Reduced Motion setting by jumping to the end state.
    /// </summary>
    public static class UIAnim
    {
        private class Runner : MonoBehaviour { }

        private static Runner _runner;
        private static readonly Dictionary<(UnityEngine.Object, int), Coroutine> Channels = new Dictionary<(UnityEngine.Object, int), Coroutine>();

        public static bool ReducedMotion => SaveManager.Instance.Data.Settings.ReducedMotion;

        private static Runner Host
        {
            get
            {
                if (_runner == null)
                {
                    var go = new GameObject("UIAnimRunner") { hideFlags = HideFlags.HideInHierarchy };
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    _runner = go.AddComponent<Runner>();
                }
                return _runner;
            }
        }

        /// <summary>Runs step(t) for t in 0..1 over duration (unscaled). Owner destruction stops it safely.
        /// Tweens on the same owner + channel replace each other.</summary>
        public static Coroutine Run(UnityEngine.Object owner, int channel, float duration, Action<float> step, Action done = null, float delay = 0f)
        {
            var key = (owner, channel);
            if (owner != null && Channels.TryGetValue(key, out Coroutine running) && running != null)
            {
                Host.StopCoroutine(running);
            }

            Coroutine c = Host.StartCoroutine(Routine(owner, key, duration, step, done, delay));
            if (owner != null) Channels[key] = c;
            return c;
        }

        public static void Stop(UnityEngine.Object owner, int channel)
        {
            if (owner == null) return;
            var key = (owner, channel);
            if (Channels.TryGetValue(key, out Coroutine c) && c != null) Host.StopCoroutine(c);
            Channels.Remove(key);
        }

        public static Coroutine Delay(float seconds, Action done)
        {
            return Host.StartCoroutine(DelayRoutine(seconds, done));
        }

        private static IEnumerator DelayRoutine(float seconds, Action done)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            done?.Invoke();
        }

        private static IEnumerator Routine(UnityEngine.Object owner, (UnityEngine.Object, int) key, float duration, Action<float> step, Action done, float delay)
        {
            bool hasOwner = owner != null;
            float d = 0f;
            while (d < delay)
            {
                d += Time.unscaledDeltaTime;
                yield return null;
                if (hasOwner && owner == null) { Channels.Remove(key); yield break; }
            }

            float t = 0f;
            duration = Mathf.Max(0.0001f, duration);
            while (t < duration)
            {
                if (hasOwner && owner == null) { Channels.Remove(key); yield break; }
                step?.Invoke(Mathf.Clamp01(t / duration));
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            if (hasOwner && owner == null) { Channels.Remove(key); yield break; }
            step?.Invoke(1f);
            if (hasOwner) Channels.Remove(key);
            done?.Invoke();
        }

        // ---------------------------------------------------------------- easing
        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        public static float InCubic(float t) => t * t * t;
        public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;

        public static float OutBack(float t, float s = 1.70158f)
        {
            t -= 1f;
            return t * t * ((s + 1f) * t + s) + 1f;
        }

        public static float OutElastic(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float p = 0.35f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t - p / 4f) * (2f * Mathf.PI) / p) + 1f;
        }

        public static float OutBounce(float t)
        {
            const float n1 = 7.5625f;
            const float d1 = 2.75f;
            if (t < 1f / d1) return n1 * t * t;
            if (t < 2f / d1) { t -= 1.5f / d1; return n1 * t * t + 0.75f; }
            if (t < 2.5f / d1) { t -= 2.25f / d1; return n1 * t * t + 0.9375f; }
            t -= 2.625f / d1;
            return n1 * t * t + 0.984375f;
        }

        // ---------------------------------------------------------------- helpers
        public const int ChScale = 1;
        public const int ChMove = 2;
        public const int ChFade = 3;
        public const int ChRotate = 4;
        public const int ChShake = 5;
        public const int ChExtra = 6;

        /// <summary>Squash-and-stretch pop-in: X and Y scale inversely while overshooting.</summary>
        public static void PopIn(RectTransform rt, float duration = 0.42f, float delay = 0f, float targetScale = 1f, Action done = null)
        {
            if (rt == null) return;
            if (ReducedMotion)
            {
                rt.localScale = Vector3.one * targetScale;
                done?.Invoke();
                return;
            }

            rt.localScale = Vector3.zero;
            Run(rt, ChScale, duration, t =>
            {
                float s = OutBack(t, 2.2f) * targetScale;
                float squash = Mathf.Sin(t * Mathf.PI * 2.4f) * 0.16f * (1f - t);
                rt.localScale = new Vector3(s * (1f + squash), s * (1f - squash), 1f);
            }, done, delay);
        }

        public static void PopOut(RectTransform rt, float duration = 0.2f, Action done = null)
        {
            if (rt == null) return;
            if (ReducedMotion)
            {
                rt.localScale = Vector3.zero;
                done?.Invoke();
                return;
            }

            Vector3 start = rt.localScale;
            Run(rt, ChScale, duration, t =>
            {
                float s = 1f - InCubic(t);
                float stretch = Mathf.Sin(t * Mathf.PI) * 0.12f;
                rt.localScale = new Vector3(start.x * s * (1f - stretch), start.y * s * (1f + stretch), 1f);
            }, done);
        }

        /// <summary>Quick scale punch with squash, e.g. when a value changes.</summary>
        public static void Punch(RectTransform rt, float amount = 0.18f, float duration = 0.3f)
        {
            if (rt == null || ReducedMotion) return;
            Run(rt, ChScale, duration, t =>
            {
                float k = Mathf.Sin(t * Mathf.PI) * amount * (1f - t * 0.4f);
                rt.localScale = new Vector3(1f + k, 1f + k * 0.6f, 1f);
            });
        }

        public static void MoveFrom(RectTransform rt, Vector2 offset, float duration, float delay = 0f, Func<float, float> ease = null, Action done = null)
        {
            if (rt == null) return;
            Vector2 target = rt.anchoredPosition;
            if (ReducedMotion)
            {
                done?.Invoke();
                return;
            }

            ease = ease ?? (x => OutBack(x));
            rt.anchoredPosition = target + offset;
            Run(rt, ChMove, duration, t => rt.anchoredPosition = Vector2.LerpUnclamped(target + offset, target, ease(t)), done, delay);
        }

        public static void MoveTo(RectTransform rt, Vector2 target, float duration, Func<float, float> ease = null, Action done = null)
        {
            if (rt == null) return;
            if (ReducedMotion)
            {
                rt.anchoredPosition = target;
                done?.Invoke();
                return;
            }

            ease = ease ?? OutCubic;
            Vector2 start = rt.anchoredPosition;
            Run(rt, ChMove, duration, t => rt.anchoredPosition = Vector2.LerpUnclamped(start, target, ease(t)), done);
        }

        public static void Fade(CanvasGroup g, float to, float duration, float delay = 0f, Action done = null)
        {
            if (g == null) return;
            float from = g.alpha;
            Run(g, ChFade, duration, t => g.alpha = Mathf.Lerp(from, to, t), done, delay);
        }

        public static void Shake(RectTransform rt, float strength = 18f, float duration = 0.3f)
        {
            if (rt == null || ReducedMotion) return;
            Vector2 origin = rt.anchoredPosition;
            Run(rt, ChShake, duration, t =>
            {
                float falloff = 1f - t;
                float x = (Mathf.PerlinNoise(Time.unscaledTime * 40f, 0.3f) * 2f - 1f) * strength * falloff;
                float y = (Mathf.PerlinNoise(0.7f, Time.unscaledTime * 40f) * 2f - 1f) * strength * falloff;
                rt.anchoredPosition = origin + new Vector2(x, y);
                if (t >= 1f) rt.anchoredPosition = origin;
            });
        }
    }
}
