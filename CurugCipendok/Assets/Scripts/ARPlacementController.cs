using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Kontrol AR untuk miniatur Curug Cipendok:
/// 1. Tap layar di bidang lantai/meja untuk menaruh miniatur (tap lagi = pindah)
/// 2. Cubit dua jari (pinch) = perbesar / perkecil
/// 3. Putar dua jari (twist) = putar orientasi curug
/// Skala awal dihitung otomatis dari ukuran model, dan model selalu "berdiri" dengan
/// dasar-tengahnya tepat di titik tap (pivot dari Blender tidak perlu pas).
///
/// CATATAN: skrip ini memakai Input.touchCount (Input Manager lama). Pastikan
/// Project Settings > Player > Active Input Handling = "Both" (atau "Input Manager (Old)").
/// </summary>
public class ARPlacementController : MonoBehaviour
{
    [Header("Prefab Model Curug")]
    [Tooltip("Prefab buatanmu sendiri (bukan file .glb langsung) yang sudah berisi CurugWeatherVisuals, WaterFlow, dll.")]
    public GameObject curugPrefab;

    [Header("Komponen AR Foundation")]
    public ARRaycastManager raycastManager;
    public ARPlaneManager planeManager;
    public ARAnchorManager anchorManager;

    [Header("Ukuran Miniatur")]
    [Tooltip("Hitung skala awal otomatis supaya lebar model = Target Width Meters")]
    public bool autoFitToWidth = true;
    public float targetWidthMeters = 0.6f;
    [Tooltip("Dipakai kalau Auto Fit dimatikan (skala seragam)")]
    public float fallbackScale = 0.05f;
    [Tooltip("Batas pinch, relatif terhadap ukuran awal")]
    public float minScaleFactor = 0.25f;
    public float maxScaleFactor = 4f;

    [Header("Perilaku")]
    public bool allowRepositionByTap = true;
    public bool hidePlanesAfterPlace = true;
    [Tooltip("Putar sudut awal (derajat) kalau sisi depan curug tidak menghadap ke kamera saat muncul")]
    public float spawnYawOffset = 0f;
    public float rotateSensitivity = 1f;
    [Tooltip("Sensitivitas geser 1 jari horizontal untuk memutar diorama 360 derajat")]
    public float dragOrbitSensitivity = 0.35f;
    [Tooltip("Aktifkan rotasi bebas segala arah (Yaw + Pitch) saat geser 1 jari")]
    public bool allowFreeRotation = true;
    [Tooltip("Sensitivitas geser 1 jari vertikal (pitch) untuk free rotation")]
    public float dragPitchSensitivity = 0.35f;

    public const float MinWidthMeters = 0.15f;
    public const float MaxWidthMeters = 2.4f;
    private const float DragThresholdPixels = 12f;
    private const float DefaultDioramaDistance = 0.90f;

    private GameObject spawnedCurug;
    private ARAnchor activeAnchor;
    private Renderer[] meshRenderers;
    private float baseScale = 1f;
    private float scaleFactor = 1f;
    private bool planesHidden;
    private bool isAttachedPreview;
    private float currentYawDegrees;
    private float currentPitchDegrees;
    private Quaternion initialYawRotation = Quaternion.identity;
    private int lastReportedPlaneCount = -1;
    private bool singleTouchStartedOverUI;
    private bool singleTouchDragged;
    private Vector2 singleTouchStartPos;
    private Vector2 targetViewportCenter = new Vector2(0.5f, 0.5f);
    private Vector2 userPanViewportOffset = Vector2.zero;

    private static readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();

    public bool IsPlaced => spawnedCurug != null;
    public bool IsPlacementLocked { get; private set; }
    public bool IsDiorama3DMode { get; private set; }
    public bool IsPanMode { get; private set; }
    public bool HasActiveARAnchor => activeAnchor != null;
    public Vector2 TargetViewportCenter => targetViewportCenter;
    public Vector2 UserPanViewportOffset => userPanViewportOffset;
    public bool InputEnabled { get; set; } = true;
    public float CurrentWidthMeters => ClampWidthMeters(targetWidthMeters * scaleFactor);
    public float CurrentScaleFactor => scaleFactor;
    public float CurrentYawDegrees => Mathf.Repeat(currentYawDegrees, 360f);
    public float CurrentPitchDegrees => currentPitchDegrees;
    public int DetectedPlaneCount => planeManager != null ? planeManager.trackables.count : 0;
    public bool HasDetectedPlanes => DetectedPlaneCount > 0;
    public GameObject SpawnedCurug => spawnedCurug;

    public event System.Action<bool> OnPlacementStateChanged;
    public event System.Action<float> OnScaleWidthChanged;
    public event System.Action<float> OnOrbitChanged;
    public event System.Action<int> OnPlaneCountChanged;

    public static float ClampWidthMeters(float widthMeters)
    {
        return Mathf.Clamp(widthMeters, MinWidthMeters, MaxWidthMeters);
    }

    public static float WidthToNormalized(float widthMeters)
    {
        return Mathf.InverseLerp(MinWidthMeters, MaxWidthMeters, ClampWidthMeters(widthMeters));
    }

    public static float NormalizedToWidth(float t)
    {
        return Mathf.Lerp(MinWidthMeters, MaxWidthMeters, Mathf.Clamp01(t));
    }

    void Start()
    {
        if (raycastManager == null) raycastManager = GetComponent<ARRaycastManager>();
        if (raycastManager == null) raycastManager = FindFirstObjectByType<ARRaycastManager>();

        if (planeManager == null) planeManager = GetComponent<ARPlaneManager>();
        if (planeManager == null) planeManager = FindFirstObjectByType<ARPlaneManager>();

        if (anchorManager == null) anchorManager = GetComponent<ARAnchorManager>();
        if (anchorManager == null) anchorManager = FindFirstObjectByType<ARAnchorManager>();

        if (raycastManager == null)
        {
            Debug.LogError("[ARPlacement] ARRaycastManager tidak ditemukan. Tambahkan ke XR Origin.", this);
        }
    }

    void Update()
    {
        // Plane yang baru terdeteksi setelah curug muncul juga ikut disembunyikan.
        // Manager TIDAK dimatikan, karena raycast ke plane butuh plane detection tetap jalan.
        if (planesHidden && planeManager != null)
        {
            planeManager.SetTrackablesActive(false);
        }

        int planeCount = DetectedPlaneCount;
        if (planeCount != lastReportedPlaneCount)
        {
            lastReportedPlaneCount = planeCount;
            OnPlaneCountChanged?.Invoke(planeCount);
        }

        if (!InputEnabled) return;

#if UNITY_EDITOR
        if (Input.touchCount == 0 && spawnedCurug != null)
        {
            HandleEditorMouseControls();
        }
#endif

        if (curugPrefab == null && !isAttachedPreview) return;

        int count = Input.touchCount;
        if (count == 1)
        {
            HandleSingleTouch(Input.GetTouch(0));
        }
        else if (count == 2 && spawnedCurug != null)
        {
            singleTouchDragged = true; // mencegah tap tidak sengaja setelah selesai pinch
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);
            if (IsTouchOverUI(t0.fingerId) || IsTouchOverUI(t1.fingerId)) return;
            HandleTwoTouch(t0, t1);
        }
    }

    private static bool IsTouchOverUI(int fingerId)
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(fingerId);
    }

#if UNITY_EDITOR
    private void HandleEditorMouseControls()
    {
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (overUI) return;

        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            SetTargetWidthMeters(CurrentWidthMeters + scroll * 0.08f);
        }

        if (Input.GetMouseButton(2) || (IsPanMode && Input.GetMouseButton(0)))
        {
            float dx = Input.GetAxis("Mouse X") * 0.025f;
            float dy = Input.GetAxis("Mouse Y") * 0.025f;
            if (Mathf.Abs(dx) > 0.0001f || Mathf.Abs(dy) > 0.0001f)
            {
                PanByViewportDelta(dx, dy);
            }
        }

        if (Input.GetMouseButton(1))
        {
            float dx = Input.GetAxis("Mouse X");
            float dy = Input.GetAxis("Mouse Y");
            if (allowFreeRotation)
            {
                if (Mathf.Abs(dx) > 0.001f || Mathf.Abs(dy) > 0.001f)
                {
                    FreeRotate(-dx * 8f, dy * 8f);
                }
            }
            else if (Mathf.Abs(dx) > 0.001f)
            {
                OrbitByDegrees(-dx * 8f);
            }
        }
    }
#endif

    // ---------------- 1 jari: tap (spawn/pindah) & geser horizontal (orbit 360) ----------------

    void HandleSingleTouch(Touch touch)
    {
        if (touch.phase == TouchPhase.Began)
        {
            singleTouchStartedOverUI = IsTouchOverUI(touch.fingerId);
            singleTouchDragged = false;
            singleTouchStartPos = touch.position;
            return;
        }

        if (singleTouchStartedOverUI) return;

        if (touch.phase == TouchPhase.Moved && spawnedCurug != null)
        {
            if (!singleTouchDragged && (touch.position - singleTouchStartPos).magnitude >= DragThresholdPixels)
            {
                singleTouchDragged = true;
            }

            if (singleTouchDragged)
            {
                float dx = touch.deltaPosition.x;
                float dy = touch.deltaPosition.y;
                if (IsPanMode)
                {
                    float dvx = Screen.width > 0 ? dx / Screen.width : 0f;
                    float dvy = Screen.height > 0 ? dy / Screen.height : 0f;
                    if (Mathf.Abs(dvx) > 0.0001f || Mathf.Abs(dvy) > 0.0001f)
                    {
                        PanByViewportDelta(dvx, dvy);
                    }
                }
                else if (allowFreeRotation)
                {
                    float dYaw = Mathf.Abs(dx) > 0.1f ? -dx * dragOrbitSensitivity : 0f;
                    float dPitch = Mathf.Abs(dy) > 0.1f ? dy * dragPitchSensitivity : 0f;
                    if (!Mathf.Approximately(dYaw, 0f) || !Mathf.Approximately(dPitch, 0f))
                    {
                        FreeRotate(dYaw, dPitch);
                    }
                }
                else if (Mathf.Abs(dx) > 0.1f)
                {
                    OrbitByDegrees(-dx * dragOrbitSensitivity);
                }
            }
            return;
        }

        if (touch.phase != TouchPhase.Ended || singleTouchDragged) return;

        if (IsDiorama3DMode || !TryRaycastPlane(touch.position, out ARRaycastHit hit))
        {
            return;
        }

        Vector3 point = hit.pose.position;
        ARPlane hitPlane = hit.trackable as ARPlane;

        if (spawnedCurug == null)
        {
            Spawn(point, hitPlane, hit.pose);
        }
        else if (allowRepositionByTap && !IsPlacementLocked)
        {
            AttachAnchorIfAvailable(hitPlane, hit.pose);
            AnchorTo(point);
        }
    }

    void Spawn(Vector3 point, ARPlane plane = null, Pose? hitPose = null)
    {
        // Hadapkan model ke arah kamera (sumbu horizontal saja)
        Quaternion rot = Quaternion.Euler(0f, spawnYawOffset, 0f);
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 toCam = cam.transform.position - point;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.0001f)
            {
                rot = Quaternion.LookRotation(toCam.normalized) * Quaternion.Euler(0f, spawnYawOffset, 0f);
            }
        }

        spawnedCurug = Instantiate(curugPrefab, point, rot);
        meshRenderers = CollectMeshRenderers(spawnedCurug);

        // Tentukan skala awal
        float s = fallbackScale;
        if (autoFitToWidth)
        {
            Bounds b = GetBounds();
            float maxDim = Mathf.Max(b.size.x, b.size.z);
            if (maxDim > 0.0001f)
            {
                s = spawnedCurug.transform.localScale.x * (targetWidthMeters / maxDim);
            }
        }

        baseScale = s;
        scaleFactor = 1f;
        currentYawDegrees = 0f;
        currentPitchDegrees = 0f;
        userPanViewportOffset = Vector2.zero;
        initialYawRotation = rot;
        isAttachedPreview = false;
        spawnedCurug.transform.localScale = Vector3.one * baseScale;

        // Kunci dengan ARAnchor nyata jika ditaruh di ARPlane
        if (plane != null && hitPose.HasValue)
        {
            AttachAnchorIfAvailable(plane, hitPose.Value);
        }

        // Dasar-tengah model tepat di titik tap
        AnchorTo(point);

        if (hidePlanesAfterPlace)
        {
            planesHidden = true;
        }

        OnPlacementStateChanged?.Invoke(true);
        OnScaleWidthChanged?.Invoke(CurrentWidthMeters);
        OnOrbitChanged?.Invoke(CurrentYawDegrees);
    }

    private bool TryRaycastPlane(Vector2 screenPoint, out ARRaycastHit firstHit)
    {
        firstHit = default;
        if (raycastManager == null || !raycastManager.enabled) return false;
        if (raycastManager.subsystem == null || !raycastManager.subsystem.running) return false;

        try
        {
            hits.Clear();
            if (raycastManager.Raycast(screenPoint, hits, TrackableType.PlaneWithinPolygon) && hits.Count > 0)
            {
                firstHit = hits[0];
                return true;
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[ARPlacement] Raycast dilewati: {ex.Message}");
        }
        return false;
    }

    private void AttachAnchorIfAvailable(ARPlane plane, Pose pose)
    {
        if (anchorManager == null || !anchorManager.enabled || plane == null || spawnedCurug == null) return;
        if (anchorManager.subsystem == null || !anchorManager.subsystem.running) return;

        ClearActiveAnchor();
        try
        {
            ARAnchor created = anchorManager.AttachAnchor(plane, pose);
            if (created != null)
            {
                activeAnchor = created;
                spawnedCurug.transform.SetParent(activeAnchor.transform, worldPositionStays: true);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[ARPlacement] AttachAnchor dilewati: {ex.Message}");
        }
    }

    private void ClearActiveAnchor()
    {
        if (activeAnchor == null) return;

        if (spawnedCurug != null && spawnedCurug.transform.parent == activeAnchor.transform)
        {
            spawnedCurug.transform.SetParent(null, worldPositionStays: true);
        }

        try
        {
            if (anchorManager != null && anchorManager.subsystem != null && anchorManager.subsystem.running)
            {
                anchorManager.TryRemoveAnchor(activeAnchor);
            }
            else if (activeAnchor != null)
            {
                Destroy(activeAnchor.gameObject);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[ARPlacement] ClearActiveAnchor warning: {ex.Message}");
        }
        activeAnchor = null;
    }

    // ---------------- 2 jari: pinch (scale) + twist & drag (rotate) ----------------

    void HandleTwoTouch(Touch t0, Touch t1)
    {
        if (t0.phase != TouchPhase.Moved && t1.phase != TouchPhase.Moved) return;

        Vector2 prev0 = t0.position - t0.deltaPosition;
        Vector2 prev1 = t1.position - t1.deltaPosition;

        Vector2 prevVec = prev0 - prev1;
        Vector2 currVec = t0.position - t1.position;

        float prevDist = prevVec.magnitude;
        float currDist = currVec.magnitude;
        if (prevDist < 1f || currDist < 1f) return;

        // Pinch: rasio jarak antar jari, diakumulasi per frame (tidak butuh state awal)
        float newFactor = Mathf.Clamp(scaleFactor * (currDist / prevDist), minScaleFactor, maxScaleFactor);
        if (!Mathf.Approximately(newFactor, scaleFactor))
        {
            Bounds before = GetBounds();
            scaleFactor = newFactor;
            spawnedCurug.transform.localScale = Vector3.one * (baseScale * scaleFactor);

            if (IsDiorama3DMode || activeAnchor == null)
            {
                CenterDioramaForFixedCamera();
            }
            else
            {
                // Jaga dasar-tengah tetap di tempat, supaya model tidak "melayang" saat di-zoom di AR meja
                Vector3 anchor = new Vector3(before.center.x, before.min.y, before.center.z);
                AnchorTo(anchor);
            }
            OnScaleWidthChanged?.Invoke(CurrentWidthMeters);
        }

        // Geser 2 jari bersamaan (pan) = pindah posisi objek ke kanan/kiri/atas/bawah di layar
        Vector2 prevMid = 0.5f * (prev0 + prev1);
        Vector2 currMid = 0.5f * (t0.position + t1.position);
        Vector2 midDelta = currMid - prevMid;
        if (midDelta.sqrMagnitude > 0.25f)
        {
            float dvx = Screen.width > 0 ? midDelta.x / Screen.width : 0f;
            float dvy = Screen.height > 0 ? midDelta.y / Screen.height : 0f;
            PanByViewportDelta(dvx, dvy);
        }

        // Putar 2 jari melingkar (twist) = rotasi horizontal 360 derajat
        float twistAngle = Vector2.SignedAngle(prevVec, currVec);
        if (Mathf.Abs(twistAngle) > 0.25f)
        {
            float dYaw = -twistAngle * rotateSensitivity;
            if (allowFreeRotation)
            {
                FreeRotate(dYaw, 0f);
            }
            else
            {
                OrbitByDegrees(dYaw);
            }
        }
    }

    // ---------------- Helper ----------------

    // Renderer mesh saja; ParticleSystemRenderer (hujan) dan objek nonaktif dikecualikan agar tidak merusak perhitungan ukuran
    static Renderer[] CollectMeshRenderers(GameObject root)
    {
        List<Renderer> list = new List<Renderer>();
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
        {
            if (r == null || !r.enabled || r is ParticleSystemRenderer) continue;
            list.Add(r);
        }
        return list.ToArray();
    }

    Bounds GetBounds()
    {
        bool has = false;
        Bounds b = new Bounds(spawnedCurug.transform.position, Vector3.zero);

        if (meshRenderers != null)
        {
            foreach (Renderer r in meshRenderers)
            {
                if (r == null) continue;
                if (!has)
                {
                    b = r.bounds;
                    has = true;
                }
                else
                {
                    b.Encapsulate(r.bounds);
                }
            }
        }
        return b;
    }

    // Geser model sehingga titik dasar-tengahnya (tengah X/Z, bawah Y) berada di 'point'
    void AnchorTo(Vector3 point)
    {
        Bounds b = GetBounds();
        Vector3 anchor = new Vector3(b.center.x, b.min.y, b.center.z);
        spawnedCurug.transform.position += point - anchor;
    }

    // Geser model sehingga titik tengah 3D (bounds.center) berada di 'centerPoint'
    void AnchorCenterTo(Vector3 centerPoint)
    {
        if (spawnedCurug == null) return;
        Bounds b = GetBounds();
        spawnedCurug.transform.position += centerPoint - b.center;
    }

    /// <summary>
    /// Atur apakah tampilan aktif berada di Mode Diorama 3D (free rotation) atau Mode Kamera AR (orbit meja).
    /// </summary>
    public void SetViewMode(bool diorama3DMode)
    {
        IsDiorama3DMode = diorama3DMode;
        allowFreeRotation = diorama3DMode;
        allowRepositionByTap = !diorama3DMode;
        userPanViewportOffset = Vector2.zero;

        if (diorama3DMode)
        {
            ClearActiveAnchor();
            SetPlacementLocked(false);
            if (spawnedCurug != null)
            {
                spawnedCurug.SetActive(true);
                CenterDioramaForFixedCamera();
            }
        }
    }

    public void SetPanMode(bool panMode)
    {
        IsPanMode = panMode;
    }

    public void SetDioramaVisible(bool visible)
    {
        if (spawnedCurug != null && spawnedCurug.activeSelf != visible)
        {
            spawnedCurug.SetActive(visible);
        }
    }

    public void SetViewportCenter(float viewportX, float viewportY)
    {
        targetViewportCenter = new Vector2(
            Mathf.Clamp(viewportX, 0.15f, 0.85f),
            Mathf.Clamp(viewportY, 0.15f, 0.85f)
        );
        userPanViewportOffset = Vector2.zero;

        if (spawnedCurug != null && spawnedCurug.activeInHierarchy && (IsDiorama3DMode || activeAnchor == null))
        {
            CenterDioramaForFixedCamera();
        }
    }

    /// <summary>
    /// Geser posisi objek 3D ke kanan/kiri/atas/bawah mengikuti gestur tangan di layar (satuan rasio layar 0..1).
    /// </summary>
    public void PanByViewportDelta(float deltaViewportX, float deltaViewportY)
    {
        if (spawnedCurug == null) return;
        if (Mathf.Approximately(deltaViewportX, 0f) && Mathf.Approximately(deltaViewportY, 0f)) return;

        if (IsDiorama3DMode || activeAnchor == null)
        {
            float nextX = Mathf.Clamp(targetViewportCenter.x + userPanViewportOffset.x + deltaViewportX, 0.12f, 0.88f);
            float nextY = Mathf.Clamp(targetViewportCenter.y + userPanViewportOffset.y + deltaViewportY, 0.12f, 0.88f);
            userPanViewportOffset = new Vector2(nextX - targetViewportCenter.x, nextY - targetViewportCenter.y);
            CenterDioramaForFixedCamera();
            return;
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        Bounds b = GetBounds();
        float depth = Mathf.Max(0.25f, Vector3.Dot(b.center - cam.transform.position, cam.transform.forward));
        float frustumH = 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float frustumW = frustumH * Mathf.Max(0.1f, cam.aspect);
        Vector3 worldDelta = cam.transform.right * (deltaViewportX * frustumW) + cam.transform.up * (deltaViewportY * frustumH);
        spawnedCurug.transform.position += worldDelta;
    }

    public void ResetPanOffset()
    {
        userPanViewportOffset = Vector2.zero;
        if (spawnedCurug != null && (IsDiorama3DMode || activeAnchor == null))
        {
            CenterDioramaForFixedCamera();
        }
    }

    public void CenterDioramaForFixedCamera()
    {
        if (spawnedCurug == null) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        float vx = Mathf.Clamp(targetViewportCenter.x + userPanViewportOffset.x, 0.12f, 0.88f);
        float vy = Mathf.Clamp(targetViewportCenter.y + userPanViewportOffset.y, 0.12f, 0.88f);
        Vector3 targetCenter = cam.ViewportToWorldPoint(
            new Vector3(vx, vy, DefaultDioramaDistance)
        );
        AnchorCenterTo(targetCenter);
    }

    /// <summary>
    /// Pasang diorama yang sudah ada di scene (mis. CurugPreview.unity) agar kontrol skala & orbit UI berbagi API yang sama.
    /// </summary>
    public void AttachExistingDiorama(GameObject existingRoot)
    {
        if (existingRoot == null) return;
        spawnedCurug = existingRoot;
        isAttachedPreview = true;
        meshRenderers = CollectMeshRenderers(spawnedCurug);
        baseScale = spawnedCurug.transform.localScale.x;
        scaleFactor = 1f;
        initialYawRotation = spawnedCurug.transform.rotation;
        currentYawDegrees = 0f;
        currentPitchDegrees = 0f;
        OnPlacementStateChanged?.Invoke(true);
        OnScaleWidthChanged?.Invoke(CurrentWidthMeters);
    }

    /// <summary>
    /// Atur lebar fisik diorama dalam meter (0.15 M - 2.4 M) dari penggaris skala vertikal UI.
    /// </summary>
    public void SetTargetWidthMeters(float widthMeters)
    {
        float clamped = ClampWidthMeters(widthMeters);
        float newFactor = Mathf.Clamp(clamped / Mathf.Max(0.01f, targetWidthMeters), minScaleFactor, maxScaleFactor);
        scaleFactor = newFactor;

        if (spawnedCurug != null)
        {
            Bounds before = GetBounds();
            spawnedCurug.transform.localScale = Vector3.one * (baseScale * scaleFactor);
            if (IsDiorama3DMode || activeAnchor == null)
            {
                CenterDioramaForFixedCamera();
            }
            else
            {
                Vector3 anchor = new Vector3(before.center.x, before.min.y, before.center.z);
                AnchorTo(anchor);
            }
        }

        OnScaleWidthChanged?.Invoke(CurrentWidthMeters);
    }

    /// <summary>
    /// Putar orientasi diorama di sekitar sumbu Y (orbit 360 derajat).
    /// </summary>
    public void OrbitByDegrees(float deltaDegrees)
    {
        if (spawnedCurug == null || Mathf.Approximately(deltaDegrees, 0f)) return;
        Bounds b = GetBounds();
        spawnedCurug.transform.RotateAround(b.center, Vector3.up, deltaDegrees);
        currentYawDegrees = Mathf.Repeat(currentYawDegrees + deltaDegrees, 360f);
        OnOrbitChanged?.Invoke(CurrentYawDegrees);
    }

    /// <summary>
    /// Putar orientasi diorama secara bebas pada sumbu horizontal (Yaw) dan vertikal mengikuti kamera (Pitch).
    /// </summary>
    public void FreeRotate(float deltaYawDegrees, float deltaPitchDegrees)
    {
        if (spawnedCurug == null) return;
        bool hasYaw = !Mathf.Approximately(deltaYawDegrees, 0f);
        bool hasPitch = !Mathf.Approximately(deltaPitchDegrees, 0f);
        if (!hasYaw && !hasPitch) return;

        Bounds b = GetBounds();
        Vector3 center = b.center;

        if (hasYaw)
        {
            spawnedCurug.transform.RotateAround(center, Vector3.up, deltaYawDegrees);
            currentYawDegrees = Mathf.Repeat(currentYawDegrees + deltaYawDegrees, 360f);
        }

        if (hasPitch)
        {
            Camera cam = Camera.main;
            Vector3 pitchAxis = cam != null ? cam.transform.right : Vector3.right;
            spawnedCurug.transform.RotateAround(center, pitchAxis, deltaPitchDegrees);
            currentPitchDegrees = Mathf.Repeat(currentPitchDegrees + deltaPitchDegrees + 180f, 360f) - 180f;
        }

        OnOrbitChanged?.Invoke(CurrentYawDegrees);
    }

    public void ResetOrbit()
    {
        if (spawnedCurug == null) return;
        Bounds before = GetBounds();
        spawnedCurug.transform.rotation = initialYawRotation;
        currentYawDegrees = 0f;
        currentPitchDegrees = 0f;
        userPanViewportOffset = Vector2.zero;
        if (IsDiorama3DMode || activeAnchor == null)
        {
            CenterDioramaForFixedCamera();
        }
        else
        {
            Vector3 anchor = new Vector3(before.center.x, before.min.y, before.center.z);
            AnchorTo(anchor);
        }
        OnOrbitChanged?.Invoke(0f);
    }

    public void SetPlacementLocked(bool locked)
    {
        IsPlacementLocked = locked;
    }

    /// <summary>
    /// Menempatkan diorama di titik bidang AR tengah layar, atau langsung di pusat viewport kamera pada Mode Diorama 3D / fallback non-AR.
    /// </summary>
    public bool PlaceAtScreenCenterOrFallback()
    {
        if (spawnedCurug != null)
        {
            spawnedCurug.SetActive(true);
            if (IsDiorama3DMode || activeAnchor == null)
            {
                CenterDioramaForFixedCamera();
            }
            return true;
        }

        if (IsDiorama3DMode)
        {
            if (curugPrefab != null && Camera.main != null)
            {
                Vector3 targetPoint = Camera.main.ViewportToWorldPoint(
                    new Vector3(targetViewportCenter.x, targetViewportCenter.y, DefaultDioramaDistance)
                );
                Spawn(targetPoint);
                CenterDioramaForFixedCamera();
                return true;
            }
            return false;
        }

        if (curugPrefab != null)
        {
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (TryRaycastPlane(center, out ARRaycastHit hit))
            {
                Spawn(hit.pose.position, hit.trackable as ARPlane, hit.pose);
                return true;
            }
        }

        if (curugPrefab != null && Camera.main != null)
        {
            Vector3 fallbackPoint = Camera.main.ViewportToWorldPoint(
                new Vector3(targetViewportCenter.x, targetViewportCenter.y, DefaultDioramaDistance)
            );
            Spawn(fallbackPoint);
            CenterDioramaForFixedCamera();
            return true;
        }

        return false;
    }

    /// <summary>
    /// Hapus curug dan mulai ulang penempatan. Hubungkan ke tombol "Reset" di UI.
    /// </summary>
    public void ResetPlacement()
    {
        if (isAttachedPreview)
        {
            SetTargetWidthMeters(targetWidthMeters);
            ResetOrbit();
            SetPlacementLocked(false);
            return;
        }

        ClearActiveAnchor();

        if (spawnedCurug != null)
        {
            Destroy(spawnedCurug);
        }

        spawnedCurug = null;
        meshRenderers = null;
        planesHidden = false;
        IsPlacementLocked = false;
        scaleFactor = 1f;
        currentYawDegrees = 0f;
        currentPitchDegrees = 0f;
        userPanViewportOffset = Vector2.zero;

        if (planeManager != null)
        {
            planeManager.SetTrackablesActive(true);
        }

        OnPlacementStateChanged?.Invoke(false);
        OnScaleWidthChanged?.Invoke(targetWidthMeters);
        OnOrbitChanged?.Invoke(0f);
    }
}
