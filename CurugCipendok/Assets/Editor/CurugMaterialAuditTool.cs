#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Menu: Tools > Curug AR > 0. Audit Material & Scene
/// Melakukan audit live di Unity Editor terhadap prefab/scene aktif, mendeteksi material rusak/magenta,
/// menghitung statistik vertex/triangle/draw-call statis, dan menulis laporan ke Docs/AuditMaterial_LiveEditor.md.
/// Idempotent dan aman dijalankan berkali-kali.
/// </summary>
public static class CurugMaterialAuditTool
{
    private const string OutputReportPath = "Docs/AuditMaterial_LiveEditor.md";

    [MenuItem("Tools/Curug AR/0. Audit Material & Scene", priority = 0)]
    public static void RunLiveAudit()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("# Audit Live Unity Editor — AR Curug Cipendok");
        sb.AppendLine();
        sb.AppendLine($"- **Unity:** {Application.unityVersion}");
        sb.AppendLine($"- **Build Target Aktif:** {EditorUserBuildSettings.activeBuildTarget}");
        sb.AppendLine($"- **Color Space:** {PlayerSettings.colorSpace}");
        sb.AppendLine($"- **Active Render Pipeline:** {(GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "NULL")}");
        sb.AppendLine($"- **Quality Render Pipeline:** {(QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "Mengikuti GraphicsSettings")}");
        sb.AppendLine($"- **RenderSettings.sun:** {(RenderSettings.sun != null ? RenderSettings.sun.name : "NULL (BELUM DI-ASSIGN!)")}");
        sb.AppendLine();

        // 1. Audit semua Material di Assets/
        sb.AppendLine("## 1. Audit Material di Folder Assets/");
        sb.AppendLine("| Path | Shader | Status |");
        sb.AppendLine("|---|---|---|");

        string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
        int brokenCount = 0;
        foreach (string guid in matGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;

            string shaderName = mat.shader != null ? mat.shader.name : "NULL";
            bool broken = mat.shader == null ||
                          shaderName.Contains("InternalErrorShader") ||
                          !mat.shader.isSupported;
            if (broken) brokenCount++;

            string status = broken ? "RUSAK / MAGENTA" : "OK";
            sb.AppendLine($"| `{path}` | `{shaderName}` | {status} |");
        }
        sb.AppendLine();
        sb.AppendLine($"Total material diaudit: **{matGuids.Length}**, rusak/magenta: **{brokenCount}**.");
        sb.AppendLine();

        // 2. Audit semua Renderer aktif di Scene terbuka
        sb.AppendLine("## 2. Audit Renderer di Scene Aktif");
        sb.AppendLine("| GameObject | Aktif | Vertex | Triangle | Submesh | Material Slots | Status |");
        sb.AppendLine("|---|---|---:|---:|---:|---|---|");

        Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        long activeTris = 0;
        int activeRenderers = 0;
        int missingRefs = 0;

        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            Mesh m = mf != null ? mf.sharedMesh : null;
            int vtx = m != null ? m.vertexCount : 0;
            int tri = 0;
            int sub = m != null ? m.subMeshCount : 0;
            if (m != null)
            {
                for (int s = 0; s < m.subMeshCount; s++)
                    tri += (int)(m.GetIndexCount(s) / 3);
            }

            if (r.gameObject.activeInHierarchy && r.enabled)
            {
                activeRenderers++;
                activeTris += tri;
            }

            Material[] mats = r.sharedMaterials;
            List<string> matDesc = new List<string>();
            bool hasIssue = false;
            foreach (Material mat in mats)
            {
                if (mat == null)
                {
                    matDesc.Add("NULL");
                    hasIssue = true;
                    missingRefs++;
                }
                else
                {
                    string sh = mat.shader != null ? mat.shader.name : "NULL";
                    if (mat.shader == null || sh.Contains("InternalErrorShader")) hasIssue = true;
                    matDesc.Add($"{mat.name} ({sh})");
                }
            }

            // Hindari membanjiri tabel dengan ribuan node droplet
            if (r.name == "droplet" && !r.gameObject.activeInHierarchy) continue;

            sb.AppendLine($"| `{r.name}` | {(r.gameObject.activeInHierarchy ? "Ya" : "Tidak")} | {vtx:N0} | {tri:N0} | {sub} | {string.Join(", ", matDesc)} | {(hasIssue ? "PERIKSA" : "OK")} |");
        }

        sb.AppendLine();
        sb.AppendLine($"Renderer aktif di scene: **{activeRenderers}**, total triangle aktif: **{activeTris:N0}**, missing material slot: **{missingRefs}**.");

        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), OutputReportPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
        File.WriteAllText(fullPath, sb.ToString(), Encoding.UTF8);

        Debug.Log($"[CurugMaterialAuditTool] Audit selesai. Material rusak: {brokenCount}, Renderer aktif: {activeRenderers} ({activeTris:N0} tri). Laporan: {OutputReportPath}");
        EditorUtility.DisplayDialog(
            "Curug AR — Audit Material & Scene",
            $"Audit selesai.\n\nMaterial Assets: {matGuids.Length} (rusak: {brokenCount})\nRenderer aktif di scene: {activeRenderers} ({activeTris:N0} tri)\n\nLaporan tersimpan di:\n{OutputReportPath}",
            "OK");
    }
}
#endif
