# FRUIT SLASH — UI & UX Architecture Documentation

This document describes the complete UI/UX design system, screen architecture, animation specifications, responsive layout pipeline, and script references implemented for **FRUIT SLASH** (Unity 6 | Portrait Android Arcade).

---

## 1. Visual Identity — Juicy Neon Arcade

All color tokens and typography rules are centralized in [UITheme.cs](file:///d:/Games/fruit/Assets/Scripts/UI/UITheme.cs) and applied via reusable builders in [UIStyleHelper.cs](file:///d:/Games/fruit/Assets/Scripts/UI/UIStyleHelper.cs).

### Color Palette

| Token | Hex | RGB (0–1) | Usage |
| :--- | :---: | :--- | :--- |
| `DeepNavy` | `#0B1026` | `(0.043, 0.063, 0.149)` | Primary background, dark button text on bright neon fills, label outlines |
| `Charcoal` | `#141A2E` | `(0.078, 0.102, 0.180)` | Secondary containers, locked cards, inactive toggle states |
| `CardSurface` | `#1A2342` | `(0.102, 0.137, 0.259)` | Modal cards, mode cards, HUD pills (94% alpha) |
| `CardSurfaceLight` | `#253158` | `(0.145, 0.192, 0.345)` | Active/equipped shop cards, secondary glossy buttons |
| `OverlayScrim` | `#060917` | `(0.025, 0.035, 0.090)` | Pause, Settings, and Game Over modal backdrop (80% alpha) |
| `WatermelonRed` | `#FF2E5B` | `(1.000, 0.180, 0.357)` | Classic mode, lives hearts, danger/bomb alerts, Game Over banner |
| `JuicyOrange` | `#FF8C1A` | `(1.000, 0.549, 0.102)` | Arcade mode, Restart CTA, Rewards button, Amazing combo tier |
| `ElectricYellow` | `#FFE600` | `(1.000, 0.902, 0.000)` | Hero titles, active score, coins, stars, New Record badge, Extreme Survival |
| `FreshLime` | `#5CE62E` | `(0.361, 0.902, 0.180)` | Primary Play / Resume / Retry / Claim CTAs, Zen mode, Equipped badges |
| `CyberCyan` | `#38D8FF` | `(0.220, 0.847, 1.000)` | Challenge mode, Freeze power-up, Best Score label, sliders |
| `NeonViolet` | `#A844FF` | `(0.659, 0.267, 1.000)` | Blade Collection button, Frenzy power-up, Insane Combo tier |
| `TextPrimary` | `#FAFCFF` | `(0.980, 0.990, 1.000)` | Primary headings and values |
| `TextSecondary` | `#BACCE0` | `(0.730, 0.800, 0.940)` | Subtitles, descriptions, metadata |

### Typography & Elevation
- **Font:** `UITheme.ArcadeFont` (`LegacyRuntime.ttf` with OS rounded-bold fallback), styled bold with consistent uGUI `Outline` (`DeepNavy`, `±3px`) for hero numbers/titles and `Shadow` (`ShadowDark`, `0, -4px`) for readability against bright fruit splatters.
- **9-Slice UI Sprites** (`Assets/Resources/FruitSlash/Art/UI/`):
  - `ui_panel_rounded.png` — 56px 9-slice border for cards & modals.
  - `ui_button_glossy.png` — 64px 9-slice border with top specular sheen & bottom bevel depth.
  - `ui_pill.png` — 48×32px 9-slice border for HUD timers, coin counters, and power-up banners.
  - `ui_circle_btn.png` — glossy circular icon buttons (Pause, Settings).
  - `ui_logo_badge.png` — custom neon emblem with diagonal cyan/white energy slash.
  - **Icons (128×128):** `heart`, `heart_empty`, `coin`, `pause`, `play`, `settings`, `blade`, `trophy`, `star`, `star_empty`, `lock`, `gift`, `home`, `retry`, `palette`.

---

## 2. Canvas, Safe Area & Input Architecture

Managed by [UIManager.cs](file:///d:/Games/fruit/Assets/Scripts/UI/UIManager.cs):

- **Canvas:** `ScreenSpaceOverlay`, `sortingOrder = 100`.
- **CanvasScaler:** `ScaleWithScreenSize`, reference resolution **`1080 × 1920`** (portrait), `MatchWidthOrHeight = 0.5`.
- **Notch & Aspect Ratio Adaptation:** [SafeAreaFitter.cs](file:///d:/Games/fruit/Assets/Scripts/UI/SafeAreaFitter.cs) wraps all interactive screens inside `SafeAreaRoot`, dynamically syncing `anchorMin`/`anchorMax` to `Screen.safeArea` across 16:9, 18:9, 19.5:9, 20:9, and tablet screens.
- **Input System Compatibility:** Automatically creates an `EventSystem` with `InputSystemUIInputModule` when `ENABLE_INPUT_SYSTEM` is active (Unity 6 default), or `StandaloneInputModule` for legacy input.
- **Touch Exclusion:** [SwipeInputHandler.cs](file:///d:/Games/fruit/Assets/Scripts/Input/SwipeInputHandler.cs) raycasts against `EventSystem.current` on pointer down so tapping Pause or HUD elements never triggers an accidental slice.

---

## 3. Screen Navigation State Machine

Every screen transition is driven strictly through `GameManager.Instance.SetState(GameState)` and broadcast via `GameEvents.OnStateChanged`.

```mermaid
flowchart TD
    Splash["1. Splash Screen"] --> Loading["2. Loading Screen"]
    Loading --> MainMenu["3. Main Menu"]

    MainMenu --> ModeSelect["4. Mode Selection"]
    MainMenu --> ChallengeSelect["12. Challenge Levels"]
    MainMenu --> BladeShop["9. Blade Collection"]
    MainMenu --> BgShop["10. Arena Themes"]
    MainMenu --> Rewards["13. Rewards"]
    MainMenu --> Settings["11. Settings"]

    MainMenu --> Playing["5. Gameplay HUD"]
    ModeSelect --> Playing
    ModeSelect --> ChallengeSelect
    ChallengeSelect --> Playing

    Playing --> Paused["6. Pause Menu"]
    Paused --> Playing
    Paused --> Settings
    Settings --> Paused
    Settings --> MainMenu
    Paused --> MainMenu

    Playing --> GameOver["7. Game Over Banner"]
    GameOver --> Results["8. Results Screen"]
    Results --> Playing
    Results --> MainMenu
```

---

## 4. Screen-by-Screen Specification (All 13 Screens)

### 1. Splash Screen & 2. Loading Screen
- **Script:** [SplashAndLoadingView.cs](file:///d:/Games/fruit/Assets/Scripts/UI/SplashAndLoadingView.cs)
- **Splash:** Animated neon logo badge with elastic pop-in scale (`0.35 → 1.10 → 1.0`) and `JUICY NEON ARCADE` subtitle (~1.15s).
- **Loading:** Smooth neon lime progress bar (`SmoothStep`) with randomized gameplay tips before transitioning into `MainMenu`.

### 3. Main Menu
- **Script:** [MainMenuView.cs](file:///d:/Games/fruit/Assets/Scripts/UI/MainMenuView.cs)
- **Top Bar:** Player profile & XP level pill (`LVL X • NEON BLADE`), Coin balance pill with periodic coin-icon shine pulse, circular Settings button.
- **Hero Section:** Animated `FRUIT SLASH` logo (gentle scale bounce & ±2° tilt) + large breathing **`PLAY NOW`** CTA button (`ButtonJuiceAnimator.EnableBreathing = true`).
- **Mode Quick-Launch Grid:** Glossy buttons for **Classic**, **Arcade**, **Zen**, **Challenge**, and full-width **Extreme Survival • 2X Coins**.
- **Bottom Navigation Bar:** **Blades** (Violet), **Themes** (Slate), **Rewards** (Orange, with an electric-yellow notification dot whenever any milestone reward is ready to claim).
- **Ambient Motion:** 6 floating & gently rotating decorative fruits (`watermelon`, `orange`, `kiwi`, `strawberry`, `pineapple`, `dragonfruit`) framed near the edges (automatically paused when `Reduced Motion` is enabled).

### 4. Mode Selection
- **Script:** [ModeSelectView.cs](file:///d:/Games/fruit/Assets/Scripts/UI/ModeSelectView.cs)
- Full-width glossy cards for all 5 modes (`Classic`, `Arcade`, `Zen`, `Challenge`, `Extreme Survival`) displaying mode accent stripe, rule summary, live per-mode best record (or Challenges completed count), and Play/Levels button.

### 5. Minimal Gameplay HUD
- **Script:** [GameplayHUDView.cs](file:///d:/Games/fruit/Assets/Scripts/UI/GameplayHUDView.cs)
- Designed to keep the central ~78% of the screen completely unobstructed for slicing:
  - **Top-Left:** Large electric-yellow Score (with scale-pop animation on every point gain) + cyan `BEST` readout.
  - **Top-Center:** Mode tag + mode-specific Lives hearts (`Classic`, `Extreme Survival`, `Challenge`) and/or Countdown timer (`Arcade`, `Zen`, `Challenge` — turns watermelon-red at ≤10s).
  - **Top-Right:** Glossy circular Pause button.
  - **Conditional Compact Strip:** Active Arcade Power-Up pill (`FREEZE TIME!`, `FRUIT FRENZY!`, `2X DOUBLE SCORE!`) or Challenge Objective progress strip (turns fresh-lime when met).
  - **Full-Screen Non-Blocking Feedback:** Brief red vignette pulse on missed fruit; bright white/red flash on bomb detonation.

### 6. Pause Menu
- **Script:** [PauseAndSettingsViews.cs](file:///d:/Games/fruit/Assets/Scripts/UI/PauseAndSettingsViews.cs)
- Freezes simulation (`Time.timeScale = 0`), pauses gameplay BGM, and cleanly cancels any in-flight swipe trail.
- Actions: **Resume**, **Restart**, **Settings** (returns back to Pause when closed), **Main Menu**.
- Automatically triggered on Android `OnApplicationPause(true)` and `OnApplicationFocus(false)`.

### 7. Game Over / Level Complete Banner
- **Script:** [GameOverAndResultsViews.cs](file:///d:/Games/fruit/Assets/Scripts/UI/GameOverAndResultsViews.cs)
- Elastic-pop transition banner displaying mode-contextual outcome (`LEVEL COMPLETE!`, `BOOM!`, `TIME'S UP!`, or `GAME OVER`) for 1.35s before opening Results.

### 8. Animated Results Screen
- **Script:** [GameOverAndResultsViews.cs](file:///d:/Games/fruit/Assets/Scripts/UI/GameOverAndResultsViews.cs)
- Smooth cubic-eased score count-up and coin counter animation.
- **Special Celebrations:** Pulsing `★ NEW HIGH SCORE! ★` golden pill on personal records; 3-star rating row on Challenge runs.
- **2×2 Stats Grid:** Fruits Sliced, Highest Combo, Accuracy %, Time Survived.
- **Actions:** **Next Challenge** (shown automatically when a Challenge level is cleared), breathing **Retry**, and **Home**.

### 9. Blade Collection Shop
- **Script:** [ShopsAndChallengeViews.cs](file:///d:/Games/fruit/Assets/Scripts/UI/ShopsAndChallengeViews.cs)
- Scrollable list of all 5 data-driven `BladeDefinitionSO` styles with diagonal dual-layer color swatch previews (`MidColor` + `HeadColor`), descriptions, coin cost, offline purchase & instant equip (`GameEvents.OnBladeChanged` updates `SlashEffectController` live).

### 10. Arena Background Themes
- **Script:** [ShopsAndChallengeViews.cs](file:///d:/Games/fruit/Assets/Scripts/UI/ShopsAndChallengeViews.cs)
- Scrollable selector for all 5 `BackgroundThemeSO` themes with live portrait artwork thumbnails, offline coin unlocking, and instant backdrop + ambient particle color switching.

### 11. Settings Menu
- **Script:** [PauseAndSettingsViews.cs](file:///d:/Games/fruit/Assets/Scripts/UI/PauseAndSettingsViews.cs)
- Real-time persisted controls (saved immediately to `SaveManager`):
  - **Music Volume** slider (`0–100%`)
  - **SFX Volume** slider (`0–100%`)
  - **Haptic Feedback** toggle (`ON / OFF`)
  - **Reduced Motion** toggle (`ON / OFF`) — tones down camera shake, stops decorative menu fruit motion, disables button breathing
  - **Graphics Quality** selector (`LOW / MEDIUM / HIGH`) — scales particle burst density, splash decal cap, trail sample budget, and MSAA

### 12. Challenge Level Selection
- **Script:** [ShopsAndChallengeViews.cs](file:///d:/Games/fruit/Assets/Scripts/UI/ShopsAndChallengeViews.cs)
- Scrollable list of all 10 `ChallengeLevelSO` missions displaying level number badge, title, target score & fruit objective, coin reward, 3-star progress, and lock/unlock state.

### 13. Offline Milestone Rewards
- **Script:** [ShopsAndChallengeViews.cs](file:///d:/Games/fruit/Assets/Scripts/UI/ShopsAndChallengeViews.cs)
- Scrollable list of all 8 `RewardDefinitionSO` achievements showing live progress (`current / target`) and one-tap **CLAIM +COINS** buttons with celebratory chime and persistent claimed state.

---

## 5. Floating Score & Combo Popup System

Managed by [FloatingTextManager.cs](file:///d:/Games/fruit/Assets/Scripts/UI/FloatingTextManager.cs):

- **Zero-GC Pooling:** Pre-warms 16 reusable popup objects via `ObjectPool<PopupItem>` inside `FloatingPopupsLayer` (non-blocking `CanvasGroup`).
- **Smart Obstruction Avoidance:** Converts world slice/combo coordinates to canvas space, offsets combos slightly upward (`+0.85` world units), and clamps anchored positions away from screen margins (`±210px X`, `+180/-240px Y`) so popups stay legible without hiding newly launched fruits.
- **Pop & Fade Curve:** Fast elastic overshoot (`0.35 → 1.22 → 1.0`), smooth upward drift, and clean alpha fade over the final 35% of lifetime.
- **Combo Callout Tiers** (configured in [ComboConfigSO.cs](file:///d:/Games/fruit/Assets/Scripts/Data/ComboConfigSO.cs)):
  - **3 Fruits:** `NICE!` (`1.5×`, Fresh Lime)
  - **4 Fruits:** `GREAT!` (`2.0×`, Cyber Cyan)
  - **5 Fruits:** `AMAZING!` (`2.5×`, Juicy Orange)
  - **6 Fruits:** `FRUIT MASTER!` (`3.0×`, Watermelon Red)
  - **7 Fruits:** `INSANE COMBO!` (`4.0×`, Neon Violet)
  - **8+ Fruits:** `LEGENDARY!` (`5.0×`, Electric Yellow)

---

## 6. Interactive Micro-Animations (`ButtonJuiceAnimator`)

Attached automatically to every glossy and circular button by [UIStyleHelper.cs](file:///d:/Games/fruit/Assets/Scripts/UI/UIStyleHelper.cs):
- **Press Compression (`OnPointerDown`):** Scales smoothly down to `0.91×` and plays `AudioManager.PlayButtonClick()` (or `PlayButtonBack()` for back/home actions).
- **Release Elastic Bounce (`OnPointerUp`):** Springs slightly past rest scale (`1.08× → 1.00×`) using `Time.unscaledDeltaTime` so buttons remain snappy even while the game is paused (`Time.timeScale == 0`).
- **Hero Breathing:** Enabled on primary CTAs (`PLAY NOW`, `RETRY`) with a subtle `±4.5%` sinusoidal pulse (automatically disabled when `Reduced Motion` is on).

---

## 7. Extending or Customizing the UI

- **Change Color Palette or Font:** Edit static fields in [UITheme.cs](file:///d:/Games/fruit/Assets/Scripts/UI/UITheme.cs).
- **Add New Blades, Themes, Challenges, or Rewards:** Add entries via `Fruit Slash > 1. Bake All ScriptableObjects & Prefabs` or extend [GameDatabase.cs](file:///d:/Games/fruit/Assets/Scripts/Data/GameDatabase.cs) — all shop and list screens dynamically populate directly from `GameDatabase`.
- **Add a New Screen:** Add a new value to `GameState` in [GameEnums.cs](file:///d:/Games/fruit/Assets/Scripts/Core/GameEnums.cs), build its view under `Assets/Scripts/UI/`, and register its show/hide branch in `UIManager.HandleStateChanged()`.
