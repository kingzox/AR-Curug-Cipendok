package com.curugcipendok.app.ui.theme

import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable

private val BiophilicColorScheme = lightColorScheme(
    primary = BasaltForest,
    onPrimary = DarkTextPrimary,
    secondary = FernLime,
    onSecondary = FernInkDark,
    tertiary = CurugTealLight,
    onTertiary = PureCloud,
    background = HighlandMist,
    onBackground = InkPrimary,
    surface = PureCloud,
    onSurface = InkPrimary,
    surfaceVariant = SoftNeutral,
    onSurfaceVariant = InkSecondary,
    outline = BorderLight
)

@Composable
fun CurugCipendokAppTheme(
    content: @Composable () -> Unit
) {
    MaterialTheme(
        colorScheme = BiophilicColorScheme,
        typography = CurugTypography,
        content = content
    )
}
