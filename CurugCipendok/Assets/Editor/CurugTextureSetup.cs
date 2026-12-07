#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu: Tools > Curug AR > 1. Setup Import Tekstur
/// Menyeragamkan TextureImporter seluruh tekstur air, partikel, batu, tanah, dan dedaunan
/// sesuai anggaran VRAM mobile AR (Android ASTC 6x6, Mip Maps Preserve Coverage untuk dedaunan,
/// tanpa mipmap untuk sprite partikel). Idempotent.
/// </summary>
public static class CurugTextureSetup
{
    public enum Kind
    {
        WaterAlbedo,
        WaterNormal,
        ParticleSprite,
        EnvAlbedo,
        EnvHeroAlbedo,
        EnvNormal,
        EnvHeroNormal,
        FoliageCutout
    }

    private struct Rule
    {
        public string name;
        public Kind kind;
        public Rule(string n, Kind k) { name = n; kind = k; }
    }

    private static readonly Rule[] Rules =
    {
        // Air & Partikel (Assets/Textures/Water/)
        new Rule("CurugWater_Waterfall_Albedo", Kind.WaterAlbedo),
        new Rule("CurugWater_River_Albedo",     Kind.WaterAlbedo),
        new Rule("CurugWater_Basin_Albedo",     Kind.WaterAlbedo),
        new Rule("CurugWater_Waterfall_Normal", Kind.WaterNormal),
        new Rule("CurugWater_River_Normal",     Kind.WaterNormal),
        new Rule("CurugWater_Basin_Normal",     Kind.WaterNormal),
        new Rule("CurugFX_Splash",              Kind.ParticleSprite),
        new Rule("CurugFX_Mist",                Kind.ParticleSprite),
        new Rule("CurugFX_Rain",                Kind.ParticleSprite),

        // Lingkungan hasil ekstraksi (Assets/Textures/Environment/)
        new Rule("Env_RockMoss_Albedo",         Kind.EnvHeroAlbedo),
        new Rule("Env_RockMoss_Normal",         Kind.EnvHeroNormal),
        new Rule("Env_Ground_Albedo",           Kind.EnvAlbedo),
        new Rule("Env_Ground_Normal",           Kind.EnvNormal),
        new Rule("Env_PineBark_Albedo",         Kind.EnvAlbedo),
        new Rule("Env_PineBark_Normal",         Kind.EnvNormal),
        new Rule("Env_TreeAtlas_Normal",        Kind.EnvNormal),
        new Rule("Env_PineFoliage_Normal",      Kind.EnvNormal),
        new Rule("Env_TreeAtlas_Albedo",        Kind.FoliageCutout),
        new Rule("Env_Fern_Albedo",             Kind.FoliageCutout),
        new Rule("Env_Grass_Albedo",            Kind.FoliageCutout),
        new Rule("Env_PineFoliage_Albedo",      Kind.FoliageCutout),
        new Rule("Env_Leaf_Albedo",             Kind.FoliageCutout),
    };

    [MenuItem("Tools/Curug AR/1. Setup Import Tekstur", priority = 10)]
    public static void RunMenu()
    {
        Run(true);
    }

    public static void Run(bool showDialog)
    {
        int configured = 0;
        List<string> missing = new List<string>();
        double estVramMB = 0.0;

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (Rule r in Rules)
            {
                string path = FindTexturePath(r.name);
                if (string.IsNullOrEmpty(path))
                {
                    missing.Add(r.name);
                    continue;
                }

                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                if (ApplySettings(imp, r.kind))
                {
                    imp.SaveAndReimport();
                }
                configured++;

                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex != null)
                {
                    int maxSz = (r.kind == Kind.EnvHeroAlbedo || r.kind == Kind.EnvHeroNormal) ? 2048 : 1024;
                    int w = Mathf.Min(tex.width, maxSz);
                    int h = Mathf.Min(tex.height, maxSz);
                    double mipMul = r.kind == Kind.ParticleSprite ? 1.0 : 1.3333;
                    // ASTC 6x6 = 16 byte per blok 6x6 piksel (~3,56 bpp)
                    estVramMB += (w * (double)h * (16.0 / 36.0) * mipMul) / (1024.0 * 1024.0);
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.Refresh();
        }

        string msg = $"{configured}/{Rules.Length} tekstur berhasil dikonfigurasi.\n" +
                     $"Estimasi VRAM Android (ASTC 6x6): ~{estVramMB:F2} MB (anggaran <= 48 MB).";
        if (missing.Count > 0)
        {
            msg += "\n\nTekstur tidak ditemukan:\n- " + string.Join("\n- ", missing);
        }

        Debug.Log("[CurugTextureSetup] " + msg);
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug AR — Setup Import Tekstur", msg, "OK");
        }
    }

    private static string FindTexturePath(string textureName)
    {
        string[] guids = AssetDatabase.FindAssets($"{textureName} t:Texture2D", new[] { "Assets/Textures" });
        foreach (string guid in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(p) == textureName)
                return p;
        }
        return null;
    }

    private static bool ApplySettings(TextureImporter imp, Kind kind)
    {
        bool isNormal = kind == Kind.WaterNormal || kind == Kind.EnvNormal || kind == Kind.EnvHeroNormal;
        bool isParticle = kind == Kind.ParticleSprite;
        bool isFoliage = kind == Kind.FoliageCutout;
        bool isHero = kind == Kind.EnvHeroAlbedo || kind == Kind.EnvHeroNormal;

        TextureImporterType wantType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        bool wantSRGB = !isNormal;
        TextureWrapMode wantWrap = isParticle ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        bool wantMip = !isParticle;
        bool wantPreserve = isFoliage;
        int wantAniso = isParticle ? 1 : (isFoliage || kind == Kind.WaterAlbedo || kind == Kind.WaterNormal ? 4 : 6);
        bool wantAlphaTrans = !isNormal && (kind == Kind.WaterAlbedo || isParticle || isFoliage);
        int maxSize = isHero ? 2048 : 1024;

        TextureImporterPlatformSettings android = imp.GetPlatformTextureSettings("Android");
        bool dirty =
            imp.textureType != wantType ||
            imp.sRGBTexture != wantSRGB ||
            imp.wrapMode != wantWrap ||
            imp.mipmapEnabled != wantMip ||
            imp.mipMapsPreserveCoverage != wantPreserve ||
            !Mathf.Approximately(imp.alphaTestReferenceValue, 0.5f) ||
            imp.filterMode != FilterMode.Bilinear ||
            imp.anisoLevel != wantAniso ||
            imp.alphaIsTransparency != wantAlphaTrans ||
            imp.maxTextureSize != maxSize ||
            imp.textureCompression != TextureImporterCompression.Compressed ||
            !android.overridden ||
            android.maxTextureSize != maxSize ||
            android.format != TextureImporterFormat.ASTC_6x6 ||
            android.textureCompression != TextureImporterCompression.Compressed;

        if (!dirty) return false;

        imp.textureType = wantType;
        imp.sRGBTexture = wantSRGB;
        imp.wrapMode = wantWrap;
        imp.mipmapEnabled = wantMip;
        imp.mipMapsPreserveCoverage = wantPreserve;
        imp.alphaTestReferenceValue = 0.5f;
        imp.filterMode = FilterMode.Bilinear;
        imp.anisoLevel = wantAniso;
        imp.alphaIsTransparency = wantAlphaTrans;
        imp.maxTextureSize = maxSize;
        imp.textureCompression = TextureImporterCompression.Compressed;

        android.overridden = true;
        android.maxTextureSize = maxSize;
        android.format = TextureImporterFormat.ASTC_6x6;
        android.textureCompression = TextureImporterCompression.Compressed;
        imp.SetPlatformTextureSettings(android);
        return true;
    }
}
#endif
