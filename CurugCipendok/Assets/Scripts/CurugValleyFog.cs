using UnityEngine;

/// <summary>
/// Profil kabut atmosfer penuh satu map untuk satu kondisi cuaca.
/// Semua satuan dalam ruang lokal model agar ikut ter-scale secara proporsional di AR.
/// </summary>
[System.Serializable]
public struct ValleyFogProfile
{
    [Tooltip("Jumlah gumpalan kabut per detik (0 = Cerah tanpa kabut map)")]
    public float rate;

    [Tooltip("Kecepatan pergerakan angin kabut (satuan lokal/detik)")]
    public float driftSpeed;

    [Tooltip("Ukuran minimum gumpalan kabut (satuan lokal)")]
    public float minSize;

    [Tooltip("Ukuran maksimum gumpalan kabut (satuan lokal)")]
    public float maxSize;

    [Tooltip("Durasi hidup tiap gumpalan kabut (detik)")]
    public float lifetime;

    [Tooltip("Warna & opasitas kabut (alpha kecil agar lembut berlapis)")]
    public Color color;

    public static ValleyFogProfile Lerp(ValleyFogProfile a, ValleyFogProfile b, float t)
    {
        return new ValleyFogProfile
        {
            rate = Mathf.Lerp(a.rate, b.rate, t),
            driftSpeed = Mathf.Lerp(a.driftSpeed, b.driftSpeed, t),
            minSize = Mathf.Lerp(a.minSize, b.minSize, t),
            maxSize = Mathf.Lerp(a.maxSize, b.maxSize, t),
            lifetime = Mathf.Lerp(a.lifetime, b.lifetime, t),
            color = Color.Lerp(a.color, b.color, t)
        };
    }
}

/// <summary>
/// Sistem kabut lembut yang menyelimuti seluruh lembah & hutan Curug Cipendok saat Gerimis & Badai.
/// Ringan untuk mobile AR (hanya ~24–40 partikel lembut memakai material M_WaterfallMist,
/// SimulationSpace.Local + ScalingMode.Hierarchy, 0 alokasi memori per frame).
/// </summary>
public class CurugValleyFog : MonoBehaviour
{
    [Header("Area Kabut Full-Map (satuan lokal model)")]
    public Vector3 localCenter = new Vector3(0f, 70f, 22f);
    public Vector3 boxSize = new Vector3(480f, 115f, 330f);

    [Header("Material (WAJIB di-assign, mis. M_WaterfallMist)")]
    public Material fogMaterial;

    [Header("Profil Kabut per Cuaca")]
    public ValleyFogProfile cerah = new ValleyFogProfile
    {
        rate = 0f,
        driftSpeed = 4f,
        minSize = 85f,
        maxSize = 130f,
        lifetime = 7.5f,
        color = new Color(0.90f, 0.94f, 0.97f, 0f)
    };

    [Tooltip("Kabut embun pagi tipis saat cuaca Cerah di waktu Pagi (05:30-09:30 WIB)")]
    public ValleyFogProfile cerahPagi = new ValleyFogProfile
    {
        rate = 1.6f,
        driftSpeed = 4.5f,
        minSize = 88f,
        maxSize = 136f,
        lifetime = 7.5f,
        color = new Color(0.96f, 0.93f, 0.88f, 0.11f)
    };

    public ValleyFogProfile gerimis = new ValleyFogProfile
    {
        rate = 3.4f,
        driftSpeed = 8f,
        minSize = 95f,
        maxSize = 148f,
        lifetime = 7.5f,
        color = new Color(0.84f, 0.89f, 0.94f, 0.16f)
    };

    public ValleyFogProfile badai = new ValleyFogProfile
    {
        rate = 6.2f,
        driftSpeed = 19f,
        minSize = 120f,
        maxSize = 185f,
        lifetime = 6.5f,
        color = new Color(0.60f, 0.65f, 0.72f, 0.30f)
    };

    [Header("Transisi & Batas Mobile")]
    public int maxParticles = 60;
    public float blendSpeed = 1.2f;

    private ParticleSystem ps;
    private ParticleSystem.MainModule mainMod;
    private ParticleSystem.EmissionModule emissionMod;
    private ParticleSystem.VelocityOverLifetimeModule velMod;
    private ParticleSystem.NoiseModule noiseMod;

    private bool initialized;
    private bool hasCurrent;
    private WeatherState lastWeatherState = WeatherState.Cerah;
    private TimeOfDayPeriod currentTimePeriod = TimeOfDayPeriod.Siang;
    private Color timeTint = Color.white;
    private ValleyFogProfile current;
    private ValleyFogProfile target;
    private float settleTimer;

    private void EnsureInit()
    {
        if (initialized) return;
        initialized = true;

        ps = GetComponent<ParticleSystem>();
        if (ps == null) ps = gameObject.AddComponent<ParticleSystem>();

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        transform.localPosition = localCenter;
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;

        mainMod = ps.main;
        mainMod.playOnAwake = false;
        mainMod.duration = 2f;
        mainMod.loop = true;
        mainMod.prewarm = false;
        mainMod.simulationSpace = ParticleSystemSimulationSpace.Local;
        mainMod.scalingMode = ParticleSystemScalingMode.Hierarchy;
        mainMod.maxParticles = maxParticles;
        mainMod.startSpeed = 0f;
        mainMod.startLifetime = gerimis.lifetime;
        mainMod.startSize = new ParticleSystem.MinMaxCurve(gerimis.minSize, gerimis.maxSize);
        mainMod.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        mainMod.startColor = cerah.color;

        emissionMod = ps.emission;
        emissionMod.enabled = true;
        emissionMod.rateOverTime = 0f;

        // Area kotak merata menutupi seluruh lembah, tebing, dan kanopi hutan
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxSize;

        // Hembusan kabut perlahan menyusuri lembah (arah +X / +Z sedikit naik)
        velMod = ps.velocityOverLifetime;
        velMod.enabled = true;
        velMod.space = ParticleSystemSimulationSpace.Local;
        velMod.x = new ParticleSystem.MinMaxCurve(3f, 8f);
        velMod.y = new ParticleSystem.MinMaxCurve(0.5f, 2.5f);
        velMod.z = new ParticleSystem.MinMaxCurve(2f, 6f);

        // Fade-in & fade-out sangat halus agar awan kabut tidak pernah muncul/hilang mendadak
        ParticleSystem.ColorOverLifetimeModule colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.85f, 0.22f),
                new GradientAlphaKey(1f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            });
        colLife.color = new ParticleSystem.MinMaxGradient(g);

        // Ukuran mengembang perlahan saat melayang
        ParticleSystem.SizeOverLifetimeModule sizeLife = ps.sizeOverLifetime;
        sizeLife.enabled = true;
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.78f, 1f, 1.25f));

        // Putaran sangat lambat & organik
        ParticleSystem.RotationOverLifetimeModule rotLife = ps.rotationOverLifetime;
        rotLife.enabled = true;
        rotLife.z = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);

        // Turbulensi angin ringan
        noiseMod = ps.noise;
        noiseMod.enabled = true;
        noiseMod.strength = 3.5f;
        noiseMod.frequency = 0.08f;
        noiseMod.scrollSpeed = 0.25f;
        noiseMod.quality = ParticleSystemNoiseQuality.Low;

        ParticleSystemRenderer psr = GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            psr.receiveShadows = false;
            if (fogMaterial != null) psr.sharedMaterial = fogMaterial;
        }
    }

    public void SetWeather(WeatherState state, bool instant = false)
    {
        EnsureInit();
        lastWeatherState = state;

        switch (state)
        {
            case WeatherState.Gerimis: target = gerimis; break;
            case WeatherState.Badai:   target = badai;   break;
            default:
                target = (currentTimePeriod == TimeOfDayPeriod.Pagi) ? cerahPagi : cerah;
                break;
        }

        if (instant || !hasCurrent)
        {
            current = target;
            hasCurrent = true;
            settleTimer = 0f;
            ApplyProfile(current);
        }
        else
        {
            settleTimer = 6f / Mathf.Max(0.1f, blendSpeed);
        }

        if (target.rate > 0.01f && !ps.isPlaying)
        {
            ps.Play();
        }
    }

    public void SetTimeOfDay(TimeOfDayPeriod period, Color tint, bool instant = false)
    {
        currentTimePeriod = period;
        timeTint = tint;
        if (!initialized) return;

        SetWeather(lastWeatherState, instant);
        if (!instant && hasCurrent)
        {
            ApplyProfile(current);
        }
    }

    void Update()
    {
        if (!initialized || settleTimer <= 0f) return;

        float k = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
        current = ValleyFogProfile.Lerp(current, target, k);
        settleTimer -= Time.deltaTime;
        if (settleTimer <= 0f) current = target;

        ApplyProfile(current);
    }

    private void ApplyProfile(ValleyFogProfile p)
    {
        if (ps == null) return;

        emissionMod.rateOverTime = p.rate;
        mainMod.startLifetime = Mathf.Max(1f, p.lifetime);
        mainMod.startSize = new ParticleSystem.MinMaxCurve(p.minSize, p.maxSize);
        mainMod.startColor = new Color(
            p.color.r * timeTint.r,
            p.color.g * timeTint.g,
            p.color.b * timeTint.b,
            p.color.a);

        float d = p.driftSpeed;
        velMod.x = new ParticleSystem.MinMaxCurve(d * 0.45f, d);
        velMod.y = new ParticleSystem.MinMaxCurve(0.5f, 1.5f + d * 0.12f);
        velMod.z = new ParticleSystem.MinMaxCurve(d * 0.25f, d * 0.65f);
        noiseMod.strength = 2.0f + d * 0.25f;

        if (p.rate > 0.01f)
        {
            if (!ps.isPlaying) ps.Play();
        }
        else if (ps.isPlaying && ps.particleCount == 0)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
