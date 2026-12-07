package com.curugcipendok.app.ui.screens

import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.core.tween
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Icon
import androidx.compose.material3.LinearProgressIndicator
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableFloatStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.PathEffect
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.curugcipendok.app.bridge.ARHealthStatus
import com.curugcipendok.app.bridge.WeatherSyncState
import com.curugcipendok.app.state.CurugScreen
import com.curugcipendok.app.state.CurugStateController
import com.curugcipendok.app.state.CurugUiState
import com.curugcipendok.app.ui.components.CurugCircleIconButton
import com.curugcipendok.app.ui.components.CurugIcons
import com.curugcipendok.app.ui.components.CurugPillButton
import com.curugcipendok.app.ui.components.CurugRoundedReticleCanvas
import com.curugcipendok.app.ui.components.safeStatusBarsPadding
import com.curugcipendok.app.ui.theme.BasaltForest
import com.curugcipendok.app.ui.theme.CardBorderLight
import com.curugcipendok.app.ui.theme.ChipGlassFillLight
import com.curugcipendok.app.ui.theme.CurugTealLight
import com.curugcipendok.app.ui.theme.DarkTextMuted
import com.curugcipendok.app.ui.theme.DarkTextPrimary
import com.curugcipendok.app.ui.theme.DarkTextSecondary
import com.curugcipendok.app.ui.theme.DmSansFamily
import com.curugcipendok.app.ui.theme.FernInkDark
import com.curugcipendok.app.ui.theme.FernLime
import com.curugcipendok.app.ui.theme.GlassButtonBorder
import com.curugcipendok.app.ui.theme.GlassButtonDark
import com.curugcipendok.app.ui.theme.HighlandMist
import com.curugcipendok.app.ui.theme.IbmPlexMonoFamily
import com.curugcipendok.app.ui.theme.InkMuted
import com.curugcipendok.app.ui.theme.InkPrimary
import com.curugcipendok.app.ui.theme.InkSecondary
import com.curugcipendok.app.ui.theme.PureCloud
import com.curugcipendok.app.ui.theme.SoftNeutral
import com.curugcipendok.app.ui.theme.SyncIconSurface
import com.curugcipendok.app.ui.theme.WarnIcon
import com.curugcipendok.app.ui.theme.WarnSurface
import kotlinx.coroutines.delay
import java.util.Locale

@Composable
fun ARScanningScreen(
    uiState: CurugUiState,
    controller: CurugStateController
) {
    val snapshot = uiState.snapshot
    val needsPermission = !uiState.cameraPermissionGranted ||
        snapshot.arStatus == ARHealthStatus.NeedsPermission
    val hasPlanes = snapshot.planeCount > 0

    val (scanTitle, scanSub, scanBody, actionLabel) = when {
        needsPermission -> listOf(
            "Izin Kamera Diperlukan",
            "Android Camera Permission",
            "Izinkan akses kamera agar ARCore dapat memindai permukaan meja dan menampilkan miniatur Curug Cipendok 0.6 M.",
            "Izinkan Akses Kamera"
        )
        snapshot.arStatus == ARHealthStatus.Unsupported -> listOf(
            "Mode Kamera Live Aktif",
            "Non-ARCore \u00B7 Live Camera Fallback",
            snapshot.arMessage.ifBlank {
                "Perangkat ini belum memiliki layanan ARCore. Anda dapat memakai Kamera Live atau beralih ke Mode Diorama 3D bebas."
            },
            "Buka Kamera Live + Diorama 0.6 M"
        )
        snapshot.isPlaced ||
            hasPlanes ||
            snapshot.arStatus == ARHealthStatus.PreviewMode ||
            snapshot.arStatus == ARHealthStatus.TrackingReady -> listOf(
            when {
                snapshot.isPlaced -> "Diorama 0.6 M Siap"
                hasPlanes -> "Bidang Meja Terdeteksi"
                snapshot.arStatus == ARHealthStatus.TrackingReady -> "Tracking AR Siap"
                else -> "Pratinjau Bidang Meja Siap"
            },
            "ARCore Horizontal Plane Detection",
            "Permukaan datar sudah siap. Ketuk tombol di bawah untuk menampilkan miniatur Curug Cipendok skala 0.6 M.",
            "Letakkan Diorama 0.6 M"
        )
        else -> listOf(
            "Mencari Bidang Meja",
            "ARCore Horizontal Plane Detection",
            "Arahkan kamera ke permukaan meja atau lantai yang terang, lalu gerakkan ponsel perlahan ke kiri dan kanan untuk meletakkan miniatur 0.6 M.",
            "Menunggu bidang datar terdeteksi..."
        )
    }
    val actionReady = needsPermission ||
        snapshot.arStatus == ARHealthStatus.Unsupported ||
        snapshot.isPlaced ||
        hasPlanes ||
        snapshot.arStatus == ARHealthStatus.PreviewMode ||
        snapshot.arStatus == ARHealthStatus.TrackingReady

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(
                Brush.verticalGradient(
                    colorStops = arrayOf(
                        0f to Color(0xB8101813),
                        0.45f to Color(0x73101813),
                        1f to Color(0xC7101813)
                    )
                )
            )
            .safeStatusBarsPadding()
            .navigationBarsPadding()
    ) {
        CurugCircleIconButton(
            icon = CurugIcons.ChevronLeft,
            contentDescription = "Kembali",
            backgroundColor = GlassButtonDark,
            iconTint = DarkTextPrimary,
            borderColor = GlassButtonBorder,
            size = 48.dp,
            iconSize = 20.dp,
            onClick = { controller.goBack() },
            modifier = Modifier
                .align(Alignment.TopStart)
                .padding(horizontal = 20.dp, vertical = 12.dp)
        )

        // Center ARCore Scanning Reticle (268 x 212 dp with dashed table plane oval, non-clickable)
        Box(
            modifier = Modifier
                .align(Alignment.Center)
                .padding(bottom = 116.dp)
                .size(width = 268.dp, height = 212.dp),
            contentAlignment = Alignment.Center
        ) {
            CurugRoundedReticleCanvas(
                bracketColor = FernLime,
                strokeWidth = 2.2.dp,
                bracketArm = 32.dp,
                cornerRadius = 12.dp,
                modifier = Modifier.fillMaxSize()
            ) {
                val ew = 184.dp.toPx()
                val eh = 60.dp.toPx()
                val ovalOffsetY = 22.dp.toPx()
                val ovalTop = (size.height - eh) * 0.5f + ovalOffsetY
                drawOval(
                    color = Color(0x8CF3F6F3),
                    topLeft = Offset((size.width - ew) * 0.5f, ovalTop),
                    size = Size(ew, eh),
                    style = Stroke(
                        width = 1.5.dp.toPx(),
                        pathEffect = PathEffect.dashPathEffect(
                            floatArrayOf(6.dp.toPx(), 6.dp.toPx()),
                            0f
                        )
                    )
                )
                drawCircle(
                    color = FernLime,
                    radius = 4.dp.toPx(),
                    center = Offset(size.width * 0.5f, size.height * 0.5f + ovalOffsetY)
                )
            }
        }

        // Bottom Scan Guidance Card
        Surface(
            modifier = Modifier
                .align(Alignment.BottomCenter)
                .fillMaxWidth()
                .padding(16.dp)
                .clickable(
                    interactionSource = remember { MutableInteractionSource() },
                    indication = null,
                    onClick = {}
                ),
            shape = RoundedCornerShape(28.dp),
            color = Color(0xEB16201A),
            border = BorderStroke(1.dp, Color(0x29FFFFFF))
        ) {
            Column(
                modifier = Modifier.padding(22.dp),
                verticalArrangement = Arrangement.spacedBy(14.dp)
            ) {
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(12.dp)
                ) {
                    Surface(
                        modifier = Modifier.size(44.dp),
                        shape = RoundedCornerShape(14.dp),
                        color = Color(0x2E8EEB65)
                    ) {
                        Box(contentAlignment = Alignment.Center) {
                            Icon(
                                imageVector = CurugIcons.ScanPlane,
                                contentDescription = null,
                                tint = FernLime,
                                modifier = Modifier.size(22.dp)
                            )
                        }
                    }

                    Column(
                        modifier = Modifier.weight(1f),
                        verticalArrangement = Arrangement.spacedBy(2.dp)
                    ) {
                        Text(
                            text = scanTitle,
                            fontFamily = DmSansFamily,
                            fontWeight = FontWeight.SemiBold,
                            fontSize = 18.sp,
                            color = DarkTextPrimary
                        )
                        Text(
                            text = scanSub,
                            fontFamily = IbmPlexMonoFamily,
                            fontWeight = FontWeight.Medium,
                            fontSize = 11.sp,
                            color = DarkTextMuted
                        )
                    }
                }

                Text(
                    text = scanBody,
                    fontFamily = DmSansFamily,
                    fontSize = 13.sp,
                    lineHeight = 19.sp,
                    color = DarkTextSecondary
                )

                CurugPillButton(
                    text = actionLabel,
                    backgroundColor = if (actionReady) FernLime else ChipGlassFillLight,
                    contentColor = if (actionReady) FernInkDark else DarkTextSecondary,
                    onClick = { if (actionReady) controller.handleARScanAction() },
                    height = 48.dp,
                    cornerRadius = 14.dp,
                    fontSize = 14.sp,
                    modifier = Modifier.fillMaxWidth()
                )

                CurugPillButton(
                    text = "Buka Mode Diorama 3D (Tanpa Kamera)",
                    backgroundColor = ChipGlassFillLight,
                    contentColor = DarkTextPrimary,
                    borderColor = GlassButtonBorder,
                    onClick = controller::openDiorama3DExperience,
                    height = 46.dp,
                    cornerRadius = 14.dp,
                    fontSize = 13.sp,
                    modifier = Modifier.fillMaxWidth()
                )
            }
        }
    }
}

@Composable
fun SatelliteSyncScreen(
    uiState: CurugUiState,
    controller: CurugStateController
) {
    val snapshot = uiState.snapshot
    val tempText = String.format(Locale.US, "%.1f\u00B0C", snapshot.temperatureC)
    val wibCompact = snapshot.formattedWib.removeSuffix(" WIB").trim()
    val syncStepText = when (snapshot.syncState) {
        WeatherSyncState.Live -> "Data Open-Meteo diterima \u00B7 $tempText (${snapshot.weatherState.wireName})"
        WeatherSyncState.CachedOffline,
        WeatherSyncState.OfflineNoCache -> "Server tidak merespons, beralih ke cache lokal..."
        else -> "Meminta data cuaca Open-Meteo..."
    }

    var progressTarget by remember {
        mutableFloatStateOf(if (snapshot.syncState == WeatherSyncState.Syncing) 0.63f else 1.0f)
    }
    LaunchedEffect(snapshot.syncState, uiState.isNetworkConnected) {
        val syncOffline = !uiState.isNetworkConnected ||
            snapshot.syncState == WeatherSyncState.CachedOffline ||
            snapshot.syncState == WeatherSyncState.OfflineNoCache
        if (syncOffline) {
            progressTarget = 1.0f
            delay(800L)
            controller.openOfflineCacheFromSync()
        } else if (snapshot.syncState == WeatherSyncState.Syncing) {
            progressTarget = 0.63f
        } else {
            progressTarget = 1.0f
            if (snapshot.syncState == WeatherSyncState.Live) {
                delay(1200L)
                controller.goBack()
            }
        }
    }
    val progress by animateFloatAsState(
        targetValue = progressTarget,
        animationSpec = tween(durationMillis = 700),
        label = "syncProgress"
    )

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(HighlandMist)
            .safeStatusBarsPadding()
            .navigationBarsPadding()
            .clickable(
                interactionSource = remember { MutableInteractionSource() },
                indication = null,
                onClick = { controller.goBack() }
            )
    ) {
        CurugCircleIconButton(
            icon = CurugIcons.ChevronLeft,
            contentDescription = "Kembali",
            backgroundColor = PureCloud,
            iconTint = InkPrimary,
            borderColor = CardBorderLight,
            size = 48.dp,
            iconSize = 20.dp,
            onClick = { controller.goBack() },
            modifier = Modifier
                .align(Alignment.TopStart)
                .padding(horizontal = 20.dp, vertical = 12.dp)
        )

        Surface(
            modifier = Modifier
                .align(Alignment.Center)
                .fillMaxWidth()
                .padding(horizontal = 24.dp)
                .clickable(
                    interactionSource = remember { MutableInteractionSource() },
                    indication = null,
                    onClick = {}
                ),
            shape = RoundedCornerShape(28.dp),
            color = PureCloud,
            border = BorderStroke(1.dp, CardBorderLight)
        ) {
            Column(
                modifier = Modifier.padding(horizontal = 24.dp, vertical = 28.dp),
                verticalArrangement = Arrangement.spacedBy(20.dp)
            ) {
                Surface(
                    modifier = Modifier.size(52.dp),
                    shape = RoundedCornerShape(16.dp),
                    color = SyncIconSurface
                ) {
                    Box(contentAlignment = Alignment.Center) {
                        Icon(
                            imageVector = CurugIcons.Satellite,
                            contentDescription = null,
                            tint = CurugTealLight,
                            modifier = Modifier.size(24.dp)
                        )
                    }
                }

                Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                    Text(
                        text = "Sinkronisasi Curug Cipendok",
                        fontFamily = DmSansFamily,
                        fontWeight = FontWeight.SemiBold,
                        fontSize = 19.sp,
                        lineHeight = 26.sp,
                        color = InkPrimary
                    )
                    Text(
                        text = "Mengambil data cuaca satelit untuk koordinat -7.3486, 109.1367 dan menghitung posisi matahari WIB.",
                        fontFamily = DmSansFamily,
                        fontSize = 13.sp,
                        lineHeight = 19.sp,
                        color = InkSecondary
                    )
                }

                Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
                    SyncStepRow(
                        icon = CurugIcons.Check,
                        iconTint = CurugTealLight,
                        textColor = InkPrimary,
                        text = "Jam lokal WIB (UTC+7) terdeteksi \u00B7 $wibCompact"
                    )

                    SyncStepRow(
                        icon = CurugIcons.Clock,
                        iconTint = InkSecondary,
                        textColor = InkSecondary,
                        text = syncStepText
                    )
                }

                LinearProgressIndicator(
                    progress = { progress },
                    modifier = Modifier
                        .fillMaxWidth()
                        .height(6.dp)
                        .clip(RoundedCornerShape(3.dp)),
                    color = CurugTealLight,
                    trackColor = SoftNeutral,
                    strokeCap = StrokeCap.Round
                )

                Text(
                    text = "Batas waktu koneksi 10 detik, otomatis memakai cache bila sinyal lemah.",
                    fontFamily = DmSansFamily,
                    fontSize = 11.sp,
                    lineHeight = 16.sp,
                    color = InkMuted
                )
            }
        }
    }
}

@Composable
fun OfflineCacheScreen(
    uiState: CurugUiState,
    controller: CurugStateController
) {
    val snapshot = uiState.snapshot
    val tempText = String.format(Locale.US, "%.1f\u00B0C", snapshot.temperatureC)
    val rhText = String.format(Locale.US, "%.0f%%", snapshot.humidityPercent)
    val bodyText = if (snapshot.lastError.isNotBlank()) {
        "${snapshot.lastError} Aplikasi otomatis memuat data cuaca terakhir agar diorama AR tetap berjalan."
    } else {
        "Tidak dapat menjangkau server Open-Meteo di kawasan pegunungan. Aplikasi otomatis memuat data cuaca terakhir yang tersimpan agar diorama AR tetap berjalan."
    }
    val metaText = if (snapshot.hasValidCache) {
        val mins = snapshot.cacheAgeMinutes.coerceAtLeast(0)
        "Cache terakhir \u00B7 $mins menit lalu (batas 3 jam)"
    } else {
        "Belum ada cache tersimpan \u00B7 memakai profil default"
    }

    Box(
        modifier = Modifier
            .fillMaxSize()
            .background(HighlandMist)
            .safeStatusBarsPadding()
            .navigationBarsPadding()
            .clickable(
                interactionSource = remember { MutableInteractionSource() },
                indication = null,
                onClick = { controller.goBack() }
            )
    ) {
        CurugCircleIconButton(
            icon = CurugIcons.ChevronLeft,
            contentDescription = "Kembali",
            backgroundColor = PureCloud,
            iconTint = InkPrimary,
            borderColor = CardBorderLight,
            size = 48.dp,
            iconSize = 20.dp,
            onClick = { controller.goBack() },
            modifier = Modifier
                .align(Alignment.TopStart)
                .padding(horizontal = 20.dp, vertical = 12.dp)
        )

        Surface(
            modifier = Modifier
                .align(Alignment.Center)
                .fillMaxWidth()
                .padding(horizontal = 24.dp)
                .clickable(
                    interactionSource = remember { MutableInteractionSource() },
                    indication = null,
                    onClick = {}
                ),
            shape = RoundedCornerShape(28.dp),
            color = PureCloud,
            border = BorderStroke(1.dp, CardBorderLight)
        ) {
            Column(
                modifier = Modifier.padding(horizontal = 24.dp, vertical = 26.dp),
                verticalArrangement = Arrangement.spacedBy(18.dp)
            ) {
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(12.dp)
                ) {
                    Surface(
                        modifier = Modifier.size(48.dp),
                        shape = RoundedCornerShape(16.dp),
                        color = WarnSurface
                    ) {
                        Box(contentAlignment = Alignment.Center) {
                            Icon(
                                imageVector = CurugIcons.WifiOff,
                                contentDescription = null,
                                tint = WarnIcon,
                                modifier = Modifier.size(22.dp)
                            )
                        }
                    }
                    Column(
                        modifier = Modifier.weight(1f),
                        verticalArrangement = Arrangement.spacedBy(2.dp)
                    ) {
                        Text(
                            text = "Sinyal Internet Terputus",
                            fontFamily = DmSansFamily,
                            fontWeight = FontWeight.SemiBold,
                            fontSize = 18.sp,
                            color = InkPrimary
                        )
                        Text(
                            text = "Mode Cache Lokal Aktif",
                            fontFamily = DmSansFamily,
                            fontWeight = FontWeight.Medium,
                            fontSize = 12.sp,
                            color = WarnIcon
                        )
                    }
                }

                Text(
                    text = bodyText,
                    fontFamily = DmSansFamily,
                    fontSize = 13.sp,
                    lineHeight = 19.sp,
                    color = InkSecondary
                )

                Surface(
                    onClick = controller::returnHome,
                    modifier = Modifier.fillMaxWidth(),
                    shape = RoundedCornerShape(14.dp),
                    color = HighlandMist,
                    border = BorderStroke(1.dp, CardBorderLight)
                ) {
                    Column(
                        modifier = Modifier.padding(horizontal = 14.dp, vertical = 12.dp),
                        verticalArrangement = Arrangement.spacedBy(4.dp)
                    ) {
                        Text(
                            text = metaText,
                            fontFamily = DmSansFamily,
                            fontWeight = FontWeight.Medium,
                            fontSize = 11.sp,
                            color = InkMuted
                        )
                        Text(
                            text = "${snapshot.weatherState.wireName} \u00B7 $tempText \u00B7 Kelembapan $rhText",
                            fontFamily = IbmPlexMonoFamily,
                            fontWeight = FontWeight.SemiBold,
                            fontSize = 13.sp,
                            color = InkPrimary
                        )
                    }
                }

                CurugPillButton(
                    text = "Coba Muat Ulang Satelit",
                    backgroundColor = BasaltForest,
                    contentColor = DarkTextPrimary,
                    leadingIcon = CurugIcons.RefreshCw,
                    leadingIconTint = DarkTextPrimary,
                    iconSize = 17.dp,
                    iconSpacing = 8.dp,
                    onClick = controller::startSatelliteSync,
                    height = 48.dp,
                    cornerRadius = 14.dp,
                    fontSize = 13.5.sp,
                    modifier = Modifier.fillMaxWidth()
                )

                CurugPillButton(
                    text = "Lanjut Mode Manual",
                    backgroundColor = FernLime,
                    contentColor = FernInkDark,
                    leadingIcon = CurugIcons.SlidersHorizontal,
                    leadingIconTint = FernInkDark,
                    iconSize = 17.dp,
                    iconSpacing = 8.dp,
                    onClick = { controller.navigateTo(CurugScreen.NightSimulation) },
                    height = 48.dp,
                    cornerRadius = 14.dp,
                    fontSize = 13.5.sp,
                    modifier = Modifier.fillMaxWidth()
                )
            }
        }
    }
}

@Composable
private fun SyncStepRow(
    icon: ImageVector,
    iconTint: Color,
    textColor: Color,
    text: String
) {
    Row(
        modifier = Modifier.fillMaxWidth(),
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.spacedBy(10.dp)
    ) {
        Icon(
            imageVector = icon,
            contentDescription = null,
            tint = iconTint,
            modifier = Modifier.size(16.dp)
        )
        Text(
            text = text,
            fontFamily = DmSansFamily,
            fontWeight = FontWeight.Medium,
            fontSize = 13.sp,
            color = textColor
        )
    }
}
