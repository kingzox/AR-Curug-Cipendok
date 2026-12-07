using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Screen 05: Resilient UX System States (05A AR Plane Scanning, 05B Satellite Sync Loading,
/// 05C Offline & Cache Lokal Error). Terhubung nyata ke CurugARSessionMonitor & WeatherManager.
/// </summary>
public class SystemStatesController : MonoBehaviour
{
    private CurugUIController controller;
    private CurugTheme theme;
    private CurugSpriteLibrary sprites;
    private CurugAppState appState;

    // 05A: AR Plane Scanning / Permission / Unsupported
    private GameObject scanRoot;
    private CanvasGroup scanCanvasGroup;
    private TMP_Text scanTitle;
    private TMP_Text scanSub;
    private TMP_Text scanBody;
    private Button scanActionBtn;
    private Image scanActionBg;
    private TMP_Text scanActionLabel;

    // 05B: Satellite Sync
    private GameObject syncRoot;
    private CanvasGroup syncCanvasGroup;
    private TMP_Text syncWibCheckText;
    private TMP_Text syncApiStepText;
    private RectTransform syncProgressFill;
    private float syncProgressAnim;

    // 05C: Offline Cache
    private GameObject offlineRoot;
    private CanvasGroup offlineCanvasGroup;
    private TMP_Text offlineCacheMeta;
    private TMP_Text offlineCacheValues;
    private TMP_Text offlineBodyText;

    public void Build(CurugUIController ctrl, Transform parent, CurugTheme th, CurugSpriteLibrary sp, CurugAppState state)
    {
        controller = ctrl;
        theme = th;
        sprites = sp;
        appState = state;

        BuildARScanView(parent);
        BuildSatelliteSyncView(parent);
        BuildOfflineCacheView(parent);
    }

    public void SetActiveScreen(CurugScreenId screen, CurugUIAnimator animator = null, bool instant = false)
    {
        bool showScan = screen == CurugScreenId.ARScanning;
        bool showSync = screen == CurugScreenId.SatelliteSync;
        bool showOffline = screen == CurugScreenId.OfflineCache;
        float dur = theme != null ? theme.animFast : 0.18f;

        if (animator != null && scanCanvasGroup != null)
            animator.TransitionScreen(scanCanvasGroup, showScan, dur, instant);
        else if (scanRoot != null)
            scanRoot.SetActive(showScan);

        if (animator != null && syncCanvasGroup != null)
            animator.TransitionScreen(syncCanvasGroup, showSync, dur, instant);
        else if (syncRoot != null)
            syncRoot.SetActive(showSync);
        if (showSync) syncProgressAnim = 0.28f;

        if (animator != null && offlineCanvasGroup != null)
            animator.TransitionScreen(offlineCanvasGroup, showOffline, dur, instant);
        else if (offlineRoot != null)
            offlineRoot.SetActive(showOffline);
    }

    void Update()
    {
        if (syncRoot != null && syncRoot.activeSelf && syncProgressFill != null)
        {
            // Smooth visual progress motion while awaiting Open-Meteo HTTP response
            WeatherManager wm = WeatherManager.Instance;
            bool syncing = wm != null && wm.SyncState == WeatherSyncState.Syncing;
            float target = syncing ? 0.82f : 1.0f;
            syncProgressAnim = Mathf.MoveTowards(syncProgressAnim, target, Time.unscaledDeltaTime * (syncing ? 0.25f : 1.5f));
            syncProgressFill.anchorMax = new Vector2(Mathf.Clamp01(syncProgressAnim), 1f);
        }
    }

    public void Refresh(WeatherManager wm, CurugTimeOfDay tod, ARPlacementController ar, CurugARSessionMonitor monitor)
    {
        // --- 05A: AR Plane Scanning / Session Health ---
        ARHealthStatus arStatus = monitor != null ? monitor.CurrentStatus : ARHealthStatus.PreviewMode;
        bool hasPlanes = ar != null && ar.HasDetectedPlanes;
        bool placed = ar != null && ar.IsPlaced;

        if (scanTitle != null && scanSub != null && scanBody != null && scanActionLabel != null && scanActionBg != null)
        {
            if (arStatus == ARHealthStatus.NeedsPermission)
            {
                scanTitle.text = "Izin Kamera Diperlukan";
                scanSub.text = "Android Camera Permission";
                scanBody.text = "Izinkan akses kamera agar ARCore dapat memindai permukaan meja dan menampilkan miniatur Curug Cipendok 0.6 M.";
                scanActionBg.color = theme.fernLime;
                scanActionLabel.color = theme.fernInkDark;
                scanActionLabel.text = "Izinkan Akses Kamera";
            }
            else if (arStatus == ARHealthStatus.Unsupported)
            {
                scanTitle.text = "ARCore Tidak Didukung";
                scanSub.text = "Perangkat Tanpa Sensor ARCore";
                scanBody.text = "Perangkat ini belum mendukung Google Play Services for AR. Anda tetap dapat melihat diorama 3D melalui Mode Simulasi.";
                scanActionBg.color = theme.fernLime;
                scanActionLabel.color = theme.fernInkDark;
                scanActionLabel.text = "Buka Diorama Mode Simulasi";
            }
            else if (placed || hasPlanes || arStatus == ARHealthStatus.PreviewMode)
            {
                scanTitle.text = placed ? "Diorama 0.6 M Siap" : (hasPlanes ? "Bidang Meja Terdeteksi" : "Pratinjau Bidang Meja Siap");
                scanSub.text = "ARCore Horizontal Plane Detection";
                scanBody.text = "Permukaan datar sudah siap. Ketuk tombol di bawah untuk mengunci miniatur Curug Cipendok skala 0.6 M.";
                scanActionBg.color = theme.fernLime;
                scanActionLabel.color = theme.fernInkDark;
                scanActionLabel.text = "Letakkan & Kunci Diorama 0.6 M";
            }
            else
            {
                scanTitle.text = "Mencari Bidang Meja";
                scanSub.text = "ARCore Horizontal Plane Detection";
                scanBody.text = "Arahkan kamera ke permukaan meja atau lantai yang terang, lalu gerakkan ponsel perlahan ke kiri dan kanan untuk meletakkan miniatur 0.6 M.";
                scanActionBg.color = theme.basaltCard;
                scanActionLabel.color = theme.darkTextSecondary;
                scanActionLabel.text = "Menunggu bidang datar terdeteksi...";
            }
        }

        // --- 05B: Satellite Sync ---
        string wibTime = tod != null ? tod.FormattedWibTime : "12:30 WIB";
        if (syncWibCheckText != null)
            syncWibCheckText.text = $"Jam lokal WIB (UTC+7) terdeteksi · {wibTime}";
        if (syncApiStepText != null)
        {
            WeatherSyncState st = wm != null ? wm.SyncState : WeatherSyncState.Syncing;
            syncApiStepText.text = st == WeatherSyncState.Live
                ? $"Data Open-Meteo diterima · {wm.currentTemp:F1}°C ({wm.CurrentState})"
                : (st == WeatherSyncState.CachedOffline || st == WeatherSyncState.OfflineNoCache
                    ? "Server tidak merespons, beralih ke cache lokal..."
                    : "Meminta data cuaca Open-Meteo...");
        }

        // --- 05C: Offline Cache ---
        if (offlineCacheMeta != null && offlineCacheValues != null && offlineBodyText != null)
        {
            bool hasCache = wm != null && wm.HasValidCache;
            int ageMins = wm != null && wm.CacheAgeMinutes >= 0 ? wm.CacheAgeMinutes : 0;
            offlineBodyText.text = wm != null && !string.IsNullOrEmpty(wm.LastErrorMessage)
                ? $"{wm.LastErrorMessage} Aplikasi otomatis memuat data cuaca terakhir agar diorama AR tetap berjalan."
                : "Tidak dapat menjangkau server Open-Meteo di kawasan pegunungan. Aplikasi otomatis memuat data cuaca terakhir yang tersimpan agar diorama AR tetap berjalan.";

            offlineCacheMeta.text = hasCache
                ? $"Cache terakhir · {ageMins} menit lalu (batas 3 jam)"
                : "Belum ada cache tersimpan · memakai profil default";

            float temp = wm != null ? wm.currentTemp : 21.9f;
            float rh = wm != null ? wm.currentHumidity : 99f;
            WeatherState wState = wm != null ? wm.CurrentState : WeatherState.Gerimis;
            offlineCacheValues.text = $"{wState} · {temp:F1}°C · Kelembapan {rh:F0}%";
        }
    }

    // ==================== 05A: AR PLANE SCANNING ====================

    private void BuildARScanView(Transform parent)
    {
        // Translucent dark overlay over live AR camera
        Image bg = CurugUIFactory.CreatePanel("Screen05A_ARScanning", parent, null, new Color(0.063f, 0.094f, 0.075f, 0.42f), sliced: false, raycast: false);
        CurugUIFactory.StretchFill(bg.rectTransform);
        scanRoot = bg.gameObject;
        scanCanvasGroup = CurugUIFactory.AttachSubCanvas(scanRoot);

        RectTransform safe = CurugUIFactory.CreateRect("SafeArea", bg.transform);
        CurugUIFactory.StretchFill(safe);
        safe.gameObject.AddComponent<SafeAreaContainer>();

        // Back button top-left
        Button backBtn = CurugUIFactory.CreateCircleIconButton("BtnScanBack", safe, sprites, sprites.iconBack, theme.basaltSurface, theme.darkTextPrimary, 48f, () => appState.GoBack(), theme.glassChipBorder, 20f);
        RectTransform brt = backBtn.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(0f, 1f);
        brt.pivot = new Vector2(0f, 1f);
        brt.anchoredPosition = new Vector2(18f, -14f);

        // Center ARCore Scanning Reticle (tap -> attempts plane lock)
        RectTransform ret = CurugUIFactory.CreateRect("ScanReticle", safe);
        ret.anchorMin = new Vector2(0.5f, 0.5f);
        ret.anchorMax = new Vector2(0.5f, 0.5f);
        ret.sizeDelta = new Vector2(240f, 196f);
        ret.anchoredPosition = new Vector2(0f, 90f);
        ret.gameObject.AddComponent<Image>().color = Color.clear;
        ret.gameObject.AddComponent<Button>().onClick.AddListener(() => controller.HandleARScanAction());

        Vector2[] pos = { new Vector2(-108, 84), new Vector2(-108, 84), new Vector2(108, 84), new Vector2(108, 84), new Vector2(-108, -84), new Vector2(-108, -84), new Vector2(108, -84), new Vector2(108, -84) };
        Vector2[] sizes = { new Vector2(28, 3), new Vector2(3, 28), new Vector2(28, 3), new Vector2(3, 28), new Vector2(28, 3), new Vector2(3, 28), new Vector2(28, 3), new Vector2(3, 28) };
        Vector2[] pivots = { new Vector2(0, 1), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 0) };
        for (int i = 0; i < 8; i++)
        {
            Image c = CurugUIFactory.CreatePanel($"C_{i}", ret, null, theme.fernLime, sliced: false);
            c.rectTransform.pivot = pivots[i];
            c.rectTransform.anchoredPosition = pos[i];
            c.rectTransform.sizeDelta = sizes[i];
        }

        Image ellipse = CurugUIFactory.CreatePanel("PlaneEllipse", ret, sprites.circleOutline, new Color(1f, 1f, 1f, 0.65f), sliced: false);
        ellipse.rectTransform.sizeDelta = new Vector2(156f, 62f);
        Image dot = CurugUIFactory.CreatePanel("CenterDot", ret, sprites.circle, theme.fernLime, sliced: false);
        dot.rectTransform.sizeDelta = new Vector2(10f, 10f);

        // Bottom Guidance Card
        Image card = CurugUIFactory.CreatePanel("ScanGuidanceCard", safe, sprites.rounded28, theme.glassSheetDark, sliced: true, raycast: true);
        CurugUIFactory.AddBorderOverlay(card.transform, sprites.outline28, theme.glassChipBorder);
        RectTransform crt = card.rectTransform;
        crt.anchorMin = new Vector2(0f, 0f);
        crt.anchorMax = new Vector2(1f, 0f);
        crt.pivot = new Vector2(0.5f, 0f);
        crt.offsetMin = new Vector2(16f, 16f);
        crt.offsetMax = new Vector2(-16f, 256f);

        CurugUIFactory.AddVLayout(card.gameObject, 12f, 22, 22, 20, 20, true, true, true, false);

        RectTransform hdr = CurugUIFactory.CreateRect("Hdr", card.transform);
        hdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
        CurugUIFactory.AddHLayout(hdr.gameObject, 12f, 0, 0, 0, 0, TextAnchor.MiddleLeft, true, true, false, false);

        Image icBox = CurugUIFactory.CreatePanel("ScanIcBox", hdr, sprites.rounded16, new Color(0.557f, 0.922f, 0.396f, 0.16f), sliced: true);
        LayoutElement icLe = icBox.gameObject.AddComponent<LayoutElement>();
        icLe.preferredWidth = 44f; icLe.preferredHeight = 44f;
        Image ic = CurugUIFactory.CreateIcon("Ic", icBox.transform, sprites.iconScan, theme.fernLime, 22f);
        ic.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        RectTransform tc = CurugUIFactory.CreateRect("TC", hdr);
        tc.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        CurugUIFactory.AddVLayout(tc.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        scanTitle = CurugUIFactory.CreateText("T", tc, "Mencari Bidang Meja", 18f, theme.darkTextPrimary, sprites.GetSans(semiBold: true));
        scanTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 23f;
        scanSub = CurugUIFactory.CreateText("S", tc, "ARCore Horizontal Plane Detection", 11.5f, theme.darkTextSecondary, sprites.GetMono(medium: true));
        scanSub.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

        scanBody = CurugUIFactory.CreateText("Body", card.transform, "Arahkan kamera ke permukaan meja atau lantai yang terang, lalu gerakkan ponsel perlahan ke kiri dan kanan untuk meletakkan miniatur 0.6 M.", 13f, theme.darkTextSecondary, sprites.GetSans(), wrap: true);
        scanBody.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;

        scanActionBtn = CurugUIFactory.CreatePillButton("BtnScanAction", card.transform, sprites, "Letakkan & Kunci Diorama 0.6 M", theme.fernLime, theme.fernInkDark, sprites.GetSans(semiBold: true), 48f, () => controller.HandleARScanAction(), fontSize: 13.5f);
        scanActionBg = scanActionBtn.GetComponent<Image>();
        scanActionLabel = scanActionBtn.transform.Find("Label")?.GetComponent<TMP_Text>();

        scanRoot.SetActive(false);
    }

    // ==================== 05B: SATELLITE SYNC ====================

    private void BuildSatelliteSyncView(Transform parent)
    {
        Image bg = CurugUIFactory.CreatePanel("Screen05B_SatelliteSync", parent, null, theme.highlandMist, sliced: false, raycast: true);
        CurugUIFactory.StretchFill(bg.rectTransform);
        syncRoot = bg.gameObject;
        syncCanvasGroup = CurugUIFactory.AttachSubCanvas(syncRoot);

        RectTransform safe = CurugUIFactory.CreateRect("SafeArea", bg.transform);
        CurugUIFactory.StretchFill(safe);
        safe.gameObject.AddComponent<SafeAreaContainer>();

        Button backBtn = CurugUIFactory.CreateCircleIconButton("BtnSyncBack", safe, sprites, sprites.iconBack, theme.softNeutral, theme.inkPrimary, 48f, () => appState.GoBack(), iconSize: 20f);
        RectTransform brt = backBtn.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(0f, 1f);
        brt.pivot = new Vector2(0f, 1f);
        brt.anchoredPosition = new Vector2(18f, -14f);

        // Centered Sync Card
        Image card = CurugUIFactory.CreatePanel("SyncCard", safe, sprites.rounded28, theme.pureCloud, sliced: true);
        CurugUIFactory.AddBorderOverlay(card.transform, sprites.outline28, theme.borderLight);
        RectTransform crt = card.rectTransform;
        crt.anchorMin = new Vector2(0f, 0.5f);
        crt.anchorMax = new Vector2(1f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.offsetMin = new Vector2(22f, -150f);
        crt.offsetMax = new Vector2(-22f, 196f);

        CurugUIFactory.AddVLayout(card.gameObject, 14f, 24, 24, 24, 24, true, true, true, false);

        Image satBadge = CurugUIFactory.CreatePanel("SatIconBox", card.transform, sprites.rounded16, new Color(0.059f, 0.463f, 0.431f, 0.12f), sliced: true);
        LayoutElement sbLe = satBadge.gameObject.AddComponent<LayoutElement>();
        sbLe.preferredWidth = 52f; sbLe.preferredHeight = 52f;
        Image satIc = CurugUIFactory.CreateIcon("Ic", satBadge.transform, sprites.iconSatellite, theme.curugTealLight, 24f);
        satIc.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        satIc.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        CurugUIFactory.CreateText("T", card.transform, "Sinkronisasi Curug Cipendok", 19f, theme.inkPrimary, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
        CurugUIFactory.CreateText("D", card.transform, "Mengambil data cuaca satelit untuk koordinat -7.3486, 109.1367 dan menghitung posisi matahari WIB.", 13f, theme.inkSecondary, sprites.GetSans(), wrap: true).gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;

        // Step rows
        syncWibCheckText = AddSyncStepRow(card.transform, sprites.iconCheck, theme.curugTealLight, "Jam lokal WIB (UTC+7) terdeteksi · 12:30");
        syncApiStepText = AddSyncStepRow(card.transform, sprites.iconClock, theme.inkSecondary, "Meminta data cuaca Open-Meteo...");

        // Progress bar
        Image barBg = CurugUIFactory.CreatePanel("ProgressTrack", card.transform, sprites.rounded12, theme.softNeutral, sliced: true);
        barBg.gameObject.AddComponent<LayoutElement>().preferredHeight = 7f;
        Image fill = CurugUIFactory.CreatePanel("ProgressFill", barBg.transform, sprites.rounded12, theme.curugTealLight, sliced: true);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = new Vector2(0.6f, 1f);
        fill.rectTransform.offsetMin = Vector2.zero;
        fill.rectTransform.offsetMax = Vector2.zero;
        syncProgressFill = fill.rectTransform;

        CurugUIFactory.CreateText("Note", card.transform, "Batas waktu koneksi 10 detik, otomatis memakai cache bila sinyal lemah.", 11.5f, theme.inkMuted, sprites.GetSans(), wrap: true).gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;

        CurugUIFactory.CreatePillButton("BtnContinueAR", card.transform, sprites, "Lanjut ke Kamera AR", theme.basaltForest, theme.darkTextPrimary, sprites.GetSans(semiBold: true), 48f, () => appState.NavigateTo(CurugScreenId.ARCamera), fontSize: 13.5f);

        syncRoot.SetActive(false);
    }

    private TMP_Text AddSyncStepRow(Transform parent, Sprite icSprite, Color icCol, string text)
    {
        RectTransform row = CurugUIFactory.CreateRect("StepRow", parent);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
        CurugUIFactory.AddHLayout(row.gameObject, 8f, 0, 0, 0, 0, TextAnchor.MiddleLeft, true, true, false, false);
        CurugUIFactory.CreateIcon("Ic", row, icSprite, icCol, 16f);
        TMP_Text t = CurugUIFactory.CreateText("Txt", row, text, 12.5f, theme.inkPrimary, sprites.GetSans(medium: true));
        t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        return t;
    }

    // ==================== 05C: OFFLINE & CACHE LOKAL ====================

    private void BuildOfflineCacheView(Transform parent)
    {
        Image bg = CurugUIFactory.CreatePanel("Screen05C_OfflineCache", parent, null, theme.highlandMist, sliced: false, raycast: true);
        CurugUIFactory.StretchFill(bg.rectTransform);
        offlineRoot = bg.gameObject;
        offlineCanvasGroup = CurugUIFactory.AttachSubCanvas(offlineRoot);

        RectTransform safe = CurugUIFactory.CreateRect("SafeArea", bg.transform);
        CurugUIFactory.StretchFill(safe);
        safe.gameObject.AddComponent<SafeAreaContainer>();

        Button backBtn = CurugUIFactory.CreateCircleIconButton("BtnOfflineBack", safe, sprites, sprites.iconBack, theme.softNeutral, theme.inkPrimary, 48f, () => appState.GoBack(), iconSize: 20f);
        RectTransform brt = backBtn.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(0f, 1f);
        brt.pivot = new Vector2(0f, 1f);
        brt.anchoredPosition = new Vector2(18f, -14f);

        Image card = CurugUIFactory.CreatePanel("OfflineCard", safe, sprites.rounded28, theme.pureCloud, sliced: true);
        CurugUIFactory.AddBorderOverlay(card.transform, sprites.outline28, theme.borderLight);
        RectTransform crt = card.rectTransform;
        crt.anchorMin = new Vector2(0f, 0.5f);
        crt.anchorMax = new Vector2(1f, 0.5f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.offsetMin = new Vector2(22f, -210f);
        crt.offsetMax = new Vector2(-22f, 210f);

        CurugUIFactory.AddVLayout(card.gameObject, 14f, 24, 24, 24, 24, true, true, true, false);

        RectTransform hdr = CurugUIFactory.CreateRect("Hdr", card.transform);
        hdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
        CurugUIFactory.AddHLayout(hdr.gameObject, 12f, 0, 0, 0, 0, TextAnchor.MiddleLeft, true, true, false, false);

        Image wBox = CurugUIFactory.CreatePanel("WarnIconBox", hdr, sprites.rounded16, theme.warnSurface, sliced: true);
        LayoutElement wLe = wBox.gameObject.AddComponent<LayoutElement>();
        wLe.preferredWidth = 48f; wLe.preferredHeight = 48f;
        Image wIc = CurugUIFactory.CreateIcon("Ic", wBox.transform, sprites.iconWifiOff, theme.warnIcon, 22f);
        wIc.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        wIc.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        RectTransform tc = CurugUIFactory.CreateRect("TC", hdr);
        tc.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        CurugUIFactory.AddVLayout(tc.gameObject, 2f, 0, 0, 0, 0, true, true, true, false);
        CurugUIFactory.CreateText("T", tc, "Sinyal Internet Terputus", 18f, theme.inkPrimary, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 23f;
        CurugUIFactory.CreateText("S", tc, "Mode Cache Lokal Aktif", 12.5f, theme.warnIcon, sprites.GetSans(semiBold: true)).gameObject.AddComponent<LayoutElement>().preferredHeight = 17f;

        offlineBodyText = CurugUIFactory.CreateText("Body", card.transform, "Tidak dapat menjangkau server Open-Meteo di kawasan pegunungan. Aplikasi otomatis memuat data cuaca terakhir yang tersimpan agar diorama AR tetap berjalan.", 13f, theme.inkSecondary, sprites.GetSans(), wrap: true);
        offlineBodyText.gameObject.AddComponent<LayoutElement>().preferredHeight = 70f;

        Image cacheBox = CurugUIFactory.CreatePanel("CacheSummary", card.transform, sprites.rounded16, theme.highlandMist, sliced: true, raycast: true);
        CurugUIFactory.AddBorderOverlay(cacheBox.transform, sprites.outline16, theme.borderLight);
        cacheBox.gameObject.AddComponent<LayoutElement>().preferredHeight = 68f;
        CurugUIFactory.AddVLayout(cacheBox.gameObject, 4f, 14, 14, 12, 12, true, true, true, false);
        offlineCacheMeta = CurugUIFactory.CreateText("Meta", cacheBox.transform, "Cache terakhir · 0 menit lalu (batas 3 jam)", 11.5f, theme.inkMuted, sprites.GetSans());
        offlineCacheMeta.gameObject.AddComponent<LayoutElement>().preferredHeight = 15f;
        offlineCacheValues = CurugUIFactory.CreateText("Vals", cacheBox.transform, "Gerimis · 21.9°C · Kelembapan 99%", 13f, theme.inkPrimary, sprites.GetMono(semiBold: true));
        offlineCacheValues.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;
        cacheBox.gameObject.AddComponent<Button>().onClick.AddListener(() => appState.ReturnHome());

        CurugUIFactory.CreatePillButton("BtnRetry", card.transform, sprites, "Coba Muat Ulang Satelit", theme.basaltForest, theme.darkTextPrimary, sprites.GetSans(semiBold: true), 48f, () => controller.StartSatelliteSync(), sprites.iconRefresh, theme.darkTextPrimary, fontSize: 13.5f);
        CurugUIFactory.CreatePillButton("BtnManual", card.transform, sprites, "Lanjut dengan Mode Manual", theme.fernLime, theme.fernInkDark, sprites.GetSans(semiBold: true), 48f, () => appState.NavigateTo(CurugScreenId.NightSimulation), sprites.iconSliders, theme.fernInkDark, fontSize: 13.5f);

        offlineRoot.SetActive(false);
    }
}
