package com.curugcipendok.app.ui.preview

import androidx.annotation.DrawableRes
import androidx.compose.foundation.Image
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.runtime.Composable
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.ui.Modifier
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.tooling.preview.Preview
import com.curugcipendok.app.R
import com.curugcipendok.app.bridge.ARHealthStatus
import com.curugcipendok.app.bridge.NativeStateSnapshot
import com.curugcipendok.app.bridge.TimeOfDayPeriod
import com.curugcipendok.app.bridge.UnityCommandGateway
import com.curugcipendok.app.bridge.WeatherState
import com.curugcipendok.app.bridge.WeatherSyncState
import com.curugcipendok.app.state.ARSheetMode
import com.curugcipendok.app.state.CurugScreen
import com.curugcipendok.app.state.CurugStateController
import com.curugcipendok.app.state.GestureInteractionMode
import com.curugcipendok.app.state.HomeTab
import com.curugcipendok.app.ui.CurugAppRoot
import com.curugcipendok.app.ui.theme.CurugCipendokAppTheme

private object PreviewNoOpGateway : UnityCommandGateway {
    override fun setWeather(state: WeatherState) = Unit
    override fun setTimeOfDay(period: TimeOfDayPeriod) = Unit
    override fun resumeAutoWeatherAndTime() = Unit
    override fun refreshWeatherNow() = Unit
    override fun setScaleMeters(meters: Float) = Unit
    override fun setFxScale(fxScale: Float) = Unit
    override fun orbitByDegrees(deltaDegrees: Float) = Unit
    override fun freeRotate(deltaYawDegrees: Float, deltaPitchDegrees: Float) = Unit
    override fun resetOrbit() = Unit
    override fun placeAtCenterOrFallback() = Unit
    override fun setPlacementLocked(locked: Boolean) = Unit
    override fun resetARPlacement() = Unit
    override fun setAudioMuted(muted: Boolean) = Unit
    override fun toggleAudioMute() = Unit
    override fun setInputEnabled(enabled: Boolean) = Unit
    override fun setSceneActive(active: Boolean) = Unit
    override fun setViewMode(mode: String) = Unit
    override fun setViewportCenter(viewportX: Float, viewportY: Float) = Unit
    override fun setGestureMode(mode: GestureInteractionMode) = Unit
    override fun panByViewportDelta(deltaViewportX: Float, deltaViewportY: Float) = Unit
    override fun captureSnapshot(label: String) = Unit
    override fun notifyCameraPermissionGranted() = Unit
    override fun requestStateSnapshot() = Unit
}

@Composable
private fun rememberPreviewController(
    snapshot: NativeStateSnapshot = defaultLiveSnapshot(),
    screen: CurugScreen = CurugScreen.Home,
    homeTab: HomeTab = HomeTab.Beranda,
    weatherExpanded: Boolean = false,
    forestExpanded: Boolean = false,
    arSheetMode: ARSheetMode = ARSheetMode.WeatherControl
): CurugStateController = remember(screen, homeTab, weatherExpanded, forestExpanded, arSheetMode, snapshot) {
    CurugStateController(PreviewNoOpGateway).apply {
        applySnapshotForTesting(snapshot, isReady = true)
        onCameraPermissionResult(granted = true, fromResumeCheck = true)
        selectHomeTab(homeTab)
        if (weatherExpanded) toggleWeatherCard()
        if (forestExpanded) toggleForestCard()
        setARSheetMode(arSheetMode)
        if (screen != CurugScreen.Home) {
            navigateTo(screen)
        }
    }
}

private fun defaultLiveSnapshot(
    arStatus: ARHealthStatus = ARHealthStatus.TrackingReady,
    isPlaced: Boolean = true,
    isLocked: Boolean = true,
    planeCount: Int = 2,
    scaleMeters: Float = 0.6f,
    weatherState: WeatherState = WeatherState.Gerimis,
    syncState: WeatherSyncState = WeatherSyncState.Live,
    temperatureC: Float = 21.9f,
    humidityPercent: Float = 99f,
    rainMmPerHour: Float = 0.2f,
    windKmh: Float = 6f,
    weatherManual: Boolean = false,
    timePeriod: TimeOfDayPeriod = TimeOfDayPeriod.Siang,
    formattedWib: String = "12:30 WIB",
    timeManual: Boolean = false,
    fxScale: Float = 1.60f,
    cacheAgeMinutes: Int = -1,
    hasValidCache: Boolean = false
): NativeStateSnapshot = NativeStateSnapshot(
    arStatus = arStatus,
    isPlaced = isPlaced,
    isLocked = isLocked,
    planeCount = planeCount,
    scaleMeters = scaleMeters,
    weatherState = weatherState,
    weatherSource = "Open-Meteo Live",
    syncState = syncState,
    temperatureC = temperatureC,
    humidityPercent = humidityPercent,
    rainMmPerHour = rainMmPerHour,
    windKmh = windKmh,
    weatherManual = weatherManual,
    timePeriod = timePeriod,
    formattedWib = formattedWib,
    timeManual = timeManual,
    fxScale = fxScale,
    cacheAgeMinutes = cacheAgeMinutes,
    hasValidCache = hasValidCache
)

@Composable
private fun PreviewCurugAppInteractive(
    controller: CurugStateController,
    @DrawableRes forcedBackdropRes: Int? = null
) {
    val uiState by controller.uiState.collectAsState()
    val backdropRes = forcedBackdropRes ?: when {
        uiState.currentScreen == CurugScreen.ARScanning -> R.drawable.ar_feed_pagi
        uiState.snapshot.timePeriod == TimeOfDayPeriod.Malam -> R.drawable.ar_feed_malam
        uiState.snapshot.timePeriod == TimeOfDayPeriod.Sore -> R.drawable.ar_feed_sore
        uiState.snapshot.timePeriod == TimeOfDayPeriod.Pagi -> R.drawable.ar_feed_pagi
        else -> R.drawable.ar_feed_siang
    }

    CurugCipendokAppTheme {
        Box(modifier = Modifier.fillMaxSize()) {
            Image(
                painter = painterResource(id = backdropRes),
                contentDescription = null,
                contentScale = ContentScale.Crop,
                modifier = Modifier.fillMaxSize()
            )
            CurugAppRoot(controller)
        }
    }
}

@Preview(name = "01A Beranda Default", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview01A_BerandaDefault() {
    PreviewCurugAppInteractive(rememberPreviewController())
}

@Preview(name = "01B Beranda Weather Expanded", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview01B_BerandaWeatherExpanded() {
    PreviewCurugAppInteractive(rememberPreviewController(weatherExpanded = true))
}

@Preview(name = "01C Beranda Forest Expanded", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview01C_BerandaForestExpanded() {
    PreviewCurugAppInteractive(rememberPreviewController(forestExpanded = true))
}

@Preview(name = "01D Waterfall Detail", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview01D_WaterfallDetail() {
    PreviewCurugAppInteractive(rememberPreviewController(screen = CurugScreen.WaterfallDetail))
}

@Preview(name = "01E Tab Kamera AR", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview01E_TabKameraAR() {
    PreviewCurugAppInteractive(rememberPreviewController(homeTab = HomeTab.KameraAR))
}

@Preview(name = "01F Tab Atmosfer", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview01F_TabAtmosfer() {
    PreviewCurugAppInteractive(rememberPreviewController(homeTab = HomeTab.Atmosfer))
}

@Preview(name = "01G Tab Skala", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview01G_TabSkala() {
    PreviewCurugAppInteractive(rememberPreviewController(homeTab = HomeTab.Skala))
}

@Preview(name = "02A AR Camera Default", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview02A_ARCameraDefault() {
    PreviewCurugAppInteractive(
        controller = rememberPreviewController(
            screen = CurugScreen.ARCamera,
            arSheetMode = ARSheetMode.WeatherControl
        ),
        forcedBackdropRes = R.drawable.ar_feed_siang
    )
}

@Preview(name = "02J AR Marker Detected", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview02J_ARMarkerDetected() {
    PreviewCurugAppInteractive(
        controller = rememberPreviewController(
            screen = CurugScreen.ARCamera,
            arSheetMode = ARSheetMode.MarkerDetected
        ),
        forcedBackdropRes = R.drawable.ar_feed_siang
    )
}

@Preview(name = "02K AR Marker Info", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview02K_ARMarkerInfo() {
    PreviewCurugAppInteractive(
        controller = rememberPreviewController(
            screen = CurugScreen.ARCamera,
            arSheetMode = ARSheetMode.MarkerInfo
        ),
        forcedBackdropRes = R.drawable.ar_feed_siang
    )
}

@Preview(name = "03 Skala 0.6 M & Iklim Mikro", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview03_ScaleMicroclimate() {
    PreviewCurugAppInteractive(
        controller = rememberPreviewController(
            snapshot = defaultLiveSnapshot(
                timePeriod = TimeOfDayPeriod.Sore,
                formattedWib = "16:45 WIB"
            ),
            screen = CurugScreen.ScaleMicroclimate
        ),
        forcedBackdropRes = R.drawable.ar_feed_sore
    )
}

@Preview(name = "04 Mode Malam & Simulasi", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview04_NightSimulation() {
    PreviewCurugAppInteractive(
        controller = rememberPreviewController(
            snapshot = defaultLiveSnapshot(
                weatherState = WeatherState.Badai,
                weatherManual = true,
                timePeriod = TimeOfDayPeriod.Malam,
                timeManual = true,
                formattedWib = "20:10 WIB",
                temperatureC = 19.4f,
                rainMmPerHour = 8.4f
            ),
            screen = CurugScreen.NightSimulation
        ),
        forcedBackdropRes = R.drawable.ar_feed_malam
    )
}

@Preview(name = "05A State Memindai Bidang AR", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview05A_StateARScanning() {
    PreviewCurugAppInteractive(
        controller = rememberPreviewController(
            snapshot = defaultLiveSnapshot(
                arStatus = ARHealthStatus.Scanning,
                isPlaced = false,
                isLocked = false,
                planeCount = 0
            ),
            screen = CurugScreen.ARScanning
        ),
        forcedBackdropRes = R.drawable.ar_feed_pagi
    )
}

@Preview(name = "05B State Sinkronisasi Satelit", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview05B_StateSatelliteSync() {
    PreviewCurugAppInteractive(
        controller = rememberPreviewController(
            snapshot = defaultLiveSnapshot(
                syncState = WeatherSyncState.Syncing
            ),
            screen = CurugScreen.SatelliteSync
        )
    )
}

@Preview(name = "05C State Offline & Cache Lokal", widthDp = 390, heightDp = 844, showBackground = true)
@Composable
private fun Preview05C_StateOfflineCache() {
    PreviewCurugAppInteractive(
        controller = rememberPreviewController(
            snapshot = defaultLiveSnapshot(
                syncState = WeatherSyncState.CachedOffline,
                cacheAgeMinutes = 42,
                hasValidCache = true,
                weatherState = WeatherState.Gerimis,
                temperatureC = 21.9f,
                humidityPercent = 99f
            ),
            screen = CurugScreen.OfflineCache
        )
    )
}
