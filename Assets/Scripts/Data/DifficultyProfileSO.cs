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
        [Header("Score-Based Tiers (0-50, 50-150, 150-300, 300-500, 500+)")]
        public DifficultyTier[] Tiers = new[]
        {
            new DifficultyTier
            {
                TierName = "Beginner",
                MinScore = 0,
                MinFruitsPerWave = 1,
                MaxFruitsPerWave = 2,
                SpawnIntervalMin = 1.65f,
                SpawnIntervalMax = 2.15f,
                LaunchSpeedMultiplier = 0.94f,
                TrajectorySpread = 0.35f,
                BombProbability = 0.05f,
                MaxBombsPerWave = 1,
                MinReactionWindowSeconds = 1.35f
            },
            new DifficultyTier
            {
                TierName = "Easy-Medium",
                MinScore = 50,
                MinFruitsPerWave = 2,
                MaxFruitsPerWave = 3,
                SpawnIntervalMin = 1.40f,
                SpawnIntervalMax = 1.85f,
                LaunchSpeedMultiplier = 1.0f,
                TrajectorySpread = 0.50f,
                BombProbability = 0.14f,
                MaxBombsPerWave = 1,
                MinReactionWindowSeconds = 1.25f
            },
            new DifficultyTier
            {
                TierName = "Medium",
                MinScore = 150,
                MinFruitsPerWave = 2,
                MaxFruitsPerWave = 4,
                SpawnIntervalMin = 1.18f,
                SpawnIntervalMax = 1.60f,
                LaunchSpeedMultiplier = 1.06f,
                TrajectorySpread = 0.65f,
                BombProbability = 0.22f,
                MaxBombsPerWave = 1,
                MinReactionWindowSeconds = 1.15f
            },
            new DifficultyTier
            {
                TierName = "Hard",
                MinScore = 300,
                MinFruitsPerWave = 3,
                MaxFruitsPerWave = 5,
                SpawnIntervalMin = 0.98f,
                SpawnIntervalMax = 1.38f,
                LaunchSpeedMultiplier = 1.13f,
                TrajectorySpread = 0.78f,
                BombProbability = 0.28f,
                MaxBombsPerWave = 2,
                MinReactionWindowSeconds = 1.05f
            },
            new DifficultyTier
            {
                TierName = "Expert",
                MinScore = 500,
                MinFruitsPerWave = 4,
                MaxFruitsPerWave = 6,
                SpawnIntervalMin = 0.84f,
                SpawnIntervalMax = 1.18f,
                LaunchSpeedMultiplier = 1.20f,
                TrajectorySpread = 0.88f,
                BombProbability = 0.33f,
                MaxBombsPerWave = 2,
                MinReactionWindowSeconds = 0.95f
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
