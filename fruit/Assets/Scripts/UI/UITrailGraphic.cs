using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Tapered, fading blade trail drawn as a UI mesh. Used for blade previews and the
    /// "try slice" strip in the shop, using the blade's head/mid/tail colours.
    /// </summary>
    public class UITrailGraphic : MaskableGraphic
    {
        private struct Pt
        {
            public Vector2 Pos;
            public float Time;
        }

        public Color Head = Color.white;
        public Color Mid = Color.cyan;
        public Color Tail = new Color(0f, 0.3f, 1f, 0f);
        public float Width = 36f;
        public float Lifetime = 0.22f;

        private readonly List<Pt> _points = new List<Pt>(32);

        public void SetColors(Color head, Color mid, Color tail)
        {
            Head = head;
            Mid = mid;
            Tail = tail;
            SetVerticesDirty();
        }

        public void AddPoint(Vector2 local)
        {
            if (_points.Count > 0 && (_points[_points.Count - 1].Pos - local).sqrMagnitude < 16f) return;
            if (_points.Count >= 30) _points.RemoveAt(0);
            _points.Add(new Pt { Pos = local, Time = Time.unscaledTime });
            SetVerticesDirty();
        }

        public void Clear()
        {
            _points.Clear();
            SetVerticesDirty();
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            int before = _points.Count;
            while (_points.Count > 0 && now - _points[0].Time > Lifetime) _points.RemoveAt(0);
            if (_points.Count > 0 || before != _points.Count) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            int n = _points.Count;
            if (n < 2) return;
            float now = Time.unscaledTime;

            for (int i = 0; i < n; i++)
            {
                float progress = i / (float)(n - 1);
                float life = 1f - Mathf.Clamp01((now - _points[i].Time) / Lifetime);
                Vector2 dir = i < n - 1 ? _points[i + 1].Pos - _points[i].Pos : _points[i].Pos - _points[i - 1].Pos;
                if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
                dir.Normalize();
                Vector2 nrm = new Vector2(-dir.y, dir.x);
                float pinch = progress > 0.88f ? Mathf.Lerp(1f, 0.3f, (progress - 0.88f) / 0.12f) : 1f;
                float w = Width * Mathf.Pow(progress, 0.7f) * life * pinch * 0.5f;

                Color c = progress > 0.55f ? Color.Lerp(Mid, Head, (progress - 0.55f) / 0.45f) : Color.Lerp(Tail, Mid, progress / 0.55f);
                c.a *= life;
                Color32 c32 = c * color;

                vh.AddVert(_points[i].Pos + nrm * w, c32, new Vector2(progress, 0f));
                vh.AddVert(_points[i].Pos - nrm * w, c32, new Vector2(progress, 1f));
                if (i > 0)
                {
                    int v = i * 2;
                    vh.AddTriangle(v - 2, v, v - 1);
                    vh.AddTriangle(v - 1, v, v + 1);
                }
            }
        }
    }
}
