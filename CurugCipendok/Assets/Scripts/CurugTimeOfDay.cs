using System;
using UnityEngine;

/// <summary>
/// Empat periode waktu harian mengikuti Waktu Indonesia Barat (WIB / UTC+7) di Curug Cipendok.
/// </summary>
public enum TimeOfDayPeriod
{
    Pagi,   // 05:30 - 09:30 WIB
    Siang,  // 09:30 - 15:30 WIB
    Sore,   // 15:30 - 18:00 WIB
    Malam   // 18:00 - 05:30 WIB
}

/// <summary>
/// Profil pencahayaan matahari/bulan, Trilight Ambient GI, tint air/partikel, dan pengali ambience
/// untuk satu periode waktu (Pagi / Siang / Sore / Malam).
/// </summary>
[Serializable]
public struct TimeOfDayProfile
{
    [Header("Arah & Warna Matahari / Bulan")]
    public Vector3 sunEulerAngles;
    public Color lightColor;
    [Range(0.05f, 1.5f)] public float lightIntensityMultiplier;
    [Range(0f, 1f)] public float shadowStrength;

    [Header("Trilight Ambient GI (Sky / Equator / Ground)")]
    public Color ambientSkyColor;
    public Color ambientEquatorColor;
    public Color ambientGroundColor;

    [Header("Adaptasi Warna Air & Partikel")]
    [Tooltip("Mengalikan warna air terjun, sungai, kolam, kabut, dan hujan agar menyatu dengan cahaya waktu (mis. biru rembulan saat Malam).")]
    public Color waterAndFxTint;

    [Header("Pengali Audio Ambience")]
    [Range(0f, 1.5f)] public float dayAmbienceMultiplier;
    [Range(0f, 1.5f)] public float nightAmbienceMultiplier;
}

/// <summary>
/// Mengatur siklus waktu real-time mengikuti jam WIB (UTC+7) di Curug Cipendok (Pagi, Siang, Sore, Malam),
/// lengkap dengan mode manual untuk keperluan demo/sidang.
/// Bekerja sama dengan CurugWeatherVisuals agar waktu harian dan kondisi cuaca (Cerah/Gerimis/Badai)
/// berpadu secara halus tanpa menambah draw call di perangkat mobile AR.
/// </summary>
public class CurugTimeOfDay : MonoBehaviour
{
    public static CurugTimeOfDay Instance { get; private set; }

    [Header("Sinkronisasi Waktu WIB (UTC+7)")]
    [Tooltip("Jika aktif, waktu mengikuti jam WIB (UTC+7) secara otomatis kecuali sedang di-override manual.")]
    public bool autoSyncWib = true;
    [Tooltip("Interval pengecekan jam WIB dalam detik (hemat CPU, 0 alokasi per frame).")]
    public float checkIntervalSeconds = 10f;

    [Header("Controller Visual Terhubung")]
    public CurugWeatherVisuals weatherVisuals;

    [Header("Profil Waktu Harian")]
    public TimeOfDayProfile pagi = new TimeOfDayProfile
    {
        sunEulerAngles = new Vector3(25f, 65f, 0f),
        lightColor = new Color(1.00f, 0.90f, 0.75f, 1f),
        lightIntensityMultiplier = 0.88f,
        shadowStrength = 0.82f,
        ambientSkyColor = new Color(0.30f, 0.39f, 0.48f, 1f),
        ambientEquatorColor = new Color(0.20f, 0.24f, 0.19f, 1f),
        ambientGroundColor = new Color(0.07f, 0.08f, 0.06f, 1f),
        waterAndFxTint = new Color(1.00f, 0.96f, 0.90f, 1f),
        dayAmbienceMultiplier = 1.15f,
        nightAmbienceMultiplier = 0.0f
    };

    public TimeOfDayProfile siang = new TimeOfDayProfile
    {
        sunEulerAngles = new Vector3(52f, -42f, 0f),
        lightColor = new Color(1.00f, 0.97f, 0.90f, 1f),
        lightIntensityMultiplier = 1.00f,
        shadowStrength = 0.85f,
        ambientSkyColor = new Color(0.26f, 0.36f, 0.44f, 1f),
        ambientEquatorColor = new Color(0.15f, 0.22f, 0.16f, 1f),
        ambientGroundColor = new Color(0.06f, 0.08f, 0.06f, 1f),
        waterAndFxTint = Color.white,
        dayAmbienceMultiplier = 1.00f,
        nightAmbienceMultiplier = 0.0f
    };

    public TimeOfDayProfile sore = new TimeOfDayProfile
    {
        sunEulerAngles = new Vector3(21f, -74f, 0f),
        lightColor = new Color(1.00f, 0.74f, 0.48f, 1f),
        lightIntensityMultiplier = 0.82f,
        shadowStrength = 0.88f,
        ambientSkyColor = new Color(0.36f, 0.27f, 0.35f, 1f),
        ambientEquatorColor = new Color(0.25f, 0.18f, 0.14f, 1f),
        ambientGroundColor = new Color(0.08f, 0.06f, 0.05f, 1f),
        waterAndFxTint = new Color(1.00f, 0.88f, 0.76f, 1f),
        dayAmbienceMultiplier = 0.80f,
        nightAmbienceMultiplier = 0.22f
    };

    public TimeOfDayProfile malam = new TimeOfDayProfile
    {
        sunEulerAngles = new Vector3(40f, 32f, 0f),
        lightColor = new Color(0.45f, 0.62f, 0.92f, 1f),
        lightIntensityMultiplier = 0.24f,
        shadowStrength = 0.72f,
        ambientSkyColor = new Color(0.07f, 0.12f, 0.22f, 1f),
        ambientEquatorColor = new Color(0.05f, 0.08f, 0.14f, 1f),
        ambientGroundColor = new Color(0.02f, 0.03f, 0.05f, 1f),
        waterAndFxTint = new Color(0.46f, 0.56f, 0.72f, 1f),
        dayAmbienceMultiplier = 0.0f,
        nightAmbienceMultiplier = 1.00f
    };

    [Header("Status Waktu Aktif")]
    [SerializeField] private TimeOfDayPeriod currentPeriod = TimeOfDayPeriod.Siang;
    [SerializeField] private int currentHour = 12;
    [SerializeField] private int currentMinute = 0;

    private TimeOfDayPeriod lastInspectorPeriod = TimeOfDayPeriod.Siang;
    private float checkTimer;

    public TimeOfDayPeriod CurrentPeriod => currentPeriod;
    public int CurrentHour => currentHour;
    public int CurrentMinute => currentMinute;
    public bool ManualOverride { get; private set; }
    public string FormattedWibTime => $"{currentHour:D2}:{currentMinute:D2} WIB";

    public event Action<TimeOfDayPeriod, int, int, bool> OnTimeOfDayUpdated;

    void Awake()
    {
        if (Instance == null) Instance = this;
        if (weatherVisuals == null) weatherVisuals = GetComponent<CurugWeatherVisuals>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        if (weatherVisuals == null)
        {
            weatherVisuals = GetComponent<CurugWeatherVisuals>();
            if (weatherVisuals == null) weatherVisuals = FindFirstObjectByType<CurugWeatherVisuals>();
        }

        if (autoSyncWib && !ManualOverride)
        {
            SyncWithWibClock(instant: true);
        }
        else
        {
            ApplyPeriod(currentPeriod, instant: true);
        }
    }

    void Update()
    {
        // Mendukung perubahan dropdown di Inspector saat Play Mode
        if (currentPeriod != lastInspectorPeriod)
        {
            ManualOverride = true;
            ApplyPeriod(currentPeriod, instant: false);
        }

        if (!autoSyncWib || ManualOverride) return;

        checkTimer += Time.unscaledDeltaTime;
        if (checkTimer >= checkIntervalSeconds)
        {
            checkTimer = 0f;
            SyncWithWibClock(instant: false);
        }
    }

    public static DateTime GetWibNow()
    {
        return DateTime.UtcNow.AddHours(7.0);
    }

    public static TimeOfDayPeriod ClassifyWibHour(float hourFloat)
    {
        if (hourFloat >= 5.5f && hourFloat < 9.5f)
            return TimeOfDayPeriod.Pagi;
        if (hourFloat >= 9.5f && hourFloat < 15.5f)
            return TimeOfDayPeriod.Siang;
        if (hourFloat >= 15.5f && hourFloat < 18.0f)
            return TimeOfDayPeriod.Sore;
        return TimeOfDayPeriod.Malam;
    }

    public TimeOfDayProfile GetProfile(TimeOfDayPeriod period)
    {
        switch (period)
        {
            case TimeOfDayPeriod.Pagi:  return pagi;
            case TimeOfDayPeriod.Sore:  return sore;
            case TimeOfDayPeriod.Malam: return malam;
            default:                    return siang;
        }
    }

    public TimeOfDayProfile GetCurrentProfile()
    {
        return GetProfile(currentPeriod);
    }

    /// <summary>
    /// Sinkronkan periode waktu dengan jam WIB (UTC+7) saat ini.
    /// </summary>
    public void SyncWithWibClock(bool instant = false)
    {
        DateTime wib = GetWibNow();
        currentHour = wib.Hour;
        currentMinute = wib.Minute;
        float hourFloat = currentHour + currentMinute / 60f;
        TimeOfDayPeriod detected = ClassifyWibHour(hourFloat);

        if (instant || detected != currentPeriod)
        {
            ApplyPeriod(detected, instant);
        }
    }

    /// <summary>
    /// Terapkan periode waktu tertentu (0 = Pagi, 1 = Siang, 2 = Sore, 3 = Malam) untuk mode demo/sidang.
    /// </summary>
    public void SetTimeManually(int periodIndex)
    {
        if (!Enum.IsDefined(typeof(TimeOfDayPeriod), periodIndex)) return;
        SetTimeManually((TimeOfDayPeriod)periodIndex);
    }

    public void SetTimeManually(TimeOfDayPeriod period, bool instant = false)
    {
        ManualOverride = true;
        switch (period)
        {
            case TimeOfDayPeriod.Pagi:  currentHour = 7;  currentMinute = 15; break;
            case TimeOfDayPeriod.Siang: currentHour = 12; currentMinute = 30; break;
            case TimeOfDayPeriod.Sore:  currentHour = 16; currentMinute = 45; break;
            case TimeOfDayPeriod.Malam: currentHour = 21; currentMinute = 0;  break;
        }
        ApplyPeriod(period, instant);
    }

    /// <summary>
    /// Kembali ke sinkronisasi waktu otomatis mengikuti jam WIB (UTC+7).
    /// </summary>
    public void ResumeAutomaticTime()
    {
        ManualOverride = false;
        checkTimer = 0f;
        SyncWithWibClock(instant: false);
    }

    private void ApplyPeriod(TimeOfDayPeriod period, bool instant)
    {
        currentPeriod = period;
        lastInspectorPeriod = period;

        if (weatherVisuals == null)
        {
            weatherVisuals = GetComponent<CurugWeatherVisuals>();
            if (weatherVisuals == null) weatherVisuals = FindFirstObjectByType<CurugWeatherVisuals>();
        }

        if (weatherVisuals != null)
        {
            weatherVisuals.OnTimeOfDayChanged(this, instant);
        }

        OnTimeOfDayUpdated?.Invoke(currentPeriod, currentHour, currentMinute, ManualOverride);
        Debug.Log($"[Curug AR] Waktu aktif: {period} ({currentHour:D2}:{currentMinute:D2} WIB, {(ManualOverride ? "Manual" : "Auto WIB")})");
    }
}
