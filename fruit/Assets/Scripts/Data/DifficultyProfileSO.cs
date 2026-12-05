using System;
using UnityEngine;

namespace FruitSlash.Data
{
    [Serializable]
    public struct DifficultyTier
    {
        public string TierName;
        public int MinScore;
        public int MinFruitsPerWave;
        public int MaxFruitsPerWave;
        public float SpawnIntervalMin;
        public float SpawnIntervalMax;
        public float LaunchSpeedMultiplier;
        public float TrajectorySpread;
        public float BombProbability;
        public int MaxBombsPerWave;
        public float MinReactionWindowSeconds;
    }

    [CreateAssetMenu(fileName = "DifficultyProfile", menuName = "Fruit Slash/Difficulty Profile")]
    public class DifficultyProfileSO : ScriptableObject
    {
        [Header("Score-Based Tiers (Easy -> Easy-Medium -> Medium -> Hard -> Expert)")]
        public DifficultyTier[] Tiers = new[]
        {
            new DifficultyTier
            {
                TierName = "Beginner",
                MinScore = 0,
                MinFruitsPerWave = 1,
                MaxFruitsPerWave = 2,
                SpawnIntervalMin = 1.90f,
                SpawnIntervalMax = 2.35f,
                LaunchSpeedMultiplier = 0.86f,
                TrajectorySpread = 0.45f,
                BombProbability = 0.04f,
                MaxBombsPerWave = 1,
                MinReactionWindowSeconds = 1.55f
            },
            new DifficultyTier
            {
                TierName = "Easy-Medium",
                MinScore = 60,
                MinFruitsPerWave = 2,
                MaxFruitsPerWave = 3,
                SpawnIntervalMin = 1.60f,
                SpawnIntervalMax = 1.98f,
                LaunchSpeedMultiplier = 0.94f,
                TrajectorySpread = 0.60f,
                BombProbability = 0.11f,
                MaxBombsPerWave = 1,
                MinReactionWindowSeconds = 1.40f
            },
            new DifficultyTier
            {
                TierName = "Medium",
                MinScore = 160,
                MinFruitsPerWave = 2,
                MaxFruitsPerWave = 4,
                SpawnIntervalMin = 1.34f,
                SpawnIntervalMax = 1.68f,
                LaunchSpeedMultiplier = 1.02f,
                TrajectorySpread = 0.72f,
                BombProbability = 0.18f,
                MaxBombsPerWave = 1,
                MinReactionWindowSeconds = 1.25f
            },
            new DifficultyTier
            {
                TierName = "Hard",
                MinScore = 320,
                MinFruitsPerWave = 3,
                MaxFruitsPerWave = 5,
                SpawnIntervalMin = 1.12f,
                SpawnIntervalMax = 1.44f,
                LaunchSpeedMultiplier = 1.10f,
                TrajectorySpread = 0.82f,
                BombProbability = 0.25f,
                MaxBombsPerWave = 2,
                MinReactionWindowSeconds = 1.12f
            },
            new DifficultyTier
            {
                TierName = "Expert",
                MinScore = 520,
                MinFruitsPerWave = 4,
                MaxFruitsPerWave = 6,
                SpawnIntervalMin = 0.92f,
                SpawnIntervalMax = 1.22f,
                LaunchSpeedMultiplier = 1.18f,
                TrajectorySpread = 0.90f,
                BombProbability = 0.31f,
                MaxBombsPerWave = 2,
                MinReactionWindowSeconds = 1.00f
            }
        };

        [Header("Dynamic Adaptation")]
        [Tooltip("Extra difficulty scaling per minute survived.")]
        public float TimePressurePerMinute = 0.12f;
        [Tooltip("Maximum extra speed multiplier from time & performance.")]
        public float MaxDynamicSpeedBonus = 0.22f;
        [Tooltip("How much spawn interval stretches when player recently missed a fruit (fair recovery).")]
        public float RecentMissReliefSeconds = 0.30f;
        [Tooltip("Extreme Survival mode starts faster and ramps steeper while preserving reaction windows.")]
        public float ExtremeSpeedBonus = 0.12f;
        public float ExtremeIntervalMultiplier = 0.84f;
        public float ExtremeBombProbabilityBonus = 0.08f;
        public float SafeMinimumBombFruitDistance = 1.35f;
    }
}
