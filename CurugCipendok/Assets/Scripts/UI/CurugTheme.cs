using UnityEngine;

/// <summary>
/// Centralized Biophilic Nature Design Tokens untuk Curug Cipendok AR.
/// Selaras 100% dengan koleksi Figma Variables "Curug Tokens" (WCAG 2.2 AA/AAA terverifikasi).
/// </summary>
[CreateAssetMenu(fileName = "CurugTheme", menuName = "Curug AR/Design Theme")]
public class CurugTheme : ScriptableObject
{
    [Header("Surface & Neutral Colors (Highland Mist & Wet Basalt)")]
    public Color highlandMist = new Color(0.953f, 0.961f, 0.949f, 1f);      // #F3F5F2
    public Color pureCloud = new Color(1f, 1f, 1f, 1f);                     // #FFFFFF
    public Color softNeutral = new Color(0.902f, 0.925f, 0.910f, 1f);       // #E6ECE8
    public Color basaltForest = new Color(0.086f, 0.125f, 0.102f, 1f);      // #16201A
    public Color basaltSurface = new Color(0.114f, 0.169f, 0.137f, 0.92f);  // #1D2B23 @ 92%
    public Color basaltCard = new Color(0.133f, 0.196f, 0.161f, 1f);        // #223229
    public Color glassSheetDark = new Color(0.086f, 0.125f, 0.102f, 0.90f); // #16201A @ 90%
    public Color glassChipFill = new Color(1f, 1f, 1f, 0.09f);
    public Color glassChipBorder = new Color(1f, 1f, 1f, 0.16f);

    [Header("Focal Accent & Telemetry Colors")]
    public Color fernLime = new Color(0.557f, 0.922f, 0.396f, 1f);          // #8EEB65
    public Color fernInkDark = new Color(0.067f, 0.118f, 0.082f, 1f);       // #111E15 (11.65:1 on FernLime)
    public Color fernSubDark = new Color(0.106f, 0.200f, 0.133f, 1f);       // #1B3322 (9.22:1 on FernLime)
    public Color curugTealLight = new Color(0.059f, 0.463f, 0.431f, 1f);    // #0F766E (5.47:1 on White)
    public Color curugTealDark = new Color(0.310f, 0.820f, 0.773f, 1f);     // #4FD1C5 (8.97:1 on Basalt)

    [Header("Typography Ink Colors")]
    public Color inkPrimary = new Color(0.078f, 0.114f, 0.094f, 1f);        // #141D18 (15.72:1 on Mist)
    public Color inkSecondary = new Color(0.278f, 0.341f, 0.306f, 1f);      // #47574E (6.99:1 on Mist)
    public Color inkMuted = new Color(0.333f, 0.400f, 0.361f, 1f);          // #55665C (6.10:1 on White)
    public Color darkTextPrimary = new Color(0.953f, 0.965f, 0.953f, 1f);   // #F3F6F3 (15.36:1 on Basalt)
    public Color darkTextSecondary = new Color(0.710f, 0.769f, 0.729f, 1f); // #B5C4BA (9.21:1 on Basalt)
    public Color borderLight = new Color(0.882f, 0.910f, 0.890f, 1f);       // #E1E8E3

    [Header("Semantic Warning / Offline Colors")]
    public Color warnSurface = new Color(0.996f, 0.953f, 0.780f, 1f);       // #FEF3C7
    public Color warnInk = new Color(0.573f, 0.251f, 0.055f, 1f);           // #92400E (6.37:1 on #FEF3C7)
    public Color warnIcon = new Color(0.706f, 0.325f, 0.035f, 1f);          // #B45309 (4.51:1 on #FEF3C7)

    [Header("8pt Rhythm, Touch Ergonomics & Motion")]
    public float minTouchTarget = 48f;
    public float spaceXs = 4f;
    public float spaceSm = 8f;
    public float spaceMd = 12f;
    public float spaceLg = 16f;
    public float spaceXl = 20f;
    public float animFast = 0.18f;
    public float animDuration = 0.24f;

    public static CurugTheme CreateRuntimeDefault()
    {
        return CreateInstance<CurugTheme>();
    }
}
