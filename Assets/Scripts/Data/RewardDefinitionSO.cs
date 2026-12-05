using FruitSlash.Core;
using UnityEngine;

namespace FruitSlash.Data
{
    [CreateAssetMenu(fileName = "RewardDefinition", menuName = "Fruit Slash/Reward Definition")]
    public class RewardDefinitionSO : ScriptableObject
    {
        public string Id;
        public string Title;
        public string Description;
        public RewardStatType StatType;
        public int TargetValue;
        public int CoinReward;
    }
}
