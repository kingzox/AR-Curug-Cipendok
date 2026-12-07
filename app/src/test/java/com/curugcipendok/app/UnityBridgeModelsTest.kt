package com.curugcipendok.app

import com.curugcipendok.app.bridge.ARHealthStatus
import com.curugcipendok.app.bridge.NativeStateSnapshot
import com.curugcipendok.app.bridge.ScaleMath
import com.curugcipendok.app.bridge.TimeOfDayPeriod
import com.curugcipendok.app.bridge.UnityBridgeReceiver
import com.curugcipendok.app.bridge.UnityJsonParser
import com.curugcipendok.app.bridge.WeatherState
import com.curugcipendok.app.bridge.WeatherSyncState
import kotlinx.coroutines.CoroutineStart
import kotlinx.coroutines.async
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.runBlocking
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Test

class UnityBridgeModelsTest {

    @Before
    fun setUp() {
        UnityBridgeReceiver.resetForTesting()
    }

    @Test
    fun parseStateSnapshot_readsFullValidUnityJson() {
        val json = """
            {
              "arStatus": "TrackingReady",
              "arMessage": "Stabil",
              "isPlaced": true,
              "isLocked": true,
              "planeCount": 3,
              "scaleMeters": 1.2,
              "yawDegrees": 135.5,
              "weatherState": "Badai",
              "weatherSource": "OpenWeatherMap",
              "syncState": "Live",
              "temperatureC": 19.4,
              "humidityPercent": 96.0,
              "rainMmPerHour": 9.8,
              "windKmh": 14.2,
              "weatherManual": true,
              "timePeriod": "Malam",
              "formattedWib": "20:15 WIB",
              "timeManual": true,
              "fxScale": 2.4,
              "audioMuted": true,
              "cacheAgeMinutes": 12,
              "hasValidCache": true,
              "lastError": ""
            }
        """.trimIndent()

        val snap = UnityJsonParser.parseStateSnapshot(json)

        assertEquals(ARHealthStatus.TrackingReady, snap.arStatus)
        assertEquals("Stabil", snap.arMessage)
        assertTrue(snap.isPlaced)
        assertTrue(snap.isLocked)
        assertEquals(3, snap.planeCount)
        assertEquals(1.2f, snap.scaleMeters, 0.001f)
        assertEquals(135.5f, snap.yawDegrees, 0.001f)
        assertEquals(WeatherState.Badai, snap.weatherState)
        assertEquals("OpenWeatherMap", snap.weatherSource)
        assertEquals(WeatherSyncState.Live, snap.syncState)
        assertEquals(19.4f, snap.temperatureC, 0.001f)
        assertEquals(96.0f, snap.humidityPercent, 0.001f)
        assertEquals(9.8f, snap.rainMmPerHour, 0.001f)
        assertEquals(14.2f, snap.windKmh, 0.001f)
        assertTrue(snap.weatherManual)
        assertEquals(TimeOfDayPeriod.Malam, snap.timePeriod)
        assertEquals("20:15 WIB", snap.formattedWib)
        assertTrue(snap.timeManual)
        assertEquals(2.4f, snap.fxScale, 0.001f)
        assertTrue(snap.audioMuted)
        assertEquals(12, snap.cacheAgeMinutes)
        assertTrue(snap.hasValidCache)
    }

    @Test
    fun parseStateSnapshot_handlesPartialEmptyMalformedAndUnknownEnums() {
        val fallback = NativeStateSnapshot(
            temperatureC = 22.5f,
            scaleMeters = 0.6f,
            weatherState = WeatherState.Cerah
        )

        assertEquals(fallback, UnityJsonParser.parseStateSnapshot("", fallback))
        assertEquals(fallback, UnityJsonParser.parseStateSnapshot("{not-valid-json", fallback))

        val partial = UnityJsonParser.parseStateSnapshot(
            """{"arStatus":"UnknownEnum","weatherState":"Weird","scaleMeters":99.0,"temperatureC":25.0}""",
            fallback
        )
        assertEquals(ARHealthStatus.PreviewMode, partial.arStatus)
        assertEquals(WeatherState.Gerimis, partial.weatherState)
        assertEquals(ScaleMath.MAX_WIDTH_METERS, partial.scaleMeters, 0.001f)
        assertEquals(25.0f, partial.temperatureC, 0.001f)
    }

    @Test
    fun parseCaptureResult_parsesSuccessAndError() {
        val ok = UnityJsonParser.parseCaptureResult(
            """{"success":true,"filePath":"/sdcard/Pictures/Curug.png","message":"Tersimpan ke Galeri"}"""
        )
        assertTrue(ok.success)
        assertEquals("/sdcard/Pictures/Curug.png", ok.filePath)
        assertEquals("Tersimpan ke Galeri", ok.message)

        val bad = UnityJsonParser.parseCaptureResult("{broken")
        assertFalse(bad.success)
        assertTrue(bad.message.isNotBlank())
    }

    @Test
    fun scaleMath_clampingNormalizationPresetsAndCopy() {
        assertEquals(0.15f, ScaleMath.clampWidthMeters(0.01f), 0.0001f)
        assertEquals(2.4f, ScaleMath.clampWidthMeters(5.0f), 0.0001f)

        listOf(0.15f, 0.6f, 1.2f, 2.4f).forEach { meters ->
            val t = ScaleMath.widthToNormalized(meters)
            val roundTrip = ScaleMath.normalizedToWidth(t)
            assertEquals(meters, roundTrip, 0.0001f)
        }

        assertEquals(0.6f, ScaleMath.nextScalePreset(0.3f), 0.001f)
        assertEquals(1.2f, ScaleMath.nextScalePreset(0.6f), 0.001f)
        assertEquals(2.4f, ScaleMath.nextScalePreset(1.2f), 0.001f)
        assertEquals(0.3f, ScaleMath.nextScalePreset(2.4f), 0.001f)

        assertEquals(1.6f, ScaleMath.nextFxScalePreset(0.8f), 0.001f)
        assertEquals(2.4f, ScaleMath.nextFxScalePreset(1.6f), 0.001f)
        assertEquals(0.8f, ScaleMath.nextFxScalePreset(2.4f), 0.001f)

        assertEquals("0.15 M", ScaleMath.formatScaleLabel(0.15f))
        assertEquals("0.6 M", ScaleMath.formatScaleLabel(0.6f))
        assertEquals("2.4 M", ScaleMath.formatScaleLabel(2.4f))

        assertTrue(ScaleMath.computeDisplayHumidity(90f, 2.4f) > ScaleMath.computeDisplayHumidity(90f, 0.6f))
        // 1.5f.roundToInt() == 2 matching Unity Mathf.RoundToInt(1.5f) == 2
        assertEquals(2, ScaleMath.computeActiveDotRows(0.4f))
        assertEquals(3, ScaleMath.computeActiveDotRows(1.6f))
        assertEquals(4, ScaleMath.computeActiveDotRows(2.5f))

        assertTrue(ScaleMath.atmosphereTitle(WeatherState.Badai, TimeOfDayPeriod.Malam).contains("Kilat Petir"))
        assertTrue(ScaleMath.atmosphereAudioSubtitle(WeatherState.Cerah, TimeOfDayPeriod.Malam).contains("jangkrik"))
    }

    @Test
    fun receiver_dispatchesReadyStateAndCapture() = runBlocking {
        assertFalse(UnityBridgeReceiver.isUnityReady.value)

        UnityBridgeReceiver.onUnityEvent(
            "ready",
            """{"weatherState":"Cerah","temperatureC":24.0,"timePeriod":"Pagi"}"""
        )
        assertTrue(UnityBridgeReceiver.isUnityReady.value)
        assertEquals(WeatherState.Cerah, UnityBridgeReceiver.stateSnapshot.value.weatherState)
        assertEquals(24.0f, UnityBridgeReceiver.stateSnapshot.value.temperatureC, 0.001f)
        assertEquals(TimeOfDayPeriod.Pagi, UnityBridgeReceiver.stateSnapshot.value.timePeriod)

        UnityBridgeReceiver.onUnityEvent("state", """{"audioMuted":true,"scaleMeters":1.8}""")
        assertTrue(UnityBridgeReceiver.stateSnapshot.value.audioMuted)
        assertEquals(1.8f, UnityBridgeReceiver.stateSnapshot.value.scaleMeters, 0.001f)

        val deferredCapture = async(start = CoroutineStart.UNDISPATCHED) {
            UnityBridgeReceiver.captureEvents.first()
        }
        UnityBridgeReceiver.onUnityEvent(
            "capture",
            """{"success":true,"filePath":"/tmp/pic.png","message":"Disimpan"}"""
        )
        val captured = deferredCapture.await()
        assertTrue(captured.success)
        assertEquals("/tmp/pic.png", captured.filePath)
    }
}
