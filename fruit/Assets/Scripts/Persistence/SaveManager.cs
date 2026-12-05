using System;
using System.IO;
using FruitSlash.Core;
using UnityEngine;

namespace FruitSlash.Persistence
{
    /// <summary>
    /// Safe versioned local persistence with atomic temp-file writes, backup rotation,
    /// and automatic recovery from corrupted save data. Works 100% offline.
    /// </summary>
    public class SaveManager
    {
        private readonly string _saveFilePath;
        private readonly string _backupFilePath;
        private readonly string _tempFilePath;

        public SaveData Data { get; private set; }
        public bool LastLoadRecoveredFromBackup { get; private set; }
        public bool LastLoadResetCorruptData { get; private set; }

        private static SaveManager _instance;
        public static SaveManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new SaveManager(Path.Combine(Application.persistentDataPath, "fruitslash_save.json"));
                    _instance.Load();
                }
                return _instance;
            }
        }

        public static void SetInstanceForTests(SaveManager custom) => _instance = custom;

        public SaveManager(string saveFilePath)
        {
            _saveFilePath = saveFilePath;
            _backupFilePath = saveFilePath + ".bak";
            _tempFilePath = saveFilePath + ".tmp";
            Data = new SaveData();
            Data.EnsureDefaults();
        }

        public void Load()
        {
            LastLoadRecoveredFromBackup = false;
            LastLoadResetCorruptData = false;

            if (TryReadFile(_saveFilePath, out var loaded))
            {
                Data = loaded;
                Data.MigrateIfNeeded();
                Data.EnsureDefaults();
                return;
            }

            // Primary missing or corrupted -> try backup
            if (TryReadFile(_backupFilePath, out var backup))
            {
                Data = backup;
                Data.MigrateIfNeeded();
                Data.EnsureDefaults();
                LastLoadRecoveredFromBackup = true;
                Save(); // Heal primary file
                return;
            }

            // Both missing or corrupted -> clean fresh defaults
            if (File.Exists(_saveFilePath) || File.Exists(_backupFilePath))
            {
                LastLoadResetCorruptData = true;
            }

            Data = new SaveData();
            Data.EnsureDefaults();
            Save();
        }

        public void Save()
        {
            try
            {
                Data.Version = SaveData.CurrentVersion;
                Data.EnsureDefaults();

                string dir = Path.GetDirectoryName(_saveFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(Data, true);

                // Write temp file first so crashes never leave half-written save JSON
                File.WriteAllText(_tempFilePath, json);

                if (File.Exists(_saveFilePath))
                {
                    File.Copy(_saveFilePath, _backupFilePath, true);
                    File.Delete(_saveFilePath);
                }

                File.Move(_tempFilePath, _saveFilePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Failed to persist save data: {ex.Message}");
            }
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Data.Coins += amount;
            Save();
            GameEvents.RaiseCoinsChanged(Data.Coins);
        }

        public bool TrySpendCoins(int amount)
        {
            if (amount < 0 || Data.Coins < amount) return false;
            Data.Coins -= amount;
            Save();
            GameEvents.RaiseCoinsChanged(Data.Coins);
            return true;
        }

        public bool IsBladeUnlocked(string bladeId) => Data.UnlockedBladeIds.Contains(bladeId);

        public bool TryUnlockBlade(string bladeId, int cost)
        {
            if (IsBladeUnlocked(bladeId)) return true;
            if (!TrySpendCoins(cost)) return false;
            Data.UnlockedBladeIds.Add(bladeId);
            Data.EquippedBladeId = bladeId;
            Save();
            GameEvents.RaiseBladeChanged(bladeId);
            return true;
        }

        public bool SelectBlade(string bladeId)
        {
            if (!IsBladeUnlocked(bladeId)) return false;
            Data.EquippedBladeId = bladeId;
            Save();
            GameEvents.RaiseBladeChanged(bladeId);
            return true;
        }

        public bool IsBackgroundUnlocked(string bgId) => Data.UnlockedBackgroundIds.Contains(bgId);

        public bool TryUnlockBackground(string bgId, int cost)
        {
            if (IsBackgroundUnlocked(bgId)) return true;
            if (!TrySpendCoins(cost)) return false;
            Data.UnlockedBackgroundIds.Add(bgId);
            Data.EquippedBackgroundId = bgId;
            Save();
            GameEvents.RaiseBackgroundChanged(bgId);
            return true;
        }

        public bool SelectBackground(string bgId)
        {
            if (!IsBackgroundUnlocked(bgId)) return false;
            Data.EquippedBackgroundId = bgId;
            Save();
            GameEvents.RaiseBackgroundChanged(bgId);
            return true;
        }

        public bool IsRewardClaimed(string rewardId) => Data.ClaimedRewardIds.Contains(rewardId);

        public DailyRewardCalendar.State GetDailyState(DateTime today)
        {
            return DailyRewardCalendar.Evaluate(Data.DailyLastClaimDate, Data.DailyStreakCount, today);
        }

        public int TryClaimDaily(DateTime today)
        {
            int coins = DailyRewardCalendar.Claim(Data, today);
            if (coins <= 0) return 0;
            Save();
            GameEvents.RaiseCoinsChanged(Data.Coins);
            return coins;
        }

        public bool TryClaimReward(string rewardId, int coinReward)
        {
            if (IsRewardClaimed(rewardId)) return false;
            Data.ClaimedRewardIds.Add(rewardId);
            Data.Coins += coinReward;
            Save();
            GameEvents.RaiseCoinsChanged(Data.Coins);
            return true;
        }

        public void RecordMatchResult(MatchResultData result)
        {
            Data.TotalGamesPlayed++;
            Data.TotalFruitsSliced += result.FruitsSliced;
            Data.TotalLifetimeScore += result.FinalScore;
            if (result.HighestCombo > Data.HighestCombo)
                Data.HighestCombo = result.HighestCombo;

            Data.TrySetBestScore(result.Mode, result.FinalScore);
            Data.Coins += result.CoinsEarned;
            Data.PlayerXp += result.XpEarned;

            if (result.Mode == GameModeType.Challenge && result.ChallengeLevelIndex > 0)
            {
                var entry = Data.GetOrCreateChallengeEntry(result.ChallengeLevelIndex);
                if (result.FinalScore > entry.BestScore)
                    entry.BestScore = result.FinalScore;
                if (result.ChallengeCompleted)
                {
                    entry.Completed = true;
                    if (result.ChallengeStars > entry.Stars)
                        entry.Stars = result.ChallengeStars;
                    if (result.ChallengeLevelIndex >= Data.HighestUnlockedChallenge)
                        Data.HighestUnlockedChallenge = result.ChallengeLevelIndex + 1;
                }
            }

            Save();
            GameEvents.RaiseCoinsChanged(Data.Coins);
        }

        private bool TryReadFile(string path, out SaveData parsed)
        {
            parsed = null;
            try
            {
                if (!File.Exists(path)) return false;
                string raw = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(raw) || !raw.TrimStart().StartsWith("{"))
                    return false;

                parsed = JsonUtility.FromJson<SaveData>(raw);
                if (parsed == null || parsed.Version <= 0)
                    return false;

                return true;
            }
            catch
            {
                parsed = null;
                return false;
            }
        }
    }
}
