using FruitSlash.Core;
using UnityEngine;

namespace FruitSlash.Data
{
    [CreateAssetMenu(fileName = "WavePattern", menuName = "Fruit Slash/Wave Pattern")]
    public class WavePatternSO : ScriptableObject
    {
        public WavePatternType PatternType;
        public string DisplayName;
        [Range(0, 4)] public int MinDifficultyTier = 0;
        public float SelectionWeight = 1.0f;
        public int MinFruits = 1;
        public int MaxFruits = 3;
        public bool AllowsBomb = false;
        public float BurstStaggerSeconds = 0.14f;
        public float MinReactionWindowSeconds = 1.10f;
    }
}
