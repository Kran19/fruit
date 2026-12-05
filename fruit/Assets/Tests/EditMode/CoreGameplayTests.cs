using System.Collections.Generic;
using System.IO;
using FruitSlash.Core;
using FruitSlash.Data;
using FruitSlash.Gameplay;
using FruitSlash.Input;
using FruitSlash.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace FruitSlash.Tests.EditMode
{
    public class CoreGameplayTests
    {
        private class MockSliceTarget : ISliceableTarget
        {
            public int TargetId { get; set; }
            public Vector2 WorldPosition { get; set; }
            public float CollisionRadius { get; set; }
            public bool CanBeSliced { get; set; } = true;
        }

        private GameDatabase _db;

        [SetUp]
        public void SetUp()
        {
            GameDatabase.ResetForTests();
            _db = GameDatabase.Build();
        }

        [Test]
        public void FastSwipe_SegmentCircleCollision_HitsMultipleFruitsWithoutTunneling()
        {
            var detector = new SwipeCollisionDetector();
            var targets = new List<MockSliceTarget>
            {
                new MockSliceTarget { TargetId = 1, WorldPosition = new Vector2(-1.5f, 0f), CollisionRadius = 0.6f },
                new MockSliceTarget { TargetId = 2, WorldPosition = new Vector2(0.0f, 0.2f), CollisionRadius = 0.6f },
                new MockSliceTarget { TargetId = 3, WorldPosition = new Vector2(1.8f, -0.1f), CollisionRadius = 0.6f },
                new MockSliceTarget { TargetId = 4, WorldPosition = new Vector2(0.0f, 3.0f), CollisionRadius = 0.6f } // far off path
            };

            var hits = new List<MockSliceTarget>();
            // Single ultra-fast frame swipe spanning entire screen width
            detector.CollectHits(new Vector2(-4f, 0f), new Vector2(4f, 0f), strokeId: 1, targets, hits);

            Assert.AreEqual(3, hits.Count);
            Assert.IsFalse(hits.Exists(t => t.TargetId == 4));
        }

        [Test]
        public void SwipeCollision_DuplicateHitPrevention_NeverRegistersSameTargetTwiceInOneStroke()
        {
            var detector = new SwipeCollisionDetector();
            var target = new MockSliceTarget { TargetId = 42, WorldPosition = Vector2.zero, CollisionRadius = 0.7f };
            var targets = new List<MockSliceTarget> { target };
            var hits = new List<MockSliceTarget>();

            detector.CollectHits(new Vector2(-2f, 0f), new Vector2(2f, 0f), strokeId: 7, targets, hits);
            Assert.AreEqual(1, hits.Count);

            // Second callback in the same stroke must be ignored!
            detector.CollectHits(new Vector2(-1f, 0.1f), new Vector2(1f, -0.1f), strokeId: 7, targets, hits);
            Assert.AreEqual(0, hits.Count);
        }

        [Test]
        public void CutAngleAndLaunchMath_AreAccurate()
        {
            // Horizontal right swipe (0 deg) should align vertical seam (-90 deg)
            Assert.AreEqual(-90f, MathUtils.CalculateCutAngleDegrees(Vector2.right), 0.01f);
            // Vertical upward swipe (90 deg) should align vertical seam (0 deg)
            Assert.AreEqual(0f, MathUtils.CalculateCutAngleDegrees(Vector2.up), 0.01f);

            // Launch math: verify apex height y = y0 + vy^2 / (2g)
            Vector2 spawn = new Vector2(-1f, -5f);
            float g = 13.5f;
            float desiredApexY = 2.8f;
            Vector2 vel = MathUtils.ComputeLaunchVelocity(spawn, 0.5f, desiredApexY, g);
            float actualApex = spawn.y + (vel.y * vel.y) / (2f * g);
            Assert.AreEqual(desiredApexY, actualApex, 0.01f);
        }

        [Test]
        public void ComboSystem_AwardsAllSixTiersAndMultipliersCorrectly()
        {
            var combo = new ComboSystem(_db.ComboConfig);

            // 2 fruits -> no combo
            combo.RegisterFruitSlice(Vector2.zero, 10);
            combo.RegisterFruitSlice(Vector2.right, 10);
            Assert.IsFalse(combo.Flush(out _));

            // Test every tier: 3=NICE!, 4=GREAT!, 5=AMAZING!, 6=FRUIT MASTER!, 7=INSANE COMBO!, 8=LEGENDARY!
            string[] expected = { "NICE!", "GREAT!", "AMAZING!", "FRUIT MASTER!", "INSANE COMBO!", "LEGENDARY!" };
            for (int n = 3; n <= 8; n++)
            {
                for (int i = 0; i < n; i++)
                    combo.RegisterFruitSlice(new Vector2(i * 0.2f, 0f), 10);

                Assert.IsTrue(combo.Flush(out var evt), $"Expected combo for {n} fruits");
                Assert.AreEqual(expected[n - 3], evt.Label);
                Assert.Greater(evt.BonusPoints, 0);
            }
            Assert.AreEqual(8, combo.HighestCombo);
        }

        [Test]
        public void BombInteractions_FollowModeSpecificRules()
        {
            var mc = new ModeController();

            // Classic: instant game over
            mc.StartSession(_db.GetModeConfig(GameModeType.Classic), 0);
            Assert.AreEqual(BombRuleType.InstantGameOver, mc.HandleBombHit());
            Assert.IsTrue(mc.IsSessionOver);
            Assert.IsTrue(mc.EndedByBomb);

            // Arcade: score penalty (-10), session continues
            mc.StartSession(_db.GetModeConfig(GameModeType.Arcade), 0);
            mc.AddFruitSliceScore(_db.GetFruitById("watermelon")); // +12
            Assert.AreEqual(BombRuleType.ScorePenalty, mc.HandleBombHit());
            Assert.AreEqual(2, mc.Score);
            Assert.IsFalse(mc.IsSessionOver);

            // Zen: bombs disabled
            mc.StartSession(_db.GetModeConfig(GameModeType.Zen), 0);
            Assert.IsFalse(mc.AreBombsEnabled());
            Assert.AreEqual(BombRuleType.None, mc.HandleBombHit());
            Assert.IsFalse(mc.IsSessionOver);
        }

        [Test]
        public void ClassicLivesAndMissedFruit_EndSessionAtZeroLives()
        {
            var mc = new ModeController();
            mc.StartSession(_db.GetModeConfig(GameModeType.Classic), 0);
            Assert.AreEqual(3, mc.Lives);

            mc.RegisterMissedFruit();
            Assert.AreEqual(2, mc.Lives);
            Assert.IsFalse(mc.IsSessionOver);

            mc.RegisterMissedFruit();
            mc.RegisterMissedFruit();
            Assert.AreEqual(0, mc.Lives);
            Assert.IsTrue(mc.IsSessionOver);
        }

        [Test]
        public void ArcadeTimerAndFreezePowerUp_WorkCorrectly()
        {
            var mc = new ModeController();
            mc.StartSession(_db.GetModeConfig(GameModeType.Arcade), 0);
            float initial = mc.TimeRemaining;
            Assert.AreEqual(60f, initial, 0.01f);

            // Activate Freeze Berry
            mc.AddFruitSliceScore(_db.GetFruitById("ice_berry"));
            Assert.IsTrue(mc.IsFrozen);

            // Timer must stay paused while Frozen
            mc.Tick(2.0f);
            Assert.AreEqual(initial, mc.TimeRemaining, 0.01f);

            // Expire freeze, then tick countdown to 0
            mc.Tick(6.0f);
            Assert.IsFalse(mc.IsFrozen);
            mc.Tick(65.0f);
            Assert.AreEqual(0f, mc.TimeRemaining, 0.01f);
            Assert.IsTrue(mc.IsSessionOver);
        }

        [Test]
        public void DifficultyDirector_ProgressesSmoothlyAcrossTiersAndEasesAfterMisses()
        {
            var director = new DifficultyDirector(_db.DifficultyProfile, _db.WavePatterns);

            var d0 = director.Evaluate(new DifficultyInput { Score = 10, Mode = GameModeType.Classic, BombsAllowedByMode = true });
            var d1 = director.Evaluate(new DifficultyInput { Score = 80, Mode = GameModeType.Classic, BombsAllowedByMode = true });
            var d2 = director.Evaluate(new DifficultyInput { Score = 200, Mode = GameModeType.Classic, BombsAllowedByMode = true });
            var d3 = director.Evaluate(new DifficultyInput { Score = 380, Mode = GameModeType.Classic, BombsAllowedByMode = true });
            var d4 = director.Evaluate(new DifficultyInput { Score = 620, Mode = GameModeType.Classic, BombsAllowedByMode = true });

            Assert.AreEqual("Beginner", d0.TierName);
            Assert.AreEqual("Easy-Medium", d1.TierName);
            Assert.AreEqual("Medium", d2.TierName);
            Assert.AreEqual("Hard", d3.TierName);
            Assert.AreEqual("Expert", d4.TierName);

            Assert.Less(d4.SpawnInterval, d0.SpawnInterval);
            Assert.Greater(d4.LaunchSpeedMultiplier, d0.LaunchSpeedMultiplier);

            // Adaptive relief after recent misses must stretch interval and lower bomb rate
            var dMiss = director.Evaluate(new DifficultyInput { Score = 380, Mode = GameModeType.Classic, BombsAllowedByMode = true, RecentMisses = 2 });
            Assert.Greater(dMiss.SpawnInterval, d3.SpawnInterval);
            Assert.Less(dMiss.BombProbability, d3.BombProbability);

            // Extreme Survival ramps faster than Classic at same score
            var dExtreme = director.Evaluate(new DifficultyInput { Score = 200, TimeSurvivedSeconds = 40f, Mode = GameModeType.ExtremeSurvival, BombsAllowedByMode = true });
            Assert.Less(dExtreme.SpawnInterval, d2.SpawnInterval);
        }

        [Test]
        public void AllTenWavePatterns_GenerateValidFairWaves()
        {
            var director = new DifficultyDirector(_db.DifficultyProfile, _db.WavePatterns);
            var diff = director.Evaluate(new DifficultyInput { Score = 550, Mode = GameModeType.ExtremeSurvival, BombsAllowedByMode = true });
            var rng = new System.Random(42);

            Assert.AreEqual(10, _db.WavePatterns.Count);
            foreach (var pattern in _db.WavePatterns)
            {
                var wave = WavePatternGenerator.GenerateWave(
                    pattern, diff, 2.6f, -5.8f, 1.4f, 3.6f, 13.5f, true, 1.35f, null, rng);
                Assert.GreaterOrEqual(wave.Count, 1, $"Pattern {pattern.PatternType} produced empty wave");
                foreach (var inst in wave)
                {
                    Assert.Greater(inst.InitialVelocity.y, 0f, "Launch velocity must move upward");
                    Assert.Greater(inst.Gravity, 0f, "Wave instruction must carry effective gravity");
                    float apex = inst.SpawnPosition.y + (inst.InitialVelocity.y * inst.InitialVelocity.y) / (2f * inst.Gravity);
                    Assert.LessOrEqual(apex, 4.4f, $"Pattern {pattern.PatternType} apex {apex:0.00} exceeded playable screen top");
                }
            }
        }

        [Test]
        public void AllFiveGameModes_HaveDistinctNonFruitIconsAndProperRules()
        {
            Assert.AreEqual(5, _db.Modes.Count);
            foreach (var m in _db.Modes)
            {
                StringAssert.StartsWith("FruitSlash/Art/UI/mode_", m.CardArtPath, $"Mode {m.ModeType} should use custom emblem icon");
            }

            // 1. Zen: 90s, no bombs, no lives, missing fruits never ends run, lush waves (MinFruits >= 2)
            var mc = new ModeController();
            mc.StartSession(_db.GetModeConfig(GameModeType.Zen), 0);
            Assert.IsFalse(mc.AreBombsEnabled());
            Assert.AreEqual(0, mc.MaxLives);
            Assert.AreEqual(90f, mc.TimeRemaining, 0.01f);
            Assert.IsFalse(mc.RegisterMissedFruit());
            var director = new DifficultyDirector(_db.DifficultyProfile, _db.WavePatterns);
            var zenDiff = director.Evaluate(new DifficultyInput { Score = 0, Mode = GameModeType.Zen, BombsAllowedByMode = false });
            Assert.GreaterOrEqual(zenDiff.MinFruits, 2);
            Assert.AreEqual(0f, zenDiff.BombProbability, 0.001f);

            // 2. Arcade: 60s, power-ups (DoublePoints, Freeze, Frenzy) active, bombs deduct 10 without game over
            mc.StartSession(_db.GetModeConfig(GameModeType.Arcade), 0);
            Assert.IsTrue(mc.ArePowerUpsEnabled());
            mc.AddFruitSliceScore(_db.GetFruitById("golden_star")); // +35 and enables 2x
            Assert.IsTrue(mc.IsDoublePoints);
            int doubled = mc.AddFruitSliceScore(_db.GetFruitById("apple")); // 10 * 2 = 20
            Assert.AreEqual(20, doubled);
            mc.AddFruitSliceScore(_db.GetFruitById("frenzy_berry"));
            Assert.IsTrue(mc.IsFrenzy);
            Assert.AreEqual(BombRuleType.ScorePenalty, mc.HandleBombHit());
            Assert.IsFalse(mc.IsSessionOver);

            // 3. Extreme Survival: 3 lives, power-ups + bombs enabled, 2x coins, faster than Classic
            var extCfg = _db.GetModeConfig(GameModeType.ExtremeSurvival);
            Assert.AreEqual(2.0f, extCfg.CoinRewardMultiplier, 0.01f);
            mc.StartSession(extCfg, 0);
            Assert.AreEqual(3, mc.Lives);
            Assert.IsTrue(mc.AreBombsEnabled());
            Assert.IsTrue(mc.ArePowerUpsEnabled());
        }

        [Test]
        public void MobileArchitecture_LaunchesFromAllDirections_BalancedFruitSizes_AndGradualLevels()
        {
            // 1. Mobile-balanced fruit scale (no gigantic beach-ball fruits on 20:9 phones)
            foreach (var f in _db.Fruits)
            {
                Assert.LessOrEqual(f.VisualScale, 0.72f, $"Fruit {f.Id} scale {f.VisualScale} is too large for mobile portrait");
                Assert.GreaterOrEqual(f.VisualScale, 0.50f);
            }

            // 2. Multi-directional launches: verify Left side, Right side, AND Bottom launches across consecutive waves
            var director = new DifficultyDirector(_db.DifficultyProfile, _db.WavePatterns);
            var easyDiff = director.Evaluate(new DifficultyInput { Score = 0, Mode = GameModeType.Challenge, BombsAllowedByMode = false });
            var rng = new System.Random(123);
            bool sawLeftSide = false, sawRightSide = false, sawBottom = false;
            float halfW = 3.35f;
            float spawnY = -7.5f;

            for (int w = 0; w < 12; w++)
            {
                var pattern = _db.WavePatterns[w % 4]; // Easy-eligible patterns
                var wave = WavePatternGenerator.GenerateWave(pattern, easyDiff, halfW, spawnY, 0.9f, 4.1f, 10.8f, false, 1.35f, null, rng, w);
                foreach (var inst in wave)
                {
                    if (inst.SpawnPosition.x < -halfW) sawLeftSide = true;
                    else if (inst.SpawnPosition.x > halfW) sawRightSide = true;
                    else if (Mathf.Approximately(inst.SpawnPosition.y, spawnY)) sawBottom = true;
                }
            }
            Assert.IsTrue(sawLeftSide, "Expected waves launching from Left side cannon");
            Assert.IsTrue(sawRightSide, "Expected waves launching from Right side cannon");
            Assert.IsTrue(sawBottom, "Expected waves launching from Bottom launchers");

            // 3. Gradual Level 1 (Easy) -> Level 10 (Master) progression
            Assert.AreEqual(10, _db.ChallengeLevels.Count);
            Assert.IsFalse(_db.GetChallengeLevel(1).BombsEnabled, "Level 1 Easy should have no bombs");
            Assert.IsFalse(_db.GetChallengeLevel(3).BombsEnabled, "Level 3 Easy should still have no bombs");
            Assert.IsTrue(_db.GetChallengeLevel(4).BombsEnabled, "Level 4 Medium should gently introduce bombs");
            for (int i = 1; i < _db.ChallengeLevels.Count; i++)
            {
                Assert.Greater(_db.ChallengeLevels[i].TargetScore, _db.ChallengeLevels[i - 1].TargetScore);
                Assert.Greater(_db.ChallengeLevels[i].DifficultyScoreOffset, _db.ChallengeLevels[i - 1].DifficultyScoreOffset);
            }
        }

        [Test]
        public void ChallengeLevel_TracksObjectivesAndStarsCorrectly()
        {
            var mc = new ModeController();
            var lvl2 = _db.GetChallengeLevel(2); // Score 110 & 5 Watermelons
            mc.StartSession(_db.GetModeConfig(GameModeType.Challenge), 0, lvl2);

            var melon = _db.GetFruitById("watermelon");
            for (int i = 0; i < 4; i++) mc.AddFruitSliceScore(melon);
            mc.AddComboBonus(120); // Score exceeds 110, but only 4/5 melons
            Assert.IsFalse(mc.IsChallengeObjectiveMet());

            mc.AddFruitSliceScore(melon); // 5th melon!
            Assert.IsTrue(mc.IsChallengeObjectiveMet());
            Assert.IsTrue(mc.IsSessionOver, "Challenge level should complete immediately once goal is reached");
            Assert.GreaterOrEqual(mc.ComputeChallengeStars(), 2);
        }

        [Test]
        public void ChallengeLevel_CompletesOnTargetAndUnlocksNextLevel()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "FruitSlashLevelTest_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                var sm = new SaveManager(Path.Combine(tempDir, "save.json"));
                sm.Load();
                Assert.AreEqual(1, sm.Data.HighestUnlockedChallenge);

                var mc = new ModeController();
                var lvl1 = _db.GetChallengeLevel(1); // Target 90 pts
                mc.StartSession(_db.GetModeConfig(GameModeType.Challenge), 0, lvl1);
                mc.Tick(8f);
                mc.AddComboBonus(95);

                Assert.IsTrue(mc.IsChallengeObjectiveMet());
                Assert.IsTrue(mc.ChallengeSucceeded);
                Assert.IsTrue(mc.IsSessionOver);
                Assert.AreEqual(3, mc.ComputeChallengeStars());

                var res = mc.BuildResult(4);
                Assert.IsTrue(res.ChallengeCompleted);
                Assert.AreEqual(1, res.ChallengeLevelIndex);

                sm.RecordMatchResult(res);
                Assert.AreEqual(2, sm.Data.HighestUnlockedChallenge);
                Assert.IsTrue(sm.Data.GetOrCreateChallengeEntry(1).Completed);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Test]
        public void DailyCalendar_AdvancesOnConsecutiveDays_ResetsAfterGap_AndBlocksClockRollback()
        {
            var data = new SaveData();
            data.EnsureDefaults();
            int startCoins = data.Coins;
            var day1 = new System.DateTime(2026, 12, 1);

            Assert.AreEqual(50, DailyRewardCalendar.Claim(data, day1));
            Assert.AreEqual(0, DailyRewardCalendar.Claim(data, day1), "Second claim on the same day must be refused");
            Assert.AreEqual(75, DailyRewardCalendar.Claim(data, day1.AddDays(1)));
            Assert.AreEqual(100, DailyRewardCalendar.Claim(data, day1.AddDays(2)));
            Assert.AreEqual(0, DailyRewardCalendar.Claim(data, day1.AddDays(1)), "Moving the clock back must not grant coins");

            var state = DailyRewardCalendar.Evaluate(data.DailyLastClaimDate, data.DailyStreakCount, day1.AddDays(5));
            Assert.IsTrue(state.CanClaimToday);
            Assert.IsTrue(state.StreakWasReset);
            Assert.AreEqual(0, state.TodayIndex);
            Assert.AreEqual(startCoins + 225, data.Coins);
        }

        [Test]
        public void DailyCalendar_DaySevenPaysChest_ThenCycleRestarts()
        {
            var data = new SaveData();
            data.EnsureDefaults();
            var d = new System.DateTime(2026, 1, 10);
            int total = 0;
            for (int i = 0; i < 7; i++) total += DailyRewardCalendar.Claim(data, d.AddDays(i));
            Assert.AreEqual(1100, total);
            Assert.AreEqual(7, data.DailyStreakCount);

            var next = DailyRewardCalendar.Evaluate(data.DailyLastClaimDate, data.DailyStreakCount, d.AddDays(7));
            Assert.IsTrue(next.CanClaimToday);
            Assert.AreEqual(0, next.TodayIndex);
            Assert.AreEqual(50, DailyRewardCalendar.Claim(data, d.AddDays(7)));
        }

        [Test]
        public void SaveData_V1Migration_MapsLegacyNeonThemesToJuiceBarThemes()
        {
            var legacy = new SaveData
            {
                Version = 1,
                EquippedBackgroundId = "cyber_grid",
                UnlockedBackgroundIds = new List<string> { "midnight_dojo", "cyber_grid" }
            };
            legacy.MigrateIfNeeded();
            legacy.EnsureDefaults();

            Assert.AreEqual(SaveData.CurrentVersion, legacy.Version);
            Assert.AreEqual("berry_blast", legacy.EquippedBackgroundId);
            CollectionAssert.Contains(legacy.UnlockedBackgroundIds, "sunset_juice");
            CollectionAssert.Contains(legacy.UnlockedBackgroundIds, "berry_blast");
            CollectionAssert.DoesNotContain(legacy.UnlockedBackgroundIds, "midnight_dojo");
            Assert.IsNotNull(_db.GetBackgroundById(legacy.EquippedBackgroundId));
            Assert.AreEqual("berry_blast", _db.GetBackgroundById(legacy.EquippedBackgroundId).Id);
        }

        [Test]
        public void SaveManager_PersistsAndRecoversFromCorruptionSafely()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "FruitSlashSaveTest_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            string savePath = Path.Combine(tempDir, "save.json");

            try
            {
                var sm = new SaveManager(savePath);
                sm.Load();
                sm.AddCoins(250);
                Assert.IsTrue(sm.TryUnlockBlade("fire_inferno", 150));
                sm.Data.TrySetBestScore(GameModeType.ExtremeSurvival, 420);
                sm.Save();

                // Second save rotates backup
                sm.AddCoins(50);
                sm.Save();

                // Verify fresh load restores values
                var smReload = new SaveManager(savePath);
                smReload.Load();
                Assert.AreEqual(250, smReload.Data.Coins); // 100 initial + 250 - 150 + 50
                Assert.IsTrue(smReload.IsBladeUnlocked("fire_inferno"));
                Assert.AreEqual("fire_inferno", smReload.Data.EquippedBladeId);
                Assert.AreEqual(420, smReload.Data.BestExtremeScore);

                // Corrupt primary file -> must recover cleanly from .bak!
                File.WriteAllText(savePath, "{CORRUPTED_JSON!!!");
                var smRecover = new SaveManager(savePath);
                smRecover.Load();
                Assert.IsTrue(smRecover.LastLoadRecoveredFromBackup);
                Assert.AreEqual(420, smRecover.Data.BestExtremeScore);

                // Corrupt both primary and backup -> must reset safely to defaults without throwing!
                File.WriteAllText(savePath, "INVALID");
                File.WriteAllText(savePath + ".bak", "INVALID");
                var smReset = new SaveManager(savePath);
                smReset.Load();
                Assert.IsTrue(smReset.LastLoadResetCorruptData);
                Assert.AreEqual("classic_cyber", smReset.Data.EquippedBladeId);
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }
    }
}
