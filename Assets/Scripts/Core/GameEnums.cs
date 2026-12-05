namespace FruitSlash.Core
{
    public enum GameState
    {
        Splash,
        Loading,
        MainMenu,
        ModeSelect,
        ChallengeSelect,
        BladeShop,
        BackgroundShop,
        Rewards,
        Settings,
        Playing,
        Paused,
        GameOverBanner,
        Results
    }

    public enum GameModeType
    {
        Classic = 0,
        Arcade = 1,
        Zen = 2,
        Challenge = 3,
        ExtremeSurvival = 4
    }

    public enum BombRuleType
    {
        None = 0,
        InstantGameOver = 1,
        ScorePenalty = 2,
        LifePenalty = 3
    }

    public enum FruitImpactSoundType
    {
        Wet = 0,
        Crunch = 1,
        Squish = 2
    }

    public enum PowerUpType
    {
        None = 0,
        Freeze = 1,
        Frenzy = 2,
        DoublePoints = 3
    }

    public enum BladeParticleStyle
    {
        Sparks = 0,
        Embers = 1,
        Lightning = 2,
        NeonLeaves = 3,
        SolarStars = 4
    }

    public enum WavePatternType
    {
        SingleLaunch = 0,
        DoubleLaunch = 1,
        TripleCluster = 2,
        DiagonalWave = 3,
        CrossWave = 4,
        BombMix = 5,
        RainWave = 6,
        MegaCombo = 7,
        TrapWave = 8,
        FinalRush = 9
    }

    public enum GraphicsQualityLevel
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    public enum RewardStatType
    {
        TotalFruitsSliced = 0,
        GamesPlayed = 1,
        BestCombo = 2,
        BestClassicScore = 3,
        BestArcadeScore = 4,
        BestExtremeScore = 5,
        ChallengesCompleted = 6
    }
}
