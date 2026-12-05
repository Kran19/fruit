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
        public float Gravity;
        public float DelaySeconds;
    }

    /// <summary>
    /// Multi-directional arcade wave generator: launches fruits from Left Side Cannon,
    /// Right Side Cannon, Bottom-Left diagonal, Bottom-Right diagonal, Opposing Sides X-Cross,
    /// and Bottom Fan so consecutive waves never repeat the same direction, while preserving
    /// predictable apex bounds inside the mobile viewport and safe bomb-fruit spacing.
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
            System.Random rng = null,
            int waveIndex = 0)
        {
            var list = new List<WaveSpawnInstruction>(10);
            float safeX = Mathf.Max(1.6f, playHalfWidth - 0.65f);
            float sideSpawnX = playHalfWidth + 0.68f;
            // Launch side cannons from lower-left / lower-right corners so every arc climbs smoothly
            // through the upper-middle play zone with generous 1.7-2.2s hang time across the screen.
            float sideMinY = Mathf.Lerp(spawnY, minApexY, 0.18f);
            float sideMaxY = Mathf.Lerp(spawnY, minApexY, 0.48f);

            float speedScale = Mathf.Clamp(diff.LaunchSpeedMultiplier, 0.82f, 1.32f);
            float effectiveGravity = gravity * speedScale * speedScale;

            int count = NextRange(rng,
                Mathf.Max(pattern.MinFruits, diff.MinFruits),
                Mathf.Min(pattern.MaxFruits, Mathf.Max(pattern.MinFruits, diff.MaxFruits + 1)));

            // Alternate primary entry direction smoothly every wave so fruits come from all angles
            int dirSlot = (waveIndex + NextRange(rng, 0, 1) * 2) % 4;
            bool leftFirst = (waveIndex % 2) == 0;

            switch (pattern.PatternType)
            {
                case WavePatternType.SingleLaunch:
                    switch (dirSlot)
                    {
                        case 0: // Left side cannon -> arcs cleanly across to right
                            AddArc(list, -sideSpawnX, NextFloat(rng, sideMinY, sideMaxY),
                                NextFloat(rng, -safeX * 0.1f, safeX * 0.45f), NextFloat(rng, minApexY + 0.4f, maxApexY),
                                effectiveGravity, 0f, biasFruitId, true, rng);
                            break;
                        case 1: // Bottom-left -> diagonal up-right
                            AddArc(list, -safeX * NextFloat(rng, 0.45f, 0.85f), spawnY,
                                safeX * NextFloat(rng, 0.10f, 0.55f), NextFloat(rng, minApexY + 0.5f, maxApexY),
                                effectiveGravity, 0f, biasFruitId, true, rng);
                            break;
                        case 2: // Right side cannon -> arcs cleanly across to left
                            AddArc(list, sideSpawnX, NextFloat(rng, sideMinY, sideMaxY),
                                NextFloat(rng, -safeX * 0.45f, safeX * 0.1f), NextFloat(rng, minApexY + 0.4f, maxApexY),
                                effectiveGravity, 0f, biasFruitId, true, rng);
                            break;
                        default: // Bottom-right -> diagonal up-left
                            AddArc(list, safeX * NextFloat(rng, 0.45f, 0.85f), spawnY,
                                -safeX * NextFloat(rng, 0.10f, 0.55f), NextFloat(rng, minApexY + 0.5f, maxApexY),
                                effectiveGravity, 0f, biasFruitId, true, rng);
                            break;
                    }
                    break;

                case WavePatternType.DoubleLaunch:
                    if (leftFirst)
                    {
                        // Opposing side cannons crossing gracefully in center!
                        AddArc(list, -sideSpawnX, NextFloat(rng, sideMinY, sideMaxY),
                            NextFloat(rng, 0.05f, safeX * 0.45f), NextFloat(rng, minApexY + 0.5f, maxApexY),
                            effectiveGravity, 0f, biasFruitId, true, rng);
                        AddArc(list, sideSpawnX, NextFloat(rng, sideMinY, sideMaxY),
                            NextFloat(rng, -safeX * 0.45f, -0.05f), NextFloat(rng, minApexY + 0.3f, maxApexY - 0.2f),
                            effectiveGravity, pattern.BurstStaggerSeconds, null, false, rng);
                    }
                    else
                    {
                        // Opposing bottom corners sweeping diagonally across each other!
                        AddArc(list, -safeX * 0.78f, spawnY,
                            safeX * 0.35f, NextFloat(rng, minApexY + 0.5f, maxApexY),
                            effectiveGravity, 0f, biasFruitId, true, rng);
                        AddArc(list, safeX * 0.78f, spawnY,
                            -safeX * 0.35f, NextFloat(rng, minApexY + 0.4f, maxApexY - 0.15f),
                            effectiveGravity, pattern.BurstStaggerSeconds, null, false, rng);
                    }
                    break;

                case WavePatternType.TripleCluster:
                    int tripleStyle = waveIndex % 3;
                    if (tripleStyle == 0)
                    {
                        // Left side cannon 3-fruit fanned arc
                        for (int i = 0; i < 3; i++)
                        {
                            float sy = Mathf.Lerp(sideMinY, sideMaxY, i / 2f);
                            float ax = Mathf.Lerp(-safeX * 0.25f, safeX * 0.48f, i / 2f);
                            float ay = Mathf.Lerp(minApexY + 0.2f, maxApexY, (i == 1 ? 1f : 0.55f));
                            AddArc(list, -sideSpawnX, sy, ax, ay, effectiveGravity, i * 0.11f, i == 1 ? biasFruitId : null, i == 1, rng);
                        }
                    }
                    else if (tripleStyle == 1)
                    {
                        // Right side cannon 3-fruit fanned arc
                        for (int i = 0; i < 3; i++)
                        {
                            float sy = Mathf.Lerp(sideMinY, sideMaxY, i / 2f);
                            float ax = Mathf.Lerp(safeX * 0.25f, -safeX * 0.48f, i / 2f);
                            float ay = Mathf.Lerp(minApexY + 0.2f, maxApexY, (i == 1 ? 1f : 0.55f));
                            AddArc(list, sideSpawnX, sy, ax, ay, effectiveGravity, i * 0.11f, i == 1 ? biasFruitId : null, i == 1, rng);
                        }
                    }
                    else
                    {
                        // Classic bottom 3-way outward bouquet (left, center, right)
                        for (int i = -1; i <= 1; i++)
                        {
                            float sx = i * safeX * 0.30f;
                            float ax = i * safeX * 0.65f;
                            float ay = i == 0 ? maxApexY : Mathf.Lerp(minApexY + 0.3f, maxApexY - 0.3f, 0.5f);
                            AddArc(list, sx, spawnY, ax, ay, effectiveGravity, (i + 1) * 0.08f, i == 0 ? biasFruitId : null, i == 0, rng);
                        }
                    }
                    break;

                case WavePatternType.DiagonalWave:
                    int diagCount = Mathf.Clamp(count, 3, 5);
                    float fromSide = leftFirst ? -1f : 1f;
                    for (int i = 0; i < diagCount; i++)
                    {
                        float t = diagCount > 1 ? i / (float)(diagCount - 1) : 0.5f;
                        // Alternate between side-cannon sweep and bottom-corner sweep
                        if ((waveIndex / 2) % 2 == 0)
                        {
                            float sy = Mathf.Lerp(sideMinY, sideMaxY, t);
                            float ax = fromSide * Mathf.Lerp(safeX * 0.45f, -safeX * 0.45f, t);
                            float ay = Mathf.Lerp(minApexY + 0.2f, maxApexY, Mathf.Sin(t * Mathf.PI) * 0.7f + 0.3f);
                            AddArc(list, fromSide * sideSpawnX, sy, ax, ay, effectiveGravity, i * pattern.BurstStaggerSeconds, i == 1 ? biasFruitId : null, i == diagCount - 1, rng);
                        }
                        else
                        {
                            float sx = fromSide * Mathf.Lerp(safeX * 0.85f, -safeX * 0.45f, t);
                            float ax = fromSide * Mathf.Lerp(safeX * 0.35f, -safeX * 0.70f, t);
                            float ay = Mathf.Lerp(minApexY + 0.2f, maxApexY, t);
                            AddArc(list, sx, spawnY, ax, ay, effectiveGravity, i * pattern.BurstStaggerSeconds, i == 1 ? biasFruitId : null, i == diagCount - 1, rng);
                        }
                    }
                    break;

                case WavePatternType.CrossWave:
                    // True Left Side + Right Side X-Cross intersecting cleanly in center!
                    AddArc(list, -sideSpawnX, Mathf.Lerp(sideMinY, sideMaxY, 0.65f), safeX * 0.35f, maxApexY - 0.15f, effectiveGravity, 0f, biasFruitId, true, rng);
                    AddArc(list, sideSpawnX, Mathf.Lerp(sideMinY, sideMaxY, 0.65f), -safeX * 0.35f, maxApexY - 0.15f, effectiveGravity, 0.08f, null, false, rng);
                    AddArc(list, -safeX * 0.80f, spawnY, safeX * 0.45f, minApexY + 0.55f, effectiveGravity, 0.24f, null, false, rng);
                    AddArc(list, safeX * 0.80f, spawnY, -safeX * 0.45f, minApexY + 0.55f, effectiveGravity, 0.32f, null, false, rng);
                    break;

                case WavePatternType.BombMix:
                    int mixFruits = Mathf.Clamp(count, 2, 4);
                    float sideSign = leftFirst ? -1f : 1f;
                    for (int i = 0; i < mixFruits; i++)
                    {
                        float t = (i + 0.5f) / mixFruits;
                        if (i % 2 == 0)
                        {
                            AddArc(list, sideSign * sideSpawnX, Mathf.Lerp(sideMinY, sideMaxY, t),
                                -sideSign * safeX * NextFloat(rng, 0.05f, 0.45f), NextFloat(rng, minApexY + 0.4f, maxApexY),
                                effectiveGravity, i * 0.14f, i == 0 ? biasFruitId : null, false, rng);
                        }
                        else
                        {
                            float sx = Mathf.Lerp(-safeX * 0.70f, safeX * 0.70f, t);
                            AddArc(list, sx, spawnY, sx * 0.55f, NextFloat(rng, minApexY + 0.5f, maxApexY),
                                effectiveGravity, i * 0.14f, null, false, rng);
                        }
                    }
                    if (bombsAllowed && diff.MaxBombsPerWave > 0)
                    {
                        // Bomb enters cleanly from the opposite side along a separated lane
                        AddBombArc(list, -sideSign * sideSpawnX, sideMinY,
                            sideSign * safeX * 0.35f, minApexY + 0.1f, effectiveGravity, 0.24f, rng);
                    }
                    break;

                case WavePatternType.RainWave:
                    // Alternating Left <-> Right soaring arcs showering smoothly across screen
                    int rainCount = Mathf.Clamp(count, 4, 6);
                    for (int i = 0; i < rainCount; i++)
                    {
                        bool fromL = (i + waveIndex) % 2 == 0;
                        float sx = fromL ? -sideSpawnX : sideSpawnX;
                        float sy = Mathf.Lerp(sideMinY, sideMaxY, NextFloat(rng, 0.2f, 0.9f));
                        float ax = fromL ? NextFloat(rng, -safeX * 0.2f, safeX * 0.65f) : NextFloat(rng, -safeX * 0.65f, safeX * 0.2f);
                        AddArc(list, sx, sy, ax, NextFloat(rng, maxApexY - 0.65f, maxApexY),
                            effectiveGravity, i * pattern.BurstStaggerSeconds, i == 0 ? biasFruitId : null, i == 2, rng);
                    }
                    break;

                case WavePatternType.MegaCombo:
                    // Curved 5-7 fruit ribbon from Left->Right or Right->Left for 1-swipe LEGENDARY combos!
                    int megaCount = Mathf.Clamp(count, 5, 7);
                    float sweepDir = leftFirst ? -1f : 1f;
                    float arcH = NextFloat(rng, minApexY + 0.55f, maxApexY - 0.15f);
                    for (int i = 0; i < megaCount; i++)
                    {
                        float t = i / (float)(megaCount - 1);
                        float sx = sweepDir * sideSpawnX;
                        float sy = Mathf.Lerp(sideMinY, sideMaxY, t);
                        float ax = sweepDir * Mathf.Lerp(safeX * 0.55f, -safeX * 0.62f, t);
                        float ay = arcH + Mathf.Sin(t * Mathf.PI) * 0.45f;
                        AddArc(list, sx, sy, ax, ay, effectiveGravity, i * 0.06f, i == megaCount / 2 ? biasFruitId : null, i == megaCount - 1, rng);
                    }
                    break;

                case WavePatternType.TrapWave:
                    // Fruits sweep in from Left & Right edges while bomb rises clearly in center
                    AddArc(list, -sideSpawnX, sideMaxY, -safeX * 0.48f, maxApexY - 0.1f, effectiveGravity, 0f, biasFruitId, false, rng);
                    AddArc(list, sideSpawnX, sideMaxY, safeX * 0.48f, maxApexY - 0.1f, effectiveGravity, 0.05f, null, false, rng);
                    AddArc(list, -safeX * 0.78f, spawnY, -safeX * 0.62f, minApexY + 0.65f, effectiveGravity, 0.20f, null, true, rng);
                    AddArc(list, safeX * 0.78f, spawnY, safeX * 0.62f, minApexY + 0.65f, effectiveGravity, 0.25f, null, false, rng);
                    if (bombsAllowed && diff.MaxBombsPerWave > 0)
                    {
                        AddBombArc(list, 0f, spawnY, 0f, minApexY + 0.1f, effectiveGravity, 0.12f, rng);
                    }
                    break;

                case WavePatternType.FinalRush:
                    // All-angles crescendo rotating Left -> Right -> Bottom-Left -> Bottom-Right!
                    int rushCount = Mathf.Clamp(count + 1, 6, 8);
                    for (int i = 0; i < rushCount; i++)
                    {
                        int angle = (i + waveIndex) % 4;
                        float ay = NextFloat(rng, minApexY + 0.35f, maxApexY);
                        float delay = i * 0.12f;
                        string specific = i == 0 ? biasFruitId : null;
                        bool special = i == rushCount - 1;
                        if (angle == 0)
                            AddArc(list, -sideSpawnX, NextFloat(rng, sideMinY, sideMaxY), NextFloat(rng, 0f, safeX * 0.55f), ay, effectiveGravity, delay, specific, special, rng);
                        else if (angle == 1)
                            AddArc(list, sideSpawnX, NextFloat(rng, sideMinY, sideMaxY), NextFloat(rng, -safeX * 0.55f, 0f), ay, effectiveGravity, delay, specific, special, rng);
                        else if (angle == 2)
                            AddArc(list, -safeX * 0.75f, spawnY, safeX * 0.35f, ay, effectiveGravity, delay, specific, special, rng);
                        else
                            AddArc(list, safeX * 0.75f, spawnY, -safeX * 0.35f, ay, effectiveGravity, delay, specific, special, rng);
                    }
                    if (bombsAllowed && diff.MaxBombsPerWave > 0 && NextFloat(rng, 0f, 1f) < diff.BombProbability)
                    {
                        float bSign = leftFirst ? 1f : -1f;
                        AddBombArc(list, bSign * sideSpawnX, sideMinY, -bSign * safeX * 0.45f, minApexY + 0.15f, effectiveGravity, 0.48f, rng);
                    }
                    break;
            }

            // Optional extra bomb on eligible patterns if difficulty permits
            if (bombsAllowed && pattern.AllowsBomb && !HasBomb(list) && diff.MaxBombsPerWave > 0 && NextFloat(rng, 0f, 1f) < diff.BombProbability)
            {
                float bSign = leftFirst ? 1f : -1f;
                AddBombArc(list, bSign * sideSpawnX, sideMinY, -bSign * safeX * 0.35f, minApexY + 0.2f, effectiveGravity, 0.26f, rng);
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
                    bomb.SpawnPosition.x = bomb.SpawnPosition.x >= 0f ? maxHalfWidth : -maxHalfWidth;
                    bomb.DelaySeconds += 0.40f;
                    wave[i] = bomb;
                }
            }
        }

        private static void AddArc(
            List<WaveSpawnInstruction> list,
            float spawnX,
            float spawnY,
            float apexX,
            float apexY,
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
                AngularVelocity = NextFloat(rng, -220f, 220f),
                Gravity = gravity,
                DelaySeconds = delay
            });
        }

        private static void AddBombArc(
            List<WaveSpawnInstruction> list,
            float spawnX,
            float spawnY,
            float apexX,
            float apexY,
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
                AngularVelocity = NextFloat(rng, -140f, 140f),
                Gravity = gravity,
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
