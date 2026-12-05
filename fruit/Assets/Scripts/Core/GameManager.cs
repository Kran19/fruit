using System.Collections;
using System.Collections.Generic;
using FruitSlash.Audio;
using FruitSlash.Data;
using FruitSlash.Gameplay;
using FruitSlash.Input;
using FruitSlash.Persistence;
using FruitSlash.VFX;
using UnityEngine;

namespace FruitSlash.Core
{
    /// <summary>
    /// Top-level runtime coordinator linking game state, active mode, swipe input,
    /// collision detection, fruit spawning, VFX, audio, background theme, and persistence.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState CurrentState { get; private set; } = GameState.Splash;
        public GameModeType SelectedMode { get; private set; } = GameModeType.Classic;
        public int SelectedChallengeIndex { get; private set; } = 1;
        public MatchResultData LastMatchResult { get; private set; }

        public ModeController ModeController { get; private set; }
        public ComboSystem ComboSystem { get; private set; }
        public DifficultyDirector DifficultyDirector { get; private set; }

        private const float BaseOrthoSize = 5.0f;
        private const float MinPortraitHalfWidth = 3.35f;

        private Camera _mainCamera;
        private CameraShakeController _cameraShake;
        private SwipeInputHandler _swipeInput;
        private SlashEffectController _slashEffect;
        private SwipeCollisionDetector _collisionDetector;
        private FruitSpawner _spawner;
        private FruitVFXController _vfx;
        private SpriteRenderer _backgroundRenderer;
        private float _lastCameraAspect = -1f;

        private readonly List<FruitEntity> _fruitHitBuffer = new List<FruitEntity>(16);
        private readonly List<BombEntity> _bombHitBuffer = new List<BombEntity>(4);

        private PowerUpType _lastNotifiedPowerUp = PowerUpType.None;
        private float _lastNotifiedPowerUpTime = -1f;
        private bool _isTransitioningGameOver;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            int targetFps = 60;
            double hz = Screen.currentResolution.refreshRateRatio.value;
            if (hz > 65.0) targetFps = Mathf.Clamp(Mathf.RoundToInt((float)hz), 60, 120);
            Application.targetFrameRate = targetFps;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            InitializeSystems();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                GameEvents.OnBladeChanged -= HandleBladeChanged;
                GameEvents.OnBackgroundChanged -= HandleBackgroundChanged;
                GameEvents.OnSettingsChanged -= ApplyRuntimeSettings;
                Instance = null;
            }
        }

        private void InitializeSystems()
        {
            var db = GameDatabase.Instance;
            var save = SaveManager.Instance;

            ModeController = new ModeController();
            ComboSystem = new ComboSystem(db.ComboConfig);
            DifficultyDirector = new DifficultyDirector(db.DifficultyProfile, db.WavePatterns);
            _collisionDetector = new SwipeCollisionDetector();

            // Camera setup
            _mainCamera = Camera.main;
            if (_mainCamera == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                _mainCamera = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            _mainCamera.orthographic = true;
            ConfigureCameraProjection();
            _mainCamera.backgroundColor = new Color(0.03f, 0.16f, 0.29f, 1f);
            _mainCamera.transform.position = new Vector3(0f, 0f, -10f);
            _cameraShake = _mainCamera.GetComponent<CameraShakeController>() ?? _mainCamera.gameObject.AddComponent<CameraShakeController>();

            // AudioManager
            if (AudioManager.Instance == null)
            {
                new GameObject("AudioManager").AddComponent<AudioManager>();
            }

            // World Background Renderer
            var bgGo = new GameObject("ArenaBackground");
            bgGo.transform.position = new Vector3(0f, 0f, 2f);
            _backgroundRenderer = bgGo.AddComponent<SpriteRenderer>();
            _backgroundRenderer.sortingOrder = -10;

            // VFX
            _vfx = new GameObject("FruitVFXController").AddComponent<FruitVFXController>();

            // Slash Trail & Input
            _slashEffect = new GameObject("SlashEffectController").AddComponent<SlashEffectController>();
            _swipeInput = new GameObject("SwipeInputHandler").AddComponent<SwipeInputHandler>();
            _swipeInput.Initialize(_mainCamera, _slashEffect);
            _swipeInput.OnSwipeSegment += HandleSwipeSegment;

            // Spawner
            _spawner = new GameObject("FruitSpawner").AddComponent<FruitSpawner>();
            ConfigureCameraProjection();
            FitBackgroundToCamera();
            _spawner.ConfigurePlayBounds(_mainCamera);
            _spawner.OnFruitMissed += HandleFruitMissed;
            _spawner.OnRequestDifficulty = EvaluateCurrentDifficulty;
            _spawner.OnRequestWavePattern = () => DifficultyDirector.SelectNextWavePattern(EvaluateCurrentDifficulty(), ModeController.AreBombsEnabled());
            _spawner.OnQueryBombsAllowed = () => ModeController.AreBombsEnabled();
            _spawner.OnQueryPowerUpsAllowed = () => ModeController.ArePowerUpsEnabled();
            _spawner.OnQueryBonusFruitsAllowed = () => ModeController.ModeConfig != null && ModeController.ModeConfig.BonusFruitsEnabled;
            _spawner.OnQueryHasActivePowerUp = () => ModeController.ActivePowerUp != PowerUpType.None;
            _spawner.OnQueryBiasFruitId = () => ModeController.ActiveChallenge != null ? ModeController.ActiveChallenge.RequiredFruitId : null;

            GameEvents.OnBladeChanged += HandleBladeChanged;
            GameEvents.OnBackgroundChanged += HandleBackgroundChanged;
            GameEvents.OnSettingsChanged += ApplyRuntimeSettings;

            HandleBladeChanged(save.Data.EquippedBladeId);
            HandleBackgroundChanged(save.Data.EquippedBackgroundId);
            ApplyRuntimeSettings();
        }

        public void SetState(GameState next)
        {
            if (CurrentState == next) return;
            GameState prev = CurrentState;
            CurrentState = next;

            bool playing = next == GameState.Playing;
            _swipeInput.SetInputEnabled(playing);
            Time.timeScale = next == GameState.Paused || (next == GameState.Settings && prev == GameState.Paused) ? 0f : 1f;

            if (next == GameState.MainMenu || next == GameState.ModeSelect || next == GameState.BladeShop ||
                next == GameState.BackgroundShop || next == GameState.ChallengeSelect || next == GameState.Rewards)
            {
                _spawner.StopSpawning();
                _spawner.ClearAllEntities();
                _vfx.ClearAll();
                _slashEffect.ClearImmediate();
                AudioManager.Instance?.PlayMenuMusic();
            }

            GameEvents.RaiseStateChanged(prev, next);
        }

        public void StartGame(GameModeType mode, int challengeLevelIndex = 1)
        {
            SelectedMode = mode;
            SelectedChallengeIndex = challengeLevelIndex;
            _isTransitioningGameOver = false;

            var db = GameDatabase.Instance;
            var save = SaveManager.Instance;
            var modeConfig = db.GetModeConfig(mode);
            ChallengeLevelSO challenge = mode == GameModeType.Challenge ? db.GetChallengeLevel(challengeLevelIndex) : null;

            int bestScore = mode == GameModeType.Challenge && challenge != null
                ? save.Data.GetOrCreateChallengeEntry(challenge.LevelIndex).BestScore
                : save.Data.GetBestScore(mode);

            ModeController.StartSession(modeConfig, bestScore, challenge);
            GameEvents.RaiseMatchStarting();
            ComboSystem.Reset();
            DifficultyDirector.Reset();
            _collisionDetector.Reset();
            ConfigureCameraProjection();
            FitBackgroundToCamera();
            _spawner.ConfigurePlayBounds(_mainCamera);
            _spawner.ClearAllEntities();
            _vfx.ClearAll();
            _slashEffect.ClearImmediate();
            _cameraShake.ResetImmediate();

            _lastNotifiedPowerUp = PowerUpType.None;
            _lastNotifiedPowerUpTime = -1f;

            SetState(GameState.Playing);
            _spawner.StartSpawning(0.55f);
            AudioManager.Instance?.PlayGameplayMusic();

            GameEvents.RaiseScoreChanged(0, bestScore);
            GameEvents.RaiseLivesChanged(ModeController.Lives, ModeController.MaxLives);
            GameEvents.RaiseTimerChanged(ModeController.TimeRemaining, ModeController.TotalDuration);
            GameEvents.RaisePowerUpChanged(PowerUpType.None, 0f);
            RaiseChallengeObjectiveIfActive();
        }

        public void RetryCurrentMode()
        {
            StartGame(SelectedMode, SelectedChallengeIndex);
        }

        public int GetCurrentUnlockedChallengeLevel()
        {
            int max = Mathf.Max(1, GameDatabase.Instance.ChallengeLevels.Count);
            int unlocked = SaveManager.Instance != null ? SaveManager.Instance.Data.HighestUnlockedChallenge : 1;
            return Mathf.Clamp(unlocked, 1, max);
        }

        public void StartCurrentChallengeLevel()
        {
            StartGame(GameModeType.Challenge, GetCurrentUnlockedChallengeLevel());
        }

        public void StartNextChallenge()
        {
            int nextIdx = Mathf.Min(GameDatabase.Instance.ChallengeLevels.Count, SelectedChallengeIndex + 1);
            StartGame(GameModeType.Challenge, nextIdx);
        }

        public void PauseGame()
        {
            if (CurrentState != GameState.Playing) return;
            AudioManager.Instance?.PauseMusic(true);
            SetState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused) return;
            AudioManager.Instance?.PauseMusic(false);
            SetState(GameState.Playing);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            AudioManager.Instance?.PauseMusic(false);
            SetState(GameState.MainMenu);
        }

        /// <summary>Ends the current match immediately (used by the automated UI screenshot tour).</summary>
        public void DebugForceEndMatch()
        {
            if (CurrentState != GameState.Playing || _isTransitioningGameOver) return;
            StartCoroutine(EndMatchRoutine());
        }

        /// <summary>Completes the active Challenge level for automated visual QA of the Next Level results flow.</summary>
        public void DebugForceCompleteChallenge()
        {
            if (CurrentState != GameState.Playing || _isTransitioningGameOver || ModeController.ActiveChallenge == null) return;
            var ch = ModeController.ActiveChallenge;
            if (!string.IsNullOrEmpty(ch.RequiredFruitId) && ch.RequiredFruitCount > 0)
            {
                var fruit = GameDatabase.Instance.GetFruitById(ch.RequiredFruitId);
                for (int i = 0; i < ch.RequiredFruitCount && !ModeController.IsSessionOver; i++)
                    ModeController.AddFruitSliceScore(fruit);
            }
            if (!ModeController.IsSessionOver)
                ModeController.AddComboBonus(ch.TargetScore + ch.ThreeStarBonusScore);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && CurrentState == GameState.Playing)
            {
                PauseGame();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && CurrentState == GameState.Playing)
            {
                PauseGame();
            }
        }

        private void Update()
        {
            if (_mainCamera != null && Mathf.Abs(_mainCamera.aspect - _lastCameraAspect) > 0.005f)
            {
                ConfigureCameraProjection();
                FitBackgroundToCamera();
                _spawner?.ConfigurePlayBounds(_mainCamera);
            }

            if (CurrentState != GameState.Playing) return;

            float dt = Time.deltaTime;
            ModeController.Tick(dt);
            _spawner.Tick(dt, ModeController.IsFrozen, ModeController.IsFrenzy);

            if (ModeController.ActiveChallenge != null || (ModeController.ModeConfig != null && ModeController.ModeConfig.UseTimer))
            {
                GameEvents.RaiseTimerChanged(ModeController.TimeRemaining, ModeController.TotalDuration);
            }

            if (ModeController.ActivePowerUp != _lastNotifiedPowerUp ||
                Mathf.Abs(ModeController.PowerUpTimeRemaining - _lastNotifiedPowerUpTime) > 0.12f)
            {
                _lastNotifiedPowerUp = ModeController.ActivePowerUp;
                _lastNotifiedPowerUpTime = ModeController.PowerUpTimeRemaining;
                GameEvents.RaisePowerUpChanged(_lastNotifiedPowerUp, ModeController.PowerUpTimeRemaining);
            }

            if (ComboSystem.Tick(dt, out var combo))
            {
                int bonus = ModeController.AddComboBonus(combo.BonusPoints);
                combo.BonusPoints = bonus;
                AudioManager.Instance?.PlayComboChime(combo.TierIndex);
                _cameraShake.AddShake(0.18f + combo.TierIndex * 0.05f);
                GameEvents.RaiseComboTriggered(combo);
                GameEvents.RaiseScoreChanged(ModeController.Score, Mathf.Max(ModeController.PreviousBestScore, ModeController.Score));
                RaiseChallengeObjectiveIfActive();
            }

            if (ModeController.IsSessionOver && !_isTransitioningGameOver)
            {
                StartCoroutine(EndMatchRoutine());
            }
        }

        private void HandleSwipeSegment(Vector2 segStart, Vector2 segEnd, int strokeId)
        {
            if (CurrentState != GameState.Playing || ModeController.IsSessionOver) return;

            Vector2 sliceDir = (segEnd - segStart).normalized;

            // 1. Check Bombs first
            _collisionDetector.CollectHits(segStart, segEnd, strokeId, _spawner.ActiveBombs, _bombHitBuffer);
            for (int i = 0; i < _bombHitBuffer.Count; i++)
            {
                var bomb = _bombHitBuffer[i];
                if (!bomb.MarkDetonated()) continue;

                Vector2 pos = bomb.WorldPosition;
                _spawner.ReleaseBomb(bomb);
                _vfx.PlayBombExplosionVFX(pos);
                AudioManager.Instance?.PlayBombExplosion();
                AudioManager.Instance?.TriggerHapticLight();
                _cameraShake.AddShake(0.85f);
                ComboSystem.ClearCurrentChainWithoutAward();

                var rule = ModeController.HandleBombHit();
                GameEvents.RaiseBombSliced(pos, rule);
                GameEvents.RaiseScoreChanged(ModeController.Score, Mathf.Max(ModeController.PreviousBestScore, ModeController.Score));
                GameEvents.RaiseLivesChanged(ModeController.Lives, ModeController.MaxLives);

                if (ModeController.IsSessionOver && !_isTransitioningGameOver)
                {
                    StartCoroutine(EndMatchRoutine());
                    return;
                }
            }

            // 2. Check Fruits (supports multi-fruit slicing in a single fast swipe!)
            _collisionDetector.CollectHits(segStart, segEnd, strokeId, _spawner.ActiveFruits, _fruitHitBuffer);
            float bladePitch = _slashEffect.ActiveBlade != null ? _slashEffect.ActiveBlade.SlicePitchOffset : 0f;

            for (int i = 0; i < _fruitHitBuffer.Count; i++)
            {
                var fruit = _fruitHitBuffer[i];
                if (!fruit.MarkSliced()) continue;

                var def = fruit.Definition;
                Vector2 pos = fruit.WorldPosition;

                int awarded = ModeController.AddFruitSliceScore(def);
                ComboSystem.RegisterFruitSlice(pos, awarded);

                _spawner.SpawnSlicedHalves(fruit, sliceDir);
                _vfx.PlayFruitSliceVFX(pos, sliceDir, def.JuiceColor, def.IsBonusFruit || def.PowerUp != PowerUpType.None);
                AudioManager.Instance?.PlayFruitSlice(def, bladePitch);

                if (def.PowerUp != PowerUpType.None && ModeController.ArePowerUpsEnabled())
                {
                    AudioManager.Instance?.PlayPowerUp();
                    _cameraShake.AddShake(0.32f);
                }
                else
                {
                    _cameraShake.AddShake(0.08f);
                }

                GameEvents.RaiseFruitSliced(new FruitSlicedEventArgs
                {
                    FruitId = def.Id,
                    WorldPosition = pos,
                    SliceDirection = sliceDir,
                    PointsAwarded = awarded,
                    JuiceColor = def.JuiceColor,
                    PowerUp = def.PowerUp,
                    IsBonus = def.IsBonusFruit
                });

                GameEvents.RaiseScoreChanged(ModeController.Score, Mathf.Max(ModeController.PreviousBestScore, ModeController.Score));
                RaiseChallengeObjectiveIfActive();
            }
        }

        private void HandleFruitMissed(FruitEntity fruit)
        {
            if (CurrentState != GameState.Playing || ModeController.IsSessionOver) return;

            bool lostLife = ModeController.RegisterMissedFruit();
            if (lostLife)
            {
                AudioManager.Instance?.PlayMiss();
                _cameraShake.AddShake(0.28f);
                GameEvents.RaiseFruitMissed(fruit.Definition != null ? fruit.Definition.Id : "", fruit.WorldPosition);
                GameEvents.RaiseLivesChanged(ModeController.Lives, ModeController.MaxLives);
            }
        }

        private DifficultySnapshot EvaluateCurrentDifficulty()
        {
            return DifficultyDirector.Evaluate(new DifficultyInput
            {
                Score = ModeController.Score,
                TimeSurvivedSeconds = ModeController.TimeSurvived,
                Mode = SelectedMode,
                RecentMisses = ModeController.RecentMissCounter,
                HighestCombo = ComboSystem.HighestCombo,
                AccuracyPercent = MathUtils.ComputeAccuracy(ModeController.FruitsSliced, ModeController.FruitsMissed),
                BombsAllowedByMode = ModeController.AreBombsEnabled(),
                ChallengeDifficultyOffset = ModeController.ActiveChallenge != null ? ModeController.ActiveChallenge.DifficultyScoreOffset : 0
            });
        }

        private void RaiseChallengeObjectiveIfActive()
        {
            var ch = ModeController.ActiveChallenge;
            if (ch == null) return;
            bool met = ModeController.IsChallengeObjectiveMet();
            if (!string.IsNullOrEmpty(ch.RequiredFruitId) && ch.RequiredFruitCount > 0)
            {
                string fruitName = char.ToUpper(ch.RequiredFruitId[0]) + ch.RequiredFruitId.Substring(1);
                GameEvents.RaiseChallengeObjectiveChanged(
                    met ? 1 : 0,
                    1,
                    $"Lv {ch.LevelIndex}  •  {ModeController.Score}/{ch.TargetScore} pts  •  {fruitName}: {ModeController.ChallengeRequiredFruitSliced}/{ch.RequiredFruitCount}");
            }
            else
            {
                GameEvents.RaiseChallengeObjectiveChanged(
                    met ? ch.TargetScore : ModeController.Score,
                    ch.TargetScore,
                    $"Level {ch.LevelIndex} Goal: {ModeController.Score} / {ch.TargetScore} pts");
            }
        }

        private IEnumerator EndMatchRoutine()
        {
            _isTransitioningGameOver = true;
            _spawner.StopSpawning();
            _swipeInput.SetInputEnabled(false);

            // Flush any pending combo before building final score
            if (ComboSystem.Flush(out var finalCombo))
            {
                ModeController.AddComboBonus(finalCombo.BonusPoints);
                GameEvents.RaiseScoreChanged(ModeController.Score, Mathf.Max(ModeController.PreviousBestScore, ModeController.Score));
            }

            LastMatchResult = ModeController.BuildResult(ComboSystem.HighestCombo);
            SaveManager.Instance.RecordMatchResult(LastMatchResult);

            SetState(GameState.GameOverBanner);

            if (LastMatchResult.ChallengeCompleted)
                AudioManager.Instance?.PlayLevelComplete();
            else if (LastMatchResult.IsNewRecord)
                AudioManager.Instance?.PlayHighScore();
            else
                AudioManager.Instance?.PlayGameOver();

            yield return new WaitForSecondsRealtime(1.35f);

            _spawner.ClearAllEntities();
            _vfx.ClearAll();
            SetState(GameState.Results);
            GameEvents.RaiseMatchEnded(LastMatchResult);
        }

        private void HandleBladeChanged(string bladeId)
        {
            var blade = GameDatabase.Instance.GetBladeById(bladeId);
            if (_slashEffect != null && blade != null)
            {
                _slashEffect.ApplyBlade(blade);
            }
        }

        private void HandleBackgroundChanged(string bgId)
        {
            var theme = GameDatabase.Instance.GetBackgroundById(bgId);
            if (theme == null) return;

            if (_mainCamera != null)
            {
                _mainCamera.backgroundColor = theme.AccentSecondary;
            }

            if (_backgroundRenderer != null)
            {
                _backgroundRenderer.sprite = theme.GetSprite();
                FitBackgroundToCamera();
            }

            if (_vfx != null)
            {
                _vfx.SetAmbientThemeColor(theme.AmbientParticleColor);
            }
        }

        private void ConfigureCameraProjection()
        {
            if (_mainCamera == null) return;
            float aspect = Mathf.Max(0.35f, _mainCamera.aspect);
            // Guarantee >= 6.7 world units width on tall 20:9 / 19.5:9 Android phones so fruits
            // never appear oversized or cramped, while keeping 5.0 orthoSize on wide/tablet displays.
            _mainCamera.orthographicSize = Mathf.Max(BaseOrthoSize, MinPortraitHalfWidth / aspect);
        }

        private void FitBackgroundToCamera()
        {
            if (_backgroundRenderer == null || _backgroundRenderer.sprite == null || _mainCamera == null) return;
            _lastCameraAspect = _mainCamera.aspect;
            float worldH = _mainCamera.orthographicSize * 2f;
            float worldW = worldH * _lastCameraAspect;
            Vector2 size = _backgroundRenderer.sprite.bounds.size;
            // Cover exact viewport bounds (+8% overscan for camera shake) so the entire smooth
            // top-to-bottom gradient stays visible in both portrait mobile and wide desktop views.
            float sx = (worldW / Mathf.Max(0.01f, size.x)) * 1.08f;
            float sy = (worldH / Mathf.Max(0.01f, size.y)) * 1.08f;
            _backgroundRenderer.transform.localScale = new Vector3(sx, sy, 1f);
        }

        private void ApplyRuntimeSettings()
        {
            var settings = SaveManager.Instance.Data.Settings;
            var q = (GraphicsQualityLevel)settings.GraphicsQuality;
            double hz = Screen.currentResolution.refreshRateRatio.value;
            Application.targetFrameRate = hz > 65.0 ? Mathf.Clamp(Mathf.RoundToInt((float)hz), 60, 120) : 60;
            QualitySettings.vSyncCount = 0;
            if (q == GraphicsQualityLevel.Low) QualitySettings.antiAliasing = 0;
            else if (q == GraphicsQualityLevel.Medium) QualitySettings.antiAliasing = 2;
            else QualitySettings.antiAliasing = 4;

            _vfx?.ApplyReducedMotion(settings.ReducedMotion);
        }
    }
}
