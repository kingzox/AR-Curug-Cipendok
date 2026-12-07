using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Screen 03: Skala 0.6 M & Iklim Mikro (03A-03G).
/// Menyediakan:
/// - Area jendela 3D transparan dengan drag 1 jari untuk orbit 360 derajat secara nyata
/// - Vertical Scale Ruler interaktif (Slider vertikal 0.15 M - 2.4 M + tombol cepat preset + sliding ScaleBadge)
/// - Kartu gelap Iklim Mikro dengan matriks 44 titik kabut/air organik yang bereaksi dinamis pada fxScale
/// - Tombol stepper - dan + (48x48dp) terhubung nyata ke CurugWaterFX.SetFxScale
/// </summary>
public class ScaleMicroclimateScreen : MonoBehaviour
{
    private CurugUIController controller;
    private CurugTheme theme;
    private CurugSpriteLibrary sprites;
    private CurugAppState appState;

    private GameObject rootView;
    private CanvasGroup rootCanvasGroup;

    // Header
    private TMP_Text headerSubtitle;
    private TMP_Text headerScalePillText;

    // 3D Orbit window badges
    private Image orbitBadgeBg;
    private TMP_Text orbitBadgeText;
    private GameObject orbitRingVisual;

    // Vertical Scale Ruler
    private Slider verticalRulerSlider;
    private RectTransform floatingScaleBadge;
    private TMP_Text floatingScaleText;
    private RectTransform thumbHandleRect;
    private bool suppressSliderCallback;

    // Microclimate card & 44-dot matrix
    private TMP_Text humidityPercentText;
    private TMP_Text rainRateText;
    private TMP_Text weatherSrcText;
    private TMP_Text fxScaleLabelText;
    private Image[] dropletDots;

    public void Build(CurugUIController ctrl, Transform parent, CurugTheme th, CurugSpriteLibrary sp, CurugAppState state)
    {
        controller = ctrl;
        theme = th;
        sprites = sp;
        appState = state;

        // Subtle framed studio layout leaving a crystal-clear transparent viewport window over the live 3D Curug
        RectTransform root = CurugUIFactory.CreateRect("Screen03_ScaleMicroclimate", parent);
        CurugUIFactory.StretchFill(root);
        rootView = root.gameObject;
        rootCanvasGroup = CurugUIFactory.AttachSubCanvas(rootView);

        // Top opaque header bar backdrop
        Image topPanel = CurugUIFactory.CreatePanel("TopBackdrop", root, null, new Color(0.953f, 0.961f, 0.949f, 0.94f), sliced: false, raycast: false);
        topPanel.rectTransform.anchorMin = new Vector2(0f, 1f);
        topPanel.rectTransform.anchorMax = new Vector2(1f, 1f);
        topPanel.rectTransform.pivot = new Vector2(0.5f, 1f);
        topPanel.rectTransform.sizeDelta = new Vector2(0f, 126f);

        RectTransform safe = CurugUIFactory.CreateRect("SafeArea", root);
        CurugUIFactory.StretchFill(safe);
        safe.gameObject.AddComponent<SafeAreaContainer>();

        BuildTopBar(safe);
        BuildMiddleSplitSection(safe);
        BuildMicroclimateMatrixCard(safe);

        rootView.SetActive(false);
    }

    public void SetVisible(bool visible, CurugUIAnimator animator = null, bool instant = false)
    {
        if (animator != null && rootCanvasGroup != null)
            animator.TransitionScreen(rootCanvasGroup, visible, theme != null ? theme.animFast : 0.18f, instant);
        else if (rootView != null)
            rootView.SetActive(visible);
    }

    public void Refresh(WeatherManager wm, CurugTimeOfDay tod, ARPlacementController ar, float fxScale)
    {
        float widthM = ar != null ? ar.CurrentWidthMeters : 0.6f;
        float yaw = ar != null ? ar.CurrentYawDegrees : 0f;
        float rh = wm != null ? wm.currentHumidity : 99f;
        float rain = wm != null ? wm.currentRainMmPerHour : 0.2f;
        string src = wm != null ? wm.activeSource : "Open-Meteo Live";
        string timeStr = tod != null ? $"{tod.CurrentPeriod} · {tod.FormattedWibTime}" : "Siang · 12:30 WIB";

        string scaleStr = $"{widthM:F1} M";
        if (widthM < 0.25f) scaleStr = $"{widthM:F2} M";

        if (headerScalePillText != null) headerScalePillText.text = scaleStr;
        if (floatingScaleText != null) floatingScaleText.text = scaleStr;

        if (headerSubtitle != null)
        {
            if (appState != null && appState.Orbit360HighlightActive)
                headerSubtitle.text = $"Orbit 360 aktif · Sudut {yaw:F0}°";
            else
                headerSubtitle.text = "Geser ruler skala atau putar preview 360°";
        }

        // Sync vertical ruler handle & badge position cleanly
        float norm = ARPlacementController.WidthToNormalized(widthM);
        if (verticalRulerSlider != null)
        {
            suppressSliderCallback = true;
            verticalRulerSlider.value = norm;
            suppressSliderCallback = false;
        }
        UpdateRulerVisualPosition(norm);

        // Orbit badge
        bool orbiting = appState != null && appState.Orbit360HighlightActive;
        if (orbitRingVisual != null) orbitRingVisual.SetActive(orbiting);
        if (orbitBadgeBg != null && orbitBadgeText != null)
        {
            orbitBadgeBg.color = orbiting ? theme.fernLime : theme.basaltSurface;
            orbitBadgeText.color = orbiting ? theme.fernInkDark : theme.darkTextPrimary;
            orbitBadgeText.text = orbiting ? $"Orbit {yaw:F0}° · Reset 0°" : $"{timeStr} · 360°";
        }

        // Microclimate metrics & dynamic 44-dot matrix density
        float displayRh = Mathf.Clamp(rh * Mathf.Lerp(0.68f, 1.05f, Mathf.InverseLerp(0.6f, 2.4f, fxScale)), 40f, 100f);
        if (humidityPercentText != null) humidityPercentText.text = $"{displayRh:F0}%";
        if (rainRateText != null) rainRateText.text = $"{rain:F1} mm/jam";
        if (weatherSrcText != null) weatherSrcText.text = src;
        if (fxScaleLabelText != null) fxScaleLabelText.text = $"fxScale · {fxScale:F2}x";

        UpdateDropletDotMatrix(fxScale);
    }

    private void BuildTopBar(Transform safe)
    {
        RectTransform bar = CurugUIFactory.CreateRect("TopBar", safe);
        bar.anchorMin = new Vector2(0f, 1f);
        bar.anchorMax = new Vector2(1f, 1f);
        bar.pivot = new Vector2(0.5f, 1f);
        bar.offsetMin = new Vector2(16f, -64f);
        bar.offsetMax = new Vector2(-16f, -10f);
        CurugUIFactory.AddHLayout(bar.gameObject, 12f, 0, 0, 0, 0, TextAnchor.MiddleLeft, true, true, false, false);

        CurugUIFactory.CreateCircleIconButton("BackBtnLight", bar, sprites, sprites.iconBack, theme.softNeutral, theme.inkPrimary, 48f, () => appState.GoBack(), iconSize: 20f);

        RectTransform tCol = CurugUIFactory.CreateRect("Titles", bar);
        tCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        CurugUIFactory.AddVLayout(tCol.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        CurugUIFactory.CreateText("T", tCol, "Skala & Iklim", 18f, theme.inkPrimary, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 23f;
        headerSubtitle = CurugUIFactory.CreateText("S", tCol, "Geser ruler skala atau putar preview 360°", 11.5f, theme.inkSecondary, sprites.GetSans());
        headerSubtitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

        // Top-right clickable scale preset cycler pill (0.3 M -> 0.6 M -> 1.2 M -> 2.4 M)
        Image pill = CurugUIFactory.CreatePanel("ScaleHeaderPill", bar, sprites.rounded16, theme.pureCloud, sliced: true, raycast: true);
        CurugUIFactory.AddBorderOverlay(pill.transform, sprites.outline16, theme.borderLight);
        LayoutElement le = pill.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 76f;
        le.preferredHeight = 42f;
        headerScalePillText = CurugUIFactory.CreateText("Val", pill.transform, "0.6 M", 13f, theme.inkPrimary, sprites.GetMono(semiBold: true), TextAlignmentOptions.Center);
        CurugUIFactory.StretchFill(headerScalePillText.rectTransform);
        Button pBtn = pill.gameObject.AddComponent<Button>();
        pBtn.targetGraphic = pill;
        CurugUIFactory.ConfigureButtonColors(pBtn);
        pBtn.onClick.AddListener(() => controller.CycleScalePreset());
    }

    private void BuildMiddleSplitSection(Transform safe)
    {
        RectTransform mid = CurugUIFactory.CreateRect("MiddleSplit", safe);
        mid.anchorMin = new Vector2(0f, 0f);
        mid.anchorMax = new Vector2(1f, 1f);
        mid.offsetMin = new Vector2(16f, 320f);
        mid.offsetMax = new Vector2(-16f, -76f);

        // LEFT: Interactive 360 Orbit Gesture Zone directly over the live 3D waterfall
        Image orbitZone = CurugUIFactory.CreatePanel("OrbitDragWindow", mid, sprites.outline24, new Color(1f, 1f, 1f, 0.25f), sliced: true, raycast: true);
        orbitZone.rectTransform.anchorMin = new Vector2(0f, 0f);
        orbitZone.rectTransform.anchorMax = new Vector2(1f, 1f);
        orbitZone.rectTransform.offsetMin = Vector2.zero;
        orbitZone.rectTransform.offsetMax = new Vector2(-100f, 0f);

        OrbitDragCatcher drag = orbitZone.gameObject.AddComponent<OrbitDragCatcher>();
        drag.onDragDeltaX = (dx) =>
        {
            appState.SetOrbitHighlight(true);
            controller.OrbitDiorama(dx * 0.45f);
        };

        Image ring = CurugUIFactory.CreatePanel("OrbitRingVisual", orbitZone.transform, sprites.circleOutline, theme.fernLime, sliced: false);
        ring.rectTransform.sizeDelta = new Vector2(128f, 52f);
        orbitRingVisual = ring.gameObject;
        orbitRingVisual.SetActive(false);

        orbitBadgeBg = CurugUIFactory.CreatePanel("TimeOrbitBadge", orbitZone.transform, sprites.rounded16, theme.basaltSurface, sliced: true, raycast: true);
        orbitBadgeBg.rectTransform.anchorMin = new Vector2(0f, 0f);
        orbitBadgeBg.rectTransform.anchorMax = new Vector2(0f, 0f);
        orbitBadgeBg.rectTransform.pivot = new Vector2(0f, 0f);
        orbitBadgeBg.rectTransform.anchoredPosition = new Vector2(12f, 12f);
        orbitBadgeBg.rectTransform.sizeDelta = new Vector2(182f, 32f);
        orbitBadgeText = CurugUIFactory.CreateText("Txt", orbitBadgeBg.transform, "Siang · 12:30 WIB · 360°", 11f, theme.darkTextPrimary, sprites.GetMono(medium: true), TextAlignmentOptions.Center);
        CurugUIFactory.StretchFill(orbitBadgeText.rectTransform, 8f, 0f, 8f, 0f);
        orbitBadgeBg.gameObject.AddComponent<Button>().onClick.AddListener(() =>
        {
            if (appState.Orbit360HighlightActive)
            {
                controller.ResetDioramaOrbit();
                appState.SetOrbitHighlight(false);
            }
            else
            {
                appState.SetOrbitHighlight(true);
                controller.OrbitDiorama(45f);
            }
        });

        // RIGHT: Vertical Physical Scale Ruler (0.15 M to 2.4 M)
        Image ruler = CurugUIFactory.CreatePanel("VerticalScaleRuler", mid, sprites.rounded24, new Color(1f, 1f, 1f, 0.94f), sliced: true, raycast: true);
        CurugUIFactory.AddBorderOverlay(ruler.transform, sprites.outline24, theme.borderLight);
        RectTransform rrt = ruler.rectTransform;
        rrt.anchorMin = new Vector2(1f, 0f);
        rrt.anchorMax = new Vector2(1f, 1f);
        rrt.pivot = new Vector2(1f, 0.5f);
        rrt.sizeDelta = new Vector2(88f, 0f);
        rrt.anchoredPosition = Vector2.zero;

        // max 2.4 M label top
        TMP_Text maxL = CurugUIFactory.CreateText("MaxLbl", ruler.transform, "max\n2.4 M", 11f, theme.inkSecondary, sprites.GetMono(medium: true), TextAlignmentOptions.TopLeft, wrap: true);
        maxL.rectTransform.anchorMin = new Vector2(0f, 1f);
        maxL.rectTransform.anchorMax = new Vector2(1f, 1f);
        maxL.rectTransform.pivot = new Vector2(0.5f, 1f);
        maxL.rectTransform.offsetMin = new Vector2(12f, -44f);
        maxL.rectTransform.offsetMax = new Vector2(-10f, -10f);

        // Tick marks along right edge
        RectTransform ticksBox = CurugUIFactory.CreateRect("Ticks", ruler.transform);
        ticksBox.anchorMin = new Vector2(0f, 0f);
        ticksBox.anchorMax = new Vector2(1f, 1f);
        ticksBox.offsetMin = new Vector2(0f, 52f);
        ticksBox.offsetMax = new Vector2(0f, -52f);
        for (int i = 0; i <= 12; i++)
        {
            float t = i / 12f;
            bool major = (i % 4 == 0);
            Image tick = CurugUIFactory.CreatePanel($"Tick_{i}", ticksBox, null, major ? theme.inkSecondary : new Color(0.55f, 0.62f, 0.58f, 0.55f), sliced: false);
            tick.rectTransform.anchorMin = new Vector2(1f, t);
            tick.rectTransform.anchorMax = new Vector2(1f, t);
            tick.rectTransform.pivot = new Vector2(1f, 0.5f);
            tick.rectTransform.anchoredPosition = new Vector2(-12f, 0f);
            tick.rectTransform.sizeDelta = new Vector2(major ? 22f : 12f, 2f);
        }

        // min 0.15 M label bottom
        TMP_Text minL = CurugUIFactory.CreateText("MinLbl", ruler.transform, "0.15 M\nmin", 11f, theme.inkSecondary, sprites.GetMono(medium: true), TextAlignmentOptions.BottomLeft, wrap: true);
        minL.rectTransform.anchorMin = new Vector2(0f, 0f);
        minL.rectTransform.anchorMax = new Vector2(1f, 0f);
        minL.rectTransform.pivot = new Vector2(0.5f, 0f);
        minL.rectTransform.offsetMin = new Vector2(12f, 10f);
        minL.rectTransform.offsetMax = new Vector2(-10f, 44f);

        // Actual Unity Vertical Slider covering the tick range for smooth touch dragging!
        RectTransform sliderGo = CurugUIFactory.CreateRect("RulerSlider", ruler.transform);
        sliderGo.anchorMin = new Vector2(0f, 0f);
        sliderGo.anchorMax = new Vector2(1f, 1f);
        sliderGo.offsetMin = new Vector2(0f, 48f);
        sliderGo.offsetMax = new Vector2(0f, -48f);
        Image sliderHit = sliderGo.gameObject.AddComponent<Image>();
        sliderHit.color = Color.clear;
        sliderHit.raycastTarget = true;

        RectTransform handleArea = CurugUIFactory.CreateRect("HandleArea", sliderGo);
        CurugUIFactory.StretchFill(handleArea);

        // Thumb Grip (RulerThumbHandle) on right edge
        Image thumb = CurugUIFactory.CreatePanel("RulerThumbHandle", handleArea, sprites.rounded16, theme.pureCloud, sliced: true, raycast: true);
        CurugUIFactory.AddBorderOverlay(thumb.transform, sprites.outline16, theme.fernLime);
        thumb.rectTransform.sizeDelta = new Vector2(30f, 52f);
        thumb.rectTransform.anchorMin = new Vector2(1f, 0.5f);
        thumb.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        thumb.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        thumb.rectTransform.anchoredPosition = new Vector2(-4f, 0f);
        thumbHandleRect = thumb.rectTransform;

        for (int d = -1; d <= 1; d++)
        {
            Image dot = CurugUIFactory.CreatePanel($"GripDot_{d}", thumb.transform, sprites.circle, theme.inkPrimary, sliced: false);
            dot.rectTransform.sizeDelta = new Vector2(4f, 4f);
            dot.rectTransform.anchoredPosition = new Vector2(0f, d * 8f);
        }

        // Floating Fern Lime ScaleBadge attached to handle
        Image badge = CurugUIFactory.CreatePanel("ScaleBadge", thumb.transform, sprites.rounded16, theme.fernLime, sliced: true, raycast: false);
        badge.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        badge.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        badge.rectTransform.pivot = new Vector2(1f, 0.5f);
        badge.rectTransform.sizeDelta = new Vector2(76f, 34f);
        badge.rectTransform.anchoredPosition = new Vector2(-46f, 0f);
        floatingScaleBadge = badge.rectTransform;
        floatingScaleText = CurugUIFactory.CreateText("ScaleValue", badge.transform, "0.6 M", 13.5f, theme.fernInkDark, sprites.GetMono(semiBold: true), TextAlignmentOptions.Center);
        CurugUIFactory.StretchFill(floatingScaleText.rectTransform);

        verticalRulerSlider = sliderGo.gameObject.AddComponent<Slider>();
        verticalRulerSlider.direction = Slider.Direction.BottomToTop;
        verticalRulerSlider.minValue = 0f;
        verticalRulerSlider.maxValue = 1f;
        verticalRulerSlider.handleRect = thumbHandleRect;
        verticalRulerSlider.targetGraphic = thumb;
        verticalRulerSlider.onValueChanged.AddListener((v) =>
        {
            if (suppressSliderCallback) return;
            float meters = ARPlacementController.NormalizedToWidth(v);
            controller.SetDioramaScaleMeters(meters);
        });
    }

    private void UpdateRulerVisualPosition(float norm)
    {
        if (thumbHandleRect == null) return;
        thumbHandleRect.anchorMin = new Vector2(1f, norm);
        thumbHandleRect.anchorMax = new Vector2(1f, norm);
        thumbHandleRect.anchoredPosition = new Vector2(-4f, 0f);
    }

    private void BuildMicroclimateMatrixCard(Transform safe)
    {
        Image card = CurugUIFactory.CreatePanel("MicroClimateMatrixCard", safe, sprites.rounded28, theme.basaltForest, sliced: true, raycast: true);
        RectTransform crt = card.rectTransform;
        crt.anchorMin = new Vector2(0f, 0f);
        crt.anchorMax = new Vector2(1f, 0f);
        crt.pivot = new Vector2(0.5f, 0f);
        crt.offsetMin = new Vector2(16f, 12f);
        crt.offsetMax = new Vector2(-16f, 306f);

        CurugUIFactory.AddVLayout(card.gameObject, 12f, 20, 20, 18, 18, true, true, true, false);

        // Top Row: 99% Kelembapan | 0.2 mm/jam Open-Meteo Live
        RectTransform topRow = CurugUIFactory.CreateRect("TopRow", card.transform);
        topRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
        CurugUIFactory.AddHLayout(topRow.gameObject, 8f, 0, 0, 0, 0, TextAnchor.LowerLeft, true, true, false, false);

        humidityPercentText = CurugUIFactory.CreateText("HumidityVal", topRow, "99%", 34f, theme.darkTextPrimary, sprites.GetMono(semiBold: true), TextAlignmentOptions.BottomLeft);
        humidityPercentText.gameObject.AddComponent<LayoutElement>().preferredWidth = 94f;
        TMP_Text hLbl = CurugUIFactory.CreateText("HumidityLbl", topRow, "Kelembapan", 13f, theme.darkTextSecondary, sprites.GetSans(), TextAlignmentOptions.BottomLeft);
        hLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        // Right clickable Open-Meteo telemetry -> Sync
        Image omBox = CurugUIFactory.CreatePanel("OpenMeteoBadge", topRow, null, Color.clear, sliced: false, raycast: true);
        omBox.gameObject.AddComponent<LayoutElement>().preferredWidth = 112f;
        CurugUIFactory.AddVLayout(omBox.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        rainRateText = CurugUIFactory.CreateText("Rate", omBox.transform, "0.2 mm/jam", 13f, theme.curugTealDark, sprites.GetMono(semiBold: true), TextAlignmentOptions.MidlineRight);
        rainRateText.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;
        weatherSrcText = CurugUIFactory.CreateText("Src", omBox.transform, "Open-Meteo Live", 10.5f, theme.darkTextSecondary, sprites.GetSans(), TextAlignmentOptions.MidlineRight);
        weatherSrcText.gameObject.AddComponent<LayoutElement>().preferredHeight = 14f;
        omBox.gameObject.AddComponent<Button>().onClick.AddListener(() => controller.StartSatelliteSync());

        // Center: 44-dot Organic Moisture Matrix (4 rows x 11 cols, clickable to cycle fxScale)
        Image gridPanel = CurugUIFactory.CreatePanel("DropletDotMatrix", card.transform, null, Color.clear, sliced: false, raycast: true);
        gridPanel.gameObject.AddComponent<LayoutElement>().preferredHeight = 122f;
        gridPanel.gameObject.AddComponent<Button>().onClick.AddListener(() => controller.CycleFxScalePreset());

        dropletDots = new Image[44];
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 11; col++)
            {
                int idx = row * 11 + col;
                float u = (col + 0.5f) / 11f;
                float v = (row + 0.5f) / 4f + (col * 0.012f) - 0.05f;
                v = Mathf.Clamp(v, 0.10f, 0.90f);
                float baseDia = Mathf.Lerp(6f, 15f, (col / 10f) * 0.65f + ((idx * 37) % 10) / 28f);

                Color c = (idx % 3 == 0) ? theme.curugTealDark : ((idx % 3 == 1) ? theme.fernLime : new Color(0.84f, 0.92f, 0.87f, 0.85f));
                Image dot = CurugUIFactory.CreatePanel($"Dot_{idx}", gridPanel.transform, sprites.circle, c, sliced: false);
                dot.rectTransform.anchorMin = new Vector2(u, v);
                dot.rectTransform.anchorMax = new Vector2(u, v);
                dot.rectTransform.sizeDelta = new Vector2(baseDia, baseDia);
                dropletDots[idx] = dot;
            }
        }

        // Bottom Row: [ - ]   Kabut & Percikan / fxScale 1.60x   [ + ]
        RectTransform stepRow = CurugUIFactory.CreateRect("MistStepperRow", card.transform);
        stepRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
        CurugUIFactory.AddHLayout(stepRow.gameObject, 12f, 0, 0, 0, 0, TextAnchor.MiddleCenter, true, true, false, false);

        CurugUIFactory.CreateCircleIconButton("BtnMinus", stepRow, sprites, sprites.iconMinus, theme.fernLime, theme.fernInkDark, 48f, () => controller.AdjustFxScale(-0.30f), iconSize: 20f);

        RectTransform midTxt = CurugUIFactory.CreateRect("MidLabel", stepRow);
        midTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        CurugUIFactory.AddVLayout(midTxt.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        CurugUIFactory.CreateText("T", midTxt, "Kabut & Percikan", 14f, theme.darkTextPrimary, sprites.GetSans(semiBold: true), TextAlignmentOptions.Center).gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;
        fxScaleLabelText = CurugUIFactory.CreateText("FxVal", midTxt, "fxScale · 1.60x", 12f, theme.darkTextSecondary, sprites.GetMono(medium: true), TextAlignmentOptions.Center);
        fxScaleLabelText.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

        CurugUIFactory.CreateCircleIconButton("BtnPlus", stepRow, sprites, sprites.iconPlus, theme.fernLime, theme.fernInkDark, 48f, () => controller.AdjustFxScale(0.30f), iconSize: 20f);
    }

    private void UpdateDropletDotMatrix(float fxScale)
    {
        if (dropletDots == null) return;
        // Map fxScale (0.4 .. 3.0) to normalized mist density 0..1
        float density = Mathf.InverseLerp(0.4f, 2.5f, fxScale);
        int activeRows = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(1.5f, 4f, density)), 1, 4);

        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 11; col++)
            {
                int idx = row * 11 + col;
                Image dot = dropletDots[idx];
                if (dot == null) continue;
                bool active = row < activeRows;
                Color c = (idx % 3 == 0) ? theme.curugTealDark : ((idx % 3 == 1) ? theme.fernLime : theme.darkTextPrimary);
                c.a = active ? Mathf.Lerp(0.62f, 1.0f, density) : 0.16f;
                dot.color = c;
            }
        }
    }
}

/// <summary>
/// Menangkap gestur drag horizontal pada area preview 3D Screen 03 untuk memutar diorama 360 derajat.
/// </summary>
public class OrbitDragCatcher : MonoBehaviour, IDragHandler
{
    public System.Action<float> onDragDeltaX;

    public void OnDrag(PointerEventData eventData)
    {
        onDragDeltaX?.Invoke(-eventData.delta.x);
    }
}
