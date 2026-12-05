using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace FruitSlash.UI
{
    public enum TextStyle
    {
        /// <summary>Lilita One, thick ink outline + drop shadow. Big titles and numbers.</summary>
        Hero,
        /// <summary>Lilita One, medium outline + shadow. Headings, button labels.</summary>
        Sticker,
        /// <summary>Lilita One, thin outline. Small labels on coloured surfaces.</summary>
        StickerSmall,
        /// <summary>Lilita One, no outline. Headings on cream cards.</summary>
        Display,
        /// <summary>Baloo 2 Bold, no outline. Body copy on cream.</summary>
        Body,
        /// <summary>Baloo 2 Bold with thin ink outline. Body copy on colourful backgrounds.</summary>
        BodyOutline
    }

    /// <summary>
    /// Builds TextMeshPro font assets at runtime from the bundled OFL fonts
    /// (Lilita One for display, Baloo 2 Bold for body) plus cached sticker materials.
    /// The mobile SDF shader is in "Always Included Shaders", so outline/underlay variants
    /// survive Android shader stripping.
    /// </summary>
    public static class UIFonts
    {
        private const string Warmup = " ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!?.,:;+-x%/()'\"&*#@$";

        private static TMP_FontAsset _display;
        private static TMP_FontAsset _body;
        private static readonly Dictionary<int, Material> Materials = new Dictionary<int, Material>();

        public static TMP_FontAsset DisplayFont => _display != null ? _display : (_display = Build("FruitSlash/Fonts/LilitaOne-Regular", "LilitaOne SDF"));
        public static TMP_FontAsset BodyFont => _body != null ? _body : (_body = Build("FruitSlash/Fonts/Baloo2-Bold", "Baloo2 Bold SDF"));

        public static TMP_FontAsset FontFor(TextStyle style)
        {
            return style == TextStyle.Body || style == TextStyle.BodyOutline ? BodyFont : DisplayFont;
        }

        public static Material MaterialFor(TextStyle style)
        {
            int key = (int)style;
            if (Materials.TryGetValue(key, out Material m) && m != null) return m;

            TMP_FontAsset font = FontFor(style);
            if (font == null || font.material == null) return null;

            m = new Material(font.material) { name = font.name + " " + style };
            Shader mobile = Shader.Find("TextMeshPro/Mobile/Distance Field");
            if (mobile != null && m.shader != mobile) m.shader = mobile;

            switch (style)
            {
                case TextStyle.Hero:
                    SetOutline(m, 0.24f, 0.06f);
                    SetUnderlay(m, 0.88f, -0.52f, 0.24f);
                    break;
                case TextStyle.Sticker:
                    SetOutline(m, 0.20f, 0.05f);
                    SetUnderlay(m, 0.82f, -0.42f, 0.18f);
                    break;
                case TextStyle.StickerSmall:
                case TextStyle.BodyOutline:
                    SetOutline(m, 0.17f, 0.04f);
                    SetUnderlay(m, 0.72f, -0.32f, 0.14f);
                    break;
                default:
                    m.SetFloat("_OutlineSoftness", 0f);
                    m.SetFloat("_FaceDilate", 0.03f);
                    break;
            }

            ShaderUtilities.UpdateShaderRatios(m);
            Materials[key] = m;
            return m;
        }

        private static void SetOutline(Material m, float width, float faceDilate)
        {
            m.EnableKeyword("OUTLINE_ON");
            m.SetColor("_OutlineColor", UITheme.InkBrown);
            m.SetFloat("_OutlineWidth", width);
            m.SetFloat("_OutlineSoftness", 0f);
            m.SetFloat("_FaceDilate", faceDilate);
        }

        private static void SetUnderlay(Material m, float alpha, float offsetY, float dilate)
        {
            m.EnableKeyword("UNDERLAY_ON");
            Color c = UITheme.InkBrown;
            c.a = alpha;
            m.SetColor("_UnderlayColor", c);
            m.SetFloat("_UnderlayOffsetX", 0f);
            m.SetFloat("_UnderlayOffsetY", offsetY);
            m.SetFloat("_UnderlayDilate", dilate);
            m.SetFloat("_UnderlaySoftness", 0f);
        }

        private static TMP_FontAsset Build(string resourcePath, string assetName)
        {
            TMP_FontAsset asset = null;
            Font font = Resources.Load<Font>(resourcePath);
            if (font != null)
            {
                // High-resolution 2048x2048 @ 96pt SDF atlas with 16px padding keeps outlines
                // and drop shadows razor-sharp at both mobile and scaled desktop resolutions.
                asset = TMP_FontAsset.CreateFontAsset(font, 96, 16, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            }

            if (asset == null)
            {
                Debug.LogWarning($"[UIFonts] Could not build font asset from '{resourcePath}'. Falling back to TMP default.");
                asset = TMP_Settings.defaultFontAsset;
                return asset;
            }

            asset.name = assetName;
            asset.TryAddCharacters(Warmup, out _);
            if (asset.atlasTexture != null)
            {
                asset.atlasTexture.filterMode = FilterMode.Bilinear;
                asset.atlasTexture.anisoLevel = 4;
            }
            return asset;
        }
    }
}
