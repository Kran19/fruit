# FRUIT SLASH — Known Limitations & Next Steps

1. **No Physical Android Device Connected via ADB:**
   - `adb devices` reported zero connected hardware devices on this workstation.
   - **Impact:** Physical touchscreen swipe latency, haptic vibration feel (`Handheld.Vibrate()`), and on-device thermal/60 FPS profiling across low-end and mid-range Android phones remain to be verified after installing `Builds/Android/FruitSlash.apk`.
   - **Next Step:** Connect an Android 8.0+ (API 26+) device with USB Debugging enabled and run `adb install -r "D:\Games\fruit\fruit\Builds\Android\FruitSlash.apk"`.

2. **Android Release Keystore Signing:**
   - `Builds/Android/FruitSlash.apk` and `Builds/Android/FruitSlash.aab` are currently signed with Unity's debug keystore for immediate testing and sideloading.
   - **Next Step:** Before uploading `FruitSlash.aab` to Google Play Console, configure your release Keystore under **Project Settings > Player > Android > Publishing Settings** and rebuild via **`Fruit Slash > 3. Build Android App Bundle (AAB)`**.

3. **Localization:**
   - All UI strings are currently English. If shipping to multiple locales, wire UI copy into Unity's Localization package; both bundled display/body fonts (`Lilita One` and `Baloo 2 Bold`) support extended Latin glyphs.
