using FruitSlash.Core;
using FruitSlash.Data;
using UnityEngine;

namespace FruitSlash.Gameplay
{
    /// <summary>
    /// Pure, deterministic gameplay session & rules controller for Classic, Arcade, Zen,
    /// Challenge, and Extreme Survival modes. Easily unit-testable in EditMode & PlayMode.
    /// </summary>
    public class ModeController
    {
        public GameModeConfigSO ModeConfig { get; private set; }
        public ChallengeLevelSO ActiveChallenge { get; private set; }

        public int Score { get; private set; }
        public int PreviousBestScore { get; private set; }
        public int Lives { get; private set; }
        public int MaxLives { get; private set; }
        public float TimeRemaining { get; private set; }
        public float TotalDuration { get; private set; }
        public float TimeSurvived { get; private set; }

        public int FruitsSliced { get; private set; }
        public int FruitsMissed { get; private set; }
        public int RecentMissCounter { get; private set; }
        public int ChallengeRequiredFruitSliced { get; private set; }
        public bool EndedByBomb { get; private set; }
        public bool IsSessionOver { get; private set; }
        public bool ChallengeSucceeded { get; private set; }

        // Active power-ups
        public PowerUpType ActivePowerUp { get; private set; }
        public float PowerUpTimeRemaining { get; private set; }
        public bool IsFrozen => ActivePowerUp == PowerUpType.Freeze && PowerUpTimeRemaining > 0f;
        public bool IsFrenzy => ActivePowerUp == PowerUpType.Frenzy && PowerUpTimeRemaining > 0f;
        public bool IsDoublePoints => ActivePowerUp == PowerUpType.DoublePoints && PowerUpTimeRemaining > 0f;

        private float _missReliefDecayTimer;

        public void StartSession(GameModeConfigSO config, int previousBest, ChallengeLevelSO challenge = null)
        {
            ModeConfig = config;
            ActiveChallenge = config.ModeType == GameModeType.Challenge ? challenge : null;

            Score = 0;
            PreviousBestScore = previousBest;
            FruitsSliced = 0;
            FruitsMissed = 0;
            RecentMissCounter = 0;
            ChallengeRequiredFruitSliced = 0;
            TimeSurvived = 0f;
            EndedByBomb = false;
            IsSessionOver = false;
            ChallengeSucceeded = false;
            ActivePowerUp = PowerUpType.None;
            PowerUpTimeRemaining = 0f;
            _missReliefDecayTimer = 0f;

            if (ActiveChallenge != null)
            {
                MaxLives = Mathf.Max(1, ActiveChallenge.MaxMisses);
                Lives = MaxLives;
                TotalDuration = ActiveChallenge.TimeLimitSeconds;
                TimeRemaining = TotalDuration;
            }
            else
            {
                MaxLives = config.UseLives ? config.InitialLives : 0;
                Lives = MaxLives;
                TotalDuration = config.UseTimer ? config.SessionDurationSeconds : 0f;
                TimeRemaining = TotalDuration;
            }
        }

        public bool AreBombsEnabled()
        {
            if (ActiveChallenge != null) return ActiveChallenge.BombsEnabled;
            return ModeConfig != null && ModeConfig.BombsEnabled;
        }

        public bool ArePowerUpsEnabled()
        {
            return ModeConfig != null && ModeConfig.PowerUpsEnabled;
        }

        public int AddFruitSliceScore(FruitDefinitionSO fruit)
        {
            if (IsSessionOver || fruit == null) return 0;

            FruitsSliced++;
            int multiplier = IsDoublePoints ? 2 : 1;
            int points = fruit.Points * multiplier;
            Score += points;

            if (fruit.PowerUp != PowerUpType.None && ArePowerUpsEnabled())
            {
                ActivePowerUp = fruit.PowerUp;
                PowerUpTimeRemaining = fruit.PowerUpDuration;
            }

            if (ActiveChallenge != null &&
                !string.IsNullOrEmpty(ActiveChallenge.RequiredFruitId) &&
                fruit.Id == ActiveChallenge.RequiredFruitId)
            {
                ChallengeRequiredFruitSliced++;
            }

            CheckChallengeCompletionEarly();
            return points;
        }

        public int AddComboBonus(int bonusPoints)
        {
            if (IsSessionOver || bonusPoints <= 0) return 0;
            int awarded = IsDoublePoints ? bonusPoints * 2 : bonusPoints;
            Score += awarded;
            CheckChallengeCompletionEarly();
            return awarded;
        }

        public bool RegisterMissedFruit()
        {
            if (IsSessionOver) return false;

            FruitsMissed++;
            RecentMissCounter = Mathf.Min(3, RecentMissCounter + 1);
            _missReliefDecayTimer = 6.0f;

            bool usesLives = ActiveChallenge != null || (ModeConfig != null && ModeConfig.UseLives);
            if (!usesLives) return false;

            Lives = Mathf.Max(0, Lives - 1);
            if (Lives <= 0)
            {
                IsSessionOver = true;
            }
            return true;
        }

        public BombRuleType HandleBombHit()
        {
            if (IsSessionOver || !AreBombsEnabled()) return BombRuleType.None;

            BombRuleType rule = ModeConfig != null ? ModeConfig.BombRule : BombRuleType.InstantGameOver;
            switch (rule)
            {
                case BombRuleType.InstantGameOver:
                    EndedByBomb = true;
                    Lives = 0;
                    IsSessionOver = true;
                    break;

                case BombRuleType.ScorePenalty:
                    int penalty = ModeConfig != null ? ModeConfig.BombScorePenalty : 10;
                    Score = Mathf.Max(0, Score - penalty);
                    break;

                case BombRuleType.LifePenalty:
                    Lives = Mathf.Max(0, Lives - 1);
                    Score = Mathf.Max(0, Score - (ModeConfig != null ? ModeConfig.BombScorePenalty : 10));
                    if (Lives <= 0)
                    {
                        EndedByBomb = true;
                        IsSessionOver = true;
                    }
                    break;
            }

            return rule;
        }

        public void Tick(float dt)
        {
            if (IsSessionOver) return;

            TimeSurvived += dt;

            if (RecentMissCounter > 0)
            {
                _missReliefDecayTimer -= dt;
                if (_missReliefDecayTimer <= 0f)
                {
                    RecentMissCounter = Mathf.Max(0, RecentMissCounter - 1);
                    _missReliefDecayTimer = 5.0f;
                }
            }

            if (ActivePowerUp != PowerUpType.None)
            {
                PowerUpTimeRemaining -= dt;
                if (PowerUpTimeRemaining <= 0f)
                {
                    ActivePowerUp = PowerUpType.None;
                    PowerUpTimeRemaining = 0f;
                }
            }

            bool usesTimer = ActiveChallenge != null || (ModeConfig != null && ModeConfig.UseTimer);
            if (usesTimer && !IsFrozen)
            {
                TimeRemaining = Mathf.Max(0f, TimeRemaining - dt);
                if (TimeRemaining <= 0f)
                {
                    if (ActiveChallenge != null)
                    {
                        ChallengeSucceeded = IsChallengeObjectiveMet();
                    }
                    IsSessionOver = true;
                }
            }
        }

        public bool IsChallengeObjectiveMet()
        {
            if (ActiveChallenge == null) return false;
            bool scoreOk = Score >= ActiveChallenge.TargetScore;
            bool fruitOk = string.IsNullOrEmpty(ActiveChallenge.RequiredFruitId) ||
                           ActiveChallenge.RequiredFruitCount <= 0 ||
                           ChallengeRequiredFruitSliced >= ActiveChallenge.RequiredFruitCount;
            return scoreOk && fruitOk;
        }

        public int ComputeChallengeStars()
        {
            if (ActiveChallenge == null || !IsChallengeObjectiveMet()) return 0;

            int scoreStars = 1;
            if (Score >= ActiveChallenge.TargetScore + ActiveChallenge.ThreeStarBonusScore) scoreStars = 3;
            else if (Score >= ActiveChallenge.TargetScore + ActiveChallenge.TwoStarBonusScore) scoreStars = 2;

            // Performance-based stars when completing a level cleanly before time expires
            int perfStars = 1;
            float timeRatio = TotalDuration > 0f ? TimeRemaining / TotalDuration : 0f;
            float lifeRatio = MaxLives > 0 ? Lives / (float)MaxLives : 1f;
            if (lifeRatio >= 0.75f && timeRatio >= 0.28f) perfStars = 3;
            else if (lifeRatio >= 0.50f || timeRatio >= 0.18f) perfStars = 2;

            return Mathf.Max(scoreStars, perfStars);
        }

        private void CheckChallengeCompletionEarly()
        {
            if (ActiveChallenge == null || IsSessionOver) return;
            // Immediately complete the level as soon as the goal is reached so players can advance to Next Level
            if (IsChallengeObjectiveMet())
            {
                ChallengeSucceeded = true;
                IsSessionOver = true;
            }
        }

        public MatchResultData BuildResult(int highestCombo)
        {
            float accuracy = MathUtils.ComputeAccuracy(FruitsSliced, FruitsMissed);
            bool isChallenge = ActiveChallenge != null;
            bool completed = isChallenge && IsChallengeObjectiveMet();
            int stars = isChallenge ? ComputeChallengeStars() : 0;

            float coinMult = ModeConfig != null ? ModeConfig.CoinRewardMultiplier : 1f;
            float xpMult = ModeConfig != null ? ModeConfig.XpMultiplier : 1f;

            int baseCoins = Mathf.Max(5, Mathf.RoundToInt((Score * 0.14f + FruitsSliced * 0.5f + highestCombo * 2f) * coinMult));
            if (completed) baseCoins += ActiveChallenge.RewardCoins;

            int xp = Mathf.Max(15, Mathf.RoundToInt((Score * 0.35f + FruitsSliced * 1.5f) * xpMult));
            bool newRecord = !isChallenge && Score > PreviousBestScore && Score > 0;

            return new MatchResultData
            {
                Mode = ModeConfig != null ? ModeConfig.ModeType : GameModeType.Classic,
                ChallengeLevelIndex = ActiveChallenge != null ? ActiveChallenge.LevelIndex : 0,
                ChallengeCompleted = completed,
                ChallengeStars = stars,
                FinalScore = Score,
                PreviousBestScore = PreviousBestScore,
                IsNewRecord = newRecord,
                FruitsSliced = FruitsSliced,
                FruitsMissed = FruitsMissed,
                HighestCombo = highestCombo,
                AccuracyPercent = accuracy,
                TimeSurvivedSeconds = TimeSurvived,
                CoinsEarned = baseCoins,
                XpEarned = xp,
                EndedByBomb = EndedByBomb
            };
        }
    }
}
