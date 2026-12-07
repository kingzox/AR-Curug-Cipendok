using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Pabrik komponen uGUI + TextMeshPro modular sesuai Biophilic Nature Design System.
/// Menjamin semua elemen dekoratif/teks memiliki raycastTarget = false (optimasi Android UI),
/// serta semua tombol interaktif mematuhi ukuran sentuh minimal 48dp.
/// </summary>
public static class CurugUIFactory
{
    public static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.localScale = Vector3.one;
        return rt;
    }

    public static RectTransform StretchFill(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        return rt;
    }

    /// <summary>
    /// Menambahkan nested Canvas + GraphicRaycaster + CanvasGroup pada root tiap layar
    /// agar rebuild layout/mesh uGUI terisolasi per-layar (optimasi Mobile Android) dan mendukung transisi fade halus.
    /// </summary>
    public static CanvasGroup AttachSubCanvas(GameObject screenGo)
    {
        if (screenGo == null) return null;

        Canvas subCanvas = screenGo.GetComponent<Canvas>();
        if (subCanvas == null) subCanvas = screenGo.AddComponent<Canvas>();
        subCanvas.overrideSorting = false;

        if (screenGo.GetComponent<GraphicRaycaster>() == null)
        {
            screenGo.AddComponent<GraphicRaycaster>();
        }

        CanvasGroup cg = screenGo.GetComponent<CanvasGroup>();
        if (cg == null) cg = screenGo.AddComponent<CanvasGroup>();
        cg.alpha = 1f;
        cg.interactable = true;
        cg.blocksRaycasts = true;
        return cg;
    }

    public static Image CreatePanel(
        string name, Transform parent, Sprite sprite, Color color,
        bool sliced = true, bool raycast = false)
    {
        RectTransform rt = CreateRect(name, parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = (sprite != null && sliced) ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = raycast;
        return img;
    }

    public static Image AddBorderOverlay(Transform parent, Sprite outlineSprite, Color borderColor)
    {
        Image border = CreatePanel("Border", parent, outlineSprite, borderColor, sliced: true, raycast: false);
        StretchFill(border.rectTransform);
        LayoutElement le = border.gameObject.AddComponent<LayoutElement>();
        le.ignoreLayout = true;
        return border;
    }

    public static TMP_Text CreateText(
        string name, Transform parent, string text, float size, Color color,
        TMP_FontAsset font, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft,
        bool wrap = false)
    {
        RectTransform rt = CreateRect(name, parent);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        if (font != null) tmp.font = font;
        tmp.alignment = align;
        tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static Image CreateIcon(string name, Transform parent, Sprite icon, Color tint, float size = 20f)
    {
        RectTransform rt = CreateRect(name, parent);
        rt.sizeDelta = new Vector2(size, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = icon;
        img.color = tint;
        img.preserveAspect = true;
        img.raycastTarget = false;
        LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = size;
        le.preferredHeight = size;
        le.minWidth = size;
        le.minHeight = size;
        return img;
    }

    public static Button CreateCircleIconButton(
        string name, Transform parent, CurugSpriteLibrary sprites, Sprite icon,
        Color bgColor, Color iconColor, float diameter, UnityAction onClick,
        Color? borderColor = null, float iconSize = 20f)
    {
        float d = Mathf.Max(44f, diameter);
        Image bg = CreatePanel(name, parent, sprites.circle, bgColor, sliced: false, raycast: true);
        bg.rectTransform.sizeDelta = new Vector2(d, d);

        LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = d;
        le.preferredHeight = d;
        le.minWidth = d;
        le.minHeight = d;

        if (borderColor.HasValue && sprites.circleOutline != null)
        {
            Image br = CreatePanel("Ring", bg.transform, sprites.circleOutline, borderColor.Value, sliced: false, raycast: false);
            StretchFill(br.rectTransform);
        }

        Image ic = CreateIcon("Icon", bg.transform, icon, iconColor, iconSize);
        ic.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        ic.rectTransform.anchoredPosition = Vector2.zero;

        Button btn = bg.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        ConfigureButtonColors(btn);
        if (onClick != null) btn.onClick.AddListener(onClick);
        return btn;
    }

    public static Button CreatePillButton(
        string name, Transform parent, CurugSpriteLibrary sprites,
        string label, Color bgColor, Color textColor, TMP_FontAsset font,
        float height, UnityAction onClick,
        Sprite leadingIcon = null, Color? iconColor = null,
        Color? borderColor = null, float fontSize = 14f)
    {
        float h = Mathf.Max(44f, height);
        Image bg = CreatePanel(name, parent, sprites.rounded24, bgColor, sliced: true, raycast: true);
        bg.rectTransform.sizeDelta = new Vector2(0f, h);

        LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = h;
        le.minHeight = h;

        if (borderColor.HasValue && sprites.outline24 != null)
        {
            AddBorderOverlay(bg.transform, sprites.outline24, borderColor.Value);
        }

        HorizontalLayoutGroup hlg = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 8f;
        hlg.padding = new RectOffset(16, 16, 0, 0);
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        if (leadingIcon != null)
        {
            CreateIcon("Icon", bg.transform, leadingIcon, iconColor ?? textColor, 18f);
        }

        TMP_Text txt = CreateText("Label", bg.transform, label, fontSize, textColor, font, TextAlignmentOptions.Center);
        txt.enableAutoSizing = false;
        ContentSizeFitter csf = txt.gameObject.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Button btn = bg.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        ConfigureButtonColors(btn);
        if (onClick != null) btn.onClick.AddListener(onClick);
        return btn;
    }

    public static Button CreateChipButton(
        string name, Transform parent, CurugSpriteLibrary sprites,
        string label, TMP_FontAsset font, float height, UnityAction onClick, float fontSize = 13f)
    {
        Image bg = CreatePanel(name, parent, sprites.rounded16, Color.white, sliced: true, raycast: true);
        LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = Mathf.Max(42f, height);
        le.minHeight = Mathf.Max(42f, height);
        le.flexibleWidth = 1f;

        AddBorderOverlay(bg.transform, sprites.outline16, new Color(1f, 1f, 1f, 0.14f));

        TMP_Text txt = CreateText("Label", bg.transform, label, fontSize, Color.white, font, TextAlignmentOptions.Center);
        StretchFill(txt.rectTransform, 6f, 0f, 6f, 0f);

        Button btn = bg.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        ConfigureButtonColors(btn);
        if (onClick != null) btn.onClick.AddListener(onClick);
        return btn;
    }

    public static void StyleChip(Button chip, bool active, CurugTheme theme, bool whiteWhenActive = false)
    {
        if (chip == null || theme == null) return;
        Image bg = chip.GetComponent<Image>();
        Image border = chip.transform.Find("Border")?.GetComponent<Image>();
        TMP_Text label = chip.transform.Find("Label")?.GetComponent<TMP_Text>();

        if (active)
        {
            if (bg != null) bg.color = whiteWhenActive ? theme.pureCloud : theme.fernLime;
            if (border != null) border.color = Color.clear;
            if (label != null) label.color = whiteWhenActive ? theme.inkPrimary : theme.fernInkDark;
        }
        else
        {
            if (bg != null) bg.color = theme.glassChipFill;
            if (border != null) border.color = theme.glassChipBorder;
            if (label != null) label.color = theme.darkTextPrimary;
        }
    }

    public static void ConfigureButtonColors(Button btn)
    {
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.95f, 0.98f, 0.96f, 1f);
        cb.pressedColor = new Color(0.84f, 0.88f, 0.85f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.55f);
        cb.fadeDuration = 0.10f;
        btn.colors = cb;
    }

    public static VerticalLayoutGroup AddVLayout(
        GameObject go, float spacing, int padL, int padR, int padT, int padB,
        bool controlW = true, bool controlH = true, bool expandW = true, bool expandH = false)
    {
        VerticalLayoutGroup v = go.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.padding = new RectOffset(padL, padR, padT, padB);
        v.childControlWidth = controlW;
        v.childControlHeight = controlH;
        v.childForceExpandWidth = expandW;
        v.childForceExpandHeight = expandH;
        return v;
    }

    public static HorizontalLayoutGroup AddHLayout(
        GameObject go, float spacing, int padL, int padR, int padT, int padB,
        TextAnchor align = TextAnchor.MiddleLeft,
        bool controlW = true, bool controlH = true, bool expandW = false, bool expandH = false)
    {
        HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.padding = new RectOffset(padL, padR, padT, padB);
        h.childAlignment = align;
        h.childControlWidth = controlW;
        h.childControlHeight = controlH;
        h.childForceExpandWidth = expandW;
        h.childForceExpandHeight = expandH;
        return h;
    }
}
