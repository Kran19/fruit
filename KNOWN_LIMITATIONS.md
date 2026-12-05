# FRUIT SLASH — Known Limitations & Next Steps

1. **Unity Editor License Not Activated on Build Host:**
   - Unity `6000.6.11f1` and Android Build Support (SDK, NDK, OpenJDK, IL2CPP) are installed locally, but `Unity.Licensing.Client.exe --showEntitlements` reports `No licenses were found` (batchmode exits with code `198`).
   - **Impact:** The final binary `Builds/Android/FruitSlash.apk` and `Builds/Android/FruitSlash.aab` packages and the Unity Engine `-runTests` runner could not be generated in this session.
   - **Resolution:** Sign in to Unity Hub to activate a free Unity Personal license, then run `.\build_android.ps1` (or click **`Fruit Slash > 4. Bake Assets + Build APK & AAB`** inside Unity 6).

2. **No Physical Android Device Connected via ADB:**
   - `adb devices` showed no connected hardware devices during development.
   - **Impact:** Physical touchscreen latency, haptic vibration feel (`Handheld.Vibrate()`), and real-device GPU/memory profiling on low-end/mid-range Android devices should be executed after installing the built APK.

3. **Typography & Localization:**
   - The UI uses Unity's built-in dynamic font (`LegacyRuntime.ttf` with OS rounded-bold fallback) paired with uGUI `Outline` and `Shadow` effects so the project runs cleanly on first launch without requiring manual TextMeshPro Essential Resources import. If desired for store release, you can optionally swap `UITheme.ArcadeFont` to a bundled custom `.ttf` arcade font (e.g., *Fredoka One* or *Lilita One* under SIL OFL).

4. **Android Release Keystore Signing:**
   - Default builds use Unity's debug keystore for immediate sideloading/testing. Before uploading `FruitSlash.aab` to Google Play Console, configure a production Keystore under **Project Settings > Player > Android > Publishing Settings**.
