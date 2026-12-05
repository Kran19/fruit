using System;
using System.Collections.Generic;
using FruitSlash.Core;

namespace FruitSlash.Persistence
{
    [Serializable]
    public class ChallengeProgressEntry
    {
        public int LevelIndex;
        public bool Completed;
        public int Stars;
        public int BestScore;
    }

    [Serializable]
    public class UserSettingsData
    {
        public float MusicVolume = 0.72f;
        public float SfxVolume = 0.90f;
        public bool HapticsEnabled = true;
        public bool ReducedMotion = false;
        public int GraphicsQuality = (int)GraphicsQualityLevel.High;
    }

    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public string PlayerName = "NEON BLADE";
        public int PlayerXp = 0;
        public int Coins = 100;

        // Per-mode best scores
        public int BestClassicScore = 0;
        public int BestArcadeScore = 0;
        public int BestZenScore = 0;
        public int BestExtremeScore = 0;

        // Lifetime statistics
        public int TotalFruitsSliced = 0;
        public int TotalGamesPlayed = 0;
        public int HighestCombo = 0;
        public long TotalLifetimeScore = 0;

        // Cosmetics & Unlocks
        public string EquippedBladeId = "classic_cyber";
        public List<string> UnlockedBladeIds = new List<string> { "classic_cyber" };

        public string EquippedBackgroundId = "midnight_dojo";
        public List<string> UnlockedBackgroundIds = new List<string> { "midnight_dojo" };

        // Challenge Progression
        public int HighestUnlockedChallenge = 1;
        public List<ChallengeProgressEntry> ChallengeEntries = new List<ChallengeProgressEntry>();

        // Offline Milestone Rewards
        public List<string> ClaimedRewardIds = new List<string>();

        // User Preferences
        public UserSettingsData Settings = new UserSettingsData();

        public int GetPlayerLevel()
        {
            // Smooth XP curve: 100, 250, 450, 700...
            int lvl = 1;
            int remaining = PlayerXp;
            while (remaining >= GetXpForNextLevel(lvl))
            {
                remaining -= GetXpForNextLevel(lvl);
                lvl++;
            }
            return lvl;
        }

        public static int GetXpForNextLevel(int currentLevel)
        {
            return 100 + (currentLevel - 1) * 75;
        }

        public int GetBestScore(GameModeType mode)
        {
            switch (mode)
            {
                case GameModeType.Classic: return BestClassicScore;
                case GameModeType.Arcade: return BestArcadeScore;
                case GameModeType.Zen: return BestZenScore;
                case GameModeType.ExtremeSurvival: return BestExtremeScore;
                default: return 0;
            }
        }

        public bool TrySetBestScore(GameModeType mode, int score)
        {
            if (score <= GetBestScore(mode)) return false;
            switch (mode)
            {
                case GameModeType.Classic: BestClassicScore = score; return true;
                case GameModeType.Arcade: BestArcadeScore = score; return true;
                case GameModeType.Zen: BestZenScore = score; return true;
                case GameModeType.ExtremeSurvival: BestExtremeScore = score; return true;
                default: return false;
            }
        }

        public int GetStatValue(RewardStatType stat)
        {
            switch (stat)
            {
                case RewardStatType.TotalFruitsSliced: return TotalFruitsSliced;
                case RewardStatType.GamesPlayed: return TotalGamesPlayed;
                case RewardStatType.BestCombo: return HighestCombo;
                case RewardStatType.BestClassicScore: return BestClassicScore;
                case RewardStatType.BestArcadeScore: return BestArcadeScore;
                case RewardStatType.BestExtremeScore: return BestExtremeScore;
                case RewardStatType.ChallengesCompleted:
                    int count = 0;
                    for (int i = 0; i < ChallengeEntries.Count; i++)
                        if (ChallengeEntries[i].Completed) count++;
                    return count;
                default: return 0;
            }
        }

        public ChallengeProgressEntry GetOrCreateChallengeEntry(int levelIndex)
        {
            for (int i = 0; i < ChallengeEntries.Count; i++)
            {
                if (ChallengeEntries[i].LevelIndex == levelIndex)
                    return ChallengeEntries[i];
            }

            var entry = new ChallengeProgressEntry { LevelIndex = levelIndex };
            ChallengeEntries.Add(entry);
            return entry;
        }

        public void EnsureDefaults()
        {
            if (Version <= 0) Version = CurrentVersion;
            if (string.IsNullOrEmpty(PlayerName)) PlayerName = "NEON BLADE";
            if (UnlockedBladeIds == null) UnlockedBladeIds = new List<string>();
            if (!UnlockedBladeIds.Contains("classic_cyber")) UnlockedBladeIds.Add("classic_cyber");
            if (string.IsNullOrEmpty(EquippedBladeId) || !UnlockedBladeIds.Contains(EquippedBladeId))
                EquippedBladeId = "classic_cyber";

            if (UnlockedBackgroundIds == null) UnlockedBackgroundIds = new List<string>();
            if (!UnlockedBackgroundIds.Contains("midnight_dojo")) UnlockedBackgroundIds.Add("midnight_dojo");
            if (string.IsNullOrEmpty(EquippedBackgroundId) || !UnlockedBackgroundIds.Contains(EquippedBackgroundId))
                EquippedBackgroundId = "midnight_dojo";

            if (ChallengeEntries == null) ChallengeEntries = new List<ChallengeProgressEntry>();
            if (ClaimedRewardIds == null) ClaimedRewardIds = new List<string>();
            if (HighestUnlockedChallenge < 1) HighestUnlockedChallenge = 1;
            if (Settings == null) Settings = new UserSettingsData();
            Settings.MusicVolume = Math.Max(0f, Math.Min(1f, Settings.MusicVolume));
            Settings.SfxVolume = Math.Max(0f, Math.Min(1f, Settings.SfxVolume));
        }
    }
}
