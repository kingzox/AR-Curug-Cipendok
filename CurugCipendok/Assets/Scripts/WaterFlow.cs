using UnityEngine;

/// <summary>
/// Menggerakkan tekstur air terjun & sungai (UV scrolling) dan mengubah warna air sesuai cuaca.
/// Mode scroll dipilih OTOMATIS berdasarkan properti yang ada di material:
///   1. "_FlowOffset" (Vector)  -> Shader Graph custom buatanmu (paling disarankan)
///   2. "baseColorTexture_ST"   -> shader glTFast (Shader Graph bawaan hasil import GLB)
///   3. "_BaseMap" / "_MainTex" -> URP Lit/Unlit atau Built-in (SetTextureOffset)
/// Syarat: tekstur air harus Wrap Mode = Repeat dan air harus punya material SENDIRI
/// (jangan satu atlas bareng batu, kalau tidak batunya ikut bergeser).
/// </summary>
public class WaterFlow : MonoBehaviour
{
    [Header("Kecepatan Aliran (kondisi Cerah)")]
    [Tooltip("Arah & kecepatan scroll UV per detik. Air terjun biasanya (0, -0.6). Sungai tergantung arah UV mesh-nya, coba (0.4, 0) atau (0, 0.4).")]
    public Vector2 baseScrollSpeed = new Vector2(0f, -0.6f);

    [Header("Material")]
    [Tooltip("Index material di Renderer (kalau mesh punya lebih dari 1 material)")]
    public int materialIndex = 0;

    [Header("Warna Air")]
    [Tooltip("Kalau dicentang, warna awal dipaksa ke Water Tint. Kalau tidak, dipakai warna asli material.")]
    public bool overrideStartTint = false;
    public Color waterTint = Color.white;

    [Header("Transisi Cuaca")]
    [Tooltip("Semakin besar, perpindahan antar cuaca semakin cepat")]
    public float blendSpeed = 1.5f;

    [Header("Debug")]
    public bool logDetectedMode = true;

    private enum ScrollMode { None, CustomOffsetProperty, GltfTextureTransform, TextureOffset }

    private static readonly int FlowOffsetId = Shader.PropertyToID("_FlowOffset");
    private static readonly int GltfStId = Shader.PropertyToID("baseColorTexture_ST");

    private static readonly string[] TexProps = { "baseColorTexture", "_BaseMap", "_MainTex" };
    private static readonly string[] ColorProps = { "baseColorFactor", "_BaseColor", "_Color" };

    private Material material;
    private ScrollMode mode = ScrollMode.None;
    private int texId;
    private int colorId;
    private bool hasColor;
    private bool initialized;

    private Vector2 offset = Vector2.zero;
    private Vector2 gltfScale = Vector2.one;

    private float currentMultiplier = 1f;
    private float targetMultiplier = 1f;
    private Color currentTint = Color.white;
    private Color targetTint = Color.white;

    // Inisialisasi dibuat "lazy" supaya aman dipanggil dari script lain
    // sebelum Start() script ini sempat jalan (urutan Start antar script tidak pasti).
    private bool EnsureInit()
    {
        if (initialized) return material != null;
        initialized = true;

        Renderer r = GetComponent<Renderer>();
        if (r == null)
        {
            Debug.LogWarning($"[WaterFlow] {name}: tidak ada Renderer.", this);
            return false;
        }

        // .materials membuat instance material per-objek (aset asli tidak ikut berubah)
        Material[] mats = r.materials;
        if (materialIndex < 0 || materialIndex >= mats.Length)
        {
            Debug.LogWarning($"[WaterFlow] {name}: materialIndex {materialIndex} di luar jangkauan, pakai 0.", this);
            materialIndex = 0;
        }
        material = mats[materialIndex];

        // Deteksi mode scroll
        if (material.HasProperty(FlowOffsetId))
        {
            mode = ScrollMode.CustomOffsetProperty;
        }
        else if (material.HasProperty(GltfStId))
        {
            mode = ScrollMode.GltfTextureTransform;
            Vector4 st = material.GetVector(GltfStId);
            gltfScale = new Vector2(
                Mathf.Approximately(st.x, 0f) ? 1f : st.x,
                Mathf.Approximately(st.y, 0f) ? 1f : st.y);
            offset = new Vector2(st.z, st.w);
        }
        else
        {
            foreach (string prop in TexProps)
            {
                int id = Shader.PropertyToID(prop);
                if (material.HasProperty(id))
                {
                    texId = id;
                    mode = ScrollMode.TextureOffset;
                    break;
                }
            }
        }

        // Deteksi properti warna
        foreach (string prop in ColorProps)
        {
            int id = Shader.PropertyToID(prop);
            if (material.HasProperty(id))
            {
                colorId = id;
                hasColor = true;
                break;
            }
        }

        if (hasColor)
        {
            currentTint = overrideStartTint ? waterTint : material.GetColor(colorId);
            targetTint = currentTint;
            material.SetColor(colorId, currentTint);
        }

        if (mode == ScrollMode.None)
        {
            Debug.LogWarning($"[WaterFlow] {name}: tidak ada properti tekstur yang dikenali di shader '{material.shader.name}'. Air tidak akan bergerak.", this);
        }
        else if (logDetectedMode)
        {
            Debug.Log($"[WaterFlow] {name}: mode scroll = {mode} (shader: {material.shader.name})", this);
        }

        return true;
    }

    void Start()
    {
        EnsureInit();
    }

    void Update()
    {
        if (!EnsureInit()) return;

        // Transisi halus (kecepatan & warna) saat cuaca berubah
        float k = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
        currentMultiplier = Mathf.Lerp(currentMultiplier, targetMultiplier, k);

        if (hasColor)
        {
            currentTint = Color.Lerp(currentTint, targetTint, k);
            material.SetColor(colorId, currentTint);
        }

        if (mode == ScrollMode.None) return;

        // Offset diakumulasi, jadi saat kecepatan berubah tidak ada "lompatan" gambar.
        // Untuk mode CustomOffsetProperty (_FlowOffset dengan 2 lapisan kecepatan berbeda),
        // bungkus di kelipatan 1000 agar lapisan kedua (_Layer2Speed mis. -0.6/-0.8) tidak melompat saat wrap.
        float wrapLimit = (mode == ScrollMode.CustomOffsetProperty) ? 1000f : 1f;
        offset += baseScrollSpeed * (currentMultiplier * Time.deltaTime);
        offset.x = Mathf.Repeat(offset.x, wrapLimit);
        offset.y = Mathf.Repeat(offset.y, wrapLimit);

        switch (mode)
        {
            case ScrollMode.CustomOffsetProperty:
                material.SetVector(FlowOffsetId, new Vector4(offset.x, offset.y, 0f, 0f));
                break;

            case ScrollMode.GltfTextureTransform:
                material.SetVector(GltfStId, new Vector4(gltfScale.x, gltfScale.y, offset.x, offset.y));
                break;

            case ScrollMode.TextureOffset:
                material.SetTextureOffset(texId, offset);
                break;
        }
    }

    /// <summary>
    /// Dipanggil CurugWeatherVisuals saat cuaca berubah.
    /// multiplier = pengali dari baseScrollSpeed (1 = normal).
    /// </summary>
    public void SetWeatherIntensity(float multiplier, Color tint, bool instant = false)
    {
        EnsureInit();

        targetMultiplier = multiplier;
        targetTint = tint;

        if (instant)
        {
            currentMultiplier = multiplier;
            currentTint = tint;
            if (material != null && hasColor)
            {
                material.SetColor(colorId, currentTint);
            }
        }
    }

    void OnDestroy()
    {
        // Material instance dari .materials harus dibersihkan manual
        if (material != null)
        {
            Destroy(material);
        }
    }
}
