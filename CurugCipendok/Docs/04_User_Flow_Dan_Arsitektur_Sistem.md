# User Flow, State Machine, & Arsitektur Sistem — Curug Cipendok AR

Dokumen ini memetakan alur perjalanan pengguna (*User Flow*), mesin status (*State Machine*), serta arsitektur komponen Unity 6.3 LTS (URP) pada aplikasi **Curug Cipendok AR**.

---

## 1. Alur Perjalanan Pengguna (End-to-End User Flow)

```mermaid
flowchart TD
    start(["Buka Aplikasi Curug Cipendok AR"])
    init["Inisialisasi Otomatis:\n1. WeatherManager -> Tarik Cuaca Satelit Open-Meteo (-7.3486, 109.1367)\n2. CurugTimeOfDay -> Hitung Jam WIB (UTC+7)"]
    home["Mode Ringkasan / Kartu Ekosistem (Opsional)\nLihat Suhu Live (21.9°C), Kelembapan (99%), & Info Curug 92m"]
    scan["Mode Pemindaian Kamera AR\nViewfinder Reticle 4 Siku + Deteksi Bidang Meja/Lantai"]
    tap{"User Tap pada\nBidang Terdeteksi?"}
    spawn["Spawn Diorama CurugCipendok_AR (Lebar 0.6 M)\n• Bekukan grid bidang AR\n• Nyalakan 5-Layer Spatial Audio\n• Terapkan Cuaca Satelit + Pencahayaan Jam WIB"]

    subgraph interact["Eksplorasi Interaktif 360° & Kontrol Atmosfer"]
        gest["Gestur Fisik & Layar:\n• Cubit 2 Jari (Zoom 0.15 M - 2.40 M)\n• Putar 2 Jari (Twist 360°)\n• Jalan Keliling Meja 360°"]
        sheet["Frosted Glass Bottom Sheet:\n• Ganti Cuaca (Cerah / Gerimis / Badai)\n• Ganti Waktu (Pagi / Siang / Sore / Malam)\n• Tombol Auto Live + WIB"]
        ruler["Panel Skala & Iklim:\n• Geser Penggaris Vertikal '0.6 M'\n• Lihat Dot-Matrix Humidity 99%\n• Tombol (-) (+) Intensitas Kabut/Air"]
    end

    reset["Tap Tombol Reset Posisi AR (↻)"]

    start --> init
    init --> home
    home --> scan
    scan --> tap
    tap -- "Belum" --> scan
    tap -- "Ya" --> spawn
    spawn --> interact
    interact --> reset
    reset --> scan
```

---

## 2. Arsitektur Komponen Runtime & Editor Unity

```mermaid
flowchart TB
    subgraph DataLayer["1. Data & Sinkronisasi Real-Time"]
        OM["Open-Meteo Satellite API\n(Tanpa API Key, -7.3486, 109.1367)"]
        OWM["OpenWeatherMap API\n(Opsional jika apiKey diisi)"]
        CACHE["PlayerPrefs Offline Cache\n(Masa berlaku 3 Jam)"]
        WIB["System Clock UTC+7\n(Waktu Indonesia Barat)"]
    end

    subgraph Controllers["2. Controller Orkestrasi"]
        WM["WeatherManager.cs\n(Klasifikasi WMO/OWM -> Cerah/Gerimis/Badai)"]
        TOD["CurugTimeOfDay.cs\n(Klasifikasi Jam WIB -> Pagi/Siang/Sore/Malam)"]
        ARC["ARPlacementController.cs\n(Raycast, Spawn 0.6M, Pinch Zoom, Twist 360°)"]
        UI["CurugWeatherDebugPanel / NatureGlassUI\n(Biophilic Frosted Glass HUD)"]
    end

    subgraph VisualOrchestrator["3. Orkestrator Visual & Audio Prefab"]
        CWV["CurugWeatherVisuals.cs\n(Menggabungkan Profil Cuaca × Profil Waktu WIB)"]
    end

    subgraph Subsystems["4. Subsistem Efek, Shader, & Audio"]
        RAIN["CurugRainSystem.cs\n(Hujan Full-Map 545×380, maks 2.372 partikel)"]
        FOG["CurugValleyFog.cs\n(Kabut Lembah Full-Map + Embun Pagi)"]
        WFX["CurugWaterFX.cs\n(Percikan & Kabut Kaki Air Terjun)"]
        WFLOW["WaterFlow.cs × 3\n(Air Terjun, Sungai, Kolam + Modulo Wrap)"]
        WET["CurugSurfaceWetness.cs\n(MPB Batu & Tanah Basah)"]
        WIND["CurugWindController.cs\n(Global Shader Wind untuk Pohon/Pakis/Rumput)"]
        LIGHT["Directional Light + Trilight GI\n(Rotasi Matahari/Bulan, Shadow 4.5m, Kilat Petir)"]
        AUD["5-Layer Spatial AudioSources\n(Air Terjun, Hujan, Guntur, Burung Siang, Jangkrik Malam)"]
    end

    OM --> WM
    OWM --> WM
    CACHE <--> WM
    WIB --> TOD

    WM --> CWV
    TOD --> CWV
    UI --> WM
    UI --> TOD
    UI --> ARC
    UI --> WFX

    CWV --> RAIN
    CWV --> FOG
    CWV --> WFX
    CWV --> WFLOW
    CWV --> WET
    CWV --> WIND
    CWV --> LIGHT
    CWV --> AUD
```

---

## 3. Matriks Kombinasi Atmosfer (3 Cuaca × 4 Waktu WIB = 12 Kondisi)

Sistem `CurugWeatherVisuals` + `CurugTimeOfDay` mengalikan parameter cuaca dengan parameter waktu secara ortogonal, menghasilkan **12 suasana atmosferik yang berbeda** dengan **0 tambahan draw call**:

| Waktu WIB \ Cuaca | **Cerah** | **Gerimis** | **Badai** |
|---|---|---|---|
| **Pagi** (`05:30–09:30`) | Sinar emas timur rendah, **embun pagi tipis di lembah**, air jernih hangat, burung pagi ramai (`1,15×`). | Langit pagi mendung lembut, hujan rintik merata satu map, kabut lembah sedang, batu setengah basah. | Langit pagi gelap, hujan badai deras & cepat, kabut tebal menyapu hutan, kilat & guntur. |
| **Siang** (`09:30–15:30`) | Matahari tropis tinggi (`1,85` intensity), sungai & kolam biru-toska zamrud cerah, bayangan pohon tegas. | Cahaya siang teduh kebiruan (`0,88`), hujan gerimis merata, kabut lembut menyelimuti bukit. | Siang gelap pekat (`0,42`), air sungai coklat deras bergolak (`3,2×` speed), pohon bergoyang kencang (`1,55×`). |
| **Sore** (`15:30–18:00`) | **Golden Hour:** sinar oranye-emas rendah dari barat (`Euler 21°, -74°`), bayangan ngarai panjang, air berkilau keemasan. | Senja mendung keunguan-amber, gerimis sore berkabut, suara burung sore berpadu jangkrik senja. | Badai senja dramatis, langit kelabu-amber gelap, hujan deras + kabut tebal + kilat petir. |
| **Malam** (`18:00–05:30`) | **Cahaya Rembulan:** sinar bulan biru-perak (`0,44`), air & buih meredup ke biru malam, **suara jangkrik malam & angin gunung**. | Malam berkabut dingin, gerimis di bawah sinar bulan redup (`0,21`), jangkrik malam samar di balik rintik hujan. | **Badai Malam Paling Dramatis:** lembah gelap gulita (`0,10`) yang tiba-tiba terang benderang saat kilat petir (`+2,2`) menyambar diikuti gema guntur! |

---

## 4. Struktur Direktori Proyek (`CurugCipendok`)

```text
CurugCipendok/
├── Assets/
│   ├── curug baked.glb                     # Model sumber Blender (867,8 MB — READ-ONLY)
│   ├── Audio/                              # 5 klip audio alam bebas royalti (Vorbis ~510 KB)
│   │   ├── SFX_Curug_Waterfall_Loop.wav
│   │   ├── SFX_Curug_Rain_Loop.wav
│   │   ├── SFX_Curug_Thunder_OneShot.wav
│   │   ├── SFX_Curug_ForestAmbience_Loop.wav
│   │   └── SFX_Curug_NightAmbience_Loop.wav
│   ├── Editor/                             # 10 script otomasi menu Tools > Curug AR > ...
│   ├── Materials/
│   │   ├── Environment/                    # 8 material lingkungan (NaturalTerrain, NaturalRock, VegetationSway)
│   │   └── Water/                          # 9 material air & partikel (WaterSurface, URP Lit Fallback, FX)
│   ├── Meshes/                             # Mesh hasil perbaikan UV & optimasi mobile (-93,5% tris)
│   │   ├── CurugWaterfall_UVFixed.asset
│   │   ├── CurugFerns_Mobile.asset
│   │   ├── CurugGrass_Mobile.asset
│   │   └── CurugPine_Mobile.asset
│   ├── Prefabs/
│   │   ├── CurugCipendok_AR.prefab         # Prefab utama siap spawn di AR
│   │   └── ARPlaneVisualizer.prefab        # Visualisasi bidang lantai/meja AR
│   ├── Scenes/
│   │   ├── SampleScene.unity               # Scene utama produksi Android ARCore
│   │   └── CurugPreview.unity              # Scene uji pratinjau skala meja 0.6 M di Editor
│   ├── Scripts/                            # Script runtime (0 GC alloc per frame)
│   │   ├── ARPlacementController.cs
│   │   ├── WeatherManager.cs               # Dual-provider: Open-Meteo (tanpa key) + OpenWeatherMap
│   │   ├── CurugTimeOfDay.cs               # Siklus waktu real-time WIB (Pagi/Siang/Sore/Malam)
│   │   ├── CurugWeatherVisuals.cs
│   │   ├── CurugRainSystem.cs
│   │   ├── CurugValleyFog.cs
│   │   ├── CurugWaterFX.cs
│   │   ├── WaterFlow.cs
│   │   ├── CurugSurfaceWetness.cs
│   │   ├── CurugWindController.cs
│   │   └── CurugWeatherDebugPanel.cs
│   ├── Shaders/                            # 4 custom URP shaders dengan Analytical AO & Forward+ support
│   │   ├── CurugWaterSurface.shader
│   │   ├── CurugNaturalTerrain.shader
│   │   ├── CurugNaturalRock.shader
│   │   └── CurugVegetationSway.shader
│   └── Textures/
│       └── Environment/                    # 13 tekstur hasil ekstraksi GLB (ASTC 6x6 ~10,58 MB VRAM)
└── Docs/
    ├── 01_Brainstorming_Konsep_Aplikasi.md
    ├── 02_PRD_CurugCipendok_AR.md
    ├── 03_UI_UX_Design_System_NatureCurug.md
    ├── 04_User_Flow_Dan_Arsitektur_Sistem.md
    ├── AuditMaterial.md
    ├── AuditMaterial_LiveEditor.md
    ├── LaporanSetupUnity.md
    └── Screenshots/                        # Bukti visual 3 cuaca & 4 waktu harian
```

---

## 5. Roadmap Langkah Selanjutnya (Implementasi UI "Biophilic Curug Glass")

Bila disetujui, langkah eksekusi berikutnya adalah **membangun UI *Biophilic Curug Glass* langsung di Unity** menggantikan kotak debug `OnGUI` standar, mencakup:
1. **Mode 1 — Stacked Ecosystem Cards Drawer:** Kartu bertumpuk (`Status Cuaca Live`, `Hutan G. Slamet`, dan `Curug Cipendok 92m` dengan metrik `21.9°C | 99% RH | 92m`).
2. **Mode 2 — AR Scanner Reticle & Frosted Glass Bottom Sheet:** Bingkai *viewfinder* 4 siku + *Frosted Glass Card* dengan **Pill Cuaca (Fern Lime `#8EEB65`)** & **Pill Waktu WIB (Glass Tosca/Amber)**.
3. **Mode 3 — Vertical Scale Ruler (`0.6 M`) & Humidity/Mist Dot-Matrix Widget:** Penggaris skala vertikal di kanan layar yang terhubung langsung ke ukuran miniatur AR (`0.15 M – 2.40 M`) + kartu matriks titik-titik tetesan air dengan tombol `−` dan `+` bulat hijau.
4. **Floating Pill Bottom Dock:** Bar navigasi kapsul di bawah layar untuk berpindah antar mode atau menyembunyikan HUD saat mengambil foto AR.
