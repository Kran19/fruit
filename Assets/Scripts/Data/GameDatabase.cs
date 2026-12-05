using System.Collections.Generic;
using FruitSlash.Core;
using UnityEngine;

namespace FruitSlash.Data
{
    /// <summary>
    /// Central ScriptableObject registry. Loads baked ScriptableObjects from Resources/FruitSlash/Data
    /// when present, and automatically populates complete production defaults if not yet baked in Editor.
    /// </summary>
    public class GameDatabase
    {
        public readonly List<FruitDefinitionSO> Fruits = new List<FruitDefinitionSO>();
        public readonly List<FruitDefinitionSO> RegularFruits = new List<FruitDefinitionSO>();
        public readonly List<FruitDefinitionSO> SpecialFruits = new List<FruitDefinitionSO>();
        public readonly List<BladeDefinitionSO> Blades = new List<BladeDefinitionSO>();
        public readonly List<BackgroundThemeSO> Backgrounds = new List<BackgroundThemeSO>();
        public readonly List<GameModeConfigSO> Modes = new List<GameModeConfigSO>();
        public readonly List<ChallengeLevelSO> ChallengeLevels = new List<ChallengeLevelSO>();
        public readonly List<WavePatternSO> WavePatterns = new List<WavePatternSO>();
        public readonly List<RewardDefinitionSO> Rewards = new List<RewardDefinitionSO>();

        public ComboConfigSO ComboConfig { get; private set; }
        public DifficultyProfileSO DifficultyProfile { get; private set; }

        private static GameDatabase _instance;
        public static GameDatabase Instance => _instance ?? (_instance = Build());

        public static void ResetForTests() => _instance = null;

        public static GameDatabase Build()
        {
            var db = new GameDatabase();
            db.LoadOrCreateAll();
            return db;
        }

        private void LoadOrCreateAll()
        {
            // Fruits
            var loadedFruits = Resources.LoadAll<FruitDefinitionSO>("FruitSlash/Data/Fruits");
            if (loadedFruits != null && loadedFruits.Length > 0)
            {
                Fruits.AddRange(loadedFruits);
            }
            else
            {
                CreateDefaultFruits();
            }

            foreach (var f in Fruits)
            {
                if (f.IsBonusFruit || f.PowerUp != PowerUpType.None) SpecialFruits.Add(f);
                else RegularFruits.Add(f);
            }

            // Blades
            var loadedBlades = Resources.LoadAll<BladeDefinitionSO>("FruitSlash/Data/Blades");
            if (loadedBlades != null && loadedBlades.Length > 0) Blades.AddRange(loadedBlades);
            else CreateDefaultBlades();

            // Backgrounds
            var loadedBgs = Resources.LoadAll<BackgroundThemeSO>("FruitSlash/Data/Backgrounds");
            if (loadedBgs != null && loadedBgs.Length > 0) Backgrounds.AddRange(loadedBgs);
            else CreateDefaultBackgrounds();

            // Modes
            var loadedModes = Resources.LoadAll<GameModeConfigSO>("FruitSlash/Data/Modes");
            if (loadedModes != null && loadedModes.Length > 0) Modes.AddRange(loadedModes);
            else CreateDefaultModes();

            // Challenges
            var loadedChallenges = Resources.LoadAll<ChallengeLevelSO>("FruitSlash/Data/Challenges");
            if (loadedChallenges != null && loadedChallenges.Length > 0)
            {
                ChallengeLevels.AddRange(loadedChallenges);
                ChallengeLevels.Sort((a, b) => a.LevelIndex.CompareTo(b.LevelIndex));
            }
            else
            {
                CreateDefaultChallenges();
            }

            // Wave Patterns
            var loadedWaves = Resources.LoadAll<WavePatternSO>("FruitSlash/Data/Waves");
            if (loadedWaves != null && loadedWaves.Length > 0) WavePatterns.AddRange(loadedWaves);
            else CreateDefaultWavePatterns();

            // Rewards
            var loadedRewards = Resources.LoadAll<RewardDefinitionSO>("FruitSlash/Data/Rewards");
            if (loadedRewards != null && loadedRewards.Length > 0) Rewards.AddRange(loadedRewards);
            else CreateDefaultRewards();

            // Combo & Difficulty
            ComboConfig = Resources.Load<ComboConfigSO>("FruitSlash/Data/ComboConfig");
            if (ComboConfig == null) ComboConfig = ScriptableObject.CreateInstance<ComboConfigSO>();

            DifficultyProfile = Resources.Load<DifficultyProfileSO>("FruitSlash/Data/DifficultyProfile");
            if (DifficultyProfile == null) DifficultyProfile = ScriptableObject.CreateInstance<DifficultyProfileSO>();
        }

        public FruitDefinitionSO GetFruitById(string id)
        {
            for (int i = 0; i < Fruits.Count; i++)
                if (Fruits[i].Id == id) return Fruits[i];
            return RegularFruits.Count > 0 ? RegularFruits[0] : null;
        }

        public BladeDefinitionSO GetBladeById(string id)
        {
            for (int i = 0; i < Blades.Count; i++)
                if (Blades[i].Id == id) return Blades[i];
            return Blades.Count > 0 ? Blades[0] : null;
        }

        public BackgroundThemeSO GetBackgroundById(string id)
        {
            for (int i = 0; i < Backgrounds.Count; i++)
                if (Backgrounds[i].Id == id) return Backgrounds[i];
            return Backgrounds.Count > 0 ? Backgrounds[0] : null;
        }

        public GameModeConfigSO GetModeConfig(GameModeType type)
        {
            for (int i = 0; i < Modes.Count; i++)
                if (Modes[i].ModeType == type) return Modes[i];
            return Modes.Count > 0 ? Modes[0] : null;
        }

        public ChallengeLevelSO GetChallengeLevel(int levelIndex)
        {
            for (int i = 0; i < ChallengeLevels.Count; i++)
                if (ChallengeLevels[i].LevelIndex == levelIndex) return ChallengeLevels[i];
            return ChallengeLevels.Count > 0 ? ChallengeLevels[0] : null;
        }

        private void AddFruit(
            string id, string name, int pts, int weight, float radius, float scale,
            Color juice, Color rind, float pitch, FruitImpactSoundType impact,
            bool isBonus = false, PowerUpType powerUp = PowerUpType.None)
        {
            var f = ScriptableObject.CreateInstance<FruitDefinitionSO>();
            f.name = id;
            f.Id = id;
            f.DisplayName = name;
            f.Points = pts;
            f.SpawnWeight = weight;
            f.CollisionRadius = radius;
            f.VisualScale = scale;
            f.JuiceColor = juice;
            f.RindColor = rind;
            f.SlicePitch = pitch;
            f.ImpactSound = impact;
            f.IsBonusFruit = isBonus;
            f.PowerUp = powerUp;
            f.PowerUpDuration = 6.5f;
            f.WholeSpriteResourcePath = $"FruitSlash/Art/Fruits/{id}_whole";
            f.LeftHalfSpriteResourcePath = $"FruitSlash/Art/Fruits/{id}_left";
            f.RightHalfSpriteResourcePath = $"FruitSlash/Art/Fruits/{id}_right";
            Fruits.Add(f);
        }

        private void CreateDefaultFruits()
        {
            AddFruit("watermelon", "Watermelon", 12, 10, 0.70f, 0.94f, new Color(1f, 0.18f, 0.36f), new Color(0.14f, 0.72f, 0.28f), 0.90f, FruitImpactSoundType.Wet);
            AddFruit("apple", "Apple", 10, 12, 0.58f, 0.80f, new Color(1f, 0.24f, 0.34f), new Color(0.92f, 0.12f, 0.24f), 1.05f, FruitImpactSoundType.Crunch);
            AddFruit("orange", "Orange", 10, 12, 0.60f, 0.82f, new Color(1f, 0.55f, 0.10f), new Color(1f, 0.48f, 0.06f), 1.00f, FruitImpactSoundType.Wet);
            AddFruit("banana", "Banana", 10, 11, 0.58f, 0.84f, new Color(1f, 0.90f, 0.12f), new Color(0.95f, 0.82f, 0.08f), 1.12f, FruitImpactSoundType.Squish);
            AddFruit("pineapple", "Pineapple", 15, 8, 0.68f, 0.96f, new Color(1f, 0.82f, 0.14f), new Color(0.88f, 0.58f, 0.08f), 0.92f, FruitImpactSoundType.Crunch);
            AddFruit("strawberry", "Strawberry", 12, 11, 0.52f, 0.74f, new Color(1f, 0.16f, 0.32f), new Color(0.85f, 0.08f, 0.22f), 1.22f, FruitImpactSoundType.Squish);
            AddFruit("kiwi", "Kiwi", 12, 10, 0.55f, 0.78f, new Color(0.36f, 0.92f, 0.18f), new Color(0.62f, 0.44f, 0.24f), 1.15f, FruitImpactSoundType.Squish);
            AddFruit("lemon", "Lemon", 10, 10, 0.56f, 0.78f, new Color(1f, 0.94f, 0.18f), new Color(0.92f, 0.82f, 0.08f), 1.18f, FruitImpactSoundType.Wet);
            AddFruit("mango", "Mango", 14, 9, 0.62f, 0.84f, new Color(1f, 0.68f, 0.12f), new Color(1f, 0.34f, 0.22f), 1.02f, FruitImpactSoundType.Wet);
            AddFruit("dragonfruit", "Dragonfruit", 18, 7, 0.64f, 0.88f, new Color(1f, 0.22f, 0.62f), new Color(0.95f, 0.12f, 0.52f), 1.08f, FruitImpactSoundType.Wet);

            // Arcade bonus & power-up fruits
            AddFruit("golden_star", "Golden Star", 35, 3, 0.64f, 0.88f, new Color(1f, 0.90f, 0.0f), new Color(1f, 0.75f, 0.08f), 1.28f, FruitImpactSoundType.Crunch, isBonus: true, powerUp: PowerUpType.DoublePoints);
            AddFruit("ice_berry", "Freeze Berry", 20, 3, 0.62f, 0.84f, new Color(0.24f, 0.92f, 1f), new Color(0.12f, 0.68f, 1f), 1.32f, FruitImpactSoundType.Crunch, isBonus: false, powerUp: PowerUpType.Freeze);
            AddFruit("frenzy_berry", "Frenzy Berry", 20, 3, 0.62f, 0.84f, new Color(1f, 0.28f, 0.86f), new Color(0.68f, 0.16f, 1f), 1.36f, FruitImpactSoundType.Wet, isBonus: false, powerUp: PowerUpType.Frenzy);
        }

        private void CreateDefaultBlades()
        {
            Blades.Add(MakeBlade("classic_cyber", "Cyber Frost", "Classic white-blue neon energy slash with plasma sparks.", 0, true,
                new Color(0.96f, 0.99f, 1f), new Color(0.22f, 0.86f, 1f), new Color(0.08f, 0.36f, 0.96f, 0f),
                0.28f, 0.20f, BladeParticleStyle.Sparks, new Color(0.55f, 0.95f, 1f), 0f, 0f));

            Blades.Add(MakeBlade("fire_inferno", "Inferno Blaze", "Blazing orange-red flame trail that ignites glowing embers.", 150, false,
                new Color(1f, 0.96f, 0.65f), new Color(1f, 0.45f, 0.08f), new Color(0.95f, 0.10f, 0.12f, 0f),
                0.32f, 0.23f, BladeParticleStyle.Embers, new Color(1f, 0.56f, 0.12f), -0.06f, -0.05f));

            Blades.Add(MakeBlade("electric_volt", "Volt Surge", "High-voltage purple-blue lightning slash with crisp arcs.", 300, false,
                new Color(0.95f, 0.88f, 1f), new Color(0.64f, 0.26f, 1f), new Color(0.18f, 0.52f, 1f, 0f),
                0.30f, 0.21f, BladeParticleStyle.Lightning, new Color(0.75f, 0.45f, 1f), 0.10f, 0.08f));

            Blades.Add(MakeBlade("neon_lime", "Acid Viper", "Razor-sharp fresh lime plasma trail with toxic glow.", 500, false,
                new Color(0.94f, 1f, 0.82f), new Color(0.36f, 0.95f, 0.18f), new Color(0.08f, 0.68f, 0.28f, 0f),
                0.31f, 0.22f, BladeParticleStyle.NeonLeaves, new Color(0.42f, 1f, 0.28f), 0.05f, 0.06f));

            Blades.Add(MakeBlade("solar_emperor", "Solar Nova", "Radiant electric gold champion blade with star trails.", 800, false,
                new Color(1f, 1f, 0.90f), new Color(1f, 0.88f, 0.08f), new Color(1f, 0.42f, 0.08f, 0f),
                0.35f, 0.25f, BladeParticleStyle.SolarStars, new Color(1f, 0.92f, 0.20f), 0.08f, 0.12f));
        }

        private static BladeDefinitionSO MakeBlade(
            string id, string name, string desc, int cost, bool unlocked,
            Color head, Color mid, Color tail, float width, float life,
            BladeParticleStyle style, Color pColor, float whooshOffset, float sliceOffset)
        {
            var b = ScriptableObject.CreateInstance<BladeDefinitionSO>();
            b.name = id;
            b.Id = id;
            b.DisplayName = name;
            b.Description = desc;
            b.Cost = cost;
            b.UnlockedByDefault = unlocked;
            b.HeadColor = head;
            b.MidColor = mid;
            b.TailColor = tail;
            b.TrailWidth = width;
            b.TrailLifetime = life;
            b.ParticleStyle = style;
            b.ParticleColor = pColor;
            b.WhooshPitchOffset = whooshOffset;
            b.SlicePitchOffset = sliceOffset;
            return b;
        }

        private void CreateDefaultBackgrounds()
        {
            Backgrounds.Add(MakeBg("midnight_dojo", "Midnight Neon Dojo", "Deep navy and charcoal arena with crisp neon rim lighting.", 0, true,
                "FruitSlash/Art/Backgrounds/bg_midnight_dojo", new Color(1f, 0.18f, 0.36f), new Color(0.22f, 0.85f, 1f)));

            Backgrounds.Add(MakeBg("cyber_grid", "Cyber Synth Grid", "Electric indigo synthwave horizon with violet neon perspective.", 200, false,
                "FruitSlash/Art/Backgrounds/bg_cyber_grid", new Color(0.75f, 0.24f, 1f), new Color(0.22f, 0.90f, 1f)));

            Backgrounds.Add(MakeBg("tropical_neon", "Tropical Pulse", "Dark emerald night grove glowing with juicy lime and orange.", 350, false,
                "FruitSlash/Art/Backgrounds/bg_tropical_neon", new Color(0.36f, 0.90f, 0.18f), new Color(1f, 0.55f, 0.10f)));

            Backgrounds.Add(MakeBg("deep_space", "Cosmic Arcade", "Deep space starfield illuminated by electric nebula halos.", 500, false,
                "FruitSlash/Art/Backgrounds/bg_deep_space", new Color(0.58f, 0.32f, 1f), new Color(1f, 0.24f, 0.62f)));

            Backgrounds.Add(MakeBg("volcanic_arena", "Ember Foundry", "Obsidian charcoal forge lit with molten orange-gold embers.", 750, false,
                "FruitSlash/Art/Backgrounds/bg_volcanic_arena", new Color(1f, 0.36f, 0.12f), new Color(1f, 0.88f, 0.08f)));
        }

        private static BackgroundThemeSO MakeBg(string id, string name, string desc, int cost, bool unlocked, string path, Color p, Color s)
        {
            var bg = ScriptableObject.CreateInstance<BackgroundThemeSO>();
            bg.name = id;
            bg.Id = id;
            bg.DisplayName = name;
            bg.Description = desc;
            bg.Cost = cost;
            bg.UnlockedByDefault = unlocked;
            bg.SpriteResourcePath = path;
            bg.AccentPrimary = p;
            bg.AccentSecondary = s;
            bg.AmbientParticleColor = new Color(s.r, s.g, s.b, 0.40f);
            return bg;
        }

        private void CreateDefaultModes()
        {
            Modes.Add(MakeMode(GameModeType.Classic, "CLASSIC", "3 Lives • Bombs End Run • Beat Your Best",
                new Color(1f, 0.18f, 0.36f), true, 3, false, 0f, true, BombRuleType.InstantGameOver, 0, false, true, 1.0f, 1.0f));

            Modes.Add(MakeMode(GameModeType.Arcade, "ARCADE", "60s Blitz • Power-Ups • Bomb -10 Pts",
                new Color(1f, 0.55f, 0.10f), false, 0, true, 60f, true, BombRuleType.ScorePenalty, 10, true, true, 1.15f, 1.1f));

            Modes.Add(MakeMode(GameModeType.Zen, "ZEN", "90s Chill • Zero Bombs • Infinite Combos",
                new Color(0.36f, 0.90f, 0.18f), false, 0, true, 90f, false, BombRuleType.None, 0, false, false, 0.85f, 0.9f));

            Modes.Add(MakeMode(GameModeType.Challenge, "CHALLENGE", "10 Missions • Targets & Star Rewards",
                new Color(0.22f, 0.86f, 1f), true, 4, true, 45f, true, BombRuleType.LifePenalty, 15, false, true, 1.35f, 1.25f));

            Modes.Add(MakeMode(GameModeType.ExtremeSurvival, "EXTREME SURVIVAL", "High-Speed 10-Wave Director • 2x Coins",
                new Color(1f, 0.88f, 0.0f), true, 3, false, 0f, true, BombRuleType.InstantGameOver, 0, true, true, 2.0f, 1.6f));
        }

        private static GameModeConfigSO MakeMode(
            GameModeType type, string name, string sub, Color accent,
            bool useLives, int lives, bool useTimer, float duration,
            bool bombs, BombRuleType bombRule, int bombPenalty,
            bool powerUps, bool bonusFruits, float coinMult, float xpMult)
        {
            var m = ScriptableObject.CreateInstance<GameModeConfigSO>();
            m.name = type.ToString();
            m.ModeType = type;
            m.DisplayName = name;
            m.Subtitle = sub;
            m.AccentColor = accent;
            m.UseLives = useLives;
            m.InitialLives = lives;
            m.UseTimer = useTimer;
            m.SessionDurationSeconds = duration;
            m.BombsEnabled = bombs;
            m.BombRule = bombRule;
            m.BombScorePenalty = bombPenalty;
            m.PowerUpsEnabled = powerUps;
            m.BonusFruitsEnabled = bonusFruits;
            m.CoinRewardMultiplier = coinMult;
            m.XpMultiplier = xpMult;
            return m;
        }

        private void CreateDefaultChallenges()
        {
            ChallengeLevels.Add(MakeChallenge(1, "Juicy Warmup", "Slice your way to 90 points!", 90, "", 0, 40f, 5, false, 0, 45));
            ChallengeLevels.Add(MakeChallenge(2, "Melon Madness", "Reach 110 points & slice 5 Watermelons.", 110, "watermelon", 5, 45f, 5, false, 30, 60));
            ChallengeLevels.Add(MakeChallenge(3, "Citrus Rush", "Reach 140 points & slice 6 Oranges.", 140, "orange", 6, 45f, 4, true, 60, 75));
            ChallengeLevels.Add(MakeChallenge(4, "Apple Harvest", "Reach 180 points & slice 6 Apples.", 180, "apple", 6, 50f, 4, true, 100, 90));
            ChallengeLevels.Add(MakeChallenge(5, "Tropical Storm", "Score 220 points & slice 5 Pineapples.", 220, "pineapple", 5, 50f, 4, true, 150, 110));
            ChallengeLevels.Add(MakeChallenge(6, "Berry Blitz", "Score 260 points & slice 7 Strawberries.", 260, "strawberry", 7, 50f, 3, true, 200, 130));
            ChallengeLevels.Add(MakeChallenge(7, "Electric Lime", "Score 310 points & slice 7 Kiwis.", 310, "kiwi", 7, 55f, 3, true, 260, 150));
            ChallengeLevels.Add(MakeChallenge(8, "Dragon Fury", "Score 370 points & slice 6 Dragonfruits.", 370, "dragonfruit", 6, 55f, 3, true, 320, 180));
            ChallengeLevels.Add(MakeChallenge(9, "Combo Master", "Score 450 points with max 3 misses!", 450, "", 0, 55f, 3, true, 400, 220));
            ChallengeLevels.Add(MakeChallenge(10, "Neon Grandmaster", "Survive the storm & hit 550 points!", 550, "watermelon", 8, 60f, 2, true, 500, 300));
        }

        private static ChallengeLevelSO MakeChallenge(
            int idx, string title, string desc, int targetScore, string fruitId, int fruitCount,
            float timeLimit, int maxMisses, bool bombs, int diffOffset, int reward)
        {
            var c = ScriptableObject.CreateInstance<ChallengeLevelSO>();
            c.name = $"Challenge_{idx:00}";
            c.LevelIndex = idx;
            c.Title = title;
            c.Description = desc;
            c.TargetScore = targetScore;
            c.RequiredFruitId = fruitId;
            c.RequiredFruitCount = fruitCount;
            c.TimeLimitSeconds = timeLimit;
            c.MaxMisses = maxMisses;
            c.BombsEnabled = bombs;
            c.DifficultyScoreOffset = diffOffset;
            c.RewardCoins = reward;
            c.TwoStarBonusScore = Mathf.Max(30, targetScore / 4);
            c.ThreeStarBonusScore = Mathf.Max(70, targetScore / 2);
            return c;
        }

        private void CreateDefaultWavePatterns()
        {
            AddWave(WavePatternType.SingleLaunch, "Single Launch", 0, 1.2f, 1, 1, false, 0.0f, 1.35f);
            AddWave(WavePatternType.DoubleLaunch, "Double Launch", 0, 1.5f, 2, 2, false, 0.12f, 1.30f);
            AddWave(WavePatternType.TripleCluster, "Triple Cluster", 0, 1.4f, 3, 3, false, 0.08f, 1.25f);
            AddWave(WavePatternType.DiagonalWave, "Diagonal Wave", 1, 1.3f, 3, 5, false, 0.15f, 1.20f);
            AddWave(WavePatternType.CrossWave, "Cross Wave", 1, 1.2f, 4, 4, true, 0.10f, 1.15f);
            AddWave(WavePatternType.BombMix, "Bomb Mix", 1, 1.1f, 2, 4, true, 0.14f, 1.20f);
            AddWave(WavePatternType.RainWave, "Rain Wave", 2, 1.1f, 4, 6, false, 0.18f, 1.15f);
            AddWave(WavePatternType.MegaCombo, "Mega Combo", 2, 1.0f, 5, 7, false, 0.06f, 1.15f);
            AddWave(WavePatternType.TrapWave, "Trap Wave", 3, 0.9f, 3, 5, true, 0.12f, 1.10f);
            AddWave(WavePatternType.FinalRush, "Final Rush", 4, 0.9f, 6, 8, true, 0.10f, 1.00f);
        }

        private void AddWave(WavePatternType type, string name, int minTier, float weight, int minF, int maxF, bool bomb, float stagger, float reaction)
        {
            var w = ScriptableObject.CreateInstance<WavePatternSO>();
            w.name = type.ToString();
            w.PatternType = type;
            w.DisplayName = name;
            w.MinDifficultyTier = minTier;
            w.SelectionWeight = weight;
            w.MinFruits = minF;
            w.MaxFruits = maxF;
            w.AllowsBomb = bomb;
            w.BurstStaggerSeconds = stagger;
            w.MinReactionWindowSeconds = reaction;
            WavePatterns.Add(w);
        }

        private void CreateDefaultRewards()
        {
            AddReward("slice_25", "First Blood", "Slice 25 fruits total.", RewardStatType.TotalFruitsSliced, 25, 75);
            AddReward("slice_150", "Juice Factory", "Slice 150 fruits total.", RewardStatType.TotalFruitsSliced, 150, 150);
            AddReward("slice_500", "Neon Ninja", "Slice 500 fruits total.", RewardStatType.TotalFruitsSliced, 500, 350);
            AddReward("combo_4", "Combo Striker", "Trigger a 4+ fruit GREAT combo.", RewardStatType.BestCombo, 4, 120);
            AddReward("combo_6", "Fruit Master", "Trigger a 6+ fruit combo.", RewardStatType.BestCombo, 6, 250);
            AddReward("classic_200", "Classic Ace", "Score 200+ in Classic Mode.", RewardStatType.BestClassicScore, 200, 180);
            AddReward("arcade_350", "Arcade Champion", "Score 350+ in Arcade Mode.", RewardStatType.BestArcadeScore, 350, 220);
            AddReward("extreme_300", "Extreme Legend", "Score 300+ in Extreme Survival.", RewardStatType.BestExtremeScore, 300, 400);
        }

        private void AddReward(string id, string title, string desc, RewardStatType stat, int target, int coins)
        {
            var r = ScriptableObject.CreateInstance<RewardDefinitionSO>();
            r.name = id;
            r.Id = id;
            r.Title = title;
            r.Description = desc;
            r.StatType = stat;
            r.TargetValue = target;
            r.CoinReward = coins;
            Rewards.Add(r);
        }
    }
}
