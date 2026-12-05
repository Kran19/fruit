using System;
using UnityEngine;
using UnityEngine.UI;

namespace FruitSlash.UI
{
    /// <summary>
    /// Reusable UI builder primitives ensuring consistent glossy buttons, neon borders,
    /// rounded typography, shadows, and clean spacing across every screen.
    /// </summary>
    public static class UIStyleHelper
    {
        private static Sprite _panelSprite;
        private static Sprite _buttonSprite;
        private static Sprite _pillSprite;
        private static Sprite _circleSprite;

        public static Sprite PanelSprite => _panelSprite != null ? _panelSprite : (_panelSprite = Resources.Load<Sprite>("FruitSlash/Art/UI/ui_panel_rounded"));
        public static Sprite ButtonSprite => _buttonSprite != null ? _buttonSprite : (_buttonSprite = Resources.Load<Sprite>("FruitSlash/Art/UI/ui_button_glossy"));
        public static Sprite PillSprite => _pillSprite != null ? _pillSprite : (_pillSprite = Resources.Load<Sprite>("FruitSlash/Art/UI/ui_pill"));
        public static Sprite CircleSprite => _circleSprite != null ? _circleSprite : (_circleSprite = Resources.Load<Sprite>("FruitSlash/Art/UI/ui_circle_btn"));

        public static Sprite LoadIcon(string iconName) => Resources.Load<Sprite>($"FruitSlash/Art/UI/icon_{iconName}");

        public static RectTransform CreatePanel(Transform parent, string name, Color color, Sprite sprite = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite != null ? sprite : PanelSprite;
            img.type = img.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            return go.GetComponent<RectTransform>();
        }

        public static RectTransform CreateFullStretch(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Text CreateLabel(
            Transform parent,
            string name,
            string content,
            int fontSize,
            Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter,
            FontStyle style = FontStyle.Bold,
            bool addShadow = true,
            bool addOutline = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = UITheme.ArcadeFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.fontStyle = style;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            if (addOutline)
            {
                var outline = go.AddComponent<Outline>();
                outline.effectColor = UITheme.DeepNavy;
                outline.effectDistance = new Vector2(3f, -3f);
            }
            if (addShadow)
            {
                var shadow = go.AddComponent<Shadow>();
                shadow.effectColor = UITheme.ShadowDark;
                shadow.effectDistance = new Vector2(0f, -4f);
            }
            return txt;
        }

        public static Button CreateGlossyButton(
            Transform parent,
            string name,
            string label,
            Color bgColor,
            Color textColor,
            int fontSize,
            Vector2 size,
            Action onClick,
            bool breathing = false,
            bool isBack = false,
            Sprite icon = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.sprite = ButtonSprite;
            img.type = img.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = bgColor;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(0f, -7f);

            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.disabledColor = new Color(0.45f, 0.48f, 0.56f, 0.7f);
            btn.colors = colors;

            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var juice = go.AddComponent<ButtonJuiceAnimator>();
            juice.EnableBreathing = breathing;
            juice.IsBackButton = isBack;

            if (icon != null)
            {
                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconGo.transform.SetParent(go.transform, false);
                var irt = iconGo.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0f, 0.5f);
                irt.anchorMax = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(size.y * 0.55f, 2f);
                irt.sizeDelta = new Vector2(size.y * 0.50f, size.y * 0.50f);
                var iImg = iconGo.GetComponent<Image>();
                iImg.sprite = icon;
                iImg.preserveAspect = true;
                iImg.raycastTarget = false;
            }

            var txt = CreateLabel(go.transform, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold, true, false);
            var trt = txt.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(icon != null ? size.y * 0.72f : 16f, 6f);
            trt.offsetMax = new Vector2(-16f, -4f);

            return btn;
        }

        public static Button CreateCircleIconButton(
            Transform parent,
            string name,
            Sprite icon,
            Color bgColor,
            float diameter,
            Action onClick,
            bool isBack = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(diameter, diameter);

            var img = go.GetComponent<Image>();
            img.sprite = CircleSprite;
            img.color = bgColor;

            var btn = go.GetComponent<Button>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var juice = go.AddComponent<ButtonJuiceAnimator>();
            juice.IsBackButton = isBack;

            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.transform.SetParent(go.transform, false);
            var irt = iconGo.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.22f, 0.22f);
            irt.anchorMax = new Vector2(0.78f, 0.78f);
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;
            var iImg = iconGo.GetComponent<Image>();
            iImg.sprite = icon;
            iImg.preserveAspect = true;
            iImg.raycastTarget = false;

            return btn;
        }

        public static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }
    }
}
