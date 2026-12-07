#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Menu:
/// - Tools > Curug AR > 5. Rakit Prefab AR & Scene (Preview + AR)
/// - Tools > Curug AR > Jalankan Semua Setup (Fase 1-6)
///
/// Merakit Assets/Prefabs/CurugCipendok_AR.prefab (salinan bersih ter-unpack dari GLB asli,
/// tanpa menyentuh file GLB), lengkap dengan:
///   - Material air & lingkungan URP teroptimasi (ASTC 6x6)
///   - Mesh air terjun UV arc-length (CurugWaterfall_UVFixed)
///   - WaterFlow pada waterfall, river, basin dengan arah aliran hasil analisis geometri
///   - CurugWaterFX (ImpactPoint tepat di permukaan kolam) & CurugRainSystem (anggaran <= 3.000 partikel)
///   - CurugSurfaceWetness, CurugWindController, 3 slot AudioSource (klip kosong untuk diisi pengguna)
///   - CurugWeatherVisuals (directionalLight dikosongkan agar auto-find RenderSettings.sun saat spawn)
/// Selain itu menyiapkan Assets/Scenes/CurugPreview.unity (pratinjau tanpa AR di skala 0,6 m)
/// dan mengonfigurasi Assets/Scenes/SampleScene.unity sebagai scene AR siap uji. Idempotent.
/// </summary>
public static class CurugARPrefabAndSceneSetup
{
    public const string PrefabFolder = "Assets/Prefabs";
    public const string CurugARPrefabPath = "Assets/Prefabs/CurugCipendok_AR.prefab";
    public const string ARPlanePrefabPath = "Assets/Prefabs/ARPlaneVisualizer.prefab";
    public const string PreviewScenePath = "Assets/Scenes/CurugPreview.unity";
    public const string ARScenePath = "Assets/Scenes/SampleScene.unity";

    // Node artefak Blender / prototipe scatter off-stage yang dibuang dari salinan prefab AR
    // (GLB asli di Assets/curug baked.glb tetap 100% utuh dan read-only)
    private static readonly HashSet<string> ExactJunkNames = new HashSet<string>
    {
        "fog - kabut", "smog", "smog.001", "cloud",
        "hujan - badai", "hujan - gerimis", "droplet",
        "GEO-body_male_realistic", "DOF", "driver",
        "light catcher", "light catcher.001", "reflect", "Wind",
        "Fern", "grass"
    };

    private static readonly string[] JunkPrefixes =
    {
        "Background_Tree_Atlas",
        "Tree_Branches_",
        "Tree_Trunk_",
        "rocks",
        "Rocks",
        "pebble"
    };

    [MenuItem("Tools/Curug AR/5. Rakit Prefab AR & Scene (Preview + AR)", priority = 50)]
    public static void RunMenu()
    {
        Run(true);
    }

    [MenuItem("Tools/Curug AR/Jalankan Semua Setup (Fase 1-6)", priority = 100)]
    public static void RunAllPhases()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        CurugTextureSetup.Run(false);
        CurugMobileMeshOptimizer.Run(false);
        CurugWaterMaterialSetup.Run(false, true);
        CurugEnvironmentMaterialSetup.Run(false, true);
        CurugMobileARSettingsSetup.Run(false);
        Run(false);
        CurugMaterialAuditTool.RunLiveAudit();

        EditorUtility.DisplayDialog(
            "Curug AR — Semua Setup Selesai (Fase 1–6)",
            "Seluruh setup selesai dijalankan:\n" +
            "1. Tekstur air, FX, & lingkungan (ASTC 6x6)\n" +
            "2. Material air Tier B (Curug/WaterSurface) + Fallback *_Lit + Fix UV Waterfall\n" +
            "3. Material lingkungan (batu, tanah, vegetasi sway)\n" +
            "4. Pengaturan URP Mobile, ARBackgroundRendererFeature, & PlayerSettings Android\n" +
            "5. Prefab Assets/Prefabs/CurugCipendok_AR.prefab, CurugPreview.unity, & SampleScene.unity\n\n" +
            "Langkah uji: buka Assets/Scenes/CurugPreview.unity lalu tekan Play untuk mengecek 3 cuaca & tangkap screenshot Fase 7.",
            "OK");
    }

    public static void Run(bool showDialog)
    {
        EnsureFolder(PrefabFolder);

        GameObject arPrefab = BuildCurugARPrefab();
        CurugAudioSetup.Run(false);
        GameObject planePrefab = BuildARPlanePrefab();

        if (arPrefab == null)
        {
            if (showDialog)
                EditorUtility.DisplayDialog("Curug AR — Gagal", "Gagal membuat CurugCipendok_AR.prefab. Periksa Console.", "OK");
            return;
        }

        BuildPreviewScene(arPrefab);
        ConfigureARScene(arPrefab, planePrefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string msg = $"Prefab siap: {CurugARPrefabPath}\nScene Preview: {PreviewScenePath}\nScene AR: {ARScenePath}";
        Debug.Log("[CurugARPrefabAndSceneSetup] " + msg);
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug AR — Prefab & Scene Siap", msg, "OK");
        }
    }

    private static GameObject BuildCurugARPrefab()
    {
        GameObject glbRoot = AssetDatabase.LoadAssetAtPath<GameObject>(CurugWaterMaterialSetup.GlbAssetPath);
        if (glbRoot == null)
        {
            Debug.LogError($"[CurugARPrefabAndSceneSetup] GLB tidak ditemukan di {CurugWaterMaterialSetup.GlbAssetPath}.");
            return null;
        }

        // Load material & mesh hasil Fase 2, 3, & Optimasi Mobile
        Mesh fixedWaterfallMesh = AssetDatabase.LoadAssetAtPath<Mesh>(CurugWaterMaterialSetup.FixedWaterfallMeshPath);
        Mesh fernsMobileMesh    = AssetDatabase.LoadAssetAtPath<Mesh>(CurugMobileMeshOptimizer.FernsMobilePath);
        Mesh grassMobileMesh    = AssetDatabase.LoadAssetAtPath<Mesh>(CurugMobileMeshOptimizer.GrassMobilePath);
        Mesh pineMobileMesh     = AssetDatabase.LoadAssetAtPath<Mesh>(CurugMobileMeshOptimizer.PineMobilePath);
        if (fernsMobileMesh == null || grassMobileMesh == null || pineMobileMesh == null)
        {
            CurugMobileMeshOptimizer.Run(false);
            fernsMobileMesh = AssetDatabase.LoadAssetAtPath<Mesh>(CurugMobileMeshOptimizer.FernsMobilePath);
            grassMobileMesh = AssetDatabase.LoadAssetAtPath<Mesh>(CurugMobileMeshOptimizer.GrassMobilePath);
            pineMobileMesh  = AssetDatabase.LoadAssetAtPath<Mesh>(CurugMobileMeshOptimizer.PineMobilePath);
        }
        Material mWaterfall = LoadMat($"{CurugWaterMaterialSetup.WaterMaterialFolder}/M_Waterfall.mat");
        Material mRiver     = LoadMat($"{CurugWaterMaterialSetup.WaterMaterialFolder}/M_River.mat");
        Material mBasin     = LoadMat($"{CurugWaterMaterialSetup.WaterMaterialFolder}/M_Basin.mat");
        Material mSplash    = LoadMat($"{CurugWaterMaterialSetup.WaterMaterialFolder}/M_WaterfallSplash.mat");
        Material mMist      = LoadMat($"{CurugWaterMaterialSetup.WaterMaterialFolder}/M_WaterfallMist.mat");
        Material mRain      = LoadMat($"{CurugWaterMaterialSetup.WaterMaterialFolder}/M_Rain.mat");

        Material mGround      = LoadMat($"{CurugEnvironmentMaterialSetup.EnvMaterialFolder}/M_Env_Ground.mat");
        Material mRockMoss    = LoadMat($"{CurugEnvironmentMaterialSetup.EnvMaterialFolder}/M_Env_RockMoss.mat");
        Material mPineBark    = LoadMat($"{CurugEnvironmentMaterialSetup.EnvMaterialFolder}/M_Env_PineBark.mat");
        Material mTreeAtlas   = LoadMat($"{CurugEnvironmentMaterialSetup.EnvMaterialFolder}/M_Env_TreeAtlas.mat");
        Material mFern        = LoadMat($"{CurugEnvironmentMaterialSetup.EnvMaterialFolder}/M_Env_Fern.mat");
        Material mGrass       = LoadMat($"{CurugEnvironmentMaterialSetup.EnvMaterialFolder}/M_Env_Grass.mat");
        Material mPineFoliage = LoadMat($"{CurugEnvironmentMaterialSetup.EnvMaterialFolder}/M_Env_PineFoliage.mat");
        Material mLeaf        = LoadMat($"{CurugEnvironmentMaterialSetup.EnvMaterialFolder}/M_Env_Leaf.mat");

        // Instansiasi salinan sementara (ter-unpack penuh agar bersih dari ribuan node droplet/sampah Blender)
        GameObject root = Object.Instantiate(glbRoot);
        root.name = "CurugCipendok_AR";
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        // 1. Bersihkan artefak Blender & prototipe scatter off-stage dari salinan prefab
        List<GameObject> toDestroy = new List<GameObject>();
        for (int i = 0; i < root.transform.childCount; i++)
        {
            GameObject child = root.transform.GetChild(i).gameObject;
            if (IsJunkTopLevelNode(child.name))
            {
                toDestroy.Add(child);
            }
        }
        foreach (GameObject go in toDestroy)
        {
            Object.DestroyImmediate(go);
        }

        // Hapus sisa script eksperimen lama jika terbawa
        foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) continue;
            string tName = mb.GetType().Name;
            if (tName == "ProceduralWaterMotion" || tName == "CurugSplashMistSystem" || tName == "WaterDiagnostics")
                Object.DestroyImmediate(mb);
        }

        // 2. Override material & pasang WaterFlow pada mesh air + kumpulkan renderer batu/tanah
        WaterFlow waterfallFlow = null;
        WaterFlow riverFlow = null;
        WaterFlow basinFlow = null;
        Renderer waterfallRenderer = null;
        List<Renderer> wetnessRenderers = new List<Renderer>();

        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            string n = r.name;

            if (n == "waterfall")
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null && fixedWaterfallMesh != null) mf.sharedMesh = fixedWaterfallMesh;
                AssignSingleMaterial(r, mWaterfall);
                ConfigureWaterRendererShadows(r);

                waterfallRenderer = r;
                waterfallFlow = GetOrAdd<WaterFlow>(r.gameObject);
                // UV fixed: V=1 puncak -> V=0 dasar; pola turun = offset.y bertambah (+)
                waterfallFlow.baseScrollSpeed = new Vector2(0f, 0.65f);
                waterfallFlow.overrideStartTint = false;
                waterfallFlow.blendSpeed = 1.5f;
            }
            else if (n == "river")
            {
                AssignSingleMaterial(r, mRiver);
                ConfigureWaterRendererShadows(r);

                riverFlow = GetOrAdd<WaterFlow>(r.gameObject);
                // Hasil audit geometri: V_unity naik ke hilir (Corr=-0.991) -> pola turun = offset.y berkurang (-)
                riverFlow.baseScrollSpeed = new Vector2(0f, -0.35f);
                riverFlow.overrideStartTint = false;
                riverFlow.blendSpeed = 1.5f;
            }
            else if (n == "basin")
            {
                AssignSingleMaterial(r, mBasin);
                ConfigureWaterRendererShadows(r);

                basinFlow = GetOrAdd<WaterFlow>(r.gameObject);
                // Hasil audit geometri: V_unity turun dari curug ke outlet (Corr=-0.994) -> pola menjauh = offset.y (+)
                basinFlow.baseScrollSpeed = new Vector2(0f, 0.06f);
                basinFlow.overrideStartTint = false;
                basinFlow.blendSpeed = 1.5f;
            }
            else if (n == "puddle")
            {
                AssignSingleMaterial(r, mBasin);
                ConfigureWaterRendererShadows(r);
            }
            else if (n == "terrain")
            {
                AssignSingleMaterial(r, mGround);
                wetnessRenderers.Add(r);
            }
            else if (n == "terrain - boulders" || n == "terrain - rocks" || n == "terrain - path" || n == "terrain - pebbles")
            {
                AssignSingleMaterial(r, mRockMoss);
                wetnessRenderers.Add(r);
            }
            else if (n == "terrain - trees")
            {
                AssignSingleMaterial(r, mTreeAtlas);
                // Pohon (53k tri) memproyeksikan bayangan tajuk alami ke lereng & ngarai
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            else if (n == "terrain - ferns")
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null && fernsMobileMesh != null) mf.sharedMesh = fernsMobileMesh;
                AssignSingleMaterial(r, mFern);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else if (n == "terrain - grass")
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null && grassMobileMesh != null) mf.sharedMesh = grassMobileMesh;
                AssignSingleMaterial(r, mGrass);
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            else if (n.StartsWith("Monterey pine_02"))
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null && pineMobileMesh != null) mf.sharedMesh = pineMobileMesh;
                // Submesh 0 = batang/cabang (trunk.main -> PineBark), Submesh 1 = tanah pangkal (ground -> Ground)
                Material[] mats = r.sharedMaterials;
                if (mats.Length >= 2)
                {
                    mats[0] = mPineBark;
                    mats[1] = mGround;
                    r.sharedMaterials = mats;
                }
                else
                {
                    AssignSingleMaterial(r, mPineBark);
                }
                // Setelah optimasi mobile (~26k tri/pohon), shadow casting pohon pinus aman untuk HP
                r.shadowCastingMode = ShadowCastingMode.On;
            }
            else if (n.StartsWith("dead_needle") || n.StartsWith("Pine_needle"))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string origName = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    mats[i] = origName.Contains("branch") ? mPineBark : mLeaf;
                }
                r.sharedMaterials = mats;
            }
        }

        // 3. Impact Point tepat di permukaan kolam tempat air terjun jatuh (hasil audit bounds: X=3.15, Y=10.2, Z=-28.0)
        GameObject impactGo = new GameObject("WaterfallImpactPoint");
        impactGo.transform.SetParent(root.transform, false);
        impactGo.transform.localPosition = new Vector3(3.15f, 10.2f, -28.0f);

        // 4. CurugWaterFX (Percikan & Kabut)
        CurugWaterFX waterFX = GetOrAdd<CurugWaterFX>(root);
        waterFX.impactPoint = impactGo.transform;
        waterFX.waterfallRenderer = waterfallRenderer;
        waterFX.waterfallWidth = 8.5f;
        waterFX.positionOffset = Vector3.zero;
        waterFX.fxScale = 1.65f;
        waterFX.mistWidthMultiplier = 1.75f;
        waterFX.mistDepth = 18f;
        waterFX.splashMaterial = mSplash;
        waterFX.mistMaterial = mMist;
        waterFX.cerah = new WaterFXProfile
        {
            splashRate = 48f, splashSpeed = 8.5f, splashSize = 0.60f, splashLifetime = 0.95f,
            splashColor = new Color(0.96f, 0.99f, 1f, 0.65f),
            mistRate = 7f, mistSpeed = 1.0f, mistSize = 13f, mistLifetime = 6.5f,
            mistColor = new Color(0.95f, 0.98f, 1f, 0.14f)
        };
        waterFX.gerimis = new WaterFXProfile
        {
            splashRate = 85f, splashSpeed = 10.5f, splashSize = 0.72f, splashLifetime = 1.05f,
            splashColor = new Color(0.84f, 0.90f, 0.94f, 0.68f),
            mistRate = 11f, mistSpeed = 1.4f, mistSize = 17f, mistLifetime = 7.5f,
            mistColor = new Color(0.76f, 0.82f, 0.87f, 0.22f)
        };
        waterFX.badai = new WaterFXProfile
        {
            splashRate = 165f, splashSpeed = 14.5f, splashSize = 0.95f, splashLifetime = 1.15f,
            splashColor = new Color(0.68f, 0.66f, 0.60f, 0.72f),
            mistRate = 16f, mistSpeed = 2.1f, mistSize = 24f, mistLifetime = 8.5f,
            mistColor = new Color(0.56f, 0.59f, 0.62f, 0.30f)
        };

        // 5. Child RainSystem (CurugRainSystem) — FULL MAP merata sesuai bounds terrain (X:-273..271, Z:-163..209, Y:-36..253)
        // Gerimis: rate 440  * (305/115 = 2.65s) = ~1.166 partikel merata seluruh map
        // Badai:   rate 1750 * (305/225 = 1.36s) = ~2.372 partikel hujan deras & cepat + ~240 FX + ~40 kabut map = ~2.652 total (<= 3.000)
        GameObject rainGo = new GameObject("RainSystem");
        rainGo.transform.SetParent(root.transform, false);
        CurugRainSystem rainSystem = rainGo.AddComponent<CurugRainSystem>();
        ConfigureFullMapRain(rainSystem, mRain);

        // 5b. Child ValleyFog (CurugValleyFog) — kabut lembut penuh satu map untuk Gerimis & kabut tebal untuk Badai
        GameObject fogGo = new GameObject("ValleyFog");
        fogGo.transform.SetParent(root.transform, false);
        CurugValleyFog valleyFog = fogGo.AddComponent<CurugValleyFog>();
        ConfigureFullMapFog(valleyFog, mMist);

        // 6. CurugSurfaceWetness (P1) & CurugWindController (P2)
        CurugSurfaceWetness wetness = GetOrAdd<CurugSurfaceWetness>(root);
        wetness.targetRenderers = wetnessRenderers.ToArray();
        wetness.wetnessCerah = 0f;
        wetness.wetnessGerimis = 0.58f;
        wetness.wetnessBadai = 1.0f;
        wetness.wetDarkenMultiplier = 0.54f;
        wetness.wetSmoothnessBoost = 0.52f;

        CurugWindController wind = GetOrAdd<CurugWindController>(root);
        wind.windCerah = 0.25f;
        wind.windGerimis = 0.65f;
        wind.windBadai = 1.55f;

        // 6b. CurugTimeOfDay — siklus waktu real-time WIB (Pagi / Siang / Sore / Malam)
        CurugTimeOfDay timeOfDay = GetOrAdd<CurugTimeOfDay>(root);
        timeOfDay.autoSyncWib = true;

        // 7. AudioSources (klip dibiarkan kosong agar diisi klip CC0 oleh pengguna)
        GameObject audioHolder = new GameObject("AudioSources");
        audioHolder.transform.SetParent(root.transform, false);
        audioHolder.transform.localPosition = impactGo.transform.localPosition;

        AudioSource wfAudio = CreateARAudioSource(audioHolder, "WaterfallAudio", loop: true, playOnAwake: true, spatialBlend: 1f, minDist: 0.3f, maxDist: 5f, volume: 0.5f);
        AudioSource rnAudio = CreateARAudioSource(audioHolder, "RainAudio",      loop: true, playOnAwake: false, spatialBlend: 1f, minDist: 0.5f, maxDist: 6f, volume: 0f);
        AudioSource thAudio = CreateARAudioSource(audioHolder, "ThunderAudio",   loop: false, playOnAwake: false, spatialBlend: 0.3f, minDist: 1f, maxDist: 15f, volume: 0.9f);

        // 8. CurugWeatherVisuals — directionalLight HARUS null di prefab (auto-find RenderSettings.sun saat spawn)
        CurugWeatherVisuals visuals = GetOrAdd<CurugWeatherVisuals>(root);
        visuals.rainSystem = rainSystem;
        visuals.timeOfDay = timeOfDay;
        timeOfDay.weatherVisuals = visuals;
        visuals.rainMaterial = mRain;
        visuals.waterFX = waterFX;
        visuals.valleyFog = valleyFog;
        visuals.surfaceWetness = wetness;
        visuals.windController = wind;
        visuals.waterfallFlow = waterfallFlow;
        visuals.riverFlow = riverFlow;
        visuals.basinFlow = basinFlow;
        visuals.directionalLight = null;
        visuals.waterfallAudio = wfAudio;
        visuals.rainAudio = rnAudio;
        visuals.thunderAudio = thAudio;

        visuals.cerah = new WeatherProfile
        {
            waterfallSpeed = 1.0f,
            waterfallTint = new Color(0.98f, 1.0f, 1.0f, 0.94f),
            riverSpeed = 0.85f,
            riverTint = new Color(0.42f, 0.80f, 0.84f, 0.86f),
            basinSpeed = 0.6f,
            basinTint = new Color(0.32f, 0.72f, 0.76f, 0.88f),
            lightIntensity = 1.85f,
            lightColor = new Color(1.0f, 0.94f, 0.82f),
            audioVolume = 0.65f,
            audioPitch = 1.0f,
            rainAudioVolume = 0f,
            ambienceAudioVolume = 0.50f
        };
        visuals.gerimis = new WeatherProfile
        {
            waterfallSpeed = 1.65f,
            waterfallTint = new Color(0.80f, 0.88f, 0.92f, 0.95f),
            riverSpeed = 1.35f,
            riverTint = new Color(0.34f, 0.62f, 0.68f, 0.88f),
            basinSpeed = 1.0f,
            basinTint = new Color(0.28f, 0.54f, 0.60f, 0.90f),
            lightIntensity = 0.88f,
            lightColor = new Color(0.74f, 0.83f, 0.94f),
            audioVolume = 0.80f,
            audioPitch = 1.06f,
            rainAudioVolume = 0.48f,
            ambienceAudioVolume = 0.18f
        };
        visuals.badai = new WeatherProfile
        {
            waterfallSpeed = 3.1f,
            waterfallTint = new Color(0.62f, 0.58f, 0.48f, 0.98f),
            riverSpeed = 2.6f,
            riverTint = new Color(0.36f, 0.31f, 0.23f, 0.95f),
            basinSpeed = 1.9f,
            basinTint = new Color(0.30f, 0.27f, 0.21f, 0.95f),
            lightIntensity = 0.42f,
            lightColor = new Color(0.46f, 0.53f, 0.66f),
            audioVolume = 1.0f,
            audioPitch = 1.15f,
            rainAudioVolume = 0.92f,
            ambienceAudioVolume = 0f
        };

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, CurugARPrefabPath);
        Object.DestroyImmediate(root);

        Debug.Log($"[CurugARPrefabAndSceneSetup] Prefab tersimpan di {CurugARPrefabPath} (wetness targets: {wetnessRenderers.Count}).");
        return savedPrefab;
    }

    private static GameObject BuildARPlanePrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(ARPlanePrefabPath);
        if (existing != null) return existing;

        Material planeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Water/M_ARPlaneVisual.mat");
        if (planeMat == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh != null)
            {
                planeMat = new Material(sh);
                planeMat.SetColor("_BaseColor", new Color(0.25f, 0.78f, 0.95f, 0.25f));
                planeMat.SetFloat("_Surface", 1f);
                planeMat.SetFloat("_Blend", 0f);
                planeMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                planeMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                planeMat.SetFloat("_ZWrite", 0f);
                planeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                planeMat.SetOverrideTag("RenderType", "Transparent");
                planeMat.renderQueue = (int)RenderQueue.Transparent;
                AssetDatabase.CreateAsset(planeMat, "Assets/Materials/Water/M_ARPlaneVisual.mat");
            }
        }

        GameObject go = new GameObject("ARPlaneVisualizer");
        go.AddComponent<ARPlane>();
        go.AddComponent<ARPlaneMeshVisualizer>();
        go.AddComponent<MeshFilter>();
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        if (planeMat != null) mr.sharedMaterial = planeMat;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, ARPlanePrefabPath);
        Object.DestroyImmediate(go);
        return saved;
    }

    /// <summary>
    /// Membuat scene pratinjau non-AR pada skala miniatur AR sebenarnya (lebar 0,6 m, kamera ~0,75 m)
    /// agar uji visual, scaling partikel, dan tangkapan screenshot Fase 7 mencerminkan tampilan AR asli.
    /// </summary>
    private static void BuildPreviewScene(GameObject arPrefab)
    {
        Scene preview = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Directional Light (assign ke RenderSettings.sun) — sudut raking golden-hour 34/-58 memberi dimensi bayangan tebing & pohon
        GameObject lightGo = new GameObject("Directional Light");
        Light sun = lightGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.85f;
        sun.color = new Color(1f, 0.94f, 0.82f);
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.86f;
        sun.shadowBias = 0.015f;
        sun.shadowNormalBias = 0.12f;
        lightGo.transform.rotation = Quaternion.Euler(34f, -58f, 0f);
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.24f, 0.34f, 0.42f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.14f, 0.20f, 0.15f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.05f, 0.07f, 0.05f, 1f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.defaultReflectionResolution = 128;

        // Bidang meja referensi pada Y = 0
        GameObject table = GameObject.CreatePrimitive(PrimitiveType.Plane);
        table.name = "TableReferencePlane";
        table.transform.position = Vector3.zero;
        table.transform.localScale = new Vector3(0.3f, 1f, 0.3f); // 3 x 3 m

        // Instansiasi prefab CurugCipendok_AR dan skalakan persis seperti ARPlacementController (lebar 0,6 m)
        GameObject curug = (GameObject)PrefabUtility.InstantiatePrefab(arPrefab);
        Bounds rawBounds = ComputeMeshBounds(curug);
        float maxHoriz = Mathf.Max(rawBounds.size.x, rawBounds.size.z);
        float targetScale = maxHoriz > 0.001f ? (0.6f / maxHoriz) : 0.0011f;
        curug.transform.localScale = Vector3.one * targetScale;

        Bounds scaledBounds = ComputeMeshBounds(curug);
        curug.transform.position = new Vector3(-scaledBounds.center.x, -scaledBounds.min.y, -scaledBounds.center.z);

        // Main Camera di jarak tipikal AR (~0,75 m dari miniatur 0,6 m, menghadap air terjun dari sisi hilir +Z)
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 30f;
        cam.fieldOfView = 55f;
        camGo.AddComponent<AudioListener>();
        UniversalAdditionalCameraData camData = camGo.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = false;

        Bounds finalBounds = ComputeMeshBounds(curug);
        Vector3 focus = new Vector3(finalBounds.center.x, finalBounds.min.y + finalBounds.size.y * 0.34f, finalBounds.center.z);
        camGo.transform.position = focus + new Vector3(0.04f, 0.19f, 0.44f);
        camGo.transform.LookAt(focus);

        // WeatherManager (apiKey tetap placeholder) + Debug Panel
        GameObject mgrGo = new GameObject("WeatherManager");
        mgrGo.AddComponent<WeatherManager>();
        mgrGo.AddComponent<CurugWeatherDebugPanel>();

        EditorSceneManager.SaveScene(preview, PreviewScenePath);
    }

    /// <summary>
    /// Menyiapkan SampleScene.unity sebagai scene AR: menonaktifkan instance uji curug baked,
    /// memastikan AR Session, XR Origin (AR Rig + ARPlaneManager + ARRaycastManager + ARPlacementController),
    /// WeatherManager, DebugPanel, RenderSettings.sun, dan post-processing OFF.
    /// </summary>
    private static void ConfigureARScene(GameObject arPrefab, GameObject planePrefab)
    {
        if (!System.IO.File.Exists(ARScenePath)) return;

        Scene arScene = EditorSceneManager.OpenScene(ARScenePath, OpenSceneMode.Single);

        // 1. Nonaktifkan instance uji 'curug baked' dan 'Global Volume' agar tidak muncul di origin tanpa AR anchor
        foreach (GameObject rootGo in arScene.GetRootGameObjects())
        {
            if (rootGo.name == "curug baked" || rootGo.name == "Global Volume")
            {
                rootGo.SetActive(false);
            }
        }

        // 2. Pastikan Directional Light menjadi RenderSettings.sun
        Light dirLight = null;
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional)
            {
                dirLight = l;
                break;
            }
        }
        if (dirLight != null)
        {
            RenderSettings.sun = dirLight;
        }
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.defaultReflectionResolution = 128;

        // 3. Pastikan AR Session ada
        ARSession arSession = Object.FindFirstObjectByType<ARSession>(FindObjectsInactive.Include);
        if (arSession == null)
        {
            GameObject sessGo = new GameObject("AR Session");
            sessGo.AddComponent<ARSession>();
            sessGo.AddComponent<ARInputManager>();
        }

        // 4. Pastikan XR Origin ada (dan nonaktifkan Main Camera non-AR lama agar tidak bentrok tag MainCamera)
        XROrigin xrOrigin = Object.FindFirstObjectByType<XROrigin>(FindObjectsInactive.Include);
        if (xrOrigin == null)
        {
            foreach (Camera oldCam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (oldCam.GetComponent<ARCameraManager>() == null)
                {
                    oldCam.gameObject.SetActive(false);
                    oldCam.tag = "Untagged";
                }
            }

            GameObject originGo = new GameObject("XR Origin");
            xrOrigin = originGo.AddComponent<XROrigin>();

            GameObject offsetGo = new GameObject("Camera Offset");
            offsetGo.transform.SetParent(originGo.transform, false);

            GameObject camGo = new GameObject("Main Camera");
            camGo.transform.SetParent(offsetGo.transform, false);
            camGo.tag = "MainCamera";

            Camera arCam = camGo.AddComponent<Camera>();
            arCam.clearFlags = CameraClearFlags.SolidColor;
            arCam.backgroundColor = Color.black;
            arCam.nearClipPlane = 0.05f;
            arCam.farClipPlane = 20f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<ARCameraManager>();
            camGo.AddComponent<ARCameraBackground>();

            UniversalAdditionalCameraData camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;

            TrackedPoseDriver tpd = camGo.AddComponent<TrackedPoseDriver>();
            InputAction posAction = new InputAction("Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
            posAction.AddBinding("<HandheldARInputDevice>/devicePosition");
            InputAction rotAction = new InputAction("Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
            rotAction.AddBinding("<HandheldARInputDevice>/deviceRotation");
            tpd.positionInput = new InputActionProperty(posAction);
            tpd.rotationInput = new InputActionProperty(rotAction);

            xrOrigin.CameraFloorOffsetObject = offsetGo;
            xrOrigin.Camera = arCam;
        }
        else if (xrOrigin.Camera != null)
        {
            UniversalAdditionalCameraData camData = xrOrigin.Camera.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null) camData.renderPostProcessing = false;
        }

        // 5. Pastikan ARPlaneManager, ARRaycastManager, dan ARPlacementController terpasang di XR Origin
        ARPlaneManager planeMgr = GetOrAdd<ARPlaneManager>(xrOrigin.gameObject);
        planeMgr.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        if (planePrefab != null) planeMgr.planePrefab = planePrefab;

        ARRaycastManager raycastMgr = GetOrAdd<ARRaycastManager>(xrOrigin.gameObject);

        ARPlacementController placement = GetOrAdd<ARPlacementController>(xrOrigin.gameObject);
        placement.curugPrefab = arPrefab;
        placement.raycastManager = raycastMgr;
        placement.planeManager = planeMgr;
        placement.autoFitToWidth = true;
        placement.targetWidthMeters = 0.6f;

        // 6. Pastikan WeatherManager (apiKey tetap placeholder) & DebugPanel ada di scene AR
        WeatherManager wm = Object.FindFirstObjectByType<WeatherManager>(FindObjectsInactive.Include);
        if (wm == null)
        {
            GameObject wmGo = new GameObject("WeatherManager");
            wm = wmGo.AddComponent<WeatherManager>();
        }
        if (Object.FindFirstObjectByType<CurugWeatherDebugPanel>(FindObjectsInactive.Include) == null)
        {
            wm.gameObject.AddComponent<CurugWeatherDebugPanel>();
        }

        // 7. Pastikan EventSystem ada agar tap tombol UI tidak memicu AR raycast
        if (Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();
        }

        EditorSceneManager.MarkSceneDirty(arScene);
        EditorSceneManager.SaveScene(arScene);
    }

    private static bool IsJunkTopLevelNode(string name)
    {
        if (ExactJunkNames.Contains(name)) return true;
        for (int i = 0; i < JunkPrefixes.Length; i++)
        {
            if (name.StartsWith(JunkPrefixes[i])) return true;
        }
        return false;
    }

    private static AudioSource CreateARAudioSource(
        GameObject parent, string name, bool loop, bool playOnAwake,
        float spatialBlend, float minDist, float maxDist, float volume)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = null; // Sengaja kosong sampai klip audio CC0 ditambahkan pengguna
        src.loop = loop;
        src.playOnAwake = playOnAwake;
        src.spatialBlend = spatialBlend;
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = minDist;
        src.maxDistance = maxDist;
        src.volume = volume;
        return src;
    }

    private static Bounds ComputeMeshBounds(GameObject root)
    {
        bool has = false;
        Bounds b = new Bounds(root.transform.position, Vector3.zero);
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
        {
            if (r == null || r is ParticleSystemRenderer) continue;
            if (!has) { b = r.bounds; has = true; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }

    [MenuItem("Tools/Curug AR/5e. Setup Real-Time Waktu (WIB) & Open-Meteo", priority = 58)]
    public static void ApplyTimeOfDayAndOpenMeteoMenu()
    {
        ApplyTimeOfDayAndOpenMeteo(true);
    }

    /// <summary>
    /// Memasang CurugTimeOfDay (sinkronisasi jam WIB UTC+7 Pagi/Siang/Sore/Malam) + NightAmbienceAudio
    /// pada CurugCipendok_AR.prefab serta mengaktifkan Open-Meteo Live pada WeatherManager di scene aktif.
    /// Berjalan instan (< 1 detik) tanpa perlu re-clone GLB 867 MB.
    /// </summary>
    public static void ApplyTimeOfDayAndOpenMeteo(bool showDialog)
    {
        CurugAudioSetup.Run(false);

        if (System.IO.File.Exists(CurugARPrefabPath))
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CurugARPrefabPath);
            try
            {
                CurugWeatherVisuals visuals = GetOrAdd<CurugWeatherVisuals>(root);
                CurugTimeOfDay tod = GetOrAdd<CurugTimeOfDay>(root);
                tod.autoSyncWib = true;
                tod.weatherVisuals = visuals;
                visuals.timeOfDay = tod;

                PrefabUtility.SaveAsPrefabAsset(root, CurugARPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Aktifkan Open-Meteo fallback pada WeatherManager di scene yang sedang terbuka
        WeatherManager wm = Object.FindFirstObjectByType<WeatherManager>(FindObjectsInactive.Include);
        if (wm != null)
        {
            wm.useOpenMeteoWhenNoApiKey = true;
            EditorUtility.SetDirty(wm);
        }

        Scene active = EditorSceneManager.GetActiveScene();
        if (active.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(active);
            EditorSceneManager.SaveScene(active);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string msg =
            "Real-Time Waktu WIB (Pagi/Siang/Sore/Malam) & Open-Meteo Satellite Weather aktif!\n" +
            "- CurugTimeOfDay : otomatis mengikuti jam WIB (UTC+7) + kontrol manual Pagi/Siang/Sore/Malam\n" +
            "- NightAmbience  : SFX_Curug_NightAmbience_Loop.wav (jangkrik & angin malam pegunungan)\n" +
            "- WeatherManager : menarik cuaca real-time Curug Cipendok (-7.3486, 109.1367) dari Open-Meteo tanpa API key";
        Debug.Log("[CurugARPrefabAndSceneSetup] " + msg);
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug AR — Waktu WIB & Cuaca Satelit", msg, "OK");
        }
    }

    [MenuItem("Tools/Curug AR/5d. Terapkan Shading, AO & Shadow Realistis", priority = 57)]
    public static void ApplyShadingAndLightingUpgradeMenu()
    {
        ApplyShadingAndLightingUpgrade(true);
    }

    /// <summary>
    /// Memperbarui material lingkungan (Curug/NaturalRock, Curug/NaturalTerrain, Curug/VegetationSway AO),
    /// shadow casting pohon pada prefab, shadow bias miniatur AR pada URP, serta Trilight GI + sudut matahari
    /// pada CurugPreview.unity dan SampleScene.unity secara instan (tanpa instantiate GLB 867 MB).
    /// </summary>
    public static void ApplyShadingAndLightingUpgrade(bool showDialog)
    {
        CurugEnvironmentMaterialSetup.Run(false, true);
        CurugMobileARSettingsSetup.Run(false);

        if (System.IO.File.Exists(CurugARPrefabPath))
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CurugARPrefabPath);
            try
            {
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    if (r.name == "terrain - trees" || r.name.StartsWith("Monterey pine_02"))
                    {
                        r.shadowCastingMode = ShadowCastingMode.On;
                    }
                }

                CurugWeatherVisuals visuals = root.GetComponent<CurugWeatherVisuals>();
                if (visuals != null)
                {
                    visuals.cerah.lightIntensity = 1.85f;
                    visuals.cerah.lightColor = new Color(1.0f, 0.94f, 0.82f);
                    visuals.cerah.riverTint = new Color(0.42f, 0.80f, 0.84f, 0.86f);
                    visuals.cerah.basinTint = new Color(0.32f, 0.72f, 0.76f, 0.88f);
                    visuals.gerimis.lightIntensity = 0.88f;
                    visuals.badai.lightIntensity = 0.42f;
                }

                PrefabUtility.SaveAsPrefabAsset(root, CurugARPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Terapkan Trilight Cinema GI & sudut matahari raking pada SampleScene dan CurugPreview
        var sb = new System.Text.StringBuilder();
        if (System.IO.File.Exists(ARScenePath))
        {
            Scene s = EditorSceneManager.OpenScene(ARScenePath, OpenSceneMode.Single);
            CurugMobileARSettingsSetup.ConfigureActiveSceneLighting(sb);
            EditorSceneManager.SaveScene(s, ARScenePath);
        }
        if (System.IO.File.Exists(PreviewScenePath))
        {
            Scene p = EditorSceneManager.OpenScene(PreviewScenePath, OpenSceneMode.Single);
            CurugMobileARSettingsSetup.ConfigureActiveSceneLighting(sb);
            EditorSceneManager.SaveScene(p, PreviewScenePath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string msg = "Shading, Analytical AO (batu/ngarai/akar daun), Shadow miniatur ketat (4.5 m), & Trilight GI aktif!";
        Debug.Log("[CurugARPrefabAndSceneSetup] " + msg);
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug AR — Shading & Lighting Realistis", msg, "OK");
        }
    }

    [MenuItem("Tools/Curug AR/5c. Update Hujan Badai & Kabut Full-Map", priority = 56)]
    public static void UpdateRainAndFogMenu()
    {
        UpdateRainAndFog(true);
    }

    /// <summary>
    /// Memperbarui parameter RainSystem (Badai lebih deras & cepat) serta memasang CurugValleyFog
    /// (kabut lembut satu map saat Gerimis, tebal saat Badai) langsung pada CurugCipendok_AR.prefab.
    /// </summary>
    public static void UpdateRainAndFog(bool showDialog)
    {
        if (!System.IO.File.Exists(CurugARPrefabPath))
        {
            Debug.LogError($"[CurugARPrefabAndSceneSetup] Prefab tidak ditemukan: {CurugARPrefabPath}");
            return;
        }

        Material mRain = LoadMat($"{CurugWaterMaterialSetup.WaterMaterialFolder}/M_Rain.mat");
        Material mMist = LoadMat($"{CurugWaterMaterialSetup.WaterMaterialFolder}/M_WaterfallMist.mat");

        GameObject root = PrefabUtility.LoadPrefabContents(CurugARPrefabPath);
        try
        {
            Transform rainT = root.transform.Find("RainSystem");
            GameObject rainGo = rainT != null ? rainT.gameObject : new GameObject("RainSystem");
            if (rainT == null) rainGo.transform.SetParent(root.transform, false);
            CurugRainSystem rainSystem = GetOrAdd<CurugRainSystem>(rainGo);
            ConfigureFullMapRain(rainSystem, mRain);

            Transform fogT = root.transform.Find("ValleyFog");
            GameObject fogGo = fogT != null ? fogT.gameObject : new GameObject("ValleyFog");
            if (fogT == null) fogGo.transform.SetParent(root.transform, false);
            CurugValleyFog valleyFog = GetOrAdd<CurugValleyFog>(fogGo);
            ConfigureFullMapFog(valleyFog, mMist);

            CurugWeatherVisuals visuals = root.GetComponent<CurugWeatherVisuals>();
            if (visuals != null)
            {
                visuals.rainSystem = rainSystem;
                visuals.valleyFog = valleyFog;
            }

            PrefabUtility.SaveAsPrefabAsset(root, CurugARPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string msg =
            "Hujan Badai & Kabut Full-Map berhasil diperbarui di CurugCipendok_AR.prefab:\n" +
            "- Badai Rain : rate 1.750/dtk, speed 225 (sangat deras & cepat, ~2.370 partikel hujan)\n" +
            "- Gerimis Fog: kabut lembut menyeluruh satu map (rate 3.4, alpha 0.16)\n" +
            "- Badai Fog  : kabut tebal berhembus kencang satu map (rate 6.2, alpha 0.30)";
        Debug.Log("[CurugARPrefabAndSceneSetup] " + msg);
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug AR — Hujan & Kabut Full-Map", msg, "OK");
        }
    }

    private static void ConfigureFullMapRain(CurugRainSystem rainSystem, Material mRain)
    {
        rainSystem.applyPlacementOnInit = true;
        rainSystem.localPosition = new Vector3(-1f, 265f, 23f);
        rainSystem.areaSize = new Vector2(545f, 380f);
        rainSystem.fallHeight = 305f;
        if (mRain != null) rainSystem.rainMaterial = mRain;
        rainSystem.maxParticles = 2800;
        rainSystem.gerimis = new RainProfile { rate = 460f,  speed = 115f, size = 0.60f, alpha = 0.36f };
        rainSystem.badai   = new RainProfile { rate = 1750f, speed = 225f, size = 0.92f, alpha = 0.50f };
        rainSystem.blendSpeed = 1.8f;
    }

    private static void ConfigureFullMapFog(CurugValleyFog valleyFog, Material mMist)
    {
        valleyFog.localCenter = new Vector3(0f, 70f, 22f);
        valleyFog.boxSize = new Vector3(480f, 115f, 330f);
        if (mMist != null) valleyFog.fogMaterial = mMist;
        valleyFog.maxParticles = 60;
        valleyFog.blendSpeed = 1.2f;
        valleyFog.cerah = new ValleyFogProfile
        {
            rate = 0f, driftSpeed = 4f, minSize = 85f, maxSize = 130f, lifetime = 7.5f,
            color = new Color(0.90f, 0.94f, 0.97f, 0f)
        };
        valleyFog.gerimis = new ValleyFogProfile
        {
            rate = 3.4f, driftSpeed = 8f, minSize = 95f, maxSize = 148f, lifetime = 7.5f,
            color = new Color(0.84f, 0.89f, 0.94f, 0.16f)
        };
        valleyFog.badai = new ValleyFogProfile
        {
            rate = 6.2f, driftSpeed = 19f, minSize = 120f, maxSize = 185f, lifetime = 6.5f,
            color = new Color(0.60f, 0.65f, 0.72f, 0.30f)
        };
    }

    private static void ConfigureWaterRendererShadows(Renderer r)
    {
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    private static void AssignSingleMaterial(Renderer r, Material m)
    {
        if (m == null) return;
        r.sharedMaterial = m;
    }

    private static void AssignAllSlots(Renderer r, Material m)
    {
        if (m == null) return;
        Material[] arr = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
        for (int i = 0; i < arr.Length; i++) arr[i] = m;
        r.sharedMaterials = arr;
    }

    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    private static Material LoadMat(string path)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) Debug.LogWarning($"[CurugARPrefabAndSceneSetup] Material tidak ditemukan: {path}");
        return m;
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
