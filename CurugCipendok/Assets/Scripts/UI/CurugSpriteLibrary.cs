using TMPro;
using UnityEngine;

/// <summary>
/// Pustaka aset UI terserialisasi (9-sliced rounded sprites, 24 ikon vektor, dan TMP Font Assets
/// DM Sans + IBM Plex Mono) agar seluruh build Android tidak bergantung pada Resources.Load atau Shader.Find.
/// </summary>
[CreateAssetMenu(fileName = "CurugSpriteLibrary", menuName = "Curug AR/UI Sprite Library")]
public class CurugSpriteLibrary : ScriptableObject
{
    [Header("9-Sliced Surfaces & Shapes")]
    public Sprite rounded28;
    public Sprite rounded24;
    public Sprite rounded16;
    public Sprite rounded12;
    public Sprite outline28;
    public Sprite outline24;
    public Sprite outline16;
    public Sprite circle;
    public Sprite circleOutline;
    public Sprite topScrim;
    public Sprite heroPreviewSiang;

    [Header("24 Crisp Vector Icons (White-Tinted)")]
    public Sprite iconBack;
    public Sprite iconChevronRight;
    public Sprite iconChevronDown;
    public Sprite iconCheck;
    public Sprite iconClose;
    public Sprite iconPlus;
    public Sprite iconMinus;
    public Sprite iconMore;
    public Sprite iconHome;
    public Sprite iconCube;
    public Sprite iconRain;
    public Sprite iconStorm;
    public Sprite iconSun;
    public Sprite iconMoon;
    public Sprite iconSliders;
    public Sprite iconVolumeOn;
    public Sprite iconVolumeOff;
    public Sprite iconCamera;
    public Sprite iconRefresh;
    public Sprite iconWifiOff;
    public Sprite iconSatellite;
    public Sprite iconScan;
    public Sprite iconDroplet;
    public Sprite iconClock;

    [Header("Typography (DM Sans & IBM Plex Mono TMP Assets)")]
    public TMP_FontAsset dmSansRegular;
    public TMP_FontAsset dmSansMedium;
    public TMP_FontAsset dmSansSemiBold;
    public TMP_FontAsset dmSansBold;
    public TMP_FontAsset ibmPlexMonoRegular;
    public TMP_FontAsset ibmPlexMonoMedium;
    public TMP_FontAsset ibmPlexMonoSemiBold;

    public TMP_FontAsset GetSans(bool bold = false, bool semiBold = false, bool medium = false)
    {
        if (bold && dmSansBold != null) return dmSansBold;
        if (semiBold && dmSansSemiBold != null) return dmSansSemiBold;
        if (medium && dmSansMedium != null) return dmSansMedium;
        if (dmSansRegular != null) return dmSansRegular;
        return TMP_Settings.defaultFontAsset;
    }

    public TMP_FontAsset GetMono(bool semiBold = false, bool medium = false)
    {
        if (semiBold && ibmPlexMonoSemiBold != null) return ibmPlexMonoSemiBold;
        if (medium && ibmPlexMonoMedium != null) return ibmPlexMonoMedium;
        if (ibmPlexMonoRegular != null) return ibmPlexMonoRegular;
        return GetSans(semiBold: semiBold, medium: medium);
    }
}
