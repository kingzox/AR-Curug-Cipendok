package com.curugcipendok.app.ui.components

import androidx.compose.animation.animateColorAsState
import androidx.compose.animation.core.tween
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.WindowInsets
import androidx.compose.foundation.layout.asPaddingValues
import androidx.compose.foundation.layout.defaultMinSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.statusBars
import androidx.compose.foundation.layout.width
import androidx.compose.ui.composed
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Icon
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Rect
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.StrokeJoin
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.layout.Layout
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.TextUnit
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.curugcipendok.app.state.GestureInteractionMode
import com.curugcipendok.app.ui.theme.ChipGlassBorder
import com.curugcipendok.app.ui.theme.ChipGlassFill
import com.curugcipendok.app.ui.theme.DarkTextPrimary
import com.curugcipendok.app.ui.theme.DmSansFamily
import com.curugcipendok.app.ui.theme.FernInkDark
import com.curugcipendok.app.ui.theme.FernLime
import com.curugcipendok.app.ui.theme.IbmPlexMonoFamily
import com.curugcipendok.app.ui.theme.InkPrimary
import com.curugcipendok.app.ui.theme.StatusPillBg
import com.curugcipendok.app.ui.theme.StatusPillBorder
import com.curugcipendok.app.ui.theme.WarnInk
import com.curugcipendok.app.ui.theme.WarnSurface

@Composable
fun CurugCircleIconButton(
    icon: ImageVector,
    contentDescription: String,
    backgroundColor: Color,
    iconTint: Color,
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    size: Dp = 48.dp,
    iconSize: Dp = 20.dp,
    borderColor: Color? = null
) {
    Surface(
        onClick = onClick,
        modifier = modifier.size(size),
        shape = CircleShape,
        color = backgroundColor,
        border = borderColor?.let { BorderStroke(1.dp, it) }
    ) {
        Box(contentAlignment = Alignment.Center) {
            Icon(
                imageVector = icon,
                contentDescription = contentDescription,
                tint = iconTint,
                modifier = Modifier.size(iconSize)
            )
        }
    }
}

@Composable
fun CurugPillButton(
    text: String,
    backgroundColor: Color,
    contentColor: Color,
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    height: Dp = 48.dp,
    cornerRadius: Dp = 24.dp,
    fontSize: TextUnit = 13.5.sp,
    leadingIcon: ImageVector? = null,
    leadingIconTint: Color = contentColor,
    iconSize: Dp = 18.dp,
    iconSpacing: Dp = 8.dp,
    borderColor: Color? = null
) {
    Button(
        onClick = onClick,
        modifier = modifier.defaultMinSize(minHeight = height),
        shape = RoundedCornerShape(cornerRadius),
        colors = ButtonDefaults.buttonColors(
            containerColor = backgroundColor,
            contentColor = contentColor
        ),
        border = borderColor?.let { BorderStroke(1.dp, it) },
        contentPadding = PaddingValues(horizontal = 16.dp, vertical = 10.dp),
        elevation = ButtonDefaults.buttonElevation(defaultElevation = 0.dp, pressedElevation = 0.dp)
    ) {
        if (leadingIcon != null) {
            Icon(
                imageVector = leadingIcon,
                contentDescription = null,
                tint = leadingIconTint,
                modifier = Modifier.size(iconSize)
            )
            Spacer(modifier = Modifier.width(iconSpacing))
        }
        Text(
            text = text,
            fontFamily = DmSansFamily,
            fontWeight = FontWeight.SemiBold,
            fontSize = fontSize,
            maxLines = 1,
            overflow = TextOverflow.Ellipsis,
            textAlign = TextAlign.Center
        )
    }
}

@Composable
fun CurugChipButton(
    text: String,
    active: Boolean,
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    whiteWhenActive: Boolean = false,
    height: Dp = 44.dp,
    cornerRadius: Dp = 14.dp,
    fontSize: TextUnit = 12.5.sp,
    leadingIcon: ImageVector? = null,
    leadingIconSize: Dp = 15.dp,
    iconSpacing: Dp = 6.dp,
    inactiveFill: Color = ChipGlassFill,
    inactiveBorder: Color = ChipGlassBorder,
    inactiveTextColor: Color = DarkTextPrimary,
    activeFontWeight: FontWeight = FontWeight.SemiBold,
    inactiveFontWeight: FontWeight = FontWeight.Medium
) {
    val targetBg = when {
        active && whiteWhenActive -> DarkTextPrimary
        active -> FernLime
        else -> inactiveFill
    }
    val targetText = when {
        active && whiteWhenActive -> InkPrimary
        active -> FernInkDark
        else -> inactiveTextColor
    }

    val bg by animateColorAsState(targetBg, tween(160), label = "chipBg")
    val fg by animateColorAsState(targetText, tween(160), label = "chipFg")

    Surface(
        onClick = onClick,
        modifier = modifier.height(height),
        shape = RoundedCornerShape(cornerRadius),
        color = bg,
        border = if (active) null else BorderStroke(1.dp, inactiveBorder)
    ) {
        Row(
            modifier = Modifier.padding(horizontal = 8.dp),
            horizontalArrangement = Arrangement.Center,
            verticalAlignment = Alignment.CenterVertically
        ) {
            if (leadingIcon != null) {
                Icon(
                    imageVector = leadingIcon,
                    contentDescription = null,
                    tint = fg,
                    modifier = Modifier.size(leadingIconSize)
                )
                Spacer(modifier = Modifier.width(iconSpacing))
            }
            Text(
                text = text,
                fontFamily = DmSansFamily,
                fontWeight = if (active) activeFontWeight else inactiveFontWeight,
                fontSize = fontSize,
                color = fg,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis,
                textAlign = TextAlign.Center
            )
        }
    }
}

@Composable
fun CurugTopScrim(modifier: Modifier = Modifier) {
    Box(
        modifier = modifier
            .fillMaxWidth()
            .height(136.dp)
            .background(
                Brush.verticalGradient(
                    colorStops = arrayOf(
                        0f to Color(0xC7101813),
                        0.65f to Color(0x52101813),
                        1f to Color.Transparent
                    )
                )
            )
    )
}

@Composable
fun CurugStatusPill(
    text: String,
    dotColor: Color,
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    backgroundColor: Color = StatusPillBg,
    borderColor: Color = StatusPillBorder
) {
    Surface(
        onClick = onClick,
        modifier = modifier.height(40.dp),
        shape = RoundedCornerShape(20.dp),
        color = backgroundColor,
        border = BorderStroke(1.dp, borderColor)
    ) {
        Row(
            modifier = Modifier.padding(horizontal = 14.dp),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.Center
        ) {
            Box(
                modifier = Modifier
                    .size(8.dp)
                    .clip(CircleShape)
                    .background(dotColor)
            )
            Spacer(modifier = Modifier.width(8.dp))
            Text(
                text = text,
                fontFamily = IbmPlexMonoFamily,
                fontWeight = FontWeight.Medium,
                fontSize = 11.sp,
                color = DarkTextPrimary,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
        }
    }
}

@Composable
fun CurugToastBanner(
    message: String,
    isError: Boolean,
    onDismiss: () -> Unit,
    modifier: Modifier = Modifier
) {
    Surface(
        modifier = modifier
            .fillMaxWidth()
            .padding(horizontal = 20.dp)
            .clip(RoundedCornerShape(24.dp))
            .clickable(onClick = onDismiss),
        shape = RoundedCornerShape(24.dp),
        color = if (isError) WarnSurface else FernLime,
        shadowElevation = 4.dp
    ) {
        Text(
            text = message,
            fontFamily = DmSansFamily,
            fontWeight = FontWeight.SemiBold,
            fontSize = 12.5.sp,
            color = if (isError) WarnInk else FernInkDark,
            textAlign = TextAlign.Center,
            modifier = Modifier.padding(horizontal = 16.dp, vertical = 12.dp)
        )
    }
}

/**
 * Container bertumpuk (stacked deck) dengan tumpang-tindih vertikal konstan dan Z-index naik per lapisan,
 * sehingga kartu bawah selalu menimpa skirt sudut kartu di atasnya secara presisi seperti Figma.
 */
@Composable
fun OverlappingCardStack(
    overlap: Dp = 38.dp,
    modifier: Modifier = Modifier,
    content: @Composable () -> Unit
) {
    Layout(
        content = content,
        modifier = modifier
    ) { measurables, constraints ->
        val overlapPx = overlap.roundToPx()
        val itemConstraints = constraints.copy(minHeight = 0)
        val placeables = measurables.map { it.measure(itemConstraints) }
        val totalHeight = if (placeables.isEmpty()) {
            0
        } else {
            (placeables.sumOf { it.height } - overlapPx * (placeables.size - 1)).coerceAtLeast(0)
        }
        val width = placeables.maxOfOrNull { it.width } ?: constraints.minWidth

        layout(width = width, height = totalHeight) {
            var y = 0
            placeables.forEachIndexed { index, placeable ->
                placeable.placeRelative(x = 0, y = y, zIndex = index.toFloat())
                y += (placeable.height - overlapPx).coerceAtLeast(0)
            }
        }
    }
}

/**
 * Empat siku viewfinder ARCore bersudut melingkar 12dp sesuai SVG Figma.
 */
@Composable
fun CurugRoundedReticleCanvas(
    bracketColor: Color,
    strokeWidth: Dp = 2.dp,
    bracketArm: Dp = 32.dp,
    cornerRadius: Dp = 12.dp,
    modifier: Modifier = Modifier,
    onDrawOverlay: DrawScope.() -> Unit = {}
) {
    Canvas(modifier = modifier) {
        val strokePx = strokeWidth.toPx()
        val arm = bracketArm.toPx()
        val r = cornerRadius.toPx().coerceAtMost(arm * 0.5f)
        val inset = strokePx * 0.5f
        val left = inset
        val top = inset
        val right = size.width - inset
        val bottom = size.height - inset

        val strokeStyle = Stroke(
            width = strokePx,
            cap = StrokeCap.Round,
            join = StrokeJoin.Round
        )

        val brackets = Path().apply {
            // Top-Left
            moveTo(left, top + arm)
            lineTo(left, top + r)
            arcTo(Rect(left, top, left + 2f * r, top + 2f * r), 180f, 90f, false)
            lineTo(left + arm, top)

            // Top-Right
            moveTo(right - arm, top)
            lineTo(right - r, top)
            arcTo(Rect(right - 2f * r, top, right, top + 2f * r), 270f, 90f, false)
            lineTo(right, top + arm)

            // Bottom-Left
            moveTo(left, bottom - arm)
            lineTo(left, bottom - r)
            arcTo(Rect(left, bottom - 2f * r, left + 2f * r, bottom), 180f, -90f, false)
            lineTo(left + arm, bottom)

            // Bottom-Right
            moveTo(right - arm, bottom)
            lineTo(right - r, bottom)
            arcTo(Rect(right - 2f * r, bottom - 2f * r, right, bottom), 90f, -90f, false)
            lineTo(right, bottom - arm)
        }

        drawPath(path = brackets, color = bracketColor, style = strokeStyle)
        onDrawOverlay()
    }
}

/**
 * Padding aman untuk status bar pada Activity fullscreen Unity (menjamin inset minimal
 * ketika sistem menyembunyikan atau mengembalikan inset status bar 0dp).
 */
fun Modifier.safeStatusBarsPadding(minTop: Dp = 24.dp): Modifier = composed {
    val systemTop = WindowInsets.statusBars.asPaddingValues().calculateTopPadding()
    padding(top = if (systemTop > minTop) systemTop else minTop)
}

/**
 * Pill toggle kompak untuk berpindah antara mode interaksi 1 jari: Putar 360 atau Geser Posisi.
 * Gestur 2 jari (cubit zoom & geser posisi) tetap selalu aktif pada kedua mode.
 */
@Composable
fun CurugGestureModeTogglePill(
    activeMode: GestureInteractionMode,
    onSelectMode: (GestureInteractionMode) -> Unit,
    modifier: Modifier = Modifier,
    onResetPosition: (() -> Unit)? = null
) {
    Surface(
        modifier = modifier.height(44.dp),
        shape = RoundedCornerShape(22.dp),
        color = Color(0xD616201A),
        border = BorderStroke(1.dp, StatusPillBorder)
    ) {
        Row(
            modifier = Modifier.padding(4.dp),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.spacedBy(4.dp)
        ) {
            GestureModeSegment(
                label = GestureInteractionMode.Rotate.label,
                icon = CurugIcons.Rotate3D,
                selected = activeMode == GestureInteractionMode.Rotate,
                onClick = { onSelectMode(GestureInteractionMode.Rotate) }
            )
            GestureModeSegment(
                label = GestureInteractionMode.Pan.label,
                icon = CurugIcons.MoveAll,
                selected = activeMode == GestureInteractionMode.Pan,
                onClick = { onSelectMode(GestureInteractionMode.Pan) }
            )
            if (onResetPosition != null) {
                Box(
                    modifier = Modifier
                        .width(1.dp)
                        .height(18.dp)
                        .background(Color(0x33FFFFFF))
                )
                Box(
                    modifier = Modifier
                        .size(36.dp)
                        .clip(CircleShape)
                        .clickable(onClick = onResetPosition),
                    contentAlignment = Alignment.Center
                ) {
                    Icon(
                        imageVector = CurugIcons.RefreshCw,
                        contentDescription = "Reset posisi dan rotasi",
                        tint = DarkTextPrimary,
                        modifier = Modifier.size(16.dp)
                    )
                }
            }
        }
    }
}

@Composable
private fun GestureModeSegment(
    label: String,
    icon: ImageVector,
    selected: Boolean,
    onClick: () -> Unit
) {
    val bgColor by animateColorAsState(
        targetValue = if (selected) FernLime else Color.Transparent,
        animationSpec = tween(durationMillis = 180),
        label = "gestureSegBg_$label"
    )
    val contentColor by animateColorAsState(
        targetValue = if (selected) FernInkDark else DarkTextPrimary,
        animationSpec = tween(durationMillis = 180),
        label = "gestureSegFg_$label"
    )

    Row(
        modifier = Modifier
            .height(36.dp)
            .clip(RoundedCornerShape(18.dp))
            .background(bgColor)
            .clickable(onClick = onClick)
            .padding(horizontal = 12.dp),
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.spacedBy(6.dp)
    ) {
        Icon(
            imageVector = icon,
            contentDescription = null,
            tint = contentColor,
            modifier = Modifier.size(15.dp)
        )
        Text(
            text = label,
            fontFamily = DmSansFamily,
            fontWeight = FontWeight.SemiBold,
            fontSize = 12.sp,
            color = contentColor,
            maxLines = 1
        )
    }
}
