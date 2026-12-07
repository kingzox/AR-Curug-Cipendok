using UnityEngine;

/// <summary>
/// Satu paket pengaturan percikan + kabut untuk satu kondisi cuaca.
/// Satuan jarak/kecepatan = satuan LOKAL model (ikut ter-scale di AR).
/// Alpha pada Color = opasitas partikel.
/// Catatan: material partikel bersifat Unlit, jadi tidak ikut gelap saat Directional Light diredupkan.
/// Itu sebabnya warna profil Gerimis/Badai dibuat lebih abu-abu/gelap.
/// </summary>
[System.Serializable]
public struct WaterFXProfile
{
    [Header("Percikan (dasar air terjun)")]
    public float splashRate;
    public float splashSpeed;
    public float splashSize;
    public float splashLifetime;
    public Color splashColor;

    [Header("Kabut")]
    public float mistRate;
    public float mistSpeed;
    public float mistSize;
    public float mistLifetime;
    public Color mistColor;

    public static WaterFXProfile Lerp(WaterFXProfile a, WaterFXProfile b, float t)
    {
        WaterFXProfile r = new WaterFXProfile();
        r.splashRate = Mathf.Lerp(a.splashRate, b.splashRate, t);
        r.splashSpeed = Mathf.Lerp(a.splashSpeed, b.splashSpeed, t);
        r.splashSize = Mathf.Lerp(a.splashSize, b.splashSize, t);
        r.splashLifetime = Mathf.Lerp(a.splashLifetime, b.splashLifetime, t);
        r.splashColor = Color.Lerp(a.splashColor, b.splashColor, t);
        r.mistRate = Mathf.Lerp(a.mistRate, b.mistRate, t);
        r.mistSpeed = Mathf.Lerp(a.mistSpeed, b.mistSpeed, t);
        r.mistSize = Mathf.Lerp(a.mistSize, b.mistSize, t);
        r.mistLifetime = Mathf.Lerp(a.mistLifetime, b.mistLifetime, t);
        r.mistColor = Color.Lerp(a.mistColor, b.mistColor, t);
        return r;
    }
}

/// <summary>
/// Efek percikan air dan kabut di dasar air terjun, menyesuaikan cuaca:
///   Cerah   : kabut tipis, percikan kecil
///   Gerimis : kabut lebih tebal dan abu-abu, percikan lebih banyak
///   Badai   : kabut padat dan gelap, percikan besar dan deras
/// Dipanggil otomatis oleh CurugWeatherVisuals (field "Water FX").
///
/// Cara pakai: taruh script ini di root prefab curug (objek yang sama dengan CurugWeatherVisuals),
/// lalu tentukan lokasi jatuhnya air dengan SALAH SATU: Impact Point, Waterfall Renderer, atau posisi manual.
/// Semua partikel memakai Simulation Space Local + Scaling Mode Hierarchy,
/// jadi ikut mengecil/memutar bersama model di AR (termasuk saat pinch).
/// </summary>
public class CurugWaterFX : MonoBehaviour
{
    [Header("Lokasi Efek (prioritas dari atas ke bawah)")]
    [Tooltip("Objek kosong yang kamu taruh tepat di titik air terjun menyentuh kolam.")]
    public Transform impactPoint;
    [Tooltip("Mesh air terjun. Posisi (dasar-tengah) dan lebar dihitung otomatis dari bentuk mesh.")]
    public Renderer waterfallRenderer;
    [Tooltip("Dipakai kalau dua opsi di atas kosong (koordinat lokal terhadap objek ini).")]
    public Vector3 manualLocalPosition = Vector3.zero;
    [Tooltip("Lebar jatuhan air (satuan lokal). Terisi otomatis kalau memakai Waterfall Renderer.")]
    public float waterfallWidth = 10f;
    [Tooltip("Geser posisi efek (satuan lokal), misalnya sedikit naik atau ke depan.")]
    public Vector3 positionOffset = Vector3.zero;

    [Header("Skala & Area")]
    [Tooltip("Pengali ukuran/kecepatan/gravitasi efek. Naikkan kalau model besar dan efek terlihat kecil.")]
    public float fxScale = 1.6f;
    [Tooltip("Kabut dibuat selebar jatuhan air x nilai ini")]
    public float mistWidthMultiplier = 1.6f;
    [Tooltip("Kedalaman area kabut (satuan lokal, dikali Fx Scale)")]
    public float mistDepth = 18f;

    [Header("Material (dibuat oleh menu Tools > Curug AR > Setup Water Assets)")]
    public Material splashMaterial;
    public Material mistMaterial;

    [Header("Perilaku Percikan")]
    [Tooltip("Gravitasi percikan (satuan lokal per detik kuadrat, dikali Fx Scale)")]
    public float splashGravity = 14f;
    [Range(0f, 1f)]
    public float splashSpread = 0.45f;
    [Tooltip("Matikan di HP lemah untuk menghemat performa; kabut tetap jalan tanpa gerak berputar.")]
    public bool useMistNoise = true;

    [Header("Profil Cuaca")]
    public WaterFXProfile cerah = new WaterFXProfile
    {
        splashRate = 35f, splashSpeed = 7f, splashSize = 0.5f, splashLifetime = 0.9f,
        splashColor = new Color(0.95f, 0.98f, 1f, 0.55f),
        mistRate = 5f, mistSpeed = 0.9f, mistSize = 12f, mistLifetime = 7f,
        mistColor = new Color(0.92f, 0.96f, 1f, 0.16f)
    };

    public WaterFXProfile gerimis = new WaterFXProfile
    {
        splashRate = 70f, splashSpeed = 9f, splashSize = 0.65f, splashLifetime = 0.95f,
        splashColor = new Color(0.85f, 0.9f, 0.95f, 0.6f),
        mistRate = 9f, mistSpeed = 1.1f, mistSize = 15f, mistLifetime = 7f,
        mistColor = new Color(0.8f, 0.85f, 0.9f, 0.24f)
    };

    public WaterFXProfile badai = new WaterFXProfile
    {
        splashRate = 160f, splashSpeed = 14f, splashSize = 0.9f, splashLifetime = 1.0f,
        splashColor = new Color(0.7f, 0.7f, 0.68f, 0.7f),
        mistRate = 16f, mistSpeed = 1.8f, mistSize = 20f, mistLifetime = 6f,
        mistColor = new Color(0.55f, 0.57f, 0.6f, 0.34f)
    };

    [Tooltip("Semakin besar, efek berpindah antar cuaca semakin cepat")]
    public float blendSpeed = 1.2f;

    private ParticleSystem splash;
    private ParticleSystem mist;
    private bool initialized;
    private bool hasCurrent;
    private float settleTimer;
    private Color timeTint = Color.white;
    private WaterFXProfile current;
    private WaterFXProfile target;

    // Init lazy: aman dipanggil dari CurugWeatherVisuals sebelum Start() script ini jalan.
    private void EnsureInit()
    {
        if (initialized) return;
        initialized = true;

        Vector3 pos = ResolveLocalPosition() + positionOffset;

        splash = BuildSystem("WaterfallSplash", pos);
        mist = BuildSystem("WaterfallMist", pos);

        ConfigureSplash();
        ConfigureMist();

        // Play() baru dipanggil di SetWeather() pertama, setelah rate emisi terisi.
        // Dengan begitu prewarm kabut benar-benar berefek (kabut sudah ada begitu curug muncul).
    }

    private Vector3 ResolveLocalPosition()
    {
        if (impactPoint != null)
        {
            return transform.InverseTransformPoint(impactPoint.position);
        }

        if (waterfallRenderer != null)
        {
            Bounds b;
            if (TryGetLocalBounds(waterfallRenderer, out b))
            {
                float extent = Mathf.Max(b.size.x, b.size.z);
                if (extent > 0.01f) waterfallWidth = extent;

                // dasar-tengah mesh air terjun
                return new Vector3(b.center.x, b.min.y, b.center.z);
            }
        }

        return manualLocalPosition;
    }

    // Bounds mesh dalam ruang lokal objek ini (akurat walau model sudah diputar/di-scale saat spawn)
    private bool TryGetLocalBounds(Renderer r, out Bounds result)
    {
        result = new Bounds();
        MeshFilter mf = r.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return false;

        Bounds mb = mf.sharedMesh.bounds;
        bool first = true;

        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = mb.center + new Vector3(
                ((i & 1) == 0 ? -1f : 1f) * mb.extents.x,
                ((i & 2) == 0 ? -1f : 1f) * mb.extents.y,
                ((i & 4) == 0 ? -1f : 1f) * mb.extents.z);

            Vector3 p = transform.InverseTransformPoint(r.transform.TransformPoint(corner));

            if (first)
            {
                result = new Bounds(p, Vector3.zero);
                first = false;
            }
            else
            {
                result.Encapsulate(p);
            }
        }
        return true;
    }

    private ParticleSystem BuildSystem(string childName, Vector3 localPos)
    {
        GameObject go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        // Stop dulu: sebagian properti (mis. duration) tidak boleh diubah saat sistem play
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return ps;
    }

    private static Gradient MakeFadeGradient(float[] alphaTimes, float[] alphaValues)
    {
        Gradient g = new Gradient();
        GradientColorKey[] colorKeys =
        {
            new GradientColorKey(Color.white, 0f),
            new GradientColorKey(Color.white, 1f)
        };

        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[alphaTimes.Length];
        for (int i = 0; i < alphaTimes.Length; i++)
        {
            alphaKeys[i] = new GradientAlphaKey(alphaValues[i], alphaTimes[i]);
        }

        g.SetKeys(colorKeys, alphaKeys);
        return g;
    }

    private void ConfigureSplash()
    {
        float s = fxScale;

        ParticleSystem.MainModule main = splash.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.prewarm = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 400;
        main.gravityModifier = 0f; // gravitasi dari Force Over Lifetime (lokal), bukan gravitasi dunia
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        ParticleSystem.EmissionModule emission = splash.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        // Box tipis selebar jatuhan air, memancar ke ATAS (rotasi shape -90 derajat di X).
        // Setelah rotasi: scale.x = lebar, scale.y = kedalaman, scale.z = ketebalan vertikal.
        ParticleSystem.ShapeModule shape = splash.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        shape.scale = new Vector3(waterfallWidth, 1.5f * s, 0.2f * s);
        shape.randomDirectionAmount = splashSpread;

        ParticleSystem.ForceOverLifetimeModule force = splash.forceOverLifetime;
        force.enabled = true;
        force.space = ParticleSystemSimulationSpace.Local;
        force.x = new ParticleSystem.MinMaxCurve(0f);
        force.y = new ParticleSystem.MinMaxCurve(-splashGravity * s);
        force.z = new ParticleSystem.MinMaxCurve(0f);

        ParticleSystem.SizeOverLifetimeModule sol = splash.sizeOverLifetime;
        sol.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.5f),
            new Keyframe(0.15f, 1f),
            new Keyframe(1f, 0.3f));
        sol.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        ParticleSystem.ColorOverLifetimeModule col = splash.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(
            MakeFadeGradient(new[] { 0f, 0.08f, 0.5f, 1f }, new[] { 0f, 1f, 0.7f, 0f }));

        // Sprite sheet 2x2 (CurugFX_Splash.png), tiap partikel memilih satu variasi secara acak
        ParticleSystem.TextureSheetAnimationModule tsa = splash.textureSheetAnimation;
        tsa.enabled = true;
        tsa.mode = ParticleSystemAnimationMode.Grid;
        tsa.numTilesX = 2;
        tsa.numTilesY = 2;
        tsa.animation = ParticleSystemAnimationType.WholeSheet;
        tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.99f);
        tsa.cycleCount = 1;

        ParticleSystemRenderer psr = splash.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Billboard;
        psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        psr.receiveShadows = false;
        psr.sharedMaterial = splashMaterial != null ? splashMaterial : CreateFallbackMaterial("splash");
    }

    private void ConfigureMist()
    {
        float s = fxScale;

        ParticleSystem.MainModule main = mist.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.prewarm = true; // kabut sudah "ada" sejak awal, bukan menumpuk pelan-pelan
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 200;
        main.gravityModifier = 0f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        ParticleSystem.EmissionModule emission = mist.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;

        ParticleSystem.ShapeModule shape = mist.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        shape.scale = new Vector3(waterfallWidth * mistWidthMultiplier, mistDepth * s, 0.5f * s);
        shape.randomDirectionAmount = 0.2f;

        ParticleSystem.RotationOverLifetimeModule rol = mist.rotationOverLifetime;
        rol.enabled = true;
        rol.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f); // radian per detik

        ParticleSystem.NoiseModule noise = mist.noise;
        noise.enabled = useMistNoise;
        noise.strength = new ParticleSystem.MinMaxCurve(0.6f * s);
        noise.frequency = 0.15f;
        noise.scrollSpeed = new ParticleSystem.MinMaxCurve(0.2f);
        noise.damping = true;
        noise.quality = ParticleSystemNoiseQuality.Low;

        ParticleSystem.SizeOverLifetimeModule sol = mist.sizeOverLifetime;
        sol.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.5f),
            new Keyframe(1f, 1.3f));
        sol.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        ParticleSystem.ColorOverLifetimeModule col = mist.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(
            MakeFadeGradient(new[] { 0f, 0.25f, 0.65f, 1f }, new[] { 0f, 1f, 0.8f, 0f }));

        ParticleSystemRenderer psr = mist.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Billboard;
        psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        psr.receiveShadows = false;
        psr.sharedMaterial = mistMaterial != null ? mistMaterial : CreateFallbackMaterial("mist");
    }

    // Hanya untuk testing di Editor. Di build Android Shader.Find bisa null dan tekstur tidak ada.
    private Material CreateFallbackMaterial(string label)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null)
        {
            Debug.LogError($"[CurugWaterFX] Material {label} belum di-assign dan shader fallback tidak ditemukan.", this);
            return null;
        }

        Debug.LogWarning($"[CurugWaterFX] Material {label} belum di-assign. Jalankan menu Tools > Curug AR > Setup Water Assets, lalu assign materialnya.", this);
        return new Material(sh);
    }

    private WaterFXProfile GetProfile(WeatherState state)
    {
        switch (state)
        {
            case WeatherState.Gerimis: return gerimis;
            case WeatherState.Badai: return badai;
            default: return cerah;
        }
    }

    /// <summary>
    /// Dipanggil CurugWeatherVisuals saat cuaca berubah.
    /// </summary>
    public void SetWeather(WeatherState state, bool instant = false)
    {
        EnsureInit();

        target = GetProfile(state);

        if (instant || !hasCurrent)
        {
            bool first = !hasCurrent;

            current = target;
            hasCurrent = true;
            settleTimer = 0f;
            Apply(current);

            if (first)
            {
                splash.Play(true);
                mist.Play(true);
            }
        }
        else
        {
            settleTimer = 4f / Mathf.Max(0.1f, blendSpeed);
        }
    }

    void Update()
    {
        if (!initialized || settleTimer <= 0f) return;

        settleTimer -= Time.deltaTime;

        float k = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
        current = WaterFXProfile.Lerp(current, target, k);

        if (settleTimer <= 0f)
        {
            current = target;
        }

        Apply(current);
    }

    // Parameter start* hanya berlaku untuk partikel yang baru lahir, jadi transisi terasa mulus
    private void Apply(WaterFXProfile p)
    {
        float s = fxScale;

        ParticleSystem.MainModule sm = splash.main;
        sm.startSpeed = new ParticleSystem.MinMaxCurve(p.splashSpeed * 0.7f * s, p.splashSpeed * 1.25f * s);
        sm.startLifetime = new ParticleSystem.MinMaxCurve(p.splashLifetime * 0.7f, p.splashLifetime * 1.2f);
        sm.startSize = new ParticleSystem.MinMaxCurve(p.splashSize * 0.6f * s, p.splashSize * 1.3f * s);
        sm.startColor = new Color(
            p.splashColor.r * timeTint.r,
            p.splashColor.g * timeTint.g,
            p.splashColor.b * timeTint.b,
            p.splashColor.a);
        ParticleSystem.EmissionModule se = splash.emission;
        se.rateOverTime = p.splashRate;

        ParticleSystem.MainModule mm = mist.main;
        mm.startSpeed = new ParticleSystem.MinMaxCurve(p.mistSpeed * 0.5f * s, p.mistSpeed * 1.2f * s);
        mm.startLifetime = new ParticleSystem.MinMaxCurve(p.mistLifetime * 0.8f, p.mistLifetime * 1.2f);
        mm.startSize = new ParticleSystem.MinMaxCurve(p.mistSize * 0.7f * s, p.mistSize * 1.3f * s);
        mm.startColor = new Color(
            p.mistColor.r * timeTint.r,
            p.mistColor.g * timeTint.g,
            p.mistColor.b * timeTint.b,
            p.mistColor.a);
        ParticleSystem.EmissionModule me = mist.emission;
        me.rateOverTime = p.mistRate;
    }

    public void SetTimeTint(Color tint)
    {
        timeTint = tint;
        if (initialized && hasCurrent)
        {
            Apply(current);
        }
    }

    /// <summary>
    /// Mengubah fxScale secara langsung saat runtime (dipakai oleh CurugWeatherDebugPanel).
    /// </summary>
    public void SetFxScale(float newScale)
    {
        fxScale = Mathf.Clamp(newScale, 0.1f, 8f);
        if (!initialized) return;

        if (splash != null)
        {
            ParticleSystem.ForceOverLifetimeModule force = splash.forceOverLifetime;
            force.y = new ParticleSystem.MinMaxCurve(-splashGravity * fxScale);
        }

        if (hasCurrent)
        {
            Apply(current);
        }
    }
}
