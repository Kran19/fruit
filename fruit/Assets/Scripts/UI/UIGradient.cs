using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Vertex-colour gradient for any uGUI Graphic (Image, RawImage, Text).
    /// Supports an optional middle stop for three-colour sunsets. Multiplies the Graphic colour,
    /// so tint and alpha still work.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class UIGradient : BaseMeshEffect
    {
        public Color Top = Color.white;
        public Color Bottom = Color.white;
        public Color Middle = Color.white;
        public bool UseMiddle;
        public bool Horizontal;

        private static readonly List<UIVertex> Verts = new List<UIVertex>(256);

        public void SetColors(Color top, Color bottom)
        {
            Top = top;
            Bottom = bottom;
            UseMiddle = false;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public void SetColors(Color top, Color middle, Color bottom)
        {
            Top = top;
            Middle = middle;
            Bottom = bottom;
            UseMiddle = true;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;

            Verts.Clear();
            vh.GetUIVertexStream(Verts);

            float min = float.MaxValue;
            float max = float.MinValue;
            for (int i = 0; i < Verts.Count; i++)
            {
                float p = Horizontal ? Verts[i].position.x : Verts[i].position.y;
                if (p < min) min = p;
                if (p > max) max = p;
            }

            float range = Mathf.Max(0.0001f, max - min);
            for (int i = 0; i < Verts.Count; i++)
            {
                UIVertex v = Verts[i];
                float t = ((Horizontal ? v.position.x : v.position.y) - min) / range; // 0 = bottom/left
                if (Horizontal) t = 1f - t; // Top = left side when horizontal
                Color c = Evaluate(t);
                Color baseCol = v.color;
                v.color = baseCol * c;
                Verts[i] = v;
            }

            vh.Clear();
            vh.AddUIVertexTriangleStream(Verts);
        }

        private Color Evaluate(float t)
        {
            if (!UseMiddle) return Color.Lerp(Bottom, Top, t);
            return t < 0.5f ? Color.Lerp(Bottom, Middle, t * 2f) : Color.Lerp(Middle, Top, (t - 0.5f) * 2f);
        }
    }
}
