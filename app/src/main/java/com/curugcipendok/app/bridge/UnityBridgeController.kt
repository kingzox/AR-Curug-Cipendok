package com.curugcipendok.app.bridge

import android.util.Log
import com.curugcipendok.app.state.GestureInteractionMode
import com.unity3d.player.UnityPlayer
import java.util.Locale

/**
 * Kontrak perintah dua arah dari Kotlin UI ke GameObject CurugNativeBridge di Unity.
 */
interface UnityCommandGateway {
    fun setWeather(state: WeatherState)
    fun setTimeOfDay(period: TimeOfDayPeriod)
    fun resumeAutoWeatherAndTime()
    fun refreshWeatherNow()
    fun setScaleMeters(meters: Float)
    fun setFxScale(fxScale: Float)
    fun orbitByDegrees(deltaDegrees: Float)
    fun freeRotate(deltaYawDegrees: Float, deltaPitchDegrees: Float)
    fun resetOrbit()
    fun placeAtCenterOrFallback()
    fun setPlacementLocked(locked: Boolean)
    fun resetARPlacement()
    fun setAudioMuted(muted: Boolean)
    fun toggleAudioMute()
    fun setInputEnabled(enabled: Boolean)
    fun setSceneActive(active: Boolean)
    fun setViewMode(mode: String)
    fun setViewportCenter(viewportX: Float, viewportY: Float)
    fun setGestureMode(mode: GestureInteractionMode)
    fun panByViewportDelta(deltaViewportX: Float, deltaViewportY: Float)
    fun captureSnapshot(label: String = "")
    fun notifyCameraPermissionGranted()
    fun requestStateSnapshot()
}

/**
 * Implementasi produksi gateway perintah ke Unity menggunakan UnityPlayer.UnitySendMessage.
 */
object UnityBridgeController : UnityCommandGateway {
    private const val TAG = "UnityBridgeController"
    private const val BRIDGE_GAME_OBJECT = "CurugNativeBridge"

    override fun setWeather(state: WeatherState) {
        send("SetWeather", state.wireName)
    }

    override fun setTimeOfDay(period: TimeOfDayPeriod) {
        send("SetTimeOfDay", period.wireName)
    }

    override fun resumeAutoWeatherAndTime() {
        send("ResumeAutoWeatherAndTime", "")
    }

    override fun refreshWeatherNow() {
        send("RefreshWeatherNow", "")
    }

    override fun setScaleMeters(meters: Float) {
        val clamped = ScaleMath.clampWidthMeters(meters)
        send("SetScaleMeters", String.format(Locale.US, "%.4f", clamped))
    }

    override fun setFxScale(fxScale: Float) {
        val clamped = ScaleMath.clampFxScale(fxScale)
        send("SetFxScale", String.format(Locale.US, "%.4f", clamped))
    }

    override fun orbitByDegrees(deltaDegrees: Float) {
        send("OrbitByDegrees", String.format(Locale.US, "%.3f", deltaDegrees))
    }

    override fun freeRotate(deltaYawDegrees: Float, deltaPitchDegrees: Float) {
        send("FreeRotate", String.format(Locale.US, "%.3f,%.3f", deltaYawDegrees, deltaPitchDegrees))
    }

    override fun resetOrbit() {
        send("ResetOrbit", "")
    }

    override fun placeAtCenterOrFallback() {
        send("PlaceAtCenterOrFallback", "")
    }

    override fun setPlacementLocked(locked: Boolean) {
        send("SetPlacementLocked", if (locked) "true" else "false")
    }

    override fun resetARPlacement() {
        send("ResetARPlacement", "")
    }

    override fun setAudioMuted(muted: Boolean) {
        send("SetAudioMuted", if (muted) "true" else "false")
    }

    override fun toggleAudioMute() {
        send("ToggleAudioMute", "")
    }

    override fun setInputEnabled(enabled: Boolean) {
        send("SetInputEnabled", if (enabled) "true" else "false")
    }

    override fun setSceneActive(active: Boolean) {
        send("SetSceneActive", if (active) "true" else "false")
    }

    override fun setViewMode(mode: String) {
        send("SetViewMode", mode)
    }

    override fun setViewportCenter(viewportX: Float, viewportY: Float) {
        val x = viewportX.coerceIn(0.15f, 0.85f)
        val y = viewportY.coerceIn(0.15f, 0.85f)
        send("SetViewportCenter", String.format(Locale.US, "%.4f,%.4f", x, y))
    }

    override fun setGestureMode(mode: GestureInteractionMode) {
        send("SetGestureMode", mode.wireName)
    }

    override fun panByViewportDelta(deltaViewportX: Float, deltaViewportY: Float) {
        send("PanByViewportDelta", String.format(Locale.US, "%.5f,%.5f", deltaViewportX, deltaViewportY))
    }

    override fun captureSnapshot(label: String) {
        send("CaptureSnapshot", label)
    }

    override fun notifyCameraPermissionGranted() {
        send("NotifyCameraPermissionGranted", "")
    }

    override fun requestStateSnapshot() {
        send("RequestStateSnapshot", "")
    }

    private fun send(method: String, arg: String) {
        try {
            UnityPlayer.UnitySendMessage(BRIDGE_GAME_OBJECT, method, arg)
        } catch (t: Throwable) {
            Log.w(TAG, "Gagal mengirim pesan Unity $method($arg): ${t.message}")
        }
    }
}
