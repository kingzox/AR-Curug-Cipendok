package com.curugcipendok.app.state

import com.curugcipendok.app.bridge.ARHealthStatus
import com.curugcipendok.app.bridge.NativeStateSnapshot
import com.curugcipendok.app.bridge.ScaleMath
import com.curugcipendok.app.bridge.TimeOfDayPeriod
import com.curugcipendok.app.bridge.UnityBridgeReceiver
import com.curugcipendok.app.bridge.UnityCommandGateway
import com.curugcipendok.app.bridge.WeatherState
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch

/**
 * Pengelola navigasi layar, state UI immutable, dan pengiriman perintah ke UnityBridge.
 * Terisolasi penuh dari Android Context sehingga dapat diuji 100% melalui unit test JVM.
 */
class CurugStateController(
    private val gateway: UnityCommandGateway,
    private val onRequestCameraPermission: () -> Unit = {}
) {
    private val backStack = ArrayDeque<CurugScreen>()
    private val _uiState = MutableStateFlow(CurugUiState())
    val uiState: StateFlow<CurugUiState> = _uiState.asStateFlow()

    private var listenerJob: Job? = null
    private var offlinePromptShownForDisconnect = false
    private var pendingCameraDestination: CurugScreen? = null

    val historyDepth: Int
        get() = backStack.size

    fun attach(scope: CoroutineScope) {
        listenerJob?.cancel()
        listenerJob = scope.launch {
            launch {
                UnityBridgeReceiver.isUnityReady.collect { ready ->
                    _uiState.update { it.copy(isUnityReady = ready) }
                    if (ready) {
                        syncUnityScreenLifecycle(_uiState.value.currentScreen)
                    }
                }
            }
            launch {
                UnityBridgeReceiver.stateSnapshot.collect { snapshot ->
                    _uiState.update { it.copy(snapshot = snapshot) }
                }
            }
            launch {
                UnityBridgeReceiver.captureEvents.collect { result ->
                    _uiState.update {
                        it.copy(
                            isCapturingPhoto = false,
                            toast = CurugToast(
                                message = result.message.ifBlank {
                                    if (result.success) "Tangkapan AR disimpan" else "Gagal menyimpan foto AR"
                                },
                                isError = !result.success
                            )
                        )
                    }
                }
            }
        }
    }

    fun requestInitialUnityState() {
        gateway.requestStateSnapshot()
        syncUnityScreenLifecycle(_uiState.value.currentScreen)
    }

    fun onAppBackgrounded() {
        gateway.setSceneActive(false)
    }

    fun onAppResumed() {
        syncUnityScreenLifecycle(_uiState.value.currentScreen)
    }

    fun applySnapshotForTesting(snapshot: NativeStateSnapshot, isReady: Boolean = true) {
        _uiState.update { it.copy(snapshot = snapshot, isUnityReady = isReady) }
    }

    // ==================== NAVIGATION ====================

    fun navigateTo(target: CurugScreen, pushHistory: Boolean = true) {
        val current = _uiState.value.currentScreen
        if (target == current) return
        if (pushHistory) {
            backStack.addLast(current)
        }
        _uiState.update { it.copy(currentScreen = target) }
        syncUnityScreenLifecycle(target)
    }

    fun goBack(): Boolean {
        val state = _uiState.value
        if (state.currentScreen == CurugScreen.Home) {
            if (state.weatherCardExpanded || state.forestCardExpanded) {
                _uiState.update {
                    it.copy(weatherCardExpanded = false, forestCardExpanded = false)
                }
                return true
            }
            if (state.activeHomeTab != HomeTab.Beranda) {
                selectHomeTab(HomeTab.Beranda)
                return true
            }
            return false
        }

        if ((state.currentScreen == CurugScreen.ARCamera ||
                state.currentScreen == CurugScreen.Diorama3D) &&
            state.arSheetMode != ARSheetMode.WeatherControl
        ) {
            setARSheetMode(ARSheetMode.WeatherControl)
            return true
        }

        val target = if (backStack.isNotEmpty()) backStack.removeLast() else CurugScreen.Home
        _uiState.update { it.copy(currentScreen = target, toast = null) }
        syncUnityScreenLifecycle(target)
        return true
    }

    fun returnHome() {
        backStack.clear()
        _uiState.update {
            it.copy(
                currentScreen = CurugScreen.Home,
                activeHomeTab = HomeTab.Beranda,
                weatherCardExpanded = false,
                forestCardExpanded = false,
                toast = null
            )
        }
        syncUnityScreenLifecycle(CurugScreen.Home)
    }

    fun selectHomeTab(tab: HomeTab) {
        val state = _uiState.value
        if (state.activeHomeTab == tab && state.currentScreen == CurugScreen.Home) return

        val shouldCollapse = tab != HomeTab.Beranda
        val needsNav = state.currentScreen != CurugScreen.Home
        _uiState.update {
            it.copy(
                currentScreen = CurugScreen.Home,
                activeHomeTab = tab,
                weatherCardExpanded = if (shouldCollapse) false else it.weatherCardExpanded,
                forestCardExpanded = if (shouldCollapse) false else it.forestCardExpanded
            )
        }
        if (needsNav) {
            syncUnityScreenLifecycle(CurugScreen.Home)
        }
    }

    fun toggleWeatherCard() {
        _uiState.update {
            val next = !it.weatherCardExpanded
            it.copy(
                weatherCardExpanded = next,
                forestCardExpanded = if (next) false else it.forestCardExpanded
            )
        }
    }

    fun toggleForestCard() {
        _uiState.update {
            val next = !it.forestCardExpanded
            it.copy(
                forestCardExpanded = next,
                weatherCardExpanded = if (next) false else it.weatherCardExpanded
            )
        }
    }

    fun setARSheetMode(mode: ARSheetMode) {
        _uiState.update { it.copy(arSheetMode = mode) }
    }

    // ==================== AR & PERMISSION FLOW ====================

    fun onCameraPermissionResult(granted: Boolean, fromResumeCheck: Boolean = false) {
        val prev = _uiState.value.cameraPermissionGranted
        _uiState.update { it.copy(cameraPermissionGranted = granted) }

        if (granted) {
            val pending = pendingCameraDestination
            pendingCameraDestination = null
            when {
                pending == CurugScreen.ARCamera -> {
                    _uiState.update { it.copy(arSheetMode = ARSheetMode.WeatherControl) }
                    navigateTo(CurugScreen.ARCamera, pushHistory = false)
                    gateway.placeAtCenterOrFallback()
                    gateway.notifyCameraPermissionGranted()
                }
                pending == CurugScreen.ARScanning -> {
                    if (_uiState.value.currentScreen != CurugScreen.ARScanning) {
                        navigateTo(CurugScreen.ARScanning)
                    } else {
                        syncUnityScreenLifecycle(CurugScreen.ARScanning)
                    }
                    gateway.notifyCameraPermissionGranted()
                }
                _uiState.value.currentScreen == CurugScreen.ARCamera ||
                    _uiState.value.currentScreen == CurugScreen.ARScanning -> {
                    if (!prev || !fromResumeCheck) {
                        syncUnityScreenLifecycle(_uiState.value.currentScreen)
                        gateway.notifyCameraPermissionGranted()
                    }
                }
                !prev || !fromResumeCheck -> {
                    gateway.notifyCameraPermissionGranted()
                }
            }
            return
        }

        if (!fromResumeCheck) {
            pendingCameraDestination = null
            showToast("Izin kamera diperlukan untuk membuka Kamera AR", isError = true)
        }
    }

    fun openDiorama3DExperience() {
        pendingCameraDestination = null
        _uiState.update { it.copy(arSheetMode = ARSheetMode.WeatherControl) }
        navigateTo(CurugScreen.Diorama3D)
        gateway.placeAtCenterOrFallback()
    }

    fun openARCameraExperience() {
        if (!_uiState.value.cameraPermissionGranted) {
            // Jangan aktifkan Unity ARSession sebelum izin kamera diberikan (cegah crash FragmentTransaction.commit di UnityAndroidPermissions)
            pendingCameraDestination = CurugScreen.ARCamera
            navigateTo(CurugScreen.ARScanning)
            onRequestCameraPermission()
            return
        }
        pendingCameraDestination = null
        _uiState.update { it.copy(arSheetMode = ARSheetMode.WeatherControl) }
        navigateTo(CurugScreen.ARCamera)
        gateway.placeAtCenterOrFallback()
    }

    fun openARScanning() {
        if (!_uiState.value.cameraPermissionGranted) {
            pendingCameraDestination = CurugScreen.ARScanning
            navigateTo(CurugScreen.ARScanning)
            onRequestCameraPermission()
            return
        }
        pendingCameraDestination = null
        navigateTo(CurugScreen.ARScanning)
    }

    fun handleARScanAction() {
        val state = _uiState.value
        if (!state.cameraPermissionGranted || state.snapshot.arStatus == ARHealthStatus.NeedsPermission) {
            pendingCameraDestination = CurugScreen.ARCamera
            onRequestCameraPermission()
            return
        }
        if (state.snapshot.arStatus == ARHealthStatus.Unsupported) {
            openARCameraExperience()
            return
        }
        val ready = state.snapshot.isPlaced ||
            state.snapshot.planeCount > 0 ||
            state.snapshot.arStatus == ARHealthStatus.PreviewMode ||
            state.snapshot.arStatus == ARHealthStatus.TrackingReady
        if (!ready) return

        _uiState.update { it.copy(arSheetMode = ARSheetMode.WeatherControl) }
        navigateTo(CurugScreen.ARCamera)
        gateway.placeAtCenterOrFallback()
    }

    fun lockCurrentPlacement() {
        gateway.setPlacementLocked(true)
        setARSheetMode(ARSheetMode.MarkerDetected)
    }

    fun resetAndRescanAR() {
        gateway.resetARPlacement()
        _uiState.update { it.copy(arSheetMode = ARSheetMode.WeatherControl) }
        navigateTo(CurugScreen.ARScanning)
    }

    // ==================== WEATHER, TIME & AUDIO ====================

    fun onNetworkAvailabilityChanged(connected: Boolean) {
        val current = _uiState.value
        val wasConnected = current.isNetworkConnected
        _uiState.update { it.copy(isNetworkConnected = connected) }

        if (!connected) {
            if (!offlinePromptShownForDisconnect) {
                offlinePromptShownForDisconnect = true
                if (current.currentScreen != CurugScreen.OfflineCache) {
                    navigateTo(
                        target = CurugScreen.OfflineCache,
                        pushHistory = current.currentScreen != CurugScreen.SatelliteSync
                    )
                }
            }
            return
        }

        offlinePromptShownForDisconnect = false
        if (!wasConnected) {
            gateway.refreshWeatherNow()
            if (current.currentScreen == CurugScreen.OfflineCache) {
                goBack()
            }
        }
    }

    fun openOfflineCacheFromSync() {
        offlinePromptShownForDisconnect = true
        if (_uiState.value.currentScreen == CurugScreen.SatelliteSync) {
            navigateTo(CurugScreen.OfflineCache, pushHistory = false)
        }
    }

    fun startSatelliteSync() {
        gateway.refreshWeatherNow()
        val current = _uiState.value
        if (!current.isNetworkConnected) {
            if (current.currentScreen != CurugScreen.OfflineCache) {
                navigateTo(CurugScreen.OfflineCache)
            }
            return
        }
        navigateTo(CurugScreen.SatelliteSync)
    }

    fun setWeatherManually(state: WeatherState) {
        gateway.setWeather(state)
        _uiState.update {
            it.copy(
                snapshot = it.snapshot.copy(
                    weatherState = state,
                    weatherManual = true
                )
            )
        }
    }

    fun setTimeManually(period: TimeOfDayPeriod) {
        gateway.setTimeOfDay(period)
        _uiState.update {
            it.copy(
                snapshot = it.snapshot.copy(
                    timePeriod = period,
                    timeManual = true
                )
            )
        }
    }

    fun resumeAutoSatelliteAndWib() {
        gateway.resumeAutoWeatherAndTime()
        _uiState.update {
            it.copy(
                snapshot = it.snapshot.copy(
                    weatherManual = false,
                    timeManual = false
                )
            )
        }
    }

    fun toggleAudioMute() {
        val nextMuted = !_uiState.value.snapshot.audioMuted
        gateway.toggleAudioMute()
        _uiState.update {
            it.copy(snapshot = it.snapshot.copy(audioMuted = nextMuted))
        }
    }

    // ==================== SCALE, ORBIT & MICROCLIMATE ====================

    fun setScaleMeters(meters: Float) {
        val clamped = ScaleMath.clampWidthMeters(meters)
        gateway.setScaleMeters(clamped)
        _uiState.update {
            it.copy(snapshot = it.snapshot.copy(scaleMeters = clamped))
        }
    }

    fun scaleDioramaByFactor(factor: Float) {
        if (!factor.isFinite() || factor <= 0f) return
        val next = ScaleMath.clampWidthMeters(_uiState.value.snapshot.scaleMeters * factor)
        setScaleMeters(next)
    }

    fun setViewportCenter(viewportX: Float, viewportY: Float) {
        if (!viewportX.isFinite() || !viewportY.isFinite()) return
        gateway.setViewportCenter(
            viewportX = viewportX.coerceIn(0.15f, 0.85f),
            viewportY = viewportY.coerceIn(0.15f, 0.85f)
        )
    }

    fun setGestureMode(mode: GestureInteractionMode) {
        if (_uiState.value.gestureMode == mode) {
            gateway.setGestureMode(mode)
            return
        }
        _uiState.update { it.copy(gestureMode = mode) }
        gateway.setGestureMode(mode)
    }

    fun toggleGestureMode() {
        val next = if (_uiState.value.gestureMode == GestureInteractionMode.Rotate) {
            GestureInteractionMode.Pan
        } else {
            GestureInteractionMode.Rotate
        }
        setGestureMode(next)
    }

    fun panDioramaByViewportDelta(deltaViewportX: Float, deltaViewportY: Float) {
        if (!deltaViewportX.isFinite() || !deltaViewportY.isFinite()) return
        gateway.panByViewportDelta(deltaViewportX, deltaViewportY)
    }

    fun cycleScalePreset() {
        val next = ScaleMath.nextScalePreset(_uiState.value.snapshot.scaleMeters)
        setScaleMeters(next)
    }

    fun orbitDiorama(deltaDegrees: Float) {
        gateway.orbitByDegrees(deltaDegrees)
        _uiState.update { state ->
            val rawYaw = (state.snapshot.yawDegrees + deltaDegrees) % 360f
            val normalizedYaw = if (rawYaw < 0f) rawYaw + 360f else rawYaw
            state.copy(
                orbit360HighlightActive = true,
                snapshot = state.snapshot.copy(yawDegrees = normalizedYaw)
            )
        }
    }

    fun freeRotateDiorama(deltaYawDegrees: Float, deltaPitchDegrees: Float) {
        gateway.freeRotate(deltaYawDegrees, deltaPitchDegrees)
        _uiState.update { state ->
            val rawYaw = (state.snapshot.yawDegrees + deltaYawDegrees) % 360f
            val normalizedYaw = if (rawYaw < 0f) rawYaw + 360f else rawYaw
            state.copy(
                orbit360HighlightActive = true,
                snapshot = state.snapshot.copy(yawDegrees = normalizedYaw)
            )
        }
    }

    fun resetOrbit() {
        gateway.resetOrbit()
        _uiState.update {
            it.copy(
                orbit360HighlightActive = false,
                snapshot = it.snapshot.copy(yawDegrees = 0f)
            )
        }
    }

    fun adjustFxScale(delta: Float) {
        val next = ScaleMath.clampFxScale(_uiState.value.snapshot.fxScale + delta)
        gateway.setFxScale(next)
        _uiState.update {
            it.copy(snapshot = it.snapshot.copy(fxScale = next))
        }
    }

    fun cycleFxScalePreset() {
        val next = ScaleMath.nextFxScalePreset(_uiState.value.snapshot.fxScale)
        gateway.setFxScale(next)
        _uiState.update {
            it.copy(snapshot = it.snapshot.copy(fxScale = next))
        }
    }

    // ==================== SIMULATION CAPTURE & RESET ====================

    fun captureARPhoto() {
        val snap = _uiState.value.snapshot
        val label = "${snap.weatherState.wireName} ${snap.timePeriod.wireName}"
        _uiState.update { it.copy(isCapturingPhoto = true) }
        gateway.captureSnapshot(label)
    }

    fun resetSimulationToDefault() {
        gateway.setWeather(WeatherState.Cerah)
        gateway.setTimeOfDay(TimeOfDayPeriod.Siang)
        gateway.setScaleMeters(0.6f)
        gateway.resetOrbit()
        _uiState.update {
            it.copy(
                orbit360HighlightActive = false,
                snapshot = it.snapshot.copy(
                    weatherState = WeatherState.Cerah,
                    weatherManual = true,
                    timePeriod = TimeOfDayPeriod.Siang,
                    timeManual = true,
                    scaleMeters = 0.6f,
                    yawDegrees = 0f
                ),
                toast = CurugToast("Simulasi direset \u00B7 Cerah Siang \u00B7 0.6 M")
            )
        }
    }

    fun showToast(message: String, isError: Boolean = false) {
        _uiState.update { it.copy(toast = CurugToast(message, isError)) }
    }

    fun dismissToast() {
        _uiState.update { it.copy(toast = null) }
    }

    private fun syncUnityScreenLifecycle(screen: CurugScreen) {
        val wantsLiveCamera = screen == CurugScreen.ARCamera || screen == CurugScreen.ARScanning
        val active = screen.isTransparent3DScreen && (!wantsLiveCamera || _uiState.value.cameraPermissionGranted)
        if (active) {
            val viewMode = if (wantsLiveCamera) "arcamera" else "diorama3d"
            gateway.setViewMode(viewMode)
        }
        gateway.setSceneActive(active)
        if (active) {
            gateway.setGestureMode(_uiState.value.gestureMode)
            if (screen != CurugScreen.ScaleMicroclimate) {
                gateway.setViewportCenter(0.5f, 0.5f)
            }
        }

        // Screen03 handles 1/2-finger orbit, pinch zoom, and vertical scale ruler in Compose directly.
        val allowUnityTouch = active && screen != CurugScreen.ScaleMicroclimate
        gateway.setInputEnabled(allowUnityTouch)
    }
}
