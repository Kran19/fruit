using System;
using UnityEngine;

namespace FruitSlash.Data
{
    [Serializable]
    public struct ComboTierDefinition
    {
        public int MinFruits;
        public string Label;
        public float ScoreMultiplier;
        public int FlatBonus;
        public Color TierColor;
        public int ChimeIndex;
    }

    [CreateAssetMenu(fileName = "ComboConfig", menuName = "Fruit Slash/Combo Config")]
    public class ComboConfigSO : ScriptableObject
    {
        [Tooltip("Maximum seconds between sliced fruits to remain in the same combo chain.")]
        public float ComboWindowSeconds = 0.32f;

        [Tooltip("Minimum number of fruits sliced in one combo window to trigger a combo callout.")]
        public int MinComboFruits = 3;

        public ComboTierDefinition[] Tiers = new[]
        {
            new ComboTierDefinition { MinFruits = 3, Label = "NICE!", ScoreMultiplier = 1.5f, FlatBonus = 15, TierColor = new Color(0.36f, 0.90f, 0.18f), ChimeIndex = 0 },
            new ComboTierDefinition { MinFruits = 4, Label = "GREAT!", ScoreMultiplier = 2.0f, FlatBonus = 30, TierColor = new Color(0.22f, 0.86f, 1.0f), ChimeIndex = 1 },
            new ComboTierDefinition { MinFruits = 5, Label = "AMAZING!", ScoreMultiplier = 2.5f, FlatBonus = 50, TierColor = new Color(1.0f, 0.55f, 0.10f), ChimeIndex = 2 },
            new ComboTierDefinition { MinFruits = 6, Label = "FRUIT MASTER!", ScoreMultiplier = 3.0f, FlatBonus = 75, TierColor = new Color(1.0f, 0.18f, 0.36f), ChimeIndex = 3 },
            new ComboTierDefinition { MinFruits = 7, Label = "INSANE COMBO!", ScoreMultiplier = 4.0f, FlatBonus = 110, TierColor = new Color(0.82f, 0.28f, 1.0f), ChimeIndex = 4 },
            new ComboTierDefinition { MinFruits = 8, Label = "LEGENDARY!", ScoreMultiplier = 5.0f, FlatBonus = 160, TierColor = new Color(1.0f, 0.90f, 0.0f), ChimeIndex = 5 },
        };

        public bool TryGetTier(int fruitCount, out ComboTierDefinition tier, out int tierIndex)
        {
            tier = default;
            tierIndex = -1;
            if (fruitCount < MinComboFruits || Tiers == null || Tiers.Length == 0)
            {
                return false;
            }

            for (int i = Tiers.Length - 1; i >= 0; i--)
            {
                if (fruitCount >= Tiers[i].MinFruits)
                {
                    tier = Tiers[i];
                    tierIndex = i;
                    return true;
                }
            }

            return false;
        }
    }
}
