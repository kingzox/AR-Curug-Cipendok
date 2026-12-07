#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Menu: Tools > Curug AR > 3. Setup Material Lingkungan (Batu, Tanah, Vegetasi)
///
/// Membuat / memperbarui 8 material URP terpadu di Assets/Materials/Environment/ memakai
/// tekstur hasil ekstraksi terkompresi ASTC 6x6 (menggantikan material glTFast 8K mentah),
/// menggabungkan material duplikat, mengonversi dedaunan ke Alpha Clipping (dan shader
/// Curug/VegetationSway bila tersedia), serta memperbaiki material rusak/magenta di Assets/.
/// Idempotent.
/// </summary>
public static class CurugEnvironmentMaterialSetup
{
    public const string EnvMaterialFolder = "Assets/Materials/Environment";

    private const string LitShader = "Universal Render Pipeline/Lit";
    private const string VegSwayShader = "Curug/VegetationSway";
    private const string NaturalTerrainShader = "Curug/NaturalTerrain";
    private const string NaturalRockShader = "Curug/NaturalRock";

    [MenuItem("Tools/Curug AR/3. Setup Material Lingkungan (Batu, Tanah, Vegetasi)", priority = 30)]
    public static void RunMenu()
    {
        Run(true, true);
    }

    [MenuItem("Tools/Curug AR/3b. Fallback Vegetasi ke URP Lit (Tanpa Sway)", priority = 31)]
    public static void RunNoSwayMenu()
    {
        Run(true, false);
    }

    public static void Run(bool showDialog, bool useVegetationSway)
    {
        EnsureFolder(EnvMaterialFolder);
        CurugTextureSetup.Run(false);

        int repaired = RepairBrokenProjectMaterials();

        // 1. Tanah & Lembah: dual-scale anti-tiling + Canyon Depth AO + Micro Cavity AO
        MakeNaturalTerrain("M_Env_Ground", "Env_Ground_Albedo", "Env_Ground_Normal",
            tiling: new Vector2(10f, 10f), smoothness: 0.14f, bumpScale: 1.65f);

        // 2. Batu & Tebing: Contact AO bawah batu + Cavity AO celah + lumut sisi atas (kompatibel CurugSurfaceWetness)
        MakeNaturalRock("M_Env_RockMoss", "Env_RockMoss_Albedo", "Env_RockMoss_Normal",
            tiling: Vector2.one, smoothness: 0.20f, bumpScale: 1.60f,
            baseTint: new Color(1.06f, 1.03f, 0.97f, 1f));

        // 3. Batang Pohon (gabungan branches + branches.001 + batang pinus)
        MakeOpaqueLit("M_Env_PineBark", "Env_PineBark_Albedo", "Env_PineBark_Normal",
            tiling: new Vector2(1f, 2f), smoothness: 0.14f, bumpScale: 1.25f,
            baseTint: new Color(0.88f, 0.82f, 0.76f, 1f));

        // 4. Dedaunan Cutout (Alpha Clipping + Cull Off; memakai Curug/VegetationSway dengan Root-to-Crown Contact AO)
        bool swayAvailable = useVegetationSway && Shader.Find(VegSwayShader) != null;
        if (useVegetationSway && !swayAvailable)
        {
            Debug.LogWarning($"[CurugEnvironmentMaterialSetup] Shader '{VegSwayShader}' tidak ditemukan. Fallback ke URP/Lit Alpha Clip.");
        }

        // Pohon latar (terrain - trees): kontras 3D kuat (upNormalBlend rendah) + pangkal gelap ber-AO
        MakeFoliage("M_Env_TreeAtlas", "Env_TreeAtlas_Albedo", "Env_TreeAtlas_Normal",
            swayAvailable, cutoff: 0.48f, smoothness: 0.14f, swayAmount: 0.25f, swayHeight: 18f, swayFreq: 1.3f, maskMode: 1f,
            baseTint: new Color(0.74f, 0.90f, 0.62f, 1f), upNormalBlend: 0.28f, translucency: 0.28f, greenBoost: 0.52f, baseAO: 0.66f);

        // Pakis (terrain - ferns): pangkal rimbun gelap, ujung daun cerah terkena sinar
        MakeFoliage("M_Env_Fern", "Env_Fern_Albedo", null,
            swayAvailable, cutoff: 0.45f, smoothness: 0.16f, swayAmount: 0.18f, swayHeight: 3f, swayFreq: 2.0f, maskMode: 1f,
            baseTint: new Color(0.70f, 0.88f, 0.56f, 1f), upNormalBlend: 0.30f, translucency: 0.26f, greenBoost: 0.12f, baseAO: 0.64f);

        // Rumput (terrain - grass): pangkal menyatu dengan bayangan tanah
        MakeFoliage("M_Env_Grass", "Env_Grass_Albedo", null,
            swayAvailable, cutoff: 0.42f, smoothness: 0.14f, swayAmount: 0.20f, swayHeight: 1.5f, swayFreq: 2.4f, maskMode: 1f,
            baseTint: new Color(0.68f, 0.84f, 0.54f, 1f), upNormalBlend: 0.35f, translucency: 0.22f, greenBoost: 0.14f, baseAO: 0.68f);

        // Dedaunan Pine Hero: tetap tersedia sebagai aset bersih
        MakeFoliage("M_Env_PineFoliage", "Env_PineFoliage_Albedo", "Env_PineFoliage_Normal",
            swayAvailable, cutoff: 0.45f, smoothness: 0.16f, swayAmount: 0.12f, swayHeight: 12f, swayFreq: 1.2f, maskMode: 0f,
            baseTint: new Color(0.68f, 0.86f, 0.58f, 1f), upNormalBlend: 0.28f, translucency: 0.24f, greenBoost: 0.35f, baseAO: 0.60f);

        // Daun / jarum pinus (gabungan leaf, leaf.dead, leaf.dead.001)
        MakeFoliage("M_Env_Leaf", "Env_Leaf_Albedo", null,
            swayAvailable, cutoff: 0.45f, smoothness: 0.16f, swayAmount: 0.15f, swayHeight: 5f, swayFreq: 2.1f, maskMode: 1f,
            baseTint: new Color(0.72f, 0.88f, 0.60f, 1f), upNormalBlend: 0.30f, translucency: 0.26f, greenBoost: 0.22f, baseAO: 0.60f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string vegMode = swayAvailable ? "Curug/VegetationSway (P2)" : "URP/Lit Alpha Clip (Tanpa Sway)";
        string msg = $"8 material lingkungan dibuat/diperbarui di {EnvMaterialFolder}.\n" +
                     $"Mode vegetasi: {vegMode}.\n" +
                     $"Material rusak/magenta diperbaiki di Assets/: {repaired}.";
        Debug.Log("[CurugEnvironmentMaterialSetup] " + msg);
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug AR — Setup Material Lingkungan", msg, "OK");
        }
    }

    /// <summary>
    /// Memindai semua material di Assets/ dan memperbaiki material yang shadernya null atau InternalErrorShader.
    /// </summary>
    private static int RepairBrokenProjectMaterials()
    {
        Shader lit = Shader.Find(LitShader);
        if (lit == null) return 0;

        int count = 0;
        string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
        foreach (string g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) continue;

            if (m.shader == null || m.shader.name.Contains("InternalErrorShader") || !m.shader.isSupported)
            {
                m.shader = lit;
                EditorUtility.SetDirty(m);
                Debug.Log($"[CurugEnvironmentMaterialSetup] Memperbaiki material rusak/magenta: {p} -> {LitShader}");
                count++;
            }
        }
        return count;
    }

    private static void MakeNaturalTerrain(
        string matName, string albedoName, string normalName,
        Vector2 tiling, float smoothness, float bumpScale)
    {
        Shader custom = Shader.Find(NaturalTerrainShader);
        if (custom == null)
        {
            MakeOpaqueLit(matName, albedoName, normalName, tiling, smoothness, bumpScale);
            return;
        }

        Material m = GetOrCreateMaterial(matName, NaturalTerrainShader);
        if (m == null) return;

        Texture2D albedo = LoadEnvTexture(albedoName);
        Texture2D normal = LoadEnvTexture(normalName);

        if (albedo != null) m.SetTexture("_BaseMap", albedo);
        m.SetTextureScale("_BaseMap", tiling);
        m.SetTextureOffset("_BaseMap", Vector2.zero);
        m.SetColor("_BaseColor", new Color(0.95f, 1.0f, 0.90f, 1f));
        if (normal != null) m.SetTexture("_BumpMap", normal);
        SetFloat(m, "_BumpScale", bumpScale);
        SetFloat(m, "_Smoothness", smoothness);
        SetFloat(m, "_DetailScale", 2.63f);
        SetFloat(m, "_SlopeBlend", 0.68f);
        SetFloat(m, "_ValleyAO", 0.58f);
        SetFloat(m, "_CavityAO", 0.48f);
        if (m.HasProperty("_SlopeMossColor")) m.SetColor("_SlopeMossColor", new Color(0.64f, 0.88f, 0.50f, 1f));
        if (m.HasProperty("_CliffRockColor")) m.SetColor("_CliffRockColor", new Color(0.50f, 0.48f, 0.44f, 1f));
        m.renderQueue = (int)RenderQueue.Geometry;

        EditorUtility.SetDirty(m);
    }

    private static void MakeNaturalRock(
        string matName, string albedoName, string normalName,
        Vector2 tiling, float smoothness, float bumpScale, Color baseTint)
    {
        Shader custom = Shader.Find(NaturalRockShader);
        if (custom == null)
        {
            MakeOpaqueLit(matName, albedoName, normalName, tiling, smoothness, bumpScale, baseTint);
            return;
        }

        Material m = GetOrCreateMaterial(matName, NaturalRockShader);
        if (m == null) return;

        Texture2D albedo = LoadEnvTexture(albedoName);
        Texture2D normal = LoadEnvTexture(normalName);

        if (albedo != null) m.SetTexture("_BaseMap", albedo);
        m.SetTextureScale("_BaseMap", tiling);
        m.SetTextureOffset("_BaseMap", Vector2.zero);
        m.SetColor("_BaseColor", baseTint);
        if (normal != null) m.SetTexture("_BumpMap", normal);
        SetFloat(m, "_BumpScale", bumpScale);
        SetFloat(m, "_Smoothness", smoothness);
        SetFloat(m, "_ContactAO", 0.68f);
        SetFloat(m, "_CavityAO", 0.55f);
        SetFloat(m, "_MossAmount", 0.34f);
        if (m.HasProperty("_MossColor")) m.SetColor("_MossColor", new Color(0.24f, 0.38f, 0.16f, 1f));
        m.renderQueue = (int)RenderQueue.Geometry;

        EditorUtility.SetDirty(m);
    }

    private static void MakeOpaqueLit(
        string matName, string albedoName, string normalName,
        Vector2 tiling, float smoothness, float bumpScale,
        Color? baseTint = null)
    {
        Material m = GetOrCreateMaterial(matName, LitShader);
        if (m == null) return;

        Texture2D albedo = LoadEnvTexture(albedoName);
        Texture2D normal = !string.IsNullOrEmpty(normalName) ? LoadEnvTexture(normalName) : null;

        if (albedo != null) m.SetTexture("_BaseMap", albedo);
        m.SetTextureScale("_BaseMap", tiling);
        m.SetTextureOffset("_BaseMap", Vector2.zero);
        m.SetColor("_BaseColor", baseTint ?? Color.white);

        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.SetTextureScale("_BumpMap", tiling);
            SetFloat(m, "_BumpScale", bumpScale);
            m.EnableKeyword("_NORMALMAP");
        }
        else
        {
            m.SetTexture("_BumpMap", null);
            m.DisableKeyword("_NORMALMAP");
        }

        SetFloat(m, "_Metallic", 0f);
        SetFloat(m, "_Smoothness", smoothness);
        SetFloat(m, "_Surface", 0f);
        SetFloat(m, "_AlphaClip", 0f);
        SetFloat(m, "_Cull", 2f); // Back-face culling aktif untuk batu/tanah
        SetFloat(m, "_ZWrite", 1f);
        m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHATEST_ON");
        m.SetOverrideTag("RenderType", "Opaque");
        m.renderQueue = (int)RenderQueue.Geometry;

        EditorUtility.SetDirty(m);
    }

    private static void MakeFoliage(
        string matName, string albedoName, string normalName,
        bool useSway, float cutoff, float smoothness,
        float swayAmount, float swayHeight, float swayFreq, float maskMode,
        Color? baseTint = null,
        float upNormalBlend = 0.30f, float translucency = 0.26f, float greenBoost = 0f, float baseAO = 0.62f)
    {
        string shaderName = useSway ? VegSwayShader : LitShader;
        Material m = GetOrCreateMaterial(matName, shaderName);
        if (m == null) return;

        Texture2D albedo = LoadEnvTexture(albedoName);
        Texture2D normal = !string.IsNullOrEmpty(normalName) ? LoadEnvTexture(normalName) : null;

        if (albedo != null) m.SetTexture("_BaseMap", albedo);
        m.SetTextureScale("_BaseMap", Vector2.one);
        m.SetTextureOffset("_BaseMap", Vector2.zero);
        m.SetColor("_BaseColor", baseTint ?? Color.white);

        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            SetFloat(m, "_BumpScale", 1.0f);
            if (!useSway) m.EnableKeyword("_NORMALMAP");
        }
        else
        {
            m.SetTexture("_BumpMap", null);
            if (!useSway) m.DisableKeyword("_NORMALMAP");
        }

        SetFloat(m, "_Cutoff", cutoff);
        SetFloat(m, "_Smoothness", smoothness);

        if (useSway)
        {
            SetFloat(m, "_UpNormalBlend", upNormalBlend);
            SetFloat(m, "_Translucency", translucency);
            SetFloat(m, "_GreenBoost", greenBoost);
            SetFloat(m, "_BaseAO", baseAO);
            SetFloat(m, "_SwayAmount", swayAmount);
            SetFloat(m, "_SwayHeight", swayHeight);
            SetFloat(m, "_SwayFrequency", swayFreq);
            SetFloat(m, "_SwayMaskMode", maskMode);
            m.renderQueue = (int)RenderQueue.AlphaTest;
        }
        else
        {
            SetFloat(m, "_Metallic", 0f);
            SetFloat(m, "_Surface", 0f);
            SetFloat(m, "_AlphaClip", 1f);
            SetFloat(m, "_Cull", 0f); // Render Face Both
            SetFloat(m, "_ZWrite", 1f);
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)RenderQueue.AlphaTest;
        }

        EditorUtility.SetDirty(m);
    }

    private static Material GetOrCreateMaterial(string matName, string shaderName)
    {
        Shader sh = Shader.Find(shaderName);
        if (sh == null)
        {
            Debug.LogError($"[CurugEnvironmentMaterialSetup] Shader '{shaderName}' tidak ditemukan.");
            return null;
        }

        string path = $"{EnvMaterialFolder}/{matName}.mat";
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

    private static Texture2D LoadEnvTexture(string name)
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
