using FruitSlash.Core;
using UnityEngine;

namespace FruitSlash.Data
{
    [CreateAssetMenu(fileName = "FruitDefinition", menuName = "Fruit Slash/Fruit Definition")]
    public class FruitDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        public string Id = "watermelon";
        public string DisplayName = "Watermelon";
        public int Points = 10;
        public int SpawnWeight = 10;

        [Header("Physics & Size")]
        public float CollisionRadius = 0.62f;
        public float VisualScale = 0.85f;
        public float GravityScale = 1.0f;
        public float LaunchSpeedMultiplier = 1.0f;

        [Header("Visuals")]
        public Color JuiceColor = new Color(1f, 0.18f, 0.36f, 1f);
        public Color RindColor = new Color(0.18f, 0.78f, 0.28f, 1f);
        public Sprite WholeSprite;
        public Sprite LeftHalfSprite;
        public Sprite RightHalfSprite;
        public string WholeSpriteResourcePath;
        public string LeftHalfSpriteResourcePath;
        public string RightHalfSpriteResourcePath;

        [Header("Audio")]
        public float SlicePitch = 1.0f;
        public FruitImpactSoundType ImpactSound = FruitImpactSoundType.Wet;

        [Header("Special / Power-Up")]
        public bool IsBonusFruit;
        public PowerUpType PowerUp = PowerUpType.None;
        public float PowerUpDuration = 6.0f;

        public Sprite GetWholeSprite()
        {
            if (WholeSprite == null && !string.IsNullOrEmpty(WholeSpriteResourcePath))
                WholeSprite = Resources.Load<Sprite>(WholeSpriteResourcePath);
            return WholeSprite;
        }

        public Sprite GetLeftHalfSprite()
        {
            if (LeftHalfSprite == null && !string.IsNullOrEmpty(LeftHalfSpriteResourcePath))
                LeftHalfSprite = Resources.Load<Sprite>(LeftHalfSpriteResourcePath);
            return LeftHalfSprite;
        }

        public Sprite GetRightHalfSprite()
        {
            if (RightHalfSprite == null && !string.IsNullOrEmpty(RightHalfSpriteResourcePath))
                RightHalfSprite = Resources.Load<Sprite>(RightHalfSpriteResourcePath);
            return RightHalfSprite;
        }
    }
}
