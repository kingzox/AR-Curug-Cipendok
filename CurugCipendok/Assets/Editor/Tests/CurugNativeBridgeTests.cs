#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// EditMode unit tests untuk helper parsing & serialisasi JSON pada CurugNativeBridge.
/// </summary>
public class CurugNativeBridgeTests
{
    [TestCase("Cerah", WeatherState.Cerah)]
    [TestCase("gerimis", WeatherState.Gerimis)]
    [TestCase("BADAI", WeatherState.Badai)]
    [TestCase("0", WeatherState.Cerah)]
    [TestCase("1", WeatherState.Gerimis)]
    [TestCase("2", WeatherState.Badai)]
    public void TryParseWeatherState_ValidInputs_ReturnsTrueAndMapsState(string raw, WeatherState expected)
    {
        bool ok = CurugNativeBridge.TryParseWeatherState(raw, out WeatherState actual);
        Assert.IsTrue(ok);
        Assert.AreEqual(expected, actual);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("99")]
    [TestCase("-1")]
    [TestCase("snow")]
    public void TryParseWeatherState_InvalidInputs_ReturnsFalse(string raw)
    {
        bool ok = CurugNativeBridge.TryParseWeatherState(raw, out _);
        Assert.IsFalse(ok);
    }

    [TestCase("Pagi", TimeOfDayPeriod.Pagi)]
    [TestCase("siang", TimeOfDayPeriod.Siang)]
    [TestCase("Sore", TimeOfDayPeriod.Sore)]
    [TestCase("MALAM", TimeOfDayPeriod.Malam)]
    [TestCase("0", TimeOfDayPeriod.Pagi)]
    [TestCase("1", TimeOfDayPeriod.Siang)]
    [TestCase("2", TimeOfDayPeriod.Sore)]
    [TestCase("3", TimeOfDayPeriod.Malam)]
    public void TryParseTimeOfDay_ValidInputs_ReturnsTrueAndMapsPeriod(string raw, TimeOfDayPeriod expected)
    {
        bool ok = CurugNativeBridge.TryParseTimeOfDay(raw, out TimeOfDayPeriod actual);
        Assert.IsTrue(ok);
        Assert.AreEqual(expected, actual);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("4")]
    [TestCase("midnight")]
    public void TryParseTimeOfDay_InvalidInputs_ReturnsFalse(string raw)
    {
        bool ok = CurugNativeBridge.TryParseTimeOfDay(raw, out _);
        Assert.IsFalse(ok);
    }

    [TestCase("true", false, true)]
    [TestCase("1", false, true)]
    [TestCase("yes", false, true)]
    [TestCase("false", true, false)]
    [TestCase("0", true, false)]
    [TestCase("", true, true)]
    [TestCase(null, false, false)]
    public void ParseBool_HandlesExpectedStringsAndDefaultFallback(string raw, bool defaultValue, bool expected)
    {
        Assert.AreEqual(expected, CurugNativeBridge.ParseBool(raw, defaultValue));
    }

    [Test]
    public void SerializeStateSnapshot_ProducesValidJsonWithCoreFields()
    {
        CurugNativeBridge.NativeStateSnapshot snap = new CurugNativeBridge.NativeStateSnapshot
        {
            arStatus = "Scanning",
            arMessage = "Gerakkan ponsel perlahan",
            isPlaced = false,
            isLocked = false,
            planeCount = 1,
            scaleMeters = 0.6f,
            yawDegrees = 45f,
            weatherState = "Gerimis",
            weatherSource = "Open-Meteo Live",
            syncState = "Live",
            temperatureC = 23.3f,
            humidityPercent = 96f,
            rainMmPerHour = 1.1f,
            windKmh = 8.4f,
            weatherManual = false,
            timePeriod = "Siang",
            formattedWib = "12:30 WIB",
            timeManual = false,
            fxScale = 1.6f,
            audioMuted = false,
            cacheAgeMinutes = 0,
            hasValidCache = true,
            lastError = string.Empty
        };

        string json = CurugNativeBridge.SerializeStateSnapshot(snap);

        StringAssert.Contains("\"arStatus\":\"Scanning\"", json);
        StringAssert.Contains("\"weatherState\":\"Gerimis\"", json);
        StringAssert.Contains("\"timePeriod\":\"Siang\"", json);
        StringAssert.Contains("\"scaleMeters\":0.6", json);
    }

    [TestCase("12.5,-7.25", 12.5f, -7.25f)]
    [TestCase("0,0", 0f, 0f)]
    [TestCase(" -180.0 , 45.5 ", -180f, 45.5f)]
    public void TryParseFloatPair_ValidPairs_ReturnsTrueAndParsesValues(string raw, float expectedFirst, float expectedSecond)
    {
        bool ok = CurugNativeBridge.TryParseFloatPair(raw, out float first, out float second);
        Assert.IsTrue(ok);
        Assert.AreEqual(expectedFirst, first, 0.001f);
        Assert.AreEqual(expectedSecond, second, 0.001f);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("12.5")]
    [TestCase("1,2,3")]
    [TestCase("abc,1")]
    public void TryParseFloatPair_InvalidInputs_ReturnsFalse(string raw)
    {
        bool ok = CurugNativeBridge.TryParseFloatPair(raw, out _, out _);
        Assert.IsFalse(ok);
    }

    [Test]
    public void FallbackBackgroundColor_IsCleanWhite()
    {
        Assert.AreEqual(Color.white, CurugNativeBridge.FallbackBackgroundColor);
    }

    [TestCase("diorama3d", false)]
    [TestCase(" Diorama ", false)]
    [TestCase("3D", false)]
    [TestCase("arcamera", true)]
    [TestCase("ARCamera", true)]
    [TestCase("ar", true)]
    [TestCase("camera", true)]
    [TestCase("live", true)]
    public void TryParseViewMode_ValidInputs_ReturnsTrueAndMapsMode(string raw, bool expectedLiveCamera)
    {
        bool ok = CurugNativeBridge.TryParseViewMode(raw, out bool actualLiveCamera);
        Assert.IsTrue(ok);
        Assert.AreEqual(expectedLiveCamera, actualLiveCamera);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("vr")]
    public void TryParseViewMode_InvalidInputs_ReturnsFalse(string raw)
    {
        bool ok = CurugNativeBridge.TryParseViewMode(raw, out _);
        Assert.IsFalse(ok);
    }

    [TestCase("rotate", false)]
    [TestCase("Putar", false)]
    [TestCase("orbit", false)]
    [TestCase("pan", true)]
    [TestCase(" Geser ", true)]
    [TestCase("MOVE", true)]
    public void TryParseGestureMode_ValidInputs_ReturnsTrueAndMapsMode(string raw, bool expectedPanMode)
    {
        bool ok = CurugNativeBridge.TryParseGestureMode(raw, out bool actualPanMode);
        Assert.IsTrue(ok);
        Assert.AreEqual(expectedPanMode, actualPanMode);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("zoom")]
    public void TryParseGestureMode_InvalidInputs_ReturnsFalse(string raw)
    {
        bool ok = CurugNativeBridge.TryParseGestureMode(raw, out _);
        Assert.IsFalse(ok);
    }

    [Test]
    public void ShouldTriggerFallbackWebCam_RespectsPermissionARCoreWarmupAndUnsupportedStates()
    {
        // Never fallback without camera permission or when ARCore already delivered a frame
        Assert.IsFalse(CurugNativeBridge.ShouldTriggerFallbackWebCam(ARSessionState.Unsupported, 10f, hasCameraPermission: false, hasArCoreFrame: false));
        Assert.IsFalse(CurugNativeBridge.ShouldTriggerFallbackWebCam(ARSessionState.Unsupported, 10f, hasCameraPermission: true, hasArCoreFrame: true));

        // Immediately fallback on Unsupported / NeedsInstall when permitted
        Assert.IsTrue(CurugNativeBridge.ShouldTriggerFallbackWebCam(ARSessionState.Unsupported, 0.1f, hasCameraPermission: true, hasArCoreFrame: false));
#pragma warning disable CS0618
        Assert.IsTrue(CurugNativeBridge.ShouldTriggerFallbackWebCam(ARSessionState.NeedsInstall, 0.1f, hasCameraPermission: true, hasArCoreFrame: false));
        Assert.IsFalse(CurugNativeBridge.ShouldTriggerFallbackWebCam(ARSessionState.Installing, 10f, hasCameraPermission: true, hasArCoreFrame: false));
#pragma warning restore CS0618

        // Do not collide with ARCore during cold-start warmup (< 5.0s) or active SessionTracking
        Assert.IsFalse(CurugNativeBridge.ShouldTriggerFallbackWebCam(ARSessionState.SessionInitializing, 1.5f, hasCameraPermission: true, hasArCoreFrame: false));
        Assert.IsFalse(CurugNativeBridge.ShouldTriggerFallbackWebCam(ARSessionState.Ready, 4.9f, hasCameraPermission: true, hasArCoreFrame: false));
        Assert.IsFalse(CurugNativeBridge.ShouldTriggerFallbackWebCam(ARSessionState.SessionTracking, 10f, hasCameraPermission: true, hasArCoreFrame: false));

        // Fallback cleanly if ARCore stays stuck past timeout without tracking
        Assert.IsTrue(CurugNativeBridge.ShouldTriggerFallbackWebCam(ARSessionState.SessionInitializing, 5.0f, hasCameraPermission: true, hasArCoreFrame: false));
        Assert.IsTrue(CurugNativeBridge.ShouldTriggerFallbackWebCam(ARSessionState.None, 5.1f, hasCameraPermission: true, hasArCoreFrame: false));
    }
}
#endif
