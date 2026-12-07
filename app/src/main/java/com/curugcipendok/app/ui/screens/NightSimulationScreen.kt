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
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Icon
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.curugcipendok.app.bridge.ScaleMath
import com.curugcipendok.app.bridge.TimeOfDayPeriod
import com.curugcipendok.app.bridge.WeatherState
import com.curugcipendok.app.state.CurugScreen
import com.curugcipendok.app.state.CurugStateController
import com.curugcipendok.app.state.CurugUiState
import com.curugcipendok.app.ui.components.CurugChipButton
import com.curugcipendok.app.ui.components.CurugCircleIconButton
import com.curugcipendok.app.ui.components.CurugGestureModeTogglePill
import com.curugcipendok.app.ui.components.CurugIcons
import com.curugcipendok.app.ui.components.CurugPillButton
import com.curugcipendok.app.ui.components.CurugStatusPill
import com.curugcipendok.app.ui.components.CurugToastBanner
import com.curugcipendok.app.ui.components.CurugTopScrim
import com.curugcipendok.app.ui.components.safeStatusBarsPadding
import com.curugcipendok.app.ui.theme.DarkCircleOverlay
import com.curugcipendok.app.ui.theme.DarkTextPrimary
import com.curugcipendok.app.ui.theme.DarkTextSecondary
import com.curugcipendok.app.ui.theme.DmSansFamily
import com.curugcipendok.app.ui.theme.FernInkDark
import com.curugcipendok.app.ui.theme.FernLime
import com.curugcipendok.app.ui.theme.GlassButtonBorder
import com.curugcipendok.app.ui.theme.GlassButtonDark
import com.curugcipendok.app.ui.theme.MoonlightBlue
import com.curugcipendok.app.ui.theme.MoonlightBorder
import com.curugcipendok.app.ui.theme.MoonlightPillBg
import com.curugcipendok.app.ui.theme.NightSheetBg
import com.curugcipendok.app.ui.theme.NightSummaryGlass
import com.curugcipendok.app.ui.theme.StatusPillBg
import com.curugcipendok.app.ui.theme.StatusPillBorder
import kotlinx.coroutines.delay
import java.util.Locale

@Composable
fun NightSimulationScreen(
    uiState: CurugUiState,
    controller: CurugStateController
) {
    val snapshot = uiState.snapshot
    val isAuto = !snapshot.weatherManual && !snapshot.timeManual
    val isNightManual = snapshot.timePeriod == TimeOfDayPeriod.Malam && !isAuto
    val tempText = String.format(Locale.US, "%.1f\u00B0C", snapshot.temperatureC)
    val scaleLabel = ScaleMath.formatScaleLabel(snapshot.scaleMeters)
    var isPanelVisible by remember { mutableStateOf(true) }

    LaunchedEffect(uiState.toast) {
        if (uiState.toast != null) {
            delay(3000L)
            controller.dismissToast()
        }
    }

    Box(modifier = Modifier.fillMaxSize()) {
        CurugTopScrim(modifier = Modifier.align(Alignment.TopCenter))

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
                        text = if (isAuto) {
                            "Live \u00B7 $tempText \u00B7 Auto WIB"
                        } else {
                            "${snapshot.timePeriod.wireName} \u00B7 ${snapshot.formattedWib} \u00B7 Demo"
                        },
                        dotColor = if (isNightManual) MoonlightBlue else FernLime,
                        backgroundColor = if (isNightManual) MoonlightPillBg else StatusPillBg,
                        borderColor = if (isNightManual) MoonlightBorder else StatusPillBorder,
                        onClick = controller::resumeAutoSatelliteAndWib,
                        modifier = Modifier.weight(1f)
                    )

                    CurugCircleIconButton(
                        icon = CurugIcons.RefreshCw,
                        contentDescription = "Reset simulasi ke awal",
                        backgroundColor = StatusPillBg,
                        iconTint = DarkTextPrimary,
                        borderColor = GlassButtonBorder,
                        size = 48.dp,
                        iconSize = 19.dp,
                        onClick = controller::resetSimulationToDefault
                    )
                }

                CurugGestureModeTogglePill(
                    activeMode = uiState.gestureMode,
                    onSelectMode = controller::setGestureMode
                )
            }

            // Middle space + Toast notification + NightSimulationSheet
            Column(
                modifier = Modifier.fillMaxWidth(),
                horizontalAlignment = Alignment.CenterHorizontally
            ) {
                AnimatedVisibility(
                    visible = uiState.toast != null,
                    enter = fadeIn(),
                    exit = fadeOut()
                ) {
                    uiState.toast?.let { toast ->
                        CurugToastBanner(
                            message = toast.message,
                            isError = toast.isError,
                            onDismiss = controller::dismissToast,
                            modifier = Modifier.padding(bottom = 8.dp)
                        )
                    }
                }

                // Bottom Frosted Simulation Sheet + Pill dalam satu container agar transisi tidak saling mendorong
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
                    color = NightSheetBg,
                    border = BorderStroke(1.dp, Color(0x29FFFFFF))
                ) {
                    Column(
                        modifier = Modifier.padding(20.dp),
                        verticalArrangement = Arrangement.spacedBy(14.dp)
                    ) {
                        // Sheet Header + Snapshot Camera Button
                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            verticalAlignment = Alignment.CenterVertically
                        ) {
                            Column(
                                modifier = Modifier.weight(1f),
                                verticalArrangement = Arrangement.spacedBy(2.dp)
                            ) {
                                Text(
                                    text = "Simulasi Atmosfer",
                                    fontFamily = DmSansFamily,
                                    fontWeight = FontWeight.SemiBold,
                                    fontSize = 19.sp,
                                    lineHeight = 24.sp,
                                    color = DarkTextPrimary
                                )
                                Text(
                                    text = if (isAuto) {
                                        "Mode otomatis aktif \u00B7 Open-Meteo Live"
                                    } else {
                                        "Mode manual aktif \u00B7 API terjeda"
                                    },
                                    fontFamily = DmSansFamily,
                                    fontWeight = FontWeight.Normal,
                                    fontSize = 12.sp,
                                    lineHeight = 16.sp,
                                    color = DarkTextSecondary
                                )
                            }
                            Spacer(modifier = Modifier.width(8.dp))
                            CurugCircleIconButton(
                                icon = CurugIcons.Camera,
                                contentDescription = "Ambil foto AR ke galeri",
                                backgroundColor = if (uiState.isCapturingPhoto) FernLime else DarkCircleOverlay,
                                iconTint = if (uiState.isCapturingPhoto) FernInkDark else DarkTextPrimary,
                                borderColor = if (uiState.isCapturingPhoto) FernLime else null,
                                onClick = controller::captureARPhoto,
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
                                onClick = { isPanelVisible = false },
                                size = 44.dp,
                                iconSize = 18.dp
                            )
                        }

                        // Weather Selector Row
                        Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                            Text(
                                text = "Pilih Cuaca",
                                fontFamily = DmSansFamily,
                                fontWeight = FontWeight.Medium,
                                fontSize = 12.sp,
                                color = DarkTextSecondary
                            )
                            Row(
                                modifier = Modifier.fillMaxWidth(),
                                horizontalArrangement = Arrangement.spacedBy(8.dp)
                            ) {
                                WeatherState.entries.forEach { weather ->
                                    val isSelected = snapshot.weatherState == weather
                                    val activeIcon = when (weather) {
                                        WeatherState.Badai -> CurugIcons.CloudStorm
                                        WeatherState.Gerimis -> CurugIcons.CloudRain
                                        WeatherState.Cerah -> CurugIcons.Sun
                                    }
                                    CurugChipButton(
                                        text = weather.wireName,
                                        active = isSelected,
                                        onClick = { controller.setWeatherManually(weather) },
                                        height = 48.dp,
                                        cornerRadius = 14.dp,
                                        fontSize = 12.5.sp,
                                        leadingIcon = if (isSelected) activeIcon else null,
                                        leadingIconSize = 14.dp,
                                        iconSpacing = 4.dp,
                                        modifier = Modifier.weight(1f)
                                    )
                                }
                            }
                        }

                        // Time Selector Row
                        Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                            Text(
                                text = "Pilih Waktu (WIB)",
                                fontFamily = DmSansFamily,
                                fontWeight = FontWeight.Medium,
                                fontSize = 12.sp,
                                color = DarkTextSecondary
                            )
                            Row(
                                modifier = Modifier.fillMaxWidth(),
                                horizontalArrangement = Arrangement.spacedBy(8.dp)
                            ) {
                                TimeOfDayPeriod.entries.forEach { period ->
                                    val isSelected = snapshot.timePeriod == period
                                    CurugChipButton(
                                        text = period.wireName,
                                        active = isSelected,
                                        whiteWhenActive = true,
                                        onClick = { controller.setTimeManually(period) },
                                        height = 48.dp,
                                        cornerRadius = 14.dp,
                                        fontSize = 12.5.sp,
                                        leadingIcon = if (isSelected && period == TimeOfDayPeriod.Malam) {
                                            CurugIcons.Moon
                                        } else {
                                            null
                                        },
                                        leadingIconSize = 14.dp,
                                        iconSpacing = 4.dp,
                                        modifier = Modifier.weight(1f)
                                    )
                                }
                            }
                        }

                        // Dynamic Atmosphere & Audio Summary Banner
                        val bannerTitle = if (isAuto) {
                            "Auto Satelit + WIB Aktif \u00B7 $tempText"
                        } else {
                            ScaleMath.atmosphereTitle(snapshot.weatherState, snapshot.timePeriod)
                        }
                        val bannerSub = if (isAuto) {
                            "Sinkron langsung: ${snapshot.weatherState.wireName} \u00B7 ${snapshot.timePeriod.wireName} (${snapshot.formattedWib})"
                        } else {
                            ScaleMath.atmosphereAudioSubtitle(snapshot.weatherState, snapshot.timePeriod)
                        }

                        Surface(
                            onClick = { controller.navigateTo(CurugScreen.ScaleMicroclimate) },
                            modifier = Modifier.fillMaxWidth(),
                            shape = RoundedCornerShape(14.dp),
                            color = NightSummaryGlass,
                            border = if (isAuto) BorderStroke(1.dp, FernLime) else null
                        ) {
                            Column(
                                modifier = Modifier.padding(horizontal = 14.dp, vertical = 10.dp),
                                verticalArrangement = Arrangement.spacedBy(2.dp)
                            ) {
                                Text(
                                    text = bannerTitle,
                                    fontFamily = DmSansFamily,
                                    fontWeight = FontWeight.SemiBold,
                                    fontSize = 12.sp,
                                    color = DarkTextPrimary
                                )
                                Text(
                                    text = bannerSub,
                                    fontFamily = DmSansFamily,
                                    fontWeight = FontWeight.Normal,
                                    fontSize = 11.sp,
                                    color = DarkTextSecondary
                                )
                            }
                        }

                        // Primary CTA
                        CurugPillButton(
                            text = if (isAuto) {
                                "Buka Kamera AR Live ($scaleLabel)"
                            } else {
                                "Kembali ke Auto Satelit + WIB"
                            },
                            backgroundColor = FernLime,
                            contentColor = FernInkDark,
                            leadingIcon = if (isAuto) CurugIcons.Cube3D else CurugIcons.RefreshCw,
                            leadingIconTint = FernInkDark,
                            iconSize = 16.dp,
                            iconSpacing = 6.dp,
                            onClick = {
                                if (isAuto) {
                                    controller.openARCameraExperience()
                                } else {
                                    controller.resumeAutoSatelliteAndWib()
                                    controller.showToast("Auto Satelit + WIB dipulihkan")
                                }
                            },
                            height = 48.dp,
                            cornerRadius = 16.dp,
                            fontSize = 13.sp,
                            modifier = Modifier.fillMaxWidth()
                        )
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
                        color = NightSheetBg,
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
}
