using UnityEngine;

/// <summary>
/// Menggerakkan air terjun secara visual dan pasti terlihat 100%:
/// 1. Menggeser UV texture koordinat langsung pada Mesh (Mesh UV Scroll).
///    Metode ini bebas dari batasan Shader Graph / material locked!
/// 2. Mendukung pengaturan kecepatan dinamis sesuai cuaca.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
public class ProceduralWaterMotion : MonoBehaviour
{
    [Header("Kecepatan Aliran")]
    [Tooltip("Kecepatan jatuh air per detik")]
    public float flowSpeed = 1.2f;

    [Header("Kerapatan Gelombang (Tiling)")]
    public float uvTilingY = 4.0f;

    private Mesh mesh;
    private Vector2[] baseUVs;
    private Vector2[] currentUVs;
    private float offset = 0f;

    void Start()
    {
        MeshFilter mf = GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            // Buat instance mesh lokal agar tidak mengubah aset asli
            mesh = Instantiate(mf.sharedMesh);
            mf.mesh = mesh;

            baseUVs = mesh.uv;
            currentUVs = new Vector2[baseUVs.Length];

            // Terapkan tiling awal
            for (int i = 0; i < baseUVs.Length; i++)
            {
                baseUVs[i].y *= uvTilingY;
            }
        }
        else
        {
            Debug.LogError($"[ProceduralWaterMotion] Tidak ditemukan MeshFilter pada {name}!");
        }
    }

    void Update()
    {
        if (mesh == null || baseUVs == null) return;

        // Akumulasi pergerakan ke bawah
        offset += flowSpeed * Time.deltaTime;
        offset %= 1.0f;

        for (int i = 0; i < baseUVs.Length; i++)
        {
            currentUVs[i].x = baseUVs[i].x;
            currentUVs[i].y = baseUVs[i].y - offset;
        }

        // Terapkan UV baru ke mesh
        mesh.uv = currentUVs;
    }

    /// <summary>
    /// Update kecepatan saat cuaca berubah
    /// </summary>
    public void SetWeatherSpeed(float multiplier)
    {
        flowSpeed = 1.2f * multiplier;
    }
}
