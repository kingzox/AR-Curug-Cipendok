using UnityEngine;

/// <summary>
/// Pasang script ini ke objek 'waterfall' untuk mengecek status material dan tekstur secara live di Inspector
/// </summary>
public class WaterDiagnostics : MonoBehaviour
{
    void Start()
    {
        Renderer r = GetComponent<Renderer>();
        if (r == null)
        {
            Debug.LogError($"[Diagnostics] {name}: Tidak ada Renderer!");
            return;
        }

        Material m = r.material;
        Debug.Log($"=== DIAGNOSTIK WATERFALL ===");
        Debug.Log($"Objek: {name}");
        Debug.Log($"Shader yang dipakai: {m.shader.name}");
        Debug.Log($"Jumlah Texture Properties: {m.GetTexturePropertyNames().Length}");
        foreach (var texName in m.GetTexturePropertyNames())
        {
            Texture t = m.GetTexture(texName);
            Debug.Log($" - Properti Tekstur: {texName} = {(t != null ? t.name : "KOSONG/NULL")}");
        }
        Debug.Log($"============================");
    }
}
