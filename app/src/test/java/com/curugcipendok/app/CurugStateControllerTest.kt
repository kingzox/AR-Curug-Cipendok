package com.curugcipendok.app

import com.curugcipendok.app.bridge.ARHealthStatus
import com.curugcipendok.app.bridge.NativeStateSnapshot
import com.curugcipendok.app.bridge.TimeOfDayPeriod
import com.curugcipendok.app.bridge.UnityCommandGateway
import com.curugcipendok.app.bridge.WeatherState
import com.curugcipendok.app.state.ARSheetMode
import com.curugcipendok.app.state.CurugScreen
import com.curugcipendok.app.state.CurugStateController
import com.curugcipendok.app.state.GestureInteractionMode
import com.curugcipendok.app.state.HomeTab
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Before
import org.junit.Test

private class FakeUnityCommandGateway : UnityCommandGateway {
    val calls = mutableListOf<String>()

    override fun setWeather(state: WeatherState) {
        calls += "SetWeather:${state.wireName}"
    }

    override fun setTimeOfDay(period: TimeOfDayPeriod) {
        calls += "SetTimeOfDay:${period.wireName}"
    }

    override fun resumeAutoWeatherAndTime() {
        calls += "ResumeAutoWeatherAndTime"
    }

    override fun refreshWeatherNow() {
        calls += "RefreshWeatherNow"
    }

    override fun setScaleMeters(meters: Float) {
        calls += "SetScaleMeters:$meters"
    }

    override fun setFxScale(fxScale: Float) {
        calls += "SetFxScale:$fxScale"
    }

    override fun orbitByDegrees(deltaDegrees: Float) {
        calls += "OrbitByDegrees:$deltaDegrees"
    }

    override fun freeRotate(deltaYawDegrees: Float, deltaPitchDegrees: Float) {
        calls += "FreeRotate:$deltaYawDegrees,$deltaPitchDegrees"
    }

    override fun resetOrbit() {
        calls += "ResetOrbit"
    }

    override fun placeAtCenterOrFallback() {
        calls += "PlaceAtCenterOrFallback"
    }

    override fun setPlacementLocked(locked: Boolean) {
        calls += "SetPlacementLocked:$locked"
    }

    override fun resetARPlacement() {
        calls += "ResetARPlacement"
    }

    override fun setAudioMuted(muted: Boolean) {
        calls += "SetAudioMuted:$muted"
    }

    override fun toggleAudioMute() {
        calls += "ToggleAudioMute"
    }

    override fun setInputEnabled(enabled: Boolean) {
        calls += "SetInputEnabled:$enabled"
    }

    override fun setSceneActive(active: Boolean) {
        calls += "SetSceneActive:$active"
    }

    override fun setViewMode(mode: String) {
        calls += "SetViewMode:$mode"
    }

    override fun setViewportCenter(viewportX: Float, viewportY: Float) {
        calls += "SetViewportCenter:$viewportX,$viewportY"
    }

    override fun setGestureMode(mode: GestureInteractionMode) {
        calls += "SetGestureMode:${mode.wireName}"
    }

    override fun panByViewportDelta(deltaViewportX: Float, deltaViewportY: Float) {
        calls += "PanByViewportDelta:$deltaViewportX,$deltaViewportY"
    }

    override fun captureSnapshot(label: String) {
        calls += "CaptureSnapshot:$label"
    }

    override fun notifyCameraPermissionGranted() {
        calls += "NotifyCameraPermissionGranted"
    }

    override fun requestStateSnapshot() {
        calls += "RequestStateSnapshot"
    }
}

class CurugStateControllerTest {

    private lateinit var gateway: FakeUnityCommandGateway
    private var permissionRequests = 0
    private lateinit var controller: CurugStateController

    @Before
    fun setUp() {
        gateway = FakeUnityCommandGateway()
        permissionRequests = 0
        controller = CurugStateController(
            gateway = gateway,
            onRequestCameraPermission = { permissionRequests++ }
        )
    }

    @Test
    fun navigationAndBackStack_behavesLikeStateMachine() {
        // Mutual exclusion on home cards
        controller.toggleWeatherCard()
        assertTrue(controller.uiState.value.weatherCardExpanded)
        assertFalse(controller.uiState.value.forestCardExpanded)

        controller.toggleForestCard()
        assertFalse(controller.uiState.value.weatherCardExpanded)
        assertTrue(controller.uiState.value.forestCardExpanded)

        // Back collapses expanded card first
        assertTrue(controller.goBack())
        assertFalse(controller.uiState.value.forestCardExpanded)

        // Switching tab then backing returns to Beranda
        controller.selectHomeTab(HomeTab.Atmosfer)
        assertEquals(HomeTab.Atmosfer, controller.uiState.value.activeHomeTab)
        assertTrue(controller.goBack())
        assertEquals(HomeTab.Beranda, controller.uiState.value.activeHomeTab)

        // At root Home, goBack returns false so Activity can background
        assertFalse(controller.goBack())

        // ARCamera sheet mode pops back to WeatherControl before popping screen
        controller.navigateTo(CurugScreen.ARCamera)
        controller.setARSheetMode(ARSheetMode.MarkerInfo)
        assertTrue(controller.goBack())
        assertEquals(CurugScreen.ARCamera, controller.uiState.value.currentScreen)
        assertEquals(ARSheetMode.WeatherControl, controller.uiState.value.arSheetMode)

        assertTrue(controller.goBack())
        assertEquals(CurugScreen.Home, controller.uiState.value.currentScreen)

        // ReturnHome clears history
        controller.navigateTo(CurugScreen.WaterfallDetail)
        controller.navigateTo(CurugScreen.ScaleMicroclimate)
        assertEquals(2, controller.historyDepth)
        controller.returnHome()
        assertEquals(0, controller.historyDepth)
        assertEquals(CurugScreen.Home, controller.uiState.value.currentScreen)
    }

    @Test
    fun screenTransitions_toggleUnityTouchInputCorrectly() {
        controller.onCameraPermissionResult(true)
        controller.navigateTo(CurugScreen.ARCamera)
        assertEquals("SetInputEnabled:true", gateway.calls.last())

        // ScaleMicroclimate captures drag and vertical ruler directly in Compose
        controller.navigateTo(CurugScreen.ScaleMicroclimate)
        assertEquals("SetInputEnabled:false", gateway.calls.last())

        controller.navigateTo(CurugScreen.NightSimulation)
        assertEquals("SetInputEnabled:true", gateway.calls.last())

        controller.navigateTo(CurugScreen.OfflineCache)
        assertEquals("SetInputEnabled:false", gateway.calls.last())
    }

    @Test
    fun cameraPermissionFlow_defersARCameraUntilGrantedAndNeverActivatesEarly() {
        controller.openARCameraExperience()
        assertEquals(1, permissionRequests)
        // Must stay on ARScanning with Unity AR scene inactive while permission dialog is open
        assertEquals(CurugScreen.ARScanning, controller.uiState.value.currentScreen)
        assertTrue(gateway.calls.contains("SetSceneActive:false"))
        assertFalse(gateway.calls.contains("SetViewMode:arcamera"))
        assertFalse(gateway.calls.contains("PlaceAtCenterOrFallback"))

        gateway.calls.clear()
        controller.onCameraPermissionResult(true)
        assertTrue(controller.uiState.value.cameraPermissionGranted)
        assertEquals(CurugScreen.ARCamera, controller.uiState.value.currentScreen)
        assertTrue(gateway.calls.contains("SetViewMode:arcamera"))
        assertTrue(gateway.calls.contains("SetSceneActive:true"))
        assertTrue(gateway.calls.contains("PlaceAtCenterOrFallback"))
        assertTrue(gateway.calls.contains("NotifyCameraPermissionGranted"))

        // Denying camera permission keeps scene inactive and informs user
        val deniedGateway = FakeUnityCommandGateway()
        val deniedController = CurugStateController(
            gateway = deniedGateway,
            onRequestCameraPermission = { permissionRequests++ }
        )
        deniedController.openARCameraExperience()
        assertEquals(2, permissionRequests)
        assertEquals(CurugScreen.ARScanning, deniedController.uiState.value.currentScreen)
        deniedController.onCameraPermissionResult(false)
        assertEquals(CurugScreen.ARScanning, deniedController.uiState.value.currentScreen)
        assertTrue(deniedController.uiState.value.toast?.isError == true)
        assertFalse(deniedGateway.calls.contains("SetViewMode:arcamera"))
    }

    @Test
    fun atmosphericScaleOrbitAndSimulationCommands_updateStateAndDispatchGateway() {
        controller.setWeatherManually(WeatherState.Badai)
        assertEquals(WeatherState.Badai, controller.uiState.value.snapshot.weatherState)
        assertTrue(controller.uiState.value.snapshot.weatherManual)
        assertTrue(gateway.calls.contains("SetWeather:Badai"))

        controller.setTimeManually(TimeOfDayPeriod.Malam)
        assertEquals(TimeOfDayPeriod.Malam, controller.uiState.value.snapshot.timePeriod)
        assertTrue(controller.uiState.value.snapshot.timeManual)
        assertTrue(gateway.calls.contains("SetTimeOfDay:Malam"))

        controller.resumeAutoSatelliteAndWib()
        assertFalse(controller.uiState.value.snapshot.weatherManual)
        assertFalse(controller.uiState.value.snapshot.timeManual)
        assertTrue(gateway.calls.contains("ResumeAutoWeatherAndTime"))

        controller.toggleAudioMute()
        assertTrue(controller.uiState.value.snapshot.audioMuted)
        assertTrue(gateway.calls.contains("ToggleAudioMute"))

        controller.setScaleMeters(1.2f)
        assertEquals(1.2f, controller.uiState.value.snapshot.scaleMeters, 0.001f)
        controller.cycleScalePreset()
        assertEquals(2.4f, controller.uiState.value.snapshot.scaleMeters, 0.001f)

        controller.orbitDiorama(90f)
        assertTrue(controller.uiState.value.orbit360HighlightActive)
        assertEquals(90f, controller.uiState.value.snapshot.yawDegrees, 0.001f)
        controller.resetOrbit()
        assertFalse(controller.uiState.value.orbit360HighlightActive)
        assertEquals(0f, controller.uiState.value.snapshot.yawDegrees, 0.001f)

        controller.adjustFxScale(0.3f)
        assertEquals(1.9f, controller.uiState.value.snapshot.fxScale, 0.001f)

        controller.captureARPhoto()
        assertTrue(controller.uiState.value.isCapturingPhoto)
        assertTrue(gateway.calls.any { it.startsWith("CaptureSnapshot:") })

        controller.resetSimulationToDefault()
        assertEquals(WeatherState.Cerah, controller.uiState.value.snapshot.weatherState)
        assertEquals(TimeOfDayPeriod.Siang, controller.uiState.value.snapshot.timePeriod)
        assertEquals(0.6f, controller.uiState.value.snapshot.scaleMeters, 0.001f)
        assertEquals("Simulasi direset \u00B7 Cerah Siang \u00B7 0.6 M", controller.uiState.value.toast?.message)
    }

    @Test
    fun freeRotateDiorama_sendsYawAndPitchAndUpdatesOrbitState() {
        controller.freeRotateDiorama(deltaYawDegrees = -15.5f, deltaPitchDegrees = 22.0f)

        assertTrue(gateway.calls.contains("FreeRotate:-15.5,22.0"))
        assertTrue(controller.uiState.value.orbit360HighlightActive)
        assertEquals(344.5f, controller.uiState.value.snapshot.yawDegrees, 0.001f)
    }

    @Test
    fun openDiorama3DExperience_entersDioramaModeWithoutCameraPermission() {
        controller.openDiorama3DExperience()

        assertEquals(0, permissionRequests)
        assertEquals(CurugScreen.Diorama3D, controller.uiState.value.currentScreen)
        assertTrue(gateway.calls.contains("SetViewMode:diorama3d"))
        assertTrue(gateway.calls.contains("SetSceneActive:true"))
        assertTrue(gateway.calls.contains("PlaceAtCenterOrFallback"))
    }

    @Test
    fun leaving3DScreensOrBackgrounding_pausesSceneAndAudio() {
        controller.openDiorama3DExperience()
        gateway.calls.clear()

        assertTrue(controller.goBack())
        assertEquals(CurugScreen.Home, controller.uiState.value.currentScreen)
        assertTrue(gateway.calls.contains("SetSceneActive:false"))

        controller.navigateTo(CurugScreen.ARCamera)
        gateway.calls.clear()
        controller.navigateTo(CurugScreen.OfflineCache)
        assertTrue(gateway.calls.contains("SetSceneActive:false"))

        controller.navigateTo(CurugScreen.NightSimulation)
        gateway.calls.clear()
        controller.onAppBackgrounded()
        assertTrue(gateway.calls.contains("SetSceneActive:false"))

        gateway.calls.clear()
        controller.onAppResumed()
        assertTrue(gateway.calls.contains("SetSceneActive:true"))
        assertTrue(gateway.calls.contains("SetViewMode:diorama3d"))
    }

    @Test
    fun handleARScanAction_doesNotNavigateWhileWaitingForPlane() {
        controller.onCameraPermissionResult(true)
        controller.applySnapshotForTesting(
            NativeStateSnapshot(
                arStatus = ARHealthStatus.Scanning,
                isPlaced = false,
                planeCount = 0
            )
        )
        controller.navigateTo(CurugScreen.ARScanning)
        gateway.calls.clear()

        controller.handleARScanAction()

        assertEquals(CurugScreen.ARScanning, controller.uiState.value.currentScreen)
        assertFalse(gateway.calls.contains("PlaceAtCenterOrFallback"))
        assertFalse(gateway.calls.any { it.startsWith("SetPlacementLocked:") })
    }

    @Test
    fun scaleDioramaByFactor_scalesClampedAndDispatchesSetScaleMeters() {
        controller.setScaleMeters(0.6f)
        gateway.calls.clear()

        controller.scaleDioramaByFactor(2.0f)
        assertEquals(1.2f, controller.uiState.value.snapshot.scaleMeters, 0.001f)
        assertTrue(gateway.calls.any { it.startsWith("SetScaleMeters:") })

        controller.scaleDioramaByFactor(10.0f)
        assertEquals(2.4f, controller.uiState.value.snapshot.scaleMeters, 0.001f)
    }

    @Test
    fun networkDisconnectAndReconnect_navigatesOnceAndRecoversAutomatically() {
        assertTrue(controller.uiState.value.isNetworkConnected)

        // Putus internet: langsung buka OfflineCache sekali
        controller.onNetworkAvailabilityChanged(false)
        assertFalse(controller.uiState.value.isNetworkConnected)
        assertEquals(CurugScreen.OfflineCache, controller.uiState.value.currentScreen)

        // User kembali ke Home saat masih offline -> tidak dipaksa balik ke OfflineCache lagi
        assertTrue(controller.goBack())
        assertEquals(CurugScreen.Home, controller.uiState.value.currentScreen)
        controller.onNetworkAvailabilityChanged(false)
        assertEquals(CurugScreen.Home, controller.uiState.value.currentScreen)

        // User klik sinkron satelit saat offline -> langsung ke OfflineCache
        controller.startSatelliteSync()
        assertEquals(CurugScreen.OfflineCache, controller.uiState.value.currentScreen)

        // Tersambung lagi -> refresh cuaca & tutup OfflineCache otomatis
        gateway.calls.clear()
        controller.onNetworkAvailabilityChanged(true)
        assertTrue(controller.uiState.value.isNetworkConnected)
        assertTrue(gateway.calls.contains("RefreshWeatherNow"))
        assertEquals(CurugScreen.Home, controller.uiState.value.currentScreen)
    }

    @Test
    fun openOfflineCacheFromSync_replacesSyncWithoutLeavingSyncOnBackStack() {
        controller.navigateTo(CurugScreen.SatelliteSync)
        assertEquals(1, controller.historyDepth)

        controller.openOfflineCacheFromSync()
        assertEquals(CurugScreen.OfflineCache, controller.uiState.value.currentScreen)
        assertEquals(1, controller.historyDepth)

        assertTrue(controller.goBack())
        assertEquals(CurugScreen.Home, controller.uiState.value.currentScreen)
    }

    @Test
    fun setViewportCenter_clampsAndFullScreenTransitionsResetToCenter() {
        controller.setViewportCenter(0.02f, 0.99f)
        assertTrue(gateway.calls.contains("SetViewportCenter:0.15,0.85"))

        gateway.calls.clear()
        controller.navigateTo(CurugScreen.ScaleMicroclimate)
        assertFalse(gateway.calls.any { it.startsWith("SetViewportCenter:0.5,") })

        gateway.calls.clear()
        controller.navigateTo(CurugScreen.Diorama3D)
        assertTrue(gateway.calls.contains("SetViewportCenter:0.5,0.5"))
    }

    @Test
    fun gestureModeToggleAndPan_updatesStateAndDispatchesBridgeCommands() {
        assertEquals(GestureInteractionMode.Rotate, controller.uiState.value.gestureMode)

        controller.toggleGestureMode()
        assertEquals(GestureInteractionMode.Pan, controller.uiState.value.gestureMode)
        assertTrue(gateway.calls.contains("SetGestureMode:pan"))

        controller.panDioramaByViewportDelta(0.12f, -0.08f)
        assertTrue(gateway.calls.contains("PanByViewportDelta:0.12,-0.08"))

        controller.setGestureMode(GestureInteractionMode.Rotate)
        assertEquals(GestureInteractionMode.Rotate, controller.uiState.value.gestureMode)
        assertTrue(gateway.calls.contains("SetGestureMode:rotate"))
    }
}
