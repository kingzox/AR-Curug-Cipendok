package com.curugcipendok.app.ui.screens

import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.core.FastOutLinearInEasing
import androidx.compose.animation.core.FastOutSlowInEasing
import androidx.compose.animation.core.Spring
import androidx.compose.animation.core.spring
import androidx.compose.animation.core.tween
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.scaleIn
import androidx.compose.animation.scaleOut
import androidx.compose.animation.slideInVertically
import androidx.compose.animation.slideOutVertically
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Icon
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.curugcipendok.app.bridge.NativeStateSnapshot
import com.curugcipendok.app.bridge.ScaleMath
import com.curugcipendok.app.bridge.TimeOfDayPeriod
import com.curugcipendok.app.bridge.WeatherState
import com.curugcipendok.app.bridge.WeatherSyncState
import com.curugcipendok.app.state.ARSheetMode
import com.curugcipendok.app.state.CurugScreen
import com.curugcipendok.app.state.CurugStateController
import com.curugcipendok.app.state.CurugUiState
import com.curugcipendok.app.state.GestureInteractionMode
import com.curugcipendok.app.ui.components.CurugChipButton
import com.curugcipendok.app.ui.components.CurugCircleIconButton
import com.curugcipendok.app.ui.components.CurugGestureModeTogglePill
import com.curugcipendok.app.ui.components.CurugIcons
import com.curugcipendok.app.ui.components.CurugPillButton
import com.curugcipendok.app.ui.components.CurugRoundedReticleCanvas
import com.curugcipendok.app.ui.components.CurugStatusPill
import com.curugcipendok.app.ui.components.CurugTopScrim
import com.curugcipendok.app.ui.components.safeStatusBarsPadding
import com.curugcipendok.app.ui.theme.BasaltCard
import com.curugcipendok.app.ui.theme.BasaltSurface
import com.curugcipendok.app.ui.theme.ChipGlassBorder
import com.curugcipendok.app.ui.theme.ChipGlassFill
import com.curugcipendok.app.ui.theme.ChipGlassFillLight
import com.curugcipendok.app.ui.theme.CurugTealDark
import com.curugcipendok.app.ui.theme.DarkCircleOverlay
import com.curugcipendok.app.ui.theme.DarkTextMuted
import com.curugcipendok.app.ui.theme.DarkTextPrimary
import com.curugcipendok.app.ui.theme.DarkTextSecondary
import com.curugcipendok.app.ui.theme.DmSansFamily
import com.curugcipendok.app.ui.theme.FernInkDark
import com.curugcipendok.app.ui.theme.FernLime
import com.curugcipendok.app.ui.theme.FernSubDark
import com.curugcipendok.app.ui.theme.GlassButtonBorder
import com.curugcipendok.app.ui.theme.GlassButtonDark
import com.curugcipendok.app.ui.theme.IbmPlexMonoFamily
import com.curugcipendok.app.ui.theme.InkPrimary
import com.curugcipendok.app.ui.theme.PureCloud
import com.curugcipendok.app.ui.theme.StatusPillBorder
import com.curugcipendok.app.ui.theme.WarnIcon
import java.util.Locale
import kotlin.math.max

@Composable
fun ARCameraAtmosphereScreen(
    uiState: CurugUiState,
    controller: CurugStateController,
    isDiorama3DMode: Boolean = false
) {
    val snapshot = uiState.snapshot
    val mode = uiState.arSheetMode
    var isPanelVisible by remember { mutableStateOf(true) }
    val tempText = String.format(Locale.US, "%.1f\u00B0C", snapshot.temperatureC)
    val autoMode = !snapshot.weatherManual && !snapshot.timeManual
    val isOffline = !uiState.isNetworkConnected ||
        snapshot.syncState == WeatherSyncState.CachedOffline ||
        snapshot.syncState == WeatherSyncState.OfflineNoCache

    val statusText = when {
        isDiorama3DMode -> when {
            snapshot.syncState == WeatherSyncState.Syncing -> "Sinkron satelit..."
            !uiState.isNetworkConnected || snapshot.syncState == WeatherSyncState.CachedOffline ->
                "Diorama 3D \u00B7 Offline"
            snapshot.syncState == WeatherSyncState.OfflineNoCache -> "Diorama 3D \u00B7 Manual"
            autoMode -> "Diorama 3D \u00B7 $tempText"
            else -> "Diorama 3D \u00B7 ${snapshot.weatherState.wireName}"
        }
        mode == ARSheetMode.MarkerDetected -> "Kamera AR \u00B7 Terkunci"
        mode == ARSheetMode.MarkerInfo -> "Info Spasial \u00B7 92 m"
        snapshot.syncState == WeatherSyncState.Syncing -> "Sinkron satelit..."
        !uiState.isNetworkConnected || snapshot.syncState == WeatherSyncState.CachedOffline ->
            "Kamera AR \u00B7 Offline"
        snapshot.syncState == WeatherSyncState.OfflineNoCache -> "Kamera AR \u00B7 Manual"
        autoMode -> "Kamera AR \u00B7 $tempText"
        else -> "Kamera AR \u00B7 ${snapshot.weatherState.wireName}"
    }

    val dotColor = when {
        mode == ARSheetMode.MarkerInfo -> CurugTealDark
        mode == ARSheetMode.MarkerDetected -> FernLime
        isOffline -> WarnIcon
        snapshot.syncState == WeatherSyncState.Syncing -> CurugTealDark
        autoMode -> FernLime
        else -> CurugTealDark
    }

    Box(modifier = Modifier.fillMaxSize()) {
        // Transparent top scrim over live ARCore camera
        CurugTopScrim(modifier = Modifier.align(Alignment.TopCenter))

        // Reticle hanya tampil saat Mode Kamera AR dengan panel terbuka pada state marker/hotspot
        if (!isDiorama3DMode &&
            isPanelVisible &&
            (mode == ARSheetMode.MarkerDetected || mode == ARSheetMode.MarkerInfo)
        ) {
            ARCenterViewfinder(
                mode = mode,
                scaleMeters = snapshot.scaleMeters,
                onOpenDetail = { controller.navigateTo(CurugScreen.WaterfallDetail) },
                onOpenScale = { controller.navigateTo(CurugScreen.ScaleMicroclimate) },
                modifier = Modifier
                    .align(Alignment.Center)
                    .padding(bottom = 56.dp)
            )
        }

        Column(
            modifier = Modifier
                .fillMaxSize()
                .safeStatusBarsPadding()
                .navigationBarsPadding(),
            verticalArrangement = Arrangement.SpaceBetween
        ) {
            // Top Bar + Mode Interaksi (Putar / Geser)
            Column(
                modifier = Modifier.fillMaxWidth(),
                horizontalAlignment = Alignment.CenterHorizontally,
                verticalArrangement = Arrangement.spacedBy(2.dp)
            ) {
                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .padding(horizontal = 20.dp, vertical = 12.dp),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(12.dp)
                ) {
                    CurugCircleIconButton(
                        icon = CurugIcons.ChevronLeft,
                        contentDescription = "Kembali",
                        backgroundColor = GlassButtonDark,
                        iconTint = DarkTextPrimary,
                        borderColor = GlassButtonBorder,
                        size = 48.dp,
                        iconSize = 20.dp,
                        onClick = { controller.goBack() }
                    )

                    CurugStatusPill(
                        text = statusText,
                        dotColor = dotColor,
                        onClick = {
                            if (isOffline) {
                                controller.navigateTo(CurugScreen.OfflineCache)
                            } else {
                                controller.startSatelliteSync()
                            }
                        },
                        modifier = Modifier.weight(1f)
                    )

                    CurugCircleIconButton(
                        icon = if (isDiorama3DMode) CurugIcons.RefreshCw else CurugIcons.SlidersHorizontal,
                        contentDescription = if (isDiorama3DMode) {
                            "Reset posisi diorama"
                        } else {
                            "Atur skala dan iklim mikro"
                        },
                        backgroundColor = FernLime,
                        iconTint = FernInkDark,
                        size = 48.dp,
                        iconSize = 20.dp,
                        onClick = {
                            if (isDiorama3DMode) {
                                controller.resetOrbit()
                            } else {
                                controller.navigateTo(CurugScreen.ScaleMicroclimate)
                            }
                        }
                    )
                }

                CurugGestureModeTogglePill(
                    activeMode = uiState.gestureMode,
                    onSelectMode = controller::setGestureMode,
                    onResetPosition = if (isDiorama3DMode) null else controller::resetOrbit
                )
            }

            // Bottom Frosted Atmosphere Sheet (hideable so AR diorama is unobstructed)
            Box(
                modifier = Modifier.fillMaxWidth(),
                contentAlignment = Alignment.BottomCenter
            ) {
                androidx.compose.animation.AnimatedVisibility(
                    visible = isPanelVisible,
                    enter = fadeIn(tween(240, easing = FastOutSlowInEasing)) + slideInVertically(
                        animationSpec = spring(
                            dampingRatio = Spring.DampingRatioNoBouncy,
                            stiffness = Spring.StiffnessMediumLow
                        ),
                        initialOffsetY = { it }
                    ),
                    exit = fadeOut(tween(180, easing = FastOutLinearInEasing)) + slideOutVertically(
                        animationSpec = tween(220, easing = FastOutSlowInEasing),
                        targetOffsetY = { it }
                    )
                ) {
                    Surface(
                        modifier = Modifier
                            .fillMaxWidth()
                            .padding(horizontal = 16.dp, vertical = 12.dp)
                            .clickable(
                                interactionSource = remember { MutableInteractionSource() },
                                indication = null,
                                onClick = {}
                            ),
                        shape = RoundedCornerShape(28.dp),
                        color = Color(0xDB16201A),
                        border = BorderStroke(1.dp, StatusPillBorder)
                    ) {
                        when {
                            isDiorama3DMode || mode == ARSheetMode.WeatherControl || mode == ARSheetMode.TimeControl -> {
                                WeatherTimeSheetContent(
                                    mode = if (mode == ARSheetMode.TimeControl) ARSheetMode.TimeControl else ARSheetMode.WeatherControl,
                                    isDiorama3DMode = isDiorama3DMode,
                                    gestureMode = uiState.gestureMode,
                                    snapshot = snapshot,
                                    controller = controller,
                                    onHidePanel = { isPanelVisible = false }
                                )
                            }
                            mode == ARSheetMode.MarkerDetected -> {
                                MarkerDetectedSheetContent(
                                    scaleMeters = snapshot.scaleMeters,
                                    controller = controller
                                )
                            }
                            else -> {
                                MarkerInfoSheetContent(
                                    snapshot = snapshot,
                                    controller = controller
                                )
                            }
                        }
                    }
                }

                androidx.compose.animation.AnimatedVisibility(
                    visible = !isPanelVisible,
                    enter = fadeIn(tween(200, delayMillis = 80, easing = FastOutSlowInEasing)) +
                        slideInVertically(
                            animationSpec = spring(
                                dampingRatio = Spring.DampingRatioNoBouncy,
                                stiffness = Spring.StiffnessMedium
                            ),
                            initialOffsetY = { it / 2 }
                        ) +
                        scaleIn(
                            initialScale = 0.92f,
                            animationSpec = tween(200, delayMillis = 80, easing = FastOutSlowInEasing)
                        ),
                    exit = fadeOut(tween(120)) + scaleOut(
                        targetScale = 0.92f,
                        animationSpec = tween(120)
                    )
                ) {
                    Surface(
                        onClick = { isPanelVisible = true },
                        modifier = Modifier
                            .padding(bottom = 16.dp)
                            .height(42.dp),
                        shape = RoundedCornerShape(21.dp),
                        color = Color(0xDB16201A),
                        border = BorderStroke(1.dp, StatusPillBorder)
                    ) {
                        Row(
                            modifier = Modifier.padding(horizontal = 16.dp),
                            verticalAlignment = Alignment.CenterVertically,
                            horizontalArrangement = Arrangement.spacedBy(8.dp)
                        ) {
                            Icon(
                                imageVector = CurugIcons.SlidersHorizontal,
                                contentDescription = null,
                                tint = FernLime,
                                modifier = Modifier.size(16.dp)
                            )
                            Text(
                                text = "Tampilkan Kontrol",
                                fontFamily = DmSansFamily,
                                fontWeight = FontWeight.Medium,
                                fontSize = 13.sp,
                                color = DarkTextPrimary
                            )
                        }
                    }
                }
            }
        }
    }
}

@Composable
private fun ARCenterViewfinder(
    mode: ARSheetMode,
    scaleMeters: Float,
    onOpenDetail: () -> Unit,
    onOpenScale: () -> Unit,
    modifier: Modifier = Modifier
) {
    val cornerColor = when (mode) {
        ARSheetMode.MarkerDetected -> Color(0xCCFFFFFF)
        ARSheetMode.MarkerInfo -> Color(0x73FFFFFF)
        else -> Color(0xE0FFFFFF)
    }
    val scaleLabel = ScaleMath.formatScaleLabel(scaleMeters)

    Column(
        modifier = modifier,
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.spacedBy(12.dp)
    ) {
        Box(
            modifier = Modifier
                .size(width = 268.dp, height = 212.dp)
                .clip(RoundedCornerShape(16.dp)),
            contentAlignment = Alignment.Center
        ) {
            CurugRoundedReticleCanvas(
                bracketColor = cornerColor,
                strokeWidth = 2.dp,
                bracketArm = 32.dp,
                cornerRadius = 12.dp,
                modifier = Modifier.fillMaxSize()
            ) {
                drawLine(
                    color = Color(0xA68EEB65),
                    start = Offset(0f, size.height * 0.5f),
                    end = Offset(size.width, size.height * 0.5f),
                    strokeWidth = 1.25.dp.toPx()
                )

                if (mode == ARSheetMode.MarkerDetected) {
                    val radius = 28.dp.toPx()
                    drawCircle(
                        color = Color(0x388EEB65),
                        radius = radius
                    )
                    drawCircle(
                        color = FernLime,
                        radius = radius,
                        style = Stroke(width = 2.dp.toPx())
                    )
                    drawCircle(
                        color = FernLime,
                        radius = 5.dp.toPx()
                    )
                }
            }

            if (mode == ARSheetMode.MarkerInfo) {
                Surface(
                    onClick = onOpenDetail,
                    shape = RoundedCornerShape(21.dp),
                    color = Color(0xEB16201A),
                    border = BorderStroke(1.5.dp, Color(0xD98EEB65)),
                    modifier = Modifier.padding(bottom = 48.dp)
                ) {
                    Row(
                        modifier = Modifier.padding(horizontal = 16.dp, vertical = 11.dp),
                        verticalAlignment = Alignment.CenterVertically,
                        horizontalArrangement = Arrangement.spacedBy(8.dp)
                    ) {
                        Box(
                            modifier = Modifier
                                .size(8.dp)
                                .clip(CircleShape)
                                .background(FernLime)
                        )
                        Text(
                            text = "Tebing Curug \u00B7 92 m",
                            fontFamily = IbmPlexMonoFamily,
                            fontWeight = FontWeight.SemiBold,
                            fontSize = 12.sp,
                            color = DarkTextPrimary
                        )
                    }
                }
            }
        }

        val hintBg = when (mode) {
            ARSheetMode.MarkerDetected -> FernLime
            else -> Color(0xC718231D)
        }
        val hintFg = if (mode == ARSheetMode.MarkerDetected) FernInkDark else DarkTextPrimary
        val hintCopy = when (mode) {
            ARSheetMode.MarkerDetected -> "Bidang meja terdeteksi \u00B7 Miniatur $scaleLabel siap"
            ARSheetMode.MarkerInfo -> "Hotspot aktif \u00B7 Ketuk tombol di bawah untuk lanjut"
            else -> "Diorama terkunci \u00B7 $scaleLabel \u00B7 Cubit untuk zoom"
        }

        Surface(
            onClick = onOpenScale,
            shape = RoundedCornerShape(12.dp),
            color = hintBg
        ) {
            Text(
                text = hintCopy,
                fontFamily = DmSansFamily,
                fontWeight = FontWeight.Medium,
                fontSize = 11.sp,
                color = hintFg,
                textAlign = TextAlign.Center,
                modifier = Modifier.padding(horizontal = 12.dp, vertical = 6.dp)
            )
        }
    }
}

@Composable
private fun WeatherTimeSheetContent(
    mode: ARSheetMode,
    isDiorama3DMode: Boolean,
    gestureMode: GestureInteractionMode,
    snapshot: NativeStateSnapshot,
    controller: CurugStateController,
    onHidePanel: () -> Unit
) {
    val muted = snapshot.audioMuted
    val audioSubtitle = when {
        muted -> "Audio alam dibisukan \u00B7 Ketuk untuk aktifkan"
        snapshot.weatherState == WeatherState.Badai -> "Audio hujan deras & guntur aktif \u00B7 700 mdpl"
        snapshot.timePeriod == TimeOfDayPeriod.Malam -> "Audio jangkrik malam & curug aktif \u00B7 700 mdpl"
        else -> "Audio alam 5-layer aktif \u00B7 700 mdpl"
    }

    val effectiveRain = when (snapshot.weatherState) {
        WeatherState.Cerah -> 0f
        WeatherState.Badai -> max(snapshot.rainMmPerHour, 8.4f)
        WeatherState.Gerimis -> max(snapshot.rainMmPerHour, 0.2f)
    }
    val rainLabel = String.format(Locale.US, "%.1f mm/jam", effectiveRain)
    val weatherIcon: ImageVector = when (snapshot.weatherState) {
        WeatherState.Badai -> CurugIcons.CloudStorm
        WeatherState.Gerimis -> CurugIcons.CloudRain
        WeatherState.Cerah -> CurugIcons.Sun
    }

    Column(
        modifier = Modifier.padding(20.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp)
    ) {
        Row(
            modifier = Modifier.fillMaxWidth(),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Column(
                modifier = Modifier.weight(1f),
                verticalArrangement = Arrangement.spacedBy(2.dp)
            ) {
                Text(
                    text = "Curug Cipendok",
                    fontFamily = DmSansFamily,
                    fontWeight = FontWeight.SemiBold,
                    fontSize = 20.sp,
                    lineHeight = 24.sp,
                    color = DarkTextPrimary
                )
                Text(
                    text = audioSubtitle,
                    fontFamily = DmSansFamily,
                    fontWeight = FontWeight.Normal,
                    fontSize = 12.sp,
                    lineHeight = 16.sp,
                    color = DarkTextSecondary
                )
            }
            Spacer(modifier = Modifier.width(8.dp))
            CurugCircleIconButton(
                icon = if (muted) CurugIcons.VolumeOff else CurugIcons.VolumeOn,
                contentDescription = if (muted) "Aktifkan audio alam" else "Bisukan audio alam",
                backgroundColor = if (muted) BasaltCard else DarkCircleOverlay,
                iconTint = if (muted) DarkTextSecondary else DarkTextPrimary,
                borderColor = Color(0x29FFFFFF),
                onClick = controller::toggleAudioMute,
                size = 44.dp,
                iconSize = 18.dp
            )
            Spacer(modifier = Modifier.width(8.dp))
            CurugCircleIconButton(
                icon = CurugIcons.ChevronDown,
                contentDescription = "Sembunyikan kontrol",
                backgroundColor = DarkCircleOverlay,
                iconTint = DarkTextPrimary,
                borderColor = Color(0x29FFFFFF),
                onClick = onHidePanel,
                size = 44.dp,
                iconSize = 18.dp
            )
        }

        // Primary Weather Pill
        Surface(
            onClick = {
                if (mode == ARSheetMode.TimeControl) {
                    controller.setARSheetMode(ARSheetMode.WeatherControl)
                } else {
                    controller.navigateTo(CurugScreen.NightSimulation)
                }
            },
            modifier = Modifier
                .fillMaxWidth()
                .height(64.dp),
            shape = RoundedCornerShape(32.dp),
            color = FernLime
        ) {
            Row(
                modifier = Modifier
                    .fillMaxSize()
                    .padding(start = 10.dp, end = 16.dp),
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.spacedBy(12.dp)
            ) {
                Surface(
                    modifier = Modifier.size(44.dp),
                    shape = CircleShape,
                    color = PureCloud
                ) {
                    Box(contentAlignment = Alignment.Center) {
                        Icon(
                            imageVector = weatherIcon,
                            contentDescription = null,
                            tint = FernInkDark,
                            modifier = Modifier.size(20.dp)
                        )
                    }
                }
                Column(
                    modifier = Modifier.weight(1f),
                    verticalArrangement = Arrangement.spacedBy(2.dp)
                ) {
                    val sourceShort = if (snapshot.effectiveSource.startsWith("Open-Meteo")) {
                        "Open-Meteo"
                    } else {
                        snapshot.effectiveSource
                    }
                    Text(
                        text = if (snapshot.weatherManual) {
                            "Cuaca Manual \u00B7 Simulasi"
                        } else {
                            "Cuaca Satelit \u00B7 $sourceShort"
                        },
                        fontFamily = DmSansFamily,
                        fontWeight = FontWeight.Medium,
                        fontSize = 11.sp,
                        lineHeight = 14.sp,
                        color = FernSubDark,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                    Text(
                        text = "${snapshot.weatherState.wireName} \u00B7 $rainLabel",
                        fontFamily = DmSansFamily,
                        fontWeight = FontWeight.SemiBold,
                        fontSize = 15.sp,
                        lineHeight = 20.sp,
                        color = FernInkDark,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                }
                Icon(
                    imageVector = CurugIcons.MoreVertical,
                    contentDescription = "Buka simulasi penuh",
                    tint = FernInkDark,
                    modifier = Modifier.size(18.dp)
                )
            }
        }

        // Time Glass Pill
        Surface(
            onClick = {
                if (mode == ARSheetMode.TimeControl) {
                    controller.resumeAutoSatelliteAndWib()
                    controller.setARSheetMode(ARSheetMode.WeatherControl)
                } else {
                    controller.setARSheetMode(ARSheetMode.TimeControl)
                }
            },
            modifier = Modifier
                .fillMaxWidth()
                .height(64.dp),
            shape = RoundedCornerShape(32.dp),
            color = BasaltSurface,
            border = BorderStroke(
                1.dp,
                if (mode == ARSheetMode.TimeControl) FernLime else StatusPillBorder
            )
        ) {
            Row(
                modifier = Modifier
                    .fillMaxSize()
                    .padding(start = 10.dp, end = 16.dp),
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.spacedBy(12.dp)
            ) {
                Surface(
                    modifier = Modifier.size(44.dp),
                    shape = CircleShape,
                    color = PureCloud
                ) {
                    Box(contentAlignment = Alignment.Center) {
                        Icon(
                            imageVector = if (snapshot.timePeriod == TimeOfDayPeriod.Malam) {
                                CurugIcons.Moon
                            } else {
                                CurugIcons.Sun
                            },
                            contentDescription = null,
                            tint = InkPrimary,
                            modifier = Modifier.size(20.dp)
                        )
                    }
                }
                Column(
                    modifier = Modifier.weight(1f),
                    verticalArrangement = Arrangement.spacedBy(2.dp)
                ) {
                    Text(
                        text = if (snapshot.timeManual) {
                            "Waktu Manual \u00B7 Pilih Jam WIB"
                        } else {
                            "Waktu Lokal \u00B7 WIB (UTC+7)"
                        },
                        fontFamily = DmSansFamily,
                        fontWeight = FontWeight.Medium,
                        fontSize = 11.sp,
                        lineHeight = 14.sp,
                        color = DarkTextSecondary,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                    Text(
                        text = "${snapshot.timePeriod.wireName} \u00B7 ${snapshot.formattedWib}",
                        fontFamily = DmSansFamily,
                        fontWeight = FontWeight.SemiBold,
                        fontSize = 15.sp,
                        lineHeight = 20.sp,
                        color = DarkTextPrimary,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                }
                Icon(
                    imageVector = CurugIcons.MoreVertical,
                    contentDescription = "Ganti waktu WIB",
                    tint = DarkTextPrimary,
                    modifier = Modifier.size(18.dp)
                )
            }
        }

        // Quick Weather / Time Chips Row
        if (mode == ARSheetMode.WeatherControl) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                CurugChipButton(
                    text = "Cerah",
                    active = snapshot.weatherState == WeatherState.Cerah,
                    onClick = { controller.setWeatherManually(WeatherState.Cerah) },
                    cornerRadius = 12.dp,
                    height = 40.dp,
                    fontSize = 12.sp,
                    inactiveFill = ChipGlassFillLight,
                    inactiveBorder = ChipGlassBorder,
                    inactiveTextColor = DarkTextPrimary,
                    modifier = Modifier.weight(1f)
                )
                CurugChipButton(
                    text = "Gerimis",
                    active = snapshot.weatherState == WeatherState.Gerimis,
                    onClick = { controller.setWeatherManually(WeatherState.Gerimis) },
                    cornerRadius = 12.dp,
                    height = 40.dp,
                    fontSize = 12.sp,
                    inactiveFill = ChipGlassFillLight,
                    inactiveBorder = ChipGlassBorder,
                    inactiveTextColor = DarkTextPrimary,
                    modifier = Modifier.weight(1f)
                )
                CurugChipButton(
                    text = "Badai",
                    active = snapshot.weatherState == WeatherState.Badai,
                    onClick = { controller.setWeatherManually(WeatherState.Badai) },
                    cornerRadius = 12.dp,
                    height = 40.dp,
                    fontSize = 12.sp,
                    inactiveFill = ChipGlassFillLight,
                    inactiveBorder = ChipGlassBorder,
                    inactiveTextColor = DarkTextPrimary,
                    modifier = Modifier.weight(1f)
                )
                CurugChipButton(
                    text = "Auto WIB",
                    active = false,
                    onClick = controller::resumeAutoSatelliteAndWib,
                    cornerRadius = 12.dp,
                    height = 40.dp,
                    fontSize = 12.sp,
                    inactiveFill = ChipGlassFillLight,
                    inactiveBorder = ChipGlassBorder,
                    inactiveTextColor = DarkTextPrimary,
                    modifier = Modifier.weight(1f)
                )
            }
        } else {
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                TimeOfDayPeriod.entries.forEach { period ->
                    CurugChipButton(
                        text = period.wireName,
                        active = snapshot.timePeriod == period,
                        whiteWhenActive = true,
                        onClick = { controller.setTimeManually(period) },
                        cornerRadius = 12.dp,
                        height = 40.dp,
                        fontSize = 12.sp,
                        inactiveFill = ChipGlassFillLight,
                        inactiveBorder = ChipGlassBorder,
                        inactiveTextColor = DarkTextPrimary,
                        modifier = Modifier.weight(1f)
                    )
                }
            }
        }

        Text(
            text = when {
                mode == ARSheetMode.TimeControl -> "Ketuk kartu cuaca di atas untuk kembali ke kontrol cuaca"
                gestureMode == GestureInteractionMode.Pan -> "Mode Geser \u00B7 Seret 1/2 jari ke segala arah \u00B7 Cubit untuk zoom"
                isDiorama3DMode -> "1 jari putar bebas 3D \u00B7 2 jari geser posisi \u00B7 Cubit zoom"
                else -> "1 jari putar 360\u00B0 \u00B7 2 jari geser posisi \u00B7 Cubit zoom"
            },
            fontFamily = DmSansFamily,
            fontWeight = FontWeight.Normal,
            fontSize = 11.sp,
            lineHeight = 14.sp,
            color = DarkTextMuted,
            textAlign = TextAlign.Start,
            modifier = Modifier.fillMaxWidth()
        )
    }
}

@Composable
private fun MarkerDetectedSheetContent(
    scaleMeters: Float,
    controller: CurugStateController
) {
    val scaleLabel = ScaleMath.formatScaleLabel(scaleMeters)

    Column(
        modifier = Modifier.padding(20.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp)
    ) {
        Row(
            modifier = Modifier.fillMaxWidth(),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Column(
                modifier = Modifier.weight(1f),
                verticalArrangement = Arrangement.spacedBy(2.dp)
            ) {
                Text(
                    text = "Anchor AR Terkunci",
                    fontFamily = DmSansFamily,
                    fontWeight = FontWeight.SemiBold,
                    fontSize = 18.sp,
                    color = DarkTextPrimary
                )
                Text(
                    text = "Bidang datar stabil \u00B7 Skala awal $scaleLabel",
                    fontFamily = DmSansFamily,
                    fontSize = 12.sp,
                    color = DarkTextSecondary
                )
            }
            CurugCircleIconButton(
                icon = CurugIcons.Close,
                contentDescription = "Tutup panel anchor",
                backgroundColor = Color(0xFF2B3B32),
                iconTint = DarkTextPrimary,
                onClick = { controller.setARSheetMode(ARSheetMode.WeatherControl) },
                size = 44.dp,
                iconSize = 18.dp
            )
        }

        CurugPillButton(
            text = "Lihat Info Spasial Curug Cipendok",
            backgroundColor = FernLime,
            contentColor = FernInkDark,
            onClick = { controller.setARSheetMode(ARSheetMode.MarkerInfo) },
            height = 50.dp,
            cornerRadius = 25.dp,
            fontSize = 14.sp,
            modifier = Modifier.fillMaxWidth()
        )

        CurugPillButton(
            text = "Sesuaikan Skala $scaleLabel & Iklim Mikro",
            backgroundColor = Color(0xFF223128),
            contentColor = DarkTextPrimary,
            onClick = { controller.navigateTo(CurugScreen.ScaleMicroclimate) },
            height = 48.dp,
            cornerRadius = 24.dp,
            fontSize = 13.sp,
            modifier = Modifier.fillMaxWidth()
        )

        Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            CurugPillButton(
                text = "Pindai Ulang AR",
                backgroundColor = ChipGlassFill,
                contentColor = DarkTextPrimary,
                borderColor = ChipGlassBorder,
                onClick = controller::resetAndRescanAR,
                height = 46.dp,
                cornerRadius = 23.dp,
                fontSize = 12.5.sp,
                modifier = Modifier.weight(1f)
            )
            CurugPillButton(
                text = "Kontrol Atmosfer",
                backgroundColor = ChipGlassFill,
                contentColor = DarkTextPrimary,
                borderColor = ChipGlassBorder,
                onClick = { controller.setARSheetMode(ARSheetMode.WeatherControl) },
                height = 46.dp,
                cornerRadius = 23.dp,
                fontSize = 12.5.sp,
                modifier = Modifier.weight(1f)
            )
        }
    }
}

@Composable
private fun MarkerInfoSheetContent(
    snapshot: NativeStateSnapshot,
    controller: CurugStateController
) {
    val fxText = String.format(Locale.US, "%.2fx", snapshot.fxScale)
    val scaleLabel = ScaleMath.formatScaleLabel(snapshot.scaleMeters)

    Column(
        modifier = Modifier.padding(20.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp)
    ) {
        Row(
            modifier = Modifier.fillMaxWidth(),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Column(
                modifier = Modifier.weight(1f),
                verticalArrangement = Arrangement.spacedBy(2.dp)
            ) {
                Text(
                    text = "Info Ekosistem Curug",
                    fontFamily = DmSansFamily,
                    fontWeight = FontWeight.SemiBold,
                    fontSize = 18.sp,
                    color = DarkTextPrimary
                )
                Text(
                    text = "Lereng Gunung Slamet \u00B7 700 mdpl",
                    fontFamily = DmSansFamily,
                    fontSize = 12.sp,
                    color = DarkTextSecondary
                )
            }
            CurugCircleIconButton(
                icon = CurugIcons.Close,
                contentDescription = "Tutup info spasial",
                backgroundColor = Color(0xFF2B3B32),
                iconTint = DarkTextPrimary,
                onClick = { controller.setARSheetMode(ARSheetMode.WeatherControl) },
                size = 44.dp,
                iconSize = 18.dp
            )
        }

        Text(
            text = "Aliran jatuh bebas 92 meter membentuk mikroklimat lembap 99% dengan kabut permanen dan suara 5 lapis.",
            fontFamily = DmSansFamily,
            fontSize = 12.5.sp,
            lineHeight = 18.sp,
            color = Color(0xFFD3DFD7)
        )

        Surface(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(16.dp),
            color = Color(0xFF223128)
        ) {
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .padding(horizontal = 14.dp, vertical = 11.dp),
                horizontalArrangement = Arrangement.SpaceBetween
            ) {
                SpatialStatCol("92 m", "Tinggi", FernLime)
                SpatialStatCol(fxText, "Kabut FX", CurugTealDark)
                SpatialStatCol("5-Layer", "Audio 3D", DarkTextPrimary)
            }
        }

        Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            CurugPillButton(
                text = "Skala $scaleLabel",
                backgroundColor = FernLime,
                contentColor = FernInkDark,
                onClick = { controller.navigateTo(CurugScreen.ScaleMicroclimate) },
                height = 48.dp,
                cornerRadius = 24.dp,
                fontSize = 13.sp,
                modifier = Modifier.weight(1f)
            )
            CurugPillButton(
                text = "Simulasi Cuaca",
                backgroundColor = Color(0xFF2B3B32),
                contentColor = DarkTextPrimary,
                onClick = { controller.navigateTo(CurugScreen.NightSimulation) },
                height = 48.dp,
                cornerRadius = 24.dp,
                fontSize = 13.sp,
                modifier = Modifier.weight(1f)
            )
        }
    }
}

@Composable
private fun SpatialStatCol(
    value: String,
    label: String,
    valueColor: Color,
    modifier: Modifier = Modifier
) {
    Column(
        modifier = modifier,
        horizontalAlignment = Alignment.Start,
        verticalArrangement = Arrangement.spacedBy(2.dp)
    ) {
        Text(
            text = value,
            fontFamily = IbmPlexMonoFamily,
            fontWeight = FontWeight.SemiBold,
            fontSize = 14.sp,
            color = valueColor
        )
        Text(
            text = label,
            fontFamily = DmSansFamily,
            fontSize = 11.sp,
            color = DarkTextSecondary
        )
    }
}
