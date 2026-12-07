#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Menu: Tools > Curug AR > 2. Setup Material Air (Tier A & Tier B) + Fix UV Waterfall
///
/// 1. Membuat salinan mesh air terjun (Assets/Meshes/CurugWaterfall_UVFixed.asset) dari GLB asli
///    (tanpa mengubah GLB) dengan UV arc-length sepanjang jatuh vertikal 84,5 m agar tekstur mengalir mulus.
/// 2. Membuat/memperbarui material Tier A fallback (M_Waterfall_Lit, M_River_Lit, M_Basin_Lit) dengan URP/Lit
///    dan tiling berbasis dimensi fisik mesh.
/// 3. Membuat/memperbarui material Tier B (M_Waterfall, M_River, M_Basin) dengan shader kustom Curug/WaterSurface.
/// 4. Menyediakan menu revert cepat ke Tier A apabila diperlukan.
/// Idempotent dan aman dijalankan berkali-kali.
/// </summary>
public static class CurugWaterMaterialSetup
{
    public const string WaterMaterialFolder = "Assets/Materials/Water";
    public const string MeshFolder = "Assets/Meshes";
    public const string FixedWaterfallMeshPath = "Assets/Meshes/CurugWaterfall_UVFixed.asset";
    public const string GlbAssetPath = "Assets/curug baked.glb";

    private const string CustomWaterShader = "Curug/WaterSurface";
    private const string LitShader = "Universal Render Pipeline/Lit";
    private const string ParticleUnlitShader = "Universal Render Pipeline/Particles/Unlit";

    // Tiling berbasis dimensi fisik mesh dari hasil audit Fase 0 / 4.1:
    // waterfall: lebar 7.56m, panjang lengkung ~97m -> (2, 8)
    // river:     |dP/dU|=14.14m, |dP/dV|=276.84m    -> (3, 18)
    // basin:     |dP/dU|=37.48m, |dP/dV|=37.92m     -> (4, 4)
    private static readonly Vector2 WaterfallTiling = new Vector2(2f, 8f);
    private static readonly Vector2 RiverTiling     = new Vector2(3f, 18f);
    private static readonly Vector2 BasinTiling     = new Vector2(4f, 4f);

    [MenuItem("Tools/Curug AR/2. Setup Material Air (Tier A & B) + Fix UV", priority = 20)]
    public static void RunMenu()
    {
        Run(true, true);
    }

    [MenuItem("Tools/Curug AR/2b. Pakai Material Air Tier A (URP Lit Fallback)", priority = 21)]
    public static void RevertToTierAMenu()
    {
        Run(true, false);
    }

    public static void Run(bool showDialog, bool useTierBForPrimary)
    {
        EnsureFolder(WaterMaterialFolder);
        EnsureFolder(MeshFolder);

        // 1. Buat / perbarui salinan mesh waterfall dengan UV arc-length bersih
        Mesh fixedWaterfall = BuildFixedWaterfallMesh();

        // 2. Pastikan tekstur air/FX sudah dikonfigurasi dengan benar
        CurugTextureSetup.Run(false);

        // 3. Buat material Tier A fallback (*_Lit) — selalu tersedia
        MakeLitWater("M_Waterfall_Lit", "CurugWater_Waterfall_Albedo", "CurugWater_Waterfall_Normal", 0.75f, 0.9f, WaterfallTiling);
        MakeLitWater("M_River_Lit",     "CurugWater_River_Albedo",     "CurugWater_River_Normal",     0.90f, 1.0f, RiverTiling);
        MakeLitWater("M_Basin_Lit",     "CurugWater_Basin_Albedo",     "CurugWater_Basin_Normal",     0.85f, 1.0f, BasinTiling);

        // 4. Material utama (M_Waterfall, M_River, M_Basin): Tier B (Curug/WaterSurface) atau Tier A fallback
        Shader tierBShader = Shader.Find(CustomWaterShader);
        bool actuallyTierB = useTierBForPrimary && tierBShader != null;

        if (actuallyTierB)
        {
            MakeCustomWater("M_Waterfall", "CurugWater_Waterfall_Albedo", "CurugWater_Waterfall_Normal",
                WaterfallTiling, normalStr: 1.15f, smoothness: 0.72f, layer2Scale: 1.65f, layer2Speed: -0.75f,
                fresnelPow: 2.8f, fresnelAlpha: 0.18f, reflStr: 0.50f,
                deepColor: new Color(0.68f, 0.86f, 0.94f, 1f),
                foamColor: new Color(0.98f, 0.99f, 1.0f, 1f),
                foamStrength: 1.35f, foamThreshold: 0.30f, edgeFade: 0.16f, waveAmp: 0.0f);

            MakeCustomWater("M_River", "CurugWater_River_Albedo", "CurugWater_River_Normal",
                RiverTiling, normalStr: 1.30f, smoothness: 0.93f, layer2Scale: 1.75f, layer2Speed: -0.60f,
                fresnelPow: 3.2f, fresnelAlpha: 0.36f, reflStr: 0.85f,
                deepColor: new Color(0.04f, 0.28f, 0.34f, 1f),
                foamColor: new Color(0.94f, 0.98f, 1.0f, 1f),
                foamStrength: 0.75f, foamThreshold: 0.45f, edgeFade: 0.0f, waveAmp: 0.0f);

            MakeCustomWater("M_Basin", "CurugWater_Basin_Albedo", "CurugWater_Basin_Normal",
                BasinTiling, normalStr: 1.20f, smoothness: 0.91f, layer2Scale: 1.65f, layer2Speed: 0.50f,
                fresnelPow: 3.0f, fresnelAlpha: 0.34f, reflStr: 0.85f,
                deepColor: new Color(0.03f, 0.24f, 0.30f, 1f),
                foamColor: new Color(0.95f, 0.99f, 1.0f, 1f),
                foamStrength: 0.85f, foamThreshold: 0.42f, edgeFade: 0.0f, waveAmp: 0.0f);
        }
        else
        {
            if (useTierBForPrimary && tierBShader == null)
            {
                Debug.LogWarning($"[CurugWaterMaterialSetup] Shader '{CustomWaterShader}' tidak ditemukan / gagal compile. Fallback otomatis ke Tier A (URP/Lit).");
            }
            MakeLitWater("M_Waterfall", "CurugWater_Waterfall_Albedo", "CurugWater_Waterfall_Normal", 0.75f, 0.9f, WaterfallTiling);
            MakeLitWater("M_River",     "CurugWater_River_Albedo",     "CurugWater_River_Normal",     0.90f, 1.0f, RiverTiling);
            MakeLitWater("M_Basin",     "CurugWater_Basin_Albedo",     "CurugWater_Basin_Normal",     0.85f, 1.0f, BasinTiling);
        }

        // 5. Material partikel (Splash, Mist, Rain)
        MakeParticleMaterial("M_WaterfallSplash", "CurugFX_Splash");
        MakeParticleMaterial("M_WaterfallMist",   "CurugFX_Mist");
        MakeParticleMaterial("M_Rain",            "CurugFX_Rain");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string tierLabel = actuallyTierB ? "Tier B (Curug/WaterSurface)" : "Tier A (URP/Lit Fallback)";
        string meshMsg = fixedWaterfall != null
            ? $"Mesh UV air terjun diperbarui: {FixedWaterfallMeshPath}"
            : "PERINGATAN: Mesh Plane.004 tidak ditemukan di GLB.";

        string msg = $"Material air utama disetel ke: {tierLabel}\nFallback *_Lit tetap disimpan di {WaterMaterialFolder}.\n{meshMsg}";
        Debug.Log("[CurugWaterMaterialSetup] " + msg);
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug AR — Setup Material Air", msg, "OK");
        }
    }

    /// <summary>
    /// Menyalin mesh waterfall (Plane.004) dari curug baked.glb tanpa mengubah GLB,
    /// lalu menghitung ulang koordinat UV.y berbasis panjang lengkung (arc-length) dari puncak ke dasar
    /// agar seluruh bidang jatuh vertikal 84,5 m memiliki kepadatan tekstur merata dan dapat di-scroll.
    /// </summary>
    public static Mesh BuildFixedWaterfallMesh()
    {
        Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(GlbAssetPath);
        Mesh sourceMesh = null;

        // Cari melalui node "waterfall" di prefab GLB
        GameObject glbRoot = AssetDatabase.LoadAssetAtPath<GameObject>(GlbAssetPath);
        if (glbRoot != null)
        {
            Transform wf = FindChildByName(glbRoot.transform, "waterfall");
            if (wf != null)
            {
                MeshFilter mf = wf.GetComponent<MeshFilter>();
                if (mf != null) sourceMesh = mf.sharedMesh;
            }
        }

        if (sourceMesh == null)
        {
            foreach (Object o in subAssets)
            {
                if (o is Mesh m && m.name == "Plane.004")
                {
                    sourceMesh = m;
                    break;
                }
            }
        }

        if (sourceMesh == null)
        {
            Debug.LogWarning("[CurugWaterMaterialSetup] Tidak menemukan mesh 'waterfall' (Plane.004) di " + GlbAssetPath);
            return null;
        }

        Mesh copy = Object.Instantiate(sourceMesh);
        copy.name = "CurugWaterfall_UVFixed";

        Vector3[] verts = copy.vertices;
        Vector2[] uvs = copy.uv;
        if (uvs == null || uvs.Length != verts.Length)
        {
            uvs = new Vector2[verts.Length];
        }

        // Pisahkan kolom kiri (U < 0.5) dan kolom kanan (U >= 0.5) berdasarkan X lokal
        float midX = 0f;
        for (int i = 0; i < verts.Length; i++) midX += verts[i].x;
        midX /= Mathf.Max(1, verts.Length);

        List<int> leftCol = new List<int>();
        List<int> rightCol = new List<int>();
        for (int i = 0; i < verts.Length; i++)
        {
            if (verts[i].x < midX) leftCol.Add(i);
            else rightCol.Add(i);
        }

        AssignArcLengthColumn(verts, uvs, leftCol, 0f);
        AssignArcLengthColumn(verts, uvs, rightCol, 1f);

        copy.uv = uvs;
        copy.RecalculateNormals();
        copy.RecalculateTangents();
        copy.RecalculateBounds();

        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(FixedWaterfallMeshPath);
        if (existing != null)
        {
            EditorUtility.CopySerialized(copy, existing);
            Object.DestroyImmediate(copy);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        AssetDatabase.CreateAsset(copy, FixedWaterfallMeshPath);
        return copy;
    }

    private static void AssignArcLengthColumn(Vector3[] verts, Vector2[] uvs, List<int> indices, float uVal)
    {
        if (indices.Count == 0) return;

        // Urutkan dari puncak (Y tertinggi, lalu Z paling negatif untuk bibir atas) ke dasar (Y terendah)
        indices.Sort((a, b) =>
        {
            int cmpY = verts[b].y.CompareTo(verts[a].y);
            if (Mathf.Abs(verts[b].y - verts[a].y) > 0.2f) return cmpY;
            return verts[a].z.CompareTo(verts[b].z);
        });

        float[] cumLen = new float[indices.Count];
        cumLen[0] = 0f;
        for (int i = 1; i < indices.Count; i++)
        {
            cumLen[i] = cumLen[i - 1] + Vector3.Distance(verts[indices[i - 1]], verts[indices[i]]);
        }

        float total = Mathf.Max(0.001f, cumLen[indices.Count - 1]);
        for (int i = 0; i < indices.Count; i++)
        {
            // V = 1 di puncak, V = 0 di dasar -> arah jatuh = V menurun (scrollSpeed.y > 0)
            float v = 1f - (cumLen[i] / total);
            uvs[indices[i]] = new Vector2(uVal, v);
        }
    }

    private static void MakeCustomWater(
        string matName, string albedoName, string normalName,
        Vector2 tiling, float normalStr, float smoothness,
        float layer2Scale, float layer2Speed,
        float fresnelPow, float fresnelAlpha, float reflStr,
        Color deepColor, Color foamColor,
        float foamStrength, float foamThreshold, float edgeFade, float waveAmp)
    {
        Material m = GetOrCreateMaterial(matName, CustomWaterShader);
        if (m == null) return;

        Texture2D albedo = LoadTexture(albedoName);
        Texture2D normal = LoadTexture(normalName);

        if (albedo != null) m.SetTexture("_BaseMap", albedo);
        m.SetTextureScale("_BaseMap", tiling);
        m.SetTextureOffset("_BaseMap", Vector2.zero);
        m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_DeepColor")) m.SetColor("_DeepColor", deepColor);
        if (m.HasProperty("_FoamColor")) m.SetColor("_FoamColor", foamColor);

        if (normal != null) m.SetTexture("_BumpMap", normal);
        m.SetVector("_FlowOffset", Vector4.zero);
        SetFloat(m, "_NormalStrength", normalStr);
        SetFloat(m, "_Smoothness", smoothness);
        SetFloat(m, "_Layer2Scale", layer2Scale);
        SetFloat(m, "_Layer2Speed", layer2Speed);
        SetFloat(m, "_FresnelPower", fresnelPow);
        SetFloat(m, "_FresnelAlpha", fresnelAlpha);
        SetFloat(m, "_ReflectionStrength", reflStr);
        SetFloat(m, "_FoamStrength", foamStrength);
        SetFloat(m, "_FoamThreshold", foamThreshold);
        SetFloat(m, "_EdgeFade", edgeFade);
        SetFloat(m, "_WaveAmp", waveAmp);
        m.renderQueue = (int)RenderQueue.Transparent;

        EditorUtility.SetDirty(m);
    }

    private static void MakeLitWater(
        string matName, string albedoName, string normalName,
        float smoothness, float bumpScale, Vector2 tiling)
    {
        Material m = GetOrCreateMaterial(matName, LitShader);
        if (m == null) return;

        Texture2D albedo = LoadTexture(albedoName);
        Texture2D normal = LoadTexture(normalName);

        if (albedo != null) m.SetTexture("_BaseMap", albedo);
        m.SetTextureScale("_BaseMap", tiling);
        m.SetTextureOffset("_BaseMap", Vector2.zero);
        m.SetColor("_BaseColor", Color.white);

        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.SetTextureScale("_BumpMap", tiling);
            SetFloat(m, "_BumpScale", bumpScale);
            m.EnableKeyword("_NORMALMAP");
        }

        SetFloat(m, "_Smoothness", smoothness);
        SetFloat(m, "_Metallic", 0f);
        SetFloat(m, "_ReceiveShadows", 0f);
        m.EnableKeyword("_RECEIVE_SHADOWS_OFF");

        SetFloat(m, "_Surface", 1f);
        SetFloat(m, "_Blend", 0f);
        SetFloat(m, "_SrcBlend", (float)BlendMode.SrcAlpha);
        SetFloat(m, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        SetFloat(m, "_SrcBlendAlpha", (float)BlendMode.One);
        SetFloat(m, "_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        SetFloat(m, "_ZWrite", 0f);
        SetFloat(m, "_Cull", 0f);
        SetFloat(m, "_CastShadows", 0f);

        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHATEST_ON");
        m.SetShaderPassEnabled("ShadowCaster", false);
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;

        EditorUtility.SetDirty(m);
    }

    private static void MakeParticleMaterial(string matName, string texName)
    {
        Material m = GetOrCreateMaterial(matName, ParticleUnlitShader);
        if (m == null) return;

        Texture2D tex = LoadTexture(texName);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        SetFloat(m, "_SoftParticlesEnabled", 0f);
        SetFloat(m, "_CameraFadingEnabled", 0f);
        SetFloat(m, "_Surface", 1f);
        SetFloat(m, "_Blend", 0f);
        SetFloat(m, "_SrcBlend", (float)BlendMode.SrcAlpha);
        SetFloat(m, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        SetFloat(m, "_SrcBlendAlpha", (float)BlendMode.One);
        SetFloat(m, "_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        SetFloat(m, "_ZWrite", 0f);
        SetFloat(m, "_Cull", 2f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHATEST_ON");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;

        EditorUtility.SetDirty(m);
    }

    private static Material GetOrCreateMaterial(string matName, string shaderName)
    {
        Shader sh = Shader.Find(shaderName);
        if (sh == null)
        {
            Debug.LogError($"[CurugWaterMaterialSetup] Shader '{shaderName}' tidak ditemukan.");
            return null;
        }

        string path = $"{WaterMaterialFolder}/{matName}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        else if (m.shader != sh)
        {
            m.shader = sh;
        }
        return m;
    }

    private static Texture2D LoadTexture(string name)
    {
        string[] guids = AssetDatabase.FindAssets($"{name} t:Texture2D", new[] { "Assets/Textures" });
        foreach (string g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileNameWithoutExtension(p) == name)
                return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        return null;
    }

    private static void SetFloat(Material m, string prop, float v)
    {
        if (m.HasProperty(prop)) m.SetFloat(prop, v);
    }

    private static Transform FindChildByName(Transform root, string targetName)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == targetName) return t;
        }
        return null;
    }

    private static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath)) return;
        string[] parts = assetPath.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
#endif
