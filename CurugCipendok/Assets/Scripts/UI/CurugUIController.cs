using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Orchestrator utama UI produksi Curug Cipendok AR (Canvas 390x844 reference, Match Width/Height).
/// Mengikat CurugAppState dan 5 modul layar (Home, AR Camera, Scale/Microclimate, Night Simulation,
/// System States) secara langsung ke WeatherManager, CurugTimeOfDay, CurugWeatherVisuals, CurugWaterFX,
/// ARPlacementController, CurugARSessionMonitor, dan CurugCaptureService tanpa duplikasi sistem.
/// </summary>
public class CurugUIController : MonoBehaviour
{
    public static CurugUIController Instance { get; private set; }
    public static bool HasActiveInstance => Instance != null && Instance.isActiveAndEnabled;

    [Header("Design System Assets")]
    public CurugTheme theme;
    public CurugSpriteLibrary spriteLibrary;

    [Header("Optional Scene System References (Auto-Resolved if Null)")]
    public WeatherManager weatherManager;
    public ARPlacementController arPlacementController;
    public CurugARSessionMonitor arSessionMonitor;
    public CurugCaptureService captureService;

    [Header("Startup Mode")]
    [Tooltip("Jika aktif, mulai dari Screen 01 Beranda Ekosistem seperti prototipe Figma.")]
    public CurugScreenId initialScreen = CurugScreenId.Home;

    public CurugAppState AppState { get; private set; }

    private Canvas rootCanvas;
    private CanvasGroup rootCanvasGroup;
    private CurugUIAnimator uiAnimator;
    private HomeEcosystemScreen homeScreen;
    private ARCameraAtmosphereScreen arScreen;
    private ScaleMicroclimateScreen scaleScreen;
    private NightSimulationScreen simulationScreen;
    private SystemStatesController systemStates;

    private CurugWeatherVisuals cachedVisuals;
    private CurugTimeOfDay cachedTimeOfDay;
    private CurugWaterFX cachedWaterFX;
    private float currentFxScale = 1.60f;
    private float resolveTimer;

    private static readonly float[] ScalePresets = { 0.3f, 0.6f, 1.2f, 2.4f };
    private static readonly float[] FxPresets = { 1.0f, 1.6f, 2.2f };

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Target 60 FPS di Android ARCore & cegah layar mati saat pengguna memindai/menjelajahi diorama
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        if (theme == null) theme = CurugTheme.CreateRuntimeDefault();
        if (spriteLibrary == null) spriteLibrary = ScriptableObject.CreateInstance<CurugSpriteLibrary>();
        AppState = new CurugAppState();

        EnsureCoreServices();
        BuildRootCanvasAndScreens();
        SubscribeEvents();
    }

    void Start()
    {
        ResolveDynamicDioramaComponents();

        // Jika di CurugPreview.unity (non-AR), kaitkan diorama yang sudah ada ke ARPlacementController
        // agar Vertical Scale Ruler (0.15 M - 2.4 M) dan Orbit 360 bekerja identik dengan scene AR!
        if (arPlacementController != null && !arPlacementController.IsPlaced && cachedVisuals != null)
        {
            if (arSessionMonitor == null || arSessionMonitor.CurrentStatus == ARHealthStatus.PreviewMode)
            {
                arPlacementController.AttachExistingDiorama(cachedVisuals.gameObject);
            }
        }

        if (initialScreen != CurugScreenId.Home)
        {
            AppState.NavigateTo(initialScreen, pushHistory: false);
        }

        ApplyActiveScreenVisibility(AppState.CurrentScreen, instant: true);
        RefreshAllScreens();
    }

    void OnDestroy()
    {
        UnsubscribeEvents();
        if (Instance == this)
        {
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            Instance = null;
        }
    }

    void Update()
    {
        // Tangani tombol Back Android / Escape keyboard secara konsisten
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            AppState.GoBack();
        }

        // Re-resolve komponen yang di-spawn saat runtime (CurugCipendok_AR di-Instantiate oleh ARPlacementController)
        if (cachedVisuals == null || cachedTimeOfDay == null || cachedWaterFX == null)
        {
            resolveTimer += Time.unscaledDeltaTime;
            if (resolveTimer >= 0.4f)
            {
                resolveTimer = 0f;
                ResolveDynamicDioramaComponents();
                RefreshAllScreens();
            }
        }
    }

    private void EnsureCoreServices()
    {
        if (weatherManager == null) weatherManager = WeatherManager.Instance != null ? WeatherManager.Instance : FindFirstObjectByType<WeatherManager>();
        if (arPlacementController == null) arPlacementController = FindFirstObjectByType<ARPlacementController>();

        if (arSessionMonitor == null) arSessionMonitor = FindFirstObjectByType<CurugARSessionMonitor>();
        if (arSessionMonitor == null)
        {
            arSessionMonitor = gameObject.AddComponent<CurugARSessionMonitor>();
            arSessionMonitor.placementController = arPlacementController;
        }

        if (captureService == null) captureService = FindFirstObjectByType<CurugCaptureService>();
        if (captureService == null) captureService = gameObject.AddComponent<CurugCaptureService>();

        uiAnimator = GetComponent<CurugUIAnimator>();
        if (uiAnimator == null) uiAnimator = gameObject.AddComponent<CurugUIAnimator>();

        // Pastikan EventSystem tersedia agar UI touch tidak bocor ke AR Raycast
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
    }

    private void BuildRootCanvasAndScreens()
    {
        GameObject canvasGo = new GameObject("CurugProductionCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        canvasGo.layer = 5;
        canvasGo.transform.SetParent(transform, false);

        rootCanvas = canvasGo.GetComponent<Canvas>();
        rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        rootCanvas.sortingOrder = 50;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(390f, 844f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        rootCanvasGroup = canvasGo.GetComponent<CanvasGroup>();

        homeScreen = gameObject.AddComponent<HomeEcosystemScreen>();
        homeScreen.Build(this, canvasGo.transform, theme, spriteLibrary, AppState);

        arScreen = gameObject.AddComponent<ARCameraAtmosphereScreen>();
        arScreen.Build(this, canvasGo.transform, theme, spriteLibrary, AppState);

        scaleScreen = gameObject.AddComponent<ScaleMicroclimateScreen>();
        scaleScreen.Build(this, canvasGo.transform, theme, spriteLibrary, AppState);

        simulationScreen = gameObject.AddComponent<NightSimulationScreen>();
        simulationScreen.Build(this, canvasGo.transform, theme, spriteLibrary, AppState);

        systemStates = gameObject.AddComponent<SystemStatesController>();
        systemStates.Build(this, canvasGo.transform, theme, spriteLibrary, AppState);
    }

    private void SubscribeEvents()
    {
        AppState.OnScreenChanged += HandleScreenChanged;
        AppState.OnHomeTabChanged += _ => { homeScreen?.RefreshLayoutState(); RefreshAllScreens(); };
        AppState.OnHomeCardsToggled += () => homeScreen?.RefreshLayoutState();
        AppState.OnARSheetModeChanged += _ => RefreshAllScreens();
        AppState.OnOrbitHighlightChanged += _ => RefreshAllScreens();

        if (weatherManager != null)
        {
            weatherManager.OnWeatherChanged += HandleWeatherChanged;
            weatherManager.OnSyncStateChanged += HandleSyncStateChanged;
        }
        if (arPlacementController != null)
        {
            arPlacementController.OnPlacementStateChanged += HandlePlacementChanged;
            arPlacementController.OnScaleWidthChanged += _ => RefreshAllScreens();
            arPlacementController.OnOrbitChanged += _ => RefreshAllScreens();
            arPlacementController.OnPlaneCountChanged += _ => RefreshAllScreens();
        }
        if (arSessionMonitor != null)
        {
            arSessionMonitor.OnStatusChanged += (_, __) => RefreshAllScreens();
        }
    }

    private void UnsubscribeEvents()
    {
        if (weatherManager != null)
        {
            weatherManager.OnWeatherChanged -= HandleWeatherChanged;
            weatherManager.OnSyncStateChanged -= HandleSyncStateChanged;
        }
        if (arPlacementController != null)
        {
            arPlacementController.OnPlacementStateChanged -= HandlePlacementChanged;
        }
        if (cachedVisuals != null)
        {
            cachedVisuals.OnAudioMutedChanged -= HandleAudioMutedChanged;
        }
        if (cachedTimeOfDay != null)
        {
            cachedTimeOfDay.OnTimeOfDayUpdated -= HandleTimeUpdated;
        }
    }

    private void ResolveDynamicDioramaComponents()
    {
        if (cachedVisuals == null)
        {
            cachedVisuals = (weatherManager != null && weatherManager.weatherVisuals != null)
                ? weatherManager.weatherVisuals
                : FindFirstObjectByType<CurugWeatherVisuals>();
            if (cachedVisuals != null)
            {
                cachedVisuals.OnAudioMutedChanged -= HandleAudioMutedChanged;
                cachedVisuals.OnAudioMutedChanged += HandleAudioMutedChanged;
            }
        }

        if (cachedTimeOfDay == null)
        {
            cachedTimeOfDay = CurugTimeOfDay.Instance != null
                ? CurugTimeOfDay.Instance
                : (cachedVisuals != null ? cachedVisuals.timeOfDay : FindFirstObjectByType<CurugTimeOfDay>());
            if (cachedTimeOfDay != null)
            {
                cachedTimeOfDay.OnTimeOfDayUpdated -= HandleTimeUpdated;
                cachedTimeOfDay.OnTimeOfDayUpdated += HandleTimeUpdated;
            }
        }

        if (cachedWaterFX == null)
        {
            cachedWaterFX = cachedVisuals != null
                ? cachedVisuals.GetComponentInChildren<CurugWaterFX>(true)
                : FindFirstObjectByType<CurugWaterFX>();
            if (cachedWaterFX != null) currentFxScale = cachedWaterFX.fxScale;
        }
    }

    // ==================== EVENT HANDLERS ====================

    private void HandleScreenChanged(CurugScreenId prev, CurugScreenId next)
    {
        ApplyActiveScreenVisibility(next);
        RefreshAllScreens();
    }

    private void HandleWeatherChanged(WeatherManager wm)
    {
        RefreshAllScreens();
    }

    private void HandleSyncStateChanged(WeatherSyncState syncState)
    {
        if (AppState.CurrentScreen == CurugScreenId.SatelliteSync)
        {
            if (syncState == WeatherSyncState.Live)
            {
                AppState.NavigateTo(CurugScreenId.ARCamera, pushHistory: false);
            }
            else if (syncState == WeatherSyncState.CachedOffline || syncState == WeatherSyncState.OfflineNoCache)
            {
                AppState.NavigateTo(CurugScreenId.OfflineCache, pushHistory: false);
            }
        }
        RefreshAllScreens();
    }

    private void HandlePlacementChanged(bool placed)
    {
        ResolveDynamicDioramaComponents();
        if (placed && AppState.CurrentScreen == CurugScreenId.ARScanning)
        {
            AppState.SetARSheetMode(ARSheetMode.MarkerDetected);
            AppState.NavigateTo(CurugScreenId.ARCamera, pushHistory: false);
        }
        RefreshAllScreens();
    }

    private void HandleAudioMutedChanged(bool muted) => RefreshAllScreens();
    private void HandleTimeUpdated(TimeOfDayPeriod p, int h, int m, bool manual) => RefreshAllScreens();

    private void ApplyActiveScreenVisibility(CurugScreenId active, bool instant = false)
    {
        homeScreen?.SetScreenVisible(active, uiAnimator, instant);
        arScreen?.SetVisible(active == CurugScreenId.ARCamera, uiAnimator, instant);
        scaleScreen?.SetVisible(active == CurugScreenId.ScaleMicroclimate, uiAnimator, instant);
        simulationScreen?.SetVisible(active == CurugScreenId.NightSimulation, uiAnimator, instant);
        systemStates?.SetActiveScreen(active, uiAnimator, instant);

        if (arPlacementController != null)
        {
            arPlacementController.InputEnabled =
                active == CurugScreenId.ARCamera ||
                active == CurugScreenId.ARScanning ||
                active == CurugScreenId.ScaleMicroclimate ||
                active == CurugScreenId.NightSimulation;
        }
    }

    public void RefreshAllScreens()
    {
        homeScreen?.RefreshData(weatherManager, cachedTimeOfDay, currentFxScale);
        arScreen?.Refresh(weatherManager, cachedTimeOfDay, cachedVisuals, arPlacementController, currentFxScale);
        scaleScreen?.Refresh(weatherManager, cachedTimeOfDay, arPlacementController, currentFxScale);
        simulationScreen?.Refresh(weatherManager, cachedTimeOfDay, cachedVisuals);
        systemStates?.Refresh(weatherManager, cachedTimeOfDay, arPlacementController, arSessionMonitor);
    }

    // ==================== ACTION COMMANDS CALLED BY SCREENS ====================

    public void OpenARCameraExperience()
    {
        arSessionMonitor?.EvaluateStatus();
        ARHealthStatus status = arSessionMonitor != null ? arSessionMonitor.CurrentStatus : ARHealthStatus.PreviewMode;

        if (status == ARHealthStatus.NeedsPermission || status == ARHealthStatus.Unsupported)
        {
            AppState.NavigateTo(CurugScreenId.ARScanning);
            return;
        }

        if (arPlacementController != null && !arPlacementController.IsPlaced && status == ARHealthStatus.Scanning)
        {
            AppState.NavigateTo(CurugScreenId.ARScanning);
            return;
        }

        AppState.SetARSheetMode(ARSheetMode.WeatherControl);
        AppState.NavigateTo(CurugScreenId.ARCamera);
    }

    public void OpenARScanning()
    {
        arSessionMonitor?.EvaluateStatus();
        AppState.NavigateTo(CurugScreenId.ARScanning);
    }

    public void HandleARScanAction()
    {
        arSessionMonitor?.EvaluateStatus();
        ARHealthStatus st = arSessionMonitor != null ? arSessionMonitor.CurrentStatus : ARHealthStatus.PreviewMode;

        if (st == ARHealthStatus.NeedsPermission)
        {
            arSessionMonitor.RequestCameraPermission();
            return;
        }
        if (st == ARHealthStatus.Unsupported)
        {
            AppState.NavigateTo(CurugScreenId.NightSimulation);
            return;
        }

        if (arPlacementController != null)
        {
            arPlacementController.PlaceAtScreenCenterOrFallback();
            ResolveDynamicDioramaComponents();
        }
        AppState.SetARSheetMode(ARSheetMode.MarkerDetected);
        AppState.NavigateTo(CurugScreenId.ARCamera);
    }

    public void LockCurrentPlacement()
    {
        if (arPlacementController != null) arPlacementController.SetPlacementLocked(true);
    }

    public void ResetAndRescanAR()
    {
        if (arSessionMonitor != null) arSessionMonitor.ResetARSession();
        else if (arPlacementController != null) arPlacementController.ResetPlacement();
        cachedVisuals = null;
        cachedTimeOfDay = null;
        cachedWaterFX = null;
        AppState.NavigateTo(CurugScreenId.ARScanning);
    }

    public void StartSatelliteSync()
    {
        AppState.NavigateTo(CurugScreenId.SatelliteSync);
        if (weatherManager != null)
        {
            weatherManager.RefreshWeatherNow();
        }
        RefreshAllScreens();
    }

    public void SetWeatherManually(WeatherState state)
    {
        ResolveDynamicDioramaComponents();
        if (weatherManager != null)
            weatherManager.SetWeatherManually((int)state);
        else if (cachedVisuals != null)
            cachedVisuals.ApplyWeatherState(state);
        RefreshAllScreens();
    }

    public void SetTimeManually(TimeOfDayPeriod period)
    {
        ResolveDynamicDioramaComponents();
        if (cachedTimeOfDay != null)
            cachedTimeOfDay.SetTimeManually(period);
        RefreshAllScreens();
    }

    public void ResumeAutoSatelliteAndWib()
    {
        ResolveDynamicDioramaComponents();
        if (weatherManager != null) weatherManager.ResumeAutomatic();
        if (cachedTimeOfDay != null) cachedTimeOfDay.ResumeAutomaticTime();
        RefreshAllScreens();
    }

    public void ResetSimulationToDefault()
    {
        SetWeatherManually(WeatherState.Cerah);
        SetTimeManually(TimeOfDayPeriod.Siang);
        SetDioramaScaleMeters(0.6f);
        SetFxScaleAbsolute(1.60f);
        RefreshAllScreens();
    }

    public void ToggleAudioMute()
    {
        ResolveDynamicDioramaComponents();
        if (cachedVisuals != null) cachedVisuals.ToggleAudioMute();
        RefreshAllScreens();
    }

    public void SetDioramaScaleMeters(float meters)
    {
        float clamped = ARPlacementController.ClampWidthMeters(meters);
        if (arPlacementController != null)
            arPlacementController.SetTargetWidthMeters(clamped);
        RefreshAllScreens();
    }

    public void CycleScalePreset()
    {
        float cur = arPlacementController != null ? arPlacementController.CurrentWidthMeters : 0.6f;
        float next = ScalePresets[0];
        for (int i = 0; i < ScalePresets.Length; i++)
        {
            if (ScalePresets[i] > cur + 0.08f)
            {
                next = ScalePresets[i];
                break;
            }
        }
        SetDioramaScaleMeters(next);
    }

    public void OrbitDiorama(float deltaDegrees)
    {
        if (arPlacementController != null) arPlacementController.OrbitByDegrees(deltaDegrees);
        RefreshAllScreens();
    }

    public void ResetDioramaOrbit()
    {
        if (arPlacementController != null) arPlacementController.ResetOrbit();
        RefreshAllScreens();
    }

    public void AdjustFxScale(float delta)
    {
        SetFxScaleAbsolute(currentFxScale + delta);
    }

    public void CycleFxScalePreset()
    {
        float next = FxPresets[0];
        for (int i = 0; i < FxPresets.Length; i++)
        {
            if (FxPresets[i] > currentFxScale + 0.1f)
            {
                next = FxPresets[i];
                break;
            }
        }
        SetFxScaleAbsolute(next);
    }

    public void SetFxScaleAbsolute(float value)
    {
        ResolveDynamicDioramaComponents();
        currentFxScale = Mathf.Clamp(value, 0.4f, 3.0f);
        if (cachedWaterFX != null) cachedWaterFX.SetFxScale(currentFxScale);
        RefreshAllScreens();
    }

    public void CaptureARPhoto(Action<CaptureResult> onCompleted)
    {
        ResolveDynamicDioramaComponents();
        string weatherLabel = weatherManager != null ? weatherManager.CurrentState.ToString() : "AR";
        string timeLabel = cachedTimeOfDay != null ? cachedTimeOfDay.CurrentPeriod.ToString() : "WIB";
        if (captureService != null)
        {
            captureService.CaptureARSnapshot(rootCanvasGroup, $"{weatherLabel} {timeLabel}", onCompleted);
        }
        else
        {
            onCompleted?.Invoke(new CaptureResult(false, string.Empty, "Layanan tangkapan layar tidak tersedia."));
        }
    }
}
