#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Menu:
/// - Tools > Curug AR > 6. Tangkap Screenshot & Statistik (Saat Play Mode)
/// - Tools > Curug AR > 7. Build Android Development APK
///
/// Membantu verifikasi Fase 7 secara objektif: menyimpan screenshot ke Docs/Screenshots/
/// (termasuk 2 frame Cerah berjeda untuk pembuktian gerak aliran air, plus Gerimis & Badai),
/// mencetak draw call, SetPass, jumlah triangle, dan jumlah partikel hidup saat Badai.
/// Idempotent.
/// </summary>
public static class CurugVerificationTool
{
    private const string ScreenshotDir = "Docs/Screenshots";
    private const string DevApkPath = "Builds/CurugCipendok_Dev.apk";

    private static int step = -1;
    private static double nextTime;

    [MenuItem("Tools/Curug AR/6. Tangkap Screenshot 3 Cuaca (Saat Play Mode)", priority = 60)]
    public static void CaptureThreeStatesMenu()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Curug AR — Screenshot Verifikasi",
                "Buka Assets/Scenes/CurugPreview.unity dan masuk ke Play Mode terlebih dahulu, lalu jalankan menu ini lagi.",
                "OK");
            return;
        }

        Directory.CreateDirectory(ScreenshotDir);
        // Pastikan simulasi Play Mode tetap berjalan meski jendela Unity tidak sedang fokus
        Application.runInBackground = true;
        step = 0;
        nextTime = Time.unscaledTime;
        EditorApplication.update -= StepCapture;
        EditorApplication.update += StepCapture;
        Debug.Log("[CurugVerificationTool] Memulai urutan tangkapan screenshot 3 cuaca (Cerah F1/F2, Gerimis, Badai)...");
    }

    private static void StepCapture()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorApplication.update -= StepCapture;
            step = -1;
            return;
        }

        if (Time.unscaledTime < nextTime) return;

        CurugWeatherVisuals visuals = Object.FindFirstObjectByType<CurugWeatherVisuals>();
        if (visuals == null)
        {
            Debug.LogError("[CurugVerificationTool] CurugWeatherVisuals tidak ditemukan di scene aktif.");
            EditorApplication.update -= StepCapture;
            step = -1;
            return;
        }

        switch (step)
        {
            case 0:
                ApplyWeather(visuals, WeatherState.Cerah);
                nextTime = Time.unscaledTime + 2.5f;
                step = 1;
                break;

            case 1:
                CaptureAndLog("Cerah_Frame1.png", "Cerah (Frame 1)");
                nextTime = Time.unscaledTime + 1.0f;
                step = 2;
                break;

            case 2:
                CaptureAndLog("Cerah_Frame2.png", "Cerah (Frame 2, +1s)");
                nextTime = Time.unscaledTime + 0.25f;
                step = 3;
                break;

            case 3:
                ApplyWeather(visuals, WeatherState.Gerimis);
                nextTime = Time.unscaledTime + 4.0f;
                step = 4;
                break;

            case 4:
                CaptureAndLog("Gerimis.png", "Gerimis");
                nextTime = Time.unscaledTime + 0.25f;
                step = 5;
                break;

            case 5:
                ApplyWeather(visuals, WeatherState.Badai);
                nextTime = Time.unscaledTime + 4.5f;
                step = 6;
                break;

            case 6:
                CaptureAndLog("Badai.png", "Badai");
                Debug.Log($"[CurugVerificationTool] Selesai! Semua screenshot tersimpan di {ScreenshotDir}/.");
                EditorApplication.update -= StepCapture;
                step = -1;
                break;
        }
    }

    private static void ApplyWeather(CurugWeatherVisuals visuals, WeatherState state)
    {
        if (WeatherManager.Instance != null)
            WeatherManager.Instance.SetWeatherManually((int)state);
        else
            visuals.ApplyWeatherState(state, false);
    }

    private static void CaptureAndLog(string fileName, string label)
    {
        string path = Path.Combine(ScreenshotDir, fileName);
        ScreenCapture.CaptureScreenshot(path);

        int particles = 0;
        foreach (ParticleSystem ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
        {
            if (ps != null) particles += ps.particleCount;
        }

        Debug.Log($"[CurugVerificationTool] [{label}] Screenshot -> {path} | " +
                  $"DrawCalls={UnityStats.drawCalls}, SetPass={UnityStats.setPassCalls}, " +
                  $"Batches={UnityStats.batches}, Tris={UnityStats.triangles:N0}, LiveParticles={particles}");
    }

    [MenuItem("Tools/Curug AR/7. Build Android Development APK", priority = 70)]
    public static void BuildAndroidDevApk()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DevApkPath));

        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = new[] { CurugARPrefabAndSceneSetup.ARScenePath },
            locationPathName = DevApkPath,
            target = BuildTarget.Android,
            options = BuildOptions.Development | BuildOptions.AllowDebugging
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;

        string msg = $"Hasil Build Android Dev: {summary.result}\n" +
                     $"Ukuran: {summary.totalSize / (1024f * 1024f):F2} MB\n" +
                     $"Waktu: {summary.totalTime.TotalSeconds:F1} detik\n" +
                     $"Error: {summary.totalErrors}, Warning: {summary.totalWarnings}\n" +
                     $"Output: {DevApkPath}";

        Debug.Log("[CurugVerificationTool] " + msg);
        EditorUtility.DisplayDialog("Curug AR — Build Android Dev", msg, "OK");
    }
}
#endif
