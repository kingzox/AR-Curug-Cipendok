# Product Requirements Document (PRD) — Curug Cipendok AR

| Atribut Dokumen | Detail |
|---|---|
| **Nama Produk** | Curug Cipendok AR — *Living Miniature Digital Twin* |
| **Versi Dokumen** | 2.0 (Integrasi Real-Time WIB, Satelit Open-Meteo, & Biophilic Nature UI) |
| **Tanggal** | 19 November 2026 |
| **Target Platform** | Android (ARCore / AR Foundation 6.3, API Level 24 – 35, ARM64 IL2CPP) |
| **Engine & Pipeline** | Unity 6.3 LTS (`6000.3.28f1`), Universal Render Pipeline (URP `17.3.0`) |
| **Koordinat Lokasi** | Curug Cipendok, Cilongok, Banyumas (`-7.3486, 109.1367`, Zona Waktu `Asia/Jakarta` WIB) |

---

## 1. Ringkasan Eksekutif (Executive Summary)

**Curug Cipendok AR** adalah aplikasi Augmented Reality (AR) berbasis Android yang memproyeksikan miniatur 3D topografi, air terjun, sungai, batu tebing, dan ekosistem hutan **Curug Cipendok** ke atas permukaan meja atau lantai pengguna.

Berbeda dari aplikasi visualisasi 3D statis, aplikasi ini berfungsi sebagai **kembaran digital (*digital twin*) waktu nyata** yang menyinkronkan:
1. **Kondisi cuaca aktual di lokasi Curug Cipendok** menggunakan data satelit/model meteorologi (**Open-Meteo API** tanpa kunci API & **OpenWeatherMap API**) ke dalam 3 status atmosfer (**Cerah**, **Gerimis**, **Badai**).
2. **Siklus waktu harian aktual sesuai Waktu Indonesia Barat (`UTC+7`)** ke dalam 4 fase pencahayaan langit & ambience (**Pagi**, **Siang**, **Sore/Golden Hour**, **Malam**).
3. **Antarmuka pengguna (UI) bertema *Biophilic Nature Glass*** yang menggabungkan estetika kaca buram (*glassmorphism*), aksen hijau pakis (*Fern Lime*), dan biru-toska air terjun (*Curug Turquoise*), lengkap dengan mode simulasi manual untuk keperluan demonstrasi atau sidang.

---

## 2. Tujuan & Sasaran Keberhasilan (Goals & Success Metrics)

| Kategori | Sasaran Terukur (KPI / Target Teknis) | Status Saat Ini |
|---|---|---|
| **Performa Mobile AR** | Frame rate stabil **≥ 30 FPS** (target **45–60 FPS**) pada perangkat Android kelas menengah ber-ARCore. | **Tercapai** (~240–290 FPS di Editor, beban segitiga turun 93,5%). |
| **Anggaran Geometri** | Total segitiga aktif di scene **< 400.000 triangles** tanpa mengubah file sumber `Assets/curug baked.glb`. | **Tercapai** (**339.456 triangles** aktif). |
| **Anggaran Memori (VRAM)** | Total memori tekstur lingkungan + air **< 20 MB** di Android (kompresi ASTC 6x6 + mipmaps). | **Tercapai** (**~10,58 MB** dari sebelumnya 1,24 GB). |
| **Anggaran Partikel** | Total partikel hidup maksimum saat **Badai** (Hujan Full-Map + Percikan + Kabut Dasar + Kabut Lembah) **≤ 3.000 partikel**. | **Tercapai** (**2.719 partikel** saat puncak Badai). |
| **Akurasi Cuaca & Waktu** | Cuaca real-time berjalan otomatis **tanpa wajib konfigurasi API key** (via Open-Meteo) dengan fallback cache lokal 3 jam, dan waktu mengikuti jam WIB (`UTC+7`). | **Tercapai** (Terverifikasi live `21,9°C`, WMO `53`, WIB `UTC+7`). |
| **Kualitas Visual & Audio** | 0 material rusak/magenta, shading tebing & ngarai ber-AO analitis, bayangan pohon aktif pada skala miniatur `0,6 M`, serta 5 lapisan audio alam stereo/spatial. | **Tercapai**. |

---

## 3. Kebutuhan Fungsional (Functional Requirements)

Prioritas menggunakan metode **MoSCoW** (*Must Have*, *Should Have*, *Could Have*, *Won't Have*):

### 3.1. Modul Penempatan & Interaksi AR (`ARPlacementController`)
* **FR-01 (Must Have) — Deteksi Permukaan Horizontal:** Aplikasi harus mendeteksi permukaan datar (meja/lantai) menggunakan `ARPlaneManager` (`PlaneDetectionMode.Horizontal`) dan menampilkan indikator visual bidang.
* **FR-02 (Must Have) — Penempatan & Auto-Fit Skala Meja (`0.6 M`):** Saat pengguna mengetuk bidang AR yang terdeteksi, diorama `CurugCipendok_AR` di-spawn menghadap kamera pengguna dengan lebar awal proporsional **`0,6 meter`** (`targetWidthMeters = 0.6f`), lalu memekukan visualisasi bidang AR agar tampilan bersih.
* **FR-03 (Must Have) — Gestur Cubit Skala (*Pinch-to-Zoom*):** Pengguna dapat mencubit layar dengan 2 jari untuk memperkecil atau memperbesar diorama dari **`0,25×` (`0,15 M`) hingga `4,0×` (`2,40 M`)** dari ukuran awal, dan seluruh partikel (`SimulationSpace.Local`, `ScalingMode.Hierarchy`) wajib ikut menskala secara proporsional.
* **FR-04 (Must Have) — Rotasi 360° (*Two-Finger Twist* & Eksplorasi Fisik):** Pengguna dapat memutar diorama 360° pada sumbu Y dengan gerakan memutar 2 jari maupun berjalan mengelilingi meja 360°.
* **FR-05 (Must Have) — Reset Posisi AR:** Pengguna dapat mereset penempatan diorama untuk memindahkannya ke permukaan lain tanpa memuat ulang aplikasi.

### 3.2. Modul Cuaca Satelit Real-Time (`WeatherManager`)
* **FR-06 (Must Have) — Dual-Provider Cuaca Real-Time (`Open-Meteo` & `OpenWeatherMap`):**
  * Bila `apiKey` kosong atau bernilai `"sample_or_your_api_key"`, sistem otomatis mengambil data cuaca terkini koordinat Curug Cipendok (`-7.3486, 109.1367`) dari **Open-Meteo API** (`temperature_2m`, `relative_humidity_2m`, `precipitation`, `rain`, `weather_code`, `is_day`).
  * Bila `apiKey` diisi kunci OpenWeatherMap yang valid, sistem menggunakan endpoint OpenWeatherMap.
* **FR-07 (Must Have) — Klasifikasi 3 Status Cuaca (`Cerah`, `Gerimis`, `Badai`):**
  * **Badai:** Kode WMO `95, 96, 99` (petir), `65, 67, 82` (hujan lebat), kode OWM `2xx / 502..531`, atau curah hujan `≥ 7,6 mm/jam`.
  * **Gerimis:** Kode WMO `51..63, 66, 80, 81` (gerimis/hujan ringan-sedang), `45, 48` (kabut pegunungan), kode OWM `3xx / 5xx`, atau curah hujan `> 0,1 mm/jam`.
  * **Cerah:** Kode WMO `0..3` / OWM `800..804` dengan curah hujan `≤ 0,1 mm/jam`.
* **FR-08 (Must Have) — Cache Offline 3 Jam:** Setiap respons cuaca yang berhasil diunduh disimpan ke `PlayerPrefs` beserta *timestamp* UTC. Bila sinyal internet terputus di lapangan, aplikasi memuat cache terakhir selama usianya `≤ 3 jam`.
* **FR-09 (Must Have) — Override Manual Cuaca (Mode Demo/Sidang):** Pengguna dapat mengunci cuaca secara manual ke `Cerah`, `Gerimis`, atau `Badai` lewat UI tanpa tertimpa polling API, serta kembali ke mode otomatis lewat tombol `Auto Live`.

### 3.3. Modul Siklus Waktu Real-Time WIB (`CurugTimeOfDay`)
* **FR-10 (Must Have) — Sinkronisasi Jam WIB (`UTC+7`):** Sistem menghitung waktu WIB (`DateTime.UtcNow.AddHours(7.0)`) setiap 10 detik (0 alokasi memori per frame) dan memetakannya ke 4 periode waktu:
  * **Pagi (`05:30–09:29` WIB):** Sinar matahari timur rendah (`Euler(25°, 65°, 0°)`), warna hangat emas-persik, kabut embun pagi tipis (`cerahPagi`), kicau burung pagi `1,15×`.
  * **Siang (`09:30–15:29` WIB):** Matahari tinggi (`Euler(52°, -42°, 0°)`), pencahayaan penuh `1,00×`, air biru-toska cerah.
  * **Sore / Golden Hour (`15:30–17:59` WIB):** Matahari barat rendah (`Euler(21°, -74°, 0°)`), warna emas-amber senja, bayangan panjang dramatis (`shadowStrength = 0.88`), suara jangkrik senja mulai masuk `0,22×`.
  * **Malam (`18:00–05:29` WIB):** Cahaya bulan biru-perak (`Euler(40°, 32°, 0°)`), pengali intensitas `0,24×`, warna air/kabut/hujan diredupkan ke biru rembulan (`waterAndFxTint`), burung siang hening (`0×`) digantikan suara jangkrik malam (`1,00×`).
* **FR-11 (Must Have) — Override Manual Waktu WIB:** Pengguna dapat memilih `Pagi`, `Siang`, `Sore`, atau `Malam` secara instan lewat UI untuk demonstrasi dan mengembalikannya ke jam WIB otomatis.

### 3.4. Modul Visual, Shader, Partikel & Audio (`CurugWeatherVisuals`)
* **FR-12 (Must Have) — Hujan & Kabut Satu Map Penuh:**
  * `CurugRainSystem` mencakup area `545 × 380` satuan lokal dari ketinggian `Y = 265` (`Gerimis`: `rate 460`, `speed 115`; `Badai`: `rate 1750`, `speed 225`).
  * `CurugValleyFog` menyelimuti lembah `480 × 115 × 330` satuan lokal (`Cerah Siang`: `0`, `Cerah Pagi`: embun tipis `rate 1.6`, `Gerimis`: kabut lembut `rate 3.4`, `Badai`: kabut badai tebal `rate 6.2`).
* **FR-13 (Must Have) — Respons Lingkungan (Air, Kebasahan, Angin, Kilat):**
  * Kecepatan & warna aliran air terjun, kolam, dan sungai bertransisi halus (`WaterFlow`), lengkap dengan percikan & kabut dasar air terjun (`CurugWaterFX`).
  * Batu dan tanah menggelap serta lebih reflektif saat basah (`CurugSurfaceWetness`).
  * Pohon, pakis, dan rumput bergoyang mengikuti kekuatan angin (`CurugWindController` + `Curug/VegetationSway`).
  * Kilat petir (`lightningBoost`) menyala acak setiap `5–14 detik` saat `Badai`, diikuti suara guntur `0,4–1,5 detik` kemudian.
* **FR-14 (Must Have) — 5 Lapisan Audio Alam Bebas Royalti:**
  * `WaterfallAudio` (3D spatial), `RainAudio`, `ThunderAudio`, `AmbienceAudio` (hutan siang), dan `NightAmbienceAudio` (jangkrik malam) bertransisi halus tanpa patah.

### 3.5. Modul Antarmuka Pengguna Bertema *Biophilic Nature Glass* (UI/UX)
* **FR-15 (Should Have) — Nature Glass AR Control Sheet:** Panel kontrol bawah bergaya *frosted glass* dengan 2 baris *pill* utama (**Cuaca Live/Manual** dan **Waktu WIB Live/Manual**) serta indikator suhu (`°C`) dan kelembapan (`%`).
* **FR-16 (Should Have) — Penggaris Skala Vertikal (`0.6 M` Scale Ruler):** Slider/indikator skala vertikal di sisi kanan layar yang menampilkan ukuran fisik miniatur dalam meter (`0.15 M` – `2.40 M`, default `0.6 M`) dan tersinkronisasi dua arah dengan gestur *pinch-to-zoom*.
* **FR-17 (Should Have) — Widget Telemetri & Dot-Matrix Kelembapan/Kabut:** Kartu kaca gelap di bagian bawah/samping yang menampilkan persentase kelembapan/intensitas kabut dengan visualisasi matriks titik (*droplet dot-matrix*) serta tombol `-` dan `+` bulat hijau.
* **FR-18 (Could Have) — Kartu Ringkasan Ekosistem (*Stacked Nature Cards*) & Mode Sembunyi HUD:** Tampilan kartu informasi bertumpuk (Data Curug 92m, Suhu, Kelembapan) yang dapat dibuka/ditutup dari tombol navigasi bawah.

---

## 4. Kebutuhan Non-Fungsional (Non-Functional Requirements)

* **NFR-01 (Zero Per-Frame GC Allocation):** Seluruh loop `Update()` pada script runtime dilarang melakukan alokasi memori (`new`, LINQ, atau penggabungan string per frame) untuk mencegah *garbage collection stutter* di Android.
* **NFR-02 (No Runtime `Shader.Find`):** Seluruh material kustom dan partikel wajib di-assign lewat referensi Inspector pada prefab `CurugCipendok_AR.prefab` agar tidak hilang (*pink/null*) saat di-build dengan *shader stripping* Android.
* **NFR-03 (No Heavy Mobile Post-Processing):** Depth Texture, Opaque Texture, SSAO, Bloom, Depth of Field, dan Motion Blur wajib nonaktif pada `Mobile_RPAsset` / `Mobile_Renderer` demi menjaga efisiensi *tile-based GPU* mobile. Seluruh kedalaman visual dicapai melalui *Analytical Shader AO* dan *URP Shadow Map* yang dituning ketat (`ShadowDistance = 4.5 m`).
* **NFR-04 (Immutability of Source GLB):** File `Assets/curug baked.glb` (867,8 MB) bersifat *read-only* dan tidak boleh dimodifikasi; seluruh perbaikan UV dan pengurangan poligon disimpan sebagai aset `.asset` terpisah di `Assets/Meshes/`.
* **NFR-05 (Idempotent Editor Automation):** Seluruh konfigurasi proyek harus dapat direproduksi 100% melalui menu `Tools > Curug AR > ...`.
* **NFR-06 (Locale-Safe Networking):** Seluruh parameter koordinat URL wajib diformat menggunakan `CultureInfo.InvariantCulture` agar perangkat Android berbahasa Indonesia tidak mengubah titik desimal menjadi koma (`-7,3486`).

---

## 5. Skenario Pengujian & Kriteria Penerimaan (Acceptance Criteria)

1. **Skenario 1 — Koneksi Live Tanpa Konfigurasi (Zero-Config Live Test):**
   * *Langkah:* Buka aplikasi dengan koneksi internet aktif dan `apiKey` dibiarkan default.
   * *Hasil:* `WeatherManager` berhasil menarik cuaca dari Open-Meteo untuk `-7.3486, 109.1367`, menampilkan suhu (°C) dan kelembapan (%) asli Curug Cipendok, serta `CurugTimeOfDay` otomatis menerapkan pencahayaan sesuai jam WIB saat itu.
2. **Skenario 2 — Uji Matriks 3 Cuaca × 4 Waktu (12 Kombinasi Atmosfer):**
   * *Langkah:* Ketuk tombol `Cerah`, `Gerimis`, `Badai` yang dikombinasikan dengan `Pagi`, `Siang`, `Sore`, `Malam`.
   * *Hasil:* Seluruh 12 kombinasi berjalan mulus tanpa *glitch*; saat `Malam`, warna air terjun/sungai/kabut meredup menjadi biru rembulan dan suara burung berganti menjadi suara jangkrik malam; saat `Badai Malam`, kilat petir menyinari lembah yang gelap diikuti suara guntur.
3. **Skenario 3 — Uji Gestur AR & Penggaris Skala `0.6 M`:**
   * *Langkah:* Tempatkan curug di atas meja, cubit 2 jari untuk memperbesar/memperkecil, dan putar 2 jari 360°.
   * *Hasil:* Ukuran curug berubah mulus antara `0,15 M` hingga `2,40 M`, seluruh partikel hujan dan kabut tetap proporsional di dalam batas peta, dan FPS bertahan stabil `≥ 30 FPS`.
