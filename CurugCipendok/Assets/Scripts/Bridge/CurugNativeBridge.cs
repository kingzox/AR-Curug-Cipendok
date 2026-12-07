using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

/// <summary>
/// Jembatan komunikasi dua arah antara shell Android Kotlin (Jetpack Compose)
/// dan runtime 3D/AR Unity (Unity as a Library).
/// Menjaga kesiapan kamera ARCore (background rendering mode + izin kamera Android),
/// meneruskan perintah kontrol dari UI native ke sistem diorama Curug Cipendok,
/// dan mengirimkan snapshot status terkini dalam format JSON ke Android.
/// </summary>
public class CurugNativeBridge : MonoBehaviour
{
    public const string ReceiverClassName = "com.curugcipendok.app.bridge.UnityBridgeReceiver";
    public const string ViewModeDiorama3D = "diorama3d";
    public const string ViewModeARCamera = "arcamera";
    public const float ARCoreFallbackTimeoutSeconds = 5.0f;
    public static readonly Color FallbackBackgroundColor = Color.white;

    public static CurugNativeBridge Instance { get; private set; }

    [Header("Core Scene Services (Auto-Resolved if Null)")]
    public WeatherManager weatherManager;
    public ARPlacementController arPlacementController;
    public CurugARSessionMonitor arSessionMonitor;
    public CurugCaptureService captureService;

    [Header("ARCore Camera Components (Auto-Resolved if Null)")]
    public ARSession arSession;
    public ARCameraManager arCameraManager;
    public ARCameraBackground arCameraBackground;

    [Serializable]
    public struct NativeStateSnapshot
    {
        public string arStatus;
        public string arMessage;
        public bool isPlaced;
        public bool isLocked;
        public int planeCount;
        public float scaleMeters;
        public float yawDegrees;
        public string weatherState;
        public string weatherSource;
        public string syncState;
        public float temperatureC;
        public float humidityPercent;
        public float rainMmPerHour;
        public float windKmh;
        public bool weatherManual;
        public string timePeriod;
        public string formattedWib;
        public bool timeManual;
        public float fxScale;
        public bool audioMuted;
        public int cacheAgeMinutes;
        public bool hasValidCache;
        public string lastError;
    }

    [Serializable]
    public struct NativeCapturePayload
    {
        public bool success;
        public string filePath;
        public string message;
    }

    private CurugWeatherVisuals cachedVisuals;
    private CurugTimeOfDay cachedTimeOfDay;
    private CurugWaterFX cachedWaterFX;

    private WeatherState? pendingWeather;
    private TimeOfDayPeriod? pendingTime;
    private float? pendingFxScale;
    private bool? pendingAudioMuted;

    private float currentFxScale = 1.60f;
    private float resolveTimer;
    private float permissionPollTimer;
    private bool restartSessionPending;
    private TrackedPoseDriver trackedPoseDriver;
    private ARPlaneManager arPlaneManager;
    private bool isSceneActive;
    private bool isLiveCameraMode;
    private bool hasArCoreCameraFrame;
    private float arCameraWaitTimer;
    private WebCamTexture fallbackWebCam;
    private GameObject webcamQuadGo;
    private Material webcamQuadMat;
    private Coroutine fallbackWebCamCoroutine;
    private bool isStartingFallbackWebCam;
    private bool fallbackWebCamFailed;
    private bool IsFallbackWebCamActive => fallbackWebCam != null && fallbackWebCam.isPlaying;
#if UNITY_ANDROID && !UNITY_EDITOR
    private bool lastKnownCameraPermission;
#endif

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        gameObject.name = nameof(CurugNativeBridge);

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        // Aplikasi dibuka pada Home 2D: senyapkan AudioListener dan nonaktifkan kamera sampai layar 3D/AR dibuka
        isSceneActive = false;
        isLiveCameraMode = false;
        AudioListener.pause = true;

        EnsureServices();
        ApplyViewMode();
        SubscribeEvents();
    }

    void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        lastKnownCameraPermission = Permission.HasUserAuthorizedPermission(Permission.Camera);
#endif
        ApplyViewMode();
        ResolveDynamicDioramaComponents();
        arSessionMonitor?.EvaluateStatus();

        SendToAndroid("ready", SerializeStateSnapshot(BuildStateSnapshot()));
        EmitStateSnapshot();
    }

    void OnDestroy()
    {
        UnsubscribeEvents();
        StopFallbackWebCam(destroyObjects: true);
        AudioListener.pause = false;
        if (Instance == this)
        {
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            Instance = null;
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            AudioListener.pause = true;
            StopFallbackWebCam();
            return;
        }

        AudioListener.pause = !isSceneActive;
        if (!restartSessionPending && !isStartingFallbackWebCam)
        {
            ApplyViewMode();
        }
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) return;
        if (!restartSessionPending && !isStartingFallbackWebCam)
        {
            ApplyViewMode();
        }
        CheckCameraPermissionTransition();
        arSessionMonitor?.EvaluateStatus();
        EmitStateSnapshot();
    }

    void Update()
    {
        if (isSceneActive && (cachedVisuals == null || cachedTimeOfDay == null || cachedWaterFX == null))
        {
            resolveTimer += Time.unscaledDeltaTime;
            if (resolveTimer >= 0.4f)
            {
                resolveTimer = 0f;
                if (ResolveDynamicDioramaComponents())
                {
                    EmitStateSnapshot();
                }
            }
        }

        permissionPollTimer += Time.unscaledDeltaTime;
        if (permissionPollTimer >= 0.5f)
        {
            permissionPollTimer = 0f;
            CheckCameraPermissionTransition();
        }

        if (isSceneActive && isLiveCameraMode)
        {
            if (IsFallbackWebCamActive)
            {
                UpdateFallbackWebCamQuadLayout();
            }
            else if (!hasArCoreCameraFrame &&
                     !isStartingFallbackWebCam &&
                     !fallbackWebCamFailed &&
                     !restartSessionPending &&
                     HasAndroidCameraPermission())
            {
                arCameraWaitTimer += Time.unscaledDeltaTime;
                if (ShouldTriggerFallbackWebCam(
                        ARSession.state,
                        arCameraWaitTimer,
                        hasCameraPermission: true,
                        hasArCoreFrame: false))
                {
                    TriggerFallbackWebCam();
                }
            }
        }
    }

    // ==================== LIFECYCLE & CAMERA GUARD ====================

    private void EnsureServices()
    {
        if (weatherManager == null)
        {
            weatherManager = WeatherManager.Instance != null
                ? WeatherManager.Instance
                : FindFirstObjectByType<WeatherManager>(FindObjectsInactive.Include);
        }

        if (arPlacementController == null)
        {
            arPlacementController = FindFirstObjectByType<ARPlacementController>(FindObjectsInactive.Include);
        }

        if (arSession == null)
        {
            arSession = FindFirstObjectByType<ARSession>(FindObjectsInactive.Include);
        }

        if (arCameraManager == null)
        {
            arCameraManager = FindFirstObjectByType<ARCameraManager>(FindObjectsInactive.Include);
        }

        if (arCameraBackground == null)
        {
            arCameraBackground = arCameraManager != null
                ? arCameraManager.GetComponent<ARCameraBackground>()
                : FindFirstObjectByType<ARCameraBackground>(FindObjectsInactive.Include);
        }

        if (trackedPoseDriver == null)
        {
            Camera cam = ResolveMainCamera();
            if (cam != null)
            {
                trackedPoseDriver = cam.GetComponent<TrackedPoseDriver>();
            }
            if (trackedPoseDriver == null)
            {
                trackedPoseDriver = FindFirstObjectByType<TrackedPoseDriver>(FindObjectsInactive.Include);
            }
        }

        if (arPlaneManager == null)
        {
            arPlaneManager = (arPlacementController != null && arPlacementController.planeManager != null)
                ? arPlacementController.planeManager
                : FindFirstObjectByType<ARPlaneManager>(FindObjectsInactive.Include);
        }

        if (arSessionMonitor == null)
        {
            arSessionMonitor = GetComponent<CurugARSessionMonitor>();
            if (arSessionMonitor == null)
            {
                arSessionMonitor = FindFirstObjectByType<CurugARSessionMonitor>(FindObjectsInactive.Include);
            }
            if (arSessionMonitor == null)
            {
                arSessionMonitor = gameObject.AddComponent<CurugARSessionMonitor>();
            }
        }
        arSessionMonitor.arSession = arSession;
        arSessionMonitor.placementController = arPlacementController;

        if (captureService == null)
        {
            captureService = GetComponent<CurugCaptureService>();
            if (captureService == null)
            {
                captureService = FindFirstObjectByType<CurugCaptureService>(FindObjectsInactive.Include);
            }
            if (captureService == null)
            {
                captureService = gameObject.AddComponent<CurugCaptureService>();
            }
        }
    }

    private Camera ResolveMainCamera()
    {
        if (arCameraManager != null)
        {
            Camera cam = arCameraManager.GetComponent<Camera>();
            if (cam != null) return cam;
        }
        return Camera.main;
    }

    private static bool HasAndroidCameraPermission()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return Permission.HasUserAuthorizedPermission(Permission.Camera);
#else
        return true;
#endif
    }

    private void DisableARSubsystems()
    {
        if (arCameraBackground != null) arCameraBackground.enabled = false;
        if (arCameraManager != null) arCameraManager.enabled = false;
        if (arPlaneManager != null) arPlaneManager.enabled = false;
        if (trackedPoseDriver != null) trackedPoseDriver.enabled = false;
        if (arSession != null) arSession.enabled = false;
    }

    private void ApplyViewMode()
    {
        EnsureServices();

        Camera cam = ResolveMainCamera();
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FallbackBackgroundColor;
            cam.allowMSAA = false;
            cam.allowHDR = false;
        }

        AudioListener.pause = !isSceneActive;
        arPlacementController?.SetDioramaVisible(isSceneActive);

        if (!isSceneActive)
        {
            StopFallbackWebCam();
            DisableARSubsystems();
            return;
        }

        if (!isLiveCameraMode)
        {
            // Mode Diorama 3D: background putih bersih, kamera mati, pose kamera terkunci stabil
            StopFallbackWebCam();
            DisableARSubsystems();

            if (cam != null)
            {
                cam.transform.localPosition = Vector3.zero;
                cam.transform.localRotation = Quaternion.identity;
            }

            arPlacementController?.SetViewMode(diorama3DMode: true);
            if (arPlacementController != null && !arPlacementController.IsPlaced)
            {
                arPlacementController.PlaceAtScreenCenterOrFallback();
                ResolveDynamicDioramaComponents();
            }
            else
            {
                arPlacementController?.CenterDioramaForFixedCamera();
            }
            return;
        }

        // Jangan pernah mengaktifkan ARSession sebelum izin kamera Android benar-benar disetujui
        // (mencegah UnityAndroidPermissions.RequestPermissionAsync memanggil FragmentTransaction.commit setelah onSaveInstanceState)
        if (!HasAndroidCameraPermission())
        {
            StopFallbackWebCam();
            DisableARSubsystems();
            return;
        }

        // Bila fallback WebCamTexture sudah aktif atau sedang dinyalakan, jangan nyalakan ulang ARSession agar Camera2 tidak bentrok
        if (IsFallbackWebCamActive || isStartingFallbackWebCam)
        {
            arPlacementController?.SetViewMode(diorama3DMode: false);
            return;
        }

        // Mode Kamera AR: tracking aktif, kamera nyata (ARCore atau WebCamTexture fallback setelah ARCore nonaktif)
        arCameraWaitTimer = 0f;
        fallbackWebCamFailed = false;
        arPlacementController?.SetViewMode(diorama3DMode: false);

        try
        {
            if (arSession != null)
            {
                arSession.attemptUpdate = false;
                if (!arSession.enabled) arSession.enabled = true;
            }
            if (trackedPoseDriver != null) trackedPoseDriver.enabled = true;
            if (arPlaneManager != null) arPlaneManager.enabled = true;

            EnsureARCameraReady();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[CurugNativeBridge] Gagal mengaktifkan ARCore, beralih ke fallback kamera: {ex.Message}");
            TriggerFallbackWebCam();
        }

        if (arPlacementController != null && arPlacementController.IsPlaced && !arPlacementController.HasActiveARAnchor)
        {
            arPlacementController.CenterDioramaForFixedCamera();
        }
    }

    private void EnsureARCameraReady()
    {
        if (!isSceneActive || !isLiveCameraMode || !HasAndroidCameraPermission()) return;
        if (IsFallbackWebCamActive || isStartingFallbackWebCam) return;

        if (arCameraManager != null)
        {
            if (!arCameraManager.enabled)
            {
                arCameraManager.enabled = true;
            }
            arCameraManager.requestedBackgroundRenderingMode = CameraBackgroundRenderingMode.BeforeOpaques;
            Camera cam = arCameraManager.GetComponent<Camera>();
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = FallbackBackgroundColor;
                cam.allowMSAA = false;
                cam.allowHDR = false;
            }
        }

        if (arCameraBackground != null && !IsFallbackWebCamActive)
        {
            arCameraBackground.useCustomMaterial = false;
            if (!arCameraBackground.enabled)
            {
                arCameraBackground.enabled = true;
            }
        }
    }

    private void TriggerFallbackWebCam()
    {
        if (!isActiveAndEnabled || isStartingFallbackWebCam || IsFallbackWebCamActive || fallbackWebCamFailed) return;
        if (!isSceneActive || !isLiveCameraMode || !HasAndroidCameraPermission()) return;
        fallbackWebCamCoroutine = StartCoroutine(StartFallbackWebCamRoutine());
    }

    private IEnumerator StartFallbackWebCamRoutine()
    {
        isStartingFallbackWebCam = true;

        // Matikan penuh ARCore terlebih dahulu lalu tunggu 2 frame agar hardware Camera2 dilepas bersih sebelum WebCamTexture dibuka
        DisableARSubsystems();
        yield return null;
        yield return null;

        if (!isSceneActive || !isLiveCameraMode || !HasAndroidCameraPermission() || hasArCoreCameraFrame)
        {
            isStartingFallbackWebCam = false;
            fallbackWebCamCoroutine = null;
            yield break;
        }

        StartFallbackWebCam();
        isStartingFallbackWebCam = false;
        fallbackWebCamCoroutine = null;
        EmitStateSnapshot();
    }

    private void StartFallbackWebCam()
    {
        if (!isSceneActive || !isLiveCameraMode || IsFallbackWebCamActive) return;

#if UNITY_EDITOR
        return;
#else
        if (!HasAndroidCameraPermission()) return;

        try
        {
            DisableARSubsystems();

            WebCamDevice[] devices = WebCamTexture.devices;
            if (devices == null || devices.Length == 0)
            {
                fallbackWebCamFailed = true;
                return;
            }

            string selectedDevice = devices[0].name;
            for (int i = 0; i < devices.Length; i++)
            {
                if (!devices[i].isFrontFacing)
                {
                    selectedDevice = devices[i].name;
                    break;
                }
            }

            if (fallbackWebCam == null)
            {
                fallbackWebCam = new WebCamTexture(selectedDevice, 1280, 720, 30);
            }
            if (!fallbackWebCam.isPlaying)
            {
                fallbackWebCam.Play();
            }

            EnsureFallbackWebCamQuad();
            UpdateFallbackWebCamQuadLayout();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[CurugNativeBridge] Fallback WebCamTexture gagal dimulai: {ex.Message}");
            fallbackWebCamFailed = true;
            StopFallbackWebCam();
        }
#endif
    }

    private void EnsureFallbackWebCamQuad()
    {
        Camera cam = ResolveMainCamera();
        if (cam == null) return;

        if (webcamQuadGo == null)
        {
            webcamQuadGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            webcamQuadGo.name = "FallbackWebCamQuad";
            Collider col = webcamQuadGo.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }
            webcamQuadGo.transform.SetParent(cam.transform, worldPositionStays: false);
        }

        if (webcamQuadMat == null)
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Unlit/Texture");
            if (unlitShader != null)
            {
                webcamQuadMat = new Material(unlitShader);
                if (webcamQuadMat.HasProperty("_BaseColor"))
                {
                    webcamQuadMat.SetColor("_BaseColor", Color.white);
                }
                if (webcamQuadMat.HasProperty("_Color"))
                {
                    webcamQuadMat.SetColor("_Color", Color.white);
                }
                if (webcamQuadMat.HasProperty("_ZWrite"))
                {
                    webcamQuadMat.SetFloat("_ZWrite", 0f);
                }
                if (webcamQuadMat.HasProperty("_Cull"))
                {
                    webcamQuadMat.SetFloat("_Cull", (float)CullMode.Off);
                }
                webcamQuadMat.renderQueue = 1990;
            }
        }

        if (webcamQuadMat != null && fallbackWebCam != null)
        {
            webcamQuadMat.mainTexture = fallbackWebCam;
            if (webcamQuadMat.HasProperty("_BaseMap"))
            {
                webcamQuadMat.SetTexture("_BaseMap", fallbackWebCam);
            }
        }

        Renderer renderer = webcamQuadGo.GetComponent<Renderer>();
        if (renderer != null && webcamQuadMat != null)
        {
            renderer.sharedMaterial = webcamQuadMat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        webcamQuadGo.SetActive(true);
    }

    private void UpdateFallbackWebCamQuadLayout()
    {
        if (fallbackWebCam == null || !fallbackWebCam.isPlaying || webcamQuadGo == null) return;
        Camera cam = ResolveMainCamera();
        if (cam == null) return;

        int texW = fallbackWebCam.width;
        int texH = fallbackWebCam.height;
        if (texW <= 16 || texH <= 16) return;

        float dist = Mathf.Clamp(cam.farClipPlane * 0.85f, 5f, 17f);
        webcamQuadGo.transform.localPosition = new Vector3(0f, 0f, dist);

        int rot = fallbackWebCam.videoRotationAngle;
        webcamQuadGo.transform.localRotation = Quaternion.Euler(0f, 0f, -rot);

        float frustumH = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float frustumW = frustumH * Mathf.Max(0.1f, cam.aspect);
        bool rotated90 = (rot == 90 || rot == 270);
        float scaleFactor = rotated90
            ? Mathf.Max(frustumH / texW, frustumW / texH)
            : Mathf.Max(frustumW / texW, frustumH / texH);
        scaleFactor *= 1.02f;

        webcamQuadGo.transform.localScale = new Vector3(texW * scaleFactor, texH * scaleFactor, 1f);

        if (webcamQuadMat != null)
        {
            float uvScaleY = fallbackWebCam.videoVerticallyMirrored ? -1f : 1f;
            float uvOffsetY = fallbackWebCam.videoVerticallyMirrored ? 1f : 0f;
            webcamQuadMat.mainTextureScale = new Vector2(1f, uvScaleY);
            webcamQuadMat.mainTextureOffset = new Vector2(0f, uvOffsetY);
            if (webcamQuadMat.HasProperty("_BaseMap"))
            {
                webcamQuadMat.SetTextureScale("_BaseMap", new Vector2(1f, uvScaleY));
                webcamQuadMat.SetTextureOffset("_BaseMap", new Vector2(0f, uvOffsetY));
            }
        }
    }

    private void StopFallbackWebCam(bool destroyObjects = false)
    {
        if (fallbackWebCamCoroutine != null)
        {
            StopCoroutine(fallbackWebCamCoroutine);
            fallbackWebCamCoroutine = null;
        }
        isStartingFallbackWebCam = false;

        if (fallbackWebCam != null)
        {
            try
            {
                if (fallbackWebCam.isPlaying)
                {
                    fallbackWebCam.Stop();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CurugNativeBridge] Stop fallback WebCamTexture warning: {ex.Message}");
            }
            Destroy(fallbackWebCam);
            fallbackWebCam = null;
        }

        if (webcamQuadGo != null)
        {
            if (destroyObjects)
            {
                Destroy(webcamQuadGo);
                webcamQuadGo = null;
            }
            else
            {
                webcamQuadGo.SetActive(false);
            }
        }

        if (destroyObjects && webcamQuadMat != null)
        {
            Destroy(webcamQuadMat);
            webcamQuadMat = null;
        }
    }

    private void HandleARCameraFrameReceived(ARCameraFrameEventArgs args)
    {
        if (args.textures == null || args.textures.Count == 0) return;

        hasArCoreCameraFrame = true;
        if (IsFallbackWebCamActive)
        {
            StopFallbackWebCam();
        }
        if (isSceneActive && isLiveCameraMode && arCameraBackground != null && !arCameraBackground.enabled)
        {
            arCameraBackground.enabled = true;
        }
    }

    private void CheckCameraPermissionTransition()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        bool hasPermission = Permission.HasUserAuthorizedPermission(Permission.Camera);
        if (hasPermission && !lastKnownCameraPermission)
        {
            lastKnownCameraPermission = true;
            if (isSceneActive && isLiveCameraMode)
            {
                TriggerARSessionRestart();
            }
        }
        else if (!hasPermission && lastKnownCameraPermission)
        {
            lastKnownCameraPermission = false;
            StopFallbackWebCam();
            EmitStateSnapshot();
        }
#endif
    }

    private void TriggerARSessionRestart()
    {
        if (restartSessionPending || arSession == null || !isActiveAndEnabled) return;
        if (!isSceneActive || !isLiveCameraMode || !HasAndroidCameraPermission()) return;
        StartCoroutine(RestartARSessionRoutine());
    }

    private IEnumerator RestartARSessionRoutine()
    {
        restartSessionPending = true;
        hasArCoreCameraFrame = false;
        arCameraWaitTimer = 0f;
        fallbackWebCamFailed = false;

        StopFallbackWebCam();
        DisableARSubsystems();

        yield return null;

        if (!isSceneActive || !isLiveCameraMode || !HasAndroidCameraPermission())
        {
            restartSessionPending = false;
            yield break;
        }

        XRGeneralSettings xrGeneral = XRGeneralSettings.Instance;
        XRManagerSettings xrManager = xrGeneral != null ? xrGeneral.Manager : null;
        if (xrManager != null && xrManager.activeLoader == null)
        {
            yield return xrManager.InitializeLoader();
            if (xrManager.activeLoader != null)
            {
                try
                {
                    xrManager.StartSubsystems();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[CurugNativeBridge] StartSubsystems warning: {ex.Message}");
                }
            }
        }

        if (isSceneActive && isLiveCameraMode && HasAndroidCameraPermission())
        {
            try
            {
                if (arSession != null)
                {
                    arSession.attemptUpdate = false;
                    arSession.enabled = true;
                }
                if (trackedPoseDriver != null) trackedPoseDriver.enabled = true;
                if (arPlaneManager != null) arPlaneManager.enabled = true;
                EnsureARCameraReady();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CurugNativeBridge] RestartARSession gagal, beralih ke fallback kamera: {ex.Message}");
                restartSessionPending = false;
                TriggerFallbackWebCam();
                yield break;
            }
        }

        yield return null;

        arSessionMonitor?.EvaluateStatus();
        EmitStateSnapshot();
        restartSessionPending = false;
    }

    // ==================== EVENT SUBSCRIPTIONS ====================

    private void SubscribeEvents()
    {
        if (arCameraManager != null)
        {
            arCameraManager.frameReceived -= HandleARCameraFrameReceived;
            arCameraManager.frameReceived += HandleARCameraFrameReceived;
        }
        if (weatherManager != null)
        {
            weatherManager.OnWeatherChanged -= HandleWeatherChanged;
            weatherManager.OnWeatherChanged += HandleWeatherChanged;
            weatherManager.OnSyncStateChanged -= HandleSyncStateChanged;
            weatherManager.OnSyncStateChanged += HandleSyncStateChanged;
        }

        if (arPlacementController != null)
        {
            arPlacementController.OnPlacementStateChanged -= HandlePlacementChanged;
            arPlacementController.OnPlacementStateChanged += HandlePlacementChanged;
            arPlacementController.OnScaleWidthChanged -= HandleScaleChanged;
            arPlacementController.OnScaleWidthChanged += HandleScaleChanged;
            arPlacementController.OnOrbitChanged -= HandleOrbitChanged;
            arPlacementController.OnOrbitChanged += HandleOrbitChanged;
            arPlacementController.OnPlaneCountChanged -= HandlePlaneCountChanged;
            arPlacementController.OnPlaneCountChanged += HandlePlaneCountChanged;
        }

        if (arSessionMonitor != null)
        {
            arSessionMonitor.OnStatusChanged -= HandleARStatusChanged;
            arSessionMonitor.OnStatusChanged += HandleARStatusChanged;
        }
    }

    private void UnsubscribeEvents()
    {
        if (arCameraManager != null)
        {
            arCameraManager.frameReceived -= HandleARCameraFrameReceived;
        }

        if (weatherManager != null)
        {
            weatherManager.OnWeatherChanged -= HandleWeatherChanged;
            weatherManager.OnSyncStateChanged -= HandleSyncStateChanged;
        }

        if (arPlacementController != null)
        {
            arPlacementController.OnPlacementStateChanged -= HandlePlacementChanged;
            arPlacementController.OnScaleWidthChanged -= HandleScaleChanged;
            arPlacementController.OnOrbitChanged -= HandleOrbitChanged;
            arPlacementController.OnPlaneCountChanged -= HandlePlaneCountChanged;
        }

        if (arSessionMonitor != null)
        {
            arSessionMonitor.OnStatusChanged -= HandleARStatusChanged;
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

    private bool ResolveDynamicDioramaComponents()
    {
        bool resolvedNew = false;

        if (cachedVisuals == null)
        {
            cachedVisuals = (weatherManager != null && weatherManager.weatherVisuals != null)
                ? weatherManager.weatherVisuals
                : FindFirstObjectByType<CurugWeatherVisuals>();

            if (cachedVisuals != null)
            {
                resolvedNew = true;
                cachedVisuals.OnAudioMutedChanged -= HandleAudioMutedChanged;
                cachedVisuals.OnAudioMutedChanged += HandleAudioMutedChanged;

                if (pendingWeather.HasValue && weatherManager == null)
                {
                    cachedVisuals.ApplyWeatherState(pendingWeather.Value);
                }

                if (pendingAudioMuted.HasValue)
                {
                    cachedVisuals.SetAudioMuted(pendingAudioMuted.Value);
                }
            }
        }

        if (cachedTimeOfDay == null)
        {
            cachedTimeOfDay = CurugTimeOfDay.Instance != null
                ? CurugTimeOfDay.Instance
                : (cachedVisuals != null ? cachedVisuals.timeOfDay : FindFirstObjectByType<CurugTimeOfDay>());

            if (cachedTimeOfDay != null)
            {
                resolvedNew = true;
                cachedTimeOfDay.OnTimeOfDayUpdated -= HandleTimeUpdated;
                cachedTimeOfDay.OnTimeOfDayUpdated += HandleTimeUpdated;

                if (pendingTime.HasValue)
                {
                    cachedTimeOfDay.SetTimeManually(pendingTime.Value);
                }
            }
        }

        if (cachedWaterFX == null)
        {
            cachedWaterFX = cachedVisuals != null
                ? cachedVisuals.GetComponentInChildren<CurugWaterFX>(true)
                : FindFirstObjectByType<CurugWaterFX>();

            if (cachedWaterFX != null)
            {
                resolvedNew = true;
                if (pendingFxScale.HasValue)
                {
                    currentFxScale = pendingFxScale.Value;
                    cachedWaterFX.SetFxScale(currentFxScale);
                }
                else
                {
                    currentFxScale = cachedWaterFX.fxScale;
                }
            }
        }

        return resolvedNew;
    }

    private void HandleWeatherChanged(WeatherManager wm) => EmitStateSnapshot();
    private void HandleSyncStateChanged(WeatherSyncState syncState) => EmitStateSnapshot();
    private void HandleScaleChanged(float widthMeters) => EmitStateSnapshot();
    private void HandleOrbitChanged(float yawDegrees) => EmitStateSnapshot();
    private void HandlePlaneCountChanged(int count) => EmitStateSnapshot();
    private void HandleARStatusChanged(ARHealthStatus status, string message) => EmitStateSnapshot();
    private void HandleAudioMutedChanged(bool muted) => EmitStateSnapshot();
    private void HandleTimeUpdated(TimeOfDayPeriod p, int h, int m, bool manual) => EmitStateSnapshot();

    private void HandlePlacementChanged(bool placed)
    {
        ResolveDynamicDioramaComponents();
        EmitStateSnapshot();
    }

    // ==================== COMMANDS FROM KOTLIN (UnitySendMessage) ====================

    public void SetWeather(string value)
    {
        if (!TryParseWeatherState(value, out WeatherState state))
        {
            Debug.LogWarning($"[CurugNativeBridge] SetWeather argumen tidak dikenali: '{value}'");
            return;
        }

        pendingWeather = state;
        ResolveDynamicDioramaComponents();

        if (weatherManager != null)
        {
            weatherManager.SetWeatherManually((int)state);
        }
        else if (cachedVisuals != null)
        {
            cachedVisuals.ApplyWeatherState(state);
        }

        EmitStateSnapshot();
    }

    public void SetTimeOfDay(string value)
    {
        if (!TryParseTimeOfDay(value, out TimeOfDayPeriod period))
        {
            Debug.LogWarning($"[CurugNativeBridge] SetTimeOfDay argumen tidak dikenali: '{value}'");
            return;
        }

        pendingTime = period;
        ResolveDynamicDioramaComponents();

        if (cachedTimeOfDay != null)
        {
            cachedTimeOfDay.SetTimeManually(period);
        }

        EmitStateSnapshot();
    }

    public void ResumeAutoWeatherAndTime(string _)
    {
        pendingWeather = null;
        pendingTime = null;
        ResolveDynamicDioramaComponents();

        if (weatherManager != null)
        {
            weatherManager.ResumeAutomatic();
        }
        if (cachedTimeOfDay != null)
        {
            cachedTimeOfDay.ResumeAutomaticTime();
        }

        EmitStateSnapshot();
    }

    public void RefreshWeatherNow(string _)
    {
        EnsureServices();
        if (weatherManager != null)
        {
            weatherManager.RefreshWeatherNow();
        }
        EmitStateSnapshot();
    }

    public void SetScaleMeters(string metersStr)
    {
        if (!TryParseInvariantFloat(metersStr, out float meters))
        {
            Debug.LogWarning($"[CurugNativeBridge] SetScaleMeters argumen tidak valid: '{metersStr}'");
            return;
        }

        float clamped = ARPlacementController.ClampWidthMeters(meters);
        if (arPlacementController != null)
        {
            arPlacementController.SetTargetWidthMeters(clamped);
        }

        EmitStateSnapshot();
    }

    public void SetFxScale(string fxScaleStr)
    {
        if (!TryParseInvariantFloat(fxScaleStr, out float fx))
        {
            Debug.LogWarning($"[CurugNativeBridge] SetFxScale argumen tidak valid: '{fxScaleStr}'");
            return;
        }

        ResolveDynamicDioramaComponents();
        currentFxScale = Mathf.Clamp(fx, 0.4f, 3.0f);
        pendingFxScale = currentFxScale;

        if (cachedWaterFX != null)
        {
            cachedWaterFX.SetFxScale(currentFxScale);
        }

        EmitStateSnapshot();
    }

    public void OrbitByDegrees(string deltaStr)
    {
        if (!TryParseInvariantFloat(deltaStr, out float delta))
        {
            Debug.LogWarning($"[CurugNativeBridge] OrbitByDegrees argumen tidak valid: '{deltaStr}'");
            return;
        }

        if (arPlacementController != null)
        {
            arPlacementController.OrbitByDegrees(delta);
        }

        EmitStateSnapshot();
    }

    public void FreeRotate(string deltaPairStr)
    {
        if (!TryParseFloatPair(deltaPairStr, out float deltaYaw, out float deltaPitch))
        {
            Debug.LogWarning($"[CurugNativeBridge] FreeRotate argumen tidak valid: '{deltaPairStr}'");
            return;
        }

        if (arPlacementController != null)
        {
            arPlacementController.FreeRotate(deltaYaw, deltaPitch);
        }

        EmitStateSnapshot();
    }

    public void ResetOrbit(string _)
    {
        if (arPlacementController != null)
        {
            arPlacementController.ResetOrbit();
        }

        EmitStateSnapshot();
    }

    public void PlaceAtCenterOrFallback(string _)
    {
        EnsureServices();
        if (arPlacementController != null)
        {
            arPlacementController.PlaceAtScreenCenterOrFallback();
            ResolveDynamicDioramaComponents();
        }

        EmitStateSnapshot();
    }

    public void SetPlacementLocked(string boolStr)
    {
        bool locked = ParseBool(boolStr);
        if (arPlacementController != null)
        {
            arPlacementController.SetPlacementLocked(locked);
        }

        EmitStateSnapshot();
    }

    public void ResetARPlacement(string _)
    {
        if (arSessionMonitor != null)
        {
            arSessionMonitor.ResetARSession();
        }
        else if (arPlacementController != null)
        {
            arPlacementController.ResetPlacement();
        }

        if (cachedVisuals != null)
        {
            cachedVisuals.OnAudioMutedChanged -= HandleAudioMutedChanged;
        }
        if (cachedTimeOfDay != null)
        {
            cachedTimeOfDay.OnTimeOfDayUpdated -= HandleTimeUpdated;
        }

        cachedVisuals = null;
        cachedTimeOfDay = null;
        cachedWaterFX = null;

        EmitStateSnapshot();
    }

    public void SetAudioMuted(string boolStr)
    {
        bool muted = ParseBool(boolStr);
        pendingAudioMuted = muted;
        ResolveDynamicDioramaComponents();

        if (cachedVisuals != null)
        {
            cachedVisuals.SetAudioMuted(muted);
        }

        EmitStateSnapshot();
    }

    public void ToggleAudioMute(string _)
    {
        ResolveDynamicDioramaComponents();
        if (cachedVisuals != null)
        {
            cachedVisuals.ToggleAudioMute();
            pendingAudioMuted = cachedVisuals.AudioMuted;
        }
        else
        {
            pendingAudioMuted = !(pendingAudioMuted ?? false);
        }

        EmitStateSnapshot();
    }

    public void SetInputEnabled(string boolStr)
    {
        bool enabled = ParseBool(boolStr, defaultValue: true);
        if (arPlacementController != null)
        {
            arPlacementController.InputEnabled = enabled;
        }
    }

    public void SetSceneActive(string boolStr)
    {
        isSceneActive = ParseBool(boolStr);
        ApplyViewMode();
        arSessionMonitor?.EvaluateStatus();
        EmitStateSnapshot();
    }

    public void SetViewMode(string modeStr)
    {
        if (!TryParseViewMode(modeStr, out bool liveCamera))
        {
            Debug.LogWarning($"[CurugNativeBridge] SetViewMode argumen tidak dikenali: '{modeStr}'");
            return;
        }

        isLiveCameraMode = liveCamera;
        ApplyViewMode();
        arSessionMonitor?.EvaluateStatus();
        EmitStateSnapshot();
    }

    public void SetViewportCenter(string pairStr)
    {
        if (!TryParseFloatPair(pairStr, out float vx, out float vy))
        {
            Debug.LogWarning($"[CurugNativeBridge] SetViewportCenter argumen tidak valid: '{pairStr}'");
            return;
        }

        if (arPlacementController != null)
        {
            arPlacementController.SetViewportCenter(vx, vy);
        }
    }

    public void SetGestureMode(string modeStr)
    {
        if (!TryParseGestureMode(modeStr, out bool panMode))
        {
            Debug.LogWarning($"[CurugNativeBridge] SetGestureMode argumen tidak dikenali: '{modeStr}'");
            return;
        }

        if (arPlacementController != null)
        {
            arPlacementController.SetPanMode(panMode);
        }
    }

    public void PanByViewportDelta(string pairStr)
    {
        if (!TryParseFloatPair(pairStr, out float dvx, out float dvy))
        {
            Debug.LogWarning($"[CurugNativeBridge] PanByViewportDelta argumen tidak valid: '{pairStr}'");
            return;
        }

        if (arPlacementController != null)
        {
            arPlacementController.PanByViewportDelta(dvx, dvy);
        }
    }

    public void CaptureSnapshot(string label)
    {
        EnsureServices();
        ResolveDynamicDioramaComponents();

        string weatherLabel = weatherManager != null ? weatherManager.CurrentState.ToString() : "AR";
        string timeLabel = cachedTimeOfDay != null ? cachedTimeOfDay.CurrentPeriod.ToString() : "WIB";
        string effectiveLabel = string.IsNullOrWhiteSpace(label) ? $"{weatherLabel} {timeLabel}" : label.Trim();

        if (captureService != null)
        {
            captureService.CaptureARSnapshot(null, effectiveLabel, EmitCaptureResult);
        }
        else
        {
            EmitCaptureResult(new CaptureResult(false, string.Empty, "Layanan tangkapan layar tidak tersedia."));
        }
    }

    public void NotifyCameraPermissionGranted(string _)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        lastKnownCameraPermission = Permission.HasUserAuthorizedPermission(Permission.Camera);
#endif
        arCameraWaitTimer = 0f;
        TriggerARSessionRestart();
        arSessionMonitor?.EvaluateStatus();
        EmitStateSnapshot();
    }

    public void RequestStateSnapshot(string _)
    {
        EmitStateSnapshot();
    }

    // ==================== STATE BUILDING & DISPATCH ====================

    public NativeStateSnapshot BuildStateSnapshot()
    {
        WeatherState activeWeather = weatherManager != null
            ? weatherManager.CurrentState
            : (pendingWeather ?? WeatherState.Cerah);

        TimeOfDayPeriod activePeriod = cachedTimeOfDay != null
            ? cachedTimeOfDay.CurrentPeriod
            : (pendingTime ?? TimeOfDayPeriod.Siang);

        string formattedWib = cachedTimeOfDay != null
            ? cachedTimeOfDay.FormattedWibTime
            : $"{CurugTimeOfDay.GetWibNow():HH:mm} WIB";

        string arStatusStr = arSessionMonitor != null
            ? arSessionMonitor.CurrentStatus.ToString()
            : ARHealthStatus.PreviewMode.ToString();
        string arMessageStr = arSessionMonitor != null
            ? (arSessionMonitor.StatusMessage ?? string.Empty)
            : string.Empty;

        if (IsFallbackWebCamActive)
        {
            arStatusStr = ARHealthStatus.Unsupported.ToString();
            arMessageStr = "Kamera Live Aktif (Non-ARCore) \u00B7 Geser & cubit 2 jari";
        }

        return new NativeStateSnapshot
        {
            arStatus = arStatusStr,
            arMessage = arMessageStr,
            isPlaced = arPlacementController != null && arPlacementController.IsPlaced,
            isLocked = arPlacementController != null && arPlacementController.IsPlacementLocked,
            planeCount = arPlacementController != null ? arPlacementController.DetectedPlaneCount : 0,
            scaleMeters = arPlacementController != null ? arPlacementController.CurrentWidthMeters : 0.6f,
            yawDegrees = arPlacementController != null ? arPlacementController.CurrentYawDegrees : 0f,
            weatherState = activeWeather.ToString(),
            weatherSource = weatherManager != null ? (weatherManager.activeSource ?? string.Empty) : string.Empty,
            syncState = weatherManager != null ? weatherManager.SyncState.ToString() : WeatherSyncState.Idle.ToString(),
            temperatureC = weatherManager != null ? weatherManager.currentTemp : 24.5f,
            humidityPercent = weatherManager != null ? weatherManager.currentHumidity : 82f,
            rainMmPerHour = weatherManager != null ? weatherManager.currentRainMmPerHour : 0f,
            windKmh = weatherManager != null ? weatherManager.currentWindKmh : 6f,
            weatherManual = weatherManager != null ? weatherManager.ManualOverride : pendingWeather.HasValue,
            timePeriod = activePeriod.ToString(),
            formattedWib = formattedWib,
            timeManual = cachedTimeOfDay != null ? cachedTimeOfDay.ManualOverride : pendingTime.HasValue,
            fxScale = currentFxScale,
            audioMuted = cachedVisuals != null ? cachedVisuals.AudioMuted : (pendingAudioMuted ?? false),
            cacheAgeMinutes = weatherManager != null ? weatherManager.CacheAgeMinutes : -1,
            hasValidCache = weatherManager != null && weatherManager.HasValidCache,
            lastError = weatherManager != null ? (weatherManager.LastErrorMessage ?? string.Empty) : string.Empty
        };
    }

    public void EmitStateSnapshot()
    {
        NativeStateSnapshot snapshot = BuildStateSnapshot();
        SendToAndroid("state", SerializeStateSnapshot(snapshot));
    }

    private void EmitCaptureResult(CaptureResult result)
    {
        NativeCapturePayload payload = new NativeCapturePayload
        {
            success = result.Success,
            filePath = result.FilePath ?? string.Empty,
            message = result.UserMessage ?? string.Empty
        };
        SendToAndroid("capture", JsonUtility.ToJson(payload));
    }

    private static void SendToAndroid(string eventType, string jsonPayload)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass receiver = new AndroidJavaClass(ReceiverClassName))
            {
                receiver.CallStatic("onUnityEvent", eventType, jsonPayload ?? "{}");
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[CurugNativeBridge] Gagal mengirim event '{eventType}' ke Android: {ex.Message}");
        }
#endif
    }

    // ==================== PURE PARSING HELPERS ====================

    public static bool TryParseWeatherState(string raw, out WeatherState state)
    {
        state = WeatherState.Cerah;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        string trimmed = raw.Trim();
        if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int idx))
        {
            if (Enum.IsDefined(typeof(WeatherState), idx))
            {
                state = (WeatherState)idx;
                return true;
            }
            return false;
        }

        return Enum.TryParse(trimmed, ignoreCase: true, out state) && Enum.IsDefined(typeof(WeatherState), state);
    }

    public static bool TryParseTimeOfDay(string raw, out TimeOfDayPeriod period)
    {
        period = TimeOfDayPeriod.Siang;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        string trimmed = raw.Trim();
        if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out int idx))
        {
            if (Enum.IsDefined(typeof(TimeOfDayPeriod), idx))
            {
                period = (TimeOfDayPeriod)idx;
                return true;
            }
            return false;
        }

        return Enum.TryParse(trimmed, ignoreCase: true, out period) && Enum.IsDefined(typeof(TimeOfDayPeriod), period);
    }

    public static bool ParseBool(string raw, bool defaultValue = false)
    {
        if (string.IsNullOrWhiteSpace(raw)) return defaultValue;

        string trimmed = raw.Trim().ToLowerInvariant();
        switch (trimmed)
        {
            case "1":
            case "true":
            case "yes":
            case "on":
                return true;
            case "0":
            case "false":
            case "no":
            case "off":
                return false;
            default:
                return defaultValue;
        }
    }

    public static string SerializeStateSnapshot(NativeStateSnapshot snapshot)
    {
        return JsonUtility.ToJson(snapshot);
    }

    private static bool TryParseInvariantFloat(string raw, out float value)
    {
        value = 0f;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        return float.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    public static bool TryParseFloatPair(string raw, out float first, out float second)
    {
        first = 0f;
        second = 0f;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        string[] parts = raw.Split(',');
        if (parts.Length != 2) return false;

        return TryParseInvariantFloat(parts[0], out first) &&
               TryParseInvariantFloat(parts[1], out second);
    }

    public static bool TryParseViewMode(string raw, out bool liveCameraMode)
    {
        liveCameraMode = false;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        switch (raw.Trim().ToLowerInvariant())
        {
            case ViewModeDiorama3D:
            case "diorama":
            case "3d":
                liveCameraMode = false;
                return true;

            case ViewModeARCamera:
            case "ar":
            case "camera":
            case "live":
                liveCameraMode = true;
                return true;

            default:
                return false;
        }
    }

    public static bool ShouldTriggerFallbackWebCam(
        ARSessionState state,
        float waitSeconds,
        bool hasCameraPermission,
        bool hasArCoreFrame)
    {
        if (!hasCameraPermission || hasArCoreFrame) return false;

#pragma warning disable CS0618
        if (state == ARSessionState.Unsupported || state == ARSessionState.NeedsInstall)
        {
            return true;
        }

        if (state == ARSessionState.Installing || state == ARSessionState.SessionTracking)
        {
            return false;
        }
#pragma warning restore CS0618

        return waitSeconds >= ARCoreFallbackTimeoutSeconds;
    }

    public static bool TryParseGestureMode(string raw, out bool panMode)
    {
        panMode = false;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        switch (raw.Trim().ToLowerInvariant())
        {
            case "rotate":
            case "putar":
            case "orbit":
                panMode = false;
                return true;

            case "pan":
            case "geser":
            case "move":
                panMode = true;
                return true;

            default:
                return false;
        }
    }
}
