using System.Collections.Generic;
using FruitSlash.Core;
using FruitSlash.Data;
using UnityEngine;

namespace FruitSlash.Gameplay
{
    public struct DifficultySnapshot
    {
        public int TierIndex;
        public string TierName;
        public int MinFruits;
        public int MaxFruits;
        public float SpawnInterval;
        public float LaunchSpeedMultiplier;
        public float TrajectorySpread;
        public float BombProbability;
        public int MaxBombsPerWave;
        public float MinReactionWindow;
    }

    public struct DifficultyInput
    {
        public int Score;
        public float TimeSurvivedSeconds;
        public GameModeType Mode;
        public int RecentMisses;
        public int HighestCombo;
        public float AccuracyPercent;
        public bool BombsAllowedByMode;
        public int ChallengeDifficultyOffset;
    }

    /// <summary>
    /// Fair, smooth, data-driven difficulty director adapting to score, time survived, mode,
    /// recent missed fruits, player performance, and wave history.
    /// </summary>
    public class DifficultyDirector
    {
        private readonly DifficultyProfileSO _profile;
        private readonly List<WavePatternSO> _wavePatterns;
        private readonly Queue<WavePatternType> _recentHistory = new Queue<WavePatternType>(5);

        public IReadOnlyCollection<WavePatternType> RecentHistory => _recentHistory;

        public DifficultyDirector(DifficultyProfileSO profile, List<WavePatternSO> wavePatterns)
        {
            _profile = profile != null ? profile : ScriptableObject.CreateInstance<DifficultyProfileSO>();
            _wavePatterns = wavePatterns ?? new List<WavePatternSO>();
        }

        public void Reset()
        {
            _recentHistory.Clear();
        }

        public DifficultySnapshot Evaluate(DifficultyInput input)
        {
            int effectiveScore = Mathf.Max(0, input.Score + input.ChallengeDifficultyOffset);
            if (input.Mode == GameModeType.ExtremeSurvival)
            {
                // Extreme ramps faster based on survival time too
                effectiveScore += Mathf.RoundToInt(input.TimeSurvivedSeconds * 5.5f);
            }

            int tierIdx = 0;
            var tiers = _profile.Tiers;
            for (int i = tiers.Length - 1; i >= 0; i--)
            {
                if (effectiveScore >= tiers[i].MinScore)
                {
                    tierIdx = i;
                    break;
                }
            }

            DifficultyTier baseTier = tiers[tierIdx];

            // Smooth interpolation toward next tier so difficulty NEVER jumps abruptly!
            float intraTierT = 0f;
            DifficultyTier nextTier = baseTier;
            if (tierIdx < tiers.Length - 1)
            {
                nextTier = tiers[tierIdx + 1];
                int span = Mathf.Max(1, nextTier.MinScore - baseTier.MinScore);
                intraTierT = Mathf.Clamp01((effectiveScore - baseTier.MinScore) / (float)span);
            }

            float timeMinutes = input.TimeSurvivedSeconds / 60f;
            float perfBonus = input.AccuracyPercent >= 88f && input.HighestCombo >= 4 ? 0.06f : 0f;
            float dynamicSpeed = Mathf.Min(_profile.MaxDynamicSpeedBonus, timeMinutes * _profile.TimePressurePerMinute + perfBonus);

            // Adaptive relief if player recently missed fruits -> keeps game fair and recovers flow!
            float missRelief = Mathf.Clamp(input.RecentMisses, 0, 3) * _profile.RecentMissReliefSeconds;
            float bombRelief = input.RecentMisses > 0 ? 0.55f : 1.0f;

            float intervalMin = Mathf.Lerp(baseTier.SpawnIntervalMin, nextTier.SpawnIntervalMin, intraTierT);
            float intervalMax = Mathf.Lerp(baseTier.SpawnIntervalMax, nextTier.SpawnIntervalMax, intraTierT);
            float interval = (intervalMin + intervalMax) * 0.5f + missRelief;

            float speedMult = Mathf.Lerp(baseTier.LaunchSpeedMultiplier, nextTier.LaunchSpeedMultiplier, intraTierT) + dynamicSpeed;
            float spread = Mathf.Lerp(baseTier.TrajectorySpread, nextTier.TrajectorySpread, intraTierT);
            float bombProb = Mathf.Lerp(baseTier.BombProbability, nextTier.BombProbability, intraTierT) * bombRelief;
            float minReaction = Mathf.Lerp(baseTier.MinReactionWindowSeconds, nextTier.MinReactionWindowSeconds, intraTierT);

            if (input.Mode == GameModeType.ExtremeSurvival)
            {
                interval *= _profile.ExtremeIntervalMultiplier;
                speedMult += _profile.ExtremeSpeedBonus;
                bombProb += _profile.ExtremeBombProbabilityBonus;
                minReaction = Mathf.Max(0.88f, minReaction - 0.08f);
            }
            else if (input.Mode == GameModeType.Zen)
            {
                bombProb = 0f;
                interval *= 1.06f;
                speedMult *= 0.94f;
            }

            if (!input.BombsAllowedByMode)
            {
                bombProb = 0f;
            }

            // Guarantee fair playable floor/ceiling
            interval = Mathf.Clamp(interval, 0.72f, 2.50f);
            speedMult = Mathf.Clamp(speedMult, 0.85f, 1.38f);
            bombProb = Mathf.Clamp(bombProb, 0f, 0.42f);

            int minFruits = baseTier.MinFruitsPerWave;
            int maxFruits = baseTier.MaxFruitsPerWave;
            if (input.Mode == GameModeType.Zen)
            {
                // Keep Zen flowing with satisfying multi-fruit combo arcs for the full 90 seconds
                minFruits = Mathf.Max(2, minFruits);
                maxFruits = Mathf.Max(4, maxFruits);
            }

            return new DifficultySnapshot
            {
                TierIndex = tierIdx,
                TierName = baseTier.TierName,
                MinFruits = minFruits,
                MaxFruits = maxFruits,
                SpawnInterval = interval,
                LaunchSpeedMultiplier = speedMult,
                TrajectorySpread = Mathf.Clamp01(spread),
                BombProbability = bombProb,
                MaxBombsPerWave = input.BombsAllowedByMode ? baseTier.MaxBombsPerWave : 0,
                MinReactionWindow = minReaction
            };
        }

        public WavePatternSO SelectNextWavePattern(DifficultySnapshot snapshot, bool bombsAllowed, System.Random rng = null)
        {
            if (_wavePatterns.Count == 0) return null;

            bool lastWasHazard = _recentHistory.Count > 0 && IsHazardHeavy(PeekLatest());
            float totalWeight = 0f;
            var eligible = new List<WavePatternSO>(_wavePatterns.Count);

            for (int i = 0; i < _wavePatterns.Count; i++)
            {
                var p = _wavePatterns[i];
                if (p.MinDifficultyTier > snapshot.TierIndex) continue;
                if (!bombsAllowed && (p.PatternType == WavePatternType.BombMix || p.PatternType == WavePatternType.TrapWave))
                    continue;
                if (lastWasHazard && IsHazardHeavy(p.PatternType))
                    continue; // Never chain consecutive BombMix / TrapWave!

                float weight = p.SelectionWeight;
                if (_recentHistory.Contains(p.PatternType))
                {
                    weight *= 0.35f; // Encourage variety across all 10 patterns
                }

                eligible.Add(p);
                totalWeight += weight;
            }

            if (eligible.Count == 0)
            {
                eligible.Add(_wavePatterns[0]);
                totalWeight = 1f;
            }

            float roll = (float)(rng != null ? rng.NextDouble() : Random.value) * totalWeight;
            float accum = 0f;
            WavePatternSO chosen = eligible[eligible.Count - 1];

            for (int i = 0; i < eligible.Count; i++)
            {
                float w = eligible[i].SelectionWeight * (_recentHistory.Contains(eligible[i].PatternType) ? 0.35f : 1f);
                accum += w;
                if (roll <= accum)
                {
                    chosen = eligible[i];
                    break;
                }
            }

            RecordHistory(chosen.PatternType);
            return chosen;
        }

        private void RecordHistory(WavePatternType type)
        {
            if (_recentHistory.Count >= 4) _recentHistory.Dequeue();
            _recentHistory.Enqueue(type);
        }

        private WavePatternType PeekLatest()
        {
            WavePatternType last = WavePatternType.SingleLaunch;
            foreach (var item in _recentHistory) last = item;
            return last;
        }

        private static bool IsHazardHeavy(WavePatternType type)
        {
            return type == WavePatternType.BombMix || type == WavePatternType.TrapWave;
        }
    }
}
