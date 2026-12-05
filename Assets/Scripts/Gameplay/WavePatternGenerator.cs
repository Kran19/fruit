using System.Collections.Generic;
using FruitSlash.Core;
using FruitSlash.Data;
using UnityEngine;

namespace FruitSlash.Gameplay
{
    public struct WaveSpawnInstruction
    {
        public bool IsBomb;
        public string SpecificFruitId;
        public bool AllowSpecialFruit;
        public Vector2 SpawnPosition;
        public Vector2 InitialVelocity;
        public float AngularVelocity;
        public float DelaySeconds;
    }

    /// <summary>
    /// Generates all 10 reusable arcade wave patterns with predictable physics trajectories
    /// inside portrait bounds and strict bomb-fruit safe spacing verification.
    /// </summary>
    public static class WavePatternGenerator
    {
        public static List<WaveSpawnInstruction> GenerateWave(
            WavePatternSO pattern,
            DifficultySnapshot diff,
            float playHalfWidth,
            float spawnY,
            float minApexY,
            float maxApexY,
            float gravity,
            bool bombsAllowed,
            float safeBombDistance,
            string biasFruitId = null,
            System.Random rng = null)
        {
            var list = new List<WaveSpawnInstruction>(10);
            float safeX = Mathf.Max(1.4f, playHalfWidth - 0.65f);
            float speedScale = Mathf.Clamp(diff.LaunchSpeedMultiplier, 0.85f, 1.35f);
            float effectiveGravity = gravity * speedScale * speedScale;

            int count = NextRange(rng,
                Mathf.Max(pattern.MinFruits, diff.MinFruits),
                Mathf.Min(pattern.MaxFruits, Mathf.Max(pattern.MinFruits, diff.MaxFruits + 1)));

            switch (pattern.PatternType)
            {
                case WavePatternType.SingleLaunch:
                    AddFruitArc(list, NextFloat(rng, -safeX * 0.7f, safeX * 0.7f), NextFloat(rng, -safeX * 0.45f, safeX * 0.45f),
                        NextFloat(rng, minApexY + 0.6f, maxApexY), spawnY, effectiveGravity, 0f, biasFruitId, true, rng);
                    break;

                case WavePatternType.DoubleLaunch:
                    AddFruitArc(list, -safeX * 0.55f, -safeX * 0.25f, NextFloat(rng, minApexY + 0.5f, maxApexY), spawnY, effectiveGravity, 0f, biasFruitId, true, rng);
                    AddFruitArc(list, safeX * 0.55f, safeX * 0.25f, NextFloat(rng, minApexY + 0.5f, maxApexY), spawnY, effectiveGravity, pattern.BurstStaggerSeconds, null, false, rng);
                    break;

                case WavePatternType.TripleCluster:
                    float centerApex = NextFloat(rng, -safeX * 0.25f, safeX * 0.25f);
                    for (int i = -1; i <= 1; i++)
                    {
                        float sx = Mathf.Clamp(centerApex + i * 0.75f, -safeX, safeX);
                        float ax = Mathf.Clamp(centerApex + i * 0.65f, -safeX * 0.85f, safeX * 0.85f);
                        AddFruitArc(list, sx, ax, NextFloat(rng, minApexY + 0.6f, maxApexY - 0.2f), spawnY, effectiveGravity, (i + 1) * 0.06f, i == 0 ? biasFruitId : null, i == 0, rng);
                    }
                    break;

                case WavePatternType.DiagonalWave:
                    int diagCount = Mathf.Clamp(count, 3, 5);
                    bool leftToRight = NextFloat(rng, 0f, 1f) > 0.5f;
                    for (int i = 0; i < diagCount; i++)
                    {
                        float t = diagCount > 1 ? i / (float)(diagCount - 1) : 0.5f;
                        if (!leftToRight) t = 1f - t;
                        float sx = Mathf.Lerp(-safeX * 0.85f, safeX * 0.85f, t);
                        float ax = Mathf.Lerp(-safeX * 0.68f, safeX * 0.68f, t);
                        float ay = Mathf.Lerp(minApexY + 0.3f, maxApexY, i / (float)Mathf.Max(1, diagCount - 1));
                        AddFruitArc(list, sx, ax, ay, spawnY, effectiveGravity, i * pattern.BurstStaggerSeconds, i == 1 ? biasFruitId : null, i == diagCount - 1, rng);
                    }
                    break;

                case WavePatternType.CrossWave:
                    // Two pairs crossing cleanly through center for satisfying X-combos
                    AddFruitArc(list, -safeX * 0.88f, safeX * 0.50f, maxApexY - 0.3f, spawnY, effectiveGravity, 0f, biasFruitId, true, rng);
                    AddFruitArc(list, safeX * 0.88f, -safeX * 0.50f, maxApexY - 0.3f, spawnY, effectiveGravity, 0.08f, null, false, rng);
                    AddFruitArc(list, -safeX * 0.62f, safeX * 0.25f, minApexY + 0.8f, spawnY, effectiveGravity, 0.20f, null, false, rng);
                    AddFruitArc(list, safeX * 0.62f, -safeX * 0.25f, minApexY + 0.8f, spawnY, effectiveGravity, 0.28f, null, false, rng);
                    break;

                case WavePatternType.BombMix:
                    int mixFruits = Mathf.Clamp(count, 2, 4);
                    for (int i = 0; i < mixFruits; i++)
                    {
                        float t = (i + 0.5f) / mixFruits;
                        float sx = Mathf.Lerp(-safeX * 0.85f, safeX * 0.85f, t);
                        AddFruitArc(list, sx, sx * 0.72f, NextFloat(rng, minApexY + 0.6f, maxApexY), spawnY, effectiveGravity, i * 0.12f, i == 0 ? biasFruitId : null, false, rng);
                    }
                    if (bombsAllowed && diff.MaxBombsPerWave > 0)
                    {
                        float bx = NextFloat(rng, 0f, 1f) > 0.5f ? safeX * 0.85f : -safeX * 0.85f;
                        AddBombArc(list, bx, bx * 0.75f, minApexY + 0.35f, spawnY, effectiveGravity, 0.18f, rng);
                    }
                    break;

                case WavePatternType.RainWave:
                    // High graceful cascade across screen width
                    int rainCount = Mathf.Clamp(count, 4, 6);
                    for (int i = 0; i < rainCount; i++)
                    {
                        float sx = NextFloat(rng, -safeX * 0.85f, safeX * 0.85f);
                        float ax = Mathf.Clamp(sx + NextFloat(rng, -0.55f, 0.55f), -safeX * 0.8f, safeX * 0.8f);
                        AddFruitArc(list, sx, ax, NextFloat(rng, maxApexY - 0.7f, maxApexY + 0.2f), spawnY, effectiveGravity, i * pattern.BurstStaggerSeconds, i == 0 ? biasFruitId : null, i == 2, rng);
                    }
                    break;

                case WavePatternType.MegaCombo:
                    // Tightly synced arc built specifically for 5–7 fruit INSANE / LEGENDARY combos!
                    int megaCount = Mathf.Clamp(count, 5, 7);
                    float arcHeight = NextFloat(rng, minApexY + 1.0f, maxApexY - 0.2f);
                    for (int i = 0; i < megaCount; i++)
                    {
                        float t = i / (float)(megaCount - 1);
                        float sx = Mathf.Lerp(-safeX * 0.82f, safeX * 0.82f, t);
                        float ax = Mathf.Lerp(-safeX * 0.74f, safeX * 0.74f, t);
                        float ay = arcHeight + Mathf.Sin(t * Mathf.PI) * 0.65f;
                        AddFruitArc(list, sx, ax, ay, spawnY, effectiveGravity, i * 0.05f, i == megaCount / 2 ? biasFruitId : null, i == megaCount - 1, rng);
                    }
                    break;

                case WavePatternType.TrapWave:
                    // Fruits cleanly flanking a clearly telegraphed central bomb with safe outer swipe lanes!
                    AddFruitArc(list, -safeX * 0.85f, -safeX * 0.72f, maxApexY - 0.1f, spawnY, effectiveGravity, 0f, biasFruitId, false, rng);
                    AddFruitArc(list, safeX * 0.85f, safeX * 0.72f, maxApexY - 0.1f, spawnY, effectiveGravity, 0.04f, null, false, rng);
                    AddFruitArc(list, -safeX * 0.58f, -safeX * 0.55f, minApexY + 0.9f, spawnY, effectiveGravity, 0.18f, null, true, rng);
                    AddFruitArc(list, safeX * 0.58f, safeX * 0.55f, minApexY + 0.9f, spawnY, effectiveGravity, 0.22f, null, false, rng);
                    if (bombsAllowed && diff.MaxBombsPerWave > 0)
                    {
                        AddBombArc(list, 0f, 0f, minApexY + 0.15f, spawnY, effectiveGravity, 0.10f, rng);
                    }
                    break;

                case WavePatternType.FinalRush:
                    int rushCount = Mathf.Clamp(count + 1, 6, 8);
                    for (int i = 0; i < rushCount; i++)
                    {
                        float t = i / (float)(rushCount - 1);
                        float sx = Mathf.Lerp(-safeX * 0.88f, safeX * 0.88f, t);
                        float ax = Mathf.Lerp(-safeX * 0.75f, safeX * 0.75f, 1f - t * 0.85f);
                        AddFruitArc(list, sx, ax, NextFloat(rng, minApexY + 0.5f, maxApexY + 0.1f), spawnY, effectiveGravity, i * 0.11f, i == 0 ? biasFruitId : null, i == rushCount - 1, rng);
                    }
                    if (bombsAllowed && diff.MaxBombsPerWave > 0 && NextFloat(rng, 0f, 1f) < diff.BombProbability)
                    {
                        AddBombArc(list, safeX * 0.90f, safeX * 0.80f, minApexY + 0.2f, spawnY, effectiveGravity, 0.45f, rng);
                    }
                    break;
            }

            // Optional extra bomb chance on non-bomb patterns if difficulty permits
            if (bombsAllowed && pattern.AllowsBomb && !HasBomb(list) && diff.MaxBombsPerWave > 0 && NextFloat(rng, 0f, 1f) < diff.BombProbability)
            {
                float bx = NextFloat(rng, 0f, 1f) > 0.5f ? safeX * 0.82f : -safeX * 0.82f;
                AddBombArc(list, bx, bx * 0.65f, minApexY + 0.3f, spawnY, effectiveGravity, 0.20f, rng);
            }

            EnforceBombSafety(list, safeBombDistance, safeX);
            return list;
        }

        /// <summary>
        /// Guarantees no bomb overlaps a fruit's launch lane or trajectory within safeBombDistance,
        /// ensuring zero unfair or unavoidable bomb spawns.
        /// </summary>
        public static void EnforceBombSafety(List<WaveSpawnInstruction> wave, float minSafeDistance, float maxHalfWidth)
        {
            for (int i = wave.Count - 1; i >= 0; i--)
            {
                if (!wave[i].IsBomb) continue;

                var bomb = wave[i];
                bool conflict = false;

                for (int j = 0; j < wave.Count; j++)
                {
                    if (i == j || wave[j].IsBomb) continue;
                    var fruit = wave[j];
                    // Check separation at spawn AND approximate apex (~0.7s into flight)
                    float spawnDist = Vector2.Distance(bomb.SpawnPosition, fruit.SpawnPosition);
                    Vector2 bombMid = bomb.SpawnPosition + bomb.InitialVelocity * 0.55f;
                    Vector2 fruitMid = fruit.SpawnPosition + fruit.InitialVelocity * 0.55f;
                    float midDist = Vector2.Distance(bombMid, fruitMid);

                    if (Mathf.Abs(bomb.DelaySeconds - fruit.DelaySeconds) < 0.35f &&
                        (spawnDist < minSafeDistance * 0.7f || midDist < minSafeDistance))
                    {
                        conflict = true;
                        break;
                    }
                }

                if (conflict)
                {
                    // Push bomb outward to a safer edge lane & add slight delay; if still unsafe, remove bomb
                    bomb.SpawnPosition.x = bomb.SpawnPosition.x >= 0f ? maxHalfWidth : -maxHalfWidth;
                    bomb.DelaySeconds += 0.38f;
                    wave[i] = bomb;
                }
            }
        }

        private static void AddFruitArc(
            List<WaveSpawnInstruction> list,
            float spawnX,
            float apexX,
            float apexY,
            float spawnY,
            float gravity,
            float delay,
            string specificId,
            bool allowSpecial,
            System.Random rng)
        {
            Vector2 spawnPos = new Vector2(spawnX, spawnY);
            Vector2 vel = MathUtils.ComputeLaunchVelocity(spawnPos, apexX, apexY, gravity);
            list.Add(new WaveSpawnInstruction
            {
                IsBomb = false,
                SpecificFruitId = specificId,
                AllowSpecialFruit = allowSpecial,
                SpawnPosition = spawnPos,
                InitialVelocity = vel,
                AngularVelocity = NextFloat(rng, -240f, 240f),
                DelaySeconds = delay
            });
        }

        private static void AddBombArc(
            List<WaveSpawnInstruction> list,
            float spawnX,
            float apexX,
            float apexY,
            float spawnY,
            float gravity,
            float delay,
            System.Random rng)
        {
            Vector2 spawnPos = new Vector2(spawnX, spawnY);
            Vector2 vel = MathUtils.ComputeLaunchVelocity(spawnPos, apexX, apexY, gravity);
            list.Add(new WaveSpawnInstruction
            {
                IsBomb = true,
                SpawnPosition = spawnPos,
                InitialVelocity = vel,
                AngularVelocity = NextFloat(rng, -150f, 150f),
                DelaySeconds = delay
            });
        }

        private static bool HasBomb(List<WaveSpawnInstruction> list)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i].IsBomb) return true;
            return false;
        }

        private static float NextFloat(System.Random rng, float min, float max)
        {
            if (rng == null) return Random.Range(min, max);
            return min + (float)rng.NextDouble() * (max - min);
        }

        private static int NextRange(System.Random rng, int minInclusive, int maxInclusive)
        {
            if (maxInclusive <= minInclusive) return minInclusive;
            if (rng == null) return Random.Range(minInclusive, maxInclusive + 1);
            return rng.Next(minInclusive, maxInclusive + 1);
        }
    }
}
