#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// EditMode Unit Tests untuk logika inti aplikasi AR Curug Cipendok:
/// - Parsing & klasifikasi cuaca Open-Meteo (WMO codes & batas hujan)
/// - Validasi & masa berlaku cache offline (batas 3 jam)
/// - Klasifikasi periode waktu WIB (Pagi / Siang / Sore / Malam)
/// - Batas skala AR (0.15 M - 2.4 M) dan konversi normalized ruler
/// - State machine navigasi & micro-interaction CurugAppState
/// - Kurva animasi EaseOutCubic
/// </summary>
public class CurugCoreUnitTests
{
    // ===== 1. OPEN-METEO PARSING & WMO CLASSIFICATION =====

    [Test]
    public void ParseOpenMeteo_ValidDrizzlePayload_ExtractsAllMetrics()
    {
        string json = "{\"current\":{\"time\":\"2026-11-19T20:00\",\"temperature_2m\":21.9,\"relative_humidity_2m\":99,\"precipitation\":0.2,\"rain\":0.2,\"wind_speed_10m\":7.4,\"weather_code\":53,\"is_day\":0}}";

        ParsedWeatherSnapshot snap = WeatherManager.ParseOpenMeteoSnapshot(json, fromCache: false);

        Assert.IsTrue(snap.IsValid);
        Assert.AreEqual(21.9f, snap.TemperatureC, 0.01f);
        Assert.AreEqual(99f, snap.HumidityPercent, 0.01f);
        Assert.AreEqual(0.2f, snap.RainMmPerHour, 0.01f);
        Assert.AreEqual(7.4f, snap.WindKmh, 0.01f);
        Assert.AreEqual(53, snap.WeatherCode);
        Assert.AreEqual(WeatherState.Gerimis, snap.State);
        Assert.AreEqual("Open-Meteo Live", snap.SourceLabel);
    }

    [Test]
    public void ParseOpenMeteo_RealLiveCurugPayloadWithCacheFlag_ExtractsAllMetrics()
    {
        string realJson = "{\"latitude\":-7.375,\"longitude\":109.125,\"timezone\":\"Asia/Jakarta\",\"current\":{\"time\":\"2026-11-20T11:15\",\"interval\":900,\"temperature_2m\":26.5,\"relative_humidity_2m\":76,\"precipitation\":0.4,\"rain\":0.0,\"wind_speed_10m\":9.6,\"weather_code\":80,\"is_day\":1}}";

        ParsedWeatherSnapshot snap = WeatherManager.ParseOpenMeteoSnapshot(realJson, fromCache: true);

        Assert.IsTrue(snap.IsValid);
        Assert.AreEqual(26.5f, snap.TemperatureC, 0.01f);
        Assert.AreEqual(76f, snap.HumidityPercent, 0.01f);
        Assert.AreEqual(0.4f, snap.RainMmPerHour, 0.01f);
        Assert.AreEqual(9.6f, snap.WindKmh, 0.01f);
        Assert.AreEqual(80, snap.WeatherCode);
        Assert.AreEqual(WeatherState.Gerimis, snap.State);
        Assert.AreEqual("Cache (Open-Meteo)", snap.SourceLabel);
    }

    [Test]
    public void ParseOpenMeteo_InvalidOrEmptyJson_ReturnsInvalidSafely()
    {
        Assert.IsFalse(WeatherManager.ParseOpenMeteoSnapshot(null).IsValid);
        Assert.IsFalse(WeatherManager.ParseOpenMeteoSnapshot("").IsValid);
        Assert.IsFalse(WeatherManager.ParseOpenMeteoSnapshot("{invalid json").IsValid);
        Assert.IsFalse(WeatherManager.ParseOpenMeteoSnapshot("{}").IsValid);
    }

    [TestCase(0, 0f, WeatherState.Cerah)]
    [TestCase(3, 0f, WeatherState.Cerah)]
    [TestCase(45, 0f, WeatherState.Gerimis)]
    [TestCase(53, 0.2f, WeatherState.Gerimis)]
    [TestCase(61, 1.5f, WeatherState.Gerimis)]
    [TestCase(65, 5.0f, WeatherState.Badai)]
    [TestCase(82, 4.0f, WeatherState.Badai)]
    [TestCase(95, 2.0f, WeatherState.Badai)]
    [TestCase(0, 8.2f, WeatherState.Badai)]
    [TestCase(0, 0.3f, WeatherState.Gerimis)]
    public void ClassifyWmoCode_MatchesMeteorologicalThresholds(int wmoCode, float rainMm, WeatherState expected)
    {
        WeatherState actual = WeatherManager.ClassifyWmoCodeStatic(wmoCode, rainMm);
        Assert.AreEqual(expected, actual);
    }

    // ===== 2. OFFLINE WEATHER CACHE EXPIRATION (3 HOURS) =====

    [Test]
    public void WeatherCache_FreshWithin3Hours_IsValidAndComputesMinutes()
    {
        long now = 1_800_000_000L;
        long saved42MinAgo = now - (42 * 60);

        bool valid = WeatherManager.IsCacheValidStatic(saved42MinAgo, now, maxAgeHours: 3f, out int ageMins);

        Assert.IsTrue(valid);
        Assert.AreEqual(42, ageMins);
    }

    [Test]
    public void WeatherCache_OlderThan3Hours_IsExpired()
    {
        long now = 1_800_000_000L;
        long saved185MinAgo = now - (185 * 60);

        bool valid = WeatherManager.IsCacheValidStatic(saved185MinAgo, now, maxAgeHours: 3f, out int ageMins);

        Assert.IsFalse(valid);
        Assert.AreEqual(185, ageMins);
    }

    [Test]
    public void WeatherCache_InvalidTimestamps_ReturnFalse()
    {
        long now = 1_800_000_000L;
        Assert.IsFalse(WeatherManager.IsCacheValidStatic(0, now, 3f, out _));
        Assert.IsFalse(WeatherManager.IsCacheValidStatic(now + 600, now, 3f, out _));
    }

    // ===== 3. WIB TIME OF DAY CLASSIFICATION =====

    [TestCase(5.5f, TimeOfDayPeriod.Pagi)]
    [TestCase(7.25f, TimeOfDayPeriod.Pagi)]
    [TestCase(9.49f, TimeOfDayPeriod.Pagi)]
    [TestCase(9.5f, TimeOfDayPeriod.Siang)]
    [TestCase(12.5f, TimeOfDayPeriod.Siang)]
    [TestCase(15.49f, TimeOfDayPeriod.Siang)]
    [TestCase(15.5f, TimeOfDayPeriod.Sore)]
    [TestCase(16.75f, TimeOfDayPeriod.Sore)]
    [TestCase(17.99f, TimeOfDayPeriod.Sore)]
    [TestCase(18.0f, TimeOfDayPeriod.Malam)]
    [TestCase(21.0f, TimeOfDayPeriod.Malam)]
    [TestCase(2.5f, TimeOfDayPeriod.Malam)]
    [TestCase(5.49f, TimeOfDayPeriod.Malam)]
    public void ClassifyWibHour_ReturnsExpectedPeriod(float hourFloat, TimeOfDayPeriod expected)
    {
        Assert.AreEqual(expected, CurugTimeOfDay.ClassifyWibHour(hourFloat));
    }

    // ===== 4. AR SCALE BOUNDS & RULER CONVERSION =====

    [Test]
    public void ARScale_ClampsBetween015And240Meters()
    {
        Assert.AreEqual(0.15f, ARPlacementController.ClampWidthMeters(0.01f), 0.0001f);
        Assert.AreEqual(0.60f, ARPlacementController.ClampWidthMeters(0.60f), 0.0001f);
        Assert.AreEqual(2.40f, ARPlacementController.ClampWidthMeters(5.00f), 0.0001f);
    }

    [Test]
    public void ARScale_NormalizedRulerRoundTripsAccurately()
    {
        float[] samples = { 0.15f, 0.30f, 0.60f, 1.20f, 2.40f };
        foreach (float w in samples)
        {
            float norm = ARPlacementController.WidthToNormalized(w);
            float back = ARPlacementController.NormalizedToWidth(norm);
            Assert.AreEqual(w, back, 0.001f);
        }
    }

    // ===== 5. CURUG APP STATE & MICRO-INTERACTION NAVIGATION =====

    [Test]
    public void AppState_HomeStackedCards_ToggleMutuallyExclusiveAndBackCollapses()
    {
        CurugAppState st = new CurugAppState();

        Assert.AreEqual(CurugScreenId.Home, st.CurrentScreen);
        Assert.IsFalse(st.WeatherCardExpanded);
        Assert.IsFalse(st.ForestCardExpanded);

        st.ToggleWeatherCard();
        Assert.IsTrue(st.WeatherCardExpanded);
        Assert.IsFalse(st.ForestCardExpanded);

        // Membuka Forest card otomatis menutup Weather card
        st.ToggleForestCard();
        Assert.IsFalse(st.WeatherCardExpanded);
        Assert.IsTrue(st.ForestCardExpanded);

        // Tombol Back di Home menutup kartu yang terbuka terlebih dahulu
        Assert.IsTrue(st.GoBack());
        Assert.IsFalse(st.ForestCardExpanded);
        Assert.AreEqual(CurugScreenId.Home, st.CurrentScreen);
    }

    [Test]
    public void AppState_FullJourneyAndBackStack_NavigatesCleanly()
    {
        CurugAppState st = new CurugAppState();

        st.NavigateTo(CurugScreenId.WaterfallDetail);
        st.NavigateTo(CurugScreenId.ARCamera);
        st.SetARSheetMode(ARSheetMode.TimeControl);

        // Back pertama di AR Camera dari TimeControl kembali ke WeatherControl
        Assert.IsTrue(st.GoBack());
        Assert.AreEqual(CurugScreenId.ARCamera, st.CurrentScreen);
        Assert.AreEqual(ARSheetMode.WeatherControl, st.ActiveARSheetMode);

        // Lanjut ke Scale & Simulation
        st.NavigateTo(CurugScreenId.ScaleMicroclimate);
        st.NavigateTo(CurugScreenId.NightSimulation);
        Assert.AreEqual(CurugScreenId.NightSimulation, st.CurrentScreen);

        // Back ke Scale -> ARCamera -> WaterfallDetail -> Home
        Assert.IsTrue(st.GoBack());
        Assert.AreEqual(CurugScreenId.ScaleMicroclimate, st.CurrentScreen);
        Assert.IsTrue(st.GoBack());
        Assert.AreEqual(CurugScreenId.ARCamera, st.CurrentScreen);
        Assert.IsTrue(st.GoBack());
        Assert.AreEqual(CurugScreenId.WaterfallDetail, st.CurrentScreen);
        Assert.IsTrue(st.GoBack());
        Assert.AreEqual(CurugScreenId.Home, st.CurrentScreen);
    }

    [Test]
    public void AppState_ReturnHome_ResetsStackAndTabs()
    {
        CurugAppState st = new CurugAppState();
        st.SetHomeTab(HomeTabId.Atmosfer);
        st.NavigateTo(CurugScreenId.OfflineCache);
        st.ReturnHome();

        Assert.AreEqual(CurugScreenId.Home, st.CurrentScreen);
        Assert.AreEqual(HomeTabId.Beranda, st.ActiveHomeTab);
        Assert.AreEqual(0, st.HistoryDepth);
    }

    // ===== 6. ANIMATOR EASING =====

    [Test]
    public void UIAnimator_EaseOutCubic_MonotonicAndBounded()
    {
        Assert.AreEqual(0f, CurugUIAnimator.EaseOutCubic(0f), 0.0001f);
        Assert.AreEqual(1f, CurugUIAnimator.EaseOutCubic(1f), 0.0001f);
        Assert.Greater(CurugUIAnimator.EaseOutCubic(0.5f), 0.5f);
        Assert.AreEqual(0f, CurugUIAnimator.EaseOutCubic(-1f), 0.0001f);
        Assert.AreEqual(1f, CurugUIAnimator.EaseOutCubic(2f), 0.0001f);
    }
}
#endif
