using FruitSlash.Core;
using FruitSlash.Data;
using UnityEngine;

namespace FruitSlash.Gameplay
{
    /// <summary>
    /// Tracks rapid multi-fruit slices within a configurable combo window,
    /// calculates multipliers and tier labels (NICE -> LEGENDARY), and emits safe UI anchor positions.
    /// </summary>
    public class ComboSystem
    {
        private readonly ComboConfigSO _config;

        private int _currentChainCount;
        private int _currentChainBasePoints;
        private Vector2 _positionSum;
        private float _windowTimer;
        private bool _chainActive;

        public int HighestCombo { get; private set; }
        public int CurrentChainCount => _currentChainCount;

        public ComboSystem(ComboConfigSO config)
        {
            _config = config != null ? config : ScriptableObject.CreateInstance<ComboConfigSO>();
        }

        public void Reset()
        {
            _currentChainCount = 0;
            _currentChainBasePoints = 0;
            _positionSum = Vector2.zero;
            _windowTimer = 0f;
            _chainActive = false;
            HighestCombo = 0;
        }

        public void ClearCurrentChainWithoutAward()
        {
            _currentChainCount = 0;
            _currentChainBasePoints = 0;
            _positionSum = Vector2.zero;
            _windowTimer = 0f;
            _chainActive = false;
        }

        public void RegisterFruitSlice(Vector2 worldPos, int basePoints)
        {
            _chainActive = true;
            _windowTimer = _config.ComboWindowSeconds;
            _currentChainCount++;
            _currentChainBasePoints += basePoints;
            _positionSum += worldPos;
        }

        /// <summary>
        /// Advances combo timer. Returns true and outputs ComboEventArgs when a valid combo resolves.
        /// </summary>
        public bool Tick(float dt, out ComboEventArgs resolvedCombo)
        {
            resolvedCombo = default;
            if (!_chainActive) return false;

            _windowTimer -= dt;
            if (_windowTimer > 0f) return false;

            return Flush(out resolvedCombo);
        }

        public bool Flush(out ComboEventArgs resolvedCombo)
        {
            resolvedCombo = default;
            if (!_chainActive) return false;

            int count = _currentChainCount;
            int basePts = _currentChainBasePoints;
            Vector2 centroid = count > 0 ? _positionSum / count : Vector2.zero;

            ClearCurrentChainWithoutAward();

            if (!_config.TryGetTier(count, out var tier, out int tierIndex))
            {
                return false;
            }

            if (count > HighestCombo)
            {
                HighestCombo = count;
            }

            // Offset popup slightly upward & clamp inside safe portrait frame to avoid obstructing active fruit
            Vector2 safePos = new Vector2(
                Mathf.Clamp(centroid.x, -1.6f, 1.6f),
                Mathf.Clamp(centroid.y + 0.85f, -1.5f, 3.4f));

            int bonus = Mathf.RoundToInt(basePts * (tier.ScoreMultiplier - 1f)) + tier.FlatBonus;

            resolvedCombo = new ComboEventArgs
            {
                FruitCount = count,
                Label = tier.Label,
                Multiplier = tier.ScoreMultiplier,
                BonusPoints = bonus,
                CentroidWorldPos = safePos,
                TierColor = tier.TierColor,
                TierIndex = tierIndex
            };

            return true;
        }
    }
}
