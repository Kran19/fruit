using FruitSlash.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace FruitSlash.UI
{
    /// <summary>
    /// Root UI Coordinator managing Canvas scaling (1080x1920 portrait), Safe Area adaptation,
    /// EventSystem creation, FloatingTextManager, and all 13 interactive screens.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        private Canvas _canvas;
        private RectTransform _safeRoot;
        private FloatingTextManager _floatingText;

        private SplashAndLoadingView _splashAndLoading;
        private MainMenuView _mainMenu;
        private ModeSelectView _modeSelect;
        private GameplayHUDView _hud;
        private PauseAndSettingsViews _pauseAndSettings;
        private GameOverAndResultsViews _gameOverAndResults;
        private ShopsAndChallengeViews _shopsAndChallenges;

        private GameState _lastNonSettingsState = GameState.MainMenu;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureEventSystem();
            BuildCanvasAndViews();

            GameEvents.OnStateChanged += HandleStateChanged;
            GameEvents.OnCoinsChanged += _ => _mainMenu?.RefreshData();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                GameEvents.OnStateChanged -= HandleStateChanged;
                Instance = null;
            }
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
#if ENABLE_INPUT_SYSTEM
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
#else
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
            esGo.transform.SetParent(transform.parent, false);
        }

        private void BuildCanvasAndViews()
        {
            var canvasGo = new GameObject("FruitSlashCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Safe-area inner container
            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter));
            safeGo.transform.SetParent(canvasGo.transform, false);
            _safeRoot = safeGo.GetComponent<RectTransform>();
            _safeRoot.anchorMin = Vector2.zero;
            _safeRoot.anchorMax = Vector2.one;
            _safeRoot.offsetMin = Vector2.zero;
            _safeRoot.offsetMax = Vector2.zero;

            // Floating Score & Combo Popup layer (under HUD overlays)
            var floatLayer = UIStyleHelper.CreateFullStretch(_safeRoot, "FloatingPopupsLayer");
            _floatingText = floatLayer.gameObject.AddComponent<FloatingTextManager>();
            _floatingText.Initialize(floatLayer, Camera.main);

            // Build all 13 UI Screens
            _hud = gameObject.AddComponent<GameplayHUDView>();
            _hud.Build(_safeRoot);

            _mainMenu = gameObject.AddComponent<MainMenuView>();
            _mainMenu.Build(_safeRoot);

            _modeSelect = gameObject.AddComponent<ModeSelectView>();
            _modeSelect.Build(_safeRoot);

            _shopsAndChallenges = gameObject.AddComponent<ShopsAndChallengeViews>();
            _shopsAndChallenges.Build(_safeRoot);

            _pauseAndSettings = gameObject.AddComponent<PauseAndSettingsViews>();
            _pauseAndSettings.Build(_safeRoot);

            _gameOverAndResults = gameObject.AddComponent<GameOverAndResultsViews>();
            _gameOverAndResults.Build(_safeRoot);

            _splashAndLoading = gameObject.AddComponent<SplashAndLoadingView>();
            _splashAndLoading.Build(canvasGo.transform);
        }

        public void ShowInitialSplash()
        {
            HandleStateChanged(GameState.Splash, GameState.Splash);
        }

        private void HandleStateChanged(GameState from, GameState to)
        {
            if (to != GameState.Settings)
            {
                _lastNonSettingsState = to;
            }

            // Hide everything cleanly first
            _splashAndLoading.HideAll();
            _mainMenu.Hide();
            _modeSelect.Hide();
            _shopsAndChallenges.HideAll();
            _pauseAndSettings.HideAll();
            _gameOverAndResults.HideAll();

            bool showHud = to == GameState.Playing || to == GameState.Paused || to == GameState.GameOverBanner;
            if (showHud) _hud.Show();
            else
            {
                _hud.Hide();
                _floatingText.ClearAll();
            }

            switch (to)
            {
                case GameState.Splash:
                    _splashAndLoading.ShowSplash();
                    break;
                case GameState.Loading:
                    _splashAndLoading.ShowLoading();
                    break;
                case GameState.MainMenu:
                    _mainMenu.Show();
                    break;
                case GameState.ModeSelect:
                    _modeSelect.Show();
                    break;
                case GameState.ChallengeSelect:
                    _shopsAndChallenges.ShowChallengeSelect();
                    break;
                case GameState.BladeShop:
                    _shopsAndChallenges.ShowBladeShop();
                    break;
                case GameState.BackgroundShop:
                    _shopsAndChallenges.ShowBackgroundShop();
                    break;
                case GameState.Rewards:
                    _shopsAndChallenges.ShowRewards();
                    break;
                case GameState.Settings:
                    if (from == GameState.Paused) _hud.Show();
                    _pauseAndSettings.ShowSettings(from == GameState.Paused ? GameState.Paused : _lastNonSettingsState);
                    break;
                case GameState.Paused:
                    _pauseAndSettings.ShowPause();
                    break;
                case GameState.GameOverBanner:
                    _gameOverAndResults.ShowBanner(GameManager.Instance.LastMatchResult);
                    break;
                case GameState.Results:
                    _gameOverAndResults.ShowResults(GameManager.Instance.LastMatchResult);
                    break;
            }
        }
    }
}
