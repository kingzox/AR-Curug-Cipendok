#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu: Tools > Curug AR > 5b. Setup Audio & Ambience Alam
///
/// Mengonfigurasi AudioImporter (kompresi Vorbis hemat RAM untuk Android) pada 4 klip audio alam
/// bebas royalti di Assets/Audio/ dan menghubungkannya ke AudioSources di CurugCipendok_AR.prefab:
/// - WaterfallAudio  : SFX_Curug_Waterfall_Loop (3D spatial di kaki air terjun)
/// - RainAudio       : SFX_Curug_Rain_Loop (loop hujan halus sesuai Gerimis/Badai)
/// - ThunderAudio    : SFX_Curug_Thunder_OneShot (guntur otomatis menyusul kilat saat Badai)
/// - AmbienceAudio   : SFX_Curug_ForestAmbience_Loop (angin hutan + kicau burung pegunungan saat Cerah/Gerimis)
/// Idempotent dan aman dijalankan berulang kali.
/// </summary>
public static class CurugAudioSetup
{
    private const string AudioFolder = "Assets/Audio";
    private const string WaterfallClipPath     = "Assets/Audio/SFX_Curug_Waterfall_Loop.wav";
    private const string RainClipPath          = "Assets/Audio/SFX_Curug_Rain_Loop.wav";
    private const string ThunderClipPath       = "Assets/Audio/SFX_Curug_Thunder_OneShot.wav";
    private const string AmbienceClipPath      = "Assets/Audio/SFX_Curug_ForestAmbience_Loop.wav";
    private const string NightAmbienceClipPath = "Assets/Audio/SFX_Curug_NightAmbience_Loop.wav";

    [MenuItem("Tools/Curug AR/5b. Setup Audio & Ambience Alam", priority = 55)]
    public static void RunMenu()
    {
        Run(true);
    }

    public static void Run(bool showDialog)
    {
        // 1. Konfigurasi import settings Android Vorbis hemat memori
        ConfigureImporter(WaterfallClipPath,     forceMono: true,  isOneShot: false, quality: 0.70f);
        ConfigureImporter(RainClipPath,          forceMono: true,  isOneShot: false, quality: 0.70f);
        ConfigureImporter(ThunderClipPath,       forceMono: true,  isOneShot: true,  quality: 0.72f);
        ConfigureImporter(AmbienceClipPath,      forceMono: false, isOneShot: false, quality: 0.68f);
        ConfigureImporter(NightAmbienceClipPath, forceMono: false, isOneShot: false, quality: 0.68f);

        AudioClip waterfallClip     = AssetDatabase.LoadAssetAtPath<AudioClip>(WaterfallClipPath);
        AudioClip rainClip          = AssetDatabase.LoadAssetAtPath<AudioClip>(RainClipPath);
        AudioClip thunderClip       = AssetDatabase.LoadAssetAtPath<AudioClip>(ThunderClipPath);
        AudioClip ambienceClip      = AssetDatabase.LoadAssetAtPath<AudioClip>(AmbienceClipPath);
        AudioClip nightAmbienceClip = AssetDatabase.LoadAssetAtPath<AudioClip>(NightAmbienceClipPath);

        if (waterfallClip == null || rainClip == null || thunderClip == null || ambienceClip == null)
        {
            Debug.LogWarning("[CurugAudioSetup] Sebagian klip audio di Assets/Audio/ belum ditemukan.");
        }

        // 2. Pasang langsung ke CurugCipendok_AR.prefab via PrefabContents (cepat tanpa instantiate GLB)
        string prefabPath = CurugARPrefabAndSceneSetup.CurugARPrefabPath;
        if (!System.IO.File.Exists(prefabPath))
        {
            Debug.LogError($"[CurugAudioSetup] Prefab tidak ditemukan: {prefabPath}. Jalankan menu #5 dulu.");
            return;
        }

        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            Transform audioHolder = prefabRoot.transform.Find("AudioSources");
            if (audioHolder == null)
            {
                GameObject holderGo = new GameObject("AudioSources");
                holderGo.transform.SetParent(prefabRoot.transform, false);
                Transform impact = prefabRoot.transform.Find("WaterfallImpactPoint");
                holderGo.transform.localPosition = impact != null ? impact.localPosition : new Vector3(3.15f, 10.2f, -28.0f);
                audioHolder = holderGo.transform;
            }

            AudioSource wf = SetupSource(audioHolder, "WaterfallAudio", waterfallClip,
                loop: true, playOnAwake: true, spatialBlend: 0.85f, minDist: 0.65f, maxDist: 6.0f, volume: 0.65f);
            AudioSource rn = SetupSource(audioHolder, "RainAudio", rainClip,
                loop: true, playOnAwake: false, spatialBlend: 0.35f, minDist: 1.0f, maxDist: 8.0f, volume: 0.0f);
            AudioSource th = SetupSource(audioHolder, "ThunderAudio", thunderClip,
                loop: false, playOnAwake: false, spatialBlend: 0.15f, minDist: 2.0f, maxDist: 20.0f, volume: 0.95f);
            AudioSource amb = SetupSource(audioHolder, "AmbienceAudio", ambienceClip,
                loop: true, playOnAwake: true, spatialBlend: 0.25f, minDist: 1.0f, maxDist: 10.0f, volume: 0.48f);
            AudioSource nightAmb = SetupSource(audioHolder, "NightAmbienceAudio", nightAmbienceClip,
                loop: true, playOnAwake: false, spatialBlend: 0.25f, minDist: 1.0f, maxDist: 10.0f, volume: 0.0f);

            CurugWeatherVisuals visuals = prefabRoot.GetComponent<CurugWeatherVisuals>();
            if (visuals != null)
            {
                visuals.waterfallAudio = wf;
                visuals.rainAudio = rn;
                visuals.thunderAudio = th;
                visuals.ambienceAudio = amb;
                visuals.nightAmbienceAudio = nightAmb;

                visuals.cerah.audioVolume = 0.65f;
                visuals.cerah.rainAudioVolume = 0.0f;
                visuals.cerah.ambienceAudioVolume = 0.50f;

                visuals.gerimis.audioVolume = 0.80f;
                visuals.gerimis.rainAudioVolume = 0.48f;
                visuals.gerimis.ambienceAudioVolume = 0.18f;

                visuals.badai.audioVolume = 1.00f;
                visuals.badai.rainAudioVolume = 0.92f;
                visuals.badai.ambienceAudioVolume = 0.0f;
            }

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string msg =
            "4 lapisan audio alam & ambience berhasil terpasang di CurugCipendok_AR.prefab:\n" +
            "- WaterfallAudio : gemuruh air terjun 3D spatial (Cerah 0.65 -> Gerimis 0.80 -> Badai 1.0)\n" +
            "- RainAudio      : rintik & deras hujan merata (Cerah 0 -> Gerimis 0.48 -> Badai 0.92)\n" +
            "- ThunderAudio   : guntur bergema sinkron dengan kilat saat Badai\n" +
            "- AmbienceAudio  : angin hutan + kicau burung pegunungan (Cerah 0.50 -> Gerimis 0.18 -> Badai 0)";

        Debug.Log("[CurugAudioSetup] " + msg);
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Curug AR — Setup Audio & Ambience", msg, "OK");
        }
    }

    private static AudioSource SetupSource(
        Transform parent, string childName, AudioClip clip,
        bool loop, bool playOnAwake, float spatialBlend, float minDist, float maxDist, float volume)
    {
        Transform t = parent.Find(childName);
        GameObject go = t != null ? t.gameObject : new GameObject(childName);
        if (t == null)
        {
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
        }

        AudioSource src = go.GetComponent<AudioSource>();
        if (src == null) src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = loop;
        src.playOnAwake = playOnAwake;
        src.spatialBlend = spatialBlend;
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = minDist;
        src.maxDistance = maxDist;
        src.dopplerLevel = 0f;
        src.volume = volume;
        return src;
    }

    private static void ConfigureImporter(string assetPath, bool forceMono, bool isOneShot, float quality)
    {
        AudioImporter imp = AssetImporter.GetAtPath(assetPath) as AudioImporter;
        if (imp == null) return;

        AudioImporterSampleSettings def = imp.defaultSampleSettings;
        AudioClipLoadType wantLoad = isOneShot ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;

        bool dirty =
            imp.forceToMono != forceMono ||
            imp.loadInBackground != !isOneShot ||
            def.loadType != wantLoad ||
            def.compressionFormat != AudioCompressionFormat.Vorbis ||
            !Mathf.Approximately(def.quality, quality);

        if (!dirty) return;

        imp.forceToMono = forceMono;
        imp.loadInBackground = !isOneShot;

        def.loadType = wantLoad;
        def.compressionFormat = AudioCompressionFormat.Vorbis;
        def.quality = quality;
        def.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        imp.defaultSampleSettings = def;
        imp.SetOverrideSampleSettings("Android", def);
        imp.SaveAndReimport();
    }
}
#endif
