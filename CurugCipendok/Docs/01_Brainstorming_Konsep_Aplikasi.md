# Brainstorming & Eksplorasi Konsep Aplikasi: Curug Cipendok AR

**Nama Produk (Kandidat):**
1. **Cipendok AR: Living Nature** *(Direkomendasikan — menonjolkan konsep diorama alam yang "hidup" secara real-time)*
2. **Curug Cipendok Digital Twin** *(Cocok untuk konteks akademis / skripsi / penelitian geowisata)*
3. **Natura Cipendok 360°** *(Menonjolkan eksplorasi 360° dan estetika biophilic)*

**Lokasi Referensi Dunia Nyata:**
* **Objek Wisata:** Curug Cipendok (Tinggi jatuhan air ±92 meter)
* **Kawasan:** Desa Karangtengah, Kec. Cilongok, Kab. Banyumas, Jawa Tengah (Lereng Barat Daya Gunung Slamet)
* **Koordinat GPS Satelit:** `-7.3486, 109.1367` (Zona Waktu: `Asia/Jakarta` / WIB `UTC+7`)

---

## 1. Visi Produk & Value Proposition

Kebanyakan aplikasi AR wisata hanya menampilkan objek 3D statis yang tampak kaku, tanpa pencahayaan realistis, dan terputus dari kondisi alam aslinya. **Curug Cipendok AR** dirancang sebagai **"Living Miniature Digital Twin"** — sebuah diorama 3D hiper-realistis seukuran meja (`0,6 meter`) yang **bernapas mengikuti kondisi cuaca satelit dan waktu nyata (WIB) di lokasi Curug Cipendok saat ini juga**.

### Tiga Pilar Utama Pengalaman (Core Experience Pillars)

```mermaid
flowchart TD
    root["Curug Cipendok AR\n(Living Miniature Digital Twin)"]
    p1["1. Real-Time Nature Sync\n(Cuaca Satelit + Waktu WIB)"]
    p2["2. Tactile 360° Tabletop AR\n(Pinch Zoom, Twist, Walk-Around)"]
    p3["3. Multi-Sensory & Biophilic UI\n(5-Layer Spatial Audio + Nature Glass HUD)"]

    root --> p1
    root --> p2
    root --> p3

    p1 --> p1a["Open-Meteo / OWM Live\n(Cerah, Gerimis, Badai)"]
    p1 --> p1b["Siklus Jam WIB (UTC+7)\n(Pagi, Siang, Sore, Malam)"]
    p2 --> p2a["Skala Meja Presisi 0.6 M\n(Pinch 0.15 M - 2.40 M)"]
    p2 --> p2b["Optimasi Mobile 339k Tris\n(Smooth 30-60 FPS di HP)"]
    p3 --> p3a["5 Lapisan Suara Alam\n(Air Terjun, Hujan, Guntur, Burung, Jangkrik)"]
    p3 --> p3b["UI Biophilic Frosted Glass\n(Aksen Fern Lime & Curug Tosca)"]
```

---

## 2. Pemetaan Pengguna (User Personas)

| Persona | Kebutuhan Utama | Bagaimana Aplikasi Menjawab |
|---|---|---|
| **1. Wisatawan & Pecinta Alam (Pra-Kunjungan)** | Ingin tahu bentuk medan Curug Cipendok, suasana lembah, serta **apakah sekarang di lokasi sedang cerah, gerimis berkabut, atau hujan badai** sebelum berangkat naik ke lereng Gunung Slamet. | Menampilkan cuaca satelit *live* (`°C`, kelembapan `%`, curah hujan `mm`) dan memvisualisasikannya langsung pada diorama 3D beserta rekomendasi keselamatan kunjungan. |
| **2. Penguji Sidang / Akademisi / Pengunjung Pameran** | Ingin menguji seluruh skenario teknis (perubahan cuaca, perubahan waktu pagi-malam, skala cubit AR, performa FPS) secara cepat di dalam ruangan tanpa harus menunggu hujan turun di dunia nyata. | Menyediakan **Mode Simulasi Interaktif (Demo Controls)** di dalam UI bergaya *Frosted Glass* untuk mengganti `Cerah / Gerimis / Badai` dan `Pagi / Siang / Sore / Malam` dengan 1 sentuhan, plus tombol `Auto Live` untuk kembali ke data satelit. |
| **3. Pelajar & Wisatawan Edukasi (Geowisata)** | Ingin memahami ekosistem hutan hujan pegunungan Banyumas (vegetasi pinus & pakis, struktur tebing basal vulkanik, hidrologi sungai). | Menyediakan kartu informasi ringkas (*Stacked Nature Cards*) dan titik informasi (*Point of Interest*) tentang ketinggian air terjun 92m, keanekaragaman hayati, dan mikro-iklim. |

---

## 3. Brainstorming Fitur: Dari Fondasi Teknis ke Pengalaman Produk Utuh

### A. Fitur Inti yang Sudah Berfungsi (Core Engine — Completed)
1. **Diorama 3D Realistis Teroptimasi Mobile:**
   * Penurunan poligon dari **5,22 juta → 339 ribu triangles (-93,5%)** dan kompresi tekstur ASTC 6x6 (**1,24 GB → 10,58 MB VRAM**).
   * Shader khusus dengan *Analytical Ambient Occlusion* (`Curug/NaturalRock`, `Curug/NaturalTerrain`, `Curug/VegetationSway`, `Curug/WaterSurface`).
2. **Interaksi AR Meja/Lantai 360°:**
   * Deteksi bidang horizontal ARCore, *tap-to-place*, *pinch-to-zoom* (`0,25×–4,0×` dari skala dasar `0,6 M`), *two-finger twist rotation* 360°, serta *walk-around* fisik 360°.
3. **Sinkronisasi Cuaca Satelit Real-Time (Dual-Provider):**
   * Otomatis menarik cuaca koordinat Curug Cipendok (`-7.3486, 109.1367`) dari **Open-Meteo API** (tanpa API key) atau **OpenWeatherMap**, dengan cache offline 3 jam.
   * Transisi mulus untuk partikel hujan satu map penuh, kabut lembah satu map (`CurugValleyFog`), kebasahan batu/tanah (`CurugSurfaceWetness`), goyangan angin pohon/pakis (`CurugWindController`), kilat petir, dan kekeruhan arus air.
4. **Siklus Waktu Real-Time WIB (`UTC+7`):**
   * **Pagi (`05:30–09:30`):** Matahari timur rendah + embun pagi + burung pagi.
   * **Siang (`09:30–15:30`):** Matahari tinggi + air toska cerah.
   * **Sore (`15:30–18:00`):** Sinar keemasan *golden hour* dari barat + bayangan ngarai panjang.
   * **Malam (`18:00–05:30`):** Cahaya bulan biru-perak + adaptasi warna air/kabut malam + suara jangkrik hutan malam.
5. **5-Layer Spatial Nature Audio:**
   * Air terjun 3D spatial, rintik/deras hujan, gema guntur lembah, kicau burung hutan siang, dan jangkrik malam pegunungan.

---

### B. Pengembangan UI & Fitur Produk Baru (Berdasarkan Referensi Gambar Pengguna)

Mengadaptasi referensi desain **"My Plants" (Modern Biophilic Glass UI)** ke dalam konteks **Curug Cipendok AR**:

1. **Layar Beranda / Ringkasan Ekosistem (*Stacked Nature Cards* — Inspirasi Layar Kiri Referensi):**
   * Mengganti konsep *"My Plants / 3 tasks for the day"* menjadi **"Curug Cipendok / Status Ekosistem & Cuaca Hari Ini"**.
   * **3 Kartu Bertumpuk (Stacked Accordion Cards):**
     * **Kartu Atas (Hijau Daun Pakis `#8EEB65`):** *Status Kunjungan & Cuaca Live* (mis. `"Cuaca Lokasi: Gerimis Sejuk • Aman Dikunjungi"`).
     * **Kartu Tengah (Basalt Hutan Gelap `#16211B`):** *Zona Hutan Lindung Gunung Slamet* (elevasi `±700 mdpl`, vegetasi Pinus & Pakis).
     * **Kartu Utama Depan (Putih Kabut `#FFFFFF`):** Menampilkan visual Curug Cipendok dengan 3 metrik utama di kiri bawah: **`92 M` Tinggi Curug | `21.9°C` Suhu Udara | `99%` Kelembapan**, disertai tombol utama **"Buka Kamera AR"**.
2. **Layar Kamera AR & Kontrol Cuaca/Waktu (*Viewfinder + Frosted Glass Sheet* — Inspirasi Layar Tengah Referensi):**
   * **Bingkai Pemindai AR (Viewfinder Reticle):** 4 siku lengkung putih tipis + garis pemindai horizontal hijau-toska di tengah layar saat kamera mencari permukaan meja/lantai. Otomatis menyembunyikan diri setelah diorama curug ditempatkan.
   * **Tombol Melayang Atas:** Tombol bulat kaca buram `<` (Kembali/Tutup HUD) di kiri atas dan tombol bulat hijau daun `✓` / `↻` (Kunci / Reset Posisi AR) di kanan atas.
   * **Kartu Kaca Buram Bawah (*Frosted Glass Bottom Sheet*):**
     * Header: **"Curug Cipendok"** + subjudul `"Banyumas • Lereng G. Slamet"` + tombol ikon bulat `🔊` (Mute/Unmute Audio Alam) atau `Auto` di kanan atas kartu.
     * **Baris Pill 1 (Aksen Hijau Pakis `#8EEB65`):** Ikon cuaca bulat putih di kiri + teks **`Cuaca: Cerah / Gerimis / Badai`** + indikator sumber (`Live Satelit` / `Manual Demo`). Di-tap langsung berpindah cuaca atau membuka 3 pilihan cuaca.
     * **Baris Pill 2 (Kaca Buram Transparan):** Ikon waktu bulat putih (Matahari/Bulan) di kiri + teks **`Waktu: Pagi / Siang / Sore / Malam (WIB)`**. Di-tap langsung mengganti suasana waktu harian.
3. **Panel Skala `0.6 M` & Telemetri Iklim Mikro (*Ruler Slider + Dot-Matrix Card* — Inspirasi Layar Kanan Referensi):**
   * **Penggaris Skala Vertikal (`0.6 M` Ruler):** Di sisi kanan layar AR terdapat indikator skala vertikal (`max 2.4 M` hingga `min 0.15 M`, default tepat di **`0.6 M`** persis seperti gambar referensi!). Saat pengguna mencubit layar (*pinch zoom*) atau menggeser handle penggaris, angka meter dan ukuran diorama curug berubah secara *real-time*.
   * **Kartu Telemetri Kaca Gelap (*Micro-Climate & Mist Matrix Widget*):**
     * Menampilkan angka besar **`99%` Kelembapan / Kabut Lembah** (atau curah hujan `mm/jam`) lengkap dengan grafik titik-titik organik (*droplet dot-matrix* hijau daun & putih) yang kepadatannya berubah mengikuti cuaca (`Cerah` renggang, `Gerimis` sedang, `Badai` rapat).
     * Tombol bulat `-` dan `+` berwarna hijau di bagian bawah kartu untuk mengatur ketebalan kabut/percikan (`fxScale`) atau berpindah mode cuaca secara taktil.
4. **Fitur Tambahan Nilai Plus (Could-Have untuk Sidang/Pameran):**
   * **Mode Foto AR (Snapshot Hide UI):** Tombol kamera kecil untuk menyembunyikan seluruh UI selama 2 detik dan menyimpan foto miniatur Curug Cipendok di atas meja pengguna.
   * **3 Titik Info Interaktif (3D POI Pins):** Pin kecil melayang di atas **(1) Puncak Air Terjun 92m**, **(2) Telaga & Sungai Prukut**, dan **(3) Kanopi Hutan Pinus & Pakis** yang memunculkan fakta singkat saat disentuh.
