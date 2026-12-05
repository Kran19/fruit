using UnityEngine;

namespace FruitSlash.Data
{
    [CreateAssetMenu(fileName = "ChallengeLevel", menuName = "Fruit Slash/Challenge Level")]
    public class ChallengeLevelSO : ScriptableObject
    {
        public int LevelIndex = 1;
        public string Title = "Fresh Start";
        public string Description = "Score 80 points before time runs out!";

        [Header("Objectives")]
        public int TargetScore = 80;
        public string RequiredFruitId = "";
        public int RequiredFruitCount = 0;

        [Header("Constraints")]
        public float TimeLimitSeconds = 45f;
        public int MaxMisses = 4;
        public bool BombsEnabled = false;

        [Header("Difficulty & Rewards")]
        public int DifficultyScoreOffset = 0;
        public int RewardCoins = 50;
        public int TwoStarBonusScore = 30;
        public int ThreeStarBonusScore = 70;

        public string GetObjectiveSummary()
        {
            if (!string.IsNullOrEmpty(RequiredFruitId) && RequiredFruitCount > 0)
            {
                return $"Score {TargetScore} & Slice {RequiredFruitCount} {Capitalize(RequiredFruitId)}";
            }
            return $"Reach {TargetScore} Points in {Mathf.RoundToInt(TimeLimitSeconds)}s";
        }

        private static string Capitalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return char.ToUpper(s[0]) + s.Substring(1);
        }
    }
}
