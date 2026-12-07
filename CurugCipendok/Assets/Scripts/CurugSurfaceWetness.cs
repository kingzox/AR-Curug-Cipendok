using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mengatur efek permukaan basah (batu, tebing, tanah) saat cuaca berubah:
///   Cerah   = 0.00 (kering)
///   Gerimis = 0.55 (agak basah: lebih gelap & lebih mengilap)
///   Badai   = 1.00 (basah penuh)
/// Mendukung URP/Lit (_BaseColor, _Smoothness) dan fallback glTFast (baseColorFactor, roughnessFactor).
/// Semua material instance dan nilai asli di-cache saat Init; 0 alokasi per frame di Update.
/// </summary>
public class CurugSurfaceWetness : MonoBehaviour
{
    [Header("Target Renderer")]
    [Tooltip("Kosongkan untuk auto-deteksi renderer batu/tebing/tanah di bawah objek ini.")]
    public Renderer[] targetRenderers;

    [Header("Target Kebasahan per Cuaca")]
    [Range(0f, 1f)] public float wetnessCerah = 0f;
    [Range(0f, 1f)] public float wetnessGerimis = 0.55f;
    [Range(0f, 1f)] public float wetnessBadai = 1.0f;

    [Header("Respons Material")]
    [Tooltip("Pengali warna gelap saat basah penuh (0.6 = 40% lebih gelap)")]
    [Range(0.2f, 1f)] public float wetDarkenMultiplier = 0.6f;
    [Tooltip("Tambahan Smoothness saat basah penuh (dibatasi maks 0.95)")]
    [Range(0f, 0.8f)] public float wetSmoothnessBoost = 0.4f;
    [Tooltip("Kecepatan transisi halus kebasahan")]
    public float blendSpeed = 1.2f;

    private struct TrackedMat
    {
        public Material mat;
        public int colorId;
        public bool hasColor;
        public Color baseColor;
        public int smoothId;
        public bool hasSmooth;
        public bool isRoughness; // true untuk glTFast roughnessFactor (roughness = 1 - smoothness)
        public float baseSmoothness;
    }

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int GltfColorId = Shader.PropertyToID("baseColorFactor");
    private static readonly int LegacyColorId = Shader.PropertyToID("_Color");
    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
    private static readonly int RoughnessId = Shader.PropertyToID("roughnessFactor");

    private static readonly string[] AutoIncludeTokens =
    {
        "terrain", "rock", "boulder", "pebble", "path", "ground", "cliff", "stone", "batu", "tanah"
    };

    private static readonly string[] AutoExcludeTokens =
    {
        "water", "river", "basin", "puddle", "fern", "grass", "tree", "leaf", "needle",
        "branch", "fog", "smog", "cloud", "hujan", "droplet", "rain", "splash", "mist"
    };

    private readonly List<TrackedMat> tracked = new List<TrackedMat>(16);
    private bool initialized;
    private float currentWetness;
    private float targetWetness;
    private bool isDirty;

    public float CurrentWetness => currentWetness;

    void Awake()
    {
        EnsureInit();
    }

    private void EnsureInit()
    {
        if (initialized) return;
        initialized = true;

        Renderer[] source = targetRenderers;
        if (source == null || source.Length == 0)
        {
            source = AutoCollectRenderers();
        }

        // Hindari menggandakan material yang sudah diproses bila beberapa renderer berbagi material sama
        HashSet<Material> uniqueMats = new HashSet<Material>();

        foreach (Renderer r in source)
        {
            if (r == null || r is ParticleSystemRenderer) continue;
            if (!r.gameObject.activeInHierarchy) continue;

            // .materials membuat instance material per renderer sehingga aset di disk tidak berubah
            Material[] mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m == null || !uniqueMats.Add(m)) continue;

                TrackedMat tm = new TrackedMat { mat = m };

                if (m.HasProperty(BaseColorId))
                {
                    tm.colorId = BaseColorId;
                    tm.hasColor = true;
                    tm.baseColor = m.GetColor(BaseColorId);
                }
                else if (m.HasProperty(GltfColorId))
                {
                    tm.colorId = GltfColorId;
                    tm.hasColor = true;
                    tm.baseColor = m.GetColor(GltfColorId);
                }
                else if (m.HasProperty(LegacyColorId))
                {
                    tm.colorId = LegacyColorId;
                    tm.hasColor = true;
                    tm.baseColor = m.GetColor(LegacyColorId);
                }

                if (m.HasProperty(SmoothnessId))
                {
                    tm.smoothId = SmoothnessId;
                    tm.hasSmooth = true;
                    tm.isRoughness = false;
                    tm.baseSmoothness = m.GetFloat(SmoothnessId);
                }
                else if (m.HasProperty(RoughnessId))
                {
                    tm.smoothId = RoughnessId;
                    tm.hasSmooth = true;
                    tm.isRoughness = true;
                    tm.baseSmoothness = 1f - m.GetFloat(RoughnessId);
                }

                if (tm.hasColor || tm.hasSmooth)
                {
                    tracked.Add(tm);
                }
            }
        }
    }

    private Renderer[] AutoCollectRenderers()
    {
        List<Renderer> result = new List<Renderer>();
        Renderer[] all = GetComponentsInChildren<Renderer>(false);
        for (int i = 0; i < all.Length; i++)
        {
            Renderer r = all[i];
            if (r == null || r is ParticleSystemRenderer) continue;

            string objName = r.name.ToLowerInvariant();
            if (ContainsAny(objName, AutoExcludeTokens)) continue;

            bool match = ContainsAny(objName, AutoIncludeTokens);
            if (!match && r.sharedMaterial != null)
            {
                string matName = r.sharedMaterial.name.ToLowerInvariant();
                if (!ContainsAny(matName, AutoExcludeTokens) && ContainsAny(matName, AutoIncludeTokens))
                    match = true;
            }

            if (match) result.Add(r);
        }
        return result.ToArray();
    }

    private static bool ContainsAny(string text, string[] tokens)
    {
        for (int i = 0; i < tokens.Length; i++)
        {
            if (text.Contains(tokens[i])) return true;
        }
        return false;
    }

    /// <summary>
    /// Dipanggil CurugWeatherVisuals saat cuaca berubah.
    /// </summary>
    public void SetWeather(WeatherState state, bool instant = false)
    {
        EnsureInit();

        switch (state)
        {
            case WeatherState.Gerimis: targetWetness = wetnessGerimis; break;
            case WeatherState.Badai:   targetWetness = wetnessBadai;   break;
            default:                   targetWetness = wetnessCerah;   break;
        }

        if (instant)
        {
            currentWetness = targetWetness;
            ApplyWetness(currentWetness);
            isDirty = false;
        }
        else
        {
            isDirty = true;
        }
    }

    void Update()
    {
        if (!initialized || !isDirty) return;

        float k = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
        currentWetness = Mathf.Lerp(currentWetness, targetWetness, k);

        if (Mathf.Abs(currentWetness - targetWetness) < 0.002f)
        {
            currentWetness = targetWetness;
            isDirty = false;
        }

        ApplyWetness(currentWetness);
    }

    private void ApplyWetness(float wetness)
    {
        float darken = Mathf.Lerp(1f, wetDarkenMultiplier, wetness);

        for (int i = 0; i < tracked.Count; i++)
        {
            TrackedMat tm = tracked[i];
            if (tm.mat == null) continue;

            if (tm.hasColor)
            {
                Color c = tm.baseColor;
                c.r *= darken;
                c.g *= darken;
                c.b *= darken;
                tm.mat.SetColor(tm.colorId, c);
            }

            if (tm.hasSmooth)
            {
                float sm = Mathf.Clamp(tm.baseSmoothness + wetness * wetSmoothnessBoost, 0f, 0.95f);
                tm.mat.SetFloat(tm.smoothId, tm.isRoughness ? (1f - sm) : sm);
            }
        }
    }

    void OnDestroy()
    {
        for (int i = 0; i < tracked.Count; i++)
        {
            if (tracked[i].mat != null)
            {
                Destroy(tracked[i].mat);
            }
        }
        tracked.Clear();
    }
}
