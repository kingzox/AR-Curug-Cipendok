using System;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public enum ARHealthStatus
{
    PreviewMode,
    Initializing,
    NeedsPermission,
    Unsupported,
    Scanning,
    TrackingReady,
    TrackingLost
}

/// <summary>
/// Memantau siklus hidup ARSession, izin kamera Android, kompatibilitas ARCore,
/// serta pemulihan otomatis bila tracking terputus.
/// Pada scene pratinjau non-AR (CurugPreview.unity) atau Editor tanpa ARSession aktif,
/// otomatis melaporkan PreviewMode agar seluruh UI tetap dapat diuji dengan lancar.
/// </summary>
public class CurugARSessionMonitor : MonoBehaviour
{
    public ARSession arSession;
    public ARPlacementController placementController;

    public ARHealthStatus CurrentStatus { get; private set; } = ARHealthStatus.PreviewMode;
    public string StatusMessage { get; private set; } = "Mode Pratinjau 3D Aktif";
    public bool IsARDeviceCapable { get; private set; }
    public bool HasCameraPermission { get; private set; } = true;

    public event Action<ARHealthStatus, string> OnStatusChanged;

    private bool permissionRequested;
    private float pollTimer;

    void Awake()
    {
        if (arSession == null) arSession = FindFirstObjectByType<ARSession>(FindObjectsInactive.Include);
        if (placementController == null) placementController = FindFirstObjectByType<ARPlacementController>(FindObjectsInactive.Include);
    }

    void OnEnable()
    {
        ARSession.stateChanged += HandleARSessionStateChanged;
        EvaluateStatus();
    }

    void OnDisable()
    {
        ARSession.stateChanged -= HandleARSessionStateChanged;
    }

    void Update()
    {
        pollTimer += Time.unscaledDeltaTime;
        if (pollTimer >= 0.5f)
        {
            pollTimer = 0f;
            EvaluateStatus();
        }
    }

    public void RequestCameraPermission()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            permissionRequested = true;
            Permission.RequestUserPermission(Permission.Camera);
        }
#endif
        EvaluateStatus();
    }

    public void ResetARSession()
    {
        if (placementController != null)
        {
            placementController.ResetPlacement();
        }

        if (arSession != null && arSession.enabled)
        {
            arSession.Reset();
        }

        EvaluateStatus();
    }

    private void HandleARSessionStateChanged(ARSessionStateChangedEventArgs args)
    {
        EvaluateStatus();
    }

    public void EvaluateStatus()
    {
        // Scene non-AR (mis. CurugPreview.unity)
        if (arSession == null || !arSession.gameObject.activeInHierarchy)
        {
            IsARDeviceCapable = false;
            HasCameraPermission = true;
            SetStatus(ARHealthStatus.PreviewMode, "Pratinjau 3D · Skala 0.6 M");
            return;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        HasCameraPermission = Permission.HasUserAuthorizedPermission(Permission.Camera);
        if (!HasCameraPermission)
        {
            IsARDeviceCapable = true;
            string msg = permissionRequested
                ? "Izin kamera ditolak. Aktifkan izin kamera di Pengaturan Android untuk menjalankan AR."
                : "Aplikasi memerlukan izin kamera untuk memindai bidang meja ARCore.";
            SetStatus(ARHealthStatus.NeedsPermission, msg);
            return;
        }
#else
        HasCameraPermission = true;
#endif

        ARSessionState state = ARSession.state;
        switch (state)
        {
            case ARSessionState.Unsupported:
                IsARDeviceCapable = false;
                SetStatus(ARHealthStatus.Unsupported, "Perangkat ini belum mendukung Google Play Services for AR (ARCore).");
                break;

#pragma warning disable CS0618 // Pertahankan kompatibilitas runtime untuk state instalasi ARCore pada perangkat lama
            case ARSessionState.NeedsInstall:
                IsARDeviceCapable = false;
                SetStatus(ARHealthStatus.Unsupported, "Google Play Services for AR belum terpasang \u00B7 Memakai Kamera Live fallback.");
                break;

            case ARSessionState.Installing:
            case ARSessionState.CheckingAvailability:
#pragma warning restore CS0618
            case ARSessionState.Ready:
            case ARSessionState.SessionInitializing:
                IsARDeviceCapable = true;
                SetStatus(ARHealthStatus.Initializing, "Menyiapkan kamera dan sensor ARCore...");
                break;

            case ARSessionState.SessionTracking:
                IsARDeviceCapable = true;
                bool placed = placementController != null && placementController.IsPlaced;
                bool hasPlanes = placementController != null && placementController.HasDetectedPlanes;
                if (placed)
                {
                    SetStatus(ARHealthStatus.TrackingReady, "Diorama terkunci · Tracking stabil");
                }
                else if (hasPlanes)
                {
                    SetStatus(ARHealthStatus.TrackingReady, "Bidang datar terdeteksi · Ketuk untuk meletakkan 0.6 M");
                }
                else
                {
                    SetStatus(ARHealthStatus.Scanning, "Gerakkan ponsel perlahan untuk memindai meja atau lantai");
                }
                break;

            default:
#if UNITY_EDITOR
                IsARDeviceCapable = false;
                SetStatus(ARHealthStatus.PreviewMode, "Editor AR Simulation / Preview Aktif");
#else
                IsARDeviceCapable = true;
                SetStatus(ARHealthStatus.TrackingLost, "Pelacakan AR terhenti sementara. Arahkan kamera ke area terang.");
#endif
                break;
        }
    }

    private void SetStatus(ARHealthStatus next, string message)
    {
        if (CurrentStatus == next && StatusMessage == message) return;
        CurrentStatus = next;
        StatusMessage = message;
        OnStatusChanged?.Invoke(CurrentStatus, StatusMessage);
    }
}
