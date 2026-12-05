# FRUIT SLASH — Build Instructions (Unity 6 | Android)

## Prerequisites
- **Unity 6 (`6000.6.11f1`)** with **Android Build Support** (Android SDK, NDK, OpenJDK, IL2CPP).
- An **activated Unity license** (sign in to Unity Hub and activate a free Personal license or Pro license).
- Optional: An Android 8.0+ (API 26+) device connected via USB with **USB Debugging** enabled for direct deployment and profiling.

## Option A — Build Inside Unity 6 Editor (One Click)
1. Open Unity Hub and ensure you are signed in with an active Unity license.
2. Add and open the project folder: `d:\Games\fruit`.
3. Open `Assets/Scenes/Main.unity` and press **Play** to test immediately in the Editor (uses Mouse drag as swipe input; set Game View to **Portrait 1080×1920**).
4. From the top menu bar, run:
   - **`Fruit Slash > 1. Bake All ScriptableObjects & Prefabs`** — bakes all `.asset` ScriptableObject files under `Assets/Resources/FruitSlash/Data/` and prefabs under `Assets/Prefabs/`.
   - **`Fruit Slash > 2. Build Android APK`** — outputs `Builds/Android/FruitSlash.apk` (IL2CPP, ARM64, Portrait, Android API 26+).
   - **`Fruit Slash > 3. Build Android App Bundle (AAB)`** — outputs `Builds/Android/FruitSlash.aab` (Google Play ready).
   - Or run **`Fruit Slash > 4. Bake Assets + Build APK & AAB`** to do everything in one click.

## Option B — Automated Command-Line Build (PowerShell)
Once your Unity license is activated in Unity Hub, run:
```powershell
cd d:\Games\fruit
.\build_android.ps1
```
This runs the EditMode test suite, bakes all assets/prefabs, and compiles both `Builds/Android/FruitSlash.apk` and `Builds/Android/FruitSlash.aab`.

## Installing on an Android Device via ADB
```powershell
$adb = "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
& $adb devices
& $adb install -r "d:\Games\fruit\Builds\Android\FruitSlash.apk"
& $adb shell monkey -p com.neonarcadestudios.fruitslash -c android.intent.category.LAUNCHER 1
```

## Android Release Configuration Summary
- **Package ID:** `com.neonarcadestudios.fruitslash`
- **Orientation:** Portrait only (`UIOrientation.Portrait`)
- **Minimum API:** Android 8.0 (API 26)
- **Scripting Backend:** IL2CPP
- **Target Architecture:** ARM64
- **Target Frame Rate:** 60 FPS (`Application.targetFrameRate = 60`, `QualitySettings.vSyncCount = 0`)
- **Offline:** Zero network permissions required; 100% local versioned JSON save system.
