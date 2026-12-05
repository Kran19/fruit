using System;
using UnityEngine;

namespace FruitSlash.Core
{
    public struct FruitSlicedEventArgs
    {
        public string FruitId;
        public Vector2 WorldPosition;
        public Vector2 SliceDirection;
        public int PointsAwarded;
        public Color JuiceColor;
        public PowerUpType PowerUp;
        public bool IsBonus;
    }

    public struct ComboEventArgs
    {
        public int FruitCount;
        public string Label;
        public float Multiplier;
        public int BonusPoints;
        public Vector2 CentroidWorldPos;
        public Color TierColor;
        public int TierIndex;
    }

    public struct MatchResultData
    {
        public GameModeType Mode;
        public int ChallengeLevelIndex;
        public bool ChallengeCompleted;
        public int ChallengeStars;
        public int FinalScore;
        public int PreviousBestScore;
        public bool IsNewRecord;
        public int FruitsSliced;
        public int FruitsMissed;
        public int HighestCombo;
        public float AccuracyPercent;
        public float TimeSurvivedSeconds;
        public int CoinsEarned;
        public int XpEarned;
        public bool EndedByBomb;
    }

    public static class GameEvents
    {
        public static event Action<GameState, GameState> OnStateChanged;
        public static event Action<int, int> OnScoreChanged; // currentScore, bestScore
        public static event Action<int, int> OnLivesChanged; // currentLives, maxLives
        public static event Action<float, float> OnTimerChanged; // remaining, total
        public static event Action<FruitSlicedEventArgs> OnFruitSliced;
        public static event Action<string, Vector2> OnFruitMissed;
        public static event Action<Vector2, BombRuleType> OnBombSliced;
        public static event Action<ComboEventArgs> OnComboTriggered;
        public static event Action<PowerUpType, float> OnPowerUpChanged;
        public static event Action<int, int, string> OnChallengeObjectiveChanged;
        public static event Action<int> OnCoinsChanged;
        public static event Action<string> OnBladeChanged;
        public static event Action<string> OnBackgroundChanged;
        public static event Action OnSettingsChanged;
        public static event Action<MatchResultData> OnMatchEnded;
        public static event Action OnMatchStarting;

        public static void RaiseStateChanged(GameState from, GameState to) => OnStateChanged?.Invoke(from, to);
        public static void RaiseScoreChanged(int score, int best) => OnScoreChanged?.Invoke(score, best);
        public static void RaiseLivesChanged(int current, int max) => OnLivesChanged?.Invoke(current, max);
        public static void RaiseTimerChanged(float remaining, float total) => OnTimerChanged?.Invoke(remaining, total);
        public static void RaiseFruitSliced(FruitSlicedEventArgs args) => OnFruitSliced?.Invoke(args);
        public static void RaiseFruitMissed(string fruitId, Vector2 pos) => OnFruitMissed?.Invoke(fruitId, pos);
        public static void RaiseBombSliced(Vector2 pos, BombRuleType rule) => OnBombSliced?.Invoke(pos, rule);
        public static void RaiseComboTriggered(ComboEventArgs args) => OnComboTriggered?.Invoke(args);
        public static void RaisePowerUpChanged(PowerUpType type, float remaining) => OnPowerUpChanged?.Invoke(type, remaining);
        public static void RaiseChallengeObjectiveChanged(int current, int target, string label) => OnChallengeObjectiveChanged?.Invoke(current, target, label);
        public static void RaiseCoinsChanged(int newTotal) => OnCoinsChanged?.Invoke(newTotal);
        public static void RaiseBladeChanged(string bladeId) => OnBladeChanged?.Invoke(bladeId);
        public static void RaiseBackgroundChanged(string bgId) => OnBackgroundChanged?.Invoke(bgId);
        public static void RaiseSettingsChanged() => OnSettingsChanged?.Invoke();
        public static void RaiseMatchEnded(MatchResultData result) => OnMatchEnded?.Invoke(result);
        public static void RaiseMatchStarting() => OnMatchStarting?.Invoke();

        public static void ClearAll()
        {
            OnStateChanged = null;
            OnScoreChanged = null;
            OnLivesChanged = null;
            OnTimerChanged = null;
            OnFruitSliced = null;
            OnFruitMissed = null;
            OnBombSliced = null;
            OnComboTriggered = null;
            OnPowerUpChanged = null;
            OnChallengeObjectiveChanged = null;
            OnCoinsChanged = null;
            OnBladeChanged = null;
            OnBackgroundChanged = null;
            OnSettingsChanged = null;
            OnMatchEnded = null;
            OnMatchStarting = null;
        }
    }
}
