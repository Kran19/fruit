# FRUIT SLASH — UI & UX Documentation ("Tropical Juice Bar")

This describes the current UI identity, design tokens, components, every screen, the motion layer, and how to extend it. All UI is built in code at runtime (no prefabs needed) under `Assets/Scripts/UI/`.

---

## 1. Identity

Bright, warm and candy-saturated, with chunky cartoon-outlined UI, similar in spirit to casual hits like Fruit Ninja, Candy Crush and Subway Surfers. Warm gradients make fruit colours pop; cream "juice-stand sign" cards keep text readable; violet is reserved for blades and premium items.

### Colour tokens ([UITheme.cs](Assets/Scripts/UI/UITheme.cs))

| Token | Value | Use |
| :--- | :--- | :--- |
| Sunset gradient | `#FF7A3D → #FF3D81 → #7A2BFF` | Main menu, splash, screen wipe |
| Jungle Teal | `#0E7C86 → #0A3D62` | All Modes screen, Jungle theme |
| Sea | `#6CF2C8 → #1C6DD0` | Island map, Themes shop |
| Lemon | `#FFE36E → #FF7B54` | Rewards |
| Grape | `#FF6FB5 → #5B2BD9` | Blades shop, blade previews |
| Cream card | `#FFFDF7` ivory with 7px Espresso `#2E1308` outline | Every card and modal |
| Ink Brown | `#1C0B04` (`#542E1B` muted chestnut) | High-contrast text on cards, outlines, sticker strokes |
| Hero text | `#FFE84D → #FF7700` + crisp hard outline + drop shadow | Logo-style titles and big numbers |
| Neon Violet | `#9C36FF` | Blades and premium only |

- **Gameplay arena themes (`GameDatabase`):** five 1024×1024 lossless Truecolor smooth gradients (`textureCompression: 0`, float64-rendered with triangular micro-dithering) that adapt cleanly to both portrait mobile and wide desktop viewports:
  - **Tropical Breeze** (default, free) — silky Caribbean turquoise to deep ocean sapphire (`#24BCC7 → #07284B`), chosen so red, orange, yellow, lime, and pink fruits and juice splashes pop cleanly.
  - **Emerald Canopy** (200 coins, Rare) — sunlit emerald to deep rainforest jade.
  - **Golden Mango** (350 coins, Rare) — warm honey-gold to soft apricot coral.
  - **Twilight Indigo** (500 coins, Epic) — royal amethyst to deep midnight blueberry.
  - **Mint Lagoon** (750 coins, Legendary) — crystal mint shallows to cerulean blue (also used behind the Challenge Island Map).

Button styles (high-contrast face top → face bottom, deep lip): **Lime** `#66E61A → #1CA310` / `#0E5E08` (primary), **Orange**, **Berry**, **Aqua**, **Sun**, **Violet**, **Cream** and **Disabled**, with a thin specular top rim positioned cleanly above button labels.

Rarity colours: Common `#A7A9B4`, Rare `#36C8F4`, Epic `#A844FF`, Legendary `#FFC21A` (with shimmer).

### Typography ([UIFonts.cs](Assets/Scripts/UI/UIFonts.cs))

TextMeshPro with two bundled SIL OFL fonts (licences in `Assets/FONT_LICENSES.txt`):

- **Lilita One** for titles, numbers and button labels.
- **Baloo 2 Bold** (static instance of the variable font) for body text.

Font assets are created at runtime from `Resources/FruitSlash/Fonts/` as high-resolution **2048×2048 @ 96pt** SDF atlases (`padding: 16`, `0` outline/underlay softness for razor-sharp edges at every viewport scale). Text styles:

| `TextStyle` | Look |
| :--- | :--- |
| `Hero` | Lilita, thick ink outline + drop shadow (sticker) |
| `Sticker` | Lilita, medium outline + shadow |
| `StickerSmall` | Lilita, thin outline |
| `Display` | Lilita, no outline (headings on cream) |
| `Body` | Baloo 2, no outline (copy on cream) |
| `BodyOutline` | Baloo 2, thin outline (copy on colour) |

> The `TextMeshPro/Mobile/Distance Field` shader is in **Always Included Shaders** so outline and shadow variants are not stripped on Android. An editor hook re-adds it automatically if it goes missing.

---

## 2. Components

| Component | File | What it does |
| :--- | :--- | :--- |
| 3-layer button | [JuicyButton.cs](Assets/Scripts/UI/JuicyButton.cs), built by `UIStyleHelper.MakeButton` | Ink outline, darker lip below, gradient face, gloss highlight, sparkle glint every ~4s. Press pushes the face down into the lip plus a 0.91 → 1.08 → 1.0 squash bounce. Each button has its own sound; main CTAs burst juice droplets. |
| Cream card | `UIStyleHelper.Card` | Soft shadow, wood outline, cream fill, top highlight band |
| Ribbon header | `UIStyleHelper.Ribbon` | Folded banner with sticker title |
| Counter pill | `UIStyleHelper.Counter` | Coins and stars with icon |
| Juice bar | `UIStyleHelper.JuiceBar` | Cream track with gradient fill (XP, loading, level, volume) |
| Gradient | [UIGradient.cs](Assets/Scripts/UI/UIGradient.cs) | 2- or 3-stop vertical/horizontal gradient on any Graphic |
| Tweens | [UIAnim.cs](Assets/Scripts/UI/UIAnim.cs) | Unscaled-time pop-in with squash and stretch, punch, shake, slide, fade |
| UI particles | [UIJuiceFX.cs](Assets/Scripts/UI/UIJuiceFX.cs) | Juice bursts, fruit confetti, coins flying to a wallet, sparkles, tumbling fruit halves |
| Screen wipe | [ScreenTransitionController.cs](Assets/Scripts/UI/ScreenTransitionController.cs) | Fruit-slice transition (see Motion) |
| Blurred backdrop | [BlurBackdrop.cs](Assets/Scripts/UI/BlurBackdrop.cs) | Captures the frame and downsamples it for modals; Low quality uses a flat warm scrim |
| Carousel | [SnapCarousel.cs](Assets/Scripts/UI/SnapCarousel.cs) | Swipe, snap, depth scaling, index events |
| Blade trail | [UITrailGraphic.cs](Assets/Scripts/UI/UITrailGraphic.cs) | Tapered UI trail in blade colours |
| Toy fruit | [MenuToyFruit.cs](Assets/Scripts/UI/MenuToyFruit.cs) | Menu fruit that slices when tapped |

---

## 3. Canvas layers ([UIManager.cs](Assets/Scripts/UI/UIManager.cs))

Reference resolution 1080×1920. Tall phones match width (the full 1080 width is always kept); tablets match height.

| Layer | Area | Contents |
| :--- | :--- | :--- |
| L0 Background | full screen | Hub gradient, sunburst, menu decorations |
| L1 Safe | safe area | Screens, HUD, bottom navigation |
| L2 Popups | full screen | Floating score and combo text, edge glow, bomb flash |
| L3 Overlay | full screen | Blurred backdrop |
| L4 Overlay Safe | safe area | Pause, Settings, Game Over, Results, level popup, try-slice sheet |
| L5 FX | full screen | UI particles (above modals so coins can fly into wallets) |
| L6 Splash | full screen | Splash and loading |
| L7 Transition | full screen | Fruit-slice wipe |

```mermaid
flowchart TD
    Splash --> Loading --> MainMenu
    MainMenu <--> Blades["Blades (tab)"]
    MainMenu <--> Themes["Themes (tab)"]
    MainMenu <--> Rewards["Rewards (tab)"]
    MainMenu --> AllModes["All Modes"]
    MainMenu --> Map["Island Map"]
    MainMenu --> Playing
    AllModes --> Playing
    Map --> LevelPopup["Level popup"] --> Playing
    Playing --> Paused --> Playing
    Paused --> Settings --> Paused
    MainMenu --> Settings --> MainMenu
    Playing --> GameOver["Game Over banner"] --> Results
    Results --> Playing
    Results --> MainMenu
```

---

## 4. Screens

### Splash and Loading — [SplashAndLoadingView.cs](Assets/Scripts/UI/SplashAndLoadingView.cs)
Sunset gradient with a rotating sunburst. The sliced wordmark drops in with a bounce, then the tagline pops. Loading shows a lime juice bar, a spinning orange slice and a random tip.

### Main Menu — [MainMenuView.cs](Assets/Scripts/UI/MainMenuView.cs)
- **Background:** animated sunset, a big watermelon half peeking from the bottom, four leaves in the corners that sway and shift with the carousel (parallax).
- **Toy fruits:** strawberry, lemon, kiwi and apple float near the logo. Tap one and it slices in half with a juice splash and sound, then pops back.
- **Top bar:** profile card (avatar, level, name, XP bar), coin pill (the coin spins every ~4s), settings button.
- **Logo:** `logo_wordmark.png`. The "I" is sliced by a glowing diagonal cut, the halves are offset and juice drips below. It sways and breathes.
- **Mode carousel:** swipeable cards with custom non-fruit mode emblems starting on **LEVELS** (3-star victory flag crest), followed by **Classic** (crossed blades shield), **Arcade** (60s lightning stopwatch), **Zen** (tranquil lotus medallion), and **Extreme** (blazing inferno flame bolt). Supports horizontal swipe with drag-click suppression, left/right arrow buttons, clickable page dots, and tap-to-center / tap-to-play.
- **PLAY:** a lime pill at about 80% width with a spinning orange slice, dynamically showing `LEVEL N` when LEVELS is selected (or the mode name), launching straight into gameplay on tap.
- **LEVEL MAP & ALL MODES:** quick chips above the carousel opening the winding level map or full 5-mode list.

### Bottom Navigation — [BottomNavView.cs](Assets/Scripts/UI/BottomNavView.cs)
Four tabs: HOME, BLADES, THEMES, REWARDS. The active tab rises into a glowing yellow bubble. The Rewards gift bounces with a red badge whenever a daily treat or milestone chest can be claimed.

### All Modes — [ModeSelectView.cs](Assets/Scripts/UI/ModeSelectView.cs)
Jungle-teal background. Five cream cards slide in from alternating sides, each with fruit art, rules, best score and PLAY (MAP for Challenge).

### Gameplay HUD — [GameplayHUDView.cs](Assets/Scripts/UI/GameplayHUDView.cs)
The centre of the screen stays clear.
- **Score:** huge sticker number that punches on every change. Below it, a juice bar charges toward the next difficulty level ("LV 2"); level-ups sparkle.
- **Lives:** strawberries. A lost life splits the strawberry into two halves that tumble away, and the row shakes.
- **Timer:** circular orange slice that depletes like a pie wedge. At 10 seconds or less it turns red and shakes every second.
- **Combo:** a screen-edge glow in the tier colour, plus a badge (for example "x5 AMAZING!") at the top right on a rotating sunburst. It stays until the combo breaks (a miss, a bomb, or 3.2 seconds without another combo).
- **Pause:** small, semi-transparent, top right.
- **Pills:** power-up timer (Arcade) and challenge objective (Challenge) in cream pills under the top bar.

### Floating text — [FloatingTextManager.cs](Assets/Scripts/UI/FloatingTextManager.cs)
"+12" in the fruit's juice colour on every slice; big squash-and-stretch combo callouts (NICE! → LEGENDARY!); BOOM! and MISS!. Positions are lifted above the slice point and clamped away from the edges and HUD.

### Game Over and Results — [GameOverAndResultsViews.cs](Assets/Scripts/UI/GameOverAndResultsViews.cs)
- **Banner:** a big fruit (or the bomb) drops in, then cracks into two tumbling halves with a juice burst while the title pops with squash and stretch (`LEVEL N COMPLETE!`, `GAME OVER`, `BOOM!`, `TIME'S UP!`). Challenge levels finish immediately as soon as their goal is met.
- **Results:** a cream card slides up under a ribbon header (`LEVEL N CLEAR!`, `NEW RECORD!`, `RESULTS`). The score counts up. Level stars (1–3 based on score, remaining lives and time) thud in one by one with card shake, sparkles, and fruit-piece confetti. A new high score drops in a gold trophy with confetti. Coins count up while coin sprites fly into the wallet. Buttons: glowing lime **NEXT LEVEL (N+1)** (or **LEVEL MAP** after Level 10) with orange **RETRY** and cream **HOME** when a level is cleared; or a **PLAY LEVEL N** shortcut alongside **RETRY** and **HOME** after endless/timed runs.

### Blades and Themes shops — [ShopGridView.cs](Assets/Scripts/UI/ShopGridView.cs), [ShopWidgets.cs](Assets/Scripts/UI/ShopWidgets.cs)
- 2-column grid of cards with rarity frames and tags. Legendary frames pulse gold with a shimmer sweep.
- **Blade cards** loop a live preview: the blade's streak slashes a fruit, which splits and reforms.
- **Try before buying:** tap a blade preview to open a bottom sheet where you can swipe a real trail in that blade's colours and slice fruit, then BUY or EQUIP.
- **Theme cards** show the theme artwork with sample fruit.
- Buttons switch between EQUIPPED / EQUIP / price (greyed when unaffordable). Buying plays coin sounds, punches the card, and adds sparkles and confetti. Insufficient coins shake the card and punch the wallet. Everything works offline.

### Island Map (Challenge) — [ChallengeMapView.cs](Assets/Scripts/UI/ChallengeMapView.cs)
Islands rise from the bottom of a sea along a winding path of dots. Each island shows its fruit, a number badge and three stars. Locked islands are greyed with a padlock. The current island has a bouncing flag, and the map scrolls to it. Tap an island to open a level card (goals, time, misses, bombs, reward, stars, PLAY).

### Rewards — [RewardsView.cs](Assets/Scripts/UI/RewardsView.cs)
- **Daily Treats:** a 7-day calendar (50, 75, 100, 125, 150, 200, then a 400 chest on day 7). Today's tile glows and bounces. Claimed days show a check. Missing a day restarts the streak; moving the clock back never grants extra claims. Logic lives in [DailyRewardCalendar.cs](Assets/Scripts/Persistence/DailyRewardCalendar.cs) and is unit-tested.
- **Milestone chests:** a horizontal row with progress bars. Ready chests bounce. Claiming pops and spins the chest open, bursts sparkles and flies coins into the wallet.

### Pause and Settings — [PauseAndSettingsViews.cs](Assets/Scripts/UI/PauseAndSettingsViews.cs)
Smaller centred cream modals over a blurred snapshot of the game.
- **Pause:** RESUME, RESTART, HOME, plus quick round toggles for music, sound and vibration, and MORE (opens Settings).
- **Settings:** big round icon toggles for MUSIC and SOUND (each with a chunky volume slider), VIBRATE, MOTION ("CALM" when Reduced Motion is on) and QUALITY (cycles LOW, MEDIUM, HIGH). Off toggles turn grey with a slash. Changes save immediately.

---

## 5. Motion and juice

- **Screen transitions:** two sunset halves close along a diagonal, the screen swaps underneath, a glowing slash flashes across the cut, then the halves fly apart with a whoosh.
- **Idle motion:** logo sway and breathing, coin spin, button glints every ~4s, floating card art, rotating sunbursts, swaying leaves.
- **Squash and stretch:** every pop-in scales X and Y inversely while overshooting.
- **Audio pairing** (`AudioManager.PlayUi`): squish for PLAY, ka-ching for coins, pop for small actions, tab click, star thud, chest open, confetti sparkle, transition whoosh, fruit crack.
- **Reduced Motion** is the kill switch: wipes become instant cuts, idle motion stops, pop-ins snap to their final state, and particle counts drop to about a third. Graphics Quality also scales particle counts, and Low quality replaces the blur with a flat scrim.

---

## 6. Art assets

Generated originals under `Assets/Resources/FruitSlash/Art/`:

- **Fruits/** – 13 fruits with whole, left and right sprites (39 PNGs, 512×512), thick ink outlines and trilinear mipmaps (`mipBias: -0.25`) for smooth scaling at any viewport size.
- **Backgrounds/** – 5 silky smooth 1024×1024 Truecolor dithered gradients: `bg_sunset_juice` (Tropical Breeze), `bg_jungle_teal` (Emerald Canopy), `bg_lemonade_sky` (Golden Mango), `bg_berry_blast` (Twilight Indigo), `bg_mint_lagoon` (Mint Lagoon).
- **UI/** – 58 lossless Truecolor RGBA32 sprites (`textureCompression: 0`, trilinear mipmaps `mipBias: -0.5` on icons/illustrations): 5 custom game mode emblems (`mode_levels`, `mode_classic`, `mode_arcade`, `mode_zen`, `mode_extreme`), `logo_wordmark`, `shape_round`, `panel_round`, `panel_shadow`, `frame_rarity`, `ribbon`, `btn_gloss`, `fx_glint`, `fx_edge_glow`, `fx_sunburst`, `fx_sparkle`, `fx_drop`, `fx_slash_streak`, `fx_confetti_*`, `menu_watermelon_half`, `leaf_broad`, `leaf_monstera`, `card_chili`, `ic_orange_slice`, `timer_disc`, `map_island`, `map_dot`, and `ic_*` icons.

---

## 7. Extending

- **New blade or theme:** add it in `GameDatabase` (or bake ScriptableObjects with **Fruit Slash > 1. Bake All ScriptableObjects & Prefabs**) and set its `Rarity`. The shop grid picks it up automatically.
- **New mode card:** set `GameModeConfigSO.CardArtPath` and `AccentColor`.
- **New screen:** add a `GameState`, build a view that takes `UIRoots`, and add its case to `UIManager.Apply` (and to `IsScreen` if it should use the wipe).
- **Visual QA:** **Fruit Slash > 5. Build Windows UI Tour**, then run `FruitSlash.exe -fruitslashTour <folder>` to capture screenshots of every screen automatically.
