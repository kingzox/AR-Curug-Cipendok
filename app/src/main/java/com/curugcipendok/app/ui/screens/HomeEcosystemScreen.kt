package com.curugcipendok.app.ui.screens

import android.os.Build
import androidx.compose.animation.AnimatedContent
import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.SizeTransform
import androidx.compose.animation.animateColorAsState
import androidx.compose.animation.animateContentSize
import androidx.compose.animation.core.FastOutSlowInEasing
import androidx.compose.animation.core.Spring
import androidx.compose.animation.core.animateDpAsState
import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.core.spring
import androidx.compose.animation.core.tween
import androidx.compose.animation.expandVertically
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.shrinkVertically
import androidx.compose.animation.slideInHorizontally
import androidx.compose.animation.slideOutHorizontally
import androidx.compose.animation.togetherWith
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Image
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.BoxWithConstraints
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.offset
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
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
import androidx.compose.ui.draw.clipToBounds
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.draw.drawWithContent
import androidx.compose.ui.draw.shadow
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.BlurEffect
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.TileMode
import androidx.compose.ui.graphics.drawscope.translate
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.graphics.layer.GraphicsLayer
import androidx.compose.ui.graphics.layer.drawLayer
import androidx.compose.ui.graphics.rememberGraphicsLayer
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.layout.layout
import androidx.compose.ui.layout.onGloballyPositioned
import androidx.compose.ui.layout.positionInRoot
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.IntOffset
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.curugcipendok.app.R
import com.curugcipendok.app.bridge.NativeStateSnapshot
import com.curugcipendok.app.bridge.ScaleMath
import com.curugcipendok.app.bridge.TimeOfDayPeriod
import com.curugcipendok.app.bridge.WeatherSyncState
import com.curugcipendok.app.state.CurugScreen
import com.curugcipendok.app.state.CurugStateController
import com.curugcipendok.app.state.CurugUiState
import com.curugcipendok.app.state.HomeTab
import com.curugcipendok.app.ui.components.CurugCircleIconButton
import com.curugcipendok.app.ui.components.CurugIcons
import com.curugcipendok.app.ui.components.CurugPillButton
import com.curugcipendok.app.ui.components.OverlappingCardStack
import com.curugcipendok.app.ui.components.safeStatusBarsPadding
import com.curugcipendok.app.ui.theme.BasaltCard
import com.curugcipendok.app.ui.theme.BasaltForest
import com.curugcipendok.app.ui.theme.BorderLight
import com.curugcipendok.app.ui.theme.CardBorderLight
import com.curugcipendok.app.ui.theme.CardBorderSubtle
import com.curugcipendok.app.ui.theme.CurugTealDark
import com.curugcipendok.app.ui.theme.CurugTealLight
import com.curugcipendok.app.ui.theme.DarkCircleOverlay
import com.curugcipendok.app.ui.theme.DarkTextPrimary
import com.curugcipendok.app.ui.theme.DarkTextSecondary
import com.curugcipendok.app.ui.theme.DividerHairline
import com.curugcipendok.app.ui.theme.DmSansFamily
import com.curugcipendok.app.ui.theme.FernCircleOverlay
import com.curugcipendok.app.ui.theme.FernInkDark
import com.curugcipendok.app.ui.theme.FernLime
import com.curugcipendok.app.ui.theme.FernSubDark
import com.curugcipendok.app.ui.theme.HighlandMist
import com.curugcipendok.app.ui.theme.IbmPlexMonoFamily
import com.curugcipendok.app.ui.theme.ImageBorderSubtle
import com.curugcipendok.app.ui.theme.InkMuted
import com.curugcipendok.app.ui.theme.InkPrimary
import com.curugcipendok.app.ui.theme.InkSecondary
import com.curugcipendok.app.ui.theme.LiquidGlassActivePill
import com.curugcipendok.app.ui.theme.LiquidGlassActiveRimBottom
import com.curugcipendok.app.ui.theme.LiquidGlassActiveRimTop
import com.curugcipendok.app.ui.theme.LiquidGlassInactiveIcon
import com.curugcipendok.app.ui.theme.LiquidGlassRimBottom
import com.curugcipendok.app.ui.theme.LiquidGlassRimDepth
import com.curugcipendok.app.ui.theme.LiquidGlassRimSide
import com.curugcipendok.app.ui.theme.LiquidGlassRimTop
import com.curugcipendok.app.ui.theme.LiquidGlassShadow
import com.curugcipendok.app.ui.theme.LiquidGlassSheenMid
import com.curugcipendok.app.ui.theme.LiquidGlassSheenTop
import com.curugcipendok.app.ui.theme.LiquidGlassSmokeOverlay
import com.curugcipendok.app.ui.theme.LiquidGlassTintBottom
import com.curugcipendok.app.ui.theme.LiquidGlassTintMid
import com.curugcipendok.app.ui.theme.LiquidGlassTintTop
import com.curugcipendok.app.ui.theme.PureCloud
import com.curugcipendok.app.ui.theme.SoftNeutral
import com.curugcipendok.app.ui.theme.WarnInk
import com.curugcipendok.app.ui.theme.WarnSurface
import java.util.Locale
import kotlin.math.abs
import kotlin.math.roundToInt

@Composable
fun HomeEcosystemScreen(
    uiState: CurugUiState,
    controller: CurugStateController
) {
    val snapshot = uiState.snapshot
    val scrollState = rememberScrollState()
    val backdropLayer = rememberGraphicsLayer()
    var rootOrigin by remember { mutableStateOf(Offset.Zero) }

    Box(
        modifier = Modifier
            .fillMaxSize()
            .onGloballyPositioned { rootOrigin = it.positionInRoot() }
    ) {
        Box(
            modifier = Modifier
                .fillMaxSize()
                .drawWithContent {
                    backdropLayer.record {
                        this@drawWithContent.drawContent()
                    }
                    drawLayer(backdropLayer)
                }
        ) {
            Column(
                modifier = Modifier
                    .fillMaxSize()
                    .background(HighlandMist)
                    .safeStatusBarsPadding()
                    .verticalScroll(scrollState)
                    .padding(start = 16.dp, end = 16.dp, top = 12.dp, bottom = 104.dp),
                verticalArrangement = Arrangement.spacedBy(16.dp)
            ) {
                BrandHeader(source = snapshot.effectiveSource)

                AnimatedContent(
                    targetState = uiState.activeHomeTab,
                    transitionSpec = {
                        val forward = targetState.ordinal >= initialState.ordinal
                        val slideEnter = slideInHorizontally(
                            animationSpec = tween(240, easing = FastOutSlowInEasing),
                            initialOffsetX = { fullWidth -> if (forward) fullWidth / 10 else -fullWidth / 10 }
                        )
                        val slideExit = slideOutHorizontally(
                            animationSpec = tween(160, easing = FastOutSlowInEasing),
                            targetOffsetX = { fullWidth -> if (forward) -fullWidth / 12 else fullWidth / 12 }
                        )
                        (fadeIn(tween(220, easing = FastOutSlowInEasing)) + slideEnter)
                            .togetherWith(fadeOut(tween(140)) + slideExit)
                            .using(SizeTransform(clip = false))
                    },
                    label = "homeTabTransition"
                ) { tab ->
                    when (tab) {
                        HomeTab.Beranda -> TabBerandaContent(uiState, snapshot, controller)
                        HomeTab.KameraAR -> TabKameraARContent(controller)
                        HomeTab.Atmosfer -> TabAtmosferContent(snapshot, uiState.isNetworkConnected, controller)
                        HomeTab.Skala -> TabSkalaContent(snapshot, controller)
                    }
                }
            }
        }

        FloatingNavDock(
            activeTab = uiState.activeHomeTab,
            onSelectTab = controller::selectHomeTab,
            backdropLayer = backdropLayer,
            rootOrigin = rootOrigin,
            scrollOffsetProvider = { scrollState.value },
            modifier = Modifier
                .align(Alignment.BottomCenter)
                .navigationBarsPadding()
                .padding(horizontal = 20.dp, vertical = 14.dp)
        )
    }
}

@Composable
private fun BrandHeader(source: String) {
    val headerSource = if (source.contains("Open-Meteo", ignoreCase = true) &&
        !source.contains("Offline", ignoreCase = true)
    ) {
        "Live Open-Meteo"
    } else {
        source
    }

    Column(
        modifier = Modifier
            .fillMaxWidth()
            .padding(start = 8.dp, end = 8.dp, top = 4.dp),
        verticalArrangement = Arrangement.spacedBy(6.dp)
    ) {
        Icon(
            imageVector = CurugIcons.BrandLeafDrop,
            contentDescription = "Curug Cipendok",
            tint = CurugTealLight,
            modifier = Modifier.size(22.dp)
        )
        Text(
            text = "Curug Cipendok",
            fontFamily = DmSansFamily,
            fontWeight = FontWeight.SemiBold,
            fontSize = 30.sp,
            lineHeight = 36.sp,
            letterSpacing = (-0.5).sp,
            color = InkPrimary
        )
        Text(
            text = "Banyumas, 700 mdpl \u00B7 $headerSource",
            fontFamily = DmSansFamily,
            fontWeight = FontWeight.Normal,
            fontSize = 13.sp,
            lineHeight = 18.sp,
            color = InkSecondary
        )
    }
}

@Composable
private fun TabBerandaContent(
    uiState: CurugUiState,
    snapshot: NativeStateSnapshot,
    controller: CurugStateController
) {
    val tempText = String.format(Locale.US, "%.1f\u00B0C", snapshot.temperatureC)
    val rhText = String.format(Locale.US, "%.0f%%", snapshot.humidityPercent)
    val rainText = String.format(Locale.US, "%.1f mm/jam", snapshot.rainMmPerHour)
    val windText = String.format(Locale.US, "%.0f km/j", snapshot.windKmh)
    val shortSource = if (snapshot.effectiveSource.startsWith("Open-Meteo")) {
        "Open-Meteo"
    } else {
        snapshot.effectiveSource
    }

    OverlappingCardStack(
        overlap = 38.dp,
        modifier = Modifier.fillMaxWidth()
    ) {
        // Card Layer 1: Fern Lime Live Weather (Expandable)
        Surface(
            onClick = controller::toggleWeatherCard,
            modifier = Modifier
                .fillMaxWidth()
                .animateContentSize(
                    animationSpec = spring(
                        dampingRatio = Spring.DampingRatioNoBouncy,
                        stiffness = Spring.StiffnessMediumLow
                    )
                ),
            shape = RoundedCornerShape(28.dp),
            color = FernLime
        ) {
            Column(
                modifier = Modifier.padding(start = 22.dp, end = 16.dp, top = 18.dp, bottom = 52.dp),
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
                            text = "Cuaca Lokasi: ${snapshot.weatherState.shortLabel}",
                            fontFamily = DmSansFamily,
                            fontWeight = FontWeight.SemiBold,
                            fontSize = 14.5.sp,
                            lineHeight = 19.sp,
                            color = FernInkDark,
                            maxLines = 2,
                            overflow = TextOverflow.Ellipsis
                        )
                        Text(
                            text = "$shortSource \u00B7 $rainText \u00B7 ${snapshot.weatherState.safetyNote}",
                            fontFamily = DmSansFamily,
                            fontWeight = FontWeight.Medium,
                            fontSize = 11.5.sp,
                            lineHeight = 15.sp,
                            color = FernSubDark,
                            maxLines = 2,
                            overflow = TextOverflow.Ellipsis
                        )
                    }
                    Spacer(modifier = Modifier.width(8.dp))
                    CurugCircleIconButton(
                        icon = if (uiState.weatherCardExpanded) {
                            CurugIcons.ChevronDown
                        } else {
                            CurugIcons.ChevronRight
                        },
                        contentDescription = "Lihat detail cuaca",
                        backgroundColor = FernCircleOverlay,
                        iconTint = FernInkDark,
                        onClick = controller::toggleWeatherCard,
                        size = 40.dp,
                        iconSize = 18.dp
                    )
                }

                AnimatedVisibility(
                    visible = uiState.weatherCardExpanded,
                    enter = fadeIn(tween(180)) + expandVertically(tween(200)),
                    exit = fadeOut(tween(140)) + shrinkVertically(tween(160))
                ) {
                    Column(
                        modifier = Modifier.padding(end = 4.dp),
                        verticalArrangement = Arrangement.spacedBy(12.dp)
                    ) {
                        Surface(
                            shape = RoundedCornerShape(14.dp),
                            color = FernCircleOverlay
                        ) {
                            Row(
                                modifier = Modifier
                                    .fillMaxWidth()
                                    .padding(horizontal = 14.dp, vertical = 10.dp),
                                horizontalArrangement = Arrangement.SpaceBetween
                            ) {
                                MiniMetricColumn(tempText, "Suhu Udara", FernInkDark, FernSubDark)
                                MiniMetricColumn("$rhText RH", "Kelembapan", FernInkDark, FernSubDark)
                                MiniMetricColumn(windText, "Angin Lembah", FernInkDark, FernSubDark)
                            }
                        }

                        Text(
                            text = "WMO 53 \u00B7 ${snapshot.weatherState.shortLabel} \u00B7 -7.3486, 109.1367",
                            fontFamily = IbmPlexMonoFamily,
                            fontWeight = FontWeight.Medium,
                            fontSize = 11.sp,
                            color = FernSubDark,
                            maxLines = 1,
                            overflow = TextOverflow.Ellipsis
                        )

                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.spacedBy(8.dp)
                        ) {
                            CurugPillButton(
                                text = "Sinkron Satelit",
                                backgroundColor = BasaltForest,
                                contentColor = DarkTextPrimary,
                                leadingIcon = CurugIcons.RefreshCw,
                                leadingIconTint = DarkTextPrimary,
                                iconSize = 15.dp,
                                iconSpacing = 6.dp,
                                onClick = controller::startSatelliteSync,
                                height = 44.dp,
                                cornerRadius = 22.dp,
                                fontSize = 13.sp,
                                modifier = Modifier.weight(1f)
                            )
                            CurugPillButton(
                                text = "Uji Simulasi",
                                backgroundColor = PureCloud,
                                contentColor = FernInkDark,
                                onClick = { controller.navigateTo(CurugScreen.NightSimulation) },
                                height = 44.dp,
                                cornerRadius = 22.dp,
                                fontSize = 13.sp,
                                modifier = Modifier.weight(1f)
                            )
                        }
                    }
                }
            }
        }

        // Card Layer 2: Basalt Forest Zone (Expandable)
        Surface(
            onClick = controller::toggleForestCard,
            modifier = Modifier
                .fillMaxWidth()
                .animateContentSize(
                    animationSpec = spring(
                        dampingRatio = Spring.DampingRatioNoBouncy,
                        stiffness = Spring.StiffnessMediumLow
                    )
                ),
            shape = RoundedCornerShape(28.dp),
            color = BasaltForest
        ) {
            Column(
                modifier = Modifier.padding(start = 22.dp, end = 16.dp, top = 18.dp, bottom = 52.dp),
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
                            text = "Hutan Lindung Gunung Slamet",
                            fontFamily = DmSansFamily,
                            fontWeight = FontWeight.SemiBold,
                            fontSize = 14.5.sp,
                            lineHeight = 19.sp,
                            color = DarkTextPrimary,
                            maxLines = 2,
                            overflow = TextOverflow.Ellipsis
                        )
                        Text(
                            text = "Kanopi pinus, pakis & tebing basal vulkanik",
                            fontFamily = DmSansFamily,
                            fontWeight = FontWeight.Normal,
                            fontSize = 11.5.sp,
                            lineHeight = 15.sp,
                            color = DarkTextSecondary,
                            maxLines = 2,
                            overflow = TextOverflow.Ellipsis
                        )
                    }
                    Spacer(modifier = Modifier.width(8.dp))
                    CurugCircleIconButton(
                        icon = if (uiState.forestCardExpanded) CurugIcons.Close else CurugIcons.Plus,
                        contentDescription = "Lihat detail ekosistem hutan",
                        backgroundColor = DarkCircleOverlay,
                        iconTint = DarkTextPrimary,
                        onClick = controller::toggleForestCard,
                        size = 40.dp,
                        iconSize = 18.dp
                    )
                }

                AnimatedVisibility(
                    visible = uiState.forestCardExpanded,
                    enter = fadeIn(tween(180)) + expandVertically(tween(200)),
                    exit = fadeOut(tween(140)) + shrinkVertically(tween(160))
                ) {
                    Column(
                        modifier = Modifier.padding(end = 4.dp),
                        verticalArrangement = Arrangement.spacedBy(10.dp)
                    ) {
                        ForestFactRow("Elevasi Lereng", "700 mdpl", "Flora Dominan", "Pinus & Pakis")
                        ForestFactRow("Struktur Tebing", "Basalt Vulkanik", "Fauna Lindung", "Elang Jawa")
                        CurugPillButton(
                            text = "Jelajahi Ekosistem di Kamera AR",
                            backgroundColor = FernLime,
                            contentColor = FernInkDark,
                            onClick = controller::openARCameraExperience,
                            height = 46.dp,
                            cornerRadius = 23.dp,
                            fontSize = 13.sp,
                            modifier = Modifier.fillMaxWidth()
                        )
                    }
                }
            }
        }

        // Card Layer 3: Pure Cloud Curug Hero Card
        Surface(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(28.dp),
            color = PureCloud,
            border = BorderStroke(1.dp, CardBorderSubtle)
        ) {
            Column(
                modifier = Modifier.padding(20.dp),
                verticalArrangement = Arrangement.spacedBy(14.dp)
            ) {
                Column(
                    modifier = Modifier
                        .fillMaxWidth()
                        .clickable { controller.navigateTo(CurugScreen.WaterfallDetail) },
                    verticalArrangement = Arrangement.spacedBy(2.dp)
                ) {
                    Text(
                        text = "Diorama 3D Real-Time \u00B7 Karangtengah",
                        fontFamily = DmSansFamily,
                        fontWeight = FontWeight.Medium,
                        fontSize = 12.sp,
                        lineHeight = 16.sp,
                        color = InkMuted
                    )
                    Text(
                        text = "Air Terjun Curug Cipendok",
                        fontFamily = DmSansFamily,
                        fontWeight = FontWeight.SemiBold,
                        fontSize = 21.sp,
                        lineHeight = 26.sp,
                        letterSpacing = (-0.2).sp,
                        color = InkPrimary
                    )
                }

                Image(
                    painter = painterResource(id = R.drawable.hero_curug_siang),
                    contentDescription = "Pratinjau diorama Curug Cipendok",
                    contentScale = ContentScale.Crop,
                    modifier = Modifier
                        .fillMaxWidth()
                        .height(168.dp)
                        .clip(RoundedCornerShape(16.dp))
                        .border(1.dp, ImageBorderSubtle, RoundedCornerShape(16.dp))
                        .clickable { controller.navigateTo(CurugScreen.WaterfallDetail) }
                )

                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .height(52.dp),
                    horizontalArrangement = Arrangement.SpaceBetween,
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    ClickableHeroMetric(
                        value = "92 m",
                        label = "Tinggi Curug",
                        valueColor = InkPrimary,
                        onClick = { controller.navigateTo(CurugScreen.WaterfallDetail) }
                    )
                    Box(
                        modifier = Modifier
                            .width(1.dp)
                            .height(30.dp)
                            .background(DividerHairline)
                    )
                    ClickableHeroMetric(
                        value = tempText,
                        label = "Suhu Live",
                        valueColor = InkPrimary,
                        onClick = controller::toggleWeatherCard
                    )
                    Box(
                        modifier = Modifier
                            .width(1.dp)
                            .height(30.dp)
                            .background(DividerHairline)
                    )
                    ClickableHeroMetric(
                        value = rhText,
                        label = "Kelembapan",
                        valueColor = CurugTealLight,
                        onClick = { controller.navigateTo(CurugScreen.ScaleMicroclimate) }
                    )
                }

                CurugPillButton(
                    text = "Buka Diorama 3D (Putar Bebas ${ScaleMath.formatScaleLabel(snapshot.scaleMeters)})",
                    backgroundColor = BasaltForest,
                    contentColor = DarkTextPrimary,
                    leadingIcon = CurugIcons.Cube3D,
                    leadingIconTint = FernLime,
                    iconSize = 20.dp,
                    iconSpacing = 10.dp,
                    onClick = controller::openDiorama3DExperience,
                    height = 50.dp,
                    cornerRadius = 16.dp,
                    fontSize = 13.5.sp,
                    modifier = Modifier.fillMaxWidth()
                )

                CurugPillButton(
                    text = "Buka Kamera AR Live",
                    backgroundColor = FernLime,
                    contentColor = FernInkDark,
                    leadingIcon = CurugIcons.Camera,
                    leadingIconTint = FernInkDark,
                    iconSize = 19.dp,
                    iconSpacing = 10.dp,
                    onClick = controller::openARCameraExperience,
                    height = 48.dp,
                    cornerRadius = 16.dp,
                    fontSize = 13.5.sp,
                    modifier = Modifier.fillMaxWidth()
                )
            }
        }
    }
}

@Composable
private fun TabKameraARContent(controller: CurugStateController) {
    Column(verticalArrangement = Arrangement.spacedBy(14.dp)) {
        Surface(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(28.dp),
            color = BasaltForest
        ) {
            Column(
                modifier = Modifier.padding(20.dp),
                verticalArrangement = Arrangement.spacedBy(12.dp)
            ) {
                Text(
                    text = "Kamera AR & Diorama 3D",
                    fontFamily = IbmPlexMonoFamily,
                    fontWeight = FontWeight.Medium,
                    fontSize = 12.sp,
                    color = FernLime
                )
                Text(
                    text = "Pilih Kamera AR atau Diorama 3D",
                    fontFamily = DmSansFamily,
                    fontWeight = FontWeight.SemiBold,
                    fontSize = 19.sp,
                    color = DarkTextPrimary
                )
                Image(
                    painter = painterResource(id = R.drawable.hero_curug_siang),
                    contentDescription = "Pratinjau AR meja",
                    contentScale = ContentScale.Crop,
                    modifier = Modifier
                        .fillMaxWidth()
                        .height(148.dp)
                        .clip(RoundedCornerShape(16.dp))
                        .clickable { controller.openARCameraExperience() }
                )
                CurugPillButton(
                    text = "Mulai Pindai Bidang Meja (Kamera AR)",
                    backgroundColor = FernLime,
                    contentColor = FernInkDark,
                    onClick = controller::openARScanning,
                    height = 48.dp,
                    cornerRadius = 24.dp,
                    fontSize = 13.5.sp,
                    modifier = Modifier.fillMaxWidth()
                )
                CurugPillButton(
                    text = "Buka Kamera AR Langsung (0.6 M)",
                    backgroundColor = BasaltCard,
                    contentColor = DarkTextPrimary,
                    onClick = controller::openARCameraExperience,
                    height = 48.dp,
                    cornerRadius = 24.dp,
                    fontSize = 13.sp,
                    modifier = Modifier.fillMaxWidth()
                )
                CurugPillButton(
                    text = "Buka Mode Diorama 3D (Putar Bebas)",
                    backgroundColor = PureCloud,
                    contentColor = InkPrimary,
                    onClick = controller::openDiorama3DExperience,
                    height = 48.dp,
                    cornerRadius = 24.dp,
                    fontSize = 13.sp,
                    modifier = Modifier.fillMaxWidth()
                )
            }
        }

        Surface(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(24.dp),
            color = PureCloud,
            border = BorderStroke(1.dp, CardBorderLight)
        ) {
            Column(
                modifier = Modifier.padding(horizontal = 20.dp, vertical = 18.dp),
                verticalArrangement = Arrangement.spacedBy(10.dp)
            ) {
                Text(
                    text = "Gestur Interaktif di Layar AR",
                    fontFamily = DmSansFamily,
                    fontWeight = FontWeight.SemiBold,
                    fontSize = 15.sp,
                    color = InkPrimary
                )
                Text(
                    text = "Putar 360 derajat (1 jari), geser posisi ke segala arah (2 jari atau mode Geser), dan cubit 2 jari untuk zoom 0.15 M sampai 2.4 M.",
                    fontFamily = DmSansFamily,
                    fontSize = 13.sp,
                    lineHeight = 19.sp,
                    color = InkSecondary
                )
                CurugPillButton(
                    text = "Buka Penggaris Skala 0.6 M",
                    backgroundColor = HighlandMist,
                    contentColor = InkPrimary,
                    onClick = { controller.navigateTo(CurugScreen.ScaleMicroclimate) },
                    height = 46.dp,
                    cornerRadius = 23.dp,
                    fontSize = 13.sp,
                    modifier = Modifier.fillMaxWidth()
                )
            }
        }
    }
}

@Composable
private fun TabAtmosferContent(
    snapshot: NativeStateSnapshot,
    isNetworkConnected: Boolean,
    controller: CurugStateController
) {
    val tempText = String.format(Locale.US, "%.1f\u00B0C", snapshot.temperatureC)
    val rhText = String.format(Locale.US, "%.0f%%", snapshot.humidityPercent)
    val rainText = String.format(Locale.US, "%.1f mm/jam", snapshot.rainMmPerHour)
    val wibCompact = snapshot.formattedWib.removeSuffix(" WIB").trim()

    Column(verticalArrangement = Arrangement.spacedBy(14.dp)) {
        Surface(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(28.dp),
            color = FernLime
        ) {
            Column(
                modifier = Modifier.padding(20.dp),
                verticalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                Text(
                    text = "${snapshot.effectiveSource} \u00B7 -7.3486, 109.1367",
                    fontFamily = IbmPlexMonoFamily,
                    fontWeight = FontWeight.Medium,
                    fontSize = 11.sp,
                    color = FernSubDark
                )
                Text(
                    text = "${snapshot.weatherState.shortLabel} \u00B7 $tempText",
                    fontFamily = DmSansFamily,
                    fontWeight = FontWeight.SemiBold,
                    fontSize = 22.sp,
                    color = FernInkDark
                )
                Text(
                    text = "Kelembapan $rhText \u00B7 Curah $rainText \u00B7 WIB $wibCompact",
                    fontFamily = DmSansFamily,
                    fontSize = 13.sp,
                    color = FernSubDark
                )
                Spacer(modifier = Modifier.height(4.dp))
                CurugPillButton(
                    text = "Sinkronkan Data Satelit Sekarang",
                    backgroundColor = BasaltForest,
                    contentColor = DarkTextPrimary,
                    leadingIcon = CurugIcons.RefreshCw,
                    leadingIconTint = DarkTextPrimary,
                    iconSize = 17.dp,
                    onClick = controller::startSatelliteSync,
                    height = 46.dp,
                    cornerRadius = 23.dp,
                    fontSize = 13.sp,
                    modifier = Modifier.fillMaxWidth()
                )
            }
        }

        Surface(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(28.dp),
            color = PureCloud,
            border = BorderStroke(1.dp, CardBorderLight)
        ) {
            Column(
                modifier = Modifier.padding(20.dp),
                verticalArrangement = Arrangement.spacedBy(12.dp)
            ) {
                Text(
                    text = "Simulasi 12 Suasana Waktu & Cuaca",
                    fontFamily = DmSansFamily,
                    fontWeight = FontWeight.SemiBold,
                    fontSize = 16.sp,
                    color = InkPrimary
                )
                Text(
                    text = "Pilih waktu WIB untuk menguji pencahayaan matahari, kabut, dan audio alam Curug Cipendok secara instan.",
                    fontFamily = DmSansFamily,
                    fontSize = 13.sp,
                    lineHeight = 19.sp,
                    color = InkSecondary
                )

                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.spacedBy(8.dp)
                ) {
                    TimeOfDayPeriod.entries.forEach { period ->
                        val isNight = period == TimeOfDayPeriod.Malam
                        CurugPillButton(
                            text = period.wireName,
                            backgroundColor = if (isNight) BasaltForest else HighlandMist,
                            contentColor = if (isNight) DarkTextPrimary else InkPrimary,
                            onClick = {
                                controller.setTimeManually(period)
                                controller.navigateTo(CurugScreen.NightSimulation)
                            },
                            height = 46.dp,
                            cornerRadius = 14.dp,
                            fontSize = 12.5.sp,
                            modifier = Modifier.weight(1f)
                        )
                    }
                }

                CurugPillButton(
                    text = "Buka Mode Malam & Simulasi Penuh",
                    backgroundColor = BasaltForest,
                    contentColor = DarkTextPrimary,
                    onClick = { controller.navigateTo(CurugScreen.NightSimulation) },
                    height = 48.dp,
                    cornerRadius = 24.dp,
                    fontSize = 13.sp,
                    modifier = Modifier.fillMaxWidth()
                )

                val isOfflineState = !isNetworkConnected ||
                    snapshot.syncState == WeatherSyncState.CachedOffline ||
                    snapshot.syncState == WeatherSyncState.OfflineNoCache
                if (isOfflineState) {
                    CurugPillButton(
                        text = "Lihat Kondisi Offline & Cache Lokal",
                        backgroundColor = WarnSurface,
                        contentColor = WarnInk,
                        onClick = { controller.navigateTo(CurugScreen.OfflineCache) },
                        height = 46.dp,
                        cornerRadius = 23.dp,
                        fontSize = 13.sp,
                        modifier = Modifier.fillMaxWidth()
                    )
                }
            }
        }
    }
}

@Composable
private fun TabSkalaContent(
    snapshot: NativeStateSnapshot,
    controller: CurugStateController
) {
    val rhText = String.format(Locale.US, "%.0f%%", snapshot.humidityPercent)
    val fxText = String.format(Locale.US, "%.2fx", snapshot.fxScale)
    val presets = listOf(
        0.3f to ("0.3 M" to "Meja belajar ringkas"),
        0.6f to ("0.6 M" to "Standar diorama (Rekomendasi)"),
        1.2f to ("1.2 M" to "Meja besar & ruang tamu"),
        2.4f to ("2.4 M" to "Skala penuh ruang terbuka")
    )
    val closestPreset = presets.minByOrNull { abs(it.first - snapshot.scaleMeters) }?.first ?: 0.6f

    Column(verticalArrangement = Arrangement.spacedBy(14.dp)) {
        Surface(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(28.dp),
            color = PureCloud,
            border = BorderStroke(1.dp, CardBorderLight)
        ) {
            Column(
                modifier = Modifier.padding(20.dp),
                verticalArrangement = Arrangement.spacedBy(10.dp)
            ) {
                Text(
                    text = "Preset Skala Fisik AR",
                    fontFamily = DmSansFamily,
                    fontWeight = FontWeight.SemiBold,
                    fontSize = 17.sp,
                    color = InkPrimary
                )
                Text(
                    text = "Pilih ukuran meja atau ruang sebelum membuka penggaris presisi.",
                    fontFamily = DmSansFamily,
                    fontSize = 13.sp,
                    color = InkSecondary
                )

                presets.forEach { (meters, meta) ->
                    val highlight = abs(meters - closestPreset) < 0.01f
                    Surface(
                        onClick = {
                            controller.setScaleMeters(meters)
                            controller.navigateTo(CurugScreen.ScaleMicroclimate)
                        },
                        modifier = Modifier
                            .fillMaxWidth()
                            .height(50.dp),
                        shape = RoundedCornerShape(16.dp),
                        color = if (highlight) FernLime else HighlandMist
                    ) {
                        Row(
                            modifier = Modifier
                                .fillMaxSize()
                                .padding(horizontal = 16.dp),
                            verticalAlignment = Alignment.CenterVertically
                        ) {
                            Text(
                                text = meta.first,
                                fontFamily = IbmPlexMonoFamily,
                                fontWeight = FontWeight.SemiBold,
                                fontSize = 15.sp,
                                color = FernInkDark,
                                modifier = Modifier.width(64.dp)
                            )
                            Text(
                                text = meta.second,
                                fontFamily = DmSansFamily,
                                fontWeight = FontWeight.Medium,
                                fontSize = 12.sp,
                                color = if (highlight) FernSubDark else InkSecondary,
                                textAlign = TextAlign.End,
                                modifier = Modifier.weight(1f)
                            )
                        }
                    }
                }
            }
        }

        Surface(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(28.dp),
            color = BasaltForest
        ) {
            Column(
                modifier = Modifier.padding(20.dp),
                verticalArrangement = Arrangement.spacedBy(10.dp)
            ) {
                Text(
                    text = "Iklim Mikro Aktif",
                    fontFamily = IbmPlexMonoFamily,
                    fontWeight = FontWeight.Medium,
                    fontSize = 12.sp,
                    color = CurugTealDark
                )
                Text(
                    text = "$rhText Kelembapan \u00B7 fxScale $fxText",
                    fontFamily = DmSansFamily,
                    fontWeight = FontWeight.SemiBold,
                    fontSize = 18.sp,
                    color = DarkTextPrimary
                )
                Text(
                    text = "Sesuaikan intensitas kabut lembah, percikan air terjun, dan sudut orbit 360 derajat.",
                    fontFamily = DmSansFamily,
                    fontSize = 13.sp,
                    lineHeight = 19.sp,
                    color = DarkTextSecondary
                )
                CurugPillButton(
                    text = "Buka Penggaris Skala & Iklim Mikro",
                    backgroundColor = FernLime,
                    contentColor = FernInkDark,
                    onClick = { controller.navigateTo(CurugScreen.ScaleMicroclimate) },
                    height = 48.dp,
                    cornerRadius = 24.dp,
                    fontSize = 13.sp,
                    modifier = Modifier.fillMaxWidth()
                )
            }
        }
    }
}

@Composable
private fun FloatingNavDock(
    activeTab: HomeTab,
    onSelectTab: (HomeTab) -> Unit,
    backdropLayer: GraphicsLayer,
    rootOrigin: Offset,
    scrollOffsetProvider: () -> Int,
    modifier: Modifier = Modifier
) {
    val navItems: List<Triple<HomeTab, ImageVector, String>> = listOf(
        Triple(HomeTab.Beranda, CurugIcons.NavGridBeranda, "Beranda"),
        Triple(HomeTab.KameraAR, CurugIcons.Cube3D, "Kamera AR"),
        Triple(HomeTab.Atmosfer, CurugIcons.CloudRain, "Atmosfer"),
        Triple(HomeTab.Skala, CurugIcons.SlidersHorizontal, "Skala")
    )
    val dockShape = RoundedCornerShape(32.dp)
    var dockOrigin by remember { mutableStateOf(Offset.Zero) }

    Box(
        modifier = modifier
            .fillMaxWidth()
            .height(64.dp)
    ) {
        Box(
            modifier = Modifier
                .fillMaxSize()
                .shadow(
                    elevation = 16.dp,
                    shape = dockShape,
                    ambientColor = LiquidGlassShadow,
                    spotColor = LiquidGlassShadow
                )
                .clip(dockShape)
                .onGloballyPositioned { dockOrigin = it.positionInRoot() }
        ) {
            // Layer 1: Hardware GPU Frosted Blur Backdrop
            Box(
                modifier = Modifier
                    .matchParentSize()
                    .graphicsLayer {
                        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) {
                            renderEffect = BlurEffect(
                                radiusX = 22.dp.toPx(),
                                radiusY = 22.dp.toPx(),
                                edgeTreatment = TileMode.Clamp
                            )
                        }
                    }
                    .drawBehind {
                        // Read scroll offset in draw phase so glass backdrop stays 60fps synced while scrolling without recomposing
                        val scrollPx = scrollOffsetProvider()
                        if (scrollPx >= 0 && backdropLayer.size.width > 0 && backdropLayer.size.height > 0) {
                            translate(
                                left = -(dockOrigin.x - rootOrigin.x),
                                top = -(dockOrigin.y - rootOrigin.y)
                            ) {
                                drawLayer(backdropLayer)
                            }
                        }
                    }
            )

            // Layer 2: Frosted Smoked Glass Tint + Top Curved Specular Sheen + Specular Rim Border
            Box(
                modifier = Modifier
                    .matchParentSize()
                    .background(LiquidGlassSmokeOverlay)
                    .background(
                        Brush.verticalGradient(
                            colorStops = arrayOf(
                                0f to LiquidGlassTintTop,
                                0.5f to LiquidGlassTintMid,
                                1f to LiquidGlassTintBottom
                            )
                        )
                    )
                    .background(
                        Brush.verticalGradient(
                            colorStops = arrayOf(
                                0f to LiquidGlassSheenTop,
                                0.42f to LiquidGlassSheenMid,
                                0.55f to Color.Transparent
                            )
                        )
                    )
                    .border(
                        width = 1.25.dp,
                        brush = Brush.verticalGradient(
                            colorStops = arrayOf(
                                0f to LiquidGlassRimTop,
                                0.35f to LiquidGlassRimSide,
                                0.78f to LiquidGlassRimDepth,
                                1f to LiquidGlassRimBottom
                            )
                        ),
                        shape = dockShape
                    )
            )

            // Layer 3: Interactive Navigation Row dengan sliding pill indicator & animasi spring halus
            BoxWithConstraints(
                modifier = Modifier
                    .fillMaxSize()
                    .padding(horizontal = 8.dp, vertical = 8.dp)
            ) {
                val gap = 4.dp
                val usableWidth = (maxWidth - gap * 3).coerceAtLeast(192.dp)
                val maxActiveWidth = (usableWidth - 144.dp).coerceAtLeast(104.dp)
                fun activeWidthFor(tab: HomeTab): Dp = when (tab) {
                    HomeTab.Beranda -> 116.dp
                    HomeTab.KameraAR -> 132.dp
                    HomeTab.Atmosfer -> 124.dp
                    HomeTab.Skala -> 104.dp
                }.coerceAtMost(maxActiveWidth)

                val activeIndex = navItems.indexOfFirst { it.first == activeTab }.coerceAtLeast(0)
                val activeTargetWidth = activeWidthFor(activeTab)
                val inactiveTargetWidth = (usableWidth - activeTargetWidth) / 3f

                val dockSpringDp = spring<Dp>(
                    dampingRatio = Spring.DampingRatioNoBouncy,
                    stiffness = 380f
                )
                val dockSpringFloat = spring<Float>(
                    dampingRatio = Spring.DampingRatioNoBouncy,
                    stiffness = 380f
                )

                val indicatorOffsetX by animateDpAsState(
                    targetValue = (inactiveTargetWidth + gap) * activeIndex,
                    animationSpec = dockSpringDp,
                    label = "dockIndicatorX"
                )
                val indicatorWidth by animateDpAsState(
                    targetValue = activeTargetWidth,
                    animationSpec = dockSpringDp,
                    label = "dockIndicatorW"
                )

                // Sliding Liquid Glass Active Pill
                Surface(
                    modifier = Modifier
                        .offset { IntOffset(indicatorOffsetX.roundToPx(), 0) }
                        .width(indicatorWidth)
                        .height(48.dp),
                    shape = RoundedCornerShape(24.dp),
                    color = LiquidGlassActivePill,
                    border = BorderStroke(
                        1.dp,
                        Brush.verticalGradient(
                            listOf(LiquidGlassActiveRimTop, LiquidGlassActiveRimBottom)
                        )
                    ),
                    shadowElevation = 3.dp
                ) {}

                Row(
                    modifier = Modifier.fillMaxSize(),
                    horizontalArrangement = Arrangement.spacedBy(gap),
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    navItems.forEach { (tab, icon, label) ->
                        val isActive = tab == activeTab
                        val tabWidth by animateDpAsState(
                            targetValue = if (isActive) activeTargetWidth else inactiveTargetWidth,
                            animationSpec = dockSpringDp,
                            label = "tabWidth_${tab.name}"
                        )
                        val labelProgress by animateFloatAsState(
                            targetValue = if (isActive) 1f else 0f,
                            animationSpec = dockSpringFloat,
                            label = "labelProg_${tab.name}"
                        )
                        val iconTint by animateColorAsState(
                            targetValue = if (isActive) InkPrimary else LiquidGlassInactiveIcon,
                            animationSpec = tween(200, easing = FastOutSlowInEasing),
                            label = "iconTint_${tab.name}"
                        )

                        Box(
                            modifier = Modifier
                                .width(tabWidth)
                                .height(48.dp)
                                .clip(RoundedCornerShape(24.dp))
                                .clickable(
                                    interactionSource = remember { MutableInteractionSource() },
                                    indication = null,
                                    onClick = { onSelectTab(tab) }
                                ),
                            contentAlignment = Alignment.Center
                        ) {
                            Row(
                                verticalAlignment = Alignment.CenterVertically,
                                horizontalArrangement = Arrangement.Center
                            ) {
                                Icon(
                                    imageVector = icon,
                                    contentDescription = label,
                                    tint = iconTint,
                                    modifier = Modifier.size(20.dp)
                                )
                                if (labelProgress > 0.005f) {
                                    Row(
                                        modifier = Modifier
                                            .clipToBounds()
                                            .layout { measurable, constraints ->
                                                val placeable = measurable.measure(constraints.copy(minWidth = 0))
                                                val animatedWidth = (placeable.width * labelProgress)
                                                    .roundToInt()
                                                    .coerceAtLeast(0)
                                                layout(animatedWidth, placeable.height) {
                                                    placeable.placeRelative(0, 0)
                                                }
                                            }
                                            .graphicsLayer { alpha = labelProgress },
                                        verticalAlignment = Alignment.CenterVertically
                                    ) {
                                        Spacer(modifier = Modifier.width(6.dp))
                                        Text(
                                            text = label,
                                            fontFamily = DmSansFamily,
                                            fontWeight = FontWeight.SemiBold,
                                            fontSize = 13.sp,
                                            color = InkPrimary,
                                            softWrap = false,
                                            maxLines = 1
                                        )
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}

@Composable
fun WaterfallDetailScreen(
    uiState: CurugUiState,
    controller: CurugStateController
) {
    val snapshot = uiState.snapshot
    val tempText = String.format(Locale.US, "%.1f\u00B0C", snapshot.temperatureC)
    val rhText = String.format(Locale.US, "%.0f%% RH", snapshot.humidityPercent)
    val scaleLabel = ScaleMath.formatScaleLabel(snapshot.scaleMeters)

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(HighlandMist)
            .safeStatusBarsPadding()
            .navigationBarsPadding()
            .verticalScroll(rememberScrollState())
            .padding(horizontal = 16.dp, vertical = 12.dp),
        verticalArrangement = Arrangement.spacedBy(14.dp)
    ) {
        Row(
            modifier = Modifier.fillMaxWidth(),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.spacedBy(12.dp)
        ) {
            CurugCircleIconButton(
                icon = CurugIcons.ChevronLeft,
                contentDescription = "Kembali",
                backgroundColor = SoftNeutral,
                iconTint = InkPrimary,
                onClick = { controller.goBack() },
                size = 48.dp,
                iconSize = 20.dp
            )
            Column(
                modifier = Modifier.weight(1f),
                verticalArrangement = Arrangement.spacedBy(2.dp)
            ) {
                Text(
                    text = "Curug Cipendok",
                    fontFamily = DmSansFamily,
                    fontWeight = FontWeight.SemiBold,
                    fontSize = 18.sp,
                    color = InkPrimary
                )
                Text(
                    text = "Karangtengah, Cilongok, Banyumas",
                    fontFamily = DmSansFamily,
                    fontSize = 12.sp,
                    color = InkSecondary
                )
            }
            Surface(
                shape = RoundedCornerShape(16.dp),
                color = PureCloud,
                border = BorderStroke(1.dp, BorderLight)
            ) {
                Text(
                    text = "92 m",
                    fontFamily = IbmPlexMonoFamily,
                    fontWeight = FontWeight.SemiBold,
                    fontSize = 13.sp,
                    color = InkPrimary,
                    modifier = Modifier.padding(horizontal = 14.dp, vertical = 10.dp)
                )
            }
        }

        Box(
            modifier = Modifier
                .fillMaxWidth()
                .height(224.dp)
                .clip(RoundedCornerShape(24.dp))
                .border(1.dp, ImageBorderSubtle, RoundedCornerShape(24.dp))
                .clickable { controller.openDiorama3DExperience() }
        ) {
            Image(
                painter = painterResource(id = R.drawable.hero_curug_siang),
                contentDescription = "Air terjun Curug Cipendok",
                contentScale = ContentScale.Crop,
                modifier = Modifier.fillMaxSize()
            )
            Surface(
                shape = RoundedCornerShape(12.dp),
                color = Color(0xCC16201A),
                modifier = Modifier
                    .align(Alignment.BottomStart)
                    .padding(12.dp)
            ) {
                Text(
                    text = "Diorama 3D \u00B7 ${snapshot.timePeriod.wireName} \u00B7 $scaleLabel",
                    fontFamily = IbmPlexMonoFamily,
                    fontWeight = FontWeight.Medium,
                    fontSize = 11.sp,
                    color = DarkTextPrimary,
                    modifier = Modifier.padding(horizontal = 12.dp, vertical = 6.dp)
                )
            }
        }

        Surface(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(28.dp),
            color = PureCloud,
            border = BorderStroke(1.dp, CardBorderLight)
        ) {
            Column(
                modifier = Modifier.padding(20.dp),
                verticalArrangement = Arrangement.spacedBy(14.dp)
            ) {
                Text(
                    text = "Profil Geografis & Iklim Mikro",
                    fontFamily = DmSansFamily,
                    fontWeight = FontWeight.SemiBold,
                    fontSize = 16.sp,
                    color = InkPrimary
                )
                Text(
                    text = "Air terjun setinggi 92 meter di lereng Gunung Slamet dengan kabut lembah alami, hutan pinus lindung, dan suhu sejuk sepanjang hari.",
                    fontFamily = DmSansFamily,
                    fontSize = 13.sp,
                    lineHeight = 19.sp,
                    color = InkSecondary
                )

                Surface(
                    modifier = Modifier.fillMaxWidth(),
                    shape = RoundedCornerShape(16.dp),
                    color = HighlandMist
                ) {
                    Row(
                        modifier = Modifier
                            .fillMaxWidth()
                            .padding(horizontal = 14.dp, vertical = 12.dp),
                        horizontalArrangement = Arrangement.SpaceBetween
                    ) {
                        MiniMetricColumn("700 mdpl", "Elevasi", InkPrimary, InkMuted)
                        MiniMetricColumn(tempText, "Suhu Live", InkPrimary, InkMuted)
                        MiniMetricColumn(rhText, "Kelembapan", CurugTealLight, InkMuted)
                    }
                }

                Text(
                    text = "Koordinat Satelit: -7.3486, 109.1367 \u00B7 Open-Meteo",
                    fontFamily = IbmPlexMonoFamily,
                    fontWeight = FontWeight.Medium,
                    fontSize = 11.sp,
                    color = CurugTealLight
                )

                CurugPillButton(
                    text = "Buka Diorama 3D (Skala $scaleLabel)",
                    backgroundColor = BasaltForest,
                    contentColor = DarkTextPrimary,
                    leadingIcon = CurugIcons.Cube3D,
                    leadingIconTint = FernLime,
                    iconSize = 18.dp,
                    onClick = controller::openDiorama3DExperience,
                    height = 50.dp,
                    cornerRadius = 25.dp,
                    fontSize = 14.sp,
                    modifier = Modifier.fillMaxWidth()
                )

                CurugPillButton(
                    text = "Buka Kamera AR Live",
                    backgroundColor = FernLime,
                    contentColor = FernInkDark,
                    leadingIcon = CurugIcons.Camera,
                    leadingIconTint = FernInkDark,
                    iconSize = 18.dp,
                    onClick = controller::openARCameraExperience,
                    height = 48.dp,
                    cornerRadius = 24.dp,
                    fontSize = 14.sp,
                    modifier = Modifier.fillMaxWidth()
                )

                CurugPillButton(
                    text = "Atur Skala & Iklim Mikro",
                    backgroundColor = HighlandMist,
                    contentColor = InkPrimary,
                    leadingIcon = CurugIcons.SlidersVertical,
                    leadingIconTint = InkPrimary,
                    iconSize = 18.dp,
                    onClick = { controller.navigateTo(CurugScreen.ScaleMicroclimate) },
                    height = 48.dp,
                    cornerRadius = 24.dp,
                    fontSize = 14.sp,
                    modifier = Modifier.fillMaxWidth()
                )
            }
        }
    }
}

@Composable
private fun MiniMetricColumn(
    value: String,
    label: String,
    valueColor: Color,
    labelColor: Color,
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
            fontSize = 15.sp,
            lineHeight = 20.sp,
            color = valueColor
        )
        Text(
            text = label,
            fontFamily = DmSansFamily,
            fontWeight = FontWeight.Medium,
            fontSize = 11.sp,
            lineHeight = 14.sp,
            color = labelColor
        )
    }
}

@Composable
private fun ClickableHeroMetric(
    value: String,
    label: String,
    valueColor: Color,
    onClick: () -> Unit,
    modifier: Modifier = Modifier
) {
    Column(
        modifier = modifier
            .clip(RoundedCornerShape(10.dp))
            .clickable(onClick = onClick)
            .padding(horizontal = 4.dp, vertical = 2.dp),
        horizontalAlignment = Alignment.Start,
        verticalArrangement = Arrangement.spacedBy(2.dp)
    ) {
        Text(
            text = value,
            fontFamily = IbmPlexMonoFamily,
            fontWeight = FontWeight.SemiBold,
            fontSize = 20.sp,
            lineHeight = 24.sp,
            color = valueColor
        )
        Text(
            text = label,
            fontFamily = DmSansFamily,
            fontWeight = FontWeight.Normal,
            fontSize = 12.sp,
            lineHeight = 16.sp,
            color = InkMuted
        )
    }
}

@Composable
private fun ForestFactRow(
    key1: String,
    val1: String,
    key2: String,
    val2: String
) {
    Row(
        modifier = Modifier.fillMaxWidth(),
        horizontalArrangement = Arrangement.spacedBy(8.dp)
    ) {
        listOf(key1 to val1, key2 to val2).forEach { (k, v) ->
            Surface(
                modifier = Modifier.weight(1f),
                shape = RoundedCornerShape(14.dp),
                color = BasaltCard
            ) {
                Column(
                    modifier = Modifier.padding(horizontal = 12.dp, vertical = 8.dp),
                    verticalArrangement = Arrangement.spacedBy(2.dp)
                ) {
                    Text(
                        text = k,
                        fontFamily = DmSansFamily,
                        fontWeight = FontWeight.Medium,
                        fontSize = 11.sp,
                        color = DarkTextSecondary
                    )
                    Text(
                        text = v,
                        fontFamily = DmSansFamily,
                        fontWeight = FontWeight.SemiBold,
                        fontSize = 13.sp,
                        color = DarkTextPrimary
                    )
                }
            }
        }
    }
}
