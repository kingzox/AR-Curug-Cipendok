using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Screen 04: Mode Malam & Simulasi 12 Suasana (04A-04I).
/// Mengontrol kombinasi manual Cuaca (Cerah/Gerimis/Badai) x Waktu WIB (Pagi/Siang/Sore/Malam),
/// Reset Simulasi, Tangkapan Layar AR ke Galeri (CurugCaptureService), serta pemulihan Auto Satelit + WIB.
/// </summary>
public class NightSimulationScreen : MonoBehaviour
{
    private CurugUIController controller;
    private CurugTheme theme;
    private CurugSpriteLibrary sprites;
    private CurugAppState appState;

    private GameObject rootView;
    private CanvasGroup rootCanvasGroup;

    // Top bar
    private Image statusDot;
    private TMP_Text statusPillText;
    private Image resetBtnBg;
    private Image resetBtnIcon;

    // Toast notification (Snapshot / Reset feedback)
    private GameObject toastRoot;
    private Image toastBg;
    private TMP_Text toastText;
    private Coroutine toastRoutine;

    // Sheet controls
    private TMP_Text sheetSubtitle;
    private Image camBtnBg;
    private Image camBtnIcon;

    private Button btnCerah;
    private Button btnGerimis;
    private Button btnBadai;

    private Button btnPagi;
    private Button btnSiang;
    private Button btnSore;
    private Button btnMalam;

    private Image bannerBorder;
    private TMP_Text bannerTitle;
    private TMP_Text bannerSub;

    private TMP_Text restoreCtaLabel;

    public void Build(CurugUIController ctrl, Transform parent, CurugTheme th, CurugSpriteLibrary sp, CurugAppState state)
    {
        controller = ctrl;
        theme = th;
        sprites = sp;
        appState = state;

        RectTransform root = CurugUIFactory.CreateRect("Screen04_NightSimulation", parent);
        CurugUIFactory.StretchFill(root);
        rootView = root.gameObject;
        rootCanvasGroup = CurugUIFactory.AttachSubCanvas(rootView);

        // Top Scrim for status bar legibility over Malam sky
        Image scrim = CurugUIFactory.CreatePanel("TopScrim_Malam", root, sprites.topScrim, Color.white, sliced: false);
        RectTransform srt = scrim.rectTransform;
        srt.anchorMin = new Vector2(0f, 1f);
        srt.anchorMax = new Vector2(1f, 1f);
        srt.pivot = new Vector2(0.5f, 1f);
        srt.sizeDelta = new Vector2(0f, 156f);

        RectTransform safe = CurugUIFactory.CreateRect("SafeArea", root);
        CurugUIFactory.StretchFill(safe);
        safe.gameObject.AddComponent<SafeAreaContainer>();

        BuildTopBar(safe);
        BuildToast(safe);
        BuildSimulationSheet(safe);

        rootView.SetActive(false);
    }

    public void SetVisible(bool visible, CurugUIAnimator animator = null, bool instant = false)
    {
        if (animator != null && rootCanvasGroup != null)
            animator.TransitionScreen(rootCanvasGroup, visible, theme != null ? theme.animFast : 0.18f, instant);
        else if (rootView != null)
            rootView.SetActive(visible);
        if (!visible && toastRoot != null) toastRoot.SetActive(false);
    }

    public void ShowToast(string message, bool isError = false)
    {
        if (toastRoot == null || toastText == null) return;
        toastText.text = message;
        toastBg.color = isError ? theme.warnSurface : theme.fernLime;
        toastText.color = isError ? theme.warnInk : theme.fernInkDark;
        toastRoot.SetActive(true);

        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(AutoHideToastRoutine());
    }

    private IEnumerator AutoHideToastRoutine()
    {
        yield return new WaitForSecondsRealtime(3.0f);
        if (toastRoot != null) toastRoot.SetActive(false);
        if (camBtnBg != null) camBtnBg.color = new Color(1f, 1f, 1f, 0.12f);
        if (camBtnIcon != null) camBtnIcon.color = theme.darkTextPrimary;
        toastRoutine = null;
    }

    public void Refresh(WeatherManager wm, CurugTimeOfDay tod, CurugWeatherVisuals visuals)
    {
        WeatherState w = wm != null ? wm.CurrentState : (visuals != null ? visuals.CurrentState : WeatherState.Badai);
        TimeOfDayPeriod p = tod != null ? tod.CurrentPeriod : TimeOfDayPeriod.Malam;
        string wib = tod != null ? tod.FormattedWibTime : "20:10 WIB";
        bool isAuto = (wm == null || !wm.ManualOverride) && (tod == null || !tod.ManualOverride);

        if (statusPillText != null)
            statusPillText.text = isAuto ? $"Live · {(wm != null ? wm.currentTemp : 21.9f):F1}°C · Auto WIB" : $"{p} · {wib} · Demo";
        if (statusDot != null)
            statusDot.color = isAuto ? theme.fernLime : (p == TimeOfDayPeriod.Malam ? theme.curugTealDark : theme.fernLime);

        if (sheetSubtitle != null)
            sheetSubtitle.text = isAuto ? "Mode otomatis aktif · Open-Meteo Live" : "Mode manual aktif · API terjeda";

        // Weather chips (active = Fern Lime)
        CurugUIFactory.StyleChip(btnCerah, w == WeatherState.Cerah, theme, whiteWhenActive: false);
        CurugUIFactory.StyleChip(btnGerimis, w == WeatherState.Gerimis, theme, whiteWhenActive: false);
        CurugUIFactory.StyleChip(btnBadai, w == WeatherState.Badai, theme, whiteWhenActive: false);

        // Time chips (active = Pure Cloud white)
        CurugUIFactory.StyleChip(btnPagi, p == TimeOfDayPeriod.Pagi, theme, whiteWhenActive: true);
        CurugUIFactory.StyleChip(btnSiang, p == TimeOfDayPeriod.Siang, theme, whiteWhenActive: true);
        CurugUIFactory.StyleChip(btnSore, p == TimeOfDayPeriod.Sore, theme, whiteWhenActive: true);
        CurugUIFactory.StyleChip(btnMalam, p == TimeOfDayPeriod.Malam, theme, whiteWhenActive: true);

        // Dynamic Summary Banner matching actual light & audio rules
        if (bannerTitle != null && bannerSub != null)
        {
            if (isAuto)
            {
                bannerTitle.text = $"Auto Satelit + WIB Aktif · {(wm != null ? wm.currentTemp : 21.9f):F1}°C";
                bannerSub.text = $"Sinkron langsung: {w} · {p} ({wib})";
            }
            else
            {
                bannerTitle.text = BuildAtmosphereTitle(w, p);
                bannerSub.text = BuildAtmosphereAudioSubtitle(w, p);
            }
        }
        if (bannerBorder != null)
            bannerBorder.color = isAuto ? theme.fernLime : theme.glassChipBorder;

        if (restoreCtaLabel != null)
            restoreCtaLabel.text = isAuto ? "Buka Kamera AR Live (0.6 M)" : "Kembali ke Auto Satelit + WIB";
    }

    private static string BuildAtmosphereTitle(WeatherState w, TimeOfDayPeriod p)
    {
        string lightDesc = p switch
        {
            TimeOfDayPeriod.Pagi => "Embun Pagi 0.88x",
            TimeOfDayPeriod.Siang => "Cahaya Siang 1.00x",
            TimeOfDayPeriod.Sore => "Senja Emas 0.82x",
            _ => w == WeatherState.Badai ? "Cahaya Bulan 0.10x + Kilat Petir" : "Cahaya Bulan 0.24x"
        };
        return $"{w} {p} · {lightDesc}";
    }

    private static string BuildAtmosphereAudioSubtitle(WeatherState w, TimeOfDayPeriod p)
    {
        if (w == WeatherState.Badai)
            return "Audio: Hujan deras, guntur lembah, curug maks";
        if (w == WeatherState.Gerimis)
            return p == TimeOfDayPeriod.Malam
                ? "Audio: Rintik gerimis halus & jangkrik malam"
                : "Audio: Rintik gerimis, kabut & curug aktif";
        return p == TimeOfDayPeriod.Malam
            ? "Audio: Curug tenang & jangkrik malam aktif"
            : "Audio: Curug, angin lereng & burung hutan";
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

        CurugUIFactory.CreateCircleIconButton("BtnSimBack", bar, sprites, sprites.iconBack, theme.basaltSurface, theme.darkTextPrimary, 48f, () => appState.GoBack(), theme.glassChipBorder, 20f);

        Image pill = CurugUIFactory.CreatePanel("SimStatusPill", bar, sprites.rounded24, theme.basaltSurface, sliced: true, raycast: true);
        CurugUIFactory.AddBorderOverlay(pill.transform, sprites.outline24, theme.glassChipBorder);
        LayoutElement pLe = pill.gameObject.AddComponent<LayoutElement>();
        pLe.flexibleWidth = 1f;
        pLe.preferredHeight = 42f;
        CurugUIFactory.AddHLayout(pill.gameObject, 8f, 14, 14, 0, 0, TextAnchor.MiddleCenter, false, false, false, false);

        statusDot = CurugUIFactory.CreatePanel("Dot", pill.transform, sprites.circle, theme.curugTealDark, sliced: false);
        statusDot.rectTransform.sizeDelta = new Vector2(8f, 8f);
        statusDot.gameObject.AddComponent<LayoutElement>().preferredWidth = 8f;

        statusPillText = CurugUIFactory.CreateText("Txt", pill.transform, "Malam · 20:10 WIB · Demo", 12f, theme.darkTextPrimary, sprites.GetMono(medium: true), TextAlignmentOptions.Center);
        statusPillText.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        pill.gameObject.AddComponent<Button>().onClick.AddListener(() => controller.ResumeAutoSatelliteAndWib());

        Button rstBtn = CurugUIFactory.CreateCircleIconButton("ResetARBtn", bar, sprites, sprites.iconRefresh, theme.basaltSurface, theme.darkTextPrimary, 48f, () =>
        {
            controller.ResetSimulationToDefault();
            ShowToast("Simulasi direset · Cerah Siang · 0.6 M");
        }, theme.glassChipBorder, 19f);
        resetBtnBg = rstBtn.GetComponent<Image>();
        resetBtnIcon = rstBtn.transform.Find("Icon")?.GetComponent<Image>();
    }

    private void BuildToast(Transform safe)
    {
        toastBg = CurugUIFactory.CreatePanel("SnapshotToast", safe, sprites.rounded24, theme.fernLime, sliced: true, raycast: true);
        RectTransform trt = toastBg.rectTransform;
        trt.anchorMin = new Vector2(0f, 0f);
        trt.anchorMax = new Vector2(1f, 0f);
        trt.pivot = new Vector2(0.5f, 0f);
        trt.offsetMin = new Vector2(24f, 396f);
        trt.offsetMax = new Vector2(-24f, 442f);

        toastText = CurugUIFactory.CreateText("ToastText", toastBg.transform, "Tangkapan AR disimpan", 12.5f, theme.fernInkDark, sprites.GetSans(semiBold: true), TextAlignmentOptions.Center);
        CurugUIFactory.StretchFill(toastText.rectTransform, 14f, 0f, 14f, 0f);
        toastBg.gameObject.AddComponent<Button>().onClick.AddListener(() => toastRoot.SetActive(false));
        toastRoot = toastBg.gameObject;
        toastRoot.SetActive(false);
    }

    private void BuildSimulationSheet(Transform safe)
    {
        Image sheet = CurugUIFactory.CreatePanel("NightSimulationSheet", safe, sprites.rounded28, theme.glassSheetDark, sliced: true, raycast: true);
        CurugUIFactory.AddBorderOverlay(sheet.transform, sprites.outline28, theme.glassChipBorder);
        RectTransform srt = sheet.rectTransform;
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(1f, 0f);
        srt.pivot = new Vector2(0.5f, 0f);
        srt.offsetMin = new Vector2(16f, 12f);
        srt.offsetMax = new Vector2(-16f, 384f);

        CurugUIFactory.AddVLayout(sheet.gameObject, 12f, 20, 20, 18, 18, true, true, true, false);

        // Header + Camera Capture Button
        RectTransform hdr = CurugUIFactory.CreateRect("Header", sheet.transform);
        hdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
        CurugUIFactory.AddHLayout(hdr.gameObject, 10f, 0, 0, 0, 0, TextAnchor.MiddleLeft, true, true, false, false);

        RectTransform tCol = CurugUIFactory.CreateRect("Titles", hdr);
        tCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        CurugUIFactory.AddVLayout(tCol.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        CurugUIFactory.CreateText("T", tCol, "Simulasi Atmosfer", 19f, theme.darkTextPrimary, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
        sheetSubtitle = CurugUIFactory.CreateText("S", tCol, "Mode manual aktif · API terjeda", 12f, theme.darkTextSecondary, sprites.GetSans());
        sheetSubtitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

        Button camBtn = CurugUIFactory.CreateCircleIconButton("BtnSnapshot", hdr, sprites, sprites.iconCamera, new Color(1f, 1f, 1f, 0.12f), theme.darkTextPrimary, 46f, () =>
        {
            if (camBtnBg != null) camBtnBg.color = theme.fernLime;
            if (camBtnIcon != null) camBtnIcon.color = theme.fernInkDark;
            controller.CaptureARPhoto((res) => ShowToast(res.UserMessage, !res.Success));
        }, theme.glassChipBorder, 19f);
        camBtnBg = camBtn.GetComponent<Image>();
        camBtnIcon = camBtn.transform.Find("Icon")?.GetComponent<Image>();

        // Weather Selector Group
        CurugUIFactory.CreateText("WLbl", sheet.transform, "Pilih Cuaca", 12f, theme.darkTextSecondary, sprites.GetSans(medium: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;
        RectTransform wRow = CurugUIFactory.CreateRect("WeatherRow", sheet.transform);
        wRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
        CurugUIFactory.AddHLayout(wRow.gameObject, 8f, 0, 0, 0, 0, TextAnchor.MiddleCenter, true, true, true, false);
        btnCerah = CurugUIFactory.CreateChipButton("Sim_Cerah", wRow, sprites, "Cerah", sprites.GetSans(semiBold: true), 48f, () => controller.SetWeatherManually(WeatherState.Cerah));
        btnGerimis = CurugUIFactory.CreateChipButton("Sim_Gerimis", wRow, sprites, "Gerimis", sprites.GetSans(semiBold: true), 48f, () => controller.SetWeatherManually(WeatherState.Gerimis));
        btnBadai = CurugUIFactory.CreateChipButton("Sim_Badai", wRow, sprites, "Badai", sprites.GetSans(semiBold: true), 48f, () => controller.SetWeatherManually(WeatherState.Badai));

        // Time Selector Group
        CurugUIFactory.CreateText("TLbl", sheet.transform, "Pilih Waktu (WIB)", 12f, theme.darkTextSecondary, sprites.GetSans(medium: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;
        RectTransform tRow = CurugUIFactory.CreateRect("TimeRow", sheet.transform);
        tRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
        CurugUIFactory.AddHLayout(tRow.gameObject, 8f, 0, 0, 0, 0, TextAnchor.MiddleCenter, true, true, true, false);
        btnPagi = CurugUIFactory.CreateChipButton("Sim_Pagi", tRow, sprites, "Pagi", sprites.GetSans(semiBold: true), 48f, () => controller.SetTimeManually(TimeOfDayPeriod.Pagi));
        btnSiang = CurugUIFactory.CreateChipButton("Sim_Siang", tRow, sprites, "Siang", sprites.GetSans(semiBold: true), 48f, () => controller.SetTimeManually(TimeOfDayPeriod.Siang));
        btnSore = CurugUIFactory.CreateChipButton("Sim_Sore", tRow, sprites, "Sore", sprites.GetSans(semiBold: true), 48f, () => controller.SetTimeManually(TimeOfDayPeriod.Sore));
        btnMalam = CurugUIFactory.CreateChipButton("Sim_Malam", tRow, sprites, "Malam", sprites.GetSans(semiBold: true), 48f, () => controller.SetTimeManually(TimeOfDayPeriod.Malam));

        // Summary Banner (tap -> Scale & Microclimate telemetry)
        Image banner = CurugUIFactory.CreatePanel("SimSummaryBanner", sheet.transform, sprites.rounded16, theme.basaltCard, sliced: true, raycast: true);
        bannerBorder = CurugUIFactory.AddBorderOverlay(banner.transform, sprites.outline16, theme.glassChipBorder);
        banner.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
        CurugUIFactory.AddVLayout(banner.gameObject, 2f, 14, 14, 8, 8, true, true, true, false);
        bannerTitle = CurugUIFactory.CreateText("BT", banner.transform, "Badai Malam · Cahaya Bulan 0.10x + Kilat Petir", 12f, theme.darkTextPrimary, sprites.GetSans(semiBold: true));
        bannerTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 17f;
        bannerSub = CurugUIFactory.CreateText("BS", banner.transform, "Audio: Hujan deras, guntur lembah, curug maks", 11f, theme.darkTextSecondary, sprites.GetSans());
        bannerSub.gameObject.AddComponent<LayoutElement>().preferredHeight = 15f;
        banner.gameObject.AddComponent<Button>().onClick.AddListener(() => appState.NavigateTo(CurugScreenId.ScaleMicroclimate));

        // Primary CTA: Restore Auto Satelit + WIB
        Button restoreBtn = CurugUIFactory.CreatePillButton(
            "BtnRestoreAutoLive", sheet.transform, sprites,
            "Kembali ke Auto Satelit + WIB", theme.fernLime, theme.fernInkDark,
            sprites.GetSans(semiBold: true), 50f, () =>
            {
                bool alreadyAuto = (WeatherManager.Instance == null || !WeatherManager.Instance.ManualOverride) &&
                                   (CurugTimeOfDay.Instance == null || !CurugTimeOfDay.Instance.ManualOverride);
                if (alreadyAuto)
                {
                    appState.NavigateTo(CurugScreenId.ARCamera);
                }
                else
                {
                    controller.ResumeAutoSatelliteAndWib();
                    ShowToast("Auto Satelit + WIB dipulihkan");
                }
            }, sprites.iconRefresh, theme.fernInkDark, fontSize: 13.5f);
        restoreCtaLabel = restoreBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
    }
}
