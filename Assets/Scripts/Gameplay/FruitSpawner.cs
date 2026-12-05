using System;
using System.Collections.Generic;
using FruitSlash.Audio;
using FruitSlash.Core;
using FruitSlash.Data;
using FruitSlash.Pooling;
using UnityEngine;

namespace FruitSlash.Gameplay
{
    /// <summary>
    /// Manages pooled fruits, separated sliced halves, and bombs,
    /// executes scheduled wave instructions, Frenzy side-streams, and ballistic physics.
    /// </summary>
    public class FruitSpawner : MonoBehaviour
    {
        private struct PendingSpawn
        {
            public WaveSpawnInstruction Instruction;
            public float Countdown;
        }

        private const float BaseGravity = 13.5f;

        private ObjectPool<FruitEntity> _fruitPool;
        private ObjectPool<SlicedFruitHalf> _halfPool;
        private ObjectPool<BombEntity> _bombPool;

        private readonly List<PendingSpawn> _pendingSpawns = new List<PendingSpawn>(24);
        private readonly List<FruitEntity> _activeFruitsBuffer = new List<FruitEntity>(32);
        private readonly List<BombEntity> _activeBombsBuffer = new List<BombEntity>(8);
        private readonly List<SlicedFruitHalf> _activeHalvesBuffer = new List<SlicedFruitHalf>(48);

        private GameDatabase _db;
        private float _playHalfWidth = 2.6f;
        private float _spawnY = -5.8f;
        private float _despawnY = -6.8f;
        private float _minApexY = 1.4f;
        private float _maxApexY = 3.6f;

        private float _waveCooldown;
        private float _frenzySpawnTimer;
        private bool _isSpawningEnabled;

        public IReadOnlyList<FruitEntity> ActiveFruits => _fruitPool.ActiveItems;
        public IReadOnlyList<BombEntity> ActiveBombs => _bombPool.ActiveItems;
        public float BaseGravityValue => BaseGravity;
        public float PlayHalfWidth => _playHalfWidth;

        public event Action<FruitEntity> OnFruitMissed;
        public Func<DifficultySnapshot> OnRequestDifficulty;
        public Func<WavePatternSO> OnRequestWavePattern;
        public Func<bool> OnQueryBombsAllowed;
        public Func<bool> OnQuerySpecialFruitsAllowed;
        public Func<string> OnQueryBiasFruitId;

        private void Awake()
        {
            _db = GameDatabase.Instance;

            var fruitsRoot = new GameObject("FruitPool").transform;
            fruitsRoot.SetParent(transform, false);
            _fruitPool = new ObjectPool<FruitEntity>(
                () => new GameObject("Fruit").AddComponent<FruitEntity>(),
                fruitsRoot, 18);

            var halvesRoot = new GameObject("HalfPool").transform;
            halvesRoot.SetParent(transform, false);
            _halfPool = new ObjectPool<SlicedFruitHalf>(
                () => new GameObject("SlicedHalf").AddComponent<SlicedFruitHalf>(),
                halvesRoot, 30);

            var bombsRoot = new GameObject("BombPool").transform;
            bombsRoot.SetParent(transform, false);
            _bombPool = new ObjectPool<BombEntity>(
                () => new GameObject("Bomb").AddComponent<BombEntity>(),
                bombsRoot, 6);
        }

        public void ConfigurePlayBounds(Camera cam)
        {
            if (cam == null) return;
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            _playHalfWidth = Mathf.Clamp(halfW, 2.2f, 4.5f);
            _spawnY = -halfH - 0.85f;
            _despawnY = -halfH - 1.65f;
            _minApexY = halfH * 0.25f;
            _maxApexY = halfH * 0.72f;
        }

        public void StartSpawning(float initialDelay = 0.55f)
        {
            _isSpawningEnabled = true;
            _waveCooldown = initialDelay;
            _frenzySpawnTimer = 0f;
            _pendingSpawns.Clear();
        }

        public void StopSpawning()
        {
            _isSpawningEnabled = false;
            _pendingSpawns.Clear();
        }

        public void ClearAllEntities()
        {
            _pendingSpawns.Clear();
            _fruitPool.ReleaseAll();
            _halfPool.ReleaseAll();
            _bombPool.ReleaseAll();
        }

        public void Tick(float dt, bool isFrozen, bool isFrenzy)
        {
            float physDt = isFrozen ? dt * 0.42f : dt;

            if (_isSpawningEnabled)
            {
                if (isFrenzy)
                {
                    TickFrenzyStream(dt);
                }
                else
                {
                    _waveCooldown -= physDt;
                    if (_waveCooldown <= 0f)
                    {
                        EnqueueNextWave();
                    }
                }

                for (int i = _pendingSpawns.Count - 1; i >= 0; i--)
                {
                    var p = _pendingSpawns[i];
                    p.Countdown -= physDt;
                    if (p.Countdown <= 0f)
                    {
                        ExecuteSpawn(p.Instruction);
                        _pendingSpawns.RemoveAt(i);
                    }
                    else
                    {
                        _pendingSpawns[i] = p;
                    }
                }
            }

            // Copy active lists to pre-allocated buffers so callbacks can safely release items
            _activeFruitsBuffer.Clear();
            for (int i = 0; i < _fruitPool.ActiveItems.Count; i++)
                _activeFruitsBuffer.Add(_fruitPool.ActiveItems[i]);
            for (int i = 0; i < _activeFruitsBuffer.Count; i++)
                _activeFruitsBuffer[i].TickPhysics(physDt);

            _activeBombsBuffer.Clear();
            for (int i = 0; i < _bombPool.ActiveItems.Count; i++)
                _activeBombsBuffer.Add(_bombPool.ActiveItems[i]);
            for (int i = 0; i < _activeBombsBuffer.Count; i++)
                _activeBombsBuffer[i].TickPhysics(physDt);

            _activeHalvesBuffer.Clear();
            for (int i = 0; i < _halfPool.ActiveItems.Count; i++)
                _activeHalvesBuffer.Add(_halfPool.ActiveItems[i]);
            for (int i = 0; i < _activeHalvesBuffer.Count; i++)
                _activeHalvesBuffer[i].TickPhysics(physDt);
        }

        /// <summary>
        /// Splits a fruit cleanly into two physical halves oriented along the swipe direction,
        /// applying realistic outward separation force, swipe momentum, and opposite rotation.
        /// </summary>
        public void SpawnSlicedHalves(FruitEntity fruit, Vector2 sliceDir)
        {
            if (fruit == null || fruit.Definition == null) return;

            var def = fruit.Definition;
            Vector2 pos = fruit.WorldPosition;
            Vector2 baseVel = fruit.Velocity;
            Vector2 dirNorm = sliceDir.sqrMagnitude > 0.001f ? sliceDir.normalized : Vector2.right;
            Vector2 normal = new Vector2(-dirNorm.y, dirNorm.x);

            float cutAngle = MathUtils.CalculateCutAngleDegrees(dirNorm);
            float separationSpeed = 2.65f;
            float swipeKick = 1.45f;

            Vector2 leftVel = baseVel * 0.65f + normal * separationSpeed + dirNorm * swipeKick + Vector2.up * 1.1f;
            Vector2 rightVel = baseVel * 0.65f - normal * separationSpeed + dirNorm * swipeKick + Vector2.up * 1.1f;

            var leftHalf = _halfPool.Get();
            leftHalf.Spawn(
                def.GetLeftHalfSprite(),
                pos + normal * 0.08f,
                cutAngle,
                def.VisualScale,
                leftVel,
                UnityEngine.Random.Range(180f, 340f),
                BaseGravity * 1.08f,
                _despawnY,
                h => _halfPool.Release(h));

            var rightHalf = _halfPool.Get();
            rightHalf.Spawn(
                def.GetRightHalfSprite(),
                pos - normal * 0.08f,
                cutAngle,
                def.VisualScale,
                rightVel,
                -UnityEngine.Random.Range(180f, 340f),
                BaseGravity * 1.08f,
                _despawnY,
                h => _halfPool.Release(h));

            _fruitPool.Release(fruit);
        }

        public void ReleaseBomb(BombEntity bomb)
        {
            if (bomb != null) _bombPool.Release(bomb);
        }

        private void EnqueueNextWave()
        {
            var diff = OnRequestDifficulty != null ? OnRequestDifficulty() : new DifficultySnapshot
            {
                TierIndex = 0, MinFruits = 1, MaxFruits = 2, SpawnInterval = 1.6f,
                LaunchSpeedMultiplier = 1f, TrajectorySpread = 0.4f, BombProbability = 0.1f, MaxBombsPerWave = 1
            };

            var pattern = OnRequestWavePattern != null ? OnRequestWavePattern() : _db.WavePatterns[0];
            bool bombsAllowed = OnQueryBombsAllowed != null && OnQueryBombsAllowed();
            string biasFruit = OnQueryBiasFruitId != null ? OnQueryBiasFruitId() : null;

            var instructions = WavePatternGenerator.GenerateWave(
                pattern,
                diff,
                _playHalfWidth,
                _spawnY,
                _minApexY,
                _maxApexY,
                BaseGravity,
                bombsAllowed,
                _db.DifficultyProfile.SafeMinimumBombFruitDistance,
                biasFruit);

            for (int i = 0; i < instructions.Count; i++)
            {
                _pendingSpawns.Add(new PendingSpawn
                {
                    Instruction = instructions[i],
                    Countdown = instructions[i].DelaySeconds
                });
            }

            _waveCooldown = Mathf.Max(0.75f, diff.SpawnInterval);
        }

        private void TickFrenzyStream(float dt)
        {
            _frenzySpawnTimer -= dt;
            if (_frenzySpawnTimer > 0f) return;
            _frenzySpawnTimer = 0.24f;

            bool fromLeft = UnityEngine.Random.value > 0.5f;
            float sx = fromLeft ? -_playHalfWidth - 0.4f : _playHalfWidth + 0.4f;
            float sy = UnityEngine.Random.Range(-1.2f, 1.5f);
            float vx = (fromLeft ? 1f : -1f) * UnityEngine.Random.Range(4.8f, 6.8f);
            float vy = UnityEngine.Random.Range(6.5f, 9.2f);

            var def = PickRandomFruit(false, null);
            var fruit = _fruitPool.Get();
            fruit.Spawn(def, new Vector2(sx, sy), new Vector2(vx, vy), UnityEngine.Random.Range(-260f, 260f), BaseGravity * 0.92f, _despawnY, HandleFruitDespawn);
        }

        private void ExecuteSpawn(WaveSpawnInstruction inst)
        {
            if (inst.IsBomb)
            {
                var bomb = _bombPool.Get();
                bomb.Spawn(inst.SpawnPosition, inst.InitialVelocity, inst.AngularVelocity, BaseGravity, _despawnY, b => _bombPool.Release(b));
                if (AudioManager.Instance != null) AudioManager.Instance.PlayBombFuse();
                return;
            }

            bool allowSpecial = inst.AllowSpecialFruit && (OnQuerySpecialFruitsAllowed != null && OnQuerySpecialFruitsAllowed());
            var def = PickRandomFruit(allowSpecial, inst.SpecificFruitId);
            var fruit = _fruitPool.Get();
            fruit.Spawn(def, inst.SpawnPosition, inst.InitialVelocity, inst.AngularVelocity, BaseGravity, _despawnY, HandleFruitDespawn);
        }

        private void HandleFruitDespawn(FruitEntity fruit, bool wasMissed)
        {
            _fruitPool.Release(fruit);
            if (wasMissed)
            {
                OnFruitMissed?.Invoke(fruit);
            }
        }

        private FruitDefinitionSO PickRandomFruit(bool allowSpecial, string specificId)
        {
            if (!string.IsNullOrEmpty(specificId) && UnityEngine.Random.value < 0.42f)
            {
                return _db.GetFruitById(specificId);
            }

            if (allowSpecial && _db.SpecialFruits.Count > 0 && UnityEngine.Random.value < 0.14f)
            {
                return _db.SpecialFruits[UnityEngine.Random.Range(0, _db.SpecialFruits.Count)];
            }

            int totalWeight = 0;
            for (int i = 0; i < _db.RegularFruits.Count; i++)
                totalWeight += Mathf.Max(1, _db.RegularFruits[i].SpawnWeight);

            int roll = UnityEngine.Random.Range(0, totalWeight);
            int acc = 0;
            for (int i = 0; i < _db.RegularFruits.Count; i++)
            {
                acc += Mathf.Max(1, _db.RegularFruits[i].SpawnWeight);
                if (roll < acc) return _db.RegularFruits[i];
            }

            return _db.RegularFruits[0];
        }
    }
}
