using System;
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
    /// Builds the portrait canvas and all layers, then drives every screen from GameState:
    /// fruit-slice wipes between full screens, blurred overlays for Pause/Settings, hub
    /// background palettes and the persistent bottom navigation.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        private CanvasScaler _scaler;
        private UIRoots _roots;
        private ScreenTransitionController _transition;
        private FloatingTextManager _floating;

        private SplashAndLoadingView _splash;
        private MainMenuView _mainMenu;
        private ModeSelectView _modeSelect;
        private GameplayHUDView _hud;
        private PauseAndSettingsViews _pauseSettings;
        private GameOverAndResultsViews _results;
        private ShopGridView _blades;
        private ShopGridView _themes;
        private ChallengeMapView _map;
        private RewardsView _rewards;
        private BottomNavView _nav;

        private GameState _screenState = GameState.Splash;
        private bool _matchStarting;
        private Vector2Int _lastScreen;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureEventSystem();
            Build();

            GameEvents.OnStateChanged += HandleStateChanged;
            GameEvents.OnCoinsChanged += HandleCoinsChanged;
            GameEvents.OnMatchStarting += HandleMatchStarting;

            if (HasArg("-fruitslashTour")) gameObject.AddComponent<UIScreenshotTour>();
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            GameEvents.OnStateChanged -= HandleStateChanged;
            GameEvents.OnCoinsChanged -= HandleCoinsChanged;
            GameEvents.OnMatchStarting -= HandleMatchStarting;
            Instance = null;
        }

        private static bool HasArg(string arg)
        {
            foreach (var a in Environment.GetCommandLineArgs())
                if (a == arg) return true;
            return false;
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
#if ENABLE_INPUT_SYSTEM
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
#else
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
            es.transform.SetParent(transform.parent, false);
        }

        private void Build()
        {
            var canvasGo = new GameObject("FruitSlashCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            _scaler = canvasGo.GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1080f, 1920f);
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            UpdateScalerMatch();

            var ct = (RectTransform)canvasGo.transform;
            _roots = new UIRoots
            {
                Background = UIStyleHelper.Stretch(ct, "L0_Background"),
                Safe = SafeLayer(ct, "L1_Safe"),
                Popups = UIStyleHelper.Stretch(ct, "L2_Popups"),
                Overlay = UIStyleHelper.Stretch(ct, "L3_Overlay")
            };
            _roots.OverlaySafe = SafeLayer(ct, "L4_OverlaySafe");
            _roots.FX = UIStyleHelper.Stretch(ct, "L5_FX");
            var splashLayer = UIStyleHelper.Stretch(ct, "L6_Splash");
            var transitionLayer = UIStyleHelper.Stretch(ct, "L7_Transition");

            _roots.Hub = _roots.Background.gameObject.AddComponent<HubBackground>();
            _roots.Hub.Build(_roots.Background);
            _roots.Blur = _roots.Overlay.gameObject.AddComponent<BlurBackdrop>();
            _roots.Blur.Build(_roots.Overlay);

            var fx = _roots.FX.gameObject.AddComponent<UIJuiceFX>();
            fx.Initialize(_roots.FX);

            _hud = gameObject.AddComponent<GameplayHUDView>();
            _hud.Build(_roots);
            _floating = _roots.Popups.gameObject.AddComponent<FloatingTextManager>();
            _floating.Initialize(_roots.Popups, Camera.main);

            _mainMenu = gameObject.AddComponent<MainMenuView>();
            _mainMenu.Build(_roots);
            _modeSelect = gameObject.AddComponent<ModeSelectView>();
            _modeSelect.Build(_roots);
            _blades = gameObject.AddComponent<ShopGridView>();
            _blades.Build(_roots, ShopGridView.Kind.Blades);
            _themes = gameObject.AddComponent<ShopGridView>();
            _themes.Build(_roots, ShopGridView.Kind.Themes);
            _map = gameObject.AddComponent<ChallengeMapView>();
            _map.Build(_roots);
            _rewards = gameObject.AddComponent<RewardsView>();
            _rewards.Build(_roots);
            _nav = gameObject.AddComponent<BottomNavView>();
            _nav.Build(_roots.Safe);

            _results = gameObject.AddComponent<GameOverAndResultsViews>();
            _results.Build(_roots);
            _pauseSettings = gameObject.AddComponent<PauseAndSettingsViews>();
            _pauseSettings.Build(_roots);

            _splash = gameObject.AddComponent<SplashAndLoadingView>();
            _splash.Build(splashLayer);

            _transition = transitionLayer.gameObject.AddComponent<ScreenTransitionController>();
            _transition.Build(transitionLayer);
        }

        private static RectTransform SafeLayer(RectTransform parent, string name)
        {
            var rt = UIStyleHelper.Stretch(parent, name);
            rt.gameObject.AddComponent<SafeAreaFitter>();
            return rt;
        }

        private void UpdateScalerMatch()
        {
            if (Screen.width <= 0) return;
            float aspect = Screen.height / (float)Screen.width;
            // Tall phones keep the full 1080 design width; wide screens keep the full 1920 height.
            _scaler.matchWidthOrHeight = aspect >= 1920f / 1080f ? 0f : 1f;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);
        }

        private void Update()
        {
            if (_lastScreen.x != Screen.width || _lastScreen.y != Screen.height) UpdateScalerMatch();
        }

        public void ShowInitialSplash()
        {
            Apply(GameState.Splash, GameState.Splash, false);
        }

        public void RefreshNavBadges() => _nav?.RefreshBadge();

        // ---------------------------------------------------------------- state handling
        private void HandleMatchStarting()
        {
            _matchStarting = true;
            // Starting a new match while already playing raises no state change: rebuild the HUD for the new mode.
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                _hud.Hide();
                _hud.Show();
                _floating.ClearAll();
                _matchStarting = false;
            }
        }

        private void HandleCoinsChanged(int coins)
        {
            if (_screenState == GameState.MainMenu) _mainMenu.RefreshData();
            _nav.RefreshBadge();
        }

        private void HandleStateChanged(GameState from, GameState to)
        {
            bool restart = _matchStarting;
            _matchStarting = false;

            if (UseWipe(from, to, restart))
            {
                _transition.Play(() => Apply(GameManager.Instance.CurrentState, from, restart));
            }
            else
            {
                Apply(to, from, restart);
            }
        }

        private static bool IsScreen(GameState s)
        {
            switch (s)
            {
                case GameState.MainMenu:
                case GameState.ModeSelect:
                case GameState.ChallengeSelect:
                case GameState.BladeShop:
                case GameState.BackgroundShop:
                case GameState.Rewards:
                case GameState.Playing:
                case GameState.Results:
                    return true;
                default:
                    return false;
            }
        }

        private static bool UseWipe(GameState from, GameState to, bool restart)
        {
            if (from == GameState.Settings || to == GameState.Settings) return false;
            if (from == GameState.Loading && to == GameState.MainMenu) return true;
            if (from == GameState.Paused) return to == GameState.MainMenu || (to == GameState.Playing && restart);
            if (to == GameState.Paused || to == GameState.GameOverBanner) return false;
            return IsScreen(from) && IsScreen(to);
        }

        private void Apply(GameState state, GameState from, bool restart)
        {
            // Overlays keep the screen underneath visible (and blurred).
            if (state == GameState.Settings)
            {
                _pauseSettings.ShowSettings(from == GameState.Paused ? GameState.Paused : _screenState);
                return;
            }
            if (state == GameState.Paused)
            {
                _pauseSettings.ShowPause();
                return;
            }

            _pauseSettings.HideAll();
            _roots.Blur.Hide();

            if (state == GameState.Playing && from == GameState.Paused && !restart)
            {
                return; // plain resume
            }

            if (state == GameState.GameOverBanner)
            {
                _results.ShowBanner(GameManager.Instance.LastMatchResult);
                return;
            }

            if (from == GameState.Settings && state == _screenState)
            {
                return; // settings closed, underlying screen already showing
            }

            HideScreens();
            _screenState = state;

            switch (state)
            {
                case GameState.Splash:
                    _splash.ShowSplash();
                    break;
                case GameState.Loading:
                    _splash.ShowLoading();
                    break;
                case GameState.MainMenu:
                    Hub(UITheme.SunsetTop, UITheme.SunsetMid, UITheme.SunsetBottom);
                    _mainMenu.Show();
                    _nav.Show(state);
                    break;
                case GameState.ModeSelect:
                    Hub(UITheme.JungleTop, Color.Lerp(UITheme.JungleTop, UITheme.JungleBottom, 0.5f), UITheme.JungleBottom);
                    _modeSelect.Show();
                    break;
                case GameState.BladeShop:
                    Hub(UITheme.GrapeTop, Color.Lerp(UITheme.GrapeTop, UITheme.GrapeBottom, 0.5f), UITheme.GrapeBottom);
                    _blades.Show();
                    _nav.Show(state);
                    break;
                case GameState.BackgroundShop:
                    Hub(UITheme.SeaTop, Color.Lerp(UITheme.SeaTop, UITheme.SeaBottom, 0.5f), UITheme.SeaBottom);
                    _themes.Show();
                    _nav.Show(state);
                    break;
                case GameState.Rewards:
                    Hub(UITheme.LemonTop, Color.Lerp(UITheme.LemonTop, UITheme.LemonBottom, 0.5f), UITheme.LemonBottom);
                    _rewards.Show();
                    _nav.Show(state);
                    break;
                case GameState.ChallengeSelect:
                    Hub(UITheme.SeaTop, Color.Lerp(UITheme.SeaTop, UITheme.SeaBottom, 0.55f), UITheme.SeaBottom,
                        UIStyleHelper.Res("FruitSlash/Art/Backgrounds/bg_mint_lagoon"));
                    _map.Show();
                    break;
                case GameState.Playing:
                    _roots.Hub.SetVisible(false);
                    if (restart) _hud.Hide();
                    _hud.Show();
                    break;
                case GameState.Results:
                    _results.ShowResults(GameManager.Instance.LastMatchResult);
                    break;
            }
        }

        private void Hub(Color top, Color mid, Color bottom, Sprite sprite = null)
        {
            _roots.Hub.SetVisible(true);
            _roots.Hub.SetPalette(top, mid, bottom, false, sprite);
        }

        private void HideScreens()
        {
            _splash.HideAll();
            _mainMenu.Hide();
            _modeSelect.Hide();
            _blades.Hide();
            _themes.Hide();
            _map.Hide();
            _rewards.Hide();
            _nav.Hide();
            _results.HideAll();
            _hud.Hide();
            _floating.ClearAll();
            UIJuiceFX.Instance?.ClearAll();
        }
    }
}
