using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Screen 02: Kamera AR & Atmosfer (02A Default, 02B Audio Off, 02C Cerah, 02D Badai,
/// 02E Auto WIB, 02F-02I Time Pagi/Siang/Sore/Malam, 02J Marker Detected, 02K Marker Info).
/// Transparan penuh di atas kamera ARCore / diorama 3D dengan TopScrim dan Frosted Dark Glass Sheet.
/// </summary>
public class ARCameraAtmosphereScreen : MonoBehaviour
{
    private CurugUIController controller;
    private CurugTheme theme;
    private CurugSpriteLibrary sprites;
    private CurugAppState appState;

    private GameObject rootView;
    private CanvasGroup rootCanvasGroup;
    private WeatherSyncState lastSyncState = WeatherSyncState.Idle;

    // Top bar
    private Image liveDot;
    private TMP_Text liveStatusText;
    private Button confirmBtn;

    // Center viewfinder
    private GameObject reticleGroup;
    private Image[] reticleCorners;
    private GameObject detectedRing;
    private GameObject spatialPin;
    private Image hintPillBg;
    private TMP_Text hintPillText;

    // Bottom sheet modes
    private GameObject weatherTimeSheetContent;
    private GameObject markerDetectedContent;
    private GameObject markerInfoContent;

    // Weather/Time sheet dynamic references
    private TMP_Text sheetAudioSubtitle;
    private Image audioBtnBg;
    private Image audioBtnIcon;
    private TMP_Text weatherPillCap;
    private TMP_Text weatherPillVal;
    private Image weatherPillIcon;
    private TMP_Text timePillCap;
    private TMP_Text timePillVal;
    private Image timePillBorder;
    private TMP_Text helperText;

    private GameObject weatherChipRow;
    private Button chipCerah;
    private Button chipGerimis;
    private Button chipBadai;
    private Button chipAutoWib;

    private GameObject timeChipRow;
    private Button chipPagi;
    private Button chipSiang;
    private Button chipSore;
    private Button chipMalam;

    // Marker info live stat
    private TMP_Text infoFxStat;

    public void Build(CurugUIController ctrl, Transform parent, CurugTheme th, CurugSpriteLibrary sp, CurugAppState state)
    {
        controller = ctrl;
        theme = th;
        sprites = sp;
        appState = state;

        RectTransform root = CurugUIFactory.CreateRect("Screen02_ARCamera", parent);
        CurugUIFactory.StretchFill(root);
        rootView = root.gameObject;
        rootCanvasGroup = CurugUIFactory.AttachSubCanvas(rootView);

        // Top Scrim behind status bar & top controls (for crisp contrast over AR camera)
        Image scrim = CurugUIFactory.CreatePanel("TopScrim", root, sprites.topScrim, Color.white, sliced: false, raycast: false);
        RectTransform srt = scrim.rectTransform;
        srt.anchorMin = new Vector2(0f, 1f);
        srt.anchorMax = new Vector2(1f, 1f);
        srt.pivot = new Vector2(0.5f, 1f);
        srt.sizeDelta = new Vector2(0f, 150f);
        srt.anchoredPosition = Vector2.zero;

        // SafeArea container
        RectTransform safe = CurugUIFactory.CreateRect("SafeArea", root);
        CurugUIFactory.StretchFill(safe);
        safe.gameObject.AddComponent<SafeAreaContainer>();

        BuildTopBar(safe);
        BuildCenterViewfinder(safe);
        BuildBottomFrostedSheet(safe);

        rootView.SetActive(false);
    }

    public void SetVisible(bool visible, CurugUIAnimator animator = null, bool instant = false)
    {
        if (animator != null && rootCanvasGroup != null)
            animator.TransitionScreen(rootCanvasGroup, visible, theme != null ? theme.animFast : 0.18f, instant);
        else if (rootView != null)
            rootView.SetActive(visible);
    }

    public void Refresh(
        WeatherManager wm, CurugTimeOfDay tod, CurugWeatherVisuals visuals,
        ARPlacementController ar, float fxScale)
    {
        if (appState == null) return;
        ARSheetMode mode = appState.ActiveARSheetMode;

        // Switch sheet mode cleanly
        if (weatherTimeSheetContent != null)
            weatherTimeSheetContent.SetActive(mode == ARSheetMode.WeatherControl || mode == ARSheetMode.TimeControl);
        if (markerDetectedContent != null)
            markerDetectedContent.SetActive(mode == ARSheetMode.MarkerDetected);
        if (markerInfoContent != null)
            markerInfoContent.SetActive(mode == ARSheetMode.MarkerInfo);

        if (weatherChipRow != null) weatherChipRow.SetActive(mode == ARSheetMode.WeatherControl);
        if (timeChipRow != null) timeChipRow.SetActive(mode == ARSheetMode.TimeControl);
        if (detectedRing != null) detectedRing.SetActive(mode == ARSheetMode.MarkerDetected);
        if (spatialPin != null) spatialPin.SetActive(mode == ARSheetMode.MarkerInfo);

        // Read real telemetry
        WeatherState wState = wm != null ? wm.CurrentState : (visuals != null ? visuals.CurrentState : WeatherState.Gerimis);
        bool manualWeather = wm != null && wm.ManualOverride;
        float temp = wm != null ? wm.currentTemp : 21.9f;
        float rain = wm != null ? wm.currentRainMmPerHour : 0.2f;
        string wibTime = tod != null ? tod.FormattedWibTime : "12:30 WIB";
        TimeOfDayPeriod period = tod != null ? tod.CurrentPeriod : TimeOfDayPeriod.Siang;
        bool manualTime = tod != null && tod.ManualOverride;
        bool muted = visuals != null && visuals.AudioMuted;
        float widthM = ar != null ? ar.CurrentWidthMeters : 0.6f;

        // Top Live Status Pill (termasuk status inline Syncing / CachedOffline / OfflineNoCache)
        lastSyncState = wm != null ? wm.SyncState : WeatherSyncState.Idle;
        if (liveStatusText != null)
        {
            if (mode == ARSheetMode.MarkerDetected)
                liveStatusText.text = "ARCore · Bidang Terkunci";
            else if (mode == ARSheetMode.MarkerInfo)
                liveStatusText.text = "Info Spasial · Curug 92 m";
            else if (lastSyncState == WeatherSyncState.Syncing)
                liveStatusText.text = $"Sinkronisasi satelit... · {wibTime}";
            else if (lastSyncState == WeatherSyncState.CachedOffline)
                liveStatusText.text = $"Offline · Cache {temp:F1}°C · {wibTime}";
            else if (lastSyncState == WeatherSyncState.OfflineNoCache)
                liveStatusText.text = $"Offline · Mode Manual · {wibTime}";
            else if (!manualWeather && !manualTime)
                liveStatusText.text = $"Live · {temp:F1}°C · {wibTime}";
            else
                liveStatusText.text = $"Manual · {wState} · {wibTime}";
        }
        if (liveDot != null)
        {
            if (lastSyncState == WeatherSyncState.CachedOffline || lastSyncState == WeatherSyncState.OfflineNoCache)
                liveDot.color = theme.warnIcon;
            else if (lastSyncState == WeatherSyncState.Syncing)
                liveDot.color = theme.curugTealDark;
            else
                liveDot.color = (!manualWeather && !manualTime) ? theme.fernLime : theme.curugTealDark;
        }

        // Reticle tint & Hint pill
        Color cornerColor = mode == ARSheetMode.MarkerDetected ? theme.fernLime : new Color(1f, 1f, 1f, 0.85f);
        if (reticleCorners != null)
        {
            for (int i = 0; i < reticleCorners.Length; i++)
                if (reticleCorners[i] != null) reticleCorners[i].color = cornerColor;
        }
        if (hintPillBg != null && hintPillText != null)
        {
            if (mode == ARSheetMode.MarkerDetected)
            {
                hintPillBg.color = theme.fernLime;
                hintPillText.color = theme.fernInkDark;
                hintPillText.text = $"Bidang meja terdeteksi · Miniatur {widthM:F1} M siap";
            }
            else if (mode == ARSheetMode.MarkerInfo)
            {
                hintPillBg.color = theme.basaltSurface;
                hintPillText.color = theme.darkTextPrimary;
                hintPillText.text = "Hotspot aktif · Ketuk tombol di bawah untuk lanjut";
            }
            else
            {
                hintPillBg.color = theme.basaltSurface;
                hintPillText.color = theme.darkTextPrimary;
                hintPillText.text = $"Diorama terkunci · {widthM:F1} M · Cubit untuk zoom";
            }
        }

        // Audio toggle & subtitle
        if (sheetAudioSubtitle != null)
        {
            if (muted)
                sheetAudioSubtitle.text = "Audio alam dibisukan · Ketuk untuk aktifkan";
            else if (wState == WeatherState.Badai)
                sheetAudioSubtitle.text = "Audio hujan deras & guntur aktif · 700 mdpl";
            else if (period == TimeOfDayPeriod.Malam)
                sheetAudioSubtitle.text = "Audio jangkrik malam & curug aktif · 700 mdpl";
            else
                sheetAudioSubtitle.text = "Audio alam 5-layer aktif · 700 mdpl";
        }
        if (audioBtnBg != null) audioBtnBg.color = muted ? theme.basaltCard : new Color(1f, 1f, 1f, 0.14f);
        if (audioBtnIcon != null)
        {
            audioBtnIcon.sprite = muted ? sprites.iconVolumeOff : sprites.iconVolumeOn;
            audioBtnIcon.color = muted ? theme.darkTextSecondary : theme.darkTextPrimary;
        }

        // Weather Primary Pill
        if (weatherPillCap != null)
            weatherPillCap.text = manualWeather ? "Cuaca Manual · Simulasi" : $"Cuaca Satelit · {(wm != null ? wm.activeSource : "Open-Meteo")}";
        if (weatherPillVal != null)
            weatherPillVal.text = $"{wState} · {(wState == WeatherState.Cerah ? 0f : (wState == WeatherState.Badai ? Mathf.Max(rain, 8.4f) : Mathf.Max(rain, 0.2f))):F1} mm/jam";
        if (weatherPillIcon != null)
            weatherPillIcon.sprite = wState == WeatherState.Badai ? sprites.iconStorm : (wState == WeatherState.Gerimis ? sprites.iconRain : sprites.iconSun);

        // Time Glass Pill
        if (timePillCap != null)
            timePillCap.text = manualTime ? "Waktu Manual · Pilih Jam WIB" : "Waktu Lokal · WIB (UTC+7)";
        if (timePillVal != null)
            timePillVal.text = $"{period} · {wibTime}";
        if (timePillBorder != null)
            timePillBorder.color = mode == ARSheetMode.TimeControl ? theme.fernLime : theme.glassChipBorder;

        // Quick Weather Chips
        bool autoMode = !manualWeather && !manualTime;
        CurugUIFactory.StyleChip(chipCerah, !autoMode && wState == WeatherState.Cerah, theme);
        CurugUIFactory.StyleChip(chipGerimis, (!autoMode && wState == WeatherState.Gerimis) || (autoMode && wState == WeatherState.Gerimis), theme);
        CurugUIFactory.StyleChip(chipBadai, !autoMode && wState == WeatherState.Badai, theme);
        CurugUIFactory.StyleChip(chipAutoWib, autoMode, theme);

        // Quick Time Chips
        CurugUIFactory.StyleChip(chipPagi, period == TimeOfDayPeriod.Pagi, theme);
        CurugUIFactory.StyleChip(chipSiang, period == TimeOfDayPeriod.Siang, theme);
        CurugUIFactory.StyleChip(chipSore, period == TimeOfDayPeriod.Sore, theme);
        CurugUIFactory.StyleChip(chipMalam, period == TimeOfDayPeriod.Malam, theme);

        if (helperText != null)
        {
            helperText.text = mode == ARSheetMode.TimeControl
                ? "Ketuk kartu cuaca di atas untuk kembali ke kontrol cuaca"
                : "Ketuk kartu cuaca untuk simulasi penuh, atau kartu waktu untuk ganti WIB";
        }

        if (infoFxStat != null) infoFxStat.text = $"{fxScale:F2}x";
    }

    private void BuildTopBar(Transform safe)
    {
        RectTransform bar = CurugUIFactory.CreateRect("TopBar", safe);
        bar.anchorMin = new Vector2(0f, 1f);
        bar.anchorMax = new Vector2(1f, 1f);
        bar.pivot = new Vector2(0.5f, 1f);
        bar.offsetMin = new Vector2(16f, -64f);
        bar.offsetMax = new Vector2(-16f, -12f);

        CurugUIFactory.AddHLayout(bar.gameObject, 10f, 0, 0, 0, 0, TextAnchor.MiddleCenter, true, true, false, false);

        CurugUIFactory.CreateCircleIconButton("BtnARBack", bar, sprites, sprites.iconBack, theme.basaltSurface, theme.darkTextPrimary, 48f, () => appState.GoBack(), theme.glassChipBorder, 20f);

        // Center Live Status Pill (tap -> Satellite Sync)
        Image pill = CurugUIFactory.CreatePanel("LiveStatusPill", bar, sprites.rounded24, theme.basaltSurface, sliced: true, raycast: true);
        CurugUIFactory.AddBorderOverlay(pill.transform, sprites.outline24, theme.glassChipBorder);
        LayoutElement pLe = pill.gameObject.AddComponent<LayoutElement>();
        pLe.flexibleWidth = 1f;
        pLe.preferredHeight = 42f;
        CurugUIFactory.AddHLayout(pill.gameObject, 8f, 14, 14, 0, 0, TextAnchor.MiddleCenter, false, false, false, false);

        liveDot = CurugUIFactory.CreatePanel("Dot", pill.transform, sprites.circle, theme.fernLime, sliced: false);
        liveDot.rectTransform.sizeDelta = new Vector2(8f, 8f);
        LayoutElement dLe = liveDot.gameObject.AddComponent<LayoutElement>();
        dLe.preferredWidth = 8f; dLe.preferredHeight = 8f;

        liveStatusText = CurugUIFactory.CreateText("Status", pill.transform, "Live · 21.9°C · 12:30 WIB", 12f, theme.darkTextPrimary, sprites.GetMono(medium: true), TextAlignmentOptions.Center);
        liveStatusText.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        Button pillBtn = pill.gameObject.AddComponent<Button>();
        pillBtn.targetGraphic = pill;
        CurugUIFactory.ConfigureButtonColors(pillBtn);
        pillBtn.onClick.AddListener(() =>
        {
            if (lastSyncState == WeatherSyncState.CachedOffline || lastSyncState == WeatherSyncState.OfflineNoCache)
                appState.NavigateTo(CurugScreenId.OfflineCache);
            else
                controller.StartSatelliteSync();
        });

        // Right Accent Confirm Button
        confirmBtn = CurugUIFactory.CreateCircleIconButton("BtnARConfirm", bar, sprites, sprites.iconCheck, theme.fernLime, theme.fernInkDark, 48f, () =>
        {
            if (appState.ActiveARSheetMode == ARSheetMode.MarkerDetected || appState.ActiveARSheetMode == ARSheetMode.MarkerInfo)
                appState.NavigateTo(CurugScreenId.ScaleMicroclimate);
            else
            {
                controller.LockCurrentPlacement();
                appState.SetARSheetMode(ARSheetMode.MarkerDetected);
            }
        }, iconSize: 20f);
    }

    private void BuildCenterViewfinder(Transform safe)
    {
        RectTransform vf = CurugUIFactory.CreateRect("ARViewfinderZone", safe);
        vf.anchorMin = new Vector2(0.5f, 0.5f);
        vf.anchorMax = new Vector2(0.5f, 0.5f);
        vf.sizeDelta = new Vector2(268f, 240f);
        vf.anchoredPosition = new Vector2(0f, 118f);
        reticleGroup = vf.gameObject;

        // Clickable reticle hit area -> Marker Detected / Marker Info
        Image vfHit = vf.gameObject.AddComponent<Image>();
        vfHit.color = Color.clear;
        vfHit.raycastTarget = true;
        Button vfBtn = vf.gameObject.AddComponent<Button>();
        vfBtn.onClick.AddListener(() =>
        {
            if (appState.ActiveARSheetMode == ARSheetMode.MarkerDetected)
                appState.SetARSheetMode(ARSheetMode.MarkerInfo);
            else if (appState.ActiveARSheetMode == ARSheetMode.MarkerInfo)
                appState.SetARSheetMode(ARSheetMode.WeatherControl);
            else
                appState.SetARSheetMode(ARSheetMode.MarkerDetected);
        });

        // 4 subtle corner brackets
        reticleCorners = new Image[8];
        Vector2[] pos = { new Vector2(-120, 86), new Vector2(-120, 86), new Vector2(120, 86), new Vector2(120, 86), new Vector2(-120, -86), new Vector2(-120, -86), new Vector2(120, -86), new Vector2(120, -86) };
        Vector2[] sizes = { new Vector2(28, 3), new Vector2(3, 28), new Vector2(28, 3), new Vector2(3, 28), new Vector2(28, 3), new Vector2(3, 28), new Vector2(28, 3), new Vector2(3, 28) };
        Vector2[] pivots = { new Vector2(0, 1), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 0) };
        for (int i = 0; i < 8; i++)
        {
            Image bar = CurugUIFactory.CreatePanel($"Corner_{i}", vf, null, new Color(1f, 1f, 1f, 0.85f), sliced: false);
            bar.rectTransform.pivot = pivots[i];
            bar.rectTransform.anchoredPosition = pos[i];
            bar.rectTransform.sizeDelta = sizes[i];
            reticleCorners[i] = bar;
        }

        // Subtle horizontal green scanline
        Image line = CurugUIFactory.CreatePanel("ScanLine", vf, null, new Color(0.557f, 0.922f, 0.396f, 0.45f), sliced: false);
        line.rectTransform.sizeDelta = new Vector2(240f, 1.5f);

        // Detected anchor ring (02J)
        Image ring = CurugUIFactory.CreatePanel("DetectedRing", vf, sprites.circleOutline, theme.fernLime, sliced: false);
        ring.rectTransform.sizeDelta = new Vector2(64f, 64f);
        Image dot = CurugUIFactory.CreatePanel("CenterDot", ring.transform, sprites.circle, theme.fernLime, sliced: false);
        dot.rectTransform.sizeDelta = new Vector2(12f, 12f);
        detectedRing = ring.gameObject;
        detectedRing.SetActive(false);

        // Spatial Callout Pin (02K)
        Image pin = CurugUIFactory.CreatePanel("SpatialCalloutPin", vf, sprites.rounded24, theme.basaltSurface, sliced: true, raycast: true);
        CurugUIFactory.AddBorderOverlay(pin.transform, sprites.outline24, theme.fernLime);
        pin.rectTransform.sizeDelta = new Vector2(204f, 40f);
        pin.rectTransform.anchoredPosition = new Vector2(0f, 34f);
        CurugUIFactory.AddHLayout(pin.gameObject, 8f, 14, 14, 0, 0, TextAnchor.MiddleCenter, false, false, false, false);
        Image pDot = CurugUIFactory.CreatePanel("PinDot", pin.transform, sprites.circle, theme.fernLime, sliced: false);
        pDot.rectTransform.sizeDelta = new Vector2(8f, 8f);
        pDot.gameObject.AddComponent<LayoutElement>().preferredWidth = 8f;
        CurugUIFactory.CreateText("PinTxt", pin.transform, "Tebing Curug · 92 m", 12f, theme.darkTextPrimary, sprites.GetMono(semiBold: true)).gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        pin.gameObject.AddComponent<Button>().onClick.AddListener(() => appState.NavigateTo(CurugScreenId.WaterfallDetail));
        spatialPin = pin.gameObject;
        spatialPin.SetActive(false);

        // Hint Pill below reticle -> Opens Scale & Microclimate (03)
        hintPillBg = CurugUIFactory.CreatePanel("ScaleHintPill", vf, sprites.rounded16, theme.basaltSurface, sliced: true, raycast: true);
        hintPillBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        hintPillBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        hintPillBg.rectTransform.pivot = new Vector2(0.5f, 0f);
        hintPillBg.rectTransform.sizeDelta = new Vector2(268f, 30f);
        hintPillBg.rectTransform.anchoredPosition = new Vector2(0f, -10f);
        hintPillText = CurugUIFactory.CreateText("HintText", hintPillBg.transform, "Diorama terkunci · 0.6 M · Cubit untuk zoom", 11f, theme.darkTextPrimary, sprites.GetMono(medium: true), TextAlignmentOptions.Center);
        CurugUIFactory.StretchFill(hintPillText.rectTransform, 10f, 0f, 10f, 0f);
        hintPillBg.gameObject.AddComponent<Button>().onClick.AddListener(() => appState.NavigateTo(CurugScreenId.ScaleMicroclimate));
    }

    private void BuildBottomFrostedSheet(Transform safe)
    {
        Image sheet = CurugUIFactory.CreatePanel("FrostedAtmosphereSheet", safe, sprites.rounded28, theme.glassSheetDark, sliced: true, raycast: true);
        CurugUIFactory.AddBorderOverlay(sheet.transform, sprites.outline28, theme.glassChipBorder);
        RectTransform srt = sheet.rectTransform;
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(1f, 0f);
        srt.pivot = new Vector2(0.5f, 0f);
        srt.offsetMin = new Vector2(16f, 12f);
        srt.offsetMax = new Vector2(-16f, 356f);

        BuildWeatherTimeSheet(sheet.transform);
        BuildMarkerDetectedSheet(sheet.transform);
        BuildMarkerInfoSheet(sheet.transform);
    }

    private void BuildWeatherTimeSheet(Transform parent)
    {
        RectTransform box = CurugUIFactory.CreateRect("WeatherTimeContent", parent);
        CurugUIFactory.StretchFill(box);
        CurugUIFactory.AddVLayout(box.gameObject, 12f, 20, 20, 18, 16, true, true, true, false);
        weatherTimeSheetContent = box.gameObject;

        // Title + Audio Mute Toggle
        RectTransform hdr = CurugUIFactory.CreateRect("Header", box);
        hdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
        CurugUIFactory.AddHLayout(hdr.gameObject, 10f, 0, 0, 0, 0, TextAnchor.MiddleLeft, true, true, false, false);

        RectTransform tCol = CurugUIFactory.CreateRect("Titles", hdr);
        tCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        CurugUIFactory.AddVLayout(tCol.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        CurugUIFactory.CreateText("Name", tCol, "Curug Cipendok", 19f, theme.darkTextPrimary, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
        sheetAudioSubtitle = CurugUIFactory.CreateText("Sub", tCol, "Audio alam 5-layer aktif · 700 mdpl", 12f, theme.darkTextSecondary, sprites.GetSans());
        sheetAudioSubtitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

        Button aBtn = CurugUIFactory.CreateCircleIconButton("AudioToggle", hdr, sprites, sprites.iconVolumeOn, new Color(1f, 1f, 1f, 0.14f), theme.darkTextPrimary, 46f, () => controller.ToggleAudioMute(), theme.glassChipBorder, 19f);
        audioBtnBg = aBtn.GetComponent<Image>();
        audioBtnIcon = aBtn.transform.Find("Icon")?.GetComponent<Image>();

        // StatusPill / WeatherPrimary (Fern Lime) -> opens Simulation (04) or returns to Weather chips
        Image wPill = CurugUIFactory.CreatePanel("PillWeather", box, sprites.rounded28, theme.fernLime, sliced: true, raycast: true);
        wPill.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
        CurugUIFactory.AddHLayout(wPill.gameObject, 12f, 10, 16, 10, 10, TextAnchor.MiddleLeft, true, true, false, false);

        Image wSlot = CurugUIFactory.CreatePanel("IconSlot", wPill.transform, sprites.circle, theme.pureCloud, sliced: false);
        LayoutElement wsLe = wSlot.gameObject.AddComponent<LayoutElement>();
        wsLe.preferredWidth = 44f; wsLe.preferredHeight = 44f;
        weatherPillIcon = CurugUIFactory.CreateIcon("Ic", wSlot.transform, sprites.iconRain, theme.fernInkDark, 20f);
        weatherPillIcon.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        weatherPillIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        RectTransform wTxt = CurugUIFactory.CreateRect("TextGroup", wPill.transform);
        wTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        CurugUIFactory.AddVLayout(wTxt.gameObject, 1f, 0, 0, 0, 0, true, true, true, false);
        weatherPillCap = CurugUIFactory.CreateText("Cap", wTxt, "Cuaca Satelit · Open-Meteo", 11.5f, theme.fernSubDark, sprites.GetSans(medium: true));
        weatherPillCap.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;
        weatherPillVal = CurugUIFactory.CreateText("Val", wTxt, "Gerimis · 0.2 mm/jam", 15f, theme.fernInkDark, sprites.GetSans(semiBold: true));
        weatherPillVal.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
        CurugUIFactory.CreateIcon("More", wPill.transform, sprites.iconMore, theme.fernInkDark, 18f);

        Button wpBtn = wPill.gameObject.AddComponent<Button>();
        wpBtn.targetGraphic = wPill;
        CurugUIFactory.ConfigureButtonColors(wpBtn);
        wpBtn.onClick.AddListener(() =>
        {
            if (appState.ActiveARSheetMode == ARSheetMode.TimeControl)
                appState.SetARSheetMode(ARSheetMode.WeatherControl);
            else
                appState.NavigateTo(CurugScreenId.NightSimulation);
        });

        // StatusPill / TimeGlass (Basalt Glass) -> switches to Time Selector chips (02F-02I)
        Image tPill = CurugUIFactory.CreatePanel("PillTime", box, sprites.rounded28, theme.basaltSurface, sliced: true, raycast: true);
        timePillBorder = CurugUIFactory.AddBorderOverlay(tPill.transform, sprites.outline28, theme.glassChipBorder);
        tPill.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
        CurugUIFactory.AddHLayout(tPill.gameObject, 12f, 10, 16, 10, 10, TextAnchor.MiddleLeft, true, true, false, false);

        Image tSlot = CurugUIFactory.CreatePanel("IconSlot", tPill.transform, sprites.circle, theme.pureCloud, sliced: false);
        LayoutElement tsLe = tSlot.gameObject.AddComponent<LayoutElement>();
        tsLe.preferredWidth = 44f; tsLe.preferredHeight = 44f;
        Image tIc = CurugUIFactory.CreateIcon("Ic", tSlot.transform, sprites.iconSun, theme.inkPrimary, 20f);
        tIc.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        tIc.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        RectTransform tTxt = CurugUIFactory.CreateRect("TextGroup", tPill.transform);
        tTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        CurugUIFactory.AddVLayout(tTxt.gameObject, 1f, 0, 0, 0, 0, true, true, true, false);
        timePillCap = CurugUIFactory.CreateText("Cap", tTxt, "Waktu Lokal · WIB (UTC+7)", 11.5f, theme.darkTextSecondary, sprites.GetSans(medium: true));
        timePillCap.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;
        timePillVal = CurugUIFactory.CreateText("Val", tTxt, "Siang · 12:30 WIB", 15f, theme.darkTextPrimary, sprites.GetSans(semiBold: true));
        timePillVal.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
        CurugUIFactory.CreateIcon("More", tPill.transform, sprites.iconMore, theme.darkTextSecondary, 18f);

        Button tpBtn = tPill.gameObject.AddComponent<Button>();
        tpBtn.targetGraphic = tPill;
        CurugUIFactory.ConfigureButtonColors(tpBtn);
        tpBtn.onClick.AddListener(() =>
        {
            if (appState.ActiveARSheetMode == ARSheetMode.TimeControl)
            {
                controller.ResumeAutoSatelliteAndWib();
                appState.SetARSheetMode(ARSheetMode.WeatherControl);
            }
            else
            {
                appState.SetARSheetMode(ARSheetMode.TimeControl);
            }
        });

        // Quick Weather Chips Row
        RectTransform wRow = CurugUIFactory.CreateRect("QuickWeatherRow", box);
        wRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
        CurugUIFactory.AddHLayout(wRow.gameObject, 6f, 0, 0, 0, 0, TextAnchor.MiddleCenter, true, true, true, false);
        chipCerah = CurugUIFactory.CreateChipButton("Chip_Cerah", wRow, sprites, "Cerah", sprites.GetSans(semiBold: true), 44f, () => controller.SetWeatherManually(WeatherState.Cerah));
        chipGerimis = CurugUIFactory.CreateChipButton("Chip_Gerimis", wRow, sprites, "Gerimis", sprites.GetSans(semiBold: true), 44f, () => controller.SetWeatherManually(WeatherState.Gerimis));
        chipBadai = CurugUIFactory.CreateChipButton("Chip_Badai", wRow, sprites, "Badai", sprites.GetSans(semiBold: true), 44f, () => controller.SetWeatherManually(WeatherState.Badai));
        chipAutoWib = CurugUIFactory.CreateChipButton("Chip_AutoWIB", wRow, sprites, "Auto WIB", sprites.GetSans(semiBold: true), 44f, () => controller.ResumeAutoSatelliteAndWib(), 12f);
        weatherChipRow = wRow.gameObject;

        // Quick Time Chips Row
        RectTransform tmRow = CurugUIFactory.CreateRect("QuickTimeRow", box);
        tmRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
        CurugUIFactory.AddHLayout(tmRow.gameObject, 6f, 0, 0, 0, 0, TextAnchor.MiddleCenter, true, true, true, false);
        chipPagi = CurugUIFactory.CreateChipButton("Chip_Pagi", tmRow, sprites, "Pagi", sprites.GetSans(semiBold: true), 44f, () => controller.SetTimeManually(TimeOfDayPeriod.Pagi));
        chipSiang = CurugUIFactory.CreateChipButton("Chip_Siang", tmRow, sprites, "Siang", sprites.GetSans(semiBold: true), 44f, () => controller.SetTimeManually(TimeOfDayPeriod.Siang));
        chipSore = CurugUIFactory.CreateChipButton("Chip_Sore", tmRow, sprites, "Sore", sprites.GetSans(semiBold: true), 44f, () => controller.SetTimeManually(TimeOfDayPeriod.Sore));
        chipMalam = CurugUIFactory.CreateChipButton("Chip_Malam", tmRow, sprites, "Malam", sprites.GetSans(semiBold: true), 44f, () => controller.SetTimeManually(TimeOfDayPeriod.Malam));
        timeChipRow = tmRow.gameObject;
        timeChipRow.SetActive(false);

        helperText = CurugUIFactory.CreateText("Helper", box, "Ketuk kartu cuaca untuk simulasi penuh, atau kartu waktu untuk ganti WIB", 11f, theme.darkTextSecondary, sprites.GetSans(), TextAlignmentOptions.Center);
        helperText.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;
    }

    private void BuildMarkerDetectedSheet(Transform parent)
    {
        RectTransform box = CurugUIFactory.CreateRect("MarkerDetectedContent", parent);
        CurugUIFactory.StretchFill(box);
        CurugUIFactory.AddVLayout(box.gameObject, 12f, 20, 20, 20, 20, true, true, true, false);
        markerDetectedContent = box.gameObject;

        RectTransform top = CurugUIFactory.CreateRect("Top", box);
        top.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
        CurugUIFactory.AddHLayout(top.gameObject, 10f, 0, 0, 0, 0, TextAnchor.MiddleLeft, true, true, false, false);
        RectTransform tc = CurugUIFactory.CreateRect("TC", top);
        tc.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        CurugUIFactory.AddVLayout(tc.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        CurugUIFactory.CreateText("T", tc, "Anchor AR Terkunci", 18f, theme.darkTextPrimary, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
        CurugUIFactory.CreateText("S", tc, "Bidang datar stabil · Skala awal 0.6 M", 12f, theme.darkTextSecondary, sprites.GetSans()).gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;
        CurugUIFactory.CreateCircleIconButton("BtnClose", top, sprites, sprites.iconClose, theme.basaltCard, theme.darkTextPrimary, 44f, () => appState.SetARSheetMode(ARSheetMode.WeatherControl), iconSize: 18f);

        CurugUIFactory.CreatePillButton("BtnMarkerInfo", box, sprites, "Lihat Info Spasial Curug Cipendok", theme.fernLime, theme.fernInkDark, sprites.GetSans(semiBold: true), 50f, () => appState.SetARSheetMode(ARSheetMode.MarkerInfo), fontSize: 14f);
        CurugUIFactory.CreatePillButton("BtnMarkerScale", box, sprites, "Sesuaikan Skala 0.6 M & Iklim Mikro", theme.basaltCard, theme.darkTextPrimary, sprites.GetSans(semiBold: true), 48f, () => appState.NavigateTo(CurugScreenId.ScaleMicroclimate), fontSize: 13f);

        RectTransform row = CurugUIFactory.CreateRect("Row", box);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
        CurugUIFactory.AddHLayout(row.gameObject, 8f, 0, 0, 0, 0, TextAnchor.MiddleCenter, true, true, true, false);
        CurugUIFactory.CreatePillButton("BtnRescan", row, sprites, "Pindai Ulang AR", theme.glassChipFill, theme.darkTextPrimary, sprites.GetSans(semiBold: true), 46f, () => controller.ResetAndRescanAR(), borderColor: theme.glassChipBorder, fontSize: 12.5f);
        CurugUIFactory.CreatePillButton("BtnAtm", row, sprites, "Kontrol Atmosfer", theme.glassChipFill, theme.darkTextPrimary, sprites.GetSans(semiBold: true), 46f, () => appState.SetARSheetMode(ARSheetMode.WeatherControl), borderColor: theme.glassChipBorder, fontSize: 12.5f);

        markerDetectedContent.SetActive(false);
    }

    private void BuildMarkerInfoSheet(Transform parent)
    {
        RectTransform box = CurugUIFactory.CreateRect("MarkerInfoContent", parent);
        CurugUIFactory.StretchFill(box);
        CurugUIFactory.AddVLayout(box.gameObject, 12f, 20, 20, 20, 20, true, true, true, false);
        markerInfoContent = box.gameObject;

        RectTransform top = CurugUIFactory.CreateRect("Top", box);
        top.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
        CurugUIFactory.AddHLayout(top.gameObject, 10f, 0, 0, 0, 0, TextAnchor.MiddleLeft, true, true, false, false);
        RectTransform tc = CurugUIFactory.CreateRect("TC", top);
        tc.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        CurugUIFactory.AddVLayout(tc.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        CurugUIFactory.CreateText("T", tc, "Info Ekosistem Curug", 18f, theme.darkTextPrimary, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
        CurugUIFactory.CreateText("S", tc, "Lereng Gunung Slamet · 700 mdpl", 12f, theme.darkTextSecondary, sprites.GetSans()).gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;
        CurugUIFactory.CreateCircleIconButton("BtnClose", top, sprites, sprites.iconClose, theme.basaltCard, theme.darkTextPrimary, 44f, () => appState.SetARSheetMode(ARSheetMode.WeatherControl), iconSize: 18f);

        CurugUIFactory.CreateText("Desc", box, "Aliran jatuh bebas 92 meter membentuk mikroklimat lembap 99% dengan kabut permanen dan audio spasial 5 lapis.", 13f, theme.darkTextSecondary, sprites.GetSans(), wrap: true).gameObject.AddComponent<LayoutElement>().preferredHeight = 42f;

        Image stats = CurugUIFactory.CreatePanel("Stats", box, sprites.rounded16, theme.basaltCard, sliced: true);
        stats.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;
        CurugUIFactory.AddHLayout(stats.gameObject, 8f, 14, 14, 8, 8, TextAnchor.MiddleCenter, true, true, true, false);
        AddStatCol(stats.transform, "92 m", "Tinggi", theme.fernLime);
        infoFxStat = AddStatCol(stats.transform, "1.60x", "Kabut FX", theme.curugTealDark);
        AddStatCol(stats.transform, "5-Layer", "Audio 3D", theme.darkTextPrimary);

        RectTransform row = CurugUIFactory.CreateRect("Row", box);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
        CurugUIFactory.AddHLayout(row.gameObject, 8f, 0, 0, 0, 0, TextAnchor.MiddleCenter, true, true, true, false);
        CurugUIFactory.CreatePillButton("BtnGoScale", row, sprites, "Skala 0.6 M", theme.fernLime, theme.fernInkDark, sprites.GetSans(semiBold: true), 48f, () => appState.NavigateTo(CurugScreenId.ScaleMicroclimate), fontSize: 13f);
        CurugUIFactory.CreatePillButton("BtnGoSim", row, sprites, "Simulasi Cuaca", theme.basaltCard, theme.darkTextPrimary, sprites.GetSans(semiBold: true), 48f, () => appState.NavigateTo(CurugScreenId.NightSimulation), fontSize: 13f);

        markerInfoContent.SetActive(false);
    }

    private TMP_Text AddStatCol(Transform parent, string val, string lbl, Color col)
    {
        RectTransform c = CurugUIFactory.CreateRect("Stat", parent);
        CurugUIFactory.AddVLayout(c.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        TMP_Text v = CurugUIFactory.CreateText("V", c, val, 14f, col, sprites.GetMono(semiBold: true), TextAlignmentOptions.Center);
        v.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;
        CurugUIFactory.CreateText("L", c, lbl, 11f, theme.darkTextSecondary, sprites.GetSans(), TextAlignmentOptions.Center).gameObject.AddComponent<LayoutElement>().preferredHeight = 15f;
        return v;
    }
}
