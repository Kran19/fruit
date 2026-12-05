using System.IO;
using FruitSlash.Data;
using FruitSlash.Gameplay;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FruitSlash.Editor
{
    /// <summary>
    /// One-click Editor & Batchmode automation for baking all ScriptableObject assets,
    /// core prefabs, Android PlayerSettings, and building both APK and AAB packages.
    /// </summary>
    [InitializeOnLoad]
    public static class FruitSlashProjectBuilder
    {
        private const string DataRoot = "Assets/Resources/FruitSlash/Data";
        private const string PrefabRoot = "Assets/Prefabs";
        private const string MainScenePath = "Assets/Scenes/Main.unity";
        private const string BuildOutputDir = "Builds/Android";
        private const string AutoOpenPrefKey = "FruitSlash_AutoOpenedMainScene_v1";

        static FruitSlashProjectBuilder()
        {
            EditorApplication.delayCall += TryAutoOpenMainSceneOnce;
            EditorApplication.delayCall += EnsureTmpShaderAlwaysIncluded;
        }

        /// <summary>Runtime-created sticker materials need every TMP mobile SDF variant on device.</summary>
        public static void EnsureTmpShaderAlwaysIncluded()
        {
            var shader = Shader.Find("TextMeshPro/Mobile/Distance Field");
            if (shader == null) return;
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list == null) return;
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            }
            list.InsertArrayElementAtIndex(list.arraySize);
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.Log("[FruitSlash] Added TextMeshPro/Mobile/Distance Field to Always Included Shaders.");
        }

        [MenuItem("Fruit Slash/5. Build Windows UI Tour (screenshots)")]
        public static void BuildWindowsTour()
        {
            EnsureTmpShaderAlwaysIncluded();
            string dir = "Builds/WindowsTour";
            Directory.CreateDirectory(dir);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = Path.Combine(dir, "FruitSlash.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("[FruitSlash] Windows tour build failed: " + report.summary.result);
            Debug.Log("[FruitSlash] Windows tour build OK. Run with: FruitSlash.exe -fruitslashTour <outputDir>");
        }

        private static void TryAutoOpenMainSceneOnce()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool(AutoOpenPrefKey, false)) return;
            SessionState.SetBool(AutoOpenPrefKey, true);

            var active = SceneManager.GetActiveScene();
            if (!active.isDirty && active.name == "SampleScene" && File.Exists(MainScenePath))
            {
                EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
                Debug.Log("[FruitSlash] Opened Assets/Scenes/Main.unity — press Play (Portrait 1080x1920) to play Fruit Slash!");
            }
        }

        [MenuItem("Fruit Slash/1. Bake All ScriptableObjects & Prefabs")]
        public static void BakeAllAssetsAndPrefabs()
        {
            GameDatabase.ResetForTests();
            var db = GameDatabase.Build();

            EnsureFolder("Assets/Resources/FruitSlash");
            EnsureFolder(DataRoot);
            EnsureFolder(DataRoot + "/Fruits");
            EnsureFolder(DataRoot + "/Blades");
            EnsureFolder(DataRoot + "/Backgrounds");
            EnsureFolder(DataRoot + "/Modes");
            EnsureFolder(DataRoot + "/Challenges");
            EnsureFolder(DataRoot + "/Waves");
            EnsureFolder(DataRoot + "/Rewards");
            EnsureFolder(PrefabRoot);

            foreach (var f in db.Fruits)
            {
                f.WholeSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{f.WholeSpriteResourcePath}.png");
                f.LeftHalfSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{f.LeftHalfSpriteResourcePath}.png");
                f.RightHalfSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{f.RightHalfSpriteResourcePath}.png");
                SaveOrReplaceAsset(f, $"{DataRoot}/Fruits/Fruit_{f.Id}.asset");
            }

            foreach (var b in db.Blades)
                SaveOrReplaceAsset(b, $"{DataRoot}/Blades/Blade_{b.Id}.asset");

            foreach (var bg in db.Backgrounds)
            {
                bg.BackgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/{bg.SpriteResourcePath}.png");
                SaveOrReplaceAsset(bg, $"{DataRoot}/Backgrounds/Bg_{bg.Id}.asset");
            }

            foreach (var m in db.Modes)
                SaveOrReplaceAsset(m, $"{DataRoot}/Modes/Mode_{m.ModeType}.asset");

            foreach (var c in db.ChallengeLevels)
                SaveOrReplaceAsset(c, $"{DataRoot}/Challenges/Challenge_{c.LevelIndex:00}.asset");

            foreach (var w in db.WavePatterns)
                SaveOrReplaceAsset(w, $"{DataRoot}/Waves/Wave_{w.PatternType}.asset");

            foreach (var r in db.Rewards)
                SaveOrReplaceAsset(r, $"{DataRoot}/Rewards/Reward_{r.Id}.asset");

            SaveOrReplaceAsset(db.ComboConfig, $"{DataRoot}/ComboConfig.asset");
            SaveOrReplaceAsset(db.DifficultyProfile, $"{DataRoot}/DifficultyProfile.asset");

            // Bake reusable gameplay Prefabs
            BakePrefab<FruitEntity>("FruitEntity");
            BakePrefab<SlicedFruitHalf>("SlicedFruitHalf");
            BakePrefab<BombEntity>("BombEntity");

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FruitSlash] Successfully baked all ScriptableObject assets and Prefabs!");
        }

        [MenuItem("Fruit Slash/2. Build Android APK")]
        public static void BuildAndroidApk()
        {
            ConfigureAndroidPlayerSettings(buildAppBundle: false);
            BuildAndroidPlayer(Path.Combine(BuildOutputDir, "FruitSlash.apk"));
        }

        [MenuItem("Fruit Slash/3. Build Android App Bundle (AAB)")]
        public static void BuildAndroidAab()
        {
            ConfigureAndroidPlayerSettings(buildAppBundle: true);
            BuildAndroidPlayer(Path.Combine(BuildOutputDir, "FruitSlash.aab"));
        }

        [MenuItem("Fruit Slash/4. Bake Assets + Build APK & AAB")]
        public static void BuildAllBatchmode()
        {
            BakeAllAssetsAndPrefabs();
            BuildAndroidApk();
            BuildAndroidAab();
        }

        /// <summary>Builds APK then AAB using the in-code defaults (no baking).</summary>
        public static void BuildApkAndAab()
        {
            BuildAndroidApk();
            BuildAndroidAab();
        }

        private static void ConfigureAndroidPlayerSettings(bool buildAppBundle)
        {
            EnsureTmpShaderAlwaysIncluded();
            PlayerSettings.companyName = "NeonArcadeStudios";
            PlayerSettings.productName = "Fruit Slash";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.neonarcadestudios.fruitslash");
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = buildAppBundle;
        }

        private static void BuildAndroidPlayer(string outputPath)
        {
            Directory.CreateDirectory(BuildOutputDir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new System.Exception($"[FruitSlash] Android build failed for {outputPath}: {report.summary.result}");
            }

            Debug.Log($"[FruitSlash] Built {outputPath} successfully ({report.summary.totalSize / (1024f * 1024f):0.00} MB)");
        }

        private static void BakePrefab<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.AddComponent<T>();
            PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabRoot}/{name}.prefab");
            Object.DestroyImmediate(go);
        }

        private static void SaveOrReplaceAsset(Object asset, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Object>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(Object.Instantiate(asset), path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
