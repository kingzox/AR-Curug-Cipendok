#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Menu: Tools > Curug AR > 1b. Optimasi Mesh Mobile (Decimate Vegetasi Berat)
///
/// Membaca mesh vegetasi ber-polygon ekstrem dari Assets/curug baked.glb (read-only, GLB TIDAK diubah)
/// dan menghasilkan salinan mesh ringan di Assets/Meshes/ agar total triangle scene turun dari
/// ~5,22 juta menjadi ~300 ribu (hemat ~94% polygon untuk FPS tinggi di HP Android):
/// - CurugFerns_Mobile.asset  : 1.946.880 tri -> ~64.000 tri (pakis dipertahankan padat dekat air terjun/sungai, skala 1,45x)
/// - CurugGrass_Mobile.asset  :   944.172 tri -> ~56.000 tri (rumput distratifikasi & skala 1,8x agar rapat tanpa shimmer)
/// - CurugPine_Mobile.asset   : 1.025.169 tri -> ~28.000 tri (batang & cabang utama utuh, ranting mikro disaring)
/// Idempotent dan aman dijalankan berulang kali.
/// </summary>
public static class CurugMobileMeshOptimizer
{
    public const string GlbAssetPath = "Assets/curug baked.glb";
    public const string MeshFolder = "Assets/Meshes";
    public const string FernsMobilePath = "Assets/Meshes/CurugFerns_Mobile.asset";
    public const string GrassMobilePath = "Assets/Meshes/CurugGrass_Mobile.asset";
    public const string PineMobilePath  = "Assets/Meshes/CurugPine_Mobile.asset";

    [MenuItem("Tools/Curug AR/1b. Optimasi Mesh Mobile (Decimate Vegetasi)", priority = 15)]
    public static void RunMenu()
    {
        Run(true);
    }

    public static void Run(bool showDialog)
    {
        EnsureFolder(MeshFolder);

        GameObject glbRoot = AssetDatabase.LoadAssetAtPath<GameObject>(GlbAssetPath);
        if (glbRoot == null)
        {
            Debug.LogError($"[CurugMobileMeshOptimizer] GLB tidak ditemukan di {GlbAssetPath}");
            return;
        }

        int fernsBefore = 0, fernsAfter = 0;
        int grassBefore = 0, grassAfter = 0;
        int pineBefore  = 0, pineAfter  = 0;

        Mesh fernsSrc = FindMeshOnChild(glbRoot.transform, "terrain - ferns");
        if (fernsSrc != null)
        {
            fernsBefore = fernsSrc.triangles.Length / 3;
            Mesh fernsOpt = OptimizeScatterMesh(
                fernsSrc, "CurugFerns_Mobile",
                nearRate: 0.055f, farRate: 0.012f,
                scaleXZ: 1.55f, scaleY: 1.40f,
                seed: 1031);
            fernsAfter = fernsOpt.triangles.Length / 3;
            SaveMeshAsset(fernsOpt, FernsMobilePath);
        }

        Mesh grassSrc = FindMeshOnChild(glbRoot.transform, "terrain - grass");
        if (grassSrc != null)
        {
            grassBefore = grassSrc.triangles.Length / 3;
            Mesh grassOpt = OptimizeScatterMesh(
                grassSrc, "CurugGrass_Mobile",
                nearRate: 0.075f, farRate: 0.024f,
                scaleXZ: 1.95f, scaleY: 1.55f,
                seed: 2089);
            grassAfter = grassOpt.triangles.Length / 3;
            SaveMeshAsset(grassOpt, GrassMobilePath);
        }

        Mesh pineSrc = FindMeshOnChild(glbRoot.transform, "Monterey pine_02");
        if (pineSrc != null)
        {
            pineBefore = TotalTriangles(pineSrc);
            Mesh pineOpt = OptimizePineMesh(pineSrc, "CurugPine_Mobile", minTrunkIslandTris: 250, twigKeepModulo: 160);
            pineAfter = TotalTriangles(pineOpt);
            SaveMeshAsset(pineOpt, PineMobilePath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        int totalBefore = fernsBefore + grassBefore + pineBefore * 2;
        int totalAfter  = fernsAfter + grassAfter + pineAfter * 2;
        float savedPct = totalBefore > 0 ? (1f - (float)totalAfter / totalBefore) * 100f : 0f;

        string msg =
            $"Optimasi Mesh Mobile selesai (GLB asli tidak diubah):\n" +
            $"- Ferns : {fernsBefore:N0} -> {fernsAfter:N0} tri\n" +
            $"- Grass : {grassBefore:N0} -> {grassAfter:N0} tri\n" +
            $"- Pine x2: {pineBefore * 2:N0} -> {pineAfter * 2:N0} tri\n" +
            $"Total hemat vegetasi: {totalBefore:N0} -> {totalAfter:N0} tri (-{savedPct:F1}%)";

        Debug.Log("[CurugMobileMeshOptimizer] " + msg);
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug AR — Optimasi Mesh Mobile", msg, "OK");
        }
    }

    /// <summary>
    /// Menyaring pulau-pulau geometri berurutan pada mesh scatter Blender (pakis/rumput) secara deterministik,
    /// mempertahankan kepadatan tinggi di koridor air terjun/kolam/sungai, dan memperbesar skala rumpun tersisa
    /// terhadap pangkalnya agar tutupan hijau tetap rimbun dengan jauh lebih sedikit triangle.
    /// </summary>
    private static Mesh OptimizeScatterMesh(
        Mesh src, string meshName,
        float nearRate, float farRate,
        float scaleXZ, float scaleY,
        int seed)
    {
        Vector3[] srcPos = src.vertices;
        Vector3[] srcNrm = src.normals;
        Vector4[] srcTan = src.tangents;
        Vector2[] srcUv  = src.uv;
        Color32[] srcCol = src.colors32;
        int[] srcTris = src.triangles;

        bool hasNrm = srcNrm != null && srcNrm.Length == srcPos.Length;
        bool hasTan = srcTan != null && srcTan.Length == srcPos.Length;
        bool hasUv  = srcUv  != null && srcUv.Length  == srcPos.Length;
        bool hasCol = srcCol != null && srcCol.Length == srcPos.Length;

        List<(int triStart, int triCount)> islands = FindSequentialIslands(srcTris);

        List<Vector3> outPos = new List<Vector3>(srcPos.Length / 10);
        List<Vector3> outNrm = hasNrm ? new List<Vector3>(srcPos.Length / 10) : null;
        List<Vector4> outTan = hasTan ? new List<Vector4>(srcPos.Length / 10) : null;
        List<Vector2> outUv  = hasUv  ? new List<Vector2>(srcPos.Length / 10) : null;
        List<Color32> outCol = hasCol ? new List<Color32>(srcPos.Length / 10) : null;
        List<int> outTris = new List<int>(srcTris.Length / 10);

        Dictionary<int, int> remap = new Dictionary<int, int>(256);

        for (int i = 0; i < islands.Count; i++)
        {
            var isl = islands[i];
            int startIdx = isl.triStart * 3;
            int countIdx = isl.triCount * 3;

            // Hitung centroid & base Y pulau
            Vector3 sum = Vector3.zero;
            float minY = float.MaxValue;
            int minV = int.MaxValue, maxV = int.MinValue;
            for (int k = 0; k < countIdx; k++)
            {
                int v = srcTris[startIdx + k];
                if (v < minV) minV = v;
                if (v > maxV) maxV = v;
                Vector3 p = srcPos[v];
                sum += p;
                if (p.y < minY) minY = p.y;
            }
            Vector3 center = sum / Mathf.Max(1, countIdx);
            Vector3 pivot = new Vector3(center.x, minY, center.z);

            // Kepadatan lebih rapat di koridor hero (air terjun, kolam, sungai & tebing depan)
            bool isHeroCorridor = Mathf.Abs(center.x) < 85f && center.z > -85f && center.z < 145f;
            float keepProb = isHeroCorridor ? nearRate : farRate;

            if (Hash01(i, seed) > keepProb) continue;

            remap.Clear();
            for (int k = 0; k < countIdx; k++)
            {
                int oldV = srcTris[startIdx + k];
                if (!remap.TryGetValue(oldV, out int newV))
                {
                    newV = outPos.Count;
                    remap[oldV] = newV;

                    Vector3 d = srcPos[oldV] - pivot;
                    Vector3 scaled = new Vector3(pivot.x + d.x * scaleXZ, pivot.y + d.y * scaleY, pivot.z + d.z * scaleXZ);
                    outPos.Add(scaled);

                    if (hasNrm) outNrm.Add(srcNrm[oldV]);
                    if (hasTan) outTan.Add(srcTan[oldV]);
                    if (hasUv)  outUv.Add(srcUv[oldV]);
                    if (hasCol) outCol.Add(srcCol[oldV]);
                }
                outTris.Add(newV);
            }
        }

        Mesh dst = new Mesh { name = meshName };
        dst.indexFormat = outPos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        dst.SetVertices(outPos);
        if (hasNrm) dst.SetNormals(outNrm);
        if (hasTan) dst.SetTangents(outTan);
        if (hasUv)  dst.SetUVs(0, outUv);
        if (hasCol) dst.SetColors(outCol);
        dst.SetTriangles(outTris, 0, true);
        if (!hasNrm) dst.RecalculateNormals();
        if (!hasTan) dst.RecalculateTangents();
        dst.RecalculateBounds();
        return dst;
    }

    /// <summary>
    /// Mengoptimalkan Monterey pine_02 (1,02 juta tri): mempertahankan 100% pulau batang & cabang besar
    /// (>= minTrunkIslandTris), menyaring ranting mikro/jarum 1-tri, dan mempertahankan submesh ground secara utuh.
    /// </summary>
    private static Mesh OptimizePineMesh(Mesh src, string meshName, int minTrunkIslandTris, int twigKeepModulo)
    {
        Vector3[] srcPos = src.vertices;
        Vector3[] srcNrm = src.normals;
        Vector4[] srcTan = src.tangents;
        Vector2[] srcUv  = src.uv;

        bool hasNrm = srcNrm != null && srcNrm.Length == srcPos.Length;
        bool hasTan = srcTan != null && srcTan.Length == srcPos.Length;
        bool hasUv  = srcUv  != null && srcUv.Length  == srcPos.Length;

        List<Vector3> outPos = new List<Vector3>(32768);
        List<Vector3> outNrm = hasNrm ? new List<Vector3>(32768) : null;
        List<Vector4> outTan = hasTan ? new List<Vector4>(32768) : null;
        List<Vector2> outUv  = hasUv  ? new List<Vector2>(32768) : null;

        Dictionary<int, int> globalRemap = new Dictionary<int, int>(32768);
        int subCount = src.subMeshCount;
        List<int>[] outSubTris = new List<int>[subCount];

        for (int s = 0; s < subCount; s++)
        {
            outSubTris[s] = new List<int>();
            int[] subTris = src.GetTriangles(s);

            if (s == 0)
            {
                List<(int triStart, int triCount)> islands = FindSequentialIslands(subTris);
                int medCounter = 0;

                for (int i = 0; i < islands.Count; i++)
                {
                    var isl = islands[i];
                    bool keep = false;
                    if (isl.triCount >= minTrunkIslandTris)
                    {
                        keep = true; // Batang & cabang struktural utama
                    }
                    else if (isl.triCount >= 20)
                    {
                        medCounter++;
                        keep = (medCounter % twigKeepModulo) == 0;
                    }

                    if (!keep) continue;

                    int startIdx = isl.triStart * 3;
                    int countIdx = isl.triCount * 3;
                    for (int k = 0; k < countIdx; k++)
                    {
                        int oldV = subTris[startIdx + k];
                        outSubTris[s].Add(RemapVertex(oldV, srcPos, srcNrm, srcTan, srcUv, hasNrm, hasTan, hasUv, globalRemap, outPos, outNrm, outTan, outUv));
                    }
                }
            }
            else
            {
                // Submesh 1 (ground / pangkal akar ~2.947 tri) tetap utuh
                for (int k = 0; k < subTris.Length; k++)
                {
                    int oldV = subTris[k];
                    outSubTris[s].Add(RemapVertex(oldV, srcPos, srcNrm, srcTan, srcUv, hasNrm, hasTan, hasUv, globalRemap, outPos, outNrm, outTan, outUv));
                }
            }
        }

        Mesh dst = new Mesh { name = meshName };
        dst.indexFormat = outPos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        dst.SetVertices(outPos);
        if (hasNrm) dst.SetNormals(outNrm);
        if (hasTan) dst.SetTangents(outTan);
        if (hasUv)  dst.SetUVs(0, outUv);
        dst.subMeshCount = subCount;
        for (int s = 0; s < subCount; s++)
        {
            dst.SetTriangles(outSubTris[s], s, false);
        }
        if (!hasNrm) dst.RecalculateNormals();
        if (!hasTan) dst.RecalculateTangents();
        dst.RecalculateBounds();
        return dst;
    }

    private static int RemapVertex(
        int oldV,
        Vector3[] srcPos, Vector3[] srcNrm, Vector4[] srcTan, Vector2[] srcUv,
        bool hasNrm, bool hasTan, bool hasUv,
        Dictionary<int, int> map,
        List<Vector3> outPos, List<Vector3> outNrm, List<Vector4> outTan, List<Vector2> outUv)
    {
        if (map.TryGetValue(oldV, out int newV)) return newV;
        newV = outPos.Count;
        map[oldV] = newV;
        outPos.Add(srcPos[oldV]);
        if (hasNrm) outNrm.Add(srcNrm[oldV]);
        if (hasTan) outTan.Add(srcTan[oldV]);
        if (hasUv)  outUv.Add(srcUv[oldV]);
        return newV;
    }

    private static List<(int triStart, int triCount)> FindSequentialIslands(int[] tris)
    {
        int triCount = tris.Length / 3;
        List<(int, int)> islands = new List<(int, int)>();
        if (triCount == 0) return islands;

        int start = 0;
        int prefixMax = Mathf.Max(tris[0], Mathf.Max(tris[1], tris[2]));

        for (int t = 1; t < triCount; t++)
        {
            int a = tris[t * 3];
            int b = tris[t * 3 + 1];
            int c = tris[t * 3 + 2];
            int curMin = Mathf.Min(a, Mathf.Min(b, c));
            int curMax = Mathf.Max(a, Mathf.Max(b, c));

            if (curMin > prefixMax)
            {
                islands.Add((start, t - start));
                start = t;
            }
            if (curMax > prefixMax) prefixMax = curMax;
        }
        islands.Add((start, triCount - start));
        return islands;
    }

    private static float Hash01(int index, int seed)
    {
        unchecked
        {
            uint h = (uint)(index * 374761393 + seed * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= (h >> 16);
            return (h & 0x00FFFFFFu) / 16777215f;
        }
    }

    private static Mesh FindMeshOnChild(Transform root, string childName)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == childName)
            {
                MeshFilter mf = t.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) return mf.sharedMesh;
            }
        }
        return null;
    }

    private static int TotalTriangles(Mesh m)
    {
        int sum = 0;
        for (int i = 0; i < m.subMeshCount; i++)
            sum += (int)m.GetIndexCount(i) / 3;
        return sum;
    }

    private static void SaveMeshAsset(Mesh mesh, string assetPath)
    {
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        if (existing != null)
        {
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return;
        }
        AssetDatabase.CreateAsset(mesh, assetPath);
    }

    private static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath)) return;
        string[] parts = assetPath.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
#endif
