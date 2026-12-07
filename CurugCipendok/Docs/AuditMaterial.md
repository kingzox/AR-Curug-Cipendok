# Audit Material, Mesh, Tekstur, dan Konfigurasi — AR Curug Cipendok

**Tanggal audit:** 2026-11-19  
**Engine:** Unity 6.3 LTS (`6000.3.28f1`), Universal Render Pipeline (URP)  
**Target:** Android ARM64 (IL2CPP), ARCore via AR Foundation  
**Sumber data:** Inspeksi biner langsung `Assets/curug baked.glb`, file aset `.mat`/`.meta`/`.asset`, `Packages/manifest.json`, dan `Assets/Scenes/SampleScene.unity`.

---

## 1. Versi Package (`Packages/manifest.json`)

| Package | Versi | Catatan |
|---|---|---|
| `com.unity.render-pipelines.universal` | `17.3.0` | URP Unity 6.3 (`UniversalFragmentPBR(InputData, SurfaceData)`, `GlossyEnvironmentReflection`, `OUTPUT_SH4`, `InitializeInputDataFog`) |
| `com.unity.xr.arfoundation` | `6.7.1` | `ARBackgroundRendererFeature` tersedia di package |
| `com.unity.xr.arcore` | `6.7.1` | Loader `ARCoreLoader.asset` sudah ada di `Assets/XR/Loaders/` |
| `com.unity.cloud.gltfast` | `6.21.0` | Mengimpor GLB dengan konversi `pos = (-x, y, z)` dan `uv.y = 1 - uv.y` (`Jobs.cs:880`) |
| `com.unity.inputsystem` | `1.20.1` | `activeInputHandler: 2` (`Both`) |

---

## 2. Audit Renderer pada Model `curug baked.glb`

Total ukuran GLB: **867.8 MB** (416.5 MB gambar tertanam, 450.2 MB geometri/lainnya). Total node mesh: **6.479 node** (79 nama unik).

### 2.1 Objek Lingkungan Utama Lembah Curug (Aktif)

| GameObject | Mesh | Vertex | Triangle | Submesh | Material GLB | Klasifikasi | Catatan |
|---|---|---:|---:|---:|---|---|---|
| `waterfall` | `Plane.004` | 16 | 14 | 1 | `waterfall` | **waterfall** | **KRITIS:** 12 dari 16 vertex (seluruh jatuh vertikal 84,5 m) memiliki `UV.y = 0` konstan (hasil extrude Blender tanpa re-unwrap) |
| `river` | `Plane.005` | 1.813 | 3.366 | 1 | `Water` | **river** | UV rapi, panjang fisik ~226,9 m |
| `basin` | `Plane.001` | 2.576 | 5.148 | 1 | `Water` | **basin** | UV rapi, ukuran ~45,6 × 42,8 m |
| `puddle` | `Plane.003` | 1.007 | 1.850 | 1 | `puddle` | **lainnya (genangan kecil)** | Di sekitar origin (`0,68 × 0,71 m`) |
| `terrain` | `Plane` | 3.494 | 5.235 | 1 | `Combo` | **tanah** | Tiling bawaan 40×40 (`Mossy Ground`), bounds `543 × 256 × 371 m` |
| `terrain - boulders` | `Plane.014` | 29.308 | 22.352 | 1 | `rock_moss_set_02` | **batu & tebing** | Memakai tekstur 8K tertanam (341 MB VRAM/peta!) |
| `terrain - rocks` | `Plane.009` | 87.345 | 68.136 | 1 | `rock_moss_set_02` | **batu & tebing** | Memakai tekstur 8K tertanam |
| `terrain - path` | `Plane.011` | 7.816 | 6.148 | 1 | `rock_moss_set_02` | **batu & tebing** | Memakai tekstur 8K tertanam |
| `terrain - pebbles` | `Plane.010` | 10.227 | 5.991 | 1 | `Rock` | **batu & tebing** | Memakai tekstur 4k (sebenarnya 270px albedo + 1024px normal) |
| `terrain - trees` | `Plane.002` | 54.501 | 53.519 | 1 | `Background_Tree_Atlas` | **dedaunan / pohon latar** | `alpha=BLEND` (seharusnya Alpha Clip) |
| `terrain - ferns` | `Plane.013` | 5.061.391 | **1.946.880** | 1 | `Fern` | **dedaunan** | **RISIKO PERFORMA TINGGI** (~1,95 jt tri); `alpha=BLEND`; memakai albedo sebagai normal map! |
| `terrain - grass` | `Plane.015` | 1.888.344 | **944.172** | 1 | `grass` | **dedaunan** | **RISIKO PERFORMA TINGGI** (~944 rb tri); `alpha=BLEND` |
| `Pine Tree Monterey/Monterey pine_02` | `Pinaceae - Monterey pine.003` | 1.077.374 | **1.025.169** | 2 | `ground`, `trunk.main` | **pohon-batang / dedaunan** | **RISIKO PERFORMA TINGGI** (~1,03 jt tri untuk 1 pohon di tepi kolam) |
| `Pine Tree Monterey/dead_needle` | `Mesh.002` | 84 | 34 | 2 | `leaf.dead`, `branches` | **dedaunan / ranting** | — |
| `Pine Tree Monterey.001/Monterey pine_02.001` | `Pinaceae - Monterey pine.001` | 1.077.374 | **1.025.169** | 2 | `trunk.main.001`, `ground.001` | **pohon-batang / dedaunan** | **RISIKO PERFORMA TINGGI** (~1,03 jt tri untuk 1 pohon hilir) |
| `Pine Tree Monterey.001/dead_needle.001` | `Mesh.004` | 84 | 34 | 2 | `branches.001`, `leaf.dead.001` | **dedaunan / ranting** | Duplikat material `.001` |
| `Pine Tree Monterey.001/Pine_needle_1` & `_2` | `Mesh.001`, `Mesh.003` | 729 | 275 | 2 | `leaf`, `branches.001` | **dedaunan / ranting** | — |

> **Peringatan geometri mobile:** Total triangle objek aktif di lembah adalah **~5,11 juta triangle** (didominasi `terrain - ferns` 1,95 jt, `Monterey pine_02` ×2 = 2,05 jt, dan `terrain - grass` 0,94 jt). Untuk HP Android kelas menengah, target aman biasanya 100k–400k triangle. Di `CurugCipendok_AR.prefab` kami tidak menghapus vegetasi yang terlihat tanpa izin, namun kami sediakan opsi toggle/optimasi dan mencatatnya sebagai risiko performa utama.

### 2.2 Objek Non-Render / Artefak Blender / Prototipe Scatter (HARUS Dinonaktifkan/Dibuang di Prefab AR)

| Kelompok | Node di GLB | Total Tri | Alasan Dinonaktifkan/Dibuang di Prefab AR |
|---|---|---:|---|
| Volume/VFX Blender | `fog - kabut`, `smog`, `smog.001`, `cloud` | 1.570 | Kubus/bidang opaque abu-abu raksasa; `cloud` selebar **1.657 m** yang merusak kalkulasi `ARPlacementController.GetBounds()` |
| Hujan statis Blender | `hujan - badai` + **6.400 child `droplet`**, `hujan - gerimis`, `droplet` | 153.628 | 6.401 renderer statis beku (boros ribuan draw call); `hujan - gerimis` terletak di `X = -593 m` (merusak bounds AR); diganti `CurugRainSystem` |
| Referensi skala manusia | `GEO-body_male_realistic`, `.eye.L`, `.eye.R` | 23.336 | Tanpa material, berada di luar lembah (`X = +204,7 m`) |
| Prototipe scatter Blender (off-stage `X = +160..260 m`) | `Background_Tree_Atlas` (`.000`–`.012`), `Tree_Branches_01*`, `Tree_Branches_02`, `Tree_Trunk_01*`, `Tree_Trunk_02`, `Fern`, `grass`, `rocks` (`.000`–`.011`), `Rocks` (`.000`–`.008`), `pebble` (`.000`–`.006`) | ~4.450 | Koleksi sumber Geometry Nodes/particle Blender yang melayang di luar lembah dan merusak framing/bounds miniatur AR |
| Empty helper Blender | `DOF`, `driver`, `light catcher`, `light catcher.001`, `reflect`, `Wind` | 0 | Tidak ada mesh/komponen Unity. Catatan Fase 3.3: **`Wind` hanyalah Empty transform di `(73.5, 111.0, -78.0)`**, bukan Unity `WindZone` |

---

## 3. Analisis Arah UV & Dimensi Fisik Mesh Air (Fase 4.1)

Konversi UV oleh `glTFast` (`Jobs.cs:880`): `v_unity = 1 - v_gltf`.  
Di shader Unity/URP, sampling tekstur dilakukan dengan `uv + offset`:
- Jika **`offset.y` bertambah (`+`)**, pola tampak bergerak ke arah **`V` menurun**.
- Jika **`offset.y` berkurang (`-`)**, pola tampak bergerak ke arah **`V` menaik**.

| Mesh | Dimensi Fisik Unity (W × H × D) | Range UV Unity | Panjang Dunia / 1 UV (median) | Korelasi UV vs Geometri | Temuan & Arah `baseScrollSpeed` |
|---|---|---|---|---|---|
| `waterfall` | `7,56 × 84,54 × 47,26 m` | U `0..1,005`, V `0..1` | `|dP/dU| = 6,87 m`, `|dP/dV| = 2,10 m` (hanya di bibir atas!) | **DEGENERAT:** vertex `v4..v15` (seluruh 84 m air jatuh) semuanya punya `V_unity = 0`! | Wajib membuat salinan mesh `Assets/Meshes/CurugWaterfall_UVFixed.asset` (tanpa mengubah GLB) dengan UV berbasis panjang lengkung (`V = 1` puncak → `V = 0` dasar, panjang lengkung ~97 m). Pada mesh UV baru, aliran turun = `V` menurun → **`baseScrollSpeed = (0, +0.65)`**. Tiling rumus: `(W / 4m, L_arc / 12m) ≈ (2, 8)`. |
| `river` | `33,15 × 46,13 × 226,90 m` | U `0..1`, V `0,035..1` | `|dP/dU| = 14,14 m`, `|dP/dV| = 276,84 m` | `Corr(V_unity, Y) = -0,991`, `Corr(V_unity, Z) = +0,993` (`V` naik saat sungai turun ke hilir) | Mengalir ke hilir = menuju `V` menaik → **`baseScrollSpeed = (0, -0.35)`**. Tiling rumus: `(|dP/dU| / 5m, |dP/dV| / 14m) ≈ (3, 20)` (titik awal praktis `(3, 18)` agar riak proporsional dan tidak terentang). |
| `basin` | `45,55 × 11,44 × 42,76 m` | U `0..1`, V `0..1` | `|dP/dU| = 37,48 m`, `|dP/dV| = 37,92 m` | `Corr(V_unity, Z) = -0,994` (`V=1` di dekat jatuhan curug `Z=-45`, `V=0` di outlet menuju sungai `Z=-2`) | Air bergerak dari jatuhan curug ke outlet = menuju `V` menurun → **`baseScrollSpeed = (0, +0.06)`** (pelan/berolak). Tiling rumus: `(37,5 / 9m, 37,9 / 9m) ≈ (4, 4)`. |

---

## 4. Audit Material Rusak, Bermasalah, dan Duplikat

### 4.1 Material di Folder `Assets/`
| Path | Shader Saat Ini | Status | Tindakan |
|---|---|---|---|
| `Assets/Mat_WaterStream.mat` | `URP/Lit` | Eksperimen lama (ini ikon `Mat_Wat...` yang sempat magenta di screenshot awal karena GUID shader keliru) | Tidak dipakai oleh prefab AR; diganti `Assets/Materials/Water/M_Waterfall.mat` |
| `Assets/Mat_River.mat` | `URP/Lit` | Eksperimen lama (masih direferensikan override di `SampleScene.unity`) | Diganti `M_River.mat` pada prefab AR & scene preview |
| `Assets/Materials/waterfall_realistic.mat` | `glTF-pbrMetallicRoughness` (Opaque) | Eksperimen lama, tidak transparan | Tidak dipakai oleh prefab AR |
| `Assets/Materials/waterfall_stream.mat` | `glTF-pbrMetallicRoughness` (Opaque) | Eksperimen lama, tidak transparan | Tidak dipakai oleh prefab AR |
| `Assets/Materials/water/M_Waterfall.mat`, `M_River.mat`, `M_Basin.mat` | `URP/Lit` (Transparent) | Valid (Tier A) — tiling masih perlu disetel sesuai rumus dimensi fisik | Simpan versi Lit sebagai `M_*_Lit` fallback; upgrade `M_*` ke Tier B `Curug/WaterSurface` |
| `Assets/Materials/water/M_WaterfallSplash.mat`, `M_WaterfallMist.mat`, `M_Rain.mat` | `URP/Particles/Unlit` (Transparent) | Valid | Verifikasi referensi di `CurugWaterFX` & `CurugRainSystem` |

### 4.2 Material Bermasalah di dalam `curug baked.glb`
1. **Tekstur 8K tak terkompresi (KRITIS VRAM):** `rock_moss_set_02` menanam 3 gambar 8192×8192 (`rock_moss_set_02_nor_gl` = 331,66 MB PNG!). Total VRAM mentah 35 gambar tertanam di GLB = **~1.249 MB** (pasti crash OOM di HP Android).
2. **Dedaunan memakai `alpha=BLEND`:** `Background_Tree_Atlas`, `Fern`, `grass`, `Tree_Branches_01`, `Tree_Branches_02` menggunakan transparency blend alih-alih Alpha Clipping — menyebabkan sorting error & overdraw parah di mobile.
3. **`Fern` salah pasang normal map:** `normalTexture` di GLB menunjuk ke `vegetation_fern_08` (gambar albedo warna hijau, bukan normal map).
4. **Material duplikat:** `branches.001`, `leaf.dead.001`, `trunk.main.001`, `ground.001` identik dengan `branches`, `leaf.dead`, `trunk.main`, `ground` (sebaiknya digabung agar SRP Batcher efisien).
5. **Material kosong / non-fungsional di Unity:** `fog`, `smog`, `smog.001`, `cloud`, `droplet`, `Water`, `waterfall`, `puddle` (tanpa tekstur), serta `GEO-body_male_realistic` (slot material null).
6. **Ekstensi tidak didukung glTFast:** `KHR_materials_specular` pada material pohon pine menghasilkan warning import glTFast; konversi ke URP/Lit menghilangkan ketergantungan ini.

---

## 5. Konfigurasi Proyek Saat Ini (Baseline Fase 0)

| Kategori | Setting | Nilai Saat Ini | Status vs Target Fase 5 |
|---|---|---|---|
| **Graphics** | Default Render Pipeline | `PC_RPAsset` (`4b83569d...`) | Perlu dipastikan Android pakai `Mobile_RPAsset` |
| **Quality** | Android Default Quality | Level 0 (`Mobile` → `Mobile_RPAsset`) | Sesuai, tapi setting di `Mobile_RPAsset` belum optimal |
| **Mobile_RPAsset** | `m_RequireDepthTexture` | `0` (OFF) | ✅ Sesuai |
| **Mobile_RPAsset** | `m_RequireOpaqueTexture` | `0` (OFF) | ✅ Sesuai |
| **Mobile_RPAsset** | `m_UseSRPBatcher` | `1` (ON) | ✅ Sesuai |
| **Mobile_RPAsset** | `m_SupportsHDR` | `1` (ON) | ⚠️ Harus **OFF** (`0`) |
| **Mobile_RPAsset** | `m_MSAA` | `1` (Disabled) | ⚠️ Harus **2x** (`2`) |
| **Mobile_RPAsset** | `m_RenderScale` | `0.8` | ⚠️ Harus **1.0** |
| **Mobile_RPAsset** | `m_MainLightShadowsSupported` | `1` (ON) | ✅ Sesuai |
| **Mobile_RPAsset** | `m_MainLightShadowmapResolution` | `1024` | ✅ Sesuai |
| **Mobile_RPAsset** | `m_ShadowDistance` | `50` m | ⚠️ Terlalu besar untuk AR → ubah ke **12 m** |
| **Mobile_RPAsset** | `m_ShadowCascadeCount` | `1` | ✅ Sesuai |
| **Mobile_RPAsset** | `m_SoftShadowsSupported` | `0` (OFF) | ✅ Hemat untuk mobile |
| **Mobile_RPAsset** | `m_AdditionalLightsRenderingMode` | `1` (PerPixel), limit `4` | ⚠️ Ubah ke PerVertex (`2`) atau Disabled (`0`), limit `1` |
| **Mobile_Renderer** | `m_RendererFeatures` | `[]` (**KOSONG!**) | ❌ **KRITIS:** `ARBackgroundRendererFeature` BELUM ADA! |
| **PlayerSettings** | `m_ActiveColorSpace` | `1` (**Linear**) | ✅ Sesuai |
| **PlayerSettings** | `activeInputHandler` | `2` (**Both**) | ✅ Sesuai |
| **PlayerSettings** | `scriptingBackend` (Android) | `1` (**IL2CPP**) | ✅ Sesuai |
| **PlayerSettings** | `AndroidTargetArchitectures` | `2` (**ARM64**) | ✅ Sesuai |
| **PlayerSettings** | `AndroidMinSdkVersion` | `25` (Android 7.1, ARCore OK ≥ 24) | ✅ Sesuai |
| **PlayerSettings** | Graphics APIs (Android) | Vulkan (21), OpenGLES3 (11), Auto=0 | ✅ Sesuai (GLES3 fallback tersedia) |
| **PlayerSettings** | `forceInternetPermission` | Tidak disetel (Auto/0) | ⚠️ Harus **Require** (`1`) untuk `WeatherManager` |
| **SampleScene** | `RenderSettings.sun` (`m_Sun`) | `null` (`fileID: 0`) | ⚠️ Harus assign `Directional Light` |
| **SampleScene** | `Main Camera` `m_RenderPostProcessing` | `1` (ON) | ⚠️ Harus **OFF** (`0`) di scene AR |
| **SampleScene** | `Global Volume` (`SampleSceneProfile`) | `Bloom=ON`, `Vignette=ON`, `Tonemapping=ON` | ⚠️ Nonaktifkan efek berat di AR (agar tidak ganggu feed kamera) |
| **SampleScene** | Komponen ekstra pada `curug baked` | Ada `ProceduralWaterMotion` di `waterfall` & `river` | ⚠️ Konflik dengan `WaterFlow`, tidak dipakai di prefab AR |
| **Console Log** | Error compile / shader terakhir | 0 error compile di `Editor.log` | ✅ Bersih |
