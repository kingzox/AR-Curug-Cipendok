using System;
using System.Collections;
using System.IO;
using UnityEngine;

public readonly struct CaptureResult
{
    public readonly bool Success;
    public readonly string FilePath;
    public readonly string UserMessage;

    public CaptureResult(bool success, string filePath, string userMessage)
    {
        Success = success;
        FilePath = filePath;
        UserMessage = userMessage;
    }
}

/// <summary>
/// Layanan tangkapan layar AR (Screen 04 - Camera Snapshot).
/// Menyembunyikan sementara overlay UI selama 1 frame agar hasil foto bersih,
/// menyimpan PNG ke penyimpanan aplikasi dan pada Android menyalinnya ke Galeri (Pictures/CurugCipendok)
/// via Android MediaStore API tanpa plugin pihak ketiga.
/// </summary>
public class CurugCaptureService : MonoBehaviour
{
    private bool isCapturing;

    public bool IsCapturing => isCapturing;

    public void CaptureARSnapshot(CanvasGroup uiOverlayToHide, string atmosphereLabel, Action<CaptureResult> onCompleted)
    {
        if (isCapturing)
        {
            onCompleted?.Invoke(new CaptureResult(false, string.Empty, "Sedang memproses tangkapan sebelumnya..."));
            return;
        }

        StartCoroutine(CaptureRoutine(uiOverlayToHide, atmosphereLabel, onCompleted));
    }

    private IEnumerator CaptureRoutine(CanvasGroup uiOverlayToHide, string atmosphereLabel, Action<CaptureResult> onCompleted)
    {
        isCapturing = true;
        float prevAlpha = uiOverlayToHide != null ? uiOverlayToHide.alpha : 1f;
        if (uiOverlayToHide != null) uiOverlayToHide.alpha = 0f;

        yield return new WaitForEndOfFrame();

        Texture2D tex = null;
        try
        {
            tex = ScreenCapture.CaptureScreenshotAsTexture();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[CurugCaptureService] Gagal menangkap frame: {ex.Message}");
        }
        finally
        {
            if (uiOverlayToHide != null) uiOverlayToHide.alpha = prevAlpha;
        }

        if (tex == null)
        {
            isCapturing = false;
            onCompleted?.Invoke(new CaptureResult(false, string.Empty, "Gagal mengambil gambar kamera. Coba lagi."));
            yield break;
        }

        byte[] pngBytes;
        try
        {
            pngBytes = tex.EncodeToPNG();
        }
        finally
        {
            Destroy(tex);
        }

        string fileName = $"CurugCipendok_{DateTime.Now:yyyyMMdd_HHmmss}.png";
        string localDir = Path.Combine(Application.persistentDataPath, "Captures");
        string localPath = Path.Combine(localDir, fileName);

        bool savedLocally = false;
        try
        {
            Directory.CreateDirectory(localDir);
            File.WriteAllBytes(localPath, pngBytes);
            savedLocally = true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[CurugCaptureService] Gagal menulis file PNG lokal: {ex.Message}");
        }

        bool savedToGallery = false;
#if UNITY_ANDROID && !UNITY_EDITOR
        savedToGallery = TrySaveToAndroidGallery(pngBytes, fileName);
#endif

        isCapturing = false;
        string suffix = string.IsNullOrEmpty(atmosphereLabel) ? "AR" : atmosphereLabel;

        if (savedToGallery)
        {
            onCompleted?.Invoke(new CaptureResult(true, localPath, $"Tangkapan AR disimpan ke Galeri · {suffix}"));
        }
        else if (savedLocally)
        {
            onCompleted?.Invoke(new CaptureResult(true, localPath, $"Tangkapan AR disimpan · {suffix}"));
        }
        else
        {
            onCompleted?.Invoke(new CaptureResult(false, string.Empty, "Penyimpanan penuh atau tidak dapat diakses."));
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static bool TrySaveToAndroidGallery(byte[] pngBytes, string fileName)
    {
        try
        {
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaObject resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
            using (AndroidJavaObject values = new AndroidJavaObject("android.content.ContentValues"))
            using (AndroidJavaClass mediaStoreImages = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
            {
                values.Call("put", "_display_name", fileName);
                values.Call("put", "mime_type", "image/png");
                values.Call("put", "relative_path", "Pictures/CurugCipendok");

                AndroidJavaObject externalUri = mediaStoreImages.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
                AndroidJavaObject insertedUri = resolver.Call<AndroidJavaObject>("insert", externalUri, values);
                if (insertedUri == null) return false;

                using (AndroidJavaObject stream = resolver.Call<AndroidJavaObject>("openOutputStream", insertedUri))
                {
                    if (stream == null) return false;
                    stream.Call("write", pngBytes);
                    stream.Call("flush");
                }
                return true;
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[CurugCaptureService] MediaStore Android fallback: {ex.Message}");
            return false;
        }
    }
#endif
}
