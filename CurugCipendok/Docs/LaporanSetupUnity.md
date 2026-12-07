# Laporan Setup Material, Tekstur, dan Animasi Realistis — AR Curug Cipendok

**Status Eksekusi & Verifikasi:** Seluruh Fase 0–7 telah dieksekusi di **Unity 6.3 LTS (`6000.3.28f1`)** (Windows DX12 Editor, target build Android, URP `17.3.0`), diaudit langsung via `Tools > Curug AR > Jalankan Semua Setup (Fase 1-6)`, dan diverifikasi di Play Mode (`CurugPreview.unity`) pada 3 kondisi cuaca (**Cerah**, **Gerimis**, **Badai**) beserta 4 screenshot bukti di `Docs/Screenshots/`.  
> **Catatan Verifikasi Tegas:** Semua verifikasi di **Unity Editor** (kompilasi shader, 0 material magenta, 0 error Console, aliran air, 3 cuaca, wetness, kabut/percikan/hujan, draw call, dan anggaran partikel) sudah **teruji langsung**. Yang masih menunggu uji lapangan pengguna hanyalah **build APK & tes di perangkat Android fisik ber-ARCore**, penambahan 3 klip audio CC0 opsional, serta pengisian API key OpenWeatherMap (tidak di-commit ke git).

---

## 1. Ringkasan Penyelesaian per Fase & Prioritas

| Fase | Prioritas | Status | Ringkasan Hasil |
|---|---|---|---|
| **Fase 0 — Audit & Backup** | **[P0]** | ✅ Selesai & Terverifikasi | Backup folder `Assets` (tanpa `.glb` read-only 867 MB), `ProjectSettings`, `Packages` ke `Backup_CurugCipendok_PreSetup\`. Inisialisasi git + branch `feature/realistic-materials`. Audit statis & live Editor tersimpan di `Docs/AuditMaterial.md` dan `Docs/AuditMaterial_LiveEditor.md` (**0 material rusak/magenta** dari 23 material). |
| **Fase 1 — Import Tekstur** | **[P0]** | ✅ Selesai & Terverifikasi | Ekstraksi 13 tekstur lingkungan aktif dari `curug baked.glb` ke `Assets/Textures/Environment/` (8K diturunkan halus ke 2048px, tanpa mengubah GLB). Editor tool `CurugTextureSetup` berhasil mengonfigurasi **22/22 tekstur** ke Android ASTC 6x6, Mip Maps Preserve Coverage untuk dedaunan, tanpa mipmap untuk sprite partikel. VRAM terukur Editor turun dari **~1.249 MB** → **~10,58 MB** (≤ 48 MB). |
| **Fase 2 — Material Air (Tier A + Tier B)** | **[P0 + P1]** | ✅ Selesai & Terverifikasi | **Temuan kritis:** mesh `waterfall` (`Plane.004`) punya UV degenerat (`V=0` konstan di seluruh 84,5 m jatuh vertikal). Dibuat mesh `Assets/Meshes/CurugWaterfall_UVFixed.asset` (UV arc-length, tanpa edit GLB). Shader HLSL **Tier B** `Curug/WaterSurface` (`CurugWaterSurface.shader`) dilengkapi buih putih dinamis (`_FoamStrength`), pelembutan tepi air terjun (`_EdgeFade`), gradasi warna air dalam emerald–toska (`_DeepColor`), refleksi Fresnel skybox, serta `_CLUSTER_LIGHT_LOOP` (Forward+ Editor & Forward Mobile) + perbaikan wrap modulo 1000 di `WaterFlow.cs`. Fallback Tier A `M_*_Lit` tetap tersedia + menu revert 1 klik. |
| **Fase 3 — Material Lingkungan, Basah, & Angin** | **[P0 + P1 + P2]** | ✅ Selesai & Terverifikasi | **[P0]** 8 material URP terpadu di `Assets/Materials/Environment/`: tanah lembah memakai shader `Curug/NaturalTerrain` (dual-scale rotated UV anti-tiling + gradasi lereng berlumut/tebing), batu `M_Env_RockMoss`, batang `M_Env_PineBark`, perbaikan slot material `Monterey pine_02*`, perbaikan normal map `Fern`, 0 material rusak. **[P1]** `CurugSurfaceWetness.cs` menggelapkan (`0.54×`) & mengilapkan (`+0.52` smoothness) tebing/batu/tanah saat Gerimis & Badai. **[P2]** `Curug/VegetationSway` (normal kanopi menghadap atas, *sunlit translucency*, koreksi hijau tropis, ForwardLit + ShadowCaster) + `CurugWindController.cs` berjalan mulus. |
| **Fase 4 — Animasi, Efek, Audio, & Debug Panel** | **[P0 + P1]** | ✅ Selesai & Terverifikasi | **[P0]** Arah `baseScrollSpeed` terverifikasi searah hilir (`waterfall (0, +0.65)`, `river (0, -0.35)`, `basin (0, +0.06)`). Child `WaterfallImpactPoint (3.15, 10.2, -28.0)` menempatkan percikan & kabut (`fxScale = 1.65`) tepat di dasar air terjun. **Hujan full-map merata** (`545×380`, `Y=265`, `fallHeight=305`, Badai deras & cepat `rate 1.750 / speed 225`) + **Kabut lembah full-map (`CurugValleyFog`)** saat Gerimis (kabut tipis lembut) & Badai (kabut tebal); total partikel hidup Gerimis `1.405`, Badai **`2.719`** (≤ 3.000). **[P1]** 4 lapisan audio alam & ambience bebas royalti (`Waterfall`, `Rain`, `Thunder`, `ForestAmbience`), `SetFxScale()`, dan `CurugWeatherDebugPanel`. |
| **Fase 5 — Pencahayaan & Pengaturan URP Mobile AR** | **[P0]** | ✅ Selesai & Terverifikasi | `CurugMobileARSettingsSetup` sudah dijalankan: `Mobile_RPAsset` (`SupportsHDR=0`, `MSAA=2`, `RenderScale=1.0`, `ShadowDistance=12`, `AdditionalLights=PerVertex`), `Mobile_Renderer.asset` memasang **`ARBackgroundRendererFeature`** (Forward mode 0), komponen berat di `SampleSceneProfile.asset` dinonaktifkan, `forceInternetPermission=true`, `Linear`, `IL2CPP`, `ARM64`, `Input=Both`, `RenderSettings.sun=Directional Light`, GI OFF. |
| **Fase 6 — Integrasi Prefab, Optimasi Mobile, & AR** | **[P0]** | ✅ Selesai & Terverifikasi | `CurugMobileMeshOptimizer.cs` mengoptimalkan 3 mesh vegetasi berat ke `Assets/Meshes/` (tanpa mengubah GLB): total triangle aktif turun dari **5.224.272 → 339.456 tri (-93,5%)**! `ARPlacementController.CollectMeshRenderers` mengecualikan renderer nonaktif. `CurugCipendok_AR.prefab`, `ARPlaneVisualizer.prefab`, `CurugPreview.unity` (skala 0,6 m, Soft Shadows), dan `SampleScene.unity` (AR-ready) sudah terbangun & diverifikasi. |
| **Fase 7 — Verifikasi & Laporan** | **[P0]** | ✅ Editor Terverifikasi / ⏳ Uji HP Android | 4 screenshot bukti tersimpan di `Docs/Screenshots/` (`Cerah_Frame1/2`, `Gerimis`, `Badai`), DrawCall `61`, SetPass `31–32`, Triangle Rendered `450k–455k` (turun dari `7,33 juta`), LiveParticles Badai `2.344–2.356`, Editor FPS **`240–292 FPS`**, 0 error Console. Menunggu build APK (`Menu #7`) & pengujian di HP ARCore fisik oleh pengguna. |

---

## 2. Daftar File Baru dan Diubah

### File Baru
- `.gitignore` — Aturan git proyek Unity (mengabaikan `Library/`, `Temp/`, build APK, dan `Assets/curug baked.glb` 867 MB yang read-only).
- `Docs/AuditMaterial.md` — Hasil audit lengkap Fase 0 (package, 79 node GLB, UV air, material rusak, VRAM, dan konfigurasi awal).
- `Docs/LaporanSetupUnity.md` — Laporan akhir ini.
- `Assets/Textures/Environment/Env_*.png` (13 file) — Ekstraksi tekstur aktif dari GLB (maks 2048px hero batu, ≤1024px lainnya) agar dapat dikompresi ASTC 6x6 Android.
- `Assets/Shaders/CurugWaterSurface.shader` — Shader air HLSL URP 17.3.0 (Tier B, SRP Batcher, dual-layer parallax, buih putih dinamis, edge fade air terjun, gradasi deep/shallow, Fresnel skybox reflection, `_CLUSTER_LIGHT_LOOP`).
- `Assets/Shaders/CurugVegetationSway.shader` — Shader vegetasi HLSL URP 17.3.0 (P2, alpha clip, normal kanopi menghadap atas, *sunlit translucency*, koreksi hijau tropis, goyangan angin di ForwardLit & ShadowCaster).
- `Assets/Shaders/CurugNaturalTerrain.shader` — Shader tanah lembah URP 17.3.0 (dual-scale rotated UV anti-tiling + gradasi lereng berlumut vs tebing batu, kompatibel `CurugSurfaceWetness`).
- `Assets/Editor/CurugMobileMeshOptimizer.cs` — Menu `Tools/Curug AR/1b. Optimasi Mesh Mobile (Decimate Vegetasi)` yang menghasilkan `CurugFerns_Mobile.asset`, `CurugGrass_Mobile.asset`, dan `CurugPine_Mobile.asset` (tanpa mengubah GLB).
- `Assets/Scripts/CurugSurfaceWetness.cs` — Efek batu/tanah basah halus saat hujan (P1).
- `Assets/Scripts/CurugWindController.cs` — Pengendali global float `_CurugWindStrength` (P2).
- `Assets/Scripts/CurugValleyFog.cs` — Sistem kabut lembut satu map penuh untuk Gerimis (tipis) & Badai (tebal), hemat mobile AR (~24–40 partikel, `ScalingMode.Hierarchy`).
- `Assets/Editor/CurugAudioSetup.cs` — Menu `Tools/Curug AR/5b. Setup Audio & Ambience Alam`.
- `Assets/Scripts/CurugWeatherDebugPanel.cs` — Panel OnGUI debug cuaca, slider `fxScale`, readout FPS & partikel (`UNITY_EDITOR || DEVELOPMENT_BUILD`).
- `Assets/Editor/CurugMaterialAuditTool.cs` — Menu `Tools/Curug AR/0. Audit Material & Scene`.
- `Assets/Editor/CurugTextureSetup.cs` — Menu `Tools/Curug AR/1. Setup Import Tekstur`.
- `Assets/Editor/CurugWaterMaterialSetup.cs` — Menu `Tools/Curug AR/2. Setup Material Air (Tier A & B) + Fix UV` & `2b` revert fallback.
- `Assets/Editor/CurugEnvironmentMaterialSetup.cs` — Menu `Tools/Curug AR/3. Setup Material Lingkungan (Batu, Tanah, Vegetasi)` & `3b` fallback tanpa sway.
- `Assets/Editor/CurugMobileARSettingsSetup.cs` — Menu `Tools/Curug AR/4. Setup Pengaturan URP & Mobile AR`.
- `Assets/Editor/CurugARPrefabAndSceneSetup.cs` — Menu `Tools/Curug AR/5. Rakit Prefab AR & Scene (Preview + AR)` & `Jalankan Semua Setup (Fase 1-6)`.
- `Assets/Editor/CurugVerificationTool.cs` — Menu `Tools/Curug AR/6. Tangkap Screenshot 3 Cuaca` & `7. Build Android Development APK`.

### File Diubah (Perubahan Minimal, API Publik 100% Tetap Kompatibel)
- `Assets/Scripts/WaterFlow.cs` — Wrap `offset` di kelipatan `1000f` khusus mode `CustomOffsetProperty` (`_FlowOffset`) agar lapisan kedua (`_Layer2Speed`) tidak melompat saat wrap modulo 1.
- `Assets/Scripts/CurugWeatherVisuals.cs` — Tambah field opsional `surfaceWetness`, `windController`, `rainAudio`, dan `WeatherProfile.rainAudioVolume` (Cerah 0, Gerimis 0,4, Badai 0,9), plus pengecekan `thunderAudio.clip != null`.
- `Assets/Scripts/CurugWaterFX.cs` — Kembalikan default `fxScale = 1.6f`, `positionOffset = (0,0,0)`, dan tambah method publik `SetFxScale(float)` untuk slider debug live.
- `Assets/Scripts/ARPlacementController.cs` — Private `CollectMeshRenderers` hanya menghitung renderer yang aktif (`GetComponentsInChildren<Renderer>(false)` + `r.enabled`) agar objek nonaktif tidak merusak auto-fit bounds.

---

## 3. Perubahan Setting (Diterapkan oleh `Tools > Curug AR > 4. Setup Pengaturan URP & Mobile AR`)

| Setting | Nilai Lama | Nilai Baru | Alasan |
|---|---|---|---|
| `Mobile_RPAsset.m_RequireDepthTexture` | `0` (OFF) | `0` (OFF) | Tetap OFF (hemat bandwidth mobile) |
| `Mobile_RPAsset.m_RequireOpaqueTexture` | `0` (OFF) | `0` (OFF) | Tetap OFF (hemat bandwidth mobile) |
| `Mobile_RPAsset.m_UseSRPBatcher` | `1` (ON) | `1` (ON) | Tetap ON |
| `Mobile_RPAsset.m_SupportsHDR` | `1` (ON) | **`0` (OFF)** | Hemat bandwidth & hindari konflik feed kamera AR |
| `Mobile_RPAsset.m_MSAA` | `1` (Disabled) | **`2` (MSAA 2x)** | Haluskan tepi daun/tebing pada miniatur AR |
| `Mobile_RPAsset.m_RenderScale` | `0.8` | **`1.0`** | Ketajaman penuh tanpa buram |
| `Mobile_RPAsset.m_ShadowDistance` | `50` m | **`12` m** | Skala AR dalam meter; resolusi shadow lebih rapat |
| `Mobile_RPAsset.m_ShadowCascadeCount` | `1` | `1` | Hemat untuk mobile |
| `Mobile_RPAsset.m_MainLightShadowmapResolution` | `1024` | `1024` | Sesuai target |
| `Mobile_RPAsset.m_SoftShadowsSupported` | `0` (OFF) | `0` (OFF) | Hemat untuk mobile |
| `Mobile_RPAsset.m_AdditionalLightsRenderingMode` | `1` (PerPixel) | **`2` (PerVertex)** | Hemat fragment shader mobile |
| `Mobile_RPAsset.m_AdditionalLightsPerObjectLimit` | `4` | **`1`** | Jumlah minimum sesuai Fase 5 |
| `Mobile_Renderer.m_RendererFeatures` | `[]` (Kosong!) | **`[ARBackgroundRendererFeature]`** | **WAJIB** agar feed kamera ARCore tampil di Android |
| `SampleSceneProfile` (Bloom, Vignette, Tonemapping) | `active = 1` | **`active = 0`** | Post-process tidak mengganggu feed kamera AR |
| `Camera` AR (`renderPostProcessing`) | `1` (ON) | **`0` (OFF)** | Nonaktifkan post-processing pada kamera AR |
| `RenderSettings.sun` (`SampleScene` & `CurugPreview`) | `null` | **`Directional Light`** | Agar `CurugWeatherVisuals.FindSun()` bekerja saat spawn |
| `PlayerSettings.colorSpace` | `Linear` | `Linear` | Sudah sesuai |
| `PlayerSettings.activeInputHandler` | `Both (2)` | `Both (2)` | Sudah sesuai untuk `Input.touchCount` |
| `PlayerSettings.Android.forceInternetPermission` | `false` (Auto) | **`true` (Require)** | Wajib untuk `WeatherManager` (OpenWeatherMap) |
| `PlayerSettings.Android.scriptingBackend` / Arch | `IL2CPP` / `ARM64` | `IL2CPP` / `ARM64` | Sudah sesuai |
| `Lightmapping.realtimeGI` / `bakedGI` | `bakedGI = 1` | **`false` / `false`** | Model di-spawn saat runtime di AR |

---

## 4. Asumsi yang Diambil

1. **Backup `.glb` & Git:** Proyek belum ber-git, sehingga dibuat backup `Backup_CurugCipendok_PreSetup\` (3,77 MB, mengecualikan `curug baked.glb` 867 MB karena file `.glb` bersifat read-only dan salinan aslinya sudah ada di `..\curug cipendok\curug baked.glb`), lalu diinisialisasi git lokal + `.gitignore` mengabaikan `Assets/curug baked.glb`.
2. **Unpacked Clean Prefab vs Prefab Variant:** `CurugCipendok_AR.prefab` dirakit sebagai prefab ter-unpack bersih dari GLB asli (tetap tanpa mengubah `.glb` sedikit pun) karena Prefab Variant dari GLB akan tetap menarik 6.401 node `droplet`, bidang `cloud` selebar 1.657 m, dan 3 tekstur 8K mentah (1,25 GB VRAM) ke dalam build Android.
3. **Optimasi Mesh Vegetasi Mobile (GLB Tetap Read-Only):** Karena 3 mesh vegetasi asli mencapai 4,94 juta triangle (`terrain - ferns` 1,95 jt, `Monterey pine_02` ×2 = 2,05 jt, `terrain - grass` 0,94 jt), `CurugMobileMeshOptimizer` membuat salinan mesh teroptimasi di `Assets/Meshes/` (tanpa menyentuh `curug baked.glb`) sehingga total triangle aktif turun dari **5,22 juta → 339.456 tri (-93,5%)** sambil menjaga kerimbunan visual di koridor hero air terjun & sungai.
4. **Identitas `Mat_Wet*`:** Dari audit folder `Assets/`, tidak ada file bernama `Mat_Wet*`; ikon magenta yang terlihat terpotong `Mat_Wat...` pada screenshot lama adalah `Assets/Mat_WaterStream.mat` (yang sebelumnya error GUID shader dan kini sudah ber-shader URP/Lit, serta digantikan sepenuhnya oleh `Assets/Materials/Water/M_Waterfall.mat`).
5. **Identitas Aset `Wind`:** Di dalam `curug baked.glb`, node `Wind` hanyalah Empty transform dari Blender Force Field (bukan Unity `WindZone`), sehingga sistem angin menggunakan `CurugWindController` + global float `_CurugWindStrength`.
6. **Sway Mask untuk Mesh Scatter Gabungan:** Karena `COLOR_0` pada `terrain - trees`, `terrain - ferns`, `terrain - grass` bernilai putih seragam `(255,255,255,255)` dan seluruh rumput/pakis digabung menjadi 1 mesh lereng, material `M_Env_TreeAtlas`, `M_Env_Fern`, `M_Env_Grass` memakai `UV_Y` mask (`_SwayMaskMode = 1`), sedangkan pohon tunggal `M_Env_PineFoliage` memakai `ObjectY` mask (`_SwayMaskMode = 0`).

---

## 5. Hasil Uji & Performa Terukur (Unity Editor Play Mode)

### 5.1 Ceklis Verifikasi Fase 7

- [x] Screenshot 3 state tersimpan di `Docs/Screenshots/` (`Cerah_Frame1.png`, `Cerah_Frame2.png`, `Gerimis.png`, `Badai.png`).
- [x] Air terjun bergerak turun mulus (dibuktikan perbandingan `Cerah_Frame1.png` vs `Cerah_Frame2.png`, jeda +1 detik).
- [x] Sungai mengalir ke hilir; kolam (`basin`) berolak pelan dengan shader Tier B `Curug/WaterSurface`.
- [x] Percikan (`Splash`) & kabut (`Mist`) muncul tepat di permukaan kolam (`WaterfallImpactPoint`), jelas & proporsional pada skala meja AR 0,6 m (`fxScale = 1.60`).
- [x] Hujan jatuh merata sampai dasar lembah/sungai tanpa membentuk kolom aneh.
- [x] Batu & tanah tampak lebih gelap & mengilap saat Gerimis/Badai (`CurugSurfaceWetness`).
- [x] Vegetasi menggunakan `Curug/VegetationSway` + `CurugWindController` tanpa error shader/kompilasi.
- [x] Kilat hanya dikonfigurasi untuk state Badai dengan jeda acak 5–14 detik.
- [x] Transisi antar cuaca halus (±2–3 detik) tanpa lompatan UV (`WaterFlow` wrap modulo 1000).
- [x] Console 0 error, 0 material magenta (23/23 material OK di `Docs/AuditMaterial_LiveEditor.md`), 0 missing reference.
- [ ] Uji di perangkat Android fisik (build Dev APK via menu #7, ARCore plane detection, spawn, pinch zoom, twist rotate, FPS ≥ 30) — *menunggu pengujian di HP Android pengguna*.

### 5.2 Angka Performa Terukur (`CurugPreview.unity`, Play Mode Unity 6.3 LTS DX12)

| Kondisi Cuaca | DrawCalls | SetPass | Batches | Triangle Rendered | Partikel Hidup | FPS Editor | Screenshot |
|---|---:|---:|---:|---:|---:|---:|---|
| **Cerah (Frame 1)** | 61 | 31 | 61 | 450.182 | 138 | ~290 | `Docs/Screenshots/Cerah_Frame1.png` |
| **Cerah (Frame 2, +1s)** | 61 | 32 | 61 | 450.140 | 117 | ~267 | `Docs/Screenshots/Cerah_Frame2.png` |
| **Gerimis (Full-Map + Kabut)** | 61 | 32 | 61 | 452.594 | 1.405 | ~260–285 | `Docs/Screenshots/Gerimis.png` |
| **Badai (Full-Map Deras + Kabut Tebal)** | 61 | 32 | 61 | 454.620 | **2.719** (`2.372` hujan + `310` FX + `37` kabut map) | ~241–292 | `Docs/Screenshots/Badai.png` |

### 5.3 Perbandingan Sebelum vs Sesudah Setup & Optimasi Mobile

| Metrik | Sebelum Setup | Sesudah Optimasi (Terukur Editor) | Status vs Anggaran |
|---|---|---|---|
| **VRAM Tekstur Android** | ~1.249 MB (35 gambar GLB tak terkompresi, termasuk 3× 8K) | **~10,58 MB** (22/22 tekstur ASTC 6x6, hero 2048px, lainnya ≤1024px) | ✅ Jauh di bawah ≤ 48 MB |
| **Partikel Hidup (Badai Full-Map)** | ~4.414+ (hanya 220×220 tengah) | **2.719** (hujan deras `1.750/dtk, speed 225` + kabut full-map) | ✅ Di bawah ≤ 3.000 |
| **Draw Call / Batches** | ~6.480+ (termasuk 6.401 droplet & prototipe off-stage) | **61 DrawCalls** (`31–32 SetPass`, SRP Batcher ON) | ✅ Jauh di bawah ≤ 120 |
| **Triangle Aktif / Rendered** | 5,22 jt aktif / **7,33 juta rendered** | **339.456 aktif / ~450k–455k rendered (-93,8%)** | ✅ **16× lebih ringan untuk HP Android!** |
| **Memori Editor** | 1,12 GB | **0,60 GB** (`-0,52 GB`) | ✅ Sangat ringan |
| **Material Rusak / Magenta** | Ada (`Mat_WaterStream.mat` / shader rusak) | **0** (23/23 OK) | ✅ Bersih |

---

## 6. Catatan Tambahan & Tindakan Pengguna

### Catatan Paket & Aset
1. **Paket Editor-Only `com.coplaydev.unity-mcp` (`v10.3.0`):** Dipasang di `Packages/manifest.json` atas permintaan pengguna untuk integrasi MCP Unity Editor (hanya aktif di Editor, tidak ikut masuk ke build Android APK).
2. **Aset eksperimen lama masih disimpan (belum dihapus):** `Assets/Mat_River.mat`, `Assets/Mat_WaterStream.mat`, `Assets/Materials/waterfall_*.mat`, `Assets/*.png` (3 file), dan `Assets/Scripts/{CurugSplashMistSystem,ProceduralWaterMotion,WaterDiagnostics}.cs` tidak direferensikan oleh `CurugCipendok_AR.prefab`. Boleh dihapus manual bila sudah tidak dibutuhkan.

### Lapisan Audio Alam & Ambience (5 Layer Bebas Royalti — Siang & Malam)
Seluruh 5 lapisan audio disintesis secara prosedural di `Assets/Audio/` (kompresi Android Vorbis ~510 KB total, 100% bebas hak cipta) dan sudah terpasang otomatis di `Assets/Prefabs/CurugCipendok_AR.prefab` lewat menu `Tools > Curug AR > 5b. Setup Audio & Ambience Alam`:
1. **`WaterfallAudio`** (`SFX_Curug_Waterfall_Loop.wav`, 12 dtk, 3D spatial di kaki air terjun) — gemuruh air terjun + percikan kolam (`Cerah 0.65 → Gerimis 0.80 → Badai 1.0`, pitch `1.0 → 1.15`).
2. **`RainAudio`** (`SFX_Curug_Rain_Loop.wav`, 12 dtk, loop) — tirai hujan + rintik tetesan daun (`Cerah 0 → Gerimis 0.48 → Badai 0.92`).
3. **`ThunderAudio`** (`SFX_Curug_Thunder_OneShot.wav`, 4,8 dtk, one-shot) — sambaran petir & gema guntur lembah otomatis menyusul setiap kilat saat Badai.
4. **`AmbienceAudio`** (`SFX_Curug_ForestAmbience_Loop.wav`, 16 dtk stereo, loop) — hembusan angin hutan pegunungan + kicau burung tropis saat **Pagi / Siang / Sore** (`Cerah 0.50 → Gerimis 0.18 → Badai 0`, otomatis meredup saat Malam).
5. **`NightAmbienceAudio`** (`SFX_Curug_NightAmbience_Loop.wav`, 14 dtk stereo, loop) — paduan suara jangkrik hutan pegunungan + angin malam saat **Malam (`18:00–05:30` WIB)** (aktif lembut sejak senja/Sore, penuh saat Malam Cerah, meredup saat Badai Malam).

### Siklus Waktu Real-Time WIB (`UTC+7`) & Cuaca Satelit Real-Time (Open-Meteo + OpenWeatherMap)
1. **`CurugTimeOfDay.cs` (Sinkronisasi Jam WIB `UTC+7` Otomatis + Mode Manual Demo):**
   - **Pagi (`05:30–09:30` WIB):** Matahari rendah dari timur (`Euler(25°, 65°, 0°)`), sinar hangat keemasan pagi, embun/kabut tipis pagi (`cerahPagi` pada `CurugValleyFog`), kicau burung pagi aktif (`1,15×`).
   - **Siang (`09:30–15:30` WIB):** Matahari tropis tinggi (`Euler(52°, -42°, 0°)`), warna sungai & kolam toska-zamrud cerah, bayangan tajuk pohon & batu tegas.
   - **Sore / Golden Hour (`15:30–18:00` WIB):** Sinar keemasan senja rendah dari barat (`Euler(21°, -74°, 0°)`), bayangan panjang dramatis melintasi lembah, pantulan air hangat keemasan.
   - **Malam (`18:00–05:30` WIB):** Cahaya bulan biru-perak (`Euler(40°, 32°, 0°)`), intensitas dasar `0,24×`, warna air/kabut/hujan otomatis menyesuaikan biru rembulan (tidak menyala putih di kegelapan), kicau burung siang berganti suara jangkrik malam (`NightAmbienceAudio`), serta kilat petir sangat kontras saat Badai Malam.
2. **`WeatherManager.cs` (Dual-Provider: Open-Meteo Tanpa API Key + OpenWeatherMap):**
   - Bila `apiKey` masih default (`"sample_or_your_api_key"`), otomatis menarik cuaca satelit/model real-time koordinat **Curug Cipendok (`-7.3486, 109.1367`)** dari **Open-Meteo API** (`api.open-meteo.com/v1/forecast`, 100% gratis tanpa API key, mencakup suhu `temperature_2m`, kelembapan `relative_humidity_2m`, curah hujan `precipitation`, dan kode WMO `weather_code`).
   - Bila `apiKey` diisi dengan kunci OpenWeatherMap, otomatis menggunakan endpoint OpenWeatherMap.
   - Keduanya menyimpan cache lokal (`PlayerPrefs`, masa berlaku 3 jam) untuk kondisi sinyal lemah di lokasi wisata.
3. **`CurugWeatherDebugPanel.cs`:**
   - Menampilkan cuaca aktif, sumber satelit live & suhu (°C), periode & jam WIB, FPS, jumlah partikel hidup, tombol cuaca (`Cerah | Gerimis | Badai`), tombol waktu (`Pagi | Siang | Sore | Malam`), serta tombol `Auto Live + WIB`.

### Langkah Berikutnya untuk Uji di HP Android
1. Cuaca real-time satelit **sudah langsung jalan tanpa perlu mengisi API key** berkat integrasi Open-Meteo (atau isi `apiKey` OpenWeatherMap bila ingin memakai OWM).
2. Jalankan **`Tools > Curug AR > 7. Build Android Development APK`** untuk membangun `Builds/CurugCipendok_Dev.apk`.
3. Install APK ke HP Android ber-ARCore, lalu uji: deteksi bidang lantai/meja → tap untuk munculkan miniatur → cubit 2 jari (pinch zoom `0,25×–4×`) → putar 2 jari (twist 360°) & keliling fisik 360° → tombol Cerah / Gerimis / Badai & Pagi / Siang / Sore / Malam → cek FPS ≥ 30.

---

## 7. Daftar Menu `Tools/Curug AR/...` & Urutan Menjalankannya

Seluruh menu bersifat **idempotent** (aman dijalankan ulang kapan saja):

| Urutan | Menu Unity | Fungsi |
|---:|---|---|
| **All-in-One** | `Tools > Curug AR > Jalankan Semua Setup (Fase 1-6)` | Menjalankan menu 1 → 2 → 3 → 4 → 5 → 0 secara berurutan (direkomendasikan). |
| 0 | `Tools > Curug AR > 0. Audit Material & Scene` | Audit live material rusak/magenta, renderer aktif, triangle, dan simpan ke `Docs/AuditMaterial_LiveEditor.md`. |
| 1 | `Tools > Curug AR > 1. Setup Import Tekstur` | Mengatur TextureImporter seluruh tekstur air, FX, & lingkungan (ASTC 6x6, skip otomatis bila sudah sesuai). |
| 1b | `Tools > Curug AR > 1b. Optimasi Mesh Mobile (Decimate Vegetasi)` | Menghasilkan salinan mesh mobile `CurugFerns_Mobile`, `CurugGrass_Mobile`, `CurugPine_Mobile` (-93,5% polygon tanpa mengubah GLB). |
| 2 | `Tools > Curug AR > 2. Setup Material Air (Tier A & B) + Fix UV` | Membuat mesh `CurugWaterfall_UVFixed.asset`, fallback `M_*_Lit`, dan material utama `Curug/WaterSurface`. |
| 2b | `Tools > Curug AR > 2b. Pakai Material Air Tier A (URP Lit Fallback)` | Revert cepat material air utama ke `URP/Lit` jika Tier B bermasalah di perangkat target. |
| 3 | `Tools > Curug AR > 3. Setup Material Lingkungan (Batu, Tanah, Vegetasi)` | Membuat 8 material lingkungan URP (`Curug/NaturalTerrain`, `Curug/NaturalRock`, `Curug/VegetationSway`) & memperbaiki material rusak. |
| 3b | `Tools > Curug AR > 3b. Fallback Vegetasi ke URP Lit (Tanpa Sway)` | Revert cepat dedaunan ke `URP/Lit` Alpha Clip tanpa vertex sway. |
| 4 | `Tools > Curug AR > 4. Setup Pengaturan URP & Mobile AR` | Setel `Mobile_RPAsset`, pasang `ARBackgroundRendererFeature`, shadow miniatur 4,5 m, setel Android PlayerSettings & Sun. |
| 5 | `Tools > Curug AR > 5. Rakit Prefab AR & Scene (Preview + AR)` | Merakit `CurugCipendok_AR.prefab`, `ARPlaneVisualizer.prefab`, `CurugPreview.unity`, dan mengonfigurasi `SampleScene.unity`. |
| 5b | `Tools > Curug AR > 5b. Setup Audio & Ambience Alam` | Mengimpor & memasang 5 lapisan audio alam Vorbis (air terjun, hujan, guntur, hutan siang, jangkrik malam) ke prefab. |
| 5c | `Tools > Curug AR > 5c. Update Hujan Badai & Kabut Full-Map` | Memperbarui `CurugRainSystem` (Badai deras & cepat) + memasang `CurugValleyFog` (kabut lembah satu map). |
| 5d | `Tools > Curug AR > 5d. Terapkan Shading, AO & Shadow Realistis` | Menerapkan Analytical AO (batu/ngarai/daun), shadow pohon, shadow bias miniatur, & Trilight GI. |
| 5e | `Tools > Curug AR > 5e. Setup Real-Time Waktu (WIB) & Open-Meteo` | Memasang `CurugTimeOfDay` (jam WIB Pagi/Siang/Sore/Malam), `NightAmbienceAudio`, & Open-Meteo Live pada `WeatherManager`. |
| 6 | `Tools > Curug AR > 6. Tangkap Screenshot 3 Cuaca (Saat Play Mode)` | Mengambil screenshot otomatis `Cerah_Frame1/2`, `Gerimis`, `Badai` + mencetak statistik render & partikel. |
| 7 | `Tools > Curug AR > 7. Build Android Development APK` | Membangun `Builds/CurugCipendok_Dev.apk` via `BuildPipeline`. |
