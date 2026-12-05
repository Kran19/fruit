using FruitSlash.Core;
using UnityEngine;

namespace FruitSlash.Data
{
    [CreateAssetMenu(fileName = "BackgroundTheme", menuName = "Fruit Slash/Background Theme")]
    public class BackgroundThemeSO : ScriptableObject
    {
        public string Id = "midnight_dojo";
        public string DisplayName = "Midnight Neon Dojo";
        public string Description = "Deep navy and charcoal dojo lit with neon cyan & watermelon accents.";
        public int Cost = 0;
        public bool UnlockedByDefault = true;
        public Rarity Rarity = Rarity.Common;

        public Sprite BackgroundSprite;
        public string SpriteResourcePath;
        public Color AccentPrimary = new Color(1f, 0.18f, 0.36f, 1f);
        public Color AccentSecondary = new Color(0.22f, 0.82f, 1f, 1f);
        public Color AmbientParticleColor = new Color(0.35f, 0.85f, 1f, 0.35f);

        public Sprite GetSprite()
        {
            if (BackgroundSprite == null && !string.IsNullOrEmpty(SpriteResourcePath))
                BackgroundSprite = Resources.Load<Sprite>(SpriteResourcePath);
            return BackgroundSprite;
        }
    }
}
