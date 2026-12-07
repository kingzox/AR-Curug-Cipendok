using UnityEngine;

/// <summary>
/// Panel debug cuaca & waktu WIB (OnGUI) untuk pengujian di Unity Editor maupun Development Build Android.
/// Pada Release Build, komponen ini otomatis tidak melakukan apa-apa (0 overhead).
/// Menyediakan:
/// - Tombol Cuaca : Cerah / Gerimis / Badai -> WeatherManager.SetWeatherManually(0/1/2)
/// - Tombol Waktu : Pagi / Siang / Sore / Malam -> CurugTimeOfDay.SetTimeManually(0/1/2/3)
/// - Tombol Auto  : ResumeAutomatic() (cuaca satelit real-time Open-Meteo/OWM + jam WIB real-time)
/// - Slider fxScale, serta readout suhu, FPS, & jumlah partikel hidup.
/// </summary>
public class CurugWeatherDebugPanel : MonoBehaviour
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [Header("Tampilan Panel")]
    public bool startCollapsed = false;
    [Tooltip("Sembunyikan panel debug OnGUI otomatis bila Production UI (CurugUIController) aktif.")]
    public bool hideWhenProductionUIActive = true;
    public float panelWidth = 285f;
    public Vector2 panelOrigin = new Vector2(16f, 16f);

    private bool collapsed;
    private float fpsTimer;
    private int fpsFrames;
    private float fpsDisplay;
    private int cachedParticles;
    private float particleSampleTimer;

    private CurugWeatherVisuals cachedVisuals;
    private CurugTimeOfDay cachedTimeOfDay;
    private CurugWaterFX cachedWaterFX;
    private ARPlacementController cachedARPlacement;
    private ParticleSystem[] cachedParticleSystems;

    private GUIStyle boxStyle;
    private GUIStyle labelStyle;
    private GUIStyle buttonStyle;

    void Start()
    {
        collapsed = startCollapsed;
        cachedARPlacement = FindFirstObjectByType<ARPlacementController>();
    }

    void Update()
    {
        fpsFrames++;
        fpsTimer += Time.unscaledDeltaTime;
        if (fpsTimer >= 0.5f)
        {
            fpsDisplay = fpsFrames / fpsTimer;
            fpsFrames = 0;
            fpsTimer = 0f;
        }

        // Hitung total partikel hidup tiap 0,5 detik saja agar ringan
        particleSampleTimer += Time.unscaledDeltaTime;
        if (particleSampleTimer >= 0.5f)
        {
            particleSampleTimer = 0f;
            SampleLiveParticles();
        }
    }

    private void SampleLiveParticles()
    {
        if (cachedVisuals == null)
        {
            cachedVisuals = FindFirstObjectByType<CurugWeatherVisuals>();
            cachedTimeOfDay = cachedVisuals != null
                ? cachedVisuals.GetComponentInChildren<CurugTimeOfDay>(true)
                : FindFirstObjectByType<CurugTimeOfDay>();
            cachedWaterFX = cachedVisuals != null
                ? cachedVisuals.GetComponentInChildren<CurugWaterFX>(true)
                : FindFirstObjectByType<CurugWaterFX>();
            cachedParticleSystems = cachedVisuals != null
                ? cachedVisuals.GetComponentsInChildren<ParticleSystem>(true)
                : FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
        }

        int total = 0;
        if (cachedParticleSystems != null)
        {
            for (int i = 0; i < cachedParticleSystems.Length; i++)
            {
                if (cachedParticleSystems[i] != null)
                    total += cachedParticleSystems[i].particleCount;
            }
        }
        cachedParticles = total;
    }

    private void EnsureStyles()
    {
        if (boxStyle != null) return;

        // Skala font adaptif untuk layar HP ber-DPI tinggi
        int fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.017f), 12, 22);
        boxStyle = new GUIStyle(GUI.skin.box) { fontSize = fontSize, fontStyle = FontStyle.Bold };
        labelStyle = new GUIStyle(GUI.skin.label) { fontSize = fontSize };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = fontSize };
    }

    void OnGUI()
    {
        if (hideWhenProductionUIActive && CurugUIController.HasActiveInstance) return;
        EnsureStyles();

        float scale = Mathf.Clamp(Screen.height / 720f, 1f, 2.2f);
        float w = panelWidth * scale;
        float pad = 8f * scale;
        float rowH = 32f * scale;
        float x = panelOrigin.x;
        float y = panelOrigin.y;

        if (collapsed)
        {
            if (GUI.Button(new Rect(x, y, 130f * scale, rowH), "Debug Cuaca", buttonStyle))
            {
                collapsed = false;
            }
            return;
        }

        WeatherManager wm = WeatherManager.Instance;
        if (cachedVisuals == null)
        {
            cachedVisuals = wm != null && wm.weatherVisuals != null
                ? wm.weatherVisuals
                : FindFirstObjectByType<CurugWeatherVisuals>();
        }
        if (cachedTimeOfDay == null)
        {
            cachedTimeOfDay = CurugTimeOfDay.Instance != null
                ? CurugTimeOfDay.Instance
                : (cachedVisuals != null ? cachedVisuals.timeOfDay : FindFirstObjectByType<CurugTimeOfDay>());
        }
        if (cachedWaterFX == null)
        {
            cachedWaterFX = cachedVisuals != null
                ? cachedVisuals.GetComponentInChildren<CurugWaterFX>(true)
                : FindFirstObjectByType<CurugWaterFX>();
        }

        float h = rowH * 9.8f + pad * 2.2f;
        GUI.Box(new Rect(x, y, w, h), "Debug Cuaca & Waktu Curug AR", boxStyle);

        float cx = x + pad;
        float cw = w - pad * 2f;
        float cy = y + rowH * 0.88f;

        // 1. Status Cuaca + Suhu Satelit
        string stateStr = wm != null
            ? $"{wm.CurrentState} ({(wm.ManualOverride ? "Manual" : wm.activeSource)} | {wm.currentTemp:F1}°C)"
            : (cachedVisuals != null ? $"{cachedVisuals.CurrentState} (Preview)" : "Belum Spawn");
        GUI.Label(new Rect(cx, cy, cw, rowH), $"Cuaca: {stateStr}", labelStyle);
        cy += rowH * 0.82f;

        // 2. Status Waktu WIB (Pagi / Siang / Sore / Malam)
        string timeStr = cachedTimeOfDay != null
            ? $"{cachedTimeOfDay.CurrentPeriod} ({cachedTimeOfDay.CurrentHour:D2}:{cachedTimeOfDay.CurrentMinute:D2} WIB - {(cachedTimeOfDay.ManualOverride ? "Manual" : "Auto")})"
            : "Siang (Default)";
        GUI.Label(new Rect(cx, cy, cw, rowH), $"Waktu: {timeStr}", labelStyle);
        cy += rowH * 0.82f;

        // 3. FPS & Partikel
        GUI.Label(new Rect(cx, cy, cw, rowH), $"FPS: {fpsDisplay:F0} | Partikel: {cachedParticles}", labelStyle);
        cy += rowH * 0.92f;

        // 4. Tiga Tombol Cuaca (Cerah / Gerimis / Badai)
        float thirdW = (cw - pad) / 3f;
        if (GUI.Button(new Rect(cx, cy, thirdW, rowH), "Cerah", buttonStyle))
            TriggerWeather(0);
        if (GUI.Button(new Rect(cx + thirdW + pad * 0.5f, cy, thirdW, rowH), "Gerimis", buttonStyle))
            TriggerWeather(1);
        if (GUI.Button(new Rect(cx + (thirdW + pad * 0.5f) * 2f, cy, thirdW, rowH), "Badai", buttonStyle))
            TriggerWeather(2);
        cy += rowH + pad * 0.45f;

        // 5. Empat Tombol Waktu (Pagi / Siang / Sore / Malam)
        float fourthW = (cw - pad * 1.5f) / 4f;
        if (GUI.Button(new Rect(cx, cy, fourthW, rowH), "Pagi", buttonStyle))
            TriggerTimeOfDay(0);
        if (GUI.Button(new Rect(cx + (fourthW + pad * 0.5f) * 1f, cy, fourthW, rowH), "Siang", buttonStyle))
            TriggerTimeOfDay(1);
        if (GUI.Button(new Rect(cx + (fourthW + pad * 0.5f) * 2f, cy, fourthW, rowH), "Sore", buttonStyle))
            TriggerTimeOfDay(2);
        if (GUI.Button(new Rect(cx + (fourthW + pad * 0.5f) * 3f, cy, fourthW, rowH), "Malam", buttonStyle))
            TriggerTimeOfDay(3);
        cy += rowH + pad * 0.45f;

        // 6. Tombol Auto Live (Cuaca Satelit + Jam WIB) & Sembunyi
        float halfW = (cw - pad * 0.5f) * 0.5f;
        if (GUI.Button(new Rect(cx, cy, halfW, rowH), "Auto Live + WIB", buttonStyle))
        {
            if (wm != null) wm.ResumeAutomatic();
            if (cachedTimeOfDay != null) cachedTimeOfDay.ResumeAutomaticTime();
        }
        if (GUI.Button(new Rect(cx + halfW + pad * 0.5f, cy, halfW, rowH), "Sembunyi", buttonStyle))
        {
            collapsed = true;
        }
        cy += rowH + pad * 0.65f;

        // 7. Slider fxScale
        float curFx = cachedWaterFX != null ? cachedWaterFX.fxScale : 1.6f;
        GUI.Label(new Rect(cx, cy, cw, rowH * 0.8f), $"fxScale: {curFx:F2}", labelStyle);
        cy += rowH * 0.72f;

        float nextFx = GUI.HorizontalSlider(new Rect(cx, cy, cw, rowH * 0.7f), curFx, 0.2f, 5.0f);
        if (cachedWaterFX != null && !Mathf.Approximately(nextFx, curFx))
        {
            cachedWaterFX.SetFxScale(nextFx);
        }
        cy += rowH * 0.82f;

        // 8. Tombol Reset AR Placement bila di scene AR
        if (cachedARPlacement != null && GUI.Button(new Rect(cx, cy, cw, rowH), "Reset Posisi AR", buttonStyle))
        {
            cachedARPlacement.ResetPlacement();
            cachedVisuals = null;
            cachedTimeOfDay = null;
            cachedWaterFX = null;
            cachedParticleSystems = null;
        }
    }

    private void TriggerWeather(int index)
    {
        WeatherManager wm = WeatherManager.Instance;
        if (wm != null)
        {
            wm.SetWeatherManually(index);
            return;
        }

        if (cachedVisuals != null)
        {
            cachedVisuals.ApplyWeatherState((WeatherState)index);
        }
    }

    private void TriggerTimeOfDay(int periodIndex)
    {
        if (cachedTimeOfDay == null)
        {
            cachedTimeOfDay = CurugTimeOfDay.Instance != null
                ? CurugTimeOfDay.Instance
                : FindFirstObjectByType<CurugTimeOfDay>();
        }

        if (cachedTimeOfDay != null)
        {
            cachedTimeOfDay.SetTimeManually(periodIndex);
        }
    }
#endif
}
