using UnityEngine;

/// <summary>
/// Profil satu tingkat hujan. Satuan jarak/kecepatan = satuan LOKAL model (bukan meter AR),
/// karena sistem ini ikut ter-scale bersama model saat di-spawn/pinch di AR.
/// </summary>
[System.Serializable]
public struct RainProfile
{
    [Tooltip("Jumlah partikel per detik")]
    public float rate;

    [Tooltip("Kecepatan jatuh (satuan lokal model per detik)")]
    public float speed;

    [Tooltip("Ketebalan tetesan")]
    public float size;

    [Range(0f, 1f)]
    [Tooltip("Transparansi tetesan")]
    public float alpha;
}

/// <summary>
/// Generator partikel hujan (Gerimis & Badai) untuk model Curug di AR.
/// Perbaikan utama dibanding versi lama:
///  - Scaling Mode = Hierarchy + Simulation Space = Local, jadi hujan ikut mengecil saat model di-scale 0.05 di AR.
///  - Sumbu Shape Box diperbaiki (area X-Y, ketebalan di Z karena emitter diputar 90 derajat).
///  - Lifetime = tinggi jatuh / kecepatan, jadi hujan benar-benar sampai ke tanah.
///  - Material di-assign lewat Inspector (Shader.Find sering null di build Android).
///  - Transisi emisi halus, tidak langsung on/off.
/// </summary>
public class CurugRainSystem : MonoBehaviour
{
    [Header("Posisi & Area (satuan lokal model)")]
    [Tooltip("Kalau dicentang, posisi & rotasi emitter diatur script. Matikan kalau kamu sudah menaruh sendiri emitter di atas curug.")]
    public bool applyPlacementOnInit = true;
    public Vector3 localPosition = new Vector3(-3f, 85f, -30f);
    [Tooltip("Lebar area hujan (X dan Z dunia lokal)")]
    public Vector2 areaSize = new Vector2(80f, 80f);
    [Tooltip("Jarak dari emitter ke tanah. Samakan dengan tinggi posisi Y emitter.")]
    public float fallHeight = 85f;

    [Header("Material (WAJIB di-assign untuk build Android)")]
    [Tooltip("Buat Material dari shader 'Universal Render Pipeline/Particles/Unlit', Surface Type = Transparent.")]
    public Material rainMaterial;

    [Header("Profil Hujan")]
    public RainProfile gerimis = new RainProfile { rate = 300f, speed = 25f, size = 0.05f, alpha = 0.5f };
    public RainProfile badai = new RainProfile { rate = 2200f, speed = 45f, size = 0.12f, alpha = 0.65f };

    [Header("Lainnya & Batas Mobile")]
    public int maxParticles = 5000;
    [Tooltip("Batas partikel otomatis saat berjalan di perangkat Android agar tetap 60 FPS")]
    public int mobileMaxParticles = 1600;
    [Range(0.4f, 1f)]
    public float mobileRateMultiplier = 0.75f;
    [Tooltip("Semakin besar, hujan makin cepat muncul/menghilang saat cuaca berganti")]
    public float blendSpeed = 1.5f;

    private ParticleSystem ps;
    private ParticleSystem.MainModule main;
    private ParticleSystem.EmissionModule emission;

    private bool initialized;
    private float currentRate;
    private float targetRate;
    private Color timeTint = Color.white;
    private RainProfile lastAppliedProfile;
    private bool hasAppliedProfile;

    // Init "lazy": aman dipanggil dari script lain sebelum Start/Awake sempat jalan,
    // dan aman kalau komponen ini dibuat lewat AddComponent lalu field-nya diisi dulu.
    private void EnsureInit()
    {
        if (initialized) return;
        initialized = true;

        ps = GetComponent<ParticleSystem>();
        if (ps == null)
        {
            ps = gameObject.AddComponent<ParticleSystem>();
        }

        // Hentikan dulu: sebagian properti (mis. duration) tidak boleh diubah saat sistem sedang play
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        if (applyPlacementOnInit)
        {
            // Rotasi X 90: arah emisi (+Z lokal) menjadi ke bawah (-Y dunia)
            transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            transform.localPosition = localPosition;
        }

        // 1. Main
        main = ps.main;
        main.playOnAwake = false;
        main.duration = 1f;
        main.loop = true;
        main.prewarm = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = GetEffectiveMaxParticles();
        main.startSpeed = gerimis.speed;
        main.startLifetime = fallHeight / Mathf.Max(1f, gerimis.speed);
        main.startSize = gerimis.size;
        main.startColor = new Color(0.85f, 0.92f, 1f, gerimis.alpha);

        // 2. Emission (awal mati = Cerah)
        emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        // 3. Shape: box tipis. Karena emitter diputar 90 derajat,
        //    X & Y = bidang horizontal (lebar x lebar), Z = ketebalan vertikal.
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(areaSize.x, areaSize.y, 0.1f);

        // 4. Renderer: Stretched Billboard (tetesan memanjang)
        ParticleSystemRenderer psr = GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.velocityScale = 0.08f;
            psr.lengthScale = 1.5f;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;

            Material mat = rainMaterial != null ? rainMaterial : CreateFallbackMaterial();
            if (mat != null)
            {
                psr.sharedMaterial = mat;
            }
        }
    }

    // Hanya untuk testing di Editor. Di build Android Shader.Find bisa mengembalikan null
    // karena shader tidak ikut ter-build, makanya rainMaterial sebaiknya di-assign manual.
    private Material CreateFallbackMaterial()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null)
        {
            Debug.LogError("[CurugRainSystem] rainMaterial belum di-assign dan shader fallback tidak ditemukan. Hujan tidak akan terlihat.", this);
            return null;
        }

        Debug.LogWarning("[CurugRainSystem] rainMaterial belum di-assign, memakai material fallback. Assign material di Inspector sebelum build.", this);
        Material mat = new Material(sh);
        mat.color = new Color(0.85f, 0.95f, 1f, 0.5f);
        return mat;
    }

    /// <summary>
    /// Update intensitas hujan sesuai cuaca.
    /// </summary>
    public void SetRainIntensity(WeatherState state, bool instant = false)
    {
        EnsureInit();

        switch (state)
        {
            case WeatherState.Cerah:
                targetRate = 0f;
                break;

            case WeatherState.Gerimis:
                ApplyProfile(gerimis);
                break;

            case WeatherState.Badai:
                ApplyProfile(badai);
                break;
        }

        if (instant)
        {
            currentRate = targetRate;
            UpdateEmission();
        }
    }

    private int GetEffectiveMaxParticles()
    {
        return Application.isMobilePlatform ? Mathf.Min(maxParticles, Mathf.Max(200, mobileMaxParticles)) : maxParticles;
    }

    private void ApplyProfile(RainProfile p)
    {
        lastAppliedProfile = p;
        hasAppliedProfile = true;
        targetRate = Application.isMobilePlatform ? p.rate * mobileRateMultiplier : p.rate;

        // Perubahan ini hanya berlaku untuk partikel yang baru dilahirkan
        main.maxParticles = GetEffectiveMaxParticles();
        main.startSpeed = p.speed;
        main.startLifetime = fallHeight / Mathf.Max(1f, p.speed);
        main.startSize = p.size;
        main.startColor = new Color(
            0.85f * timeTint.r,
            0.92f * timeTint.g,
            1.00f * timeTint.b,
            p.alpha);
    }

    public void SetTimeTint(Color tint)
    {
        timeTint = tint;
        if (initialized && hasAppliedProfile)
        {
            main.startColor = new Color(
                0.85f * timeTint.r,
                0.92f * timeTint.g,
                1.00f * timeTint.b,
                lastAppliedProfile.alpha);
        }
    }

    void Update()
    {
        if (!initialized) return;
        if (Mathf.Approximately(currentRate, targetRate)) return;

        float k = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
        currentRate = Mathf.Lerp(currentRate, targetRate, k);

        if (Mathf.Abs(currentRate - targetRate) < 0.5f)
        {
            currentRate = targetRate;
        }

        UpdateEmission();
    }

    private void UpdateEmission()
    {
        emission.rateOverTime = currentRate;

        if (currentRate <= 0f)
        {
            if (ps.isEmitting)
            {
                // Partikel yang sudah ada dibiarkan jatuh sampai habis
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
        else if (!ps.isEmitting)
        {
            ps.Play(true);
        }
    }
}
