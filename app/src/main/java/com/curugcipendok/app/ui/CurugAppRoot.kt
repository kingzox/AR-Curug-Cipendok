package com.curugcipendok.app.ui

import androidx.compose.animation.Crossfade
import androidx.compose.animation.core.FastOutSlowInEasing
import androidx.compose.animation.core.tween
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.runtime.Composable
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import com.curugcipendok.app.state.CurugScreen
import com.curugcipendok.app.state.CurugStateController
import com.curugcipendok.app.ui.screens.ARCameraAtmosphereScreen
import com.curugcipendok.app.ui.screens.ARScanningScreen
import com.curugcipendok.app.ui.screens.HomeEcosystemScreen
import com.curugcipendok.app.ui.screens.NightSimulationScreen
import com.curugcipendok.app.ui.screens.OfflineCacheScreen
import com.curugcipendok.app.ui.screens.SatelliteSyncScreen
import com.curugcipendok.app.ui.screens.ScaleMicroclimateScreen
import com.curugcipendok.app.ui.screens.WaterfallDetailScreen

@Composable
fun CurugAppRoot(controller: CurugStateController) {
    val uiState by controller.uiState.collectAsState()

    Box(modifier = Modifier.fillMaxSize()) {
        Crossfade(
            targetState = uiState.currentScreen,
            animationSpec = tween(durationMillis = 220, easing = FastOutSlowInEasing),
            label = "screenTransition"
        ) { screen ->
            when (screen) {
                CurugScreen.Home -> HomeEcosystemScreen(uiState, controller)
                CurugScreen.WaterfallDetail -> WaterfallDetailScreen(uiState, controller)
                CurugScreen.Diorama3D -> ARCameraAtmosphereScreen(uiState, controller, isDiorama3DMode = true)
                CurugScreen.ARCamera -> ARCameraAtmosphereScreen(uiState, controller, isDiorama3DMode = false)
                CurugScreen.ScaleMicroclimate -> ScaleMicroclimateScreen(uiState, controller)
                CurugScreen.NightSimulation -> NightSimulationScreen(uiState, controller)
                CurugScreen.ARScanning -> ARScanningScreen(uiState, controller)
                CurugScreen.SatelliteSync -> SatelliteSyncScreen(uiState, controller)
                CurugScreen.OfflineCache -> OfflineCacheScreen(uiState, controller)
            }
        }
    }
}
