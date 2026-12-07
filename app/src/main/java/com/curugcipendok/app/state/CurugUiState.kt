package com.curugcipendok.app.state

import com.curugcipendok.app.bridge.NativeStateSnapshot

enum class CurugScreen {
    Home,
    WaterfallDetail,
    Diorama3D,
    ARCamera,
    ScaleMicroclimate,
    NightSimulation,
    ARScanning,
    SatelliteSync,
    OfflineCache;

    val isTransparent3DScreen: Boolean
        get() = when (this) {
            Diorama3D, ARCamera, ScaleMicroclimate, NightSimulation, ARScanning -> true
            Home, WaterfallDetail, SatelliteSync, OfflineCache -> false
        }
}

enum class HomeTab(val label: String) {
    Beranda("Beranda"),
    KameraAR("Kamera AR"),
    Atmosfer("Atmosfer"),
    Skala("Skala")
}

enum class ARSheetMode {
    WeatherControl,
    TimeControl,
    MarkerDetected,
    MarkerInfo
}

enum class GestureInteractionMode(val wireName: String, val label: String) {
    Rotate("rotate", "Putar"),
    Pan("pan", "Geser")
}

data class CurugToast(
    val message: String,
    val isError: Boolean = false
)

/**
 * Single immutable source of truth untuk seluruh layar Jetpack Compose.
 */
data class CurugUiState(
    val currentScreen: CurugScreen = CurugScreen.Home,
    val activeHomeTab: HomeTab = HomeTab.Beranda,
    val arSheetMode: ARSheetMode = ARSheetMode.WeatherControl,
    val gestureMode: GestureInteractionMode = GestureInteractionMode.Rotate,
    val weatherCardExpanded: Boolean = false,
    val forestCardExpanded: Boolean = false,
    val orbit360HighlightActive: Boolean = false,
    val cameraPermissionGranted: Boolean = false,
    val isNetworkConnected: Boolean = true,
    val isUnityReady: Boolean = false,
    val snapshot: NativeStateSnapshot = NativeStateSnapshot(),
    val toast: CurugToast? = null,
    val isCapturingPhoto: Boolean = false
)
