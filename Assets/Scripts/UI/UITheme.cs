using UnityEngine;

namespace FruitSlash.UI
{
    /// <summary>
    /// Original Juicy Neon Arcade color tokens and typography constants.
    /// High visual contrast against deep navy & charcoal backgrounds.
    /// </summary>
    public static class UITheme
    {
        public static readonly Color DeepNavy = new Color(0.043f, 0.063f, 0.149f, 1f);        // #0B1026
        public static readonly Color Charcoal = new Color(0.078f, 0.102f, 0.180f, 1f);        // #141A2E
        public static readonly Color CardSurface = new Color(0.102f, 0.137f, 0.259f, 0.94f);  // #1A2342
        public static readonly Color CardSurfaceLight = new Color(0.145f, 0.192f, 0.345f, 0.96f);
        public static readonly Color OverlayScrim = new Color(0.025f, 0.035f, 0.090f, 0.80f);

        public static readonly Color WatermelonRed = new Color(1.00f, 0.180f, 0.357f, 1f);    // #FF2E5B
        public static readonly Color JuicyOrange = new Color(1.00f, 0.549f, 0.102f, 1f);      // #FF8C1A
        public static readonly Color ElectricYellow = new Color(1.00f, 0.902f, 0.000f, 1f);   // #FFE600
        public static readonly Color FreshLime = new Color(0.361f, 0.902f, 0.180f, 1f);       // #5CE62E
        public static readonly Color CyberCyan = new Color(0.220f, 0.847f, 1.000f, 1f);       // #38D8FF
        public static readonly Color NeonViolet = new Color(0.659f, 0.267f, 1.000f, 1f);      // #A844FF

        public static readonly Color TextPrimary = new Color(0.98f, 0.99f, 1.00f, 1f);
        public static readonly Color TextSecondary = new Color(0.73f, 0.80f, 0.94f, 1f);
        public static readonly Color TextDark = new Color(0.06f, 0.08f, 0.16f, 1f);
        public static readonly Color ShadowDark = new Color(0.02f, 0.03f, 0.08f, 0.78f);

        private static Font _cachedFont;

        public static Font ArcadeFont
        {
            get
            {
                if (_cachedFont == null)
                {
                    _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_cachedFont == null)
                    {
                        _cachedFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI Bold", "Arial Rounded MT Bold", "Roboto", "Arial" }, 36);
                    }
                }
                return _cachedFont;
            }
        }
    }
}
