#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Menu: Tools > Curug AR > 4. Setup Pengaturan URP & Mobile AR
///
/// Mengonfigurasi Mobile_RPAsset, Mobile_Renderer (termasuk ARBackgroundRendererFeature),
/// SampleSceneProfile (nonaktifkan efek post-processing berat di AR), PlayerSettings Android
/// (Linear, IL2CPP, ARM64, Internet Access = Require, Input Handling = Both), dan Lighting scene aktif.
/// Idempotent dan mencatat tabel perubahan nilai lama -> baru di Console.
/// </summary>
public static class CurugMobileARSettingsSetup
{
    private const string MobileRpPath = "Assets/Settings/Mobile_RPAsset.asset";
    private const string PcRpPath = "Assets/Settings/PC_RPAsset.asset";
    private const string MobileRendererPath = "Assets/Settings/Mobile_Renderer.asset";
    private const string SampleProfilePath = "Assets/Settings/SampleSceneProfile.asset";

    [MenuItem("Tools/Curug AR/4. Setup Pengaturan URP & Mobile AR", priority = 40)]
    public static void RunMenu()
    {
        Run(true);
    }

    public static void Run(bool showDialog)
    {
        StringBuilder log = new StringBuilder();
        log.AppendLine("[CurugMobileARSettingsSetup] Perubahan Pengaturan Fase 5:");

        ConfigureMobileURPAsset(log);
        ConfigureMobileRenderer(log);
        ConfigureVolumeProfile(log);
        ConfigureAndroidPlayerSettings(log);
        ConfigureActiveSceneLighting(log);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(log.ToString());
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug AR — Setup URP & Mobile AR", log.ToString(), "OK");
        }
    }

    private static void ConfigureMobileURPAsset(StringBuilder log)
    {
        UniversalRenderPipelineAsset rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobileRpPath);
        if (rp == null)
        {
            log.AppendLine($"- PERINGATAN: {MobileRpPath} tidak ditemukan.");
            return;
        }

        SerializedObject so = new SerializedObject(rp);

        SetInt(so, "m_RequireDepthTexture", 0, "Mobile_RPAsset.RequireDepthTexture", log);
        SetInt(so, "m_RequireOpaqueTexture", 0, "Mobile_RPAsset.RequireOpaqueTexture", log);
        SetInt(so, "m_UseSRPBatcher", 1, "Mobile_RPAsset.UseSRPBatcher", log);
        SetInt(so, "m_SupportsHDR", 0, "Mobile_RPAsset.SupportsHDR", log);
        SetInt(so, "m_MSAA", 1, "Mobile_RPAsset.MSAA (Off - ARCore GLES3)", log);
        SetFloat(so, "m_RenderScale", 1.0f, "Mobile_RPAsset.RenderScale", log);
        SetInt(so, "m_MainLightShadowsSupported", 1, "Mobile_RPAsset.MainLightShadows", log);
        SetInt(so, "m_MainLightShadowmapResolution", 1024, "Mobile_RPAsset.MainLightShadowRes", log);
        // Skala miniatur AR 0,6 m: ShadowDistance rapat 4,5 m + bias kecil agar batu, tebing, & pohon punya bayangan tajam!
        SetFloat(so, "m_ShadowDistance", 4.5f, "Mobile_RPAsset.ShadowDistance (m)", log);
        SetFloat(so, "m_ShadowDepthBias", 0.25f, "Mobile_RPAsset.ShadowDepthBias", log);
        SetFloat(so, "m_ShadowNormalBias", 0.35f, "Mobile_RPAsset.ShadowNormalBias", log);
        SetInt(so, "m_ShadowCascadeCount", 1, "Mobile_RPAsset.ShadowCascades", log);
        SetInt(so, "m_SoftShadowsSupported", 0, "Mobile_RPAsset.SoftShadows", log);
        SetInt(so, "m_AdditionalLightsRenderingMode", (int)LightRenderingMode.PerVertex, "Mobile_RPAsset.AdditionalLightsMode (PerVertex)", log);
        SetInt(so, "m_AdditionalLightsPerObjectLimit", 1, "Mobile_RPAsset.AdditionalLightsLimit", log);

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rp);

        // Juga perketat shadow bias pada PC_RPAsset agar pratinjau Unity Editor menampilkan bayangan batu & pohon tajam
        UniversalRenderPipelineAsset pcRp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PcRpPath);
        if (pcRp != null)
        {
            SerializedObject pcSo = new SerializedObject(pcRp);
            SetFloat(pcSo, "m_ShadowDistance", 6.0f, "PC_RPAsset.ShadowDistance (m)", log);
            SetFloat(pcSo, "m_ShadowDepthBias", 0.20f, "PC_RPAsset.ShadowDepthBias", log);
            SetFloat(pcSo, "m_ShadowNormalBias", 0.30f, "PC_RPAsset.ShadowNormalBias", log);
            pcSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pcRp);
        }
    }

    private static void ConfigureMobileRenderer(StringBuilder log)
    {
        UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(MobileRendererPath);
        if (rendererData == null)
        {
            log.AppendLine($"- PERINGATAN: {MobileRendererPath} tidak ditemukan.");
            return;
        }

        // 1. Cek apakah ARBackgroundRendererFeature sudah ada, sekaligus buang feature berat tidak terpakai (mis. SSAO)
        bool hasArBg = false;
        SerializedObject so = new SerializedObject(rendererData);
        SerializedProperty featuresProp = so.FindProperty("m_RendererFeatures");
        SerializedProperty featureMapProp = so.FindProperty("m_RendererFeatureMap");

        if (featuresProp != null && featuresProp.isArray)
        {
            for (int i = featuresProp.arraySize - 1; i >= 0; i--)
            {
                Object featObj = featuresProp.GetArrayElementAtIndex(i).objectReferenceValue;
                if (featObj is ARBackgroundRendererFeature)
                {
                    hasArBg = true;
                    continue;
                }

                // Hapus feature SSAO atau null jika ada di Mobile_Renderer
                if (featObj == null || featObj.GetType().Name.Contains("ScreenSpaceAmbientOcclusion"))
                {
                    string removedName = featObj != null ? featObj.name : "null";
                    featuresProp.DeleteArrayElementAtIndex(i);
                    if (featureMapProp != null && featureMapProp.isArray && i < featureMapProp.arraySize)
                        featureMapProp.DeleteArrayElementAtIndex(i);
                    if (featObj != null) Object.DestroyImmediate(featObj, true);
                    log.AppendLine($"- Mobile_Renderer: menghapus feature tidak dipakai '{removedName}'");
                }
            }

            if (!hasArBg)
            {
                ARBackgroundRendererFeature arFeature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
                arFeature.name = "ARBackgroundRendererFeature";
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

                log.AppendLine("- Mobile_Renderer.RendererFeatures: [] -> [ARBackgroundRendererFeature]");
            }
            else
            {
                log.AppendLine("- Mobile_Renderer.RendererFeatures: ARBackgroundRendererFeature sudah terpasang");
            }
        }

        // Pastikan Forward Rendering (0) & shadow transparent off
        SetInt(so, "m_RenderingMode", 0, "Mobile_Renderer.RenderingMode (Forward)", log);
        SetInt(so, "m_ShadowTransparentReceive", 0, "Mobile_Renderer.ShadowTransparentReceive", log);

        so.ApplyModifiedPropertiesWithoutUndo();
        rendererData.SetDirty();
        EditorUtility.SetDirty(rendererData);
    }

    private static void ConfigureVolumeProfile(StringBuilder log)
    {
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SampleProfilePath);
        if (profile == null) return;

        int disabledCount = 0;
        for (int i = 0; i < profile.components.Count; i++)
        {
            VolumeComponent comp = profile.components[i];
            if (comp == null) continue;
            if (comp.active)
            {
                comp.active = false;
                EditorUtility.SetDirty(comp);
                disabledCount++;
                log.AppendLine($"- SampleSceneProfile.{comp.name}: active 1 -> 0 (hindari post-process pada feed kamera AR)");
            }
        }

        if (disabledCount > 0)
        {
            EditorUtility.SetDirty(profile);
        }
    }

    private static void ConfigureAndroidPlayerSettings(StringBuilder log)
    {
        if (PlayerSettings.colorSpace != ColorSpace.Linear)
        {
            log.AppendLine($"- ColorSpace: {PlayerSettings.colorSpace} -> Linear");
            PlayerSettings.colorSpace = ColorSpace.Linear;
        }

        if (!PlayerSettings.Android.forceInternetPermission)
        {
            log.AppendLine("- Android.forceInternetPermission: Auto (false) -> Require (true)");
            PlayerSettings.Android.forceInternetPermission = true;
        }

        ScriptingImplementation curBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
        if (curBackend != ScriptingImplementation.IL2CPP)
        {
            log.AppendLine($"- Android.ScriptingBackend: {curBackend} -> IL2CPP");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        }

        if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
        {
            log.AppendLine($"- Android.TargetArchitectures: {PlayerSettings.Android.targetArchitectures} -> ARM64");
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        }

        // Pastikan activeInputHandler = Both (2) untuk kompatibilitas Input.touchCount ARPlacementController
        SerializedObject ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        SetInt(ps, "activeInputHandler", 2, "PlayerSettings.ActiveInputHandler (Both)", log);
        ps.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void ConfigureActiveSceneLighting(StringBuilder log)
    {
        // Cari Directional Light untuk RenderSettings.sun agar auto-find CurugWeatherVisuals bekerja saat spawn
        Light sun = RenderSettings.sun;
        if (sun == null)
        {
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (Light l in lights)
            {
                if (l.type == LightType.Directional)
                {
                    RenderSettings.sun = l;
                    log.AppendLine($"- RenderSettings.sun: null -> {l.name}");
                    break;
                }
            }
        }

        // Trilight GI kontras hangat-dingin: sisi teduh ngarai berbayang kebiruan-hijau dalam, bukan abu-abu datar (0 biaya GPU)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.24f, 0.34f, 0.42f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.14f, 0.20f, 0.15f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.05f, 0.07f, 0.05f, 1f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.defaultReflectionResolution = 128;

        if (RenderSettings.sun != null)
        {
            RenderSettings.sun.transform.rotation = Quaternion.Euler(34f, -58f, 0f);
            RenderSettings.sun.shadows = LightShadows.Soft;
            RenderSettings.sun.shadowStrength = 0.86f;
            RenderSettings.sun.shadowBias = 0.015f;
            RenderSettings.sun.shadowNormalBias = 0.12f;
            RenderSettings.sun.intensity = 1.85f;
            RenderSettings.sun.color = new Color(1.0f, 0.94f, 0.82f, 1f);
            EditorUtility.SetDirty(RenderSettings.sun);
        }

        // Matikan Realtime GI & Baked GI (model AR di-spawn saat runtime)
        Lightmapping.realtimeGI = false;
        Lightmapping.bakedGI = false;
    }

    private static void SetInt(SerializedObject so, string propName, int targetVal, string label, StringBuilder log)
    {
        SerializedProperty p = so.FindProperty(propName);
        if (p == null) return;
        int oldVal = p.propertyType == SerializedPropertyType.Boolean ? (p.boolValue ? 1 : 0) : p.intValue;
        if (oldVal != targetVal)
        {
            if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = targetVal != 0;
            else p.intValue = targetVal;
            log.AppendLine($"- {label}: {oldVal} -> {targetVal}");
        }
    }

    private static void SetFloat(SerializedObject so, string propName, float targetVal, string label, StringBuilder log)
    {
        SerializedProperty p = so.FindProperty(propName);
        if (p == null) return;
        if (!Mathf.Approximately(p.floatValue, targetVal))
        {
            log.AppendLine($"- {label}: {p.floatValue} -> {targetVal}");
            p.floatValue = targetVal;
        }
    }
}
#endif
