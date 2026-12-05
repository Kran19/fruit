using System.Collections.Generic;
using FruitSlash.Core;
using FruitSlash.Data;
using FruitSlash.Persistence;
using UnityEngine;

namespace FruitSlash.Input
{
    /// <summary>
    /// High-precision procedural tapered swipe trail renderer with smooth Catmull-Rom interpolation,
    /// bright core head, fading tail, data-driven blade styles, and zero per-frame GC allocations.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SlashEffectController : MonoBehaviour
    {
        private struct TrailSample
        {
            public Vector2 Position;
            public float BirthTime;
        }

        private const int MaxRawSamples = 32;
        private const int MaxSmoothedPoints = 128;

        private Mesh _mesh;
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Material _trailMaterial;
        private Texture2D _ribbonTex;

        private readonly List<TrailSample> _rawSamples = new List<TrailSample>(MaxRawSamples);
        private readonly Vector2[] _smoothedPositions = new Vector2[MaxSmoothedPoints];
        private readonly float[] _smoothedAges = new float[MaxSmoothedPoints];

        private readonly Vector3[] _vertices = new Vector3[MaxSmoothedPoints * 2];
        private readonly Color32[] _colors = new Color32[MaxSmoothedPoints * 2];
        private readonly Vector2[] _uvs = new Vector2[MaxSmoothedPoints * 2];
        private readonly int[] _triangles = new int[(MaxSmoothedPoints - 1) * 6];

        private BladeDefinitionSO _activeBlade;
        private ParticleSystem _bladeParticles;
        private ParticleSystemRenderer _bladeParticleRenderer;
        private float _lastParticleEmitTime;

        private int _effectiveMaxSamples = MaxRawSamples;
        private bool _isStrokeActive;

        public BladeDefinitionSO ActiveBlade => _activeBlade;
        public int ActiveSampleCount => _rawSamples.Count;

        private void Awake()
        {
            _meshFilter = GetComponent<MeshFilter>();
            _meshRenderer = GetComponent<MeshRenderer>();

            _mesh = new Mesh { name = "SlashRibbonMesh" };
            _mesh.MarkDynamic();
            _meshFilter.sharedMesh = _mesh;

            var shader = Shader.Find("Sprites/Default");
            _trailMaterial = new Material(shader);
            _ribbonTex = CreateSoftBladeRibbonTexture();
            _trailMaterial.mainTexture = _ribbonTex;
            _meshRenderer.sharedMaterial = _trailMaterial;
            _meshRenderer.sortingOrder = 50;

            SetupBladeParticles();
            ApplyQualitySettings();
            GameEvents.OnSettingsChanged += ApplyQualitySettings;
        }

        private static Texture2D CreateSoftBladeRibbonTexture()
        {
            // 1x64 vertical alpha profile: razor-bright opaque blade core fading smoothly to 0 at edges
            // so curved mobile slashes look silky anti-aliased instead of jagged flat polygons.
            const int h = 64;
            var tex = new Texture2D(1, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color[h];
            for (int y = 0; y < h; y++)
            {
                float d = Mathf.Abs((y / (float)(h - 1)) * 2f - 1f); // 0 = center, 1 = outer edge
                float core = Mathf.Clamp01(1f - Mathf.Max(0f, d - 0.25f) / 0.75f);
                float alpha = core * core * (3f - 2f * core); // C1 smoothstep falloff
                float brightness = Mathf.Lerp(0.88f, 1f, Mathf.Clamp01(1f - d * 2f));
                px[y] = new Color(brightness, brightness, brightness, alpha);
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private void OnDestroy()
        {
            GameEvents.OnSettingsChanged -= ApplyQualitySettings;
            if (_mesh != null) Destroy(_mesh);
            if (_trailMaterial != null) Destroy(_trailMaterial);
            if (_ribbonTex != null) Destroy(_ribbonTex);
        }

        private void SetupBladeParticles()
        {
            var go = new GameObject("BladeTrailParticles");
            go.transform.SetParent(transform, false);
            _bladeParticles = go.AddComponent<ParticleSystem>();
            var main = _bladeParticles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 4.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.maxParticles = 96;

            var emission = _bladeParticles.emission;
            emission.enabled = false;

            var colorOverLifetime = _bladeParticles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = grad;

            var sizeOverLifetime = _bladeParticles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            _bladeParticleRenderer = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Shader.Find("Sprites/Default"));
            var sparkTex = Resources.Load<Texture2D>("FruitSlash/Art/VFX/vfx_spark");
            if (sparkTex != null) mat.mainTexture = sparkTex;
            _bladeParticleRenderer.sharedMaterial = mat;
            _bladeParticleRenderer.sortingOrder = 49;
        }

        public void ApplyBlade(BladeDefinitionSO blade)
        {
            if (blade == null) return;
            _activeBlade = blade;

            if (_bladeParticles != null)
            {
                var main = _bladeParticles.main;
                main.startColor = blade.ParticleColor;
                string texPath = blade.ParticleStyle == BladeParticleStyle.SolarStars
                    ? "FruitSlash/Art/VFX/vfx_star"
                    : (blade.ParticleStyle == BladeParticleStyle.Embers ? "FruitSlash/Art/VFX/vfx_glow" : "FruitSlash/Art/VFX/vfx_spark");
                var tex = Resources.Load<Texture2D>(texPath);
                if (tex != null && _bladeParticleRenderer != null && _bladeParticleRenderer.sharedMaterial != null)
                {
                    _bladeParticleRenderer.sharedMaterial.mainTexture = tex;
                }
            }
        }

        public void ApplyQualitySettings()
        {
            var q = (GraphicsQualityLevel)SaveManager.Instance.Data.Settings.GraphicsQuality;
            _effectiveMaxSamples = q == GraphicsQualityLevel.Low ? 14 : (q == GraphicsQualityLevel.Medium ? 20 : MaxRawSamples);
        }

        public void BeginStroke(Vector2 worldPos)
        {
            _rawSamples.Clear();
            _isStrokeActive = true;
            AddSample(worldPos);
        }

        public void AddSample(Vector2 worldPos)
        {
            if (!_isStrokeActive) return;

            float now = Time.unscaledTime;
            if (_rawSamples.Count > 0)
            {
                Vector2 prev = _rawSamples[_rawSamples.Count - 1].Position;
                float dist = Vector2.Distance(prev, worldPos);
                if (dist < 0.025f) return;

                EmitBladeParticles(worldPos, (worldPos - prev).normalized, dist);
            }

            if (_rawSamples.Count >= _effectiveMaxSamples)
            {
                _rawSamples.RemoveAt(0);
            }

            _rawSamples.Add(new TrailSample { Position = worldPos, BirthTime = now });
        }

        public void EndStroke()
        {
            _isStrokeActive = false;
        }

        public void ClearImmediate()
        {
            _isStrokeActive = false;
            _rawSamples.Clear();
            if (_mesh != null) _mesh.Clear();
        }

        private void EmitBladeParticles(Vector2 pos, Vector2 dir, float dist)
        {
            if (_bladeParticles == null || _activeBlade == null) return;
            var quality = (GraphicsQualityLevel)SaveManager.Instance.Data.Settings.GraphicsQuality;
            float minInterval = quality == GraphicsQualityLevel.Low ? 0.045f : (quality == GraphicsQualityLevel.Medium ? 0.024f : 0.014f);
            if (Time.unscaledTime - _lastParticleEmitTime < minInterval) return;
            _lastParticleEmitTime = Time.unscaledTime;

            int count = quality == GraphicsQualityLevel.Low ? 1 : Mathf.Clamp(Mathf.RoundToInt(dist * 3.5f), 1, 4);
            var emitParams = new ParticleSystem.EmitParams
            {
                position = new Vector3(pos.x, pos.y, -0.2f),
                startColor = _activeBlade.ParticleColor
            };

            for (int i = 0; i < count; i++)
            {
                Vector2 perp = new Vector2(-dir.y, dir.x);
                Vector2 vel = (-dir * Random.Range(0.8f, 2.2f)) + perp * Random.Range(-1.8f, 1.8f);
                emitParams.velocity = new Vector3(vel.x, vel.y, 0f);
                _bladeParticles.Emit(emitParams, 1);
            }
        }

        private void LateUpdate()
        {
            float lifetime = _activeBlade != null ? _activeBlade.TrailLifetime : 0.20f;
            float now = Time.unscaledTime;

            // Prune expired samples from tail
            while (_rawSamples.Count > 0 && (now - _rawSamples[0].BirthTime) > lifetime)
            {
                _rawSamples.RemoveAt(0);
            }

            if (_rawSamples.Count < 2)
            {
                if (_mesh.vertexCount > 0) _mesh.Clear();
                return;
            }

            RebuildTaperedRibbonMesh(now, lifetime);
        }

        private void RebuildTaperedRibbonMesh(float now, float lifetime)
        {
            int rawCount = _rawSamples.Count;
            int smoothCount = 0;

            // Smooth 4x Catmull-Rom spline subdivision for silky curved arcs on mobile touchscreens
            int subSteps = rawCount >= 4 ? 4 : (rawCount >= 3 ? 2 : 1);
            for (int i = 0; i < rawCount - 1 && smoothCount < MaxSmoothedPoints - 1; i++)
            {
                Vector2 p0 = _rawSamples[Mathf.Max(0, i - 1)].Position;
                Vector2 p1 = _rawSamples[i].Position;
                Vector2 p2 = _rawSamples[i + 1].Position;
                Vector2 p3 = _rawSamples[Mathf.Min(rawCount - 1, i + 2)].Position;

                float age1 = Mathf.Clamp01((now - _rawSamples[i].BirthTime) / lifetime);
                float age2 = Mathf.Clamp01((now - _rawSamples[i + 1].BirthTime) / lifetime);

                for (int s = 0; s < subSteps && smoothCount < MaxSmoothedPoints - 1; s++)
                {
                    float t = s / (float)subSteps;
                    _smoothedPositions[smoothCount] = MathUtils.CatmullRomPoint(p0, p1, p2, p3, t);
                    _smoothedAges[smoothCount] = Mathf.Lerp(age1, age2, t);
                    smoothCount++;
                }
            }

            // Always include crisp head point
            _smoothedPositions[smoothCount] = _rawSamples[rawCount - 1].Position;
            _smoothedAges[smoothCount] = Mathf.Clamp01((now - _rawSamples[rawCount - 1].BirthTime) / lifetime);
            smoothCount++;

            if (smoothCount < 2)
            {
                _mesh.Clear();
                return;
            }

            float camScale = Camera.main != null ? Mathf.Clamp(Camera.main.orthographicSize / 5.0f, 1f, 1.45f) : 1f;
            float maxWidth = (_activeBlade != null ? _activeBlade.TrailWidth : 0.28f) * 1.18f * camScale;
            Color headC = _activeBlade != null ? _activeBlade.HeadColor : Color.white;
            Color midC = _activeBlade != null ? _activeBlade.MidColor : Color.cyan;
            Color tailC = _activeBlade != null ? _activeBlade.TailColor : new Color(0f, 0.3f, 1f, 0f);

            for (int i = 0; i < smoothCount; i++)
            {
                float progress = i / (float)(smoothCount - 1); // 0 = tail, 1 = head
                float lifeFactor = 1f - _smoothedAges[i];

                // Tapered blade geometry: sharp needle tip at head & sharp fading tail
                float headPinch = progress > 0.86f ? Mathf.Lerp(1f, 0.25f, (progress - 0.86f) / 0.14f) : 1f;
                float width = maxWidth * Mathf.Pow(progress, 0.72f) * lifeFactor * headPinch;

                Vector2 tangent;
                if (i == 0) tangent = (_smoothedPositions[1] - _smoothedPositions[0]).normalized;
                else if (i == smoothCount - 1) tangent = (_smoothedPositions[i] - _smoothedPositions[i - 1]).normalized;
                else tangent = (_smoothedPositions[i + 1] - _smoothedPositions[i - 1]).normalized;

                if (tangent.sqrMagnitude < 1e-6f) tangent = Vector2.right;
                Vector2 normal = new Vector2(-tangent.y, tangent.x) * (width * 0.5f);

                Vector2 p = _smoothedPositions[i];
                int vIdx = i * 2;
                _vertices[vIdx] = new Vector3(p.x + normal.x, p.y + normal.y, -0.3f);
                _vertices[vIdx + 1] = new Vector3(p.x - normal.x, p.y - normal.y, -0.3f);

                Color c = progress > 0.55f
                    ? Color.Lerp(midC, headC, (progress - 0.55f) / 0.45f)
                    : Color.Lerp(tailC, midC, progress / 0.55f);
                c.a *= lifeFactor;

                Color32 c32 = c;
                _colors[vIdx] = c32;
                _colors[vIdx + 1] = c32;

                _uvs[vIdx] = new Vector2(progress, 0f);
                _uvs[vIdx + 1] = new Vector2(progress, 1f);
            }

            int triCount = (smoothCount - 1) * 6;
            for (int i = 0; i < smoothCount - 1; i++)
            {
                int v = i * 2;
                int t = i * 6;
                _triangles[t] = v;
                _triangles[t + 1] = v + 2;
                _triangles[t + 2] = v + 1;
                _triangles[t + 3] = v + 1;
                _triangles[t + 4] = v + 2;
                _triangles[t + 5] = v + 3;
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices, 0, smoothCount * 2);
            _mesh.SetColors(_colors, 0, smoothCount * 2);
            _mesh.SetUVs(0, _uvs, 0, smoothCount * 2);
            _mesh.SetTriangles(_triangles, 0, triCount, 0);
        }
    }
}
