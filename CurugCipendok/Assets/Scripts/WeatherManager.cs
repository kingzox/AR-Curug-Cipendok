using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Model data response OpenWeatherMap (hanya field yang dipakai).
/// Catatan: "rain":{"1h":x} tidak bisa dipetakan JsonUtility (nama field tidak boleh diawali angka),
/// jadi curah hujan di-parse manual di ParseRainMmPerHour().
/// </summary>
[Serializable]
public class OpenWeatherResponse
{
    public WeatherDesc[] weather;
    public MainData main;
    public string name;
}

[Serializable]
public class WeatherDesc
{
    public int id;              // kode kondisi OpenWeatherMap (2xx petir, 3xx gerimis, 5xx hujan, 800 cerah)
    public string main;
    public string description;
    public string icon;
}

[Serializable]
public class MainData
{
    public float temp;
    public float humidity;
}

/// <summary>
/// Model data response Open-Meteo API (gratis 100% tanpa API key, data model cuaca & satelit real-time).
/// </summary>
[Serializable]
public class OpenMeteoResponse
{
    public OpenMeteoCurrent current;
}

[Serializable]
public class OpenMeteoCurrent
{
    public string time;
    public float temperature_2m;
    public float relative_humidity_2m;
    public float precipitation;
    public float rain;
    public float wind_speed_10m;
    public int weather_code;
    public int is_day;
}

public enum WeatherSyncState
{
    Idle,
    Syncing,
    Live,
    CachedOffline,
    OfflineNoCache
}

public readonly struct ParsedWeatherSnapshot
{
    public readonly bool IsValid;
    public readonly float TemperatureC;
    public readonly float HumidityPercent;
    public readonly float RainMmPerHour;
    public readonly float WindKmh;
    public readonly int WeatherCode;
    public readonly WeatherState State;
    public readonly string SourceLabel;

    public ParsedWeatherSnapshot(
        bool isValid, float tempC, float humidity, float rainMm,
        float windKmh, int code, WeatherState state, string sourceLabel)
    {
        IsValid = isValid;
        TemperatureC = tempC;
        HumidityPercent = humidity;
        RainMmPerHour = rainMm;
        WindKmh = windKmh;
        WeatherCode = code;
        State = state;
        SourceLabel = sourceLabel;
    }
}

/// <summary>
/// Mengambil data cuaca real-time untuk koordinat Curug Cipendok (-7.3486, 109.1367):
/// - Bila apiKey OpenWeatherMap diisi, menggunakan OpenWeatherMap API.
/// - Bila apiKey masih kosong / placeholder ("sample_or_your_api_key"), otomatis menggunakan
///   Open-Meteo Satellite/Forecast API (100% gratis tanpa API key).
/// Punya cache lokal (batas umur 3 jam) untuk kondisi sinyal buruk di lapangan,
/// serta mode manual untuk keperluan demo/sidang.
/// </summary>
public class WeatherManager : MonoBehaviour
{
    public static WeatherManager Instance { get; private set; }

    [Header("API Config (OpenWeatherMap & Open-Meteo Fallback)")]
    [Tooltip("Opsional: API Key dari openweathermap.org. Jika dibiarkan kosong/placeholder, otomatis memakai Open-Meteo Live tanpa API key.")]
    public string apiKey = "sample_or_your_api_key";
    [Tooltip("Jika aktif, otomatis menarik cuaca real-time dari satelit/model Open-Meteo saat apiKey belum diisi.")]
    public bool useOpenMeteoWhenNoApiKey = true;
    public float latitude = -7.3486f;   // Koordinat Curug Cipendok, Banyumas
    public float longitude = 109.1367f;
    public float fetchIntervalMinutes = 15f;
    public float requestTimeoutSeconds = 10f;

    [Header("Klasifikasi Cuaca")]
    [Tooltip("Di atas nilai ini (mm/jam) dianggap Gerimis")]
    public float drizzleThresholdMmPerHour = 0.1f;
    [Tooltip("Di atas nilai ini (mm/jam) dianggap Badai. 7.6 = batas hujan lebat standar AMS.")]
    public float stormThresholdMmPerHour = 7.6f;
    [Tooltip("Cache cuaca yang lebih tua dari ini (jam) diabaikan. 0 = tanpa batas.")]
    public float cacheMaxAgeHours = 3f;

    [Header("Controller Visual Terhubung")]
    [Tooltip("Terisi otomatis saat curug di-spawn (CurugWeatherVisuals mendaftarkan dirinya sendiri).")]
    public CurugWeatherVisuals weatherVisuals;

    [Header("Informasi Cuaca Terkini (Read Only)")]
    public string currentCondition = "Cerah";
    public float currentTemp = 24.5f;
    public float currentHumidity = 82f;
    public float currentRainMmPerHour = 0f;
    public float currentWindKmh = 6f;
    public int currentWeatherCode = 0;
    public string activeSource = "Menunggu...";

    /// <summary>Cuaca yang sedang diterapkan (dari API/cache atau manual).</summary>
    public WeatherState CurrentState { get; private set; } = WeatherState.Cerah;
    /// <summary>True kalau sudah ada data cuaca (API/cache/manual) yang pernah diterapkan.</summary>
    public bool HasState { get; private set; }
    /// <summary>True kalau cuaca sedang dikunci manual (mode demo).</summary>
    public bool ManualOverride { get; private set; }
    /// <summary>Status sinkronisasi satelit/jaringan untuk ditampilkan oleh UI.</summary>
    public WeatherSyncState SyncState { get; private set; } = WeatherSyncState.Idle;
    /// <summary>Usia cache cuaca terakhir dalam menit (-1 jika belum ada cache).</summary>
    public int CacheAgeMinutes { get; private set; } = -1;
    /// <summary>True jika cache lokal tersedia dan belum kedaluwarsa.</summary>
    public bool HasValidCache { get; private set; }
    /// <summary>Pesan error terakhir (bersih, ramah pengguna).</summary>
    public string LastErrorMessage { get; private set; } = string.Empty;

    public event Action<WeatherManager> OnWeatherChanged;
    public event Action<WeatherSyncState> OnSyncStateChanged;

    private WeatherState apiState = WeatherState.Cerah;
    private bool hasApiState;
    private bool isFetching;

    private const string CACHE_WEATHER_KEY = "CACHED_CURUG_WEATHER";
    private const string CACHE_TIME_KEY = "CACHED_CURUG_WEATHER_TIME";

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        // Load cache terakhir jika ada dan belum basi
        LoadCachedWeather();

        // Mulai rutinitas polling cuaca
        StartCoroutine(WeatherPollingRoutine());
    }

    IEnumerator WeatherPollingRoutine()
    {
        while (true)
        {
            yield return StartCoroutine(FetchWeatherData());
            yield return new WaitForSeconds(fetchIntervalMinutes * 60f);
        }
    }

    public void RefreshWeatherNow()
    {
        if (!isFetching && isActiveAndEnabled)
        {
            StartCoroutine(FetchWeatherData());
        }
    }

    private void SetSyncState(WeatherSyncState next)
    {
        if (SyncState == next) return;
        SyncState = next;
        OnSyncStateChanged?.Invoke(SyncState);
    }

    public IEnumerator FetchWeatherData()
    {
        if (isFetching) yield break;

        bool hasOwmKey = !string.IsNullOrEmpty(apiKey) && apiKey != "sample_or_your_api_key";

        if (!hasOwmKey && !useOpenMeteoWhenNoApiKey)
        {
            activeSource = "Simulasi Manual";
            SetSyncState(WeatherSyncState.Idle);
            Debug.LogWarning("[WeatherManager] Mode Simulasi: API key belum diisi dan Open-Meteo dimatikan.");
            yield break;
        }

        isFetching = true;
        LastErrorMessage = string.Empty;
        SetSyncState(WeatherSyncState.Syncing);

        // PENTING: pakai InvariantCulture. Di HP dengan bahasa Indonesia, float.ToString()
        // menghasilkan koma ("-7,3486") dan itu merusak URL.
        string lat = latitude.ToString("F4", CultureInfo.InvariantCulture);
        string lon = longitude.ToString("F4", CultureInfo.InvariantCulture);

        string url = hasOwmKey
            ? $"https://api.openweathermap.org/data/2.5/weather?lat={lat}&lon={lon}&appid={apiKey}&units=metric"
            : $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&current=temperature_2m,relative_humidity_2m,precipitation,rain,wind_speed_10m,weather_code,is_day&timezone=Asia%2FJakarta";

        try
        {
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                request.timeout = Mathf.CeilToInt(requestTimeoutSeconds);
                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    string json = request.downloadHandler.text;
                    if (ParseAndApplyWeather(json, fromCache: false))
                    {
                        SaveCache(json);
                        CacheAgeMinutes = 0;
                        HasValidCache = true;
                        SetSyncState(WeatherSyncState.Live);
                    }
                    else
                    {
                        LastErrorMessage = "Format data cuaca satelit tidak valid.";
                        FallbackToCacheOnFailure();
                    }
                }
                else
                {
                    LastErrorMessage = "Tidak dapat menjangkau server cuaca Open-Meteo.";
                    Debug.LogWarning($"[WeatherManager] Gagal menarik data cuaca ({request.error}). Mencoba cache.");
                    FallbackToCacheOnFailure();
                }
            }
        }
        finally
        {
            isFetching = false;
        }
    }

    private void FallbackToCacheOnFailure()
    {
        if (LoadCachedWeather())
        {
            SetSyncState(WeatherSyncState.CachedOffline);
        }
        else
        {
            SetSyncState(WeatherSyncState.OfflineNoCache);
            OnWeatherChanged?.Invoke(this);
        }
    }

    bool ParseAndApplyWeather(string json, bool fromCache = false)
    {
        if (string.IsNullOrEmpty(json)) return false;

        try
        {
            // Deteksi apakah response berasal dari Open-Meteo atau OpenWeatherMap
            if (json.IndexOf("\"weather_code\"", StringComparison.Ordinal) >= 0)
            {
                return ParseOpenMeteoJson(json, fromCache);
            }

            OpenWeatherResponse data = JsonUtility.FromJson<OpenWeatherResponse>(json);

            int weatherId = 0;
            if (data != null && data.weather != null && data.weather.Length > 0)
            {
                weatherId = data.weather[0].id;
            }
            if (data != null && data.main != null)
            {
                currentTemp = data.main.temp;
                currentHumidity = data.main.humidity;
            }

            float rain = ParseRainMmPerHour(json);
            currentRainMmPerHour = rain;
            currentWeatherCode = weatherId;

            WeatherState state = Classify(weatherId, rain);
            activeSource = fromCache ? "Cache (OWM)" : "OpenWeatherMap Live";
            UpdateConditionAndApply(state);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[WeatherManager] Error parsing weather: {ex.Message}");
            return false;
        }
    }

    private bool ParseOpenMeteoJson(string json, bool fromCache)
    {
        ParsedWeatherSnapshot snap = ParseOpenMeteoSnapshot(json, fromCache, drizzleThresholdMmPerHour, stormThresholdMmPerHour);
        if (!snap.IsValid) return false;

        currentTemp = snap.TemperatureC;
        currentHumidity = snap.HumidityPercent;
        currentRainMmPerHour = snap.RainMmPerHour;
        currentWindKmh = snap.WindKmh;
        currentWeatherCode = snap.WeatherCode;
        activeSource = snap.SourceLabel;

        Debug.Log(
            $"[WeatherManager] Data satelit/model {activeSource} Curug Cipendok ({latitude:F4}, {longitude:F4}): " +
            $"{currentTemp:F1}°C, RH {currentHumidity:F0}%, hujan {currentRainMmPerHour:F2} mm, angin {currentWindKmh:F1} km/j, WMO {currentWeatherCode} -> {snap.State}");

        UpdateConditionAndApply(snap.State);
        return true;
    }

    /// <summary>
    /// Pure static parser untuk response Open-Meteo (dipakai runtime & unit test).
    /// Tidak bergantung pada Unity JsonUtility native icall sehingga deterministik di Android IL2CPP maupun NUnit.
    /// </summary>
    public static ParsedWeatherSnapshot ParseOpenMeteoSnapshot(
        string json, bool fromCache = false,
        float drizzleThreshold = 0.1f, float stormThreshold = 7.6f)
    {
        if (string.IsNullOrEmpty(json))
            return default;

        int currentKeyIdx = json.IndexOf("\"current\"", StringComparison.Ordinal);
        if (currentKeyIdx < 0)
            return default;

        int blockStart = json.IndexOf('{', currentKeyIdx);
        if (blockStart < 0)
            return default;

        int blockEnd = json.IndexOf('}', blockStart);
        if (blockEnd <= blockStart)
            return default;

        string block = json.Substring(blockStart, blockEnd - blockStart + 1);

        if (!TryReadJsonFloat(block, "temperature_2m", out float tempC) ||
            !TryReadJsonInt(block, "weather_code", out int weatherCode))
        {
            return default;
        }

        float humidity = TryReadJsonFloat(block, "relative_humidity_2m", out float rhVal) ? rhVal : 82f;
        float precip = TryReadJsonFloat(block, "precipitation", out float pVal) ? pVal : 0f;
        float rain = TryReadJsonFloat(block, "rain", out float rVal) ? rVal : 0f;
        float windRaw = TryReadJsonFloat(block, "wind_speed_10m", out float wVal) ? wVal : 6f;

        float rainMm = Mathf.Max(precip, rain);
        float wind = windRaw > 0f ? windRaw : 6f;
        WeatherState state = ClassifyWmoCodeStatic(weatherCode, rainMm, drizzleThreshold, stormThreshold);
        string source = fromCache ? "Cache (Open-Meteo)" : "Open-Meteo Live";

        return new ParsedWeatherSnapshot(
            true,
            tempC,
            humidity,
            rainMm,
            wind,
            weatherCode,
            state,
            source);
    }

    private static bool TryReadJsonFloat(string block, string key, out float value)
    {
        value = 0f;
        if (!TryExtractJsonToken(block, key, out string token))
            return false;
        return float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryReadJsonInt(string block, string key, out int value)
    {
        value = 0;
        if (!TryExtractJsonToken(block, key, out string token))
            return false;
        if (int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            return true;
        if (float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out float asFloat))
        {
            value = Mathf.RoundToInt(asFloat);
            return true;
        }
        return false;
    }

    private static bool TryExtractJsonToken(string block, string key, out string token)
    {
        token = null;
        string pattern = "\"" + key + "\"";
        int keyIdx = block.IndexOf(pattern, StringComparison.Ordinal);
        if (keyIdx < 0) return false;

        int colonIdx = block.IndexOf(':', keyIdx + pattern.Length);
        if (colonIdx < 0) return false;

        int start = colonIdx + 1;
        while (start < block.Length && char.IsWhiteSpace(block[start])) start++;
        if (start >= block.Length) return false;

        int end = start;
        while (end < block.Length && block[end] != ',' && block[end] != '}' && !char.IsWhiteSpace(block[end]))
            end++;

        if (end <= start) return false;
        token = block.Substring(start, end - start).Trim('"');
        return token.Length > 0;
    }

    public static bool IsCacheValidStatic(long savedAtUnixSeconds, long nowUnixSeconds, float maxAgeHours, out int ageMinutes)
    {
        if (savedAtUnixSeconds <= 0 || nowUnixSeconds < savedAtUnixSeconds)
        {
            ageMinutes = -1;
            return false;
        }

        double ageSec = nowUnixSeconds - savedAtUnixSeconds;
        ageMinutes = Mathf.Max(0, Mathf.FloorToInt((float)(ageSec / 60.0)));
        if (maxAgeHours <= 0f) return true;
        return (ageSec / 3600.0) <= maxAgeHours;
    }

    public static WeatherState ClassifyWmoCodeStatic(
        int wmoCode, float rainMm,
        float drizzleThreshold = 0.1f, float stormThreshold = 7.6f)
    {
        bool thunderstorm = wmoCode >= 95;
        bool heavyRain = wmoCode == 65 || wmoCode == 67 || wmoCode == 82;
        bool drizzleOrModerateRain =
            (wmoCode >= 51 && wmoCode <= 67) ||
            (wmoCode >= 80 && wmoCode <= 81) ||
            wmoCode == 45 || wmoCode == 48;

        if (thunderstorm || heavyRain || rainMm >= stormThreshold)
            return WeatherState.Badai;

        if (drizzleOrModerateRain || rainMm > drizzleThreshold)
            return WeatherState.Gerimis;

        return WeatherState.Cerah;
    }

    private void UpdateConditionAndApply(WeatherState state)
    {
        if (state == WeatherState.Badai) currentCondition = "Hujan Lebat / Badai";
        else if (state == WeatherState.Gerimis) currentCondition = "Gerimis / Hujan Ringan";
        else currentCondition = "Cerah";

        apiState = state;
        hasApiState = true;

        // Kalau sedang mode manual (demo), data API disimpan tapi tidak menimpa pilihan manual
        if (!ManualOverride)
        {
            ApplyState(state);
        }
    }

    /// <summary>
    /// Klasifikasi kode WMO standar internasional (Open-Meteo):
    /// - 95, 96, 99 : Badai petir (Thunderstorm) -> Badai
    /// - 65, 67, 82 : Hujan lebat / hujan badai deras -> Badai
    /// - 51..63, 66, 80, 81 : Gerimis / hujan ringan-sedang -> Gerimis
    /// - 45, 48 : Kabut pegunungan tebal -> Gerimis (berkabut)
    /// - 0, 1, 2, 3 : Cerah / berawan kering -> Cerah
    /// </summary>
    WeatherState ClassifyWmoCode(int wmoCode, float rainMm)
    {
        return ClassifyWmoCodeStatic(wmoCode, rainMm, drizzleThresholdMmPerHour, stormThresholdMmPerHour);
    }

    /// <summary>
    /// Kode kondisi OpenWeatherMap lebih andal daripada curah hujan saja,
    /// karena field "rain" sering tidak dikirim walau sedang hujan.
    /// </summary>
    WeatherState Classify(int id, float rainMmPerHour)
    {
        bool thunderstorm = id >= 200 && id < 300;
        bool heavyRain = id == 502 || id == 503 || id == 504 || id == 522 || id == 531;
        bool anyRain = (id >= 300 && id < 600) || rainMmPerHour > drizzleThresholdMmPerHour;

        if (thunderstorm || heavyRain || rainMmPerHour >= stormThresholdMmPerHour)
            return WeatherState.Badai;

        if (anyRain)
            return WeatherState.Gerimis;

        return WeatherState.Cerah;
    }

    static float ParseRainMmPerHour(string json)
    {
        // Format: "rain":{"1h":3.5}
        int rainIdx = json.IndexOf("\"rain\":", StringComparison.Ordinal);
        if (rainIdx < 0) return 0f;

        int blockEnd = json.IndexOf('}', rainIdx);
        if (blockEnd < 0) return 0f;

        int keyIdx = json.IndexOf("\"1h\":", rainIdx, StringComparison.Ordinal);
        if (keyIdx < 0 || keyIdx > blockEnd) return 0f;

        int start = keyIdx + 5;
        int end = json.IndexOfAny(new[] { ',', '}' }, start);
        if (end < 0) return 0f;

        string number = json.Substring(start, end - start).Trim();
        float value;
        return float.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ? value : 0f;
    }

    void ApplyState(WeatherState state)
    {
        CurrentState = state;
        HasState = true;

        if (state == WeatherState.Badai) currentCondition = "Hujan Lebat / Badai";
        else if (state == WeatherState.Gerimis) currentCondition = "Gerimis / Hujan Ringan";
        else currentCondition = "Cerah";

        if (weatherVisuals != null)
        {
            weatherVisuals.ApplyWeatherState(state);
        }

        OnWeatherChanged?.Invoke(this);
    }

    // ---------------- Cache ----------------

    void SaveCache(string json)
    {
        PlayerPrefs.SetString(CACHE_WEATHER_KEY, json);
        PlayerPrefs.SetString(CACHE_TIME_KEY,
            DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
    }

    bool LoadCachedWeather()
    {
        if (!PlayerPrefs.HasKey(CACHE_WEATHER_KEY))
        {
            HasValidCache = false;
            CacheAgeMinutes = -1;
            return false;
        }

        long savedAt = 0;
        long.TryParse(PlayerPrefs.GetString(CACHE_TIME_KEY, "0"),
            NumberStyles.Integer, CultureInfo.InvariantCulture, out savedAt);

        int ageMins;
        if (!IsCacheValidStatic(savedAt, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), cacheMaxAgeHours, out ageMins))
        {
            HasValidCache = false;
            CacheAgeMinutes = ageMins;
            Debug.Log("[WeatherManager] Cache cuaca sudah basi, diabaikan.");
            return false;
        }

        CacheAgeMinutes = ageMins;
        HasValidCache = true;
        return ParseAndApplyWeather(PlayerPrefs.GetString(CACHE_WEATHER_KEY), fromCache: true);
    }

    // ---------------- Integrasi dengan objek yang di-spawn saat runtime ----------------

    /// <summary>
    /// Dipanggil CurugWeatherVisuals saat Start(). Penting untuk AR: curug di-Instantiate saat runtime,
    /// jadi referensi dari scene tidak mungkin menunjuk ke clone-nya.
    /// </summary>
    public void RegisterVisuals(CurugWeatherVisuals visuals)
    {
        weatherVisuals = visuals;

        if (visuals != null && HasState)
        {
            visuals.ApplyWeatherState(CurrentState, true);
        }
    }

    public void UnregisterVisuals(CurugWeatherVisuals visuals)
    {
        if (weatherVisuals == visuals)
        {
            weatherVisuals = null;
        }
    }

    // ---------------- Kontrol manual (demo / sidang) ----------------

    /// <summary>
    /// Untuk tombol demo: 0 = Cerah, 1 = Gerimis, 2 = Badai.
    /// Hubungkan ke OnClick Button. Selama mode manual aktif, data API tidak menimpa pilihan ini.
    /// </summary>
    public void SetWeatherManually(int stateIndex)
    {
        if (!Enum.IsDefined(typeof(WeatherState), stateIndex))
        {
            Debug.LogWarning($"[WeatherManager] Index cuaca tidak valid: {stateIndex}");
            return;
        }

        ManualOverride = true;
        ApplyState((WeatherState)stateIndex);
    }

    /// <summary>
    /// Kembali ke cuaca otomatis dari API (hubungkan ke tombol "Auto").
    /// </summary>
    public void ResumeAutomatic()
    {
        ManualOverride = false;

        if (hasApiState)
        {
            ApplyState(apiState);
        }
        else
        {
            StartCoroutine(FetchWeatherData());
        }
    }
}
