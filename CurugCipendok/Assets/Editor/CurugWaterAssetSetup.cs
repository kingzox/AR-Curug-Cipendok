#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Menu: Tools > Curug AR > Setup Water Assets
///
/// 1. Mengatur Import Settings semua tekstur CurugWater_* dan CurugFX_*
///    (Repeat untuk air, Normal Map untuk *_Normal, Clamp untuk partikel, kompresi ASTC untuk Android).
/// 2. Membuat material URP di Assets/Materials/Water:
///    M_Waterfall, M_River, M_Basin (Lit, Transparent, normal map)
///    M_WaterfallSplash, M_WaterfallMist, M_Rain (Particles/Unlit, Transparent)
///
/// Script ini harus berada di folder bernama "Editor" (mis. Assets/Editor/).
/// Tekstur boleh ditaruh di folder mana saja di dalam Assets.
/// </summary>
public static class CurugWaterAssetSetup
{
    private const string MaterialFolder = "Assets/Materials/Water";
    private const string LitShader = "Universal Render Pipeline/Lit";
    private const string ParticleUnlitShader = "Universal Render Pipeline/Particles/Unlit";

    [MenuItem("Tools/Curug AR/Setup Water Assets")]
    public static void Run()
    {
        List<string> missing = new List<string>();

        // ---------- 1. Import settings ----------
        string[] waterAlbedo =
        {
            "CurugWater_Waterfall_Albedo", "CurugWater_River_Albedo", "CurugWater_Basin_Albedo"
        };
        string[] waterNormal =
        {
            "CurugWater_Waterfall_Normal", "CurugWater_River_Normal", "CurugWater_Basin_Normal"
        };
        string[] fxTextures =
        {
            "CurugFX_Splash", "CurugFX_Mist", "CurugFX_Rain"
        };

        foreach (string n in waterAlbedo) ConfigureTexture(n, TexKind.WaterAlbedo, missing);
        foreach (string n in waterNormal) ConfigureTexture(n, TexKind.WaterNormal, missing);
        foreach (string n in fxTextures) ConfigureTexture(n, TexKind.Particle, missing);

        // ---------- 2. Material ----------
        EnsureFolder(MaterialFolder);

        int created = 0;
        created += MakeWaterMaterial("M_Waterfall", "CurugWater_Waterfall_Albedo", "CurugWater_Waterfall_Normal", 0.75f, 0.9f) ? 1 : 0;
        created += MakeWaterMaterial("M_River", "CurugWater_River_Albedo", "CurugWater_River_Normal", 0.9f, 1.0f) ? 1 : 0;
        created += MakeWaterMaterial("M_Basin", "CurugWater_Basin_Albedo", "CurugWater_Basin_Normal", 0.85f, 1.0f) ? 1 : 0;

        created += MakeParticleMaterial("M_WaterfallSplash", "CurugFX_Splash") ? 1 : 0;
        created += MakeParticleMaterial("M_WaterfallMist", "CurugFX_Mist") ? 1 : 0;
        created += MakeParticleMaterial("M_Rain", "CurugFX_Rain") ? 1 : 0;

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Object folder = AssetDatabase.LoadAssetAtPath<Object>(MaterialFolder);
        if (folder != null) EditorGUIUtility.PingObject(folder);

        string msg = $"{created} material dibuat/diperbarui di {MaterialFolder}.";
        if (missing.Count > 0)
        {
            msg += "\n\nTekstur yang TIDAK ditemukan di Project (copy dulu ke folder Assets):\n- " + string.Join("\n- ", missing);
        }
        msg += "\n\nLangkah berikutnya: drag M_Waterfall / M_River / M_Basin ke mesh air di prefab, " +
               "M_WaterfallSplash & M_WaterfallMist ke CurugWaterFX, M_Rain ke CurugRainSystem.";

        EditorUtility.DisplayDialog("Curug AR - Setup Water Assets", msg, "OK");
        Debug.Log("[CurugWaterAssetSetup] " + msg);
    }

    // ------------------------------------------------------------------ tekstur

    private enum TexKind { WaterAlbedo, WaterNormal, Particle }

    private static string FindTexturePath(string textureName)
    {
        string[] guids = AssetDatabase.FindAssets(textureName + " t:Texture2D");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == textureName)
            {
                return path;
            }
        }
        return null;
    }

    private static void ConfigureTexture(string textureName, TexKind kind, List<string> missing)
    {
        string path = FindTexturePath(textureName);
        if (path == null)
        {
            missing.Add(textureName);
            return;
        }

        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;

        switch (kind)
        {
            case TexKind.WaterAlbedo:
                imp.textureType = TextureImporterType.Default;
                imp.sRGBTexture = true;
                imp.alphaSource = TextureImporterAlphaSource.FromInput;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.mipmapEnabled = true;
                imp.anisoLevel = 4;
                break;

            case TexKind.WaterNormal:
                imp.textureType = TextureImporterType.NormalMap;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.mipmapEnabled = true;
                imp.anisoLevel = 4;
                break;

            case TexKind.Particle:
                imp.textureType = TextureImporterType.Default;
                imp.sRGBTexture = true;
                imp.alphaSource = TextureImporterAlphaSource.FromInput;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.mipmapEnabled = false; // cegah bleeding antar sel sprite sheet
                break;
        }

        imp.filterMode = FilterMode.Bilinear;
        imp.maxTextureSize = 1024;
        imp.textureCompression = TextureImporterCompression.Compressed;

        // Android: ASTC 6x6 (ukuran kecil, kualitas bagus untuk GPU modern)
        TextureImporterPlatformSettings android = imp.GetPlatformTextureSettings("Android");
        android.name = "Android";
        android.overridden = true;
        android.maxTextureSize = 1024;
        android.format = TextureImporterFormat.ASTC_6x6;
        android.textureCompression = TextureImporterCompression.Compressed;
        imp.SetPlatformTextureSettings(android);

        imp.SaveAndReimport();
    }

    // ------------------------------------------------------------------ material

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    private static Material GetOrCreateMaterial(string materialName, string shaderName)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null)
        {
            Debug.LogError($"[CurugWaterAssetSetup] Shader '{shaderName}' tidak ditemukan. Pastikan project memakai URP.");
            return null;
        }

        string path = $"{MaterialFolder}/{materialName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }
        return mat;
    }

    private static Texture2D LoadTexture(string textureName)
    {
        string path = FindTexturePath(textureName);
        return path == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static void SetFloat(Material m, string prop, float value)
    {
        if (m.HasProperty(prop)) m.SetFloat(prop, value);
    }

    // Setara memilih Surface Type = Transparent, Blending = Alpha di Inspector URP
    private static void MakeTransparent(Material m, bool doubleSided)
    {
        SetFloat(m, "_Surface", 1f);
        SetFloat(m, "_Blend", 0f);
        SetFloat(m, "_SrcBlend", (float)BlendMode.SrcAlpha);
        SetFloat(m, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        SetFloat(m, "_SrcBlendAlpha", (float)BlendMode.One);
        SetFloat(m, "_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        SetFloat(m, "_ZWrite", 0f);
        SetFloat(m, "_Cull", doubleSided ? 0f : 2f);

        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHATEST_ON");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetShaderPassEnabled("ShadowCaster", false);
        m.SetShaderPassEnabled("DepthOnly", false);
    }

    private static bool MakeWaterMaterial(string materialName, string albedoName, string normalName,
                                          float smoothness, float bumpScale)
    {
        Material m = GetOrCreateMaterial(materialName, LitShader);
        if (m == null) return false;

        Texture2D albedo = LoadTexture(albedoName);
        Texture2D normal = LoadTexture(normalName);

        if (albedo != null) m.SetTexture("_BaseMap", albedo);
        m.SetColor("_BaseColor", Color.white);

        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            SetFloat(m, "_BumpScale", bumpScale);
            m.EnableKeyword("_NORMALMAP");
        }

        SetFloat(m, "_Smoothness", smoothness);
        SetFloat(m, "_Metallic", 0f);

        MakeTransparent(m, true);

        EditorUtility.SetDirty(m);
        return true;
    }

    private static bool MakeParticleMaterial(string materialName, string textureName)
    {
        Material m = GetOrCreateMaterial(materialName, ParticleUnlitShader);
        if (m == null) return false;

        Texture2D tex = LoadTexture(textureName);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);

        SetFloat(m, "_SoftParticlesEnabled", 0f);
        SetFloat(m, "_CameraFadingEnabled", 0f);

        MakeTransparent(m, true);

        EditorUtility.SetDirty(m);
        return true;
    }
}
#endif
