using FruitSlash.Core;
using UnityEngine;

namespace FruitSlash.UI
{
    /// <summary>Colours for one 3-layer juicy button: gradient face, darker lip, label.</summary>
    public struct ButtonStyle
    {
        public Color Top;
        public Color Bottom;
        public Color Lip;
        public Color Text;

        public ButtonStyle(Color top, Color bottom, Color lip, Color text)
        {
            Top = top;
            Bottom = bottom;
            Lip = lip;
            Text = text;
        }
    }

    /// <summary>
    /// "Tropical Juice Bar" design tokens: warm candy gradients, cream juice-stand cards
    /// with wood-brown outlines, ink-brown text, and chunky gradient buttons.
    /// </summary>
    public static class UITheme
    {
        // Backgrounds
        public static readonly Color SunsetTop = Hex("FF7A3D");
        public static readonly Color SunsetMid = Hex("FF3D81");
        public static readonly Color SunsetBottom = Hex("7A2BFF");
        public static readonly Color JungleTop = Hex("0E7C86");
        public static readonly Color JungleBottom = Hex("0A3D62");
        public static readonly Color SeaTop = Hex("6CF2C8");
        public static readonly Color SeaBottom = Hex("1C6DD0");
        public static readonly Color LemonTop = Hex("FFE36E");
        public static readonly Color LemonBottom = Hex("FF7B54");
        public static readonly Color GrapeTop = Hex("FF6FB5");
        public static readonly Color GrapeBottom = Hex("5B2BD9");

        // Surfaces & text (high-contrast crisp ivory + deep espresso ink)
        public static readonly Color Cream = Hex("FFFDF7");
        public static readonly Color CreamDeep = Hex("F4E5C8");
        public static readonly Color CreamShade = Hex("E2CCA2");
        public static readonly Color WoodBrown = Hex("2E1308");
        public static readonly Color InkBrown = Hex("1C0B04");
        public static readonly Color MutedBrown = Hex("542E1B");
        public static readonly Color CocoaPill = Hex("3E1C0D");
        public static readonly Color White = Color.white;
        public static readonly Color Shadow = new Color(0.10f, 0.05f, 0.02f, 0.45f);
        public static readonly Color Scrim = new Color(0.08f, 0.07f, 0.14f, 0.56f);

        // Hero text gradient
        public static readonly Color HeroYellow = Hex("FFE84D");
        public static readonly Color HeroOrange = Hex("FF7700");

        // Fruit accents
        public static readonly Color WatermelonRed = Hex("F52052");
        public static readonly Color JuicyOrange = Hex("FF7E0D");
        public static readonly Color ElectricYellow = Hex("FFE600");
        public static readonly Color FreshLime = Hex("39D119");
        public static readonly Color Aqua = Hex("14B5EB");
        public static readonly Color NeonViolet = Hex("9C36FF");  // blades & premium only

        // Rarity
        public static readonly Color RarityCommon = Hex("8E92A4");
        public static readonly Color RarityRare = Hex("1ABDF0");
        public static readonly Color RarityEpic = Hex("9C36FF");
        public static readonly Color RarityLegendary = Hex("FFB800");

        // Button styles (high-contrast saturated face top -> bottom, deep lip, crisp label)
        public static readonly ButtonStyle Lime = new ButtonStyle(Hex("66E61A"), Hex("1CA310"), Hex("0E5E08"), Color.white);
        public static readonly ButtonStyle Orange = new ButtonStyle(Hex("FFB020"), Hex("ED5500"), Hex("942B00"), Color.white);
        public static readonly ButtonStyle Berry = new ButtonStyle(Hex("FF4D80"), Hex("D91246"), Hex("820626"), Color.white);
        public static readonly ButtonStyle AquaBtn = new ButtonStyle(Hex("36D0FF"), Hex("0A82D1"), Hex("06497D"), Color.white);
        public static readonly ButtonStyle Sun = new ButtonStyle(Hex("FFD626"), Hex("F09000"), Hex("945200"), Color.white);
        public static readonly ButtonStyle Violet = new ButtonStyle(Hex("AD56FF"), Hex("6619E6"), Hex("3A098A"), Color.white);
        public static readonly ButtonStyle CreamBtn = new ButtonStyle(Hex("FFFFFF"), Hex("EFE0C2"), Hex("AD8248"), Hex("1C0B04"));
        public static readonly ButtonStyle Disabled = new ButtonStyle(Hex("DDD5C6"), Hex("BDB29F"), Hex("857A68"), Hex("54493C"));

        public static Color RarityColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Rare: return RarityRare;
                case Rarity.Epic: return RarityEpic;
                case Rarity.Legendary: return RarityLegendary;
                default: return RarityCommon;
            }
        }

        public static ButtonStyle StyleFor(Color accent)
        {
            Color top = Color.Lerp(accent, Color.white, 0.35f);
            Color lip = Color.Lerp(accent, Color.black, 0.45f);
            return new ButtonStyle(top, accent, lip, Color.white);
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color c);
            return c;
        }
    }
}
