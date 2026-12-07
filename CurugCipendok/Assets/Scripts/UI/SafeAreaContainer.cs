using UnityEngine;

/// <summary>
/// Menyesuaikan RectTransform ke Android Safe Area (notch, punch-hole camera cutout,
/// status bar, dan gesture bar bawah) serta beradaptasi otomatis saat rotasi layar.
/// Zero alokasi memori per frame.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaContainer : MonoBehaviour
{
    public bool conformTop = true;
    public bool conformBottom = true;
    public bool conformLeft = true;
    public bool conformRight = true;

    private RectTransform rectTransform;
    private Rect lastSafeArea = new Rect(-1f, -1f, -1f, -1f);
    private Vector2Int lastScreenSize = new Vector2Int(-1, -1);
    private ScreenOrientation lastOrientation = ScreenOrientation.AutoRotation;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        ApplySafeArea();
    }

    void OnEnable()
    {
        ApplySafeArea();
    }

    void Update()
    {
        if (lastSafeArea != Screen.safeArea ||
            lastScreenSize.x != Screen.width ||
            lastScreenSize.y != Screen.height ||
            lastOrientation != Screen.orientation)
        {
            ApplySafeArea();
        }
    }

    public void ApplySafeArea()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (Screen.width <= 0 || Screen.height <= 0) return;

        Rect safe = Screen.safeArea;
        lastSafeArea = safe;
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
        lastOrientation = Screen.orientation;

        Vector2 anchorMin = safe.position;
        Vector2 anchorMax = safe.position + safe.size;

        anchorMin.x = conformLeft ? Mathf.Clamp01(anchorMin.x / Screen.width) : 0f;
        anchorMin.y = conformBottom ? Mathf.Clamp01(anchorMin.y / Screen.height) : 0f;
        anchorMax.x = conformRight ? Mathf.Clamp01(anchorMax.x / Screen.width) : 1f;
        anchorMax.y = conformTop ? Mathf.Clamp01(anchorMax.y / Screen.height) : 1f;

        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
