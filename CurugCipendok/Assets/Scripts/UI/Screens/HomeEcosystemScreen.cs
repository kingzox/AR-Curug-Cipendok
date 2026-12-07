using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Screen 01: Beranda Ekosistem (01A Default, 01B Weather Expanded, 01C Forest Expanded,
/// 01D Waterfall Detail, 01E Tab Kamera AR, 01F Tab Atmosfer, 01G Tab Skala) + Floating 4-Tab Nav Dock.
/// Seluruh angka cuaca, suhu, kelembapan, curah hujan, angin, dan sumber data terikat live ke WeatherManager.
/// </summary>
public class HomeEcosystemScreen : MonoBehaviour
{
    private CurugUIController controller;
    private CurugTheme theme;
    private CurugSpriteLibrary sprites;
    private CurugAppState appState;

    private GameObject rootView;
    private CanvasGroup rootCanvasGroup;
    private GameObject detailView;
    private CanvasGroup detailCanvasGroup;
    private RectTransform scrollContentRect;

    // Header
    private TMP_Text headerSubText;

    // Tab views inside main Home view
    private GameObject tabBerandaRoot;
    private GameObject tabARRoot;
    private GameObject tabAtmosferRoot;
    private GameObject tabSkalaRoot;

    // Tab Beranda dynamic fields
    private TMP_Text weatherTitleText;
    private TMP_Text weatherSubText;
    private Image weatherToggleIcon;
    private GameObject weatherExpandedBody;
    private TMP_Text expandedTempVal;
    private TMP_Text expandedRhVal;
    private TMP_Text expandedWindVal;
    private TMP_Text expandedWmoText;

    private Image forestToggleIcon;
    private GameObject forestExpandedBody;

    private TMP_Text metricTempVal;
    private TMP_Text metricRhVal;

    // Tab Atmosfer live fields
    private TMP_Text atmLiveHeader;
    private TMP_Text atmLiveTitle;
    private TMP_Text atmLiveSub;

    // Tab Skala live fields
    private TMP_Text skalaMicroTitle;

    // Detail View live fields
    private TMP_Text detailTempVal;
    private TMP_Text detailRhVal;

    // Bottom Floating Nav Dock
    private Button[] navButtons;
    private Image[] navBgs;
    private Image[] navIcons;
    private TMP_Text[] navLabels;
    private LayoutElement[] navLayouts;

    public void Build(CurugUIController ctrl, Transform parent, CurugTheme th, CurugSpriteLibrary sp, CurugAppState state)
    {
        controller = ctrl;
        theme = th;
        sprites = sp;
        appState = state;

        BuildMainHomeView(parent);
        BuildWaterfallDetailView(parent);
        RefreshLayoutState();
    }

    public void SetScreenVisible(CurugScreenId activeScreen, CurugUIAnimator animator = null, bool instant = false)
    {
        bool showHome = activeScreen == CurugScreenId.Home;
        bool showDetail = activeScreen == CurugScreenId.WaterfallDetail;
        float dur = theme != null ? theme.animFast : 0.18f;

        if (animator != null && rootCanvasGroup != null)
            animator.TransitionScreen(rootCanvasGroup, showHome, dur, instant);
        else if (rootView != null)
            rootView.SetActive(showHome);

        if (animator != null && detailCanvasGroup != null)
            animator.TransitionScreen(detailCanvasGroup, showDetail, dur, instant);
        else if (detailView != null)
            detailView.SetActive(showDetail);

        if (showHome) RefreshLayoutState();
    }

    public void RefreshLayoutState()
    {
        if (appState == null) return;
        HomeTabId tab = appState.ActiveHomeTab;

        if (tabBerandaRoot != null) tabBerandaRoot.SetActive(tab == HomeTabId.Beranda);
        if (tabARRoot != null) tabARRoot.SetActive(tab == HomeTabId.KameraAR);
        if (tabAtmosferRoot != null) tabAtmosferRoot.SetActive(tab == HomeTabId.Atmosfer);
        if (tabSkalaRoot != null) tabSkalaRoot.SetActive(tab == HomeTabId.Skala);

        if (weatherExpandedBody != null) weatherExpandedBody.SetActive(appState.WeatherCardExpanded);
        if (weatherToggleIcon != null)
            weatherToggleIcon.sprite = appState.WeatherCardExpanded ? sprites.iconChevronDown : sprites.iconChevronRight;

        if (forestExpandedBody != null) forestExpandedBody.SetActive(appState.ForestCardExpanded);
        if (forestToggleIcon != null)
            forestToggleIcon.sprite = appState.ForestCardExpanded ? sprites.iconClose : sprites.iconPlus;

        UpdateNavDockVisuals((int)tab);
        if (scrollContentRect != null && rootView != null && rootView.activeInHierarchy)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollContentRect);
        }
    }

    public void RefreshData(WeatherManager wm, CurugTimeOfDay tod, float fxScale)
    {
        string condShort = wm != null ? FormatShortWeather(wm.CurrentState) : "Gerimis Ringan";
        float temp = wm != null ? wm.currentTemp : 21.9f;
        float rh = wm != null ? wm.currentHumidity : 99f;
        float rain = wm != null ? wm.currentRainMmPerHour : 0.2f;
        float wind = wm != null ? wm.currentWindKmh : 6f;
        int wmo = wm != null ? wm.currentWeatherCode : 53;
        string src = wm != null && !string.IsNullOrEmpty(wm.activeSource) ? wm.activeSource : "Open-Meteo Live";
        string wibTime = tod != null ? tod.FormattedWibTime : "12:30 WIB";

        if (headerSubText != null) headerSubText.text = $"Banyumas, 700 mdpl · {src}";
        if (weatherTitleText != null) weatherTitleText.text = $"Cuaca Lokasi: {condShort}";
        if (weatherSubText != null)
            weatherSubText.text = $"{src} · {rain:F1} mm/jam · {(wm != null && wm.CurrentState == WeatherState.Badai ? "Waspada hujan lebat" : "Aman dikunjungi")}";

        if (expandedTempVal != null) expandedTempVal.text = $"{temp:F1}°C";
        if (expandedRhVal != null) expandedRhVal.text = $"{rh:F0}% RH";
        if (expandedWindVal != null) expandedWindVal.text = $"{wind:F0} km/j";
        if (expandedWmoText != null) expandedWmoText.text = $"WMO {wmo} · {condShort} · -7.3486, 109.1367";

        if (metricTempVal != null) metricTempVal.text = $"{temp:F1}°C";
        if (metricRhVal != null) metricRhVal.text = $"{rh:F0}%";

        if (atmLiveHeader != null) atmLiveHeader.text = $"{src} · -7.3486, 109.1367";
        if (atmLiveTitle != null) atmLiveTitle.text = $"{condShort} · {temp:F1}°C";
        if (atmLiveSub != null) atmLiveSub.text = $"Kelembapan {rh:F0}% · Curah {rain:F1} mm/jam · {wibTime}";

        if (skalaMicroTitle != null) skalaMicroTitle.text = $"{rh:F0}% Kelembapan · fxScale {fxScale:F2}x";

        if (detailTempVal != null) detailTempVal.text = $"{temp:F1}°C";
        if (detailRhVal != null) detailRhVal.text = $"{rh:F0}% RH";
    }

    private static string FormatShortWeather(WeatherState st)
    {
        switch (st)
        {
            case WeatherState.Badai: return "Hujan Badai";
            case WeatherState.Gerimis: return "Gerimis Ringan";
            default: return "Cerah Pegunungan";
        }
    }

    // ==================== MAIN HOME VIEW ====================

    private void BuildMainHomeView(Transform parent)
    {
        Image bg = CurugUIFactory.CreatePanel("Screen01_Home", parent, null, theme.highlandMist, sliced: false, raycast: true);
        CurugUIFactory.StretchFill(bg.rectTransform);
        rootView = bg.gameObject;
        rootCanvasGroup = CurugUIFactory.AttachSubCanvas(rootView);

        // Safe Area Wrapper
        RectTransform safe = CurugUIFactory.CreateRect("SafeArea", bg.transform);
        CurugUIFactory.StretchFill(safe);
        safe.gameObject.AddComponent<SafeAreaContainer>();

        // Scrollable Body (above Nav Dock)
        RectTransform scrollGo = CurugUIFactory.CreateRect("HomeScroll", safe);
        CurugUIFactory.StretchFill(scrollGo, 0f, 88f, 0f, 0f);
        ScrollRect sr = scrollGo.gameObject.AddComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Elastic;
        sr.scrollSensitivity = 28f;
        scrollGo.gameObject.AddComponent<RectMask2D>();

        RectTransform content = CurugUIFactory.CreateRect("Content", scrollGo);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        CurugUIFactory.AddVLayout(content.gameObject, 14f, 16, 16, 16, 20, true, true, true, false);
        ContentSizeFitter csf = content.gameObject.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.content = content;
        sr.viewport = scrollGo;
        scrollContentRect = content;

        // Brand Header (Droplet + Curug Cipendok + Banyumas 700 mdpl)
        BuildBrandHeader(content);

        // 4 Tab Content Containers
        tabBerandaRoot = BuildTabBeranda(content);
        tabARRoot = BuildTabARPreview(content);
        tabAtmosferRoot = BuildTabAtmosfer(content);
        tabSkalaRoot = BuildTabSkala(content);

        // Floating 4-Tab Nav Dock pinned bottom inside SafeArea
        BuildFloatingNavDock(safe);
    }

    private void BuildBrandHeader(Transform parent)
    {
        RectTransform hdr = CurugUIFactory.CreateRect("BrandHeader", parent);
        CurugUIFactory.AddVLayout(hdr.gameObject, 4f, 6, 6, 4, 4, true, true, true, false);

        CurugUIFactory.CreateIcon("DropletMark", hdr, sprites.iconDroplet, theme.curugTealLight, 22f);
        TMP_Text title = CurugUIFactory.CreateText("Title", hdr, "Curug Cipendok", 28f, theme.inkPrimary, sprites.GetSans(semiBold: true));
        title.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
        headerSubText = CurugUIFactory.CreateText("Subtitle", hdr, "Banyumas, 700 mdpl · Live Open-Meteo", 13f, theme.inkSecondary, sprites.GetSans());
        headerSubText.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;
    }

    private GameObject BuildTabBeranda(Transform parent)
    {
        RectTransform deck = CurugUIFactory.CreateRect("TabBeranda_StackedDeck", parent);
        CurugUIFactory.AddVLayout(deck.gameObject, 12f, 0, 0, 0, 0, true, true, true, false);

        // --- CARD 1: FERN LIME LIVE WEATHER (EXPANDABLE) ---
        Image c1 = CurugUIFactory.CreatePanel("CardLayer1_WeatherLive", deck, sprites.rounded28, theme.fernLime, sliced: true, raycast: true);
        CurugUIFactory.AddVLayout(c1.gameObject, 12f, 20, 20, 18, 18, true, true, true, false);
        Button c1Btn = c1.gameObject.AddComponent<Button>();
        c1Btn.targetGraphic = c1;
        CurugUIFactory.ConfigureButtonColors(c1Btn);
        c1Btn.onClick.AddListener(() => appState.ToggleWeatherCard());

        RectTransform c1Top = CurugUIFactory.CreateRect("TopRow", c1.transform);
        CurugUIFactory.AddHLayout(c1Top.gameObject, 10f, 0, 0, 0, 0, TextAnchor.MiddleLeft, true, true, false, false);
        RectTransform c1TxtCol = CurugUIFactory.CreateRect("Texts", c1Top);
        c1TxtCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        CurugUIFactory.AddVLayout(c1TxtCol.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        weatherTitleText = CurugUIFactory.CreateText("WeatherTitle", c1TxtCol, "Cuaca Lokasi: Gerimis Ringan", 16f, theme.fernInkDark, sprites.GetSans(semiBold: true));
        weatherTitleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;
        weatherSubText = CurugUIFactory.CreateText("WeatherSub", c1TxtCol, "Open-Meteo · 0.2 mm/jam · Aman dikunjungi", 12f, theme.fernSubDark, sprites.GetSans(medium: true));
        weatherSubText.gameObject.AddComponent<LayoutElement>().preferredHeight = 17f;

        Button wTogBtn = CurugUIFactory.CreateCircleIconButton(
            "BtnToggleWeather", c1Top, sprites, sprites.iconChevronRight,
            new Color(0.067f, 0.118f, 0.082f, 0.12f), theme.fernInkDark, 44f, () => appState.ToggleWeatherCard(), iconSize: 18f);
        weatherToggleIcon = wTogBtn.transform.Find("Icon")?.GetComponent<Image>();

        // Expanded weather body (01B)
        RectTransform wBody = CurugUIFactory.CreateRect("WeatherExpandedBody", c1.transform);
        CurugUIFactory.AddVLayout(wBody.gameObject, 10f, 0, 0, 4, 0, true, true, true, false);
        weatherExpandedBody = wBody.gameObject;

        Image strip = CurugUIFactory.CreatePanel("StatsStrip", wBody, sprites.rounded16, new Color(0.067f, 0.118f, 0.082f, 0.10f), sliced: true);
        CurugUIFactory.AddHLayout(strip.gameObject, 8f, 14, 14, 10, 10, TextAnchor.MiddleCenter, true, true, true, false);
        expandedTempVal = AddMiniMetric(strip.transform, "21.9°C", "Suhu Udara", theme.fernInkDark, theme.fernSubDark);
        expandedRhVal = AddMiniMetric(strip.transform, "99% RH", "Kelembapan", theme.fernInkDark, theme.fernSubDark);
        expandedWindVal = AddMiniMetric(strip.transform, "6 km/j", "Angin Lembah", theme.fernInkDark, theme.fernSubDark);

        expandedWmoText = CurugUIFactory.CreateText("WmoInfo", wBody, "WMO 53 · Gerimis Ringan · -7.3486, 109.1367", 11f, theme.fernSubDark, sprites.GetMono(medium: true));
        expandedWmoText.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

        RectTransform wActRow = CurugUIFactory.CreateRect("ActionsRow", wBody);
        CurugUIFactory.AddHLayout(wActRow.gameObject, 8f, 0, 0, 0, 0, TextAnchor.MiddleCenter, true, true, true, false);
        CurugUIFactory.CreatePillButton("BtnSyncSat", wActRow, sprites, "Sinkron Satelit", theme.basaltForest, theme.darkTextPrimary, sprites.GetSans(semiBold: true), 44f, () => controller.StartSatelliteSync(), sprites.iconRefresh, theme.darkTextPrimary, fontSize: 13f);
        CurugUIFactory.CreatePillButton("BtnOpenSim", wActRow, sprites, "Uji Simulasi", theme.pureCloud, theme.fernInkDark, sprites.GetSans(semiBold: true), 44f, () => appState.NavigateTo(CurugScreenId.NightSimulation), fontSize: 13f);

        // --- CARD 2: BASALT FOREST ZONE (EXPANDABLE) ---
        Image c2 = CurugUIFactory.CreatePanel("CardLayer2_ForestZone", deck, sprites.rounded28, theme.basaltForest, sliced: true, raycast: true);
        CurugUIFactory.AddVLayout(c2.gameObject, 12f, 20, 20, 18, 18, true, true, true, false);
        Button c2Btn = c2.gameObject.AddComponent<Button>();
        c2Btn.targetGraphic = c2;
        CurugUIFactory.ConfigureButtonColors(c2Btn);
        c2Btn.onClick.AddListener(() => appState.ToggleForestCard());

        RectTransform c2Top = CurugUIFactory.CreateRect("TopRow", c2.transform);
        CurugUIFactory.AddHLayout(c2Top.gameObject, 10f, 0, 0, 0, 0, TextAnchor.MiddleLeft, true, true, false, false);
        RectTransform c2TxtCol = CurugUIFactory.CreateRect("Texts", c2Top);
        c2TxtCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        CurugUIFactory.AddVLayout(c2TxtCol.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        TMP_Text fTitle = CurugUIFactory.CreateText("ForestTitle", c2TxtCol, "Hutan Lindung Gunung Slamet", 16f, theme.darkTextPrimary, sprites.GetSans(semiBold: true));
        fTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;
        TMP_Text fSub = CurugUIFactory.CreateText("ForestSub", c2TxtCol, "Kanopi pinus, pakis & tebing basal vulkanik", 12f, theme.darkTextSecondary, sprites.GetSans());
        fSub.gameObject.AddComponent<LayoutElement>().preferredHeight = 17f;

        Button fTogBtn = CurugUIFactory.CreateCircleIconButton(
            "BtnToggleForest", c2Top, sprites, sprites.iconPlus,
            new Color(1f, 1f, 1f, 0.12f), theme.darkTextPrimary, 44f, () => appState.ToggleForestCard(), iconSize: 18f);
        forestToggleIcon = fTogBtn.transform.Find("Icon")?.GetComponent<Image>();

        // Expanded Forest body (01C)
        RectTransform fBody = CurugUIFactory.CreateRect("ForestExpandedBody", c2.transform);
        CurugUIFactory.AddVLayout(fBody.gameObject, 8f, 0, 0, 4, 0, true, true, true, false);
        forestExpandedBody = fBody.gameObject;

        AddForestFactRow(fBody, "Elevasi Lereng", "700 mdpl", "Flora Dominan", "Pinus & Pakis");
        AddForestFactRow(fBody, "Struktur Tebing", "Basalt Vulkanik", "Fauna Lindung", "Elang Jawa");
        CurugUIFactory.CreatePillButton("BtnExploreForestAR", fBody, sprites, "Jelajahi Ekosistem di Kamera AR", theme.fernLime, theme.fernInkDark, sprites.GetSans(semiBold: true), 46f, () => controller.OpenARCameraExperience(), fontSize: 13f);

        // --- CARD 3: PURE CLOUD CURUG HERO CARD ---
        Image c3 = CurugUIFactory.CreatePanel("CardLayer3_CurugHeroCard", deck, sprites.rounded28, theme.pureCloud, sliced: true, raycast: false);
        CurugUIFactory.AddBorderOverlay(c3.transform, sprites.outline28, theme.borderLight);
        CurugUIFactory.AddVLayout(c3.gameObject, 14f, 20, 20, 20, 20, true, true, true, false);

        // Header button -> Waterfall Detail (01D)
        RectTransform c3Hdr = CurugUIFactory.CreateRect("CurugCardHeader", c3.transform);
        CurugUIFactory.AddVLayout(c3Hdr.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        Image c3Hit = c3Hdr.gameObject.AddComponent<Image>();
        c3Hit.color = Color.clear;
        Button c3HdrBtn = c3Hdr.gameObject.AddComponent<Button>();
        c3HdrBtn.onClick.AddListener(() => appState.NavigateTo(CurugScreenId.WaterfallDetail));
        TMP_Text c3Cap = CurugUIFactory.CreateText("Cap", c3Hdr, "Diorama 3D Real-Time · Karangtengah", 12f, theme.inkMuted, sprites.GetSans(medium: true));
        c3Cap.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;
        TMP_Text c3Title = CurugUIFactory.CreateText("Title", c3Hdr, "Air Terjun Curug Cipendok", 20f, theme.inkPrimary, sprites.GetSans(semiBold: true));
        c3Title.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

        // Hero Preview Image -> Waterfall Detail (01D)
        Image heroMask = CurugUIFactory.CreatePanel("HeroPreviewMask", c3.transform, sprites.rounded16, Color.white, sliced: true, raycast: true);
        heroMask.gameObject.AddComponent<LayoutElement>().preferredHeight = 168f;
        Mask mask = heroMask.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;
        Image heroImg = CurugUIFactory.CreatePanel("HeroImage_Siang", heroMask.transform, sprites.heroPreviewSiang, Color.white, sliced: false, raycast: false);
        heroImg.preserveAspect = false;
        CurugUIFactory.StretchFill(heroImg.rectTransform);
        Button heroBtn = heroMask.gameObject.AddComponent<Button>();
        heroBtn.onClick.AddListener(() => appState.NavigateTo(CurugScreenId.WaterfallDetail));

        // 3 Tabular Metrics Row (92 m | 21.9°C | 99%)
        RectTransform mRow = CurugUIFactory.CreateRect("MetricsRow", c3.transform);
        CurugUIFactory.AddHLayout(mRow.gameObject, 10f, 0, 0, 2, 2, TextAnchor.MiddleCenter, true, true, true, false);
        AddClickableMetric(mRow, "92 m", "Tinggi Curug", theme.inkPrimary, () => appState.NavigateTo(CurugScreenId.WaterfallDetail));
        metricTempVal = AddClickableMetric(mRow, "21.9°C", "Suhu Live", theme.inkPrimary, () => appState.ToggleWeatherCard());
        metricRhVal = AddClickableMetric(mRow, "99%", "Kelembapan", theme.curugTealLight, () => appState.NavigateTo(CurugScreenId.ScaleMicroclimate));

        // Primary CTA: Open AR Camera (Skala 0.6 M)
        CurugUIFactory.CreatePillButton(
            "Button_OpenARCamera", c3.transform, sprites,
            "Buka Kamera AR (Skala 0.6 M)", theme.basaltForest, theme.darkTextPrimary,
            sprites.GetSans(semiBold: true), 52f, () => controller.OpenARCameraExperience(),
            sprites.iconCube, theme.fernLime, fontSize: 14f);

        return deck.gameObject;
    }

    private GameObject BuildTabARPreview(Transform parent)
    {
        RectTransform wrap = CurugUIFactory.CreateRect("TabAR_Content", parent);
        CurugUIFactory.AddVLayout(wrap.gameObject, 14f, 0, 0, 0, 0, true, true, true, false);

        Image hero = CurugUIFactory.CreatePanel("ARLaunchCard", wrap, sprites.rounded28, theme.basaltForest, sliced: true);
        CurugUIFactory.AddVLayout(hero.gameObject, 12f, 20, 20, 20, 20, true, true, true, false);
        CurugUIFactory.CreateText("Tag", hero.transform, "Mode Kamera ARCore", 12f, theme.fernLime, sprites.GetMono(medium: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;
        CurugUIFactory.CreateText("H", hero.transform, "Siapkan Meja · Miniatur 0.6 M", 19f, theme.darkTextPrimary, sprites.GetSans(semiBold: true), wrap: true).gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

        Image prevMask = CurugUIFactory.CreatePanel("PrevMask", hero.transform, sprites.rounded16, Color.white, sliced: true, raycast: true);
        prevMask.gameObject.AddComponent<LayoutElement>().preferredHeight = 148f;
        prevMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Image prevImg = CurugUIFactory.CreatePanel("PrevImg", prevMask.transform, sprites.heroPreviewSiang, Color.white, sliced: false);
        CurugUIFactory.StretchFill(prevImg.rectTransform);
        prevMask.gameObject.AddComponent<Button>().onClick.AddListener(() => controller.OpenARCameraExperience());

        CurugUIFactory.CreatePillButton("BtnStartScan", hero.transform, sprites, "Mulai Pindai Bidang Meja (ARCore)", theme.fernLime, theme.fernInkDark, sprites.GetSans(semiBold: true), 48f, () => controller.OpenARScanning(), fontSize: 14f);
        CurugUIFactory.CreatePillButton("BtnDirectAR", hero.transform, sprites, "Buka Diorama Terkunci (0.6 M)", theme.basaltCard, theme.darkTextPrimary, sprites.GetSans(semiBold: true), 48f, () => controller.OpenARCameraExperience(), fontSize: 13f);

        Image guide = CurugUIFactory.CreatePanel("ARGuideCard", wrap, sprites.rounded24, theme.pureCloud, sliced: true);
        CurugUIFactory.AddBorderOverlay(guide.transform, sprites.outline24, theme.borderLight);
        CurugUIFactory.AddVLayout(guide.gameObject, 10f, 20, 20, 18, 18, true, true, true, false);
        CurugUIFactory.CreateText("GT", guide.transform, "Gestur Interaktif di Layar AR", 15f, theme.inkPrimary, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;
        CurugUIFactory.CreateText("GD", guide.transform, "Cubit 2 jari untuk zoom 0.15 M sampai 2.4 M, putar 360 derajat mengelilingi tebing, dan ketuk kartu atmosfer untuk ubah cuaca.", 13f, theme.inkSecondary, sprites.GetSans(), wrap: true).gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
        CurugUIFactory.CreatePillButton("BtnGoScale", guide.transform, sprites, "Buka Penggaris Skala 0.6 M", theme.highlandMist, theme.inkPrimary, sprites.GetSans(semiBold: true), 46f, () => appState.NavigateTo(CurugScreenId.ScaleMicroclimate), fontSize: 13f);

        return wrap.gameObject;
    }

    private GameObject BuildTabAtmosfer(Transform parent)
    {
        RectTransform wrap = CurugUIFactory.CreateRect("TabAtmosfer_Content", parent);
        CurugUIFactory.AddVLayout(wrap.gameObject, 14f, 0, 0, 0, 0, true, true, true, false);

        Image liveCard = CurugUIFactory.CreatePanel("AtmosferLiveCard", wrap, sprites.rounded28, theme.fernLime, sliced: true);
        CurugUIFactory.AddVLayout(liveCard.gameObject, 8f, 20, 20, 20, 20, true, true, true, false);
        atmLiveHeader = CurugUIFactory.CreateText("Src", liveCard.transform, "Open-Meteo Live · -7.3486, 109.1367", 11f, theme.fernSubDark, sprites.GetMono(medium: true));
        atmLiveHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;
        atmLiveTitle = CurugUIFactory.CreateText("Val", liveCard.transform, "Gerimis Ringan · 21.9°C", 22f, theme.fernInkDark, sprites.GetSans(semiBold: true));
        atmLiveTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
        atmLiveSub = CurugUIFactory.CreateText("Sub", liveCard.transform, "Kelembapan 99% · Curah 0.2 mm/jam · 12:30 WIB", 13f, theme.fernSubDark, sprites.GetSans());
        atmLiveSub.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;
        CurugUIFactory.CreatePillButton("BtnSyncNow", liveCard.transform, sprites, "Sinkronkan Data Satelit Sekarang", theme.basaltForest, theme.darkTextPrimary, sprites.GetSans(semiBold: true), 46f, () => controller.StartSatelliteSync(), sprites.iconRefresh, theme.darkTextPrimary, fontSize: 13f);

        Image simCard = CurugUIFactory.CreatePanel("AtmosferSimCard", wrap, sprites.rounded28, theme.pureCloud, sliced: true);
        CurugUIFactory.AddBorderOverlay(simCard.transform, sprites.outline28, theme.borderLight);
        CurugUIFactory.AddVLayout(simCard.gameObject, 12f, 20, 20, 20, 20, true, true, true, false);
        CurugUIFactory.CreateText("ST", simCard.transform, "Simulasi 12 Suasana Waktu & Cuaca", 16f, theme.inkPrimary, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;
        CurugUIFactory.CreateText("SD", simCard.transform, "Pilih waktu WIB untuk menguji pencahayaan matahari, kabut, dan audio alam Curug Cipendok secara instan.", 13f, theme.inkSecondary, sprites.GetSans(), wrap: true).gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;

        RectTransform tRow = CurugUIFactory.CreateRect("TimeRow", simCard.transform);
        CurugUIFactory.AddHLayout(tRow.gameObject, 8f, 0, 0, 0, 0, TextAnchor.MiddleCenter, true, true, true, false);
        AddTimeQuickBtn(tRow, "Pagi", TimeOfDayPeriod.Pagi, false);
        AddTimeQuickBtn(tRow, "Siang", TimeOfDayPeriod.Siang, false);
        AddTimeQuickBtn(tRow, "Sore", TimeOfDayPeriod.Sore, false);
        AddTimeQuickBtn(tRow, "Malam", TimeOfDayPeriod.Malam, true);

        CurugUIFactory.CreatePillButton("BtnOpenFullSim", simCard.transform, sprites, "Buka Mode Malam & Simulasi Penuh", theme.basaltForest, theme.darkTextPrimary, sprites.GetSans(semiBold: true), 48f, () => appState.NavigateTo(CurugScreenId.NightSimulation), fontSize: 13f);
        CurugUIFactory.CreatePillButton("BtnCheckOffline", simCard.transform, sprites, "Lihat Status Cache & Mode Offline", theme.warnSurface, theme.warnInk, sprites.GetSans(semiBold: true), 46f, () => appState.NavigateTo(CurugScreenId.OfflineCache), sprites.iconWifiOff, theme.warnIcon, fontSize: 13f);

        return wrap.gameObject;
    }

    private GameObject BuildTabSkala(Transform parent)
    {
        RectTransform wrap = CurugUIFactory.CreateRect("TabSkala_Content", parent);
        CurugUIFactory.AddVLayout(wrap.gameObject, 14f, 0, 0, 0, 0, true, true, true, false);

        Image presetCard = CurugUIFactory.CreatePanel("ScalePresetCard", wrap, sprites.rounded28, theme.pureCloud, sliced: true);
        CurugUIFactory.AddBorderOverlay(presetCard.transform, sprites.outline28, theme.borderLight);
        CurugUIFactory.AddVLayout(presetCard.gameObject, 10f, 20, 20, 20, 20, true, true, true, false);
        CurugUIFactory.CreateText("PT", presetCard.transform, "Preset Skala Fisik AR", 17f, theme.inkPrimary, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
        CurugUIFactory.CreateText("PD", presetCard.transform, "Pilih ukuran meja atau ruang sebelum membuka penggaris presisi.", 13f, theme.inkSecondary, sprites.GetSans(), wrap: true).gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;

        AddScalePresetRow(presetCard.transform, 0.3f, "0.3 M", "Meja belajar ringkas", false);
        AddScalePresetRow(presetCard.transform, 0.6f, "0.6 M", "Standar diorama (Rekomendasi)", true);
        AddScalePresetRow(presetCard.transform, 1.2f, "1.2 M", "Meja besar & ruang tamu", false);
        AddScalePresetRow(presetCard.transform, 2.4f, "2.4 M", "Skala penuh ruang terbuka", false);

        Image microCard = CurugUIFactory.CreatePanel("MicroSummaryCard", wrap, sprites.rounded28, theme.basaltForest, sliced: true);
        CurugUIFactory.AddVLayout(microCard.gameObject, 10f, 20, 20, 20, 20, true, true, true, false);
        CurugUIFactory.CreateText("MT", microCard.transform, "Iklim Mikro Aktif", 12f, theme.curugTealDark, sprites.GetMono(medium: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;
        skalaMicroTitle = CurugUIFactory.CreateText("MV", microCard.transform, "99% Kelembapan · fxScale 1.60x", 18f, theme.darkTextPrimary, sprites.GetSans(semiBold: true));
        skalaMicroTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
        CurugUIFactory.CreateText("MD", microCard.transform, "Sesuaikan intensitas kabut lembah, percikan air terjun, dan sudut orbit 360 derajat.", 13f, theme.darkTextSecondary, sprites.GetSans(), wrap: true).gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;
        CurugUIFactory.CreatePillButton("BtnOpenRuler", microCard.transform, sprites, "Buka Penggaris Skala & Iklim Mikro", theme.fernLime, theme.fernInkDark, sprites.GetSans(semiBold: true), 48f, () => appState.NavigateTo(CurugScreenId.ScaleMicroclimate), fontSize: 13f);

        return wrap.gameObject;
    }

    private void BuildFloatingNavDock(Transform safeParent)
    {
        Image dock = CurugUIFactory.CreatePanel("FloatingNavDock", safeParent, sprites.rounded28, theme.softNeutral, sliced: true, raycast: true);
        RectTransform drt = dock.rectTransform;
        drt.anchorMin = new Vector2(0f, 0f);
        drt.anchorMax = new Vector2(1f, 0f);
        drt.pivot = new Vector2(0.5f, 0f);
        drt.offsetMin = new Vector2(18f, 12f);
        drt.offsetMax = new Vector2(-18f, 76f);

        CurugUIFactory.AddHLayout(dock.gameObject, 6f, 8, 8, 8, 8, TextAnchor.MiddleCenter, true, true, false, false);

        navButtons = new Button[4];
        navBgs = new Image[4];
        navIcons = new Image[4];
        navLabels = new TMP_Text[4];
        navLayouts = new LayoutElement[4];

        (string label, Sprite icon, HomeTabId tab)[] items =
        {
            ("Beranda", sprites.iconHome, HomeTabId.Beranda),
            ("Kamera AR", sprites.iconCube, HomeTabId.KameraAR),
            ("Atmosfer", sprites.iconRain, HomeTabId.Atmosfer),
            ("Skala", sprites.iconSliders, HomeTabId.Skala)
        };

        for (int i = 0; i < items.Length; i++)
        {
            int idx = i;
            HomeTabId targetTab = items[i].tab;
            Image itemBg = CurugUIFactory.CreatePanel($"NavItem_{items[i].label}", dock.transform, sprites.rounded24, Color.clear, sliced: true, raycast: true);
            LayoutElement le = itemBg.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 48f;
            le.minHeight = 48f;
            le.flexibleWidth = 1f;

            HorizontalLayoutGroup hlg = CurugUIFactory.AddHLayout(itemBg.gameObject, 6f, 10, 10, 0, 0, TextAnchor.MiddleCenter, false, false, false, false);
            Image ic = CurugUIFactory.CreateIcon("Icon", itemBg.transform, items[i].icon, theme.inkSecondary, 20f);
            TMP_Text lbl = CurugUIFactory.CreateText("Label", itemBg.transform, items[i].label, 12.5f, theme.inkPrimary, sprites.GetSans(semiBold: true), TextAlignmentOptions.Center);
            lbl.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            Button btn = itemBg.gameObject.AddComponent<Button>();
            btn.targetGraphic = itemBg;
            CurugUIFactory.ConfigureButtonColors(btn);
            btn.onClick.AddListener(() => appState.SetHomeTab(targetTab));

            navButtons[idx] = btn;
            navBgs[idx] = itemBg;
            navIcons[idx] = ic;
            navLabels[idx] = lbl;
            navLayouts[idx] = le;
        }
    }

    private void UpdateNavDockVisuals(int activeIndex)
    {
        if (navBgs == null) return;
        for (int i = 0; i < navBgs.Length; i++)
        {
            bool act = i == activeIndex;
            navBgs[i].color = act ? theme.pureCloud : Color.clear;
            navIcons[i].color = act ? theme.inkPrimary : theme.inkSecondary;
            navLabels[i].gameObject.SetActive(act);
            navLayouts[i].flexibleWidth = act ? 1.85f : 1f;
        }
    }

    // ==================== WATERFALL DETAIL VIEW (01D) ====================

    private void BuildWaterfallDetailView(Transform parent)
    {
        Image bg = CurugUIFactory.CreatePanel("Screen01D_WaterfallDetail", parent, null, theme.highlandMist, sliced: false, raycast: true);
        CurugUIFactory.StretchFill(bg.rectTransform);
        detailView = bg.gameObject;
        detailCanvasGroup = CurugUIFactory.AttachSubCanvas(detailView);

        RectTransform safe = CurugUIFactory.CreateRect("SafeArea", bg.transform);
        CurugUIFactory.StretchFill(safe);
        safe.gameObject.AddComponent<SafeAreaContainer>();

        CurugUIFactory.AddVLayout(safe.gameObject, 14f, 16, 16, 12, 16, true, true, true, false);

        // Top Bar
        RectTransform top = CurugUIFactory.CreateRect("TopBar", safe);
        top.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
        CurugUIFactory.AddHLayout(top.gameObject, 12f, 0, 0, 0, 0, TextAnchor.MiddleLeft, true, true, false, false);

        CurugUIFactory.CreateCircleIconButton("BtnBack", top, sprites, sprites.iconBack, theme.softNeutral, theme.inkPrimary, 48f, () => appState.GoBack(), iconSize: 20f);

        RectTransform titleCol = CurugUIFactory.CreateRect("TitleCol", top);
        titleCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        CurugUIFactory.AddVLayout(titleCol.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        CurugUIFactory.CreateText("T", titleCol, "Curug Cipendok", 18f, theme.inkPrimary, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
        CurugUIFactory.CreateText("S", titleCol, "Karangtengah, Cilongok, Banyumas", 12f, theme.inkSecondary, sprites.GetSans()).gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

        Image badge = CurugUIFactory.CreatePanel("HeightBadge", top, sprites.rounded16, theme.pureCloud, sliced: true);
        CurugUIFactory.AddBorderOverlay(badge.transform, sprites.outline16, theme.borderLight);
        LayoutElement bLe = badge.gameObject.AddComponent<LayoutElement>();
        bLe.preferredWidth = 68f;
        bLe.preferredHeight = 38f;
        TMP_Text bTxt = CurugUIFactory.CreateText("V", badge.transform, "92 m", 13f, theme.inkPrimary, sprites.GetMono(semiBold: true), TextAlignmentOptions.Center);
        CurugUIFactory.StretchFill(bTxt.rectTransform);

        // Hero Preview
        Image prevMask = CurugUIFactory.CreatePanel("DetailHero", safe, sprites.rounded24, Color.white, sliced: true, raycast: true);
        prevMask.gameObject.AddComponent<LayoutElement>().preferredHeight = 224f;
        prevMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Image img = CurugUIFactory.CreatePanel("Img", prevMask.transform, sprites.heroPreviewSiang, Color.white, sliced: false);
        CurugUIFactory.StretchFill(img.rectTransform);
        prevMask.gameObject.AddComponent<Button>().onClick.AddListener(() => controller.OpenARCameraExperience());

        // Info Card
        Image infoCard = CurugUIFactory.CreatePanel("DetailInfoCard", safe, sprites.rounded28, theme.pureCloud, sliced: true);
        CurugUIFactory.AddBorderOverlay(infoCard.transform, sprites.outline28, theme.borderLight);
        CurugUIFactory.AddVLayout(infoCard.gameObject, 14f, 20, 20, 20, 20, true, true, true, false);

        CurugUIFactory.CreateText("IT", infoCard.transform, "Profil Geografis & Iklim Mikro", 16f, theme.inkPrimary, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;
        CurugUIFactory.CreateText("ID", infoCard.transform, "Air terjun setinggi 92 meter di lereng Gunung Slamet dengan kabut lembah alami, hutan pinus lindung, dan suhu sejuk sepanjang hari.", 13f, theme.inkSecondary, sprites.GetSans(), wrap: true).gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;

        Image mStrip = CurugUIFactory.CreatePanel("DetailMetrics", infoCard.transform, sprites.rounded16, theme.highlandMist, sliced: true);
        CurugUIFactory.AddHLayout(mStrip.gameObject, 8f, 14, 14, 12, 12, TextAnchor.MiddleCenter, true, true, true, false);
        AddMiniMetric(mStrip.transform, "700 mdpl", "Elevasi", theme.inkPrimary, theme.inkMuted);
        detailTempVal = AddMiniMetric(mStrip.transform, "21.9°C", "Suhu Live", theme.inkPrimary, theme.inkMuted);
        detailRhVal = AddMiniMetric(mStrip.transform, "99% RH", "Kelembapan", theme.curugTealLight, theme.inkMuted);

        CurugUIFactory.CreateText("Coord", infoCard.transform, "Koordinat Satelit: -7.3486, 109.1367 · Open-Meteo", 11f, theme.curugTealLight, sprites.GetMono(medium: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

        CurugUIFactory.CreatePillButton("BtnOpenAR", infoCard.transform, sprites, "Buka Kamera AR (Skala 0.6 M)", theme.basaltForest, theme.darkTextPrimary, sprites.GetSans(semiBold: true), 50f, () => controller.OpenARCameraExperience(), sprites.iconCube, theme.fernLime, fontSize: 14f);
        CurugUIFactory.CreatePillButton("BtnOpenScale", infoCard.transform, sprites, "Atur Skala & Iklim Mikro", theme.fernLime, theme.fernInkDark, sprites.GetSans(semiBold: true), 48f, () => appState.NavigateTo(CurugScreenId.ScaleMicroclimate), sprites.iconSliders, theme.fernInkDark, fontSize: 14f);

        detailView.SetActive(false);
    }

    // ==================== SMALL HELPERS ====================

    private TMP_Text AddMiniMetric(Transform parent, string value, string label, Color valColor, Color lblColor)
    {
        RectTransform col = CurugUIFactory.CreateRect("Metric", parent);
        CurugUIFactory.AddVLayout(col.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        TMP_Text v = CurugUIFactory.CreateText("Val", col, value, 15f, valColor, sprites.GetMono(semiBold: true), TextAlignmentOptions.Center);
        v.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
        TMP_Text l = CurugUIFactory.CreateText("Lbl", col, label, 11f, lblColor, sprites.GetSans(), TextAlignmentOptions.Center);
        l.gameObject.AddComponent<LayoutElement>().preferredHeight = 15f;
        return v;
    }

    private TMP_Text AddClickableMetric(Transform parent, string value, string label, Color valColor, Action onClick)
    {
        Image box = CurugUIFactory.CreatePanel("MetricBtn", parent, sprites.rounded12, Color.clear, sliced: true, raycast: true);
        CurugUIFactory.AddVLayout(box.gameObject, 2f, 4, 4, 4, 4, true, true, true, false);
        Button btn = box.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(() => onClick?.Invoke());
        TMP_Text v = CurugUIFactory.CreateText("Val", box.transform, value, 18f, valColor, sprites.GetMono(semiBold: true), TextAlignmentOptions.Center);
        v.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
        TMP_Text l = CurugUIFactory.CreateText("Lbl", box.transform, label, 11f, theme.inkMuted, sprites.GetSans(), TextAlignmentOptions.Center);
        l.gameObject.AddComponent<LayoutElement>().preferredHeight = 15f;
        return v;
    }

    private void AddForestFactRow(Transform parent, string k1, string v1, string k2, string v2)
    {
        RectTransform row = CurugUIFactory.CreateRect("FactRow", parent);
        CurugUIFactory.AddHLayout(row.gameObject, 8f, 0, 0, 0, 0, TextAnchor.MiddleCenter, true, true, true, false);
        foreach ((string k, string v) item in new[] { (k1, v1), (k2, v2) })
        {
            Image box = CurugUIFactory.CreatePanel("Fact", row, sprites.rounded16, theme.basaltCard, sliced: true);
            CurugUIFactory.AddVLayout(box.gameObject, 2f, 12, 12, 8, 8, true, true, true, false);
            CurugUIFactory.CreateText("K", box.transform, item.k, 11f, theme.darkTextSecondary, sprites.GetSans()).gameObject.AddComponent<LayoutElement>().preferredHeight = 15f;
            CurugUIFactory.CreateText("V", box.transform, item.v, 13f, theme.darkTextPrimary, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;
        }
    }

    private void AddTimeQuickBtn(Transform parent, string label, TimeOfDayPeriod period, bool dark)
    {
        CurugUIFactory.CreatePillButton(
            $"BtnTime_{label}", parent, sprites, label,
            dark ? theme.basaltForest : theme.highlandMist,
            dark ? theme.darkTextPrimary : theme.inkPrimary,
            sprites.GetSans(semiBold: true), 48f,
            () =>
            {
                controller.SetTimeManually(period);
                appState.NavigateTo(CurugScreenId.NightSimulation);
            }, fontSize: 13f);
    }

    private void AddScalePresetRow(Transform parent, float meters, string valLabel, string desc, bool highlight)
    {
        Image row = CurugUIFactory.CreatePanel($"Preset_{valLabel}", parent, sprites.rounded16, highlight ? theme.fernLime : theme.highlandMist, sliced: true, raycast: true);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 50f;
        CurugUIFactory.AddHLayout(row.gameObject, 10f, 16, 16, 0, 0, TextAnchor.MiddleLeft, true, true, false, false);

        TMP_Text v = CurugUIFactory.CreateText("V", row.transform, valLabel, 15f, theme.fernInkDark, sprites.GetMono(semiBold: true));
        v.gameObject.AddComponent<LayoutElement>().preferredWidth = 64f;
        TMP_Text d = CurugUIFactory.CreateText("D", row.transform, desc, 12f, highlight ? theme.fernSubDark : theme.inkSecondary, sprites.GetSans(medium: true), TextAlignmentOptions.MidlineRight);
        d.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        Button btn = row.gameObject.AddComponent<Button>();
        btn.targetGraphic = row;
        CurugUIFactory.ConfigureButtonColors(btn);
        btn.onClick.AddListener(() =>
        {
            controller.SetDioramaScaleMeters(meters);
            appState.NavigateTo(CurugScreenId.ScaleMicroclimate);
        });
    }
}
