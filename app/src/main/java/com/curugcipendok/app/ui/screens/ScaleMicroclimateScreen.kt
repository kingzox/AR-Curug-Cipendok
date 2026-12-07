package com.curugcipendok.app.ui.screens

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.gestures.awaitEachGesture
import androidx.compose.foundation.gestures.awaitFirstDown
import androidx.compose.foundation.gestures.calculatePan
import androidx.compose.foundation.gestures.calculateRotation
import androidx.compose.foundation.gestures.calculateZoom
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.WindowInsets
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.navigationBars
import androidx.compose.foundation.layout.offset
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.layout.windowInsetsBottomHeight
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Rect
import androidx.compose.ui.geometry.RoundRect
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.PathOperation
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.input.pointer.positionChanged
import androidx.compose.ui.layout.onGloballyPositioned
import androidx.compose.ui.layout.onSizeChanged
import androidx.compose.ui.layout.positionInRoot
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.IntOffset
import androidx.compose.ui.unit.IntSize
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.compose.ui.zIndex
import com.curugcipendok.app.bridge.ScaleMath
import com.curugcipendok.app.state.CurugScreen
import com.curugcipendok.app.state.CurugStateController
import com.curugcipendok.app.state.CurugUiState
import com.curugcipendok.app.state.GestureInteractionMode
import com.curugcipendok.app.ui.components.CurugCircleIconButton
import com.curugcipendok.app.ui.components.CurugGestureModeTogglePill
import com.curugcipendok.app.ui.components.CurugIcons
import com.curugcipendok.app.ui.components.safeStatusBarsPadding
import com.curugcipendok.app.ui.theme.BasaltForest
import com.curugcipendok.app.ui.theme.CardBorderLight
import com.curugcipendok.app.ui.theme.CurugTealDark
import com.curugcipendok.app.ui.theme.DarkTextMuted
import com.curugcipendok.app.ui.theme.DarkTextPrimary
import com.curugcipendok.app.ui.theme.DarkTextSecondary
import com.curugcipendok.app.ui.theme.DividerHairline
import com.curugcipendok.app.ui.theme.DmSansFamily
import com.curugcipendok.app.ui.theme.FernInkDark
import com.curugcipendok.app.ui.theme.FernLime
import com.curugcipendok.app.ui.theme.HighlandMist
import com.curugcipendok.app.ui.theme.IbmPlexMonoFamily
import com.curugcipendok.app.ui.theme.ImageBorderSubtle
import com.curugcipendok.app.ui.theme.InkMuted
import com.curugcipendok.app.ui.theme.InkPrimary
import com.curugcipendok.app.ui.theme.InkSecondary
import com.curugcipendok.app.ui.theme.NavDockSolid
import com.curugcipendok.app.ui.theme.PureCloud
import java.util.Locale
import kotlin.math.abs
import kotlin.math.roundToInt

private enum class DotColor { Lime, Teal, White }

private data class DotSpec(
    val u: Float,
    val v: Float,
    val diaDp: Float,
    val kind: DotColor,
    val baseAlpha: Float,
    val row: Int
)

private val FIGMA_DROPLET_DOTS = listOf(
    // Row 0 (bottom-most)
    DotSpec(0.0303f, 0.7852f, 5f, DotColor.Lime, 0.72f, 0),
    DotSpec(0.1178f, 0.7734f, 6f, DotColor.White, 0.25f, 0),
    DotSpec(0.2086f, 0.7617f, 7f, DotColor.Teal, 0.9f, 0),
    DotSpec(0.2978f, 0.7617f, 9f, DotColor.Lime, 0.96f, 0),
    DotSpec(0.3854f, 0.75f, 10f, DotColor.Teal, 0.9f, 0),
    DotSpec(0.4745f, 0.7422f, 12f, DotColor.White, 0.88f, 0),
    DotSpec(0.5653f, 0.7305f, 13f, DotColor.Lime, 0.96f, 0),
    DotSpec(0.6529f, 0.7188f, 14f, DotColor.White, 0.88f, 0),
    DotSpec(0.7436f, 0.7148f, 15f, DotColor.Teal, 0.9f, 0),
    DotSpec(0.8312f, 0.7031f, 16f, DotColor.Lime, 0.96f, 0),
    DotSpec(0.922f, 0.6836f, 15f, DotColor.Teal, 0.9f, 0),
    // Row 1
    DotSpec(0.0287f, 0.6016f, 6f, DotColor.White, 0.25f, 1),
    DotSpec(0.1178f, 0.5938f, 8f, DotColor.White, 0.25f, 1),
    DotSpec(0.207f, 0.5859f, 10f, DotColor.Lime, 0.96f, 1),
    DotSpec(0.2962f, 0.5859f, 12f, DotColor.White, 0.88f, 1),
    DotSpec(0.3854f, 0.5781f, 14f, DotColor.White, 0.88f, 1),
    DotSpec(0.4761f, 0.5586f, 13f, DotColor.Lime, 0.96f, 1),
    DotSpec(0.5637f, 0.5547f, 16f, DotColor.White, 0.88f, 1),
    DotSpec(0.6529f, 0.5312f, 14f, DotColor.White, 0.88f, 1),
    DotSpec(0.742f, 0.5156f, 12f, DotColor.Lime, 0.96f, 1),
    DotSpec(0.8328f, 0.5117f, 15f, DotColor.White, 0.88f, 1),
    DotSpec(0.922f, 0.4883f, 13f, DotColor.White, 0.88f, 1),
    // Row 2
    DotSpec(0.0287f, 0.3984f, 10f, DotColor.White, 0.88f, 2),
    DotSpec(0.1178f, 0.3906f, 12f, DotColor.Lime, 0.72f, 2),
    DotSpec(0.207f, 0.3828f, 14f, DotColor.White, 0.88f, 2),
    DotSpec(0.2978f, 0.3633f, 11f, DotColor.Teal, 0.9f, 2),
    DotSpec(0.3869f, 0.3398f, 9f, DotColor.Lime, 0.96f, 2),
    DotSpec(0.4745f, 0.3438f, 14f, DotColor.Teal, 0.9f, 2),
    DotSpec(0.5653f, 0.3164f, 11f, DotColor.White, 0.88f, 2),
    DotSpec(0.6529f, 0.3203f, 16f, DotColor.Lime, 0.96f, 2),
    DotSpec(0.7436f, 0.3008f, 13f, DotColor.White, 0.88f, 2),
    DotSpec(0.8312f, 0.2734f, 10f, DotColor.Teal, 0.9f, 2),
    DotSpec(0.9204f, 0.2656f, 12f, DotColor.Lime, 0.96f, 2),
    // Row 3 (top-most)
    DotSpec(0.0303f, 0.168f, 7f, DotColor.Lime, 0.72f, 3),
    DotSpec(0.1194f, 0.1602f, 9f, DotColor.White, 0.88f, 3),
    DotSpec(0.207f, 0.1406f, 8f, DotColor.White, 0.88f, 3),
    DotSpec(0.2978f, 0.1523f, 13f, DotColor.Lime, 0.96f, 3),
    DotSpec(0.3869f, 0.1289f, 11f, DotColor.White, 0.88f, 3),
    DotSpec(0.4745f, 0.1016f, 8f, DotColor.White, 0.88f, 3),
    DotSpec(0.5637f, 0.1094f, 14f, DotColor.Lime, 0.96f, 3),
    DotSpec(0.6529f, 0.0781f, 10f, DotColor.White, 0.88f, 3),
    DotSpec(0.7436f, 0.0898f, 15f, DotColor.White, 0.88f, 3),
    DotSpec(0.8328f, 0.0742f, 11f, DotColor.Lime, 0.96f, 3),
    DotSpec(0.922f, 0.0664f, 9f, DotColor.White, 0.88f, 3)
)

@Composable
fun ScaleMicroclimateScreen(
    uiState: CurugUiState,
    controller: CurugStateController
) {
    val snapshot = uiState.snapshot
    val scaleLabel = ScaleMath.formatScaleLabel(snapshot.scaleMeters)
    val yawRounded = String.format(Locale.US, "%.0f\u00B0", snapshot.yawDegrees)
    val displayHumidity = if (abs(snapshot.fxScale - 1.60f) < 0.01f) {
        snapshot.humidityPercent
    } else {
        ScaleMath.computeDisplayHumidity(snapshot.humidityPercent, snapshot.fxScale)
    }
    val humidityLabel = String.format(Locale.US, "%.0f%%", displayHumidity)
    val rainLabel = String.format(Locale.US, "%.1f mm/jam", snapshot.rainMmPerHour)
    val fxLabel = String.format(Locale.US, "fxScale \u00B7 %.2fx", snapshot.fxScale)
    var rootSize by remember { mutableStateOf(IntSize.Zero) }
    var portalPos by remember { mutableStateOf(Offset.Zero) }
    var portalSize by remember { mutableStateOf(IntSize.Zero) }
    val currentGestureMode by rememberUpdatedState(uiState.gestureMode)
    val currentRootSize by rememberUpdatedState(rootSize)

    val viewportCenter = remember(rootSize, portalPos, portalSize) {
        if (rootSize.width > 0 && rootSize.height > 0 && portalSize.width > 0 && portalSize.height > 0) {
            val vx = ((portalPos.x + portalSize.width * 0.5f) / rootSize.width.toFloat()).coerceIn(0.15f, 0.85f)
            val vy = (1f - (portalPos.y + portalSize.height * 0.5f) / rootSize.height.toFloat()).coerceIn(0.15f, 0.85f)
            vx to vy
        } else {
            null
        }
    }

    LaunchedEffect(uiState.currentScreen, viewportCenter) {
        if (uiState.currentScreen == CurugScreen.ScaleMicroclimate && viewportCenter != null) {
            controller.setViewportCenter(viewportCenter.first, viewportCenter.second)
        }
    }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .onGloballyPositioned { rootSize = it.size }
    ) {
        // Top Opaque HighlandMist Header Bar
        Surface(
            color = HighlandMist,
            modifier = Modifier.fillMaxWidth()
        ) {
            Row(
                modifier = Modifier
                    .fillMaxWidth()
                    .safeStatusBarsPadding()
                    .padding(horizontal = 20.dp, vertical = 10.dp),
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.spacedBy(12.dp)
            ) {
                CurugCircleIconButton(
                    icon = CurugIcons.ChevronLeft,
                    contentDescription = "Kembali",
                    backgroundColor = NavDockSolid,
                    iconTint = InkPrimary,
                    size = 48.dp,
                    iconSize = 20.dp,
                    onClick = { controller.goBack() }
                )

                Column(
                    modifier = Modifier.weight(1f),
                    verticalArrangement = Arrangement.spacedBy(2.dp)
                ) {
                    Text(
                        text = "Skala & Iklim",
                        fontFamily = DmSansFamily,
                        fontWeight = FontWeight.SemiBold,
                        fontSize = 18.sp,
                        lineHeight = 22.sp,
                        color = InkPrimary
                    )
                    Text(
                        text = when {
                            uiState.gestureMode == GestureInteractionMode.Pan ->
                                "Mode Geser \u00B7 Seret posisi atau cubit zoom"
                            uiState.orbit360HighlightActive ->
                                "Orbit 360 aktif \u00B7 Sudut $yawRounded"
                            else ->
                                "1 jari putar \u00B7 2 jari geser/zoom \u00B7 Geser ruler"
                        },
                        fontFamily = DmSansFamily,
                        fontSize = 12.sp,
                        lineHeight = 16.sp,
                        color = InkSecondary,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                }

                Surface(
                    onClick = controller::cycleScalePreset,
                    modifier = Modifier.size(width = 74.dp, height = 40.dp),
                    shape = RoundedCornerShape(12.dp),
                    color = PureCloud,
                    border = BorderStroke(1.dp, DividerHairline)
                ) {
                    Box(contentAlignment = Alignment.Center) {
                        Text(
                            text = scaleLabel,
                            fontFamily = IbmPlexMonoFamily,
                            fontWeight = FontWeight.SemiBold,
                            fontSize = 12.sp,
                            color = InkPrimary
                        )
                    }
                }
            }
        }

        // Middle Split Section over transparent 3D diorama window cut out of HighlandMist frame
        Row(
            modifier = Modifier
                .fillMaxWidth()
                .weight(1f)
        ) {
            Spacer(
                modifier = Modifier
                    .width(16.dp)
                    .fillMaxHeight()
                    .background(HighlandMist)
            )

            // LEFT: 360 Orbit Gesture Window
            Column(
                modifier = Modifier
                    .weight(1f)
                    .fillMaxHeight()
            ) {
                Box(
                    modifier = Modifier
                        .fillMaxWidth()
                        .height(8.dp)
                        .background(HighlandMist)
                )

                Box(
                    modifier = Modifier
                        .fillMaxWidth()
                        .weight(1f)
                        .onGloballyPositioned { coords ->
                            portalPos = coords.positionInRoot()
                            portalSize = coords.size
                        }
                        .pointerInput(Unit) {
                            awaitEachGesture {
                                awaitFirstDown(requireUnconsumed = true)
                                do {
                                    val event = awaitPointerEvent()
                                    val pressedCount = event.changes.count { it.pressed }
                                    if (pressedCount == 0) break

                                    val zoom = event.calculateZoom()
                                    val rotation = event.calculateRotation()
                                    val pan = event.calculatePan()
                                    val rootW = currentRootSize.width.coerceAtLeast(1).toFloat()
                                    val rootH = currentRootSize.height.coerceAtLeast(1).toFloat()

                                    if (pressedCount >= 2) {
                                        if (abs(zoom - 1f) > 0.002f) {
                                            controller.scaleDioramaByFactor(zoom)
                                        }
                                        if (abs(pan.x) > 0.25f || abs(pan.y) > 0.25f) {
                                            controller.panDioramaByViewportDelta(
                                                deltaViewportX = pan.x / rootW,
                                                deltaViewportY = -pan.y / rootH
                                            )
                                        }
                                        if (abs(rotation) > 0.25f) {
                                            controller.freeRotateDiorama(
                                                deltaYawDegrees = rotation * 1.2f,
                                                deltaPitchDegrees = 0f
                                            )
                                        }
                                        event.changes.forEach { if (it.positionChanged()) it.consume() }
                                    } else if (abs(pan.x) > 0.25f || abs(pan.y) > 0.25f) {
                                        if (currentGestureMode == GestureInteractionMode.Pan) {
                                            controller.panDioramaByViewportDelta(
                                                deltaViewportX = pan.x / rootW,
                                                deltaViewportY = -pan.y / rootH
                                            )
                                        } else {
                                            controller.freeRotateDiorama(
                                                deltaYawDegrees = -pan.x * 0.45f,
                                                deltaPitchDegrees = -pan.y * 0.45f
                                            )
                                        }
                                        event.changes.forEach { if (it.positionChanged()) it.consume() }
                                    }
                                } while (event.changes.any { it.pressed })
                            }
                        }
                ) {
                    // Opaque HighlandMist corner cutouts around 24dp rounded transparent portal
                    Canvas(modifier = Modifier.fillMaxSize()) {
                        val cornerPx = 24.dp.toPx()
                        val outerPath = Path().apply {
                            addRect(Rect(0f, 0f, size.width, size.height))
                        }
                        val innerWindow = Path().apply {
                            addRoundRect(
                                RoundRect(
                                    rect = Rect(0f, 0f, size.width, size.height),
                                    cornerRadius = CornerRadius(cornerPx, cornerPx)
                                )
                            )
                        }
                        val maskPath = Path.combine(PathOperation.Difference, outerPath, innerWindow)
                        drawPath(path = maskPath, color = HighlandMist)

                        drawRoundRect(
                            color = if (uiState.orbit360HighlightActive) FernLime else ImageBorderSubtle,
                            cornerRadius = CornerRadius(cornerPx, cornerPx),
                            style = Stroke(width = if (uiState.orbit360HighlightActive) 1.5.dp.toPx() else 1.dp.toPx())
                        )
                    }

                    if (uiState.orbit360HighlightActive) {
                        Canvas(
                            modifier = Modifier
                                .align(Alignment.Center)
                                .size(width = 128.dp, height = 52.dp)
                        ) {
                            drawOval(
                                color = FernLime,
                                style = Stroke(width = 2.dp.toPx())
                            )
                        }
                    }

                    CurugGestureModeTogglePill(
                        activeMode = uiState.gestureMode,
                        onSelectMode = controller::setGestureMode,
                        modifier = Modifier
                            .align(Alignment.TopStart)
                            .padding(10.dp)
                    )

                    Surface(
                        onClick = {
                            if (uiState.orbit360HighlightActive || uiState.gestureMode == GestureInteractionMode.Pan) {
                                controller.resetOrbit()
                            } else {
                                controller.orbitDiorama(45f)
                            }
                        },
                        modifier = Modifier
                            .align(Alignment.BottomStart)
                            .padding(12.dp),
                        shape = RoundedCornerShape(10.dp),
                        color = if (uiState.orbit360HighlightActive) FernLime else Color(0xCC16201A)
                    ) {
                        Text(
                            text = if (uiState.orbit360HighlightActive) {
                                "Orbit $yawRounded \u00B7 Reset 0\u00B0"
                            } else {
                                "${snapshot.timePeriod.wireName} \u00B7 ${snapshot.formattedWib} \u00B7 360\u00B0"
                            },
                            fontFamily = IbmPlexMonoFamily,
                            fontWeight = FontWeight.Medium,
                            fontSize = 11.sp,
                            color = if (uiState.orbit360HighlightActive) FernInkDark else DarkTextPrimary,
                            modifier = Modifier.padding(horizontal = 10.dp, vertical = 6.dp)
                        )
                    }
                }

                Box(
                    modifier = Modifier
                        .fillMaxWidth()
                        .height(14.dp)
                        .background(HighlandMist)
                )
            }

            // RIGHT: Gap + Vertical Physical Scale Ruler (higher zIndex so ScaleBadge overlaps window cleanly)
            Box(
                modifier = Modifier
                    .zIndex(1f)
                    .fillMaxHeight()
                    .background(HighlandMist)
                    .padding(start = 16.dp, end = 16.dp, top = 8.dp, bottom = 14.dp)
            ) {
                VerticalScaleRuler(
                    scaleMeters = snapshot.scaleMeters,
                    scaleLabel = scaleLabel,
                    onScaleChanged = controller::setScaleMeters,
                    modifier = Modifier
                        .width(84.dp)
                        .fillMaxHeight()
                )
            }
        }

        // Bottom Microclimate Matrix Card in Opaque HighlandMist Frame
        Box(
            modifier = Modifier
                .fillMaxWidth()
                .background(HighlandMist)
                .padding(start = 16.dp, end = 16.dp, top = 4.dp, bottom = 14.dp)
        ) {
            Surface(
                modifier = Modifier
                    .fillMaxWidth()
                    .clickable(
                        interactionSource = remember { MutableInteractionSource() },
                        indication = null,
                        onClick = {}
                    ),
                shape = RoundedCornerShape(28.dp),
                color = BasaltForest
            ) {
                Column(
                    modifier = Modifier.padding(horizontal = 22.dp, vertical = 20.dp),
                    verticalArrangement = Arrangement.spacedBy(14.dp)
                ) {
                    Row(
                        modifier = Modifier.fillMaxWidth(),
                        verticalAlignment = Alignment.Top
                    ) {
                        Row(
                            modifier = Modifier.weight(1f),
                            verticalAlignment = Alignment.Bottom,
                            horizontalArrangement = Arrangement.spacedBy(10.dp)
                        ) {
                            Text(
                                text = humidityLabel,
                                fontFamily = IbmPlexMonoFamily,
                                fontWeight = FontWeight.SemiBold,
                                fontSize = 36.sp,
                                lineHeight = 40.sp,
                                letterSpacing = (-1).sp,
                                color = DarkTextPrimary
                            )
                            Text(
                                text = "Kelembapan",
                                fontFamily = DmSansFamily,
                                fontWeight = FontWeight.Normal,
                                fontSize = 13.sp,
                                lineHeight = 22.sp,
                                color = DarkTextSecondary,
                                modifier = Modifier.padding(bottom = 2.dp)
                            )
                        }

                        Column(
                            modifier = Modifier
                                .clip(RoundedCornerShape(10.dp))
                                .clickable(onClick = controller::startSatelliteSync)
                                .padding(horizontal = 4.dp, vertical = 2.dp),
                            horizontalAlignment = Alignment.End,
                            verticalArrangement = Arrangement.spacedBy(2.dp)
                        ) {
                            Text(
                                text = rainLabel,
                                fontFamily = IbmPlexMonoFamily,
                                fontWeight = FontWeight.Medium,
                                fontSize = 13.sp,
                                lineHeight = 18.sp,
                                color = CurugTealDark
                            )
                            Text(
                                text = snapshot.effectiveSource,
                                fontFamily = DmSansFamily,
                                fontWeight = FontWeight.Normal,
                                fontSize = 11.sp,
                                lineHeight = 14.sp,
                                color = DarkTextMuted
                            )
                        }
                    }

                    // 44-Dot Organic Moisture Matrix (Figma 2:315..2:358)
                    MoistureDotMatrix(
                        fxScale = snapshot.fxScale,
                        onClick = controller::cycleFxScalePreset,
                        modifier = Modifier
                            .fillMaxWidth()
                            .height(128.dp)
                    )

                    // Stepper Row: [ - ] Kabut & Percikan [ + ]
                    Row(
                        modifier = Modifier.fillMaxWidth(),
                        verticalAlignment = Alignment.CenterVertically,
                        horizontalArrangement = Arrangement.SpaceBetween
                    ) {
                        CurugCircleIconButton(
                            icon = CurugIcons.Minus,
                            contentDescription = "Kurangi intensitas kabut",
                            backgroundColor = FernLime,
                            iconTint = FernInkDark,
                            size = 48.dp,
                            iconSize = 20.dp,
                            onClick = { controller.adjustFxScale(-0.30f) }
                        )

                        Column(
                            horizontalAlignment = Alignment.CenterHorizontally,
                            verticalArrangement = Arrangement.spacedBy(2.dp)
                        ) {
                            Text(
                                text = "Kabut & Percikan",
                                fontFamily = DmSansFamily,
                                fontWeight = FontWeight.SemiBold,
                                fontSize = 14.sp,
                                lineHeight = 18.sp,
                                color = DarkTextPrimary,
                                textAlign = TextAlign.Center
                            )
                            Text(
                                text = fxLabel,
                                fontFamily = IbmPlexMonoFamily,
                                fontWeight = FontWeight.Medium,
                                fontSize = 12.sp,
                                lineHeight = 16.sp,
                                color = DarkTextMuted,
                                textAlign = TextAlign.Center
                            )
                        }

                        CurugCircleIconButton(
                            icon = CurugIcons.PlusBold,
                            contentDescription = "Tambah intensitas kabut",
                            backgroundColor = FernLime,
                            iconTint = FernInkDark,
                            size = 48.dp,
                            iconSize = 20.dp,
                            onClick = { controller.adjustFxScale(0.30f) }
                        )
                    }
                }
            }
        }

        Spacer(
            modifier = Modifier
                .fillMaxWidth()
                .windowInsetsBottomHeight(WindowInsets.navigationBars)
                .background(HighlandMist)
        )
    }
}

@Composable
private fun VerticalScaleRuler(
    scaleMeters: Float,
    scaleLabel: String,
    onScaleChanged: (Float) -> Unit,
    modifier: Modifier = Modifier
) {
    val norm = ScaleMath.widthToNormalized(scaleMeters)
    var headerHeightPx by remember { mutableIntStateOf(0) }
    var trackHeightPx by remember { mutableIntStateOf(0) }
    val density = LocalDensity.current
    val thumbHeightPx = with(density) { 52.dp.roundToPx() }
    val badgeHeightPx = with(density) { 34.dp.roundToPx() }

    Box(
        modifier = modifier.pointerInput(Unit) {
            awaitEachGesture {
                val down = awaitFirstDown(requireUnconsumed = false)
                fun updateFromY(posY: Float) {
                    if (trackHeightPx <= 0) return
                    val usable = (trackHeightPx - thumbHeightPx).coerceAtLeast(1)
                    val trackY = posY - headerHeightPx - thumbHeightPx / 2f
                    val t = (1f - trackY / usable.toFloat()).coerceIn(0f, 1f)
                    onScaleChanged(ScaleMath.normalizedToWidth(t))
                }
                updateFromY(down.position.y)
                down.consume()
                while (true) {
                    val event = awaitPointerEvent()
                    val change = event.changes.firstOrNull { it.id == down.id }
                        ?: event.changes.firstOrNull()
                        ?: break
                    if (!change.pressed) break
                    updateFromY(change.position.y)
                    change.consume()
                }
            }
        }
    ) {
        Surface(
            modifier = Modifier.fillMaxSize(),
            shape = RoundedCornerShape(22.dp),
            color = PureCloud,
            border = BorderStroke(1.dp, CardBorderLight)
        ) {
            Column(
                modifier = Modifier.fillMaxSize()
            ) {
                Column(
                    modifier = Modifier
                        .fillMaxWidth()
                        .onSizeChanged { headerHeightPx = it.height }
                        .padding(start = 14.dp, end = 10.dp, top = 16.dp, bottom = 10.dp)
                ) {
                    Text(
                        text = "max",
                        fontFamily = DmSansFamily,
                        fontWeight = FontWeight.Medium,
                        fontSize = 12.sp,
                        color = InkSecondary
                    )
                    Text(
                        text = "2.4 M",
                        fontFamily = IbmPlexMonoFamily,
                        fontWeight = FontWeight.Medium,
                        fontSize = 10.sp,
                        color = InkMuted
                    )
                }

                // Interactive Track Area (16 ticks matching Figma 2:282..2:297)
                Box(
                    modifier = Modifier
                        .fillMaxWidth()
                        .weight(1f)
                        .onSizeChanged { trackHeightPx = it.height }
                ) {
                    Canvas(modifier = Modifier.fillMaxSize()) {
                        val rightX = size.width - 10.dp.toPx()
                        val vPad = 6.dp.toPx()
                        val usable = (size.height - 2f * vPad).coerceAtLeast(1f)
                        for (i in 0..15) {
                            val t = i / 15f
                            val y = vPad + usable * t
                            val major = i % 4 == 0
                            val tickWidth = if (major) 22.dp.toPx() else 12.dp.toPx()
                            drawLine(
                                color = if (major) Color(0x59141D18) else Color(0x29141D18),
                                start = Offset(rightX - tickWidth, y),
                                end = Offset(rightX, y),
                                strokeWidth = if (major) 2.dp.toPx() else 1.5.dp.toPx(),
                                cap = StrokeCap.Round
                            )
                        }
                    }
                }

                Column(
                    modifier = Modifier
                        .fillMaxWidth()
                        .padding(start = 14.dp, end = 10.dp, top = 10.dp, bottom = 14.dp)
                ) {
                    Text(
                        text = "0.15 M",
                        fontFamily = IbmPlexMonoFamily,
                        fontWeight = FontWeight.Medium,
                        fontSize = 10.sp,
                        color = InkMuted
                    )
                    Text(
                        text = "min",
                        fontFamily = DmSansFamily,
                        fontWeight = FontWeight.Medium,
                        fontSize = 12.sp,
                        color = InkSecondary
                    )
                }
            }
        }

        val usableHeight = (trackHeightPx - thumbHeightPx).coerceAtLeast(1)
        val thumbTopInTrackPx = ((1f - norm) * usableHeight).roundToInt()
        val thumbOffsetY = headerHeightPx + thumbTopInTrackPx
        val badgeOffsetY = thumbOffsetY + (thumbHeightPx - badgeHeightPx) / 2

        // Thumb Handle protruding 4dp over ruler's right border
        Surface(
            modifier = Modifier
                .align(Alignment.TopEnd)
                .offset { IntOffset(x = 4.dp.roundToPx(), y = thumbOffsetY) }
                .size(width = 30.dp, height = 52.dp),
            shape = RoundedCornerShape(15.dp),
            color = PureCloud,
            border = BorderStroke(3.dp, FernLime)
        ) {
            Column(
                modifier = Modifier.fillMaxSize(),
                verticalArrangement = Arrangement.spacedBy(4.dp, Alignment.CenterVertically),
                horizontalAlignment = Alignment.CenterHorizontally
            ) {
                repeat(3) {
                    Box(
                        modifier = Modifier
                            .size(4.dp)
                            .clip(CircleShape)
                            .background(InkPrimary)
                    )
                }
            }
        }

        // Floating Fern Lime ScaleBadge extending cleanly across the left gap over the diorama window
        Surface(
            modifier = Modifier
                .align(Alignment.TopStart)
                .offset { IntOffset(x = (-58).dp.roundToPx(), y = badgeOffsetY) }
                .height(34.dp),
            shape = RoundedCornerShape(18.dp),
            color = FernLime
        ) {
            Box(
                modifier = Modifier.padding(horizontal = 14.dp),
                contentAlignment = Alignment.Center
            ) {
                Text(
                    text = scaleLabel,
                    fontFamily = IbmPlexMonoFamily,
                    fontWeight = FontWeight.SemiBold,
                    fontSize = 15.sp,
                    color = FernInkDark,
                    textAlign = TextAlign.Center
                )
            }
        }
    }
}

@Composable
private fun MoistureDotMatrix(
    fxScale: Float,
    onClick: () -> Unit,
    modifier: Modifier = Modifier
) {
    val visibleRows = when {
        fxScale >= 1.50f -> 4
        fxScale >= 1.10f -> 3
        fxScale >= 0.70f -> 2
        else -> 1
    }

    Canvas(
        modifier = modifier
            .clip(RoundedCornerShape(12.dp))
            .clickable(onClick = onClick)
    ) {
        val w = size.width
        val h = size.height
        FIGMA_DROPLET_DOTS.forEach { dot ->
            val baseColor = when (dot.kind) {
                DotColor.Lime -> FernLime
                DotColor.Teal -> CurugTealDark
                DotColor.White -> DarkTextPrimary
            }
            val alpha = if (dot.row < visibleRows) dot.baseAlpha else 0.16f
            drawCircle(
                color = baseColor.copy(alpha = alpha),
                radius = dot.diaDp.dp.toPx() * 0.5f,
                center = Offset(w * dot.u, h * dot.v)
            )
        }
    }
}
