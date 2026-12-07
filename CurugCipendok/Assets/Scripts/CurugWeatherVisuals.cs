using System.Collections;
using UnityEngine;

public enum WeatherState
{
    Cerah,
    Gerimis,
    Badai
}

/// <summary>
/// Satu paket pengaturan visual untuk satu kondisi cuaca. Bisa diedit langsung di Inspector.
/// </summary>
[System.Serializable]
public class WeatherProfile
{
    [Header("Air Terjun")]
    public float waterfallSpeed = 1f;
    public Color waterfallTint = Color.white;

    [Header("Sungai")]
    public float riverSpeed = 1f;
    public Color riverTint = Color.white;

    [Header("Kolam (Basin)")]
    public float basinSpeed = 0.5f;
    public Color basinTint = Color.white;

    [Header("Cahaya")]
    public float lightIntensity = 1f;
    public Color lightColor = Color.white;

    [Header("Audio Air Terjun")]
    [Range(0f, 1f)] public float audioVolume = 0.5f;
    public float audioPitch = 1f;

    [Header("Audio Hujan")]
    [Range(0f, 1f)] public float rainAudioVolume = 0f;

    [Header("Audio Ambience Hutan")]
    [Range(0f, 1f)] public float ambienceAudioVolume = 0.45f;
}

/// <summary>
/// Mengatur transisi visual cuaca antara Cerah, Gerimis, dan Badai:
/// - Sistem partikel hujan (CurugRainSystem)
/// - Kecepatan aliran & warna air terjun / sungai (WaterFlow)
/// - Intensitas & warna Directional Light (+ kilat saat Badai)
/// - Volume & pitch suara air terjun
/// Semua berpindah secara halus (bukan langsung berubah).
/// Otomatis mendaftarkan diri ke WeatherManager, jadi tetap tersambung walau
/// objek ini di-spawn saat runtime (Instantiate) oleh ARPlacementController.
/// </summary>
public class CurugWeatherVisuals : MonoBehaviour
{
    [Header("Sistem Hujan Dinamis")]
    public CurugRainSystem rainSystem;
    [Tooltip("Hanya dipakai kalau Rain System dibuat otomatis oleh script (Rain System di atas kosong).")]
    public Material rainMaterial;

    [Header("Efek Percikan & Kabut")]
    [Tooltip("Kosongkan saja kalau CurugWaterFX ada di prefab ini: dicari otomatis.")]
    public CurugWaterFX waterFX;
    [Tooltip("Opsional: kabut lembut menyeluruh satu map untuk Gerimis & Badai (dicari otomatis).")]
    public CurugValleyFog valleyFog;

    [Header("Efek Lingkungan (Kebasahan, Angin & Waktu WIB)")]
    [Tooltip("Kosongkan saja kalau CurugSurfaceWetness ada di prefab ini: dicari otomatis.")]
    public CurugSurfaceWetness surfaceWetness;
    [Tooltip("Kosongkan saja kalau CurugWindController ada di prefab ini: dicari otomatis.")]
    public CurugWindController windController;
    [Tooltip("Opsional: pengatur siklus waktu real-time WIB (Pagi/Siang/Sore/Malam), dicari otomatis.")]
    public CurugTimeOfDay timeOfDay;

    [Header("Komponen Aliran Air")]
    public WaterFlow waterfallFlow;
    public WaterFlow riverFlow;
    public WaterFlow basinFlow;

    [Header("Pencahayaan & Audio")]
    [Tooltip("Kosongkan saja kalau prefab ini di-spawn saat runtime: akan dicari otomatis (RenderSettings.sun).")]
    public Light directionalLight;
    public AudioSource waterfallAudio;
    [Tooltip("Opsional: suara hujan loop (Cerah 0, Gerimis 0.4, Badai 0.9)")]
    public AudioSource rainAudio;
    [Tooltip("Opsional: suara ambience hutan siang/pagi/sore (angin + kicau burung)")]
    public AudioSource ambienceAudio;
    [Tooltip("Opsional: suara ambience hutan malam (jangkrik & angin malam pegunungan)")]
    public AudioSource nightAmbienceAudio;
    [Tooltip("Opsional: suara guntur saat Badai")]
    public AudioSource thunderAudio;

    [Header("Profil Cuaca")]
    public WeatherProfile cerah = new WeatherProfile
    {
        waterfallSpeed = 1.0f,
        waterfallTint = new Color(0.85f, 0.95f, 1f, 0.85f),
        riverSpeed = 0.7f,
        riverTint = new Color(0.3f, 0.6f, 0.7f, 0.75f),
        basinSpeed = 0.5f,
        basinTint = new Color(0.25f, 0.55f, 0.65f, 0.8f),
        lightIntensity = 1.3f,
        lightColor = new Color(1f, 0.96f, 0.88f),      // hangat cerah
        audioVolume = 0.5f,
        audioPitch = 1.0f,
        rainAudioVolume = 0f,
        ambienceAudioVolume = 0.50f
    };

    public WeatherProfile gerimis = new WeatherProfile
    {
        waterfallSpeed = 1.6f,
        waterfallTint = new Color(0.75f, 0.85f, 0.9f, 0.9f),
        riverSpeed = 1.2f,
        riverTint = new Color(0.25f, 0.5f, 0.6f, 0.85f),
        basinSpeed = 0.9f,
        basinTint = new Color(0.22f, 0.46f, 0.55f, 0.88f),
        lightIntensity = 0.65f,
        lightColor = new Color(0.75f, 0.8f, 0.9f),     // mendung kebiruan
        audioVolume = 0.75f,
        audioPitch = 1.05f,
        rainAudioVolume = 0.4f,
        ambienceAudioVolume = 0.18f
    };

    public WeatherProfile badai = new WeatherProfile
    {
        waterfallSpeed = 3.2f,
        waterfallTint = new Color(0.55f, 0.5f, 0.4f, 0.98f),  // air deras keruh
        riverSpeed = 2.6f,
        riverTint = new Color(0.45f, 0.4f, 0.3f, 0.98f),
        basinSpeed = 2.0f,
        basinTint = new Color(0.42f, 0.37f, 0.28f, 0.98f),
        lightIntensity = 0.25f,
        lightColor = new Color(0.4f, 0.45f, 0.55f),    // gelap pekat
        audioVolume = 1.0f,
        audioPitch = 1.15f,
        rainAudioVolume = 0.9f,
        ambienceAudioVolume = 0f
    };

    [Header("Transisi & Efek")]
    [Tooltip("Semakin besar, perpindahan cuaca semakin cepat")]
    public float transitionSpeed = 1.5f;
    public bool enableLightning = true;
    [Tooltip("Jeda acak (detik) antar kilat saat Badai")]
    public Vector2 lightningInterval = new Vector2(5f, 14f);

    [Header("Status Cuaca Aktif")]
    [SerializeField] private WeatherState currentState = WeatherState.Cerah;

    private WeatherState lastState = WeatherState.Cerah;
    private bool setupDone;

    private float targetLightIntensity;
    private Color targetLightColor;
    private Quaternion targetLightRotation = Quaternion.Euler(34f, -58f, 0f);
    private float targetShadowStrength = 0.85f;
    private Color targetAmbientSky = new Color(0.26f, 0.36f, 0.44f, 1f);
    private Color targetAmbientEquator = new Color(0.15f, 0.22f, 0.16f, 1f);
    private Color targetAmbientGround = new Color(0.06f, 0.08f, 0.06f, 1f);
    private float targetAudioVolume;
    private float targetAudioPitch;
    private float targetRainAudioVolume;
    private float targetAmbienceAudioVolume;
    private float targetNightAmbienceAudioVolume;

    private float lightIntensityNow;
    private Color lightColorNow;
    private Quaternion lightRotationNow = Quaternion.Euler(34f, -58f, 0f);
    private float shadowStrengthNow = 0.85f;
    private Color ambientSkyNow = new Color(0.26f, 0.36f, 0.44f, 1f);
    private Color ambientEquatorNow = new Color(0.15f, 0.22f, 0.16f, 1f);
    private Color ambientGroundNow = new Color(0.06f, 0.08f, 0.06f, 1f);
    private float audioVolumeNow;
    private float audioPitchNow;
    private float rainAudioVolumeNow;
    private float ambienceAudioVolumeNow;
    private float nightAmbienceAudioVolumeNow;

    private float lightningBoost;
    private Coroutine lightningRoutine;
    private bool audioMuted;
    private float masterAudioGainNow = 1f;

    public WeatherState CurrentState => currentState;
    public bool AudioMuted => audioMuted;
    public event System.Action<bool> OnAudioMutedChanged;

    public void SetAudioMuted(bool muted)
    {
        if (audioMuted == muted) return;
        audioMuted = muted;
        OnAudioMutedChanged?.Invoke(audioMuted);
    }

    public void ToggleAudioMute()
    {
        SetAudioMuted(!audioMuted);
    }

    // Setup dibuat idempotent: aman dipanggil dari mana saja, berapa kali pun,
    // termasuk oleh WeatherManager sebelum Start() script ini jalan.
    private void EnsureSetup()
    {
        if (setupDone) return;
        setupDone = true;

        if (rainSystem == null)
        {
            rainSystem = GetComponentInChildren<CurugRainSystem>(true);
        }

        if (rainSystem == null)
        {
            // Buat otomatis jika belum ada
            GameObject rainObj = new GameObject("DynamicRainSystem");
            rainObj.transform.SetParent(transform, false);
            rainSystem = rainObj.AddComponent<CurugRainSystem>();
            rainSystem.rainMaterial = rainMaterial;
        }

        if (waterFX == null)
        {
            waterFX = GetComponentInChildren<CurugWaterFX>(true);
        }

        if (valleyFog == null)
        {
            valleyFog = GetComponentInChildren<CurugValleyFog>(true);
        }

        if (surfaceWetness == null)
        {
            surfaceWetness = GetComponentInChildren<CurugSurfaceWetness>(true);
        }

        if (windController == null)
        {
            windController = GetComponentInChildren<CurugWindController>(true);
        }

        if (timeOfDay == null)
        {
            timeOfDay = GetComponentInChildren<CurugTimeOfDay>(true);
            if (timeOfDay == null) timeOfDay = FindFirstObjectByType<CurugTimeOfDay>();
        }

        if (directionalLight == null)
        {
            directionalLight = FindSun();
        }

        if (directionalLight != null)
        {
            lightIntensityNow = directionalLight.intensity;
            lightColorNow = directionalLight.color;
            lightRotationNow = directionalLight.transform.rotation;
            shadowStrengthNow = directionalLight.shadowStrength;
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        ambientSkyNow = RenderSettings.ambientSkyColor;
        ambientEquatorNow = RenderSettings.ambientEquatorColor;
        ambientGroundNow = RenderSettings.ambientGroundColor;

        if (waterfallAudio != null)
        {
            audioVolumeNow = waterfallAudio.volume;
            audioPitchNow = waterfallAudio.pitch;
        }

        if (rainAudio != null)
        {
            rainAudioVolumeNow = rainAudio.volume;
        }

        if (ambienceAudio != null)
        {
            ambienceAudioVolumeNow = ambienceAudio.volume;
        }

        if (nightAmbienceAudio != null)
        {
            nightAmbienceAudioVolumeNow = nightAmbienceAudio.volume;
        }
    }

    private static Light FindSun()
    {
        if (RenderSettings.sun != null) return RenderSettings.sun;

        Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (Light l in lights)
        {
            if (l.type == LightType.Directional) return l;
        }
        return null;
    }

    void Start()
    {
        EnsureSetup();

        // Terapkan cuaca awal dari Inspector langsung (tanpa transisi)
        ApplyWeatherState(currentState, true);

        // Daftarkan ke WeatherManager. Kalau manager sudah punya data cuaca,
        // dia akan langsung menimpa dengan cuaca terkini.
        if (WeatherManager.Instance != null)
        {
            WeatherManager.Instance.RegisterVisuals(this);
        }
    }

    void OnEnable()
    {
        if (setupDone) RestartLightning();
    }

    void OnDisable()
    {
        lightningRoutine = null; // coroutine otomatis berhenti saat komponen dinonaktifkan
    }

    void OnDestroy()
    {
        if (WeatherManager.Instance != null)
        {
            WeatherManager.Instance.UnregisterVisuals(this);
        }
    }

    void Update()
    {
        // Mendukung ganti cuaca lewat dropdown Inspector saat Play
        if (currentState != lastState)
        {
            ApplyWeatherState(currentState);
        }

        float k = 1f - Mathf.Exp(-transitionSpeed * Time.deltaTime);

        lightIntensityNow = Mathf.Lerp(lightIntensityNow, targetLightIntensity, k);
        lightColorNow = Color.Lerp(lightColorNow, targetLightColor, k);
        lightRotationNow = Quaternion.Slerp(lightRotationNow, targetLightRotation, k);
        shadowStrengthNow = Mathf.Lerp(shadowStrengthNow, targetShadowStrength, k);

        ambientSkyNow = Color.Lerp(ambientSkyNow, targetAmbientSky, k);
        ambientEquatorNow = Color.Lerp(ambientEquatorNow, targetAmbientEquator, k);
        ambientGroundNow = Color.Lerp(ambientGroundNow, targetAmbientGround, k);
        RenderSettings.ambientSkyColor = ambientSkyNow;
        RenderSettings.ambientEquatorColor = ambientEquatorNow;
        RenderSettings.ambientGroundColor = ambientGroundNow;

        audioVolumeNow = Mathf.Lerp(audioVolumeNow, targetAudioVolume, k);
        audioPitchNow = Mathf.Lerp(audioPitchNow, targetAudioPitch, k);
        rainAudioVolumeNow = Mathf.Lerp(rainAudioVolumeNow, targetRainAudioVolume, k);
        ambienceAudioVolumeNow = Mathf.Lerp(ambienceAudioVolumeNow, targetAmbienceAudioVolume, k);
        nightAmbienceAudioVolumeNow = Mathf.Lerp(nightAmbienceAudioVolumeNow, targetNightAmbienceAudioVolume, k);
        masterAudioGainNow = Mathf.Lerp(masterAudioGainNow, audioMuted ? 0f : 1f, 1f - Mathf.Exp(-8f * Time.deltaTime));

        lightningBoost = Mathf.MoveTowards(lightningBoost, 0f, Time.deltaTime * 8f);

        if (directionalLight != null)
        {
            directionalLight.intensity = lightIntensityNow + lightningBoost;
            directionalLight.color = lightColorNow;
            directionalLight.transform.rotation = lightRotationNow;
            directionalLight.shadowStrength = shadowStrengthNow;
        }

        if (waterfallAudio != null)
        {
            float vol = audioVolumeNow * masterAudioGainNow;
            waterfallAudio.volume = vol;
            waterfallAudio.pitch = audioPitchNow;
            if (waterfallAudio.clip != null)
            {
                if (vol > 0.005f && !waterfallAudio.isPlaying) waterfallAudio.Play();
                else if (vol <= 0.005f && waterfallAudio.isPlaying) waterfallAudio.Pause();
            }
        }

        if (rainAudio != null)
        {
            float vol = rainAudioVolumeNow * masterAudioGainNow;
            rainAudio.volume = vol;
            if (rainAudio.clip != null)
            {
                if (vol > 0.005f && !rainAudio.isPlaying) rainAudio.Play();
                else if (vol <= 0.005f && rainAudio.isPlaying) rainAudio.Pause();
            }
        }

        if (ambienceAudio != null)
        {
            float vol = ambienceAudioVolumeNow * masterAudioGainNow;
            ambienceAudio.volume = vol;
            if (ambienceAudio.clip != null)
            {
                if (vol > 0.005f && !ambienceAudio.isPlaying) ambienceAudio.Play();
                else if (vol <= 0.005f && ambienceAudio.isPlaying) ambienceAudio.Pause();
            }
        }

        if (nightAmbienceAudio != null)
        {
            nightAmbienceAudioVolumeNow = Mathf.Clamp01(nightAmbienceAudioVolumeNow);
            float vol = nightAmbienceAudioVolumeNow * masterAudioGainNow;
            nightAmbienceAudio.volume = vol;
            if (nightAmbienceAudio.clip != null)
            {
                if (vol > 0.005f && !nightAmbienceAudio.isPlaying) nightAmbienceAudio.Play();
                else if (vol <= 0.005f && nightAmbienceAudio.isPlaying) nightAmbienceAudio.Pause();
            }
        }
    }

    private WeatherProfile GetProfile(WeatherState state)
    {
        switch (state)
        {
            case WeatherState.Gerimis: return gerimis;
            case WeatherState.Badai: return badai;
            default: return cerah;
        }
    }

    private static Color MultiplyRgbKeepAlpha(Color baseColor, Color tint)
    {
        return new Color(
            baseColor.r * tint.r,
            baseColor.g * tint.g,
            baseColor.b * tint.b,
            baseColor.a);
    }

    /// <summary>
    /// Dipanggil otomatis oleh CurugTimeOfDay saat periode waktu WIB (Pagi/Siang/Sore/Malam) berubah.
    /// </summary>
    public void OnTimeOfDayChanged(CurugTimeOfDay tod, bool instant = false)
    {
        if (tod != null) timeOfDay = tod;
        ApplyWeatherState(currentState, instant);
    }

    /// <summary>
    /// Ganti kondisi cuaca. instant = true berarti tanpa transisi halus.
    /// </summary>
    public void ApplyWeatherState(WeatherState state, bool instant = false)
    {
        EnsureSetup();

        currentState = state;
        lastState = state;

        WeatherProfile p = GetProfile(state);

        // Ambil profil waktu harian (Pagi / Siang / Sore / Malam) bila CurugTimeOfDay tersedia
        TimeOfDayPeriod period = timeOfDay != null ? timeOfDay.CurrentPeriod : TimeOfDayPeriod.Siang;
        TimeOfDayProfile tp = timeOfDay != null
            ? timeOfDay.GetProfile(period)
            : new TimeOfDayProfile
            {
                sunEulerAngles = new Vector3(34f, -58f, 0f),
                lightColor = Color.white,
                lightIntensityMultiplier = 1f,
                shadowStrength = 0.85f,
                ambientSkyColor = new Color(0.26f, 0.36f, 0.44f, 1f),
                ambientEquatorColor = new Color(0.15f, 0.22f, 0.16f, 1f),
                ambientGroundColor = new Color(0.06f, 0.08f, 0.06f, 1f),
                waterAndFxTint = Color.white,
                dayAmbienceMultiplier = 1f,
                nightAmbienceMultiplier = 0f
            };

        Color fxTint = tp.waterAndFxTint;

        // 1. Hujan
        if (rainSystem != null)
        {
            rainSystem.SetTimeTint(fxTint);
            rainSystem.SetRainIntensity(state, instant);
        }

        // 2. Aliran air (dikalikan tint waktu agar saat Malam ikut teduh biru rembulan & saat Sore hangat keemasan)
        if (waterfallFlow != null)
        {
            waterfallFlow.SetWeatherIntensity(p.waterfallSpeed, MultiplyRgbKeepAlpha(p.waterfallTint, fxTint), instant);
        }
        if (riverFlow != null)
        {
            riverFlow.SetWeatherIntensity(p.riverSpeed, MultiplyRgbKeepAlpha(p.riverTint, fxTint), instant);
        }
        if (basinFlow != null)
        {
            basinFlow.SetWeatherIntensity(p.basinSpeed, MultiplyRgbKeepAlpha(p.basinTint, fxTint), instant);
        }

        // Percikan & kabut di dasar air terjun + kabut lembah full-map
        if (waterFX != null)
        {
            waterFX.SetTimeTint(fxTint);
            waterFX.SetWeather(state, instant);
        }
        if (valleyFog != null)
        {
            valleyFog.SetTimeOfDay(period, fxTint, instant);
            valleyFog.SetWeather(state, instant);
        }

        // Efek batu/tanah basah & goyangan angin vegetasi
        if (surfaceWetness != null)
        {
            surfaceWetness.SetWeather(state, instant);
        }
        if (windController != null)
        {
            windController.SetWeather(state, instant);
        }

        // 3. Cahaya, rotasi matahari/bulan, Trilight Ambient GI, & audio (dihaluskan di Update)
        targetLightIntensity = p.lightIntensity * tp.lightIntensityMultiplier;
        targetLightColor = period == TimeOfDayPeriod.Malam
            ? Color.Lerp(tp.lightColor, p.lightColor * tp.lightColor, 0.35f)
            : (p.lightColor * tp.lightColor);
        targetLightRotation = Quaternion.Euler(tp.sunEulerAngles);

        float weatherShadowMult = state == WeatherState.Badai ? 0.65f : (state == WeatherState.Gerimis ? 0.82f : 1.0f);
        targetShadowStrength = tp.shadowStrength * weatherShadowMult;

        float weatherAmbientMult = state == WeatherState.Badai ? 0.50f : (state == WeatherState.Gerimis ? 0.78f : 1.0f);
        targetAmbientSky = tp.ambientSkyColor * weatherAmbientMult;
        targetAmbientEquator = tp.ambientEquatorColor * weatherAmbientMult;
        targetAmbientGround = tp.ambientGroundColor * weatherAmbientMult;

        targetAudioVolume = p.audioVolume;
        targetAudioPitch = p.audioPitch;
        targetRainAudioVolume = p.rainAudioVolume;
        targetAmbienceAudioVolume = p.ambienceAudioVolume * tp.dayAmbienceMultiplier;
        targetNightAmbienceAudioVolume = p.ambienceAudioVolume * tp.nightAmbienceMultiplier;

        if (instant)
        {
            lightIntensityNow = targetLightIntensity;
            lightColorNow = targetLightColor;
            lightRotationNow = targetLightRotation;
            shadowStrengthNow = targetShadowStrength;

            ambientSkyNow = targetAmbientSky;
            ambientEquatorNow = targetAmbientEquator;
            ambientGroundNow = targetAmbientGround;
            RenderSettings.ambientSkyColor = ambientSkyNow;
            RenderSettings.ambientEquatorColor = ambientEquatorNow;
            RenderSettings.ambientGroundColor = ambientGroundNow;

            if (directionalLight != null)
            {
                directionalLight.intensity = lightIntensityNow;
                directionalLight.color = lightColorNow;
                directionalLight.transform.rotation = lightRotationNow;
                directionalLight.shadowStrength = shadowStrengthNow;
            }

            audioVolumeNow = targetAudioVolume;
            audioPitchNow = targetAudioPitch;
            rainAudioVolumeNow = targetRainAudioVolume;
            ambienceAudioVolumeNow = targetAmbienceAudioVolume;
            nightAmbienceAudioVolumeNow = targetNightAmbienceAudioVolume;
        }

        // 4. Kilat hanya saat Badai
        RestartLightning();

        Debug.Log($"[Curug AR] Cuaca & Waktu aktif: {state} | {period}");
    }

    private void RestartLightning()
    {
        if (lightningRoutine != null)
        {
            StopCoroutine(lightningRoutine);
            lightningRoutine = null;
        }

        if (currentState == WeatherState.Badai && enableLightning && isActiveAndEnabled)
        {
            lightningRoutine = StartCoroutine(LightningRoutine());
        }
    }

    private IEnumerator LightningRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(lightningInterval.x, lightningInterval.y));

            int flashes = Random.Range(1, 3);
            for (int i = 0; i < flashes; i++)
            {
                lightningBoost = Random.Range(1.5f, 2.5f);
                yield return new WaitForSeconds(Random.Range(0.05f, 0.12f));
            }

            if (!audioMuted && thunderAudio != null && thunderAudio.clip != null)
            {
                // Guntur datang sedikit setelah kilat
                yield return new WaitForSeconds(Random.Range(0.4f, 1.5f));
                if (!audioMuted) thunderAudio.Play();
            }
        }
    }
}
