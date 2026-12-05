# FRUIT SLASH — Build Instructions (Unity 6 | Android)

## Prerequisites
- **Unity 6 (`6000.6.11f1`)** with **Android Build Support** (Android SDK, NDK, OpenJDK, IL2CPP).
- An activated Unity license (Unity Personal or Pro via Unity Hub).
- Optional: An Android 8.0+ (API 26+) device connected via USB with **USB Debugging** enabled for direct deployment and profiling.

## Pre-Built Output Packages
Ready-to-test Android packages are already built in:
- `D:\Games\fruit\fruit\Builds\Android\FruitSlash.apk` (IL2CPP, ARM64, API 26+, direct install/sideload)
- `D:\Games\fruit\fruit\Builds\Android\FruitSlash.aab` (Google Play App Bundle)

## Option A — Build Inside Unity 6 Editor (One Click)
1. Open the Unity 6 project at `D:\Games\fruit\fruit`.
2. Open `Assets/Scenes/Main.unity` and press **Play** to test immediately in the Editor (mouse drag acts as swipe input; portrait `1080×1920` recommended, wide aspect ratios also supported).
3. From the top menu bar, use the **Fruit Slash** menu:
   - **`Fruit Slash > 1. Bake All ScriptableObjects & Prefabs`** — optionally bakes `.asset` ScriptableObject files under `Assets/Resources/FruitSlash/Data/` and prefabs under `Assets/Prefabs/`.
   - **`Fruit Slash > 2. Build Android APK`** — outputs `Builds/Android/FruitSlash.apk` (IL2CPP, ARM64, Portrait, Android API 26+).
   - **`Fruit Slash > 3. Build Android App Bundle (AAB)`** — outputs `Builds/Android/FruitSlash.aab`.
   - **`Fruit Slash > 4. Bake Assets + Build APK & AAB`** — bakes and builds both packages in one click.
   - **`Fruit Slash > 5. Build Windows UI Tour (screenshots)`** — builds a Windows visual QA player (`FruitSlash.exe -fruitslashTour <outputDir>`).

## Option B — Installing on an Android Device via ADB
```powershell
$adb = "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
& $adb devices
& $adb install -r "D:\Games\fruit\fruit\Builds\Android\FruitSlash.apk"
& $adb shell monkey -p com.neonarcadestudios.fruitslash -c android.intent.category.LAUNCHER 1
```

## Android Release Configuration Summary
- **Package ID:** `com.neonarcadestudios.fruitslash`
- **Version:** `1.0.0` (`versionCode 1`)
- **Orientation:** Portrait only (`UIOrientation.Portrait`)
- **Minimum API:** Android 8.0 (API 26)
- **Target API:** API 36
- **Scripting Backend:** IL2CPP (`arm64-v8a`)
- **Target Frame Rate:** 60 FPS (`Application.targetFrameRate = 60`, `QualitySettings.vSyncCount = 0`)
- **Offline:** Zero network permissions required; 100% local versioned JSON save system with automatic backup rotation and corruption recovery.
