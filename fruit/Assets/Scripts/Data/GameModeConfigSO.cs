using FruitSlash.Core;
using UnityEngine;

namespace FruitSlash.Data
{
    [CreateAssetMenu(fileName = "GameModeConfig", menuName = "Fruit Slash/Game Mode Config")]
    public class GameModeConfigSO : ScriptableObject
    {
        public GameModeType ModeType = GameModeType.Classic;
        public string DisplayName = "CLASSIC";
        public string Subtitle = "3 Lives • Avoid Bombs • Pure Precision";
        public Color AccentColor = new Color(1f, 0.18f, 0.36f, 1f);
        [Tooltip("Resources path of the large fruit illustration shown on this mode's menu card.")]
        public string CardArtPath = "FruitSlash/Art/Fruits/watermelon_whole";

        [Header("Lives & Timer")]
        public bool UseLives = true;
        public int InitialLives = 3;
        public bool UseTimer = false;
        public float SessionDurationSeconds = 60f;
        public bool EndlessZenOption = false;

        [Header("Bombs & Power-Ups")]
        public bool BombsEnabled = true;
        public BombRuleType BombRule = BombRuleType.InstantGameOver;
        public int BombScorePenalty = 10;
        public bool PowerUpsEnabled = false;
        public bool BonusFruitsEnabled = true;

        [Header("Rewards")]
        public float CoinRewardMultiplier = 1.0f;
        public float XpMultiplier = 1.0f;
    }
}
