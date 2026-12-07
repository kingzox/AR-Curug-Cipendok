package com.curugcipendok.app.bridge

import org.json.JSONObject
import java.util.Locale
import kotlin.math.roundToInt

/**
 * Kondisi cuaca diorama Curug Cipendok, selaras 1:1 dengan enum C# WeatherState.
 */
enum class WeatherState(val wireName: String, val shortLabel: String) {
    Cerah("Cerah", "Cerah Pegunungan"),
    Gerimis("Gerimis", "Gerimis Ringan"),
    Badai("Badai", "Hujan Badai");

    val safetyNote: String
        get() = if (this == Badai) "Waspada hujan lebat" else "Aman dikunjungi"

    companion object {
        fun fromWire(raw: String?): WeatherState {
            val cleaned = raw?.trim().orEmpty()
            return entries.firstOrNull { it.name.equals(cleaned, ignoreCase = true) } ?: Gerimis
        }
    }
}

/**
 * Empat periode waktu harian WIB (UTC+7), selaras 1:1 dengan enum C# TimeOfDayPeriod.
 */
enum class TimeOfDayPeriod(val wireName: String) {
    Pagi("Pagi"),
    Siang("Siang"),
    Sore("Sore"),
    Malam("Malam");

    companion object {
        fun fromWire(raw: String?): TimeOfDayPeriod {
            val cleaned = raw?.trim().orEmpty()
            return entries.firstOrNull { it.name.equals(cleaned, ignoreCase = true) } ?: Siang
        }
    }
}

/**
 * Status kesehatan sesi ARCore, selaras 1:1 dengan enum C# ARHealthStatus.
 */
enum class ARHealthStatus {
    PreviewMode,
    Initializing,
    NeedsPermission,
    Unsupported,
    Scanning,
    TrackingReady,
    TrackingLost;

    companion object {
        fun fromWire(raw: String?): ARHealthStatus {
            val cleaned = raw?.trim().orEmpty()
            return entries.firstOrNull { it.name.equals(cleaned, ignoreCase = true) } ?: PreviewMode
        }
    }
}

/**
 * Status sinkronisasi data cuaca Open-Meteo, selaras 1:1 dengan enum C# WeatherSyncState.
 */
enum class WeatherSyncState {
    Idle,
    Syncing,
    Live,
    CachedOffline,
    OfflineNoCache;

    companion object {
        fun fromWire(raw: String?): WeatherSyncState {
            val cleaned = raw?.trim().orEmpty()
            return entries.firstOrNull { it.name.equals(cleaned, ignoreCase = true) } ?: Idle
        }
    }
}

/**
 * Snapshot state immutable yang dikirim Unity CurugNativeBridge via JSON.
 */
data class NativeStateSnapshot(
    val arStatus: ARHealthStatus = ARHealthStatus.PreviewMode,
    val arMessage: String = "",
    val isPlaced: Boolean = false,
    val isLocked: Boolean = false,
    val planeCount: Int = 0,
    val scaleMeters: Float = 0.6f,
    val yawDegrees: Float = 0f,
    val weatherState: WeatherState = WeatherState.Gerimis,
    val weatherSource: String = "Open-Meteo Live",
    val syncState: WeatherSyncState = WeatherSyncState.Idle,
    val temperatureC: Float = 21.9f,
    val humidityPercent: Float = 99f,
    val rainMmPerHour: Float = 0.2f,
    val windKmh: Float = 6f,
    val weatherManual: Boolean = false,
    val timePeriod: TimeOfDayPeriod = TimeOfDayPeriod.Siang,
    val formattedWib: String = "12:30 WIB",
    val timeManual: Boolean = false,
    val fxScale: Float = 1.60f,
    val audioMuted: Boolean = false,
    val cacheAgeMinutes: Int = -1,
    val hasValidCache: Boolean = false,
    val lastError: String = ""
) {
    val effectiveSource: String
        get() = weatherSource.ifBlank { "Open-Meteo Live" }
}

/**
 * Hasil tangkapan foto AR yang dikirim Unity setelah menyimpan ke galeri.
 */
data class NativeCaptureResult(
    val success: Boolean,
    val filePath: String = "",
    val message: String = ""
)

/**
 * Parser JSON tanpa ketergantungan framework eksternal (menggunakan org.json bawaan Android & JVM test).
 */
object UnityJsonParser {
    fun parseStateSnapshot(
        json: String,
        fallback: NativeStateSnapshot = NativeStateSnapshot()
    ): NativeStateSnapshot {
        if (json.isBlank()) return fallback
        return try {
            val obj = JSONObject(json)
            NativeStateSnapshot(
                arStatus = ARHealthStatus.fromWire(obj.optString("arStatus", fallback.arStatus.name)),
                arMessage = obj.optString("arMessage", fallback.arMessage),
                isPlaced = obj.optBoolean("isPlaced", fallback.isPlaced),
                isLocked = obj.optBoolean("isLocked", fallback.isLocked),
                planeCount = obj.optInt("planeCount", fallback.planeCount),
                scaleMeters = ScaleMath.clampWidthMeters(
                    readFloat(obj, "scaleMeters", fallback.scaleMeters)
                ),
                yawDegrees = readFloat(obj, "yawDegrees", fallback.yawDegrees),
                weatherState = WeatherState.fromWire(
                    obj.optString("weatherState", fallback.weatherState.wireName)
                ),
                weatherSource = obj.optString("weatherSource", fallback.weatherSource)
                    .ifBlank { fallback.weatherSource },
                syncState = WeatherSyncState.fromWire(
                    obj.optString("syncState", fallback.syncState.name)
                ),
                temperatureC = readFloat(obj, "temperatureC", fallback.temperatureC),
                humidityPercent = readFloat(obj, "humidityPercent", fallback.humidityPercent),
                rainMmPerHour = readFloat(obj, "rainMmPerHour", fallback.rainMmPerHour),
                windKmh = readFloat(obj, "windKmh", fallback.windKmh),
                weatherManual = obj.optBoolean("weatherManual", fallback.weatherManual),
                timePeriod = TimeOfDayPeriod.fromWire(
                    obj.optString("timePeriod", fallback.timePeriod.wireName)
                ),
                formattedWib = obj.optString("formattedWib", fallback.formattedWib)
                    .ifBlank { fallback.formattedWib },
                timeManual = obj.optBoolean("timeManual", fallback.timeManual),
                fxScale = ScaleMath.clampFxScale(readFloat(obj, "fxScale", fallback.fxScale)),
                audioMuted = obj.optBoolean("audioMuted", fallback.audioMuted),
                cacheAgeMinutes = obj.optInt("cacheAgeMinutes", fallback.cacheAgeMinutes),
                hasValidCache = obj.optBoolean("hasValidCache", fallback.hasValidCache),
                lastError = obj.optString("lastError", fallback.lastError)
            )
        } catch (_: Exception) {
            fallback
        }
    }

    fun parseCaptureResult(json: String): NativeCaptureResult {
        if (json.isBlank()) {
            return NativeCaptureResult(
                success = false,
                message = "Respon tangkapan layar tidak valid."
            )
        }
        return try {
            val obj = JSONObject(json)
            NativeCaptureResult(
                success = obj.optBoolean("success", false),
                filePath = obj.optString("filePath", ""),
                message = obj.optString("message", "")
            )
        } catch (_: Exception) {
            NativeCaptureResult(
                success = false,
                message = "Gagal membaca hasil tangkapan layar."
            )
        }
    }

    private fun readFloat(obj: JSONObject, key: String, defaultVal: Float): Float {
        if (!obj.has(key) || obj.isNull(key)) return defaultVal
        val d = obj.optDouble(key, defaultVal.toDouble())
        return if (d.isNaN() || d.isInfinite()) defaultVal else d.toFloat()
    }
}

/**
 * Utilitas matematika & copy atmosfer yang mempertahankan paritas 1:1 dengan ARPlacementController,
 * ScaleMicroclimateScreen, dan NightSimulationScreen di Unity.
 */
object ScaleMath {
    const val MIN_WIDTH_METERS = 0.15f
    const val MAX_WIDTH_METERS = 2.4f
    const val MIN_FX_SCALE = 0.4f
    const val MAX_FX_SCALE = 3.0f

    val SCALE_PRESETS = listOf(0.3f, 0.6f, 1.2f, 2.4f)
    val FX_SCALE_PRESETS = listOf(0.8f, 1.6f, 2.4f)

    fun clampWidthMeters(widthMeters: Float): Float =
        widthMeters.coerceIn(MIN_WIDTH_METERS, MAX_WIDTH_METERS)

    fun widthToNormalized(widthMeters: Float): Float {
        val clamped = clampWidthMeters(widthMeters)
        return ((clamped - MIN_WIDTH_METERS) / (MAX_WIDTH_METERS - MIN_WIDTH_METERS))
            .coerceIn(0f, 1f)
    }

    fun normalizedToWidth(t: Float): Float {
        val clampedT = t.coerceIn(0f, 1f)
        return MIN_WIDTH_METERS + (MAX_WIDTH_METERS - MIN_WIDTH_METERS) * clampedT
    }

    fun nextScalePreset(currentMeters: Float): Float =
        SCALE_PRESETS.firstOrNull { it > currentMeters + 0.05f } ?: SCALE_PRESETS.first()

    fun nextFxScalePreset(currentFx: Float): Float =
        FX_SCALE_PRESETS.firstOrNull { it > currentFx + 0.05f } ?: FX_SCALE_PRESETS.first()

    fun clampFxScale(fx: Float): Float = fx.coerceIn(MIN_FX_SCALE, MAX_FX_SCALE)

    fun formatScaleLabel(widthMeters: Float): String {
        val clamped = clampWidthMeters(widthMeters)
        return if (clamped < 0.25f) {
            String.format(Locale.US, "%.2f M", clamped)
        } else {
            String.format(Locale.US, "%.1f M", clamped)
        }
    }

    fun computeDisplayHumidity(baseHumidity: Float, fxScale: Float): Float {
        val t = ((fxScale - 0.6f) / (2.4f - 0.6f)).coerceIn(0f, 1f)
        val multiplier = 0.68f + (1.05f - 0.68f) * t
        return (baseHumidity * multiplier).coerceIn(40f, 100f)
    }

    fun computeActiveDotRows(fxScale: Float): Int {
        val density = ((fxScale - 0.4f) / (2.5f - 0.4f)).coerceIn(0f, 1f)
        val lerped = 1.5f + (4f - 1.5f) * density
        return lerped.roundToInt().coerceIn(1, 4)
    }

    fun atmosphereTitle(weather: WeatherState, period: TimeOfDayPeriod): String {
        val lightDesc = when (period) {
            TimeOfDayPeriod.Pagi -> "Embun Pagi 0.88x"
            TimeOfDayPeriod.Siang -> "Cahaya Siang 1.00x"
            TimeOfDayPeriod.Sore -> "Senja Emas 0.82x"
            TimeOfDayPeriod.Malam -> if (weather == WeatherState.Badai) {
                "Cahaya Bulan 0.10x + Kilat Petir"
            } else {
                "Cahaya Bulan 0.24x"
            }
        }
        return "${weather.wireName} ${period.wireName} \u00B7 $lightDesc"
    }

    fun atmosphereAudioSubtitle(weather: WeatherState, period: TimeOfDayPeriod): String {
        if (weather == WeatherState.Badai) {
            return "Audio: Hujan deras, guntur lembah, curug maks"
        }
        if (weather == WeatherState.Gerimis) {
            return if (period == TimeOfDayPeriod.Malam) {
                "Audio: Rintik gerimis halus & jangkrik malam"
            } else {
                "Audio: Rintik gerimis, kabut & curug aktif"
            }
        }
        return if (period == TimeOfDayPeriod.Malam) {
            "Audio: Curug tenang & jangkrik malam aktif"
        } else {
            "Audio: Curug, angin lereng & burung hutan"
        }
    }
}
