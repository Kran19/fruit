using System.Collections.Generic;
using FruitSlash.Core;
using FruitSlash.Persistence;
using FruitSlash.Pooling;
using UnityEngine;

namespace FruitSlash.VFX
{
    /// <summary>
    /// Pooled juice droplets, background splash decals, crisp cut impact flashes,
    /// bomb explosion shockwaves, and ambient neon particles with quality-tier throttling.
    /// </summary>
    public class FruitVFXController : MonoBehaviour
    {
        private class SplashDecalItem : MonoBehaviour
        {
            public SpriteRenderer Renderer;
            public float Age;
            public float Lifetime;
            public Color BaseColor;
            public float TargetScale;
        }

        private class FlashEffectItem : MonoBehaviour
        {
            public SpriteRenderer FlashRenderer;
            public SpriteRenderer RingRenderer;
            public float Age;
            public float Lifetime;
            public Color BaseColor;
            public float MaxScale;
        }

        private ObjectPool<SplashDecalItem> _splashPool;
        private ObjectPool<FlashEffectItem> _flashPool;
        private readonly List<SplashDecalItem> _activeSplashes = new List<SplashDecalItem>(24);
        private readonly List<FlashEffectItem> _activeFlashes = new List<FlashEffectItem>(16);

        private ParticleSystem _juiceParticleSystem;
        private ParticleSystem _explosionParticleSystem;
        private ParticleSystem _ambientParticleSystem;

        private Sprite[] _splashSprites;
        private Sprite _flashSprite;
        private Sprite _ringSprite;

        private void Awake()
        {
            _splashSprites = new[]
            {
                Resources.Load<Sprite>("FruitSlash/Art/VFX/vfx_splash_1"),
                Resources.Load<Sprite>("FruitSlash/Art/VFX/vfx_splash_2"),
                Resources.Load<Sprite>("FruitSlash/Art/VFX/vfx_splash_3")
            };
            _flashSprite = Resources.Load<Sprite>("FruitSlash/Art/VFX/vfx_flash");
            _ringSprite = Resources.Load<Sprite>("FruitSlash/Art/VFX/vfx_ring");

            var splashRoot = new GameObject("SplashPool").transform;
            splashRoot.SetParent(transform, false);
            _splashPool = new ObjectPool<SplashDecalItem>(CreateSplashItem, splashRoot, 16);

            var flashRoot = new GameObject("FlashPool").transform;
            flashRoot.SetParent(transform, false);
            _flashPool = new ObjectPool<FlashEffectItem>(CreateFlashItem, flashRoot, 12);

            SetupJuiceParticles();
            SetupExplosionParticles();
            SetupAmbientParticles();
        }

        private SplashDecalItem CreateSplashItem()
        {
            var go = new GameObject("SplashDecal");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 1; // Behind fruits, above background
            var item = go.AddComponent<SplashDecalItem>();
            item.Renderer = sr;
            return item;
        }

        private FlashEffectItem CreateFlashItem()
        {
            var go = new GameObject("ImpactFlash");
            var flashSr = go.AddComponent<SpriteRenderer>();
            flashSr.sprite = _flashSprite;
            flashSr.sortingOrder = 30;

            var ringGo = new GameObject("ShockwaveRing");
            ringGo.transform.SetParent(go.transform, false);
            var ringSr = ringGo.AddComponent<SpriteRenderer>();
            ringSr.sprite = _ringSprite;
            ringSr.sortingOrder = 29;

            var item = go.AddComponent<FlashEffectItem>();
            item.FlashRenderer = flashSr;
            item.RingRenderer = ringSr;
            return item;
        }

        private void SetupJuiceParticles()
        {
            var go = new GameObject("JuiceDropletsPS");
            go.transform.SetParent(transform, false);
            _juiceParticleSystem = go.AddComponent<ParticleSystem>();
            var main = _juiceParticleSystem.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 8.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.34f);
            main.gravityModifier = 1.65f;
            main.maxParticles = 240;

            var emission = _juiceParticleSystem.emission;
            emission.enabled = false;

            var sizeLife = _juiceParticleSystem.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f));

            var rend = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = Resources.Load<Texture2D>("FruitSlash/Art/VFX/vfx_droplet");
            rend.sharedMaterial = mat;
            rend.sortingOrder = 22;
        }

        private void SetupExplosionParticles()
        {
            var go = new GameObject("BombExplosionPS");
            go.transform.SetParent(transform, false);
            _explosionParticleSystem = go.AddComponent<ParticleSystem>();
            var main = _explosionParticleSystem.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.80f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 11.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.72f);
            main.maxParticles = 140;

            var emission = _explosionParticleSystem.emission;
            emission.enabled = false;

            var colLife = _explosionParticleSystem.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.96f, 0.65f), 0f),
                    new GradientColorKey(new Color(1f, 0.38f, 0.08f), 0.45f),
                    new GradientColorKey(new Color(0.22f, 0.16f, 0.24f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.85f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
            colLife.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = Resources.Load<Texture2D>("FruitSlash/Art/VFX/vfx_glow");
            rend.sharedMaterial = mat;
            rend.sortingOrder = 40;
        }

        private void SetupAmbientParticles()
        {
            var go = new GameObject("AmbientNeonParticles");
            go.transform.SetParent(transform, false);
            _ambientParticleSystem = go.AddComponent<ParticleSystem>();
            var main = _ambientParticleSystem.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6.5f, 10.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.28f);
            main.startColor = new Color(0.70f, 0.98f, 1f, 0.22f);
            main.maxParticles = 28;

            var emission = _ambientParticleSystem.emission;
            emission.rateOverTime = 3.2f;

            var shape = _ambientParticleSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(11f, 16f, 0.1f);

            var vel = _ambientParticleSystem.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            vel.y = new ParticleSystem.MinMaxCurve(0.12f, 0.30f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            var colLife = _ambientParticleSystem.colorOverLifetime;
            colLife.enabled = true;
            var alphaGrad = new Gradient();
            alphaGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.9f, 0.32f),
                    new GradientAlphaKey(0.9f, 0.68f),
                    new GradientAlphaKey(0f, 1f)
                });
            colLife.color = alphaGrad;

            var sizeLife = _ambientParticleSystem.sizeOverLifetime;
            sizeLife.enabled = true;
            var sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.45f),
                new Keyframe(0.5f, 1.0f),
                new Keyframe(1f, 0.45f));
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = Resources.Load<Texture2D>("FruitSlash/Art/VFX/vfx_glow");
            rend.sharedMaterial = mat;
            rend.sortingOrder = 0;
        }

        public void SetAmbientThemeColor(Color c)
        {
            if (_ambientParticleSystem == null) return;
            var main = _ambientParticleSystem.main;
            main.startColor = c;
        }

        public void ApplyReducedMotion(bool reduced)
        {
            if (_ambientParticleSystem == null) return;
            if (reduced)
            {
                _ambientParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            else if (!_ambientParticleSystem.isPlaying)
            {
                _ambientParticleSystem.Play();
            }
        }

        public void PlayFruitSliceVFX(Vector2 worldPos, Vector2 sliceDir, Color juiceColor, bool isBonus = false)
        {
            var quality = (GraphicsQualityLevel)SaveManager.Instance.Data.Settings.GraphicsQuality;

            // 1. Pooled Juice Droplet Particles (scaled to device quality)
            int dropletCount = quality == GraphicsQualityLevel.Low ? 7 : (quality == GraphicsQualityLevel.Medium ? 13 : 20);
            if (isBonus) dropletCount += 6;

            var emitParams = new ParticleSystem.EmitParams
            {
                position = new Vector3(worldPos.x, worldPos.y, -0.1f),
                startColor = juiceColor
            };

            Vector2 dirNorm = sliceDir.sqrMagnitude > 0.001f ? sliceDir.normalized : Vector2.right;
            for (int i = 0; i < dropletCount; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 vel = radial * Random.Range(2.2f, 7.2f) + dirNorm * Random.Range(1.0f, 3.8f);
                emitParams.velocity = new Vector3(vel.x, vel.y, 0f);
                emitParams.startSize = Random.Range(0.11f, 0.30f);
                _juiceParticleSystem.Emit(emitParams, 1);
            }

            // 2. Pooled Splash Decal on Background (capped to prevent overdraw on low-end devices)
            int maxSplashes = quality == GraphicsQualityLevel.Low ? 6 : (quality == GraphicsQualityLevel.Medium ? 12 : 20);
            if (_activeSplashes.Count >= maxSplashes)
            {
                ReleaseSplashAt(0);
            }
            SpawnSplashDecal(worldPos, juiceColor);

            // 3. Crisp Impact Flash & Expanding Shockwave Ring
            SpawnImpactFlash(worldPos, sliceDir, isBonus ? new Color(1f, 0.92f, 0.2f) : juiceColor, isBonus ? 1.85f : 1.35f, 0.24f);
        }

        public void PlayBombExplosionVFX(Vector2 worldPos)
        {
            var quality = (GraphicsQualityLevel)SaveManager.Instance.Data.Settings.GraphicsQuality;
            int count = quality == GraphicsQualityLevel.Low ? 22 : (quality == GraphicsQualityLevel.Medium ? 38 : 56);

            var emitParams = new ParticleSystem.EmitParams
            {
                position = new Vector3(worldPos.x, worldPos.y, -0.2f)
            };

            for (int i = 0; i < count; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float speed = Random.Range(3.0f, 11.5f);
                emitParams.velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed, 0f);
                emitParams.startSize = Random.Range(0.30f, 0.85f);
                _explosionParticleSystem.Emit(emitParams, 1);
            }

            SpawnImpactFlash(worldPos, Vector2.right, new Color(1f, 0.32f, 0.14f), 3.4f, 0.42f);
        }

        public void ClearAll()
        {
            for (int i = _activeSplashes.Count - 1; i >= 0; i--)
                _splashPool.Release(_activeSplashes[i]);
            _activeSplashes.Clear();

            for (int i = _activeFlashes.Count - 1; i >= 0; i--)
                _flashPool.Release(_activeFlashes[i]);
            _activeFlashes.Clear();

            if (_juiceParticleSystem != null) _juiceParticleSystem.Clear();
            if (_explosionParticleSystem != null) _explosionParticleSystem.Clear();
        }

        private void SpawnSplashDecal(Vector2 worldPos, Color juiceColor)
        {
            var item = _splashPool.Get();
            item.transform.position = new Vector3(worldPos.x, worldPos.y, 0.2f);
            item.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            item.TargetScale = Random.Range(0.85f, 1.35f);
            item.transform.localScale = Vector3.one * 0.2f;
            item.Age = 0f;
            item.Lifetime = 3.2f;
            item.BaseColor = new Color(juiceColor.r, juiceColor.g, juiceColor.b, 0.48f);
            if (_splashSprites != null && _splashSprites.Length > 0)
            {
                item.Renderer.sprite = _splashSprites[Random.Range(0, _splashSprites.Length)];
            }
            item.Renderer.color = item.BaseColor;
            _activeSplashes.Add(item);
        }

        private void SpawnImpactFlash(Vector2 worldPos, Vector2 sliceDir, Color color, float maxScale, float lifetime)
        {
            var item = _flashPool.Get();
            item.transform.position = new Vector3(worldPos.x, worldPos.y, -0.15f);
            item.transform.rotation = Quaternion.Euler(0f, 0f, MathUtils.CalculateCutAngleDegrees(sliceDir));
            item.transform.localScale = Vector3.one * 0.3f;
            item.Age = 0f;
            item.Lifetime = lifetime;
            item.BaseColor = color;
            item.MaxScale = maxScale;
            item.FlashRenderer.color = Color.white;
            item.RingRenderer.color = color;
            _activeFlashes.Add(item);
        }

        private void ReleaseSplashAt(int index)
        {
            var item = _activeSplashes[index];
            _activeSplashes.RemoveAt(index);
            _splashPool.Release(item);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Update splash decals
            for (int i = _activeSplashes.Count - 1; i >= 0; i--)
            {
                var s = _activeSplashes[i];
                s.Age += dt;
                if (s.Age >= s.Lifetime)
                {
                    ReleaseSplashAt(i);
                    continue;
                }

                float popT = Mathf.Clamp01(s.Age / 0.10f);
                float scale = Mathf.Lerp(0.25f, s.TargetScale, 1f - (1f - popT) * (1f - popT));
                s.transform.localScale = Vector3.one * scale;

                float fadeT = Mathf.Clamp01((s.Age - s.Lifetime * 0.45f) / (s.Lifetime * 0.55f));
                Color c = s.BaseColor;
                c.a = Mathf.Lerp(s.BaseColor.a, 0f, fadeT);
                s.Renderer.color = c;
            }

            // Update impact flashes
            for (int i = _activeFlashes.Count - 1; i >= 0; i--)
            {
                var f = _activeFlashes[i];
                f.Age += dt;
                if (f.Age >= f.Lifetime)
                {
                    _activeFlashes.RemoveAt(i);
                    _flashPool.Release(f);
                    continue;
                }

                float t = f.Age / f.Lifetime;
                float ease = 1f - (1f - t) * (1f - t);
                f.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, f.MaxScale, ease);

                Color fc = Color.Lerp(Color.white, f.BaseColor, t);
                fc.a = 1f - t;
                f.FlashRenderer.color = fc;

                Color rc = f.BaseColor;
                rc.a = (1f - t) * 0.85f;
                f.RingRenderer.color = rc;
                f.RingRenderer.transform.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.55f, ease);
            }
        }
    }
}
