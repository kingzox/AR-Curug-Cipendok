#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARCore;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARCore;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

/// <summary>
/// Menyiapkan project Curug Cipendok untuk Unity as a Library (UaaL) ke Android Kotlin Compose:
/// 1. Memperbaiki AR Background Renderer & shader "Unlit/ARCoreBackground" di AlwaysIncludedShaders
/// 2. Menonaktifkan overlay uGUI lama (CurugProductionUI) & debug panel OnGUI pada SampleScene
/// 3. Memasang GameObject "CurugNativeBridge" lengkap dengan ARSessionMonitor & CaptureService
/// 4. Mengekspor Google Android Gradle Project (unityLibrary) ke ../UnityExport
/// </summary>
public static class CurugUaaLExporter
{
    private const string ARScenePath = "Assets/Scenes/SampleScene.unity";
    private const string ExportDirectory = "D:/joki/curug cipendok-20261107T160458Z-1-001/UnityExport";
    private const string MobileRendererPath = "Assets/Settings/Mobile_Renderer.asset";
    private const string PcRendererPath = "Assets/Settings/PC_Renderer.asset";
    private const string ARCoreBackgroundShaderPath = "Packages/com.unity.xr.arcore/Assets/Shaders/ARCoreBackground.shader";

    [MenuItem("Tools/Curug AR/11. Prepare Scene & Settings for UaaL", priority = 110)]
    public static void PrepareForUaaLMenu()
    {
        PrepareForUaaL(showDialog: false);
    }

    [MenuItem("Tools/Curug AR/12. Prepare & Export UaaL (unityLibrary)", priority = 120)]
    public static void PrepareAndExportUaaLMenu()
    {
        PrepareAndExportUaaL(showDialog: false);
    }

    /// <summary>Entry point untuk CLI -executeMethod CurugUaaLExporter.PrepareAndExportUaaLBatch.</summary>
    public static void PrepareAndExportUaaLBatch()
    {
        bool ok = PrepareAndExportUaaL(showDialog: false);
        if (!ok)
        {
            EditorApplication.Exit(1);
        }
    }

    public static bool PrepareForUaaL(bool showDialog)
    {
        StringBuilder log = new StringBuilder();
        log.AppendLine("[CurugUaaLExporter] Memulai persiapan UaaL & perbaikan kamera AR...");

        CurugMobileARSettingsSetup.Run(false);
        EnsureARCoreShaderIncluded(log);
        EnsureARBackgroundFeatureOnRenderer(MobileRendererPath, log);
        EnsureARBackgroundFeatureOnRenderer(PcRendererPath, log);
        ConfigureUaaLAndroidSettings(log);
        ConfigureAndroidARCoreLoader(log);
        ConfigureARSceneForNativeShell(log);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ARScenePath, true)
        };
        log.AppendLine($"- EditorBuildSettings: hanya {ARScenePath} yang aktif untuk UaaL.");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(log.ToString());
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug AR - Prepare UaaL", log.ToString(), "OK");
        }
        return true;
    }

    public static bool PrepareAndExportUaaL(bool showDialog)
    {
        PrepareForUaaL(showDialog: false);

        string parentDir = Path.GetDirectoryName(ExportDirectory);
        if (!string.IsNullOrEmpty(parentDir))
        {
            Directory.CreateDirectory(parentDir);
        }

        EditorUserBuildSettings.exportAsGoogleAndroidProject = true;
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = new[] { ARScenePath },
            locationPathName = ExportDirectory,
            target = BuildTarget.Android,
            options = BuildOptions.CompressWithLz4HC
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;
        bool succeeded = summary.result == BuildResult.Succeeded;

        string msg =
            $"Hasil Export Unity as a Library (unityLibrary): {summary.result}\n" +
            $"Output: {Path.GetFullPath(ExportDirectory)}\n" +
            $"Durasi: {summary.totalTime.TotalSeconds:F1} detik\n" +
            $"Errors: {summary.totalErrors} | Warnings: {summary.totalWarnings}";

        if (succeeded)
        {
            Debug.Log("[CurugUaaLExporter] " + msg);
        }
        else
        {
            Debug.LogError("[CurugUaaLExporter] " + msg);
        }

        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug AR - Export UaaL", msg, "OK");
        }
        return succeeded;
    }

    private static void EnsureARCoreShaderIncluded(StringBuilder log)
    {
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ARCoreBackgroundShaderPath);
        if (shader == null)
        {
            shader = Shader.Find("Unlit/ARCoreBackground");
        }

        if (shader == null)
        {
            Debug.LogWarning("[CurugUaaLExporter] Shader Unlit/ARCoreBackground tidak ditemukan!");
            log.AppendLine("- PERINGATAN: Shader Unlit/ARCoreBackground tidak ditemukan.");
            return;
        }

        UnityEngine.Object[] gsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (gsAssets == null || gsAssets.Length == 0) return;

        SerializedObject so = new SerializedObject(gsAssets[0]);
        SerializedProperty alwaysIncluded = so.FindProperty("m_AlwaysIncludedShaders");
        if (alwaysIncluded == null || !alwaysIncluded.isArray) return;

        for (int i = 0; i < alwaysIncluded.arraySize; i++)
        {
            if (alwaysIncluded.GetArrayElementAtIndex(i).objectReferenceValue == shader)
            {
                log.AppendLine("- GraphicsSettings.AlwaysIncludedShaders: Unlit/ARCoreBackground sudah terdaftar.");
                return;
            }
        }

        int insertIndex = alwaysIncluded.arraySize;
        alwaysIncluded.InsertArrayElementAtIndex(insertIndex);
        alwaysIncluded.GetArrayElementAtIndex(insertIndex).objectReferenceValue = shader;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(gsAssets[0]);
        AssetDatabase.SaveAssets();
        log.AppendLine("- GraphicsSettings.AlwaysIncludedShaders: menambahkan Unlit/ARCoreBackground.");
    }

    private static void EnsureARBackgroundFeatureOnRenderer(string rendererAssetPath, StringBuilder log)
    {
        UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererAssetPath);
        if (rendererData == null)
        {
            log.AppendLine($"- Catatan: {rendererAssetPath} tidak ditemukan (dilewati).");
            return;
        }

        SerializedObject so = new SerializedObject(rendererData);
        SerializedProperty featuresProp = so.FindProperty("m_RendererFeatures");
        SerializedProperty featureMapProp = so.FindProperty("m_RendererFeatureMap");
        if (featuresProp == null || !featuresProp.isArray) return;

        ARBackgroundRendererFeature existing = null;
        for (int i = 0; i < featuresProp.arraySize; i++)
        {
            ARBackgroundRendererFeature feat = featuresProp.GetArrayElementAtIndex(i).objectReferenceValue as ARBackgroundRendererFeature;
            if (feat != null)
            {
                existing = feat;
                break;
            }
        }

        if (existing != null)
        {
            if (!existing.isActive)
            {
                existing.SetActive(true);
                EditorUtility.SetDirty(existing);
                EditorUtility.SetDirty(rendererData);
                log.AppendLine($"- {rendererAssetPath}: mengaktifkan ARBackgroundRendererFeature.");
            }
            else
            {
                log.AppendLine($"- {rendererAssetPath}: ARBackgroundRendererFeature sudah aktif.");
            }
            return;
        }

        ARBackgroundRendererFeature arFeature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
        arFeature.name = "ARBackgroundRendererFeature";
        arFeature.SetActive(true);
        AssetDatabase.AddObjectToAsset(arFeature, rendererData);
        AssetDatabase.SaveAssets();

        int idx = featuresProp.arraySize;
        featuresProp.InsertArrayElementAtIndex(idx);
        featuresProp.GetArrayElementAtIndex(idx).objectReferenceValue = arFeature;

        if (featureMapProp != null && featureMapProp.isArray &&
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(arFeature, out _, out long localId))
        {
            int mIdx = featureMapProp.arraySize;
            featureMapProp.InsertArrayElementAtIndex(mIdx);
            featureMapProp.GetArrayElementAtIndex(mIdx).longValue = localId;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        rendererData.SetDirty();
        EditorUtility.SetDirty(rendererData);
        log.AppendLine($"- {rendererAssetPath}: menambahkan ARBackgroundRendererFeature baru.");
    }

    private static void ConfigureUaaLAndroidSettings(StringBuilder log)
    {
        PlayerSettings.companyName = "CurugCipendok";
        PlayerSettings.productName = "Curug Cipendok AR";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.curugcipendok.app");

        if (PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel26)
        {
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        }

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Minimal);
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.colorSpace = ColorSpace.Linear;

        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

        EditorUserBuildSettings.exportAsGoogleAndroidProject = true;

        log.AppendLine("- Android UaaL PlayerSettings: com.curugcipendok.app, MinSDK>=26, IL2CPP, ARM64, OpenGLES3, Stripping=Minimal, ExportAsGoogleAndroidProject=true.");
    }

    private static void ConfigureAndroidARCoreLoader(StringBuilder log)
    {
        XRGeneralSettingsPerBuildTarget buildTargetSettings = null;
        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out buildTargetSettings);
        if (buildTargetSettings == null)
        {
            buildTargetSettings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>("Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            if (buildTargetSettings != null)
            {
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, buildTargetSettings, true);
            }
        }

        if (buildTargetSettings != null)
        {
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
                    XRPackageMetadataStore.AssignLoader(androidManager, arCoreTypeName, BuildTargetGroup.Android);
                }
                EditorUtility.SetDirty(androidManager);
            }
            EditorUtility.SetDirty(buildTargetSettings);
        }

        ARCoreSettings arCoreSettings = ARCoreSettings.GetOrCreateSettings();
        if (arCoreSettings != null)
        {
            arCoreSettings.requirement = ARCoreSettings.Requirement.Optional;
            arCoreSettings.depth = ARCoreSettings.Requirement.Optional;
            EditorUtility.SetDirty(arCoreSettings);
        }

        log.AppendLine("- XR Management & ARCoreSettings diverifikasi (ARCoreLoader aktif, Requirement=Optional).");
    }

    private static void ConfigureARSceneForNativeShell(StringBuilder log)
    {
        if (!File.Exists(ARScenePath))
        {
            Debug.LogError($"[CurugUaaLExporter] Scene tidak ditemukan: {ARScenePath}");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(ARScenePath, OpenSceneMode.Single);

        // 1. Pastikan AR Camera memakai CameraBackgroundRenderingMode.BeforeOpaques + SolidColor + renderer default
        ARCameraManager arCamMgr = UnityEngine.Object.FindFirstObjectByType<ARCameraManager>(FindObjectsInactive.Include);
        ARCameraBackground arCamBg = null;
        if (arCamMgr != null)
        {
            arCamMgr.requestedBackgroundRenderingMode = CameraBackgroundRenderingMode.BeforeOpaques;
            // Mulai dalam keadaan nonaktif di scene agar ARCore tidak memicu izin kamera sebelum pengguna membuka Kamera AR
            arCamMgr.enabled = false;
            EditorUtility.SetDirty(arCamMgr);

            arCamBg = arCamMgr.GetComponent<ARCameraBackground>();
            if (arCamBg == null)
            {
                arCamBg = arCamMgr.gameObject.AddComponent<ARCameraBackground>();
            }
            arCamBg.enabled = false;
            arCamBg.useCustomMaterial = false;
            EditorUtility.SetDirty(arCamBg);

            UnityEngine.InputSystem.XR.TrackedPoseDriver tpd = arCamMgr.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            if (tpd != null)
            {
                tpd.enabled = false;
                EditorUtility.SetDirty(tpd);
            }

            Camera cam = arCamMgr.GetComponent<Camera>();
            if (cam != null)
            {
                cam.enabled = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = CurugNativeBridge.FallbackBackgroundColor;
                cam.allowMSAA = false;
                cam.allowHDR = false;
                EditorUtility.SetDirty(cam);
            }

            UniversalAdditionalCameraData camData = arCamMgr.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null)
            {
                camData.renderPostProcessing = false;
                camData.SetRenderer(-1);
                EditorUtility.SetDirty(camData);
            }

            log.AppendLine($"- AR Camera ({arCamMgr.gameObject.name}): BeforeOpaques, ARCameraBackground aktif, SolidColor putih fallback, MSAA/HDR/PostProcess off.");
        }
        else
        {
            log.AppendLine("- PERINGATAN: ARCameraManager tidak ditemukan di SampleScene.");
        }

        // 2. Hapus objek bloat/nonaktif (curug baked.glb mentah 827MB, CurugProductionUI, legacy camera/volume)
        //    agar tidak ikut terbundle ke sharedassets0.assets saat export UaaL
        foreach (GameObject rootGo in scene.GetRootGameObjects())
        {
            if (rootGo == null) continue;
            string assetPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(rootGo);
            bool isRawGlb = rootGo.name == "curug baked" || assetPath == CurugMobileMeshOptimizer.GlbAssetPath;
            bool isLegacyUi = rootGo.GetComponentInChildren<CurugUIController>(true) != null;
            bool isDisabledLegacyCam = !rootGo.activeSelf && rootGo.name == "Main Camera" && rootGo.GetComponent<ARCameraManager>() == null;
            bool isDisabledVolume = !rootGo.activeSelf && rootGo.name == "Global Volume";

            if (isRawGlb || isLegacyUi || isDisabledLegacyCam || isDisabledVolume)
            {
                string removedName = rootGo.name;
                UnityEngine.Object.DestroyImmediate(rootGo);
                log.AppendLine($"- Menghapus root bloat dari SampleScene: {removedName}");
            }
        }

        CurugWeatherDebugPanel[] debugPanels = UnityEngine.Object.FindObjectsByType<CurugWeatherDebugPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < debugPanels.Length; i++)
        {
            if (debugPanels[i] != null && debugPanels[i].enabled)
            {
                debugPanels[i].enabled = false;
                EditorUtility.SetDirty(debugPanels[i]);
                log.AppendLine($"- Menonaktifkan CurugWeatherDebugPanel pada {debugPanels[i].gameObject.name}");
            }
        }

        // 3. Buat / perbarui GameObject CurugNativeBridge
        CurugNativeBridge bridge = UnityEngine.Object.FindFirstObjectByType<CurugNativeBridge>(FindObjectsInactive.Include);
        GameObject bridgeGo = bridge != null ? bridge.gameObject : GameObject.Find(nameof(CurugNativeBridge));
        if (bridgeGo == null)
        {
            bridgeGo = new GameObject(nameof(CurugNativeBridge));
        }
        bridgeGo.SetActive(true);
        if (bridge == null)
        {
            bridge = bridgeGo.GetComponent<CurugNativeBridge>() ?? bridgeGo.AddComponent<CurugNativeBridge>();
        }

        WeatherManager wm = UnityEngine.Object.FindFirstObjectByType<WeatherManager>(FindObjectsInactive.Include);
        ARPlacementController placement = UnityEngine.Object.FindFirstObjectByType<ARPlacementController>(FindObjectsInactive.Include);
        ARSession session = UnityEngine.Object.FindFirstObjectByType<ARSession>(FindObjectsInactive.Include);
        ARPlaneManager planeMgr = UnityEngine.Object.FindFirstObjectByType<ARPlaneManager>(FindObjectsInactive.Include);

        if (session != null)
        {
            // Jangan auto-start ARSession atau meluncurkan InstallActivity saat app dibuka di Home 2D
            session.attemptUpdate = false;
            session.enabled = false;
            EditorUtility.SetDirty(session);
        }
        if (planeMgr != null)
        {
            planeMgr.enabled = false;
            EditorUtility.SetDirty(planeMgr);
        }

        if (wm != null)
        {
            wm.useOpenMeteoWhenNoApiKey = true;
            EditorUtility.SetDirty(wm);
        }
        if (placement != null)
        {
            if (placement.curugPrefab == null)
            {
                placement.curugPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CurugARPrefabAndSceneSetup.CurugARPrefabPath);
            }
            placement.allowFreeRotation = true;
            placement.InputEnabled = true;
            EditorUtility.SetDirty(placement);
        }

        CurugARSessionMonitor monitor = bridgeGo.GetComponent<CurugARSessionMonitor>() ?? bridgeGo.AddComponent<CurugARSessionMonitor>();
        monitor.arSession = session;
        monitor.placementController = placement;
        EditorUtility.SetDirty(monitor);

        CurugCaptureService capture = bridgeGo.GetComponent<CurugCaptureService>() ?? bridgeGo.AddComponent<CurugCaptureService>();
        EditorUtility.SetDirty(capture);

        bridge.weatherManager = wm;
        bridge.arPlacementController = placement;
        bridge.arSessionMonitor = monitor;
        bridge.captureService = capture;
        bridge.arSession = session;
        bridge.arCameraManager = arCamMgr;
        bridge.arCameraBackground = arCamBg;
        EditorUtility.SetDirty(bridge);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("- CurugNativeBridge terpasang dan SampleScene.unity tersimpan.");
    }
}
#endif
