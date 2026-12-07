#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARCore;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.XR.ARCore;
using UnityEngine.XR.Management;

/// <summary>
/// Builder otomatisasi produksi untuk Curug Cipendok AR:
/// 1. Import TMP Essential Resources (jika belum ada)
/// 2. Konfigurasi 9-sliced UI Sprites & 24 Ikon (ASTC Android, non-mipmap)
/// 3. Bangun TMP_FontAsset dari Google Fonts DM Sans & IBM Plex Mono (Dynamic SDFAA)
/// 4. Buat CurugTheme.asset, CurugSpriteLibrary.asset, dan CurugProductionUI.prefab
/// 5. Pasang Production UI ke SampleScene.unity (AR) & CurugPreview.unity (Preview)
/// 6. Terapkan pengaturan rilis Android (IL2CPP, ARM64, Portrait, MinSDK 24+, Audio Vorbis, Mobile URP)
/// 7. Bangun APK Android produksi (Builds/CurugCipendok_AR_v1.0.0.apk)
/// </summary>
public static class CurugProductionAppBuilder
{
    private const string UiRoot = "Assets/UI";
    private const string FontsDir = "Assets/UI/Fonts";
    private const string SpritesDir = "Assets/UI/Sprites";
    private const string IconsDir = "Assets/UI/Icons";
    private const string ThemePath = "Assets/UI/CurugTheme.asset";
    private const string LibraryPath = "Assets/UI/CurugSpriteLibrary.asset";
    private const string UiPrefabPath = "Assets/Prefabs/CurugProductionUI.prefab";
    private const string ReleaseApkPath = "Builds/CurugCipendok_AR_v1.0.0.apk";

    [MenuItem("Tools/Curug AR/8. Setup Production UI & Android Config", priority = 80)]
    public static void SetupProductionUIMenu()
    {
        SetupAll(showDialog: true);
    }

    [MenuItem("Tools/Curug AR/9. Build Production Android APK", priority = 90)]
    public static void BuildProductionApkMenu()
    {
        BuildAndroidApk(showDialog: true);
    }

    /// <summary>Entry point untuk batchmode CLI: setup semua aset UI + scene + konfigurasi Android.</summary>
    public static void SetupAllBatch()
    {
        SetupAll(showDialog: false);
    }

    /// <summary>Entry point untuk batchmode CLI: setup semua + build APK Android produksi.</summary>
    public static void SetupAndBuildApkBatch()
    {
        SetupAll(showDialog: false);
        bool ok = BuildAndroidApk(showDialog: false);
        if (!ok)
        {
            EditorApplication.Exit(1);
        }
    }

    public static void SetupAll(bool showDialog)
    {
        StringBuilder log = new StringBuilder();
        log.AppendLine("[CurugProductionAppBuilder] Memulai setup Production UI & Android...");

        EnsureTmpEssentials(log);
        AssetDatabase.Refresh();

        ConfigureAllSpritesAndIcons(log);
        AssetDatabase.Refresh();

        CurugTheme theme = CreateOrLoadTheme();
        CurugSpriteLibrary lib = CreateOrUpdateSpriteLibrary(log);

        // Pastikan 5 audio layer Vorbis + URP Mobile settings + ARCore XR Loader Android aktif
        CurugAudioSetup.Run(false);
        CurugMobileARSettingsSetup.Run(false);
        ConfigureProductionAndroidSettings(log);
        ConfigureAndroidARCoreXR(log);

        GameObject uiPrefab = BuildProductionUIPrefab(theme, lib, log);
        InstallUIIntoScene(CurugARPrefabAndSceneSetup.ARScenePath, uiPrefab, isPreviewScene: false, log);
        InstallUIIntoScene(CurugARPrefabAndSceneSetup.PreviewScenePath, uiPrefab, isPreviewScene: true, log);

        // Pastikan SampleScene (AR) adalah scene utama di EditorBuildSettings
        EnsureBuildSettingsScenes(log);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(log.ToString());
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug Cipendok AR - Production Setup", log.ToString(), "OK");
        }
    }

    private static void EnsureTmpEssentials(StringBuilder log)
    {
        if (Directory.Exists("Assets/TextMesh Pro"))
        {
            log.AppendLine("- TMP Essential Resources: sudah ada.");
            return;
        }

        string pkgRoot = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        string fullPkg = Path.GetFullPath(pkgRoot);
        if (!File.Exists(fullPkg))
        {
            // Cari di Library/PackageCache
            string cacheDir = Path.GetFullPath("Library/PackageCache");
            if (Directory.Exists(cacheDir))
            {
                string[] found = Directory.GetFiles(cacheDir, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
                if (found.Length > 0) fullPkg = found[0];
            }
        }

        if (File.Exists(fullPkg))
        {
            AssetDatabase.ImportPackage(fullPkg, interactive: false);
            log.AppendLine($"- TMP Essential Resources diimpor dari: {Path.GetFileName(fullPkg)}");
        }
        else
        {
            log.AppendLine("- PERINGATAN: TMP Essential Resources.unitypackage tidak ditemukan; memakai shader bawaan TMP.");
        }
    }

    private static void ConfigureAllSpritesAndIcons(StringBuilder log)
    {
        int count = 0;

        // 9-sliced rounded cards & outlines
        count += ConfigureSprite($"{SpritesDir}/UI_Rounded_28.png", new Vector4(32, 32, 32, 32));
        count += ConfigureSprite($"{SpritesDir}/UI_Rounded_24.png", new Vector4(28, 28, 28, 28));
        count += ConfigureSprite($"{SpritesDir}/UI_Rounded_16.png", new Vector4(20, 20, 20, 20));
        count += ConfigureSprite($"{SpritesDir}/UI_Rounded_12.png", new Vector4(14, 14, 14, 14));
        count += ConfigureSprite($"{SpritesDir}/UI_RoundedOutline_28.png", new Vector4(32, 32, 32, 32));
        count += ConfigureSprite($"{SpritesDir}/UI_RoundedOutline_24.png", new Vector4(28, 28, 28, 28));
        count += ConfigureSprite($"{SpritesDir}/UI_RoundedOutline_16.png", new Vector4(20, 20, 20, 20));
        count += ConfigureSprite($"{SpritesDir}/UI_Circle.png", Vector4.zero);
        count += ConfigureSprite($"{SpritesDir}/UI_CircleOutline.png", Vector4.zero);
        count += ConfigureSprite($"{SpritesDir}/UI_TopScrim.png", Vector4.zero);
        count += ConfigureSprite($"{SpritesDir}/UI_HeroPreview_Siang.png", Vector4.zero, isHeroPhoto: true);

        if (Directory.Exists(IconsDir))
        {
            foreach (string file in Directory.GetFiles(IconsDir, "*.png"))
            {
                string assetPath = file.Replace('\\', '/');
                count += ConfigureSprite(assetPath, Vector4.zero);
            }
        }

        log.AppendLine($"- Sprites & 24 Icons dikonfigurasi (9-slice + ASTC mobile): {count} aset.");
    }

    private static int ConfigureSprite(string assetPath, Vector4 border, bool isHeroPhoto = false)
    {
        TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (imp == null) return 0;

        bool dirty = false;
        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
        if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
        if (!imp.alphaIsTransparency && !isHeroPhoto) { imp.alphaIsTransparency = true; dirty = true; }
        if (imp.spriteBorder != border) { imp.spriteBorder = border; dirty = true; }
        if (imp.filterMode != FilterMode.Bilinear) { imp.filterMode = FilterMode.Bilinear; dirty = true; }
        if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; dirty = true; }

        TextureImporterPlatformSettings android = imp.GetPlatformTextureSettings("Android");
        TextureImporterFormat wantFmt = isHeroPhoto ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4;
        if (!android.overridden || android.format != wantFmt)
        {
            android.overridden = true;
            android.maxTextureSize = isHeroPhoto ? 1024 : 256;
            android.format = wantFmt;
            imp.SetPlatformTextureSettings(android);
            dirty = true;
        }

        if (dirty) imp.SaveAndReimport();
        return 1;
    }

    private static CurugTheme CreateOrLoadTheme()
    {
        CurugTheme theme = AssetDatabase.LoadAssetAtPath<CurugTheme>(ThemePath);
        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<CurugTheme>();
            AssetDatabase.CreateAsset(theme, ThemePath);
        }
        EditorUtility.SetDirty(theme);
        return theme;
    }

    private static CurugSpriteLibrary CreateOrUpdateSpriteLibrary(StringBuilder log)
    {
        CurugSpriteLibrary lib = AssetDatabase.LoadAssetAtPath<CurugSpriteLibrary>(LibraryPath);
        if (lib == null)
        {
            lib = ScriptableObject.CreateInstance<CurugSpriteLibrary>();
            AssetDatabase.CreateAsset(lib, LibraryPath);
        }

        lib.rounded28 = LoadSprite($"{SpritesDir}/UI_Rounded_28.png");
        lib.rounded24 = LoadSprite($"{SpritesDir}/UI_Rounded_24.png");
        lib.rounded16 = LoadSprite($"{SpritesDir}/UI_Rounded_16.png");
        lib.rounded12 = LoadSprite($"{SpritesDir}/UI_Rounded_12.png");
        lib.outline28 = LoadSprite($"{SpritesDir}/UI_RoundedOutline_28.png");
        lib.outline24 = LoadSprite($"{SpritesDir}/UI_RoundedOutline_24.png");
        lib.outline16 = LoadSprite($"{SpritesDir}/UI_RoundedOutline_16.png");
        lib.circle = LoadSprite($"{SpritesDir}/UI_Circle.png");
        lib.circleOutline = LoadSprite($"{SpritesDir}/UI_CircleOutline.png");
        lib.topScrim = LoadSprite($"{SpritesDir}/UI_TopScrim.png");
        lib.heroPreviewSiang = LoadSprite($"{SpritesDir}/UI_HeroPreview_Siang.png");

        lib.iconBack = LoadSprite($"{IconsDir}/icon_back.png");
        lib.iconChevronRight = LoadSprite($"{IconsDir}/icon_chevron_right.png");
        lib.iconChevronDown = LoadSprite($"{IconsDir}/icon_chevron_down.png");
        lib.iconCheck = LoadSprite($"{IconsDir}/icon_check.png");
        lib.iconClose = LoadSprite($"{IconsDir}/icon_close.png");
        lib.iconPlus = LoadSprite($"{IconsDir}/icon_plus.png");
        lib.iconMinus = LoadSprite($"{IconsDir}/icon_minus.png");
        lib.iconMore = LoadSprite($"{IconsDir}/icon_more.png");
        lib.iconHome = LoadSprite($"{IconsDir}/icon_home.png");
        lib.iconCube = LoadSprite($"{IconsDir}/icon_cube.png");
        lib.iconRain = LoadSprite($"{IconsDir}/icon_rain.png");
        lib.iconStorm = LoadSprite($"{IconsDir}/icon_storm.png");
        lib.iconSun = LoadSprite($"{IconsDir}/icon_sun.png");
        lib.iconMoon = LoadSprite($"{IconsDir}/icon_moon.png");
        lib.iconSliders = LoadSprite($"{IconsDir}/icon_sliders.png");
        lib.iconVolumeOn = LoadSprite($"{IconsDir}/icon_volume_on.png");
        lib.iconVolumeOff = LoadSprite($"{IconsDir}/icon_volume_off.png");
        lib.iconCamera = LoadSprite($"{IconsDir}/icon_camera.png");
        lib.iconRefresh = LoadSprite($"{IconsDir}/icon_refresh.png");
        lib.iconWifiOff = LoadSprite($"{IconsDir}/icon_wifi_off.png");
        lib.iconSatellite = LoadSprite($"{IconsDir}/icon_satellite.png");
        lib.iconScan = LoadSprite($"{IconsDir}/icon_scan.png");
        lib.iconDroplet = LoadSprite($"{IconsDir}/icon_droplet.png");
        lib.iconClock = LoadSprite($"{IconsDir}/icon_clock.png");

        // Buat TMP_FontAsset dari TTF DM Sans & IBM Plex Mono
        lib.dmSansRegular = EnsureTmpFontAsset($"{FontsDir}/DMSans-Regular.ttf", log);
        lib.dmSansMedium = EnsureTmpFontAsset($"{FontsDir}/DMSans-Medium.ttf", log);
        lib.dmSansSemiBold = EnsureTmpFontAsset($"{FontsDir}/DMSans-SemiBold.ttf", log);
        lib.dmSansBold = EnsureTmpFontAsset($"{FontsDir}/DMSans-Bold.ttf", log);
        lib.ibmPlexMonoRegular = EnsureTmpFontAsset($"{FontsDir}/IBMPlexMono-Regular.ttf", log);
        lib.ibmPlexMonoMedium = EnsureTmpFontAsset($"{FontsDir}/IBMPlexMono-Medium.ttf", log);
        lib.ibmPlexMonoSemiBold = EnsureTmpFontAsset($"{FontsDir}/IBMPlexMono-SemiBold.ttf", log);

        EditorUtility.SetDirty(lib);
        return lib;
    }

    private static TMP_FontAsset EnsureTmpFontAsset(string ttfPath, StringBuilder log)
    {
        string assetPath = Path.ChangeExtension(ttfPath, ".asset").Replace('\\', '/');
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (sourceFont == null)
        {
            log.AppendLine($"- PERINGATAN: Font TTF tidak ditemukan di {ttfPath}");
            return null;
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont, 48, 6, GlyphRenderMode.SDFAA, 512, 512, AtlasPopulationMode.Dynamic, true);

        if (fontAsset == null)
        {
            log.AppendLine($"- PERINGATAN: Gagal membuat TMP_FontAsset untuk {ttfPath}");
            return null;
        }

        // Pre-populate ASCII + karakter Indonesia & simbol derajat/titik tengah agar siap instan di Android
        fontAsset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,:-+/%°·()[]!?−×✓ ");

        AssetDatabase.CreateAsset(fontAsset, assetPath);
        if (fontAsset.atlasTexture != null)
        {
            fontAsset.atlasTexture.name = Path.GetFileNameWithoutExtension(ttfPath) + " Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
        }
        if (fontAsset.material != null)
        {
            fontAsset.material.name = Path.GetFileNameWithoutExtension(ttfPath) + " Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        EditorUtility.SetDirty(fontAsset);
        log.AppendLine($"- TMP_FontAsset dibuat: {assetPath}");
        return fontAsset;
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static GameObject BuildProductionUIPrefab(CurugTheme theme, CurugSpriteLibrary lib, StringBuilder log)
    {
        GameObject root = new GameObject("CurugProductionUI");
        CurugUIController ui = root.AddComponent<CurugUIController>();
        ui.theme = theme;
        ui.spriteLibrary = lib;
        ui.initialScreen = CurugScreenId.Home;

        CurugARSessionMonitor monitor = root.AddComponent<CurugARSessionMonitor>();
        CurugCaptureService capture = root.AddComponent<CurugCaptureService>();
        root.AddComponent<CurugUIAnimator>();

        ui.arSessionMonitor = monitor;
        ui.captureService = capture;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, UiPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        log.AppendLine($"- Prefab Production UI tersimpan: {UiPrefabPath}");
        return saved;
    }

    private static void InstallUIIntoScene(string scenePath, GameObject uiPrefab, bool isPreviewScene, StringBuilder log)
    {
        if (!File.Exists(scenePath) || uiPrefab == null) return;

        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // Hapus duplikat lama bila ada agar idempotent
        CurugUIController[] existing = UnityEngine.Object.FindObjectsByType<CurugUIController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < existing.Length; i++)
        {
            if (existing[i] != null) UnityEngine.Object.DestroyImmediate(existing[i].gameObject);
        }

        GameObject uiInstance = (GameObject)PrefabUtility.InstantiatePrefab(uiPrefab, scene);
        CurugUIController ctrl = uiInstance.GetComponent<CurugUIController>();
        ctrl.weatherManager = UnityEngine.Object.FindFirstObjectByType<WeatherManager>(FindObjectsInactive.Include);

        ARPlacementController arPlacement = UnityEngine.Object.FindFirstObjectByType<ARPlacementController>(FindObjectsInactive.Include);
        if (arPlacement == null && isPreviewScene)
        {
            // Pada CurugPreview.unity, pasang ARPlacementController ringan di WeatherManager agar Ruler & Orbit bekerja penuh!
            GameObject host = ctrl.weatherManager != null ? ctrl.weatherManager.gameObject : uiInstance;
            arPlacement = host.AddComponent<ARPlacementController>();
            arPlacement.targetWidthMeters = 0.6f;
        }
        if (arPlacement != null && !isPreviewScene)
        {
            // Pastikan ARAnchorManager terpasang di XR Origin agar miniatur 0.6 M terkunci pada ARAnchor stabil
            UnityEngine.XR.ARFoundation.ARAnchorManager anchorMgr =
                arPlacement.GetComponent<UnityEngine.XR.ARFoundation.ARAnchorManager>() ??
                UnityEngine.Object.FindFirstObjectByType<UnityEngine.XR.ARFoundation.ARAnchorManager>(FindObjectsInactive.Include);
            if (anchorMgr == null)
            {
                GameObject anchorHost = arPlacement.raycastManager != null ? arPlacement.raycastManager.gameObject : arPlacement.gameObject;
                anchorMgr = anchorHost.AddComponent<UnityEngine.XR.ARFoundation.ARAnchorManager>();
            }
            arPlacement.anchorManager = anchorMgr;
            EditorUtility.SetDirty(arPlacement);
        }
        ctrl.arPlacementController = arPlacement;

        CurugARSessionMonitor mon = uiInstance.GetComponent<CurugARSessionMonitor>();
        if (mon != null)
        {
            mon.placementController = arPlacement;
            mon.arSession = UnityEngine.Object.FindFirstObjectByType<UnityEngine.XR.ARFoundation.ARSession>(FindObjectsInactive.Include);
        }

        // Pastikan WeatherManager pakai Open-Meteo Live secara default
        if (ctrl.weatherManager != null)
        {
            ctrl.weatherManager.useOpenMeteoWhenNoApiKey = true;
            EditorUtility.SetDirty(ctrl.weatherManager);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine($"- CurugProductionUI dipasang ke scene: {scenePath}");
    }

    private static void ConfigureProductionAndroidSettings(StringBuilder log)
    {
        PlayerSettings.companyName = "CurugCipendokAR";
        PlayerSettings.productName = "Curug Cipendok AR";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.curugcipendok.ar");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.allowedAutorotateToPortrait = true;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = false;
        PlayerSettings.allowedAutorotateToLandscapeRight = false;

        if (PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel25)
        {
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        }

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.Android.renderOutsideSafeArea = true;

        // OpenGLES3 paling stabil untuk Google ARCore XR Plugin di perangkat Android mid-range (MinSDK 25+)
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

        log.AppendLine("- Android PlayerSettings rilis dikonfigurasi: com.curugcipendok.ar v1.0.0, Portrait, OpenGLES3, IL2CPP, ARM64, ManagedStripping=Medium, MinSDK>=25.");
    }

    private static void ConfigureAndroidARCoreXR(StringBuilder log)
    {
        XRGeneralSettingsPerBuildTarget buildTargetSettings = null;
        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out buildTargetSettings);
        if (buildTargetSettings == null)
        {
            buildTargetSettings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>("Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            if (buildTargetSettings == null)
            {
                buildTargetSettings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(buildTargetSettings, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            }
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, buildTargetSettings, true);
        }

        if (!buildTargetSettings.HasSettingsForBuildTarget(BuildTargetGroup.Android))
        {
            buildTargetSettings.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);
        }
        if (!buildTargetSettings.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))
        {
            buildTargetSettings.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);
        }

        XRGeneralSettings androidGeneral = buildTargetSettings.SettingsForBuildTarget(BuildTargetGroup.Android);
        if (androidGeneral != null)
        {
            androidGeneral.InitManagerOnStart = true;
            EditorUtility.SetDirty(androidGeneral);
        }

        XRManagerSettings androidManager = buildTargetSettings.ManagerSettingsForBuildTarget(BuildTargetGroup.Android);
        if (androidManager != null)
        {
            androidManager.automaticLoading = true;
            androidManager.automaticRunning = true;
            string arCoreTypeName = typeof(ARCoreLoader).FullName;
            if (!XRPackageMetadataStore.IsLoaderAssigned(arCoreTypeName, BuildTargetGroup.Android))
            {
                bool assigned = XRPackageMetadataStore.AssignLoader(androidManager, arCoreTypeName, BuildTargetGroup.Android);
                log.AppendLine($"- ARCoreLoader XR Plug-in Android diaktifkan: {assigned}");
            }
            else
            {
                log.AppendLine("- ARCoreLoader XR Plug-in Android: sudah aktif.");
            }
            EditorUtility.SetDirty(androidManager);
        }
        EditorUtility.SetDirty(buildTargetSettings);

        ARCoreSettings arCoreSettings = ARCoreSettings.GetOrCreateSettings();
        if (arCoreSettings != null)
        {
            // Optional agar HP dengan ARCore berjalan penuh, dan HP tanpa ARCore tetap bisa memasang & memakai Mode Simulasi 3D
            arCoreSettings.requirement = ARCoreSettings.Requirement.Optional;
            arCoreSettings.depth = ARCoreSettings.Requirement.Optional;
            EditorUtility.SetDirty(arCoreSettings);
            log.AppendLine("- ARCoreSettings dikonfigurasi: Requirement=Optional, Depth=Optional.");
        }
    }

    private static void EnsureBuildSettingsScenes(StringBuilder log)
    {
        EditorBuildSettingsScene[] scenes =
        {
            new EditorBuildSettingsScene(CurugARPrefabAndSceneSetup.ARScenePath, true),
            new EditorBuildSettingsScene(CurugARPrefabAndSceneSetup.PreviewScenePath, true)
        };
        EditorBuildSettings.scenes = scenes;
        log.AppendLine("- EditorBuildSettings diperbarui: [0] SampleScene.unity (AR), [1] CurugPreview.unity (Preview).");
    }

    public static bool BuildAndroidApk(bool showDialog)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ReleaseApkPath));

        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = new[] { CurugARPrefabAndSceneSetup.ARScenePath, CurugARPrefabAndSceneSetup.PreviewScenePath },
            locationPathName = ReleaseApkPath,
            target = BuildTarget.Android,
            options = BuildOptions.CompressWithLz4HC
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;
        bool succeeded = summary.result == BuildResult.Succeeded;

        string msg =
            $"Hasil Build Android Production APK: {summary.result}\n" +
            $"Output: {Path.GetFullPath(ReleaseApkPath)}\n" +
            $"Ukuran: {summary.totalSize / (1024f * 1024f):F2} MB\n" +
            $"Durasi: {summary.totalTime.TotalSeconds:F1} detik\n" +
            $"Errors: {summary.totalErrors} | Warnings: {summary.totalWarnings}";

        if (succeeded) Debug.Log("[CurugProductionAppBuilder] " + msg);
        else Debug.LogError("[CurugProductionAppBuilder] " + msg);

        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug Cipendok AR - Build Android APK", msg, "OK");
        }
        return succeeded;
    }

    private static int uiCaptureStep = -1;
    private static double uiNextCaptureTime;

    [MenuItem("Tools/Curug AR/10. Verify Production UI Screenshots (Play Mode)", priority = 95)]
    public static void CaptureProductionUIScreenshotsMenu()
    {
        if (!EditorApplication.isPlaying || CurugUIController.Instance == null)
        {
            EditorUtility.DisplayDialog(
                "Curug AR - UI Verification",
                "Buka Assets/Scenes/CurugPreview.unity lalu tekan Play terlebih dahulu.",
                "OK");
            return;
        }

        Directory.CreateDirectory("Docs/Screenshots/ProductionUI");
        Application.runInBackground = true;
        uiCaptureStep = 0;
        uiNextCaptureTime = Time.unscaledTime;
        EditorApplication.update -= StepCaptureUI;
        EditorApplication.update += StepCaptureUI;
    }

    private static void StepCaptureUI()
    {
        if (!EditorApplication.isPlaying || CurugUIController.Instance == null)
        {
            EditorApplication.update -= StepCaptureUI;
            uiCaptureStep = -1;
            return;
        }
        if (Time.unscaledTime < uiNextCaptureTime) return;

        CurugUIController ui = CurugUIController.Instance;
        switch (uiCaptureStep)
        {
            case 0:
                ui.AppState.ReturnHome();
                uiNextCaptureTime = Time.unscaledTime + 0.4f;
                uiCaptureStep = 1;
                break;
            case 1:
                ScreenCapture.CaptureScreenshot("Docs/Screenshots/ProductionUI/01_Home.png");
                ui.AppState.ToggleWeatherCard();
                uiNextCaptureTime = Time.unscaledTime + 0.4f;
                uiCaptureStep = 2;
                break;
            case 2:
                ScreenCapture.CaptureScreenshot("Docs/Screenshots/ProductionUI/01B_HomeWeatherExpanded.png");
                ui.AppState.CollapseHomeCards();
                ui.OpenARCameraExperience();
                uiNextCaptureTime = Time.unscaledTime + 0.6f;
                uiCaptureStep = 3;
                break;
            case 3:
                ScreenCapture.CaptureScreenshot("Docs/Screenshots/ProductionUI/02_ARCamera.png");
                ui.AppState.NavigateTo(CurugScreenId.ScaleMicroclimate);
                uiNextCaptureTime = Time.unscaledTime + 0.5f;
                uiCaptureStep = 4;
                break;
            case 4:
                ScreenCapture.CaptureScreenshot("Docs/Screenshots/ProductionUI/03_ScaleMicroclimate.png");
                ui.SetTimeManually(TimeOfDayPeriod.Malam);
                ui.SetWeatherManually(WeatherState.Badai);
                ui.AppState.NavigateTo(CurugScreenId.NightSimulation);
                uiNextCaptureTime = Time.unscaledTime + 0.8f;
                uiCaptureStep = 5;
                break;
            case 5:
                ScreenCapture.CaptureScreenshot("Docs/Screenshots/ProductionUI/04_NightSimulation.png");
                ui.AppState.NavigateTo(CurugScreenId.OfflineCache);
                uiNextCaptureTime = Time.unscaledTime + 0.4f;
                uiCaptureStep = 6;
                break;
            case 6:
                ScreenCapture.CaptureScreenshot("Docs/Screenshots/ProductionUI/05_OfflineCache.png");
                ui.ResumeAutoSatelliteAndWib();
                ui.AppState.ReturnHome();
                Debug.Log("[CurugProductionAppBuilder] Semua 6 screenshot verifikasi UI tersimpan di Docs/Screenshots/ProductionUI/.");
                EditorApplication.update -= StepCaptureUI;
                uiCaptureStep = -1;
                break;
        }
    }
}
#endif
