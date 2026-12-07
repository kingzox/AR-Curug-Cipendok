package com.curugcipendok.app.ui.components

import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.SolidColor
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.StrokeJoin
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.graphics.vector.PathParser
import androidx.compose.ui.unit.dp

/**
 * Koleksi ikon vektor 1:1 yang diekstrak langsung dari node SVG Figma.
 * Menggunakan thin stroke dengan SolidColor(Color.Black) agar Compose Icon(..., tint = ...)
 * dapat memberi warna secara presisi pada setiap permukaan.
 */
object CurugIcons {

    private data class StrokeSpec(
        val d: String,
        val cap: StrokeCap = StrokeCap.Round,
        val join: StrokeJoin = StrokeJoin.Round
    )

    private fun buildStrokeIcon(
        name: String,
        size: Float,
        strokeWidth: Float,
        vararg paths: StrokeSpec
    ): ImageVector {
        val builder = ImageVector.Builder(
            name = name,
            defaultWidth = size.dp,
            defaultHeight = size.dp,
            viewportWidth = size,
            viewportHeight = size
        )
        val brush = SolidColor(Color.Black)
        paths.forEach { spec ->
            builder.addPath(
                pathData = PathParser().parsePathString(spec.d).toNodes(),
                stroke = brush,
                strokeLineWidth = strokeWidth,
                strokeLineCap = spec.cap,
                strokeLineJoin = spec.join
            )
        }
        return builder.build()
    }

    private fun buildFillIcon(
        name: String,
        size: Float,
        vararg paths: String
    ): ImageVector {
        val builder = ImageVector.Builder(
            name = name,
            defaultWidth = size.dp,
            defaultHeight = size.dp,
            viewportWidth = size,
            viewportHeight = size
        )
        val brush = SolidColor(Color.Black)
        paths.forEach { d ->
            builder.addPath(
                pathData = PathParser().parsePathString(d).toNodes(),
                fill = brush
            )
        }
        return builder.build()
    }

    val BrandLeafDrop: ImageVector by lazy {
        buildStrokeIcon(
            name = "BrandLeafDrop",
            size = 22f,
            strokeWidth = 1.74167f,
            StrokeSpec(
                d = "M11 2.75C6.875 7.33333 4.58334 10.45 4.58334 13.2917C4.58334 14.9935 5.25938 16.6256 6.46273 17.8289C7.66609 19.0323 9.2982 19.7083 11 19.7083C12.7018 19.7083 14.3339 19.0323 15.5373 17.8289C16.7406 16.6256 17.4167 14.9935 17.4167 13.2917C17.4167 10.45 15.125 7.33333 11 2.75Z",
                cap = StrokeCap.Butt,
                join = StrokeJoin.Round
            ),
            StrokeSpec(
                d = "M11 8.25V17.4167M11 12.8333L13.75 10.5417",
                cap = StrokeCap.Round,
                join = StrokeJoin.Round
            )
        )
    }

    val ChevronRight: ImageVector by lazy {
        buildStrokeIcon(
            name = "ChevronRight",
            size = 18f,
            strokeWidth = 1.3125f,
            StrokeSpec("M6.75 13.5L11.25 9L6.75 4.5", StrokeCap.Round, StrokeJoin.Round)
        )
    }

    val ChevronDown: ImageVector by lazy {
        buildStrokeIcon(
            name = "ChevronDown",
            size = 18f,
            strokeWidth = 1.5f,
            StrokeSpec("M4.5 6.75L9 11.25L13.5 6.75", StrokeCap.Round, StrokeJoin.Round)
        )
    }

    val ChevronLeft: ImageVector by lazy {
        buildStrokeIcon(
            name = "ChevronLeft",
            size = 20f,
            strokeWidth = 1.5f,
            StrokeSpec("M12.5 15L7.5 10L12.5 5", StrokeCap.Round, StrokeJoin.Round)
        )
    }

    val Plus: ImageVector by lazy {
        buildStrokeIcon(
            name = "Plus",
            size = 18f,
            strokeWidth = 1.3125f,
            StrokeSpec("M9 3.75V14.25M3.75 9H14.25", StrokeCap.Round, StrokeJoin.Round)
        )
    }

    val PlusBold: ImageVector by lazy {
        buildStrokeIcon(
            name = "PlusBold",
            size = 20f,
            strokeWidth = 1.83333f,
            StrokeSpec("M10 4.16663V15.8333M4.16663 10H15.8333", StrokeCap.Round, StrokeJoin.Round)
        )
    }

    val Minus: ImageVector by lazy {
        buildStrokeIcon(
            name = "Minus",
            size = 20f,
            strokeWidth = 1.83333f,
            StrokeSpec("M4.16669 10H15.8334", StrokeCap.Round, StrokeJoin.Round)
        )
    }

    val Close: ImageVector by lazy {
        buildStrokeIcon(
            name = "Close",
            size = 18f,
            strokeWidth = 1.5f,
            StrokeSpec("M13.5 4.5L4.5 13.5M4.5 4.5L13.5 13.5", StrokeCap.Round, StrokeJoin.Round)
        )
    }

    val Cube3D: ImageVector by lazy {
        buildStrokeIcon(
            name = "Cube3D",
            size = 20f,
            strokeWidth = 1.45833f,
            StrokeSpec("M10 2.5L16.6667 6.25V13.75L10 17.5L3.33334 13.75V6.25L10 2.5Z", StrokeCap.Round, StrokeJoin.Round),
            StrokeSpec("M10 10L16.6667 6.25M10 10V17.5M10 10L3.33334 6.25", StrokeCap.Round, StrokeJoin.Round)
        )
    }

    val NavGridBeranda: ImageVector by lazy {
        buildStrokeIcon(
            name = "NavGridBeranda",
            size = 20f,
            strokeWidth = 1.45833f,
            StrokeSpec("M4.58334 3.33337H7.5C8.19036 3.33337 8.75 3.89302 8.75 4.58337V7.50004C8.75 8.1904 8.19036 8.75004 7.5 8.75004H4.58334C3.89298 8.75004 3.33334 8.1904 3.33334 7.50004V4.58337C3.33334 3.89302 3.89298 3.33337 4.58334 3.33337Z"),
            StrokeSpec("M12.5 3.33337H15.4167C16.107 3.33337 16.6667 3.89302 16.6667 4.58337V7.50004C16.6667 8.1904 16.107 8.75004 15.4167 8.75004H12.5C11.8096 8.75004 11.25 8.1904 11.25 7.50004V4.58337C11.25 3.89302 11.8096 3.33337 12.5 3.33337Z"),
            StrokeSpec("M4.58334 11.25H7.5C8.19036 11.25 8.75 11.8096 8.75 12.5V15.4167C8.75 16.107 8.19036 16.6667 7.5 16.6667H4.58334C3.89298 16.6667 3.33334 16.107 3.33334 15.4167V12.5C3.33334 11.8096 3.89298 11.25 4.58334 11.25Z"),
            StrokeSpec("M12.5 11.25H15.4167C16.107 11.25 16.6667 11.8096 16.6667 12.5V15.4167C16.6667 16.107 16.107 16.6667 15.4167 16.6667H12.5C11.8096 16.6667 11.25 16.107 11.25 15.4167V12.5C11.25 11.8096 11.8096 11.25 12.5 11.25Z")
        )
    }

    val CloudRain: ImageVector by lazy {
        buildStrokeIcon(
            name = "CloudRain",
            size = 20f,
            strokeWidth = 1.45833f,
            StrokeSpec("M3.33332 12.4166C3.0764 11.7919 2.97525 11.114 3.03858 10.4414C3.10192 9.76883 3.32783 9.12175 3.69686 8.5559C4.06589 7.99006 4.56696 7.52243 5.15691 7.19331C5.74686 6.86418 6.40798 6.68344 7.08332 6.66664C7.56059 5.66888 8.35522 4.85753 9.34283 4.35959C10.3304 3.86165 11.4553 3.70523 12.5413 3.91481C13.6273 4.12439 14.6131 4.68814 15.3445 5.51781C16.0759 6.34749 16.5116 7.39627 16.5833 8.49997C17.219 8.71945 17.7594 9.15188 18.1129 9.72404C18.4663 10.2962 18.6112 10.9729 18.523 11.6397C18.4347 12.3064 18.1188 12.9221 17.6286 13.3826C17.1385 13.8431 16.5042 14.1201 15.8333 14.1666H5.41665C4.95332 14.0662 4.52144 13.8544 4.15843 13.5495C3.79541 13.2445 3.5122 12.8557 3.33332 12.4166Z"),
            StrokeSpec("M7.5 16.6667V17.5M10.8333 15.8334V17.5M14.1667 16.6667V17.5")
        )
    }

    val SlidersHorizontal: ImageVector by lazy {
        buildStrokeIcon(
            name = "SlidersHorizontal",
            size = 20f,
            strokeWidth = 1.45833f,
            StrokeSpec("M3.33334 5.83333H5.41666M9.58332 5.83333H16.6667M3.33334 14.1667H10.4167M14.5833 14.1667H16.6667"),
            StrokeSpec("M7.49999 7.91667C8.65058 7.91667 9.58332 6.98393 9.58332 5.83333C9.58332 4.68274 8.65058 3.75 7.49999 3.75C6.3494 3.75 5.41666 4.68274 5.41666 5.83333C5.41666 6.98393 6.3494 7.91667 7.49999 7.91667Z"),
            StrokeSpec("M12.5 16.25C13.6506 16.25 14.5833 15.3173 14.5833 14.1667C14.5833 13.0161 13.6506 12.0834 12.5 12.0834C11.3494 12.0834 10.4167 13.0161 10.4167 14.1667C10.4167 15.3173 11.3494 16.25 12.5 16.25Z")
        )
    }

    val SlidersVertical: ImageVector by lazy {
        buildStrokeIcon(
            name = "SlidersVertical",
            size = 18f,
            strokeWidth = 1.45833f,
            StrokeSpec("M3 15.75V10.5M3 7.5V2.25M9 15.75V9M9 6V2.25M15 15.75V12M15 9V2.25M0.75 10.5H5.25M6.75 6H11.25M12.75 12H17.25")
        )
    }

    val Check: ImageVector by lazy {
        buildStrokeIcon(
            name = "Check",
            size = 20f,
            strokeWidth = 1.45833f,
            StrokeSpec("M4.16669 10.8334L7.50002 14.1667L15.8334 5.83337")
        )
    }

    val VolumeOn: ImageVector by lazy {
        buildStrokeIcon(
            name = "VolumeOn",
            size = 18f,
            strokeWidth = 1.3125f,
            StrokeSpec("M8.25 3.75L4.5 6.75H2.25V11.25H4.5L8.25 14.25V3.75Z"),
            StrokeSpec("M11.625 6.375C12.3121 7.07598 12.697 8.01843 12.697 9C12.697 9.98157 12.3121 10.924 11.625 11.625M13.875 4.125C14.5329 4.75509 15.0565 5.51183 15.4142 6.34965C15.7719 7.18747 15.9563 8.08902 15.9563 9C15.9563 9.91098 15.7719 10.8125 15.4142 11.6503C15.0565 12.4882 14.5329 13.2449 13.875 13.875")
        )
    }

    val VolumeOff: ImageVector by lazy {
        buildStrokeIcon(
            name = "VolumeOff",
            size = 18f,
            strokeWidth = 1.3125f,
            StrokeSpec("M8.25 3.75L4.5 6.75H1.5V11.25H4.5L8.25 14.25V3.75Z"),
            StrokeSpec("M17.25 6.75L12.75 11.25M12.75 6.75L17.25 11.25")
        )
    }

    val MoreVertical: ImageVector by lazy {
        buildFillIcon(
            name = "MoreVertical",
            size = 18f,
            "M9 5.625C9.62132 5.625 10.125 5.12132 10.125 4.5C10.125 3.87868 9.62132 3.375 9 3.375C8.37868 3.375 7.875 3.87868 7.875 4.5C7.875 5.12132 8.37868 5.625 9 5.625Z",
            "M9 10.125C9.62132 10.125 10.125 9.62132 10.125 9C10.125 8.37868 9.62132 7.875 9 7.875C8.37868 7.875 7.875 8.37868 7.875 9C7.875 9.62132 8.37868 10.125 9 10.125Z",
            "M9 14.625C9.62132 14.625 10.125 14.1213 10.125 13.5C10.125 12.8787 9.62132 12.375 9 12.375C8.37868 12.375 7.875 12.8787 7.875 13.5C7.875 14.1213 8.37868 14.625 9 14.625Z"
        )
    }

    val Sun: ImageVector by lazy {
        buildStrokeIcon(
            name = "Sun",
            size = 20f,
            strokeWidth = 1.45833f,
            StrokeSpec("M13.3334 9.99996C13.3334 11.8409 11.841 13.3333 10 13.3333C8.15907 13.3333 6.66669 11.8409 6.66669 9.99996C6.66669 8.15901 8.15907 6.66663 10 6.66663C11.841 6.66663 13.3334 8.15901 13.3334 9.99996Z"),
            StrokeSpec("M10 1.66663V3.33329M10 16.6666V18.3333M4.10835 4.10829L5.28335 5.28329M14.7167 14.7166L15.8917 15.8916M1.66669 9.99996H3.33335M16.6667 9.99996H18.3334M5.28335 14.7166L4.10835 15.8916M15.8917 4.10829L14.7167 5.28329")
        )
    }

    val CloudStorm: ImageVector by lazy {
        buildStrokeIcon(
            name = "CloudStorm",
            size = 16f,
            strokeWidth = 1.16667f,
            StrokeSpec("M2.66664 9.66672C2.51329 9.18166 2.47301 8.66793 2.54887 8.16489C2.62473 7.66185 2.81472 7.18285 3.10429 6.76458C3.39386 6.34631 3.77533 5.99987 4.21947 5.7518C4.66361 5.50372 5.15864 5.3606 5.66664 5.33339C6.04846 4.53518 6.68416 3.8861 7.47425 3.48775C8.26433 3.0894 9.1642 2.96426 10.033 3.13192C10.9018 3.29958 11.6905 3.75058 12.2756 4.41433C12.8607 5.07807 13.2093 5.91709 13.2666 6.80005C13.6425 7.04174 13.941 7.38626 14.1268 7.79266C14.3125 8.19906 14.3777 8.65025 14.3145 9.0926C14.2513 9.53495 14.0624 9.94985 13.7703 10.288C13.4782 10.6261 13.0951 10.8733 12.6666 11.0001H4.3333"),
            StrokeSpec("M8.66667 8.66663L7 11.6666H9L7.66667 14.6666")
        )
    }

    val Moon: ImageVector by lazy {
        buildStrokeIcon(
            name = "Moon",
            size = 15f,
            strokeWidth = 1.15f,
            StrokeSpec("M12.5 9.0625C11.5819 9.4548 10.5674 9.56326 9.58717 9.37394C8.60691 9.18461 7.70577 8.70616 6.99981 8.0002C6.29385 7.29424 5.8154 6.3931 5.62607 5.41284C5.43674 4.43257 5.54521 3.41808 5.93751 2.5C5.06727 3.37024 4.57837 4.55054 4.57837 5.78125C4.57837 7.01196 5.06727 8.19226 5.93751 9.0625C6.80775 9.93274 7.98805 10.4216 9.21876 10.4216C10.4495 10.4216 11.6298 9.93274 12.5 9.0625Z")
        )
    }

    val RefreshCw: ImageVector by lazy {
        buildStrokeIcon(
            name = "RefreshCw",
            size = 19f,
            strokeWidth = 1.38542f,
            StrokeSpec("M15.8333 9.49995C15.8321 10.9651 15.323 12.3846 14.3926 13.5165C13.4623 14.6484 12.1682 15.4227 10.731 15.7075C9.29376 15.9923 7.80224 15.77 6.51054 15.0784C5.21884 14.3868 4.20689 13.2687 3.6471 11.9147C3.0873 10.5607 3.0143 9.05443 3.44052 7.6526C3.86674 6.25078 4.76582 5.0401 5.98458 4.22683C7.20334 3.41357 8.66637 3.04803 10.1244 3.19249C11.5825 3.33696 12.9453 3.98249 13.9808 5.01911L15.8333 6.72911M12.2708 6.72911H15.8333V3.16661")
        )
    }

    val Camera: ImageVector by lazy {
        buildStrokeIcon(
            name = "Camera",
            size = 18f,
            strokeWidth = 1.3125f,
            StrokeSpec("M3 6C3 5.60218 3.15804 5.22064 3.43934 4.93934C3.72064 4.65804 4.10218 4.5 4.5 4.5H6.15L7.125 3H10.875L11.85 4.5H13.5C13.8978 4.5 14.2794 4.65804 14.5607 4.93934C14.842 5.22064 15 5.60218 15 6V13.5C15 13.8978 14.842 14.2794 14.5607 14.5607C14.2794 14.842 13.8978 15 13.5 15H4.5C4.10218 15 3.72064 14.842 3.43934 14.5607C3.15804 14.2794 3 13.8978 3 13.5V6Z"),
            StrokeSpec("M11.625 9.75C11.625 11.1997 10.4497 12.375 9 12.375C7.55025 12.375 6.375 11.1997 6.375 9.75C6.375 8.30025 7.55025 7.125 9 7.125C10.4497 7.125 11.625 8.30025 11.625 9.75Z")
        )
    }

    val ScanPlane: ImageVector by lazy {
        buildStrokeIcon(
            name = "ScanPlane",
            size = 22f,
            strokeWidth = 1.60417f,
            StrokeSpec("M3.66666 7.33341V5.50008C3.66666 5.01385 3.85982 4.54754 4.20363 4.20372C4.54745 3.8599 5.01377 3.66675 5.5 3.66675H7.33333M14.6667 3.66675H16.5C16.9862 3.66675 17.4525 3.8599 17.7964 4.20372C18.1402 4.54754 18.3333 5.01385 18.3333 5.50008V7.33341M18.3333 14.6667V16.5001C18.3333 16.9863 18.1402 17.4526 17.7964 17.7964C17.4525 18.1403 16.9862 18.3334 16.5 18.3334H14.6667M7.33333 18.3334H5.5C5.01377 18.3334 4.54745 18.1403 4.20363 17.7964C3.85982 17.4526 3.66666 16.9863 3.66666 16.5001V14.6667"),
            StrokeSpec("M8.25 9.16675H13.75C14.2563 9.16675 14.6667 9.57715 14.6667 10.0834V11.9167C14.6667 12.423 14.2563 12.8334 13.75 12.8334H8.25C7.74374 12.8334 7.33334 12.423 7.33334 11.9167V10.0834C7.33334 9.57715 7.74374 9.16675 8.25 9.16675Z")
        )
    }

    val Satellite: ImageVector by lazy {
        buildStrokeIcon(
            name = "Satellite",
            size = 24f,
            strokeWidth = 1.75f,
            StrokeSpec("M13 7L9 3L5 7L9 11M17 11L21 15L17 19L13 15M8 12L12 16M16 8L12 4M3 21C3 19.4087 3.63214 17.8826 4.75736 16.7574C5.88258 15.6321 7.4087 15 9 15M3 17C3 16.4696 3.21071 15.9609 3.58579 15.5858C3.96086 15.2107 4.46957 15 5 15")
        )
    }

    val Clock: ImageVector by lazy {
        buildStrokeIcon(
            name = "Clock",
            size = 16f,
            strokeWidth = 1.16667f,
            StrokeSpec("M14 8C14 11.3137 11.3137 14 8 14C4.68629 14 2 11.3137 2 8C2 4.68629 4.68629 2 8 2C11.3137 2 14 4.68629 14 8Z"),
            StrokeSpec("M8 4.66675V8.00008L10 9.33341")
        )
    }

    val WifiOff: ImageVector by lazy {
        buildStrokeIcon(
            name = "WifiOff",
            size = 22f,
            strokeWidth = 1.60417f,
            StrokeSpec("M1.83331 1.83325L20.1666 20.1666M7.79165 15.1249C8.6484 14.2851 9.80028 13.8147 11 13.8147C12.1997 13.8147 13.3516 14.2851 14.2083 15.1249M4.58331 11.7791C5.99413 10.4464 7.79153 9.59581 9.71665 9.34992M13.5666 9.53325C15.0152 9.95371 16.3376 10.7251 17.4166 11.7791M11 18.3333H11.0091")
        )
    }

    val Rotate3D: ImageVector by lazy {
        buildStrokeIcon(
            name = "Rotate3D",
            size = 18f,
            strokeWidth = 1.45f,
            StrokeSpec("M15 9C15 11.4853 12.3137 13.5 9 13.5C5.68629 13.5 3 11.4853 3 9C3 6.51472 5.68629 4.5 9 4.5C11.3 4.5 13.3 5.47 14.3 6.9"),
            StrokeSpec("M14.7 4.2V7.2H11.7")
        )
    }

    val MoveAll: ImageVector by lazy {
        buildStrokeIcon(
            name = "MoveAll",
            size = 18f,
            strokeWidth = 1.45f,
            StrokeSpec("M9 2.25V15.75M2.25 9H15.75"),
            StrokeSpec("M6.75 4.5L9 2.25L11.25 4.5M6.75 13.5L9 15.75L11.25 13.5M4.5 6.75L2.25 9L4.5 11.25M13.5 6.75L15.75 9L13.5 11.25")
        )
    }
}
