using System;
using System.Collections.Generic;
using FruitSlash.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    public struct ButtonOptions
    {
        public Sprite Icon;
        public float FontSize;
        public bool Breathing;
        public bool Burst;
        public UiSound Sound;
        public bool SpinIcon;
        public string SubLabel;
        public float IconScale;
    }

    /// <summary>
    /// Builders for the Tropical Juice Bar UI: sticker text, cream cards with wood outlines,
    /// ribbon headers, 3-layer juicy buttons and round icon buttons.
    /// </summary>
    public static class UIStyleHelper
    {
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

        public static Sprite UISprite(string name)
        {
            if (SpriteCache.TryGetValue(name, out Sprite s) && s != null) return s;
            s = Resources.Load<Sprite>("FruitSlash/Art/UI/" + name);
            SpriteCache[name] = s;
            return s;
        }

        public static Sprite Res(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (SpriteCache.TryGetValue(path, out Sprite s) && s != null) return s;
            s = Resources.Load<Sprite>(path);
            SpriteCache[path] = s;
            return s;
        }

        public static Sprite Fruit(string id, string part = "whole") => Res($"FruitSlash/Art/Fruits/{id}_{part}");
        public static Sprite Shape => UISprite("shape_round");
        public static Sprite Panel => UISprite("panel_round");
        public static Sprite Circle => UISprite("circle");

        // ---------------------------------------------------------------- layout
        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(Transform parent, string name, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            var rt = Rect(parent, name);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static void Fill(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        // ---------------------------------------------------------------- graphics
        public static Image MakeImage(Transform parent, string name, Sprite sprite, Color color, bool raycast = false, bool sliced = false, bool preserveAspect = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            img.preserveAspect = preserveAspect;
            if (sliced && sprite != null && sprite.border.sqrMagnitude > 0f) img.type = Image.Type.Sliced;
            return img;
        }

        public static UIGradient AddGradient(Graphic g, Color top, Color bottom)
        {
            var grad = g.gameObject.GetComponent<UIGradient>() ?? g.gameObject.AddComponent<UIGradient>();
            grad.SetColors(top, bottom);
            return grad;
        }

        public static TextMeshProUGUI MakeText(Transform parent, string name, string text, float size, TextStyle style, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, bool autoSize = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            var font = UIFonts.FontFor(style);
            if (font != null) t.font = font;
            var mat = UIFonts.MaterialFor(style);
            if (mat != null) t.fontSharedMaterial = mat;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.extraPadding = true;
            if (autoSize)
            {
                t.enableAutoSizing = true;
                t.fontSizeMax = size;
                t.fontSizeMin = Mathf.Max(12f, size * 0.45f);
            }
            return t;
        }

        /// <summary>Yellow-to-orange (or custom) vertical gradient fill on sticker text.</summary>
        public static void GradientText(TMP_Text t, Color top, Color bottom)
        {
            t.color = Color.white;
            t.enableVertexGradient = true;
            t.colorGradient = new VertexGradient(top, top, bottom, bottom);
        }

        public static TextMeshProUGUI HeroText(Transform parent, string name, string text, float size, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = MakeText(parent, name, text, size, TextStyle.Hero, Color.white, align);
            GradientText(t, UITheme.HeroYellow, UITheme.HeroOrange);
            return t;
        }

        /// <summary>High-contrast ivory juice-stand card with deep espresso outline and grounded shadow.</summary>
        public static RectTransform Card(Transform parent, string name, Vector2 size, Color? fill = null, float outline = 7f, bool shadow = true, Color? outlineColor = null)
        {
            var root = Rect(parent, name);
            root.sizeDelta = size;
            if (shadow)
            {
                var sh = MakeImage(root, "Shadow", UISprite("panel_shadow"), new Color(0.08f, 0.04f, 0.02f, 0.55f), false, true);
                var srt = sh.rectTransform;
                srt.anchorMin = Vector2.zero;
                srt.anchorMax = Vector2.one;
                srt.offsetMin = new Vector2(-28f, -44f);
                srt.offsetMax = new Vector2(28f, 12f);
            }

            var ol = MakeImage(root, "Outline", Panel, outlineColor ?? UITheme.WoodBrown, true, true);
            Fill(ol.rectTransform);
            var face = MakeImage(root, "Fill", Panel, fill ?? UITheme.Cream, false, true);
            Fill(face.rectTransform, outline);
            // Crisp slim top specular rim (avoids washing out text below).
            var hl = MakeImage(face.rectTransform, "Highlight", UISprite("btn_gloss"), new Color(1f, 1f, 1f, 0.45f));
            var hrt = hl.rectTransform;
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.offsetMin = new Vector2(18f, -Mathf.Min(22f, size.y * 0.16f));
            hrt.offsetMax = new Vector2(-18f, -6f);
            return root;
        }

        /// <summary>Folded-ribbon banner with sticker title, used as screen and card headers.</summary>
        public static RectTransform Ribbon(Transform parent, string name, string title, Color color, float width, float height = 150f)
        {
            var img = MakeImage(parent, name, UISprite("ribbon"), color, false, true);
            var rt = img.rectTransform;
            rt.sizeDelta = new Vector2(width, height);
            var label = MakeText(rt, "Title", title, height * 0.4f, TextStyle.Sticker, Color.white, TextAlignmentOptions.Center, true);
            var lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0.16f, 0.28f);
            lrt.anchorMax = new Vector2(0.84f, 0.96f);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Pill-shaped cream counter (coins, stars) with icon on the left.</summary>
        public static TextMeshProUGUI Counter(Transform parent, string name, Sprite icon, string value, Vector2 size, out RectTransform root, out RectTransform iconRect)
        {
            root = Card(parent, name, size, UITheme.Cream, 5f, false);
            var ic = MakeImage(root, "Icon", icon, Color.white, false, false, true);
            iconRect = ic.rectTransform;
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.sizeDelta = new Vector2(size.y * 1.05f, size.y * 1.05f);
            iconRect.anchoredPosition = new Vector2(size.y * 0.28f, 0f);
            var t = MakeText(root, "Value", value, size.y * 0.5f, TextStyle.Display, UITheme.InkBrown, TextAlignmentOptions.Center, true);
            var trt = t.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(size.y * 0.8f, 4f);
            trt.offsetMax = new Vector2(-14f, -4f);
            return t;
        }

        // ---------------------------------------------------------------- buttons
        public static JuicyButton MakeButton(Transform parent, string name, string label, ButtonStyle style, Vector2 size, Action onClick, ButtonOptions opt = default)
        {
            float lip = Mathf.Clamp(size.y * 0.10f, 7f, 14f);
            float ol = Mathf.Clamp(size.y * 0.055f, 5f, 7f);

            var root = Rect(parent, name);
            root.sizeDelta = size;

            var outline = MakeImage(root, "Outline", Shape, UITheme.InkBrown, true, true);
            var ort = outline.rectTransform;
            ort.anchorMin = Vector2.zero;
            ort.anchorMax = Vector2.one;
            ort.offsetMin = new Vector2(-ol, -(lip + ol));
            ort.offsetMax = new Vector2(ol, ol);

            var lipImg = MakeImage(root, "Lip", Shape, style.Lip, false, true);
            var lrt = lipImg.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(0f, -lip);
            lrt.offsetMax = Vector2.zero;

            var face = Stretch(root, "Face");
            var faceImg = MakeImage(face, "FaceFill", Shape, Color.white, false, true);
            Fill(faceImg.rectTransform);
            var grad = AddGradient(faceImg, style.Top, style.Bottom);

            // Crisp top specular rim positioned cleanly above text so labels stay razor-sharp.
            var gloss = MakeImage(face, "Gloss", UISprite("btn_gloss"), new Color(1f, 1f, 1f, 0.30f));
            var grt = gloss.rectTransform;
            grt.anchorMin = new Vector2(0.05f, 0.68f);
            grt.anchorMax = new Vector2(0.95f, 0.93f);
            grt.offsetMin = Vector2.zero;
            grt.offsetMax = Vector2.zero;

            var glintMask = Stretch(face, "GlintMask", 6f, 6f, 6f, 6f);
            glintMask.gameObject.AddComponent<RectMask2D>();
            var glint = MakeImage(glintMask, "Glint", UISprite("fx_glint"), new Color(1f, 1f, 1f, 0.6f));
            var glrt = glint.rectTransform;
            glrt.anchorMin = new Vector2(0.5f, 0f);
            glrt.anchorMax = new Vector2(0.5f, 1f);
            glrt.sizeDelta = new Vector2(Mathf.Max(40f, size.y * 0.5f), size.y * 0.6f);
            glrt.localRotation = Quaternion.Euler(0f, 0f, -18f);
            glint.gameObject.SetActive(false);

            Image icon = null;
            if (opt.Icon != null)
            {
                float iconScale = opt.IconScale > 0f ? opt.IconScale : 0.72f;
                icon = MakeImage(face, "Icon", opt.Icon, Color.white, false, false, true);
                var irt = icon.rectTransform;
                bool iconOnly = string.IsNullOrEmpty(label);
                irt.anchorMin = new Vector2(iconOnly ? 0.5f : 0f, 0.5f);
                irt.anchorMax = irt.anchorMin;
                irt.sizeDelta = Vector2.one * size.y * iconScale;
                irt.anchoredPosition = iconOnly ? Vector2.zero : new Vector2(size.y * 0.58f, 2f);
            }

            TextMeshProUGUI text = null;
            TextMeshProUGUI sub = null;
            if (!string.IsNullOrEmpty(label))
            {
                float fs = opt.FontSize > 0f ? opt.FontSize : size.y * 0.42f;
                text = MakeText(face, "Label", label, fs, TextStyle.Sticker, style.Text, TextAlignmentOptions.Center, true);
                if (style.Text.r < 0.5f) text.fontSharedMaterial = UIFonts.MaterialFor(TextStyle.Display);
                var trt = text.rectTransform;
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                float leftPad = icon != null ? size.y * 1.05f : 18f;
                trt.offsetMin = new Vector2(leftPad, string.IsNullOrEmpty(opt.SubLabel) ? 6f : size.y * 0.3f);
                trt.offsetMax = new Vector2(-18f, -4f);

                if (!string.IsNullOrEmpty(opt.SubLabel))
                {
                    sub = MakeText(face, "SubLabel", opt.SubLabel, fs * 0.42f, TextStyle.StickerSmall, style.Text, TextAlignmentOptions.Center, true);
                    var srt = sub.rectTransform;
                    srt.anchorMin = new Vector2(0f, 0f);
                    srt.anchorMax = new Vector2(1f, 0.38f);
                    srt.offsetMin = new Vector2(leftPad, 8f);
                    srt.offsetMax = new Vector2(-18f, 0f);
                }
            }

            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = outline;
            btn.transition = Selectable.Transition.None;
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var jb = root.gameObject.AddComponent<JuicyButton>();
            jb.Button = btn;
            jb.Face = face;
            jb.FaceGradient = grad;
            jb.LipImage = lipImg;
            jb.OutlineImage = outline;
            jb.Label = text;
            jb.SubLabel = sub;
            jb.IconImage = icon;
            jb.Glint = glrt;
            jb.Sound = opt.Sound;
            jb.Breathing = opt.Breathing;
            jb.BurstOnPress = opt.Burst;
            jb.SpinIcon = opt.SpinIcon;
            jb.PressDepth = lip * 0.8f;
            jb.ApplyStyle(style);
            return jb;
        }

        public static JuicyButton IconButton(Transform parent, string name, Sprite icon, ButtonStyle style, float size, Action onClick, UiSound sound = UiSound.Click)
        {
            return MakeButton(parent, name, null, style, new Vector2(size, size), onClick,
                new ButtonOptions { Icon = icon, Sound = sound, IconScale = 0.66f });
        }

        /// <summary>Horizontal juice-fill bar (cream track, gradient fill). Returns the fill rect.</summary>
        public static RectTransform JuiceBar(Transform parent, string name, Vector2 size, Color top, Color bottom, out RectTransform root)
        {
            root = Rect(parent, name);
            root.sizeDelta = size;
            var track = MakeImage(root, "Track", Shape, UITheme.InkBrown, false, true);
            Fill(track.rectTransform);
            var inner = MakeImage(root, "Inner", Shape, UITheme.CreamShade, false, true);
            Fill(inner.rectTransform, 5f);
            var fillArea = Stretch(root, "FillArea", 5f, 5f, 5f, 5f);
            var fill = MakeImage(fillArea, "Fill", Shape, Color.white, false, true);
            var frt = fill.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(0.5f, 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            AddGradient(fill, top, bottom);
            var shine = MakeImage(fill.rectTransform, "Shine", Shape, new Color(1f, 1f, 1f, 0.35f), false, true);
            var shrt = shine.rectTransform;
            shrt.anchorMin = new Vector2(0f, 0.55f);
            shrt.anchorMax = new Vector2(1f, 0.92f);
            shrt.offsetMin = new Vector2(8f, 0f);
            shrt.offsetMax = new Vector2(-8f, 0f);
            return frt;
        }

        public static void SetBar(RectTransform fill, float progress)
        {
            if (fill == null) return;
            fill.anchorMax = new Vector2(Mathf.Clamp(progress, 0.06f, 1f), 1f);
            fill.gameObject.SetActive(progress > 0.001f);
        }
    }
}
