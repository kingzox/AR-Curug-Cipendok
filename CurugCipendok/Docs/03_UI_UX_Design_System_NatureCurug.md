# UI/UX Design System: "Biophilic Curug Glass" (Pengembangan dari Referensi)

Dokumen ini menjabarkan sistem desain antarmuka pengguna (UI/UX) **Curug Cipendok AR** yang dikembangkan langsung dari gambar referensi (*modern biophilic plant/nature app*), diperkaya dengan **aksen alam khas Curug Cipendok (Air Terjun, Tebing Basalt, Lumut Pakis, & Kabut Gunung Slamet)** serta mengikuti standar **WCAG 2.2 AA** dan **8-Point Spatial System**.

---

## 1. Bedah DNA Visual dari Gambar Referensi & Adaptasinya ke Curug AR

| Elemen pada Gambar Referensi | Adaptasi & Pengembangan untuk **Curug Cipendok AR** |
|---|---|
| **1. Stacked Rounded Cards (`28px–32px` radius)** di Layar Kiri (*Hallway / Living Room / Bathroom Calathea*) | Dikembangkan menjadi **Stacked Ecosystem Cards (Kartu Lapisan Ekosistem Curug)**:<br>• **Kartu Lapis 1 (Hijau Pakis `#8EEB65`):** *Status Cuaca Satelit Live & Rekomendasi Kunjungan* (`"Gerimis Sejuk • Udara Segar"`).<br>• **Kartu Lapis 2 (Basalt Hutan `#16211B`):** *Zona Hutan Lindung G. Slamet* (`"Elevasi 700 mdpl • Pinus & Pakis"`).<br>• **Kartu Utama Depan (Putih Kabut `#F7FAF7`):** *Curug Cipendok 92m* dengan 3 angka telemetri besar di kiri bawah: **`92m` Tinggi | `21.9°C` Suhu | `99%` Lembap**. |
| **2. AR Viewfinder Brackets + Frosted Glass Bottom Sheet** di Layar Tengah (*Aloe Arborescens + 2 Pill Rows*) | Dikembangkan menjadi **AR Canyon Scanner & Atmosfer Control Sheet**:<br>• **Viewfinder Tengah:** 4 siku putih tipis + garis horizon hijau-toska saat mencari bidang meja/lantai.<br>• **Frosted Glass Card Bawah:** Menampilkan judul **"Curug Cipendok"** + tombol bulat `🔊` (Audio Alam), berisi **2 Baris Pill Interaktif**:<br>  1. **Pill Cuaca (Hijau Pakis `#8EEB65`):** Ikon cuaca bulat putih + status `Cuaca: Gerimis (Live Open-Meteo)` + pemilih cepat `Cerah / Gerimis / Badai`.<br>  2. **Pill Waktu (Frosted Glass + Aksen Tosca/Amber):** Ikon matahari/bulan bulat putih + status `Waktu: 20:10 WIB (Malam)` + pemilih cepat `Pagi / Siang / Sore / Malam`. |
| **3. Vertical Ruler (`0.6 M`) + Dot-Matrix Humidity Card (`64%`)** di Layar Kanan | Dikembangkan menjadi **AR Miniature Scale Ruler & Micro-Climate Matrix**:<br>• **Penggaris Vertikal (`0.6 M`):** Persis seperti angka `0.6 M` di gambar referensi! Menunjukkan lebar fisik miniatur curug di dunia nyata (`min 0.15 M` — **default `0.6 M`** — `max 2.40 M`), bergerak otomatis saat dicubit 2 jari (*pinch-to-zoom*) atau digeser lewat handle vertikal.<br>• **Kartu Matriks Tetesan Air & Kabut (`99% Humidity / Mist`):** Kartu kaca gelap dengan pola titik-titik organik (*water droplet dot-matrix* kombinasi **Hijau Pakis `#8EEB65`**, **Biru Toska `#2EC4B6`**, dan **Putih Kabut**) yang menggambarkan kelebatan kabut/hujan + tombol bulat `-` dan `+` untuk mengatur intensitas kabut/percikan (`fxScale`). |
| **4. Floating Pill Bottom Navigation Bar** (4 ikon di bawah layar kiri) | Dikembangkan menjadi **Floating Nature Dock (4 Mode Tampilan)**:<br>1. `⛰️ Ringkasan` (Stacked Cards Info Curug)<br>2. `🌿 Kamera AR` (Tampilan Utama AR + Reticle)<br>3. `🌦️ Cuaca & Waktu` (Frosted Glass Sheet Cuaca Satelit & Jam WIB)<br>4. `📏 Skala & Iklim` (Vertical Ruler `0.6 M` + Humidity/Mist Dot-Matrix) |

---

## 2. Palet Warna: "Curug Cipendok Biophilic Palette"

Kami mempertahankan karakter **High-Contrast Nature Lime & Deep Charcoal Glass** dari gambar referensi, lalu menambahkan **aksen Biru-Toska Air Terjun (*Curug Turquoise*)** dan **Emas Senja (*Golden Hour Amber*)** agar identitas air terjun pegunungan semakin kuat:

### A. Warna Permukaan (Surfaces & Glass)
| Token Warna | Hex / RGBA | Penggunaan Utama |
|---|---|---|
| `Surface / Highland Mist` | `#F3F6F3` | Latar belakang kartu ringkasan terang (bersih, sejuk seperti kabut pagi, bukan putih menyilaukan). |
| `Surface / Pure Cloud` | `#FFFFFF` | Kartu utama depan (*Foreground Card*) & lingkaran latar ikon di dalam *pill*. |
| `Surface / Basalt Forest` | `#15201B` | Kartu lapis tengah & teks utama di atas latar terang (pengganti hitam pekat `#000000` agar tampak alami seperti batu basalt basah). |
| `Glass / Canopy Frosted Dark` | `rgba(22, 34, 28, 0.72)` | Kartu *Bottom Sheet* & kartu *Humidity Matrix* di atas kamera AR (dengan *white border* `1px rgba(255,255,255,0.22)`). |
| `Glass / Mist Frosted Light` | `rgba(244, 248, 245, 0.24)` | Baris *pill* sekunder, tombol bulat kembali (`<`), dan *floating bottom navbar*. |

### B. Warna Aksen Alam (Nature & Waterfall Accents)
| Token Warna | Hex | Penggunaan Utama |
|---|---|---|
| `Accent / Fern Lime (Primary)` | `#8EEB65` | Aksen utama dari gambar referensi: *Pill* aktif utama, tombol konfirmasi bulat (`✓`), badge penggaris **`0.6 M`**, tombol `-` / `+`, dan titik matriks utama. |
| `Accent / Deep Moss Text` | `#112217` | Warna teks & ikon di atas latar `Fern Lime #8EEB65` (rasio kontras **10.8 : 1**, lulus WCAG AAA). |
| `Accent / Curug Turquoise` | `#2EC4B6` | **Aksen Khas Air Terjun:** Indikator aliran air, curah hujan (`mm/jam`), garis pindai AR saat mendeteksi air/permukaan, dan gradasi titik matriks kelembapan. |
| `Accent / Golden Hour Sore` | `#F59E42` | Aksen indikator waktu **Pagi / Sore (Golden Hour)**. |
| `Accent / Moonlight Silver-Blue` | `#6C9EFF` | Aksen indikator waktu **Malam (Cahaya Bulan)** & kilat badai. |

---

## 3. Tipografi & Sistem Spasial 8-Point

### A. Hirarki Tipografi (Modern Geometric Sans — Plus Jakarta Sans / Inter)
* **Display Metric (`36px–44px`, Bold 700):** Angka telemetri utama (`64%` / `99%`, `21.9°C`, `92m`).
* **Screen Title (`26px–28px`, SemiBold 600):** Judul layar (`Curug Cipendok`, `Eksplorasi AR`).
* **Card Header (`18px–20px`, SemiBold 600):** Nama kartu di atas *Frosted Glass Sheet* (`Curug Cipendok • 92m`).
* **Pill Title (`15px–16px`, SemiBold 600):** Teks utama di dalam baris *pill* (`Gerimis • 0.2 mm/jam`, `Malam • 20:10 WIB`).
* **Pill Subtitle / Caption (`12px–13px`, Medium 500):** Label sekunder (`Cuaca Satelit Open-Meteo`, `Sinkronisasi Waktu WIB`).

### B. Sistem Spasial & Geometri Sudut (8-Point Grid)
* **Radius Kartu Utama (*Outer Card Radius*):** `28px` (atau `32px` pada layar ber-DPI tinggi) untuk memberikan kesan organik seperti batu sungai yang halus.
* **Radius Baris Pill & Tombol Bulat (*Pill / Circle Radius*):** `999px` (bulat penuh / *stadium capsule*).
* **Ukuran Sentuh Minimum (*Touch Target*):** Minimum **`48 × 48 dp`** untuk semua tombol bulat (`<`, `✓`, `-`, `+`, `🔊`) dan tinggi baris *pill* **`56 dp`** agar sangat nyaman disentuh dengan ibu jari di lapangan.

---

## 4. Spesifikasi 4 Komponen Layar Utama (Wireframe & Interaksi)

```mermaid
flowchart LR
    subgraph S1["Mode 1: Ringkasan Curug"]
        c1["Kartu Hijau: Status Cuaca Live"]
        c2["Kartu Basalt: Hutan G. Slamet"]
        c3["Kartu Putih: Curug Cipendok 92m\n(21.9°C | 99% RH | 0.2 mm)"]
    end

    subgraph S2["Mode 2: Kamera AR & Kontrol Atmosfer"]
        top2["Tombol Bulat (<) & (✓ Reset AR)"]
        ret["Viewfinder Reticle 4 Siku\n(Aktif saat scan meja)"]
        sheet["Frosted Glass Bottom Card:\n• Pill 1 (Hijau): Cuaca (Cerah/Gerimis/Badai)\n• Pill 2 (Glass): Waktu (Pagi/Siang/Sore/Malam)"]
    end

    subgraph S3["Mode 3: Skala 0.6 M & Telemetri"]
        ruler["Vertical Scale Ruler (Kanan)\nBadge Hijau '0.6 M' (0.15M - 2.40M)"]
        matrix["Dark Frosted Humidity & Mist Card\nDot-Matrix Tetesan Air + Tombol (-) (+)"]
    end

    S1 <-->|"Floating Pill Dock"| S2
    S2 <-->|"Floating Pill Dock"| S3
```

### Detail Komponen 1: Frosted Glass Atmosfer Sheet (Layar Tengah Referensi)
* **Container:** Kartu melayang di bagian bawah layar (`margin: 16px`, `padding: 20px`, `border-radius: 28px`, warna `Glass / Canopy Frosted Dark`).
* **Baris Header Kartu:**
  * Kiri: Judul **`Curug Cipendok`** + subjudul **`Lereng G. Slamet • Live 21.9°C`**.
  * Kanan: Tombol lingkaran `44×44 dp` untuk **`Auto Live`** (ikon satelit/kompas — menyala hijau `#8EEB65` saat mode `Auto Satelit + WIB` aktif).
* **Pill Row 1 — Kontrol Cuaca (Highlighted Fern Lime `#8EEB65`):**
  * Lingkaran putih `44×44 dp` di kiri dengan ikon cuaca (`☀️` Cerah / `🌧️` Gerimis / `⛈️` Badai).
  * Label atas kecil: `Kondisi Cuaca (Open-Meteo Live)`
  * Label utama tegas: **`Gerimis • Hujan 0.2 mm`**
  * Bagian kanan: 3 chip mini atau *tap-to-cycle* (`Cerah` | `Gerimis` | `Badai`).
* **Pill Row 2 — Kontrol Waktu WIB (Frosted Translucent Glass):**
  * Lingkaran putih `44×44 dp` di kiri dengan ikon waktu (`🌅` Pagi / `☀️` Siang / `🌇` Sore / `🌙` Malam).
  * Label atas kecil: `Siklus Waktu (WIB UTC+7)`
  * Label utama tegas: **`Malam • 20:10 WIB`**
  * Bagian kanan: 4 chip mini atau *tap-to-cycle* (`Pagi` | `Siang` | `Sore` | `Malam`).

### Detail Komponen 2: Vertical Scale Ruler `0.6 M` (Layar Kanan Referensi)
* **Posisi:** Menempel elegan di sisi kanan layar (`right: 16px`, tinggi `220 dp`, lebar kartu putih `68 dp`, `border-radius: 22px`).
* **Garis Skala:** Garis-garis *tick mark* horizontal dari `max` (`2.4 M`) di atas hingga `min` (`0.15 M`) di bawah.
* **Indikator Pill Hijau:** Badge kapsul hijau `#8EEB65` di sebelah kiri garis skala yang menampilkan angka **`0.6 M`** secara *real-time* (membaca nilai `targetWidthMeters * currentScaleRatio` dari `ARPlacementController`) beserta *thumb handle* berbentuk segitiga membulat dengan 3 titik vertikal (`⋮`).

### Detail Komponen 3: Micro-Climate Dot-Matrix Card (Layar Kanan Bawah Referensi)
* **Container:** Kartu kaca gelap (`border-radius: 28px`) di bawah layar saat mode **Skala & Iklim** dipilih.
* **Angka Utama Kiri Atas:** Menampilkan **`99%`** (Kelembapan Udara Live dari Open-Meteo `currentHumidity`) atau **`Kabut & Percikan`** di sebelah label cuaca.
* **Visualisasi Gelombang Titik (*Droplet Dot-Matrix*):**
  * Susunan `11 kolom × 4 baris` lingkaran kecil dengan ukuran bervariasi (`6px` – `16px`).
  * Titik-titik berwarna **Hijau Pakis `#8EEB65`**, **Toska Air `#2EC4B6`**, dan **Putih Kabut `#FFFFFF`** yang menyala proporsional sesuai kelembapan & intensitas efek air (`fxScale`).
* **Baris Kontrol Bawah:**
  * Tombol bulat kiri **`−`** (`Fern Lime #8EEB65`, `48×48 dp`) → mengurangi ketebalan kabut/percikan (`fxScale - 0.2`).
  * Label tengah: **`Intensitas Kabut & Air (1.6x)`** / **`Humidity 99%`**.
  * Tombol bulat kanan **`+`** (`Fern Lime #8EEB65`, `48×48 dp`) → menambah ketebalan kabut/percikan (`fxScale + 0.2`).

---

## 5. Rencana Implementasi ke Unity (`CurugNatureGlassUI`)

Seluruh desain di atas dapat langsung diimplementasikan di Unity tanpa membutuhkan aset gambar berat dari luar (menggunakan *procedural anti-aliased rounded SDF/textures* atau Unity UI Canvas yang dibangkitkan otomatis oleh script Editor):
1. **Zero Asset Bloat:** Tekstur kartu sudut membulat (`28px`), kapsul *pill*, lingkaran ikon, garis *reticle viewfinder*, dan titik *dot-matrix* dibangkitkan secara prosedural saat inisialisasi (`Awake`/`EnsureStyles`) dengan *bilinear smoothing* (< 150 KB RAM).
2. **Tetap Aktif di Release Build maupun Development Build:** Berbeda dengan `CurugWeatherDebugPanel` lama yang hanya berupa kotak `OnGUI` standar, UI **Biophilic Curug Glass** ini layak tampil penuh untuk pengguna akhir, penguji sidang, maupun pameran!
