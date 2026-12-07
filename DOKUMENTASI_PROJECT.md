# Dokumentasi Proyek Aplikasi AR Curug Cipendok

Dokumen ini disusun sebagai panduan serah-terima lengkap untuk pemilik proyek **Curug Cipendok AR**. Isinya menjelaskan perjalanan pengerjaan dari file animasi dan model 3D mentah hingga menjadi aplikasi Android siap pasang (`.apk`), cara menggunakan dan mendemokan seluruh fiturnya di HP, serta panduan teknis jika suatu saat aplikasi ingin dikembangkan atau di-build ulang.

---

## 1. Identitas & Ringkasan Proyek

| Komponen | Keterangan |
| :--- | :--- |
| **Nama Aplikasi** | Curug Cipendok AR |
| **Application ID / Package** | `com.curugcipendok.app` |
| **Versi Aplikasi** | `1.0` (`versionCode = 1`) |
| **Platform Target** | Android 8.0+ (`minSdk = 26`, `targetSdk = 37`, arsitektur `arm64-v8a`) |
| **Jenis Teknologi AR** | **Markerless AR** (tanpa perlu cetak gambar/kartu marker), didukung Google ARCore dengan kamera fallback otomatis (`WebCamTexture`) untuk HP non-ARCore, plus **Mode Diorama 3D** (tanpa kamera) |
| **APK Final Siap Instal** | `app/build/outputs/apk/release/app-release.apk` (`74,93 MB`, sudah ditandatangani & terverifikasi `apksigner`) |
| **Koordinat Lokasi Real-Time** | `-7.3486, 109.1367` (Curug Cipendok, Banyumas, lereng Gunung Slamet) |
| **Sumber Data Cuaca Live** | **Open-Meteo API** (gratis tanpa API key) + sinkronisasi jam **WIB (UTC+7)** |

### Ruang Lingkup Pekerjaan yang Telah Diselesaikan
1. **Pengolahan Aset 3D & Animasi Sumber:** Mengoptimalkan model Blender/GLB mentah agar ringan dijalankan real-time di perangkat mobile Android, sekaligus menerjemahkan tampilan video animasi 3 cuaca (`Cerah`, `Gerimis`, `Badai`) ke sistem partikel, shader, pencahayaan, dan audio interaktif di Unity 6.
2. **Pengembangan Modul 3D & AR (Unity 6 UaaL):** Membangun sistem penempatan AR Markerless, kamera fallback untuk HP yang belum mendukung ARCore, simulasi cuaca & 4 periode waktu WIB, kontrol gestur 3D/AR lengkap, dan ekspor menjadi library Android (`unityLibrary`).
3. **Pengembangan Antarmuka & Kontrol Android (Kotlin + Jetpack Compose):** Membuat seluruh halaman aplikasi native yang bersih di atas layar Unity, mendeteksi koneksi internet real-time, mengelola izin kamera, dan menjaga agar suara air terjun otomatis berhenti saat pengguna keluar ke halaman menu atau menutup layar.
4. **Desain Identitas Logo & Build APK Final:** Merancang logo vektor `1:1` versi **Line** di Figma lalu memasangnya sebagai Android Adaptive Icon, menjalankan seluruh unit test, dan mengemas file `app-release.apk` yang ringan serta siap instal.

---

## 2. Panduan Pemakaian Aplikasi (Untuk Pemilik Proyek & Demo/Penilaian)

Bagian ini dapat langsung dipakai sebagai acuan instalasi, pengoperasian harian, maupun demo penilaian aplikasi.

### A. Cara Instalasi di HP Android
1. Salin file **`app/build/outputs/apk/release/app-release.apk`** ke HP Android Anda (minimal Android 8.0, 64-bit `arm64-v8a`).
2. **Penting:** Jika di HP masih terpasang APK uji coba lama, **uninstall terlebih dahulu** agar tidak terjadi konflik tanda tangan digital (*signature*) atau cache sistem.
3. Buka file APK dari File Manager, aktifkan izin **"Instal dari sumber tidak dikenal"** jika diminta sistem, lalu lanjutkan hingga selesai.
4. Buka aplikasi **Curug Cipendok AR** dan setujui izin **Kamera** agar Mode Kamera AR dapat berjalan. Jika izin kamera belum diberikan atau Anda berada di ruangan gelap, **Mode Diorama 3D** tetap bisa dibuka dan digunakan penuh tanpa kamera.

### B. Peta Layar & Tab Utama Aplikasi

Aplikasi memiliki **4 tab navigasi utama** di dock bawah Beranda dan **9 layar (`CurugScreen`)** yang saling terhubung:

| Layar / Tab | Kode Internal | Fungsi Utama untuk Pengguna |
| :--- | :--- | :--- |
| **Beranda** (Tab 1) | `Home` / `HomeTab.Beranda` | Ringkasan destinasi Curug Cipendok, kartu **Cuaca Satelit** dan kartu **Ekosistem Hutan** yang bisa dibuka-tutup, serta tombol pintas menuju Detail Curug, Mode Diorama 3D, dan Kamera AR Live. |
| **Detail Curug** | `WaterfallDetail` | Informasi profil air terjun (`92 m`, koordinat Banyumas), narasi ekosistem lereng Gunung Slamet, dan tombol masuk ke Diorama 3D atau Kamera AR Live. |
| **Kamera AR** (Tab 2) | `ARCamera` & `ARScanning` | Menampilkan miniatur 3D Curug Cipendok langsung di atas feed kamera nyata. Mendukung deteksi bidang lantai/meja via Google ARCore, atau otomatis beralih ke kamera belakang HP (`WebCamTexture`) jika perangkat belum mendukung ARCore (seperti perangkat uji TECNO KJ6). |
| **Mode Diorama 3D** | `Diorama3D` | Mode inspeksi 3D murni dengan latar putih bersih (`Color.white`) tanpa kamera dan tanpa reticle pemindai. Mendukung **Free Rotation** 360 derajat ke segala arah (horizontal & vertikal) untuk melihat detail tebing, aliran air, dan pakis. |
| **Atmosfer & Simulasi Malam** (Tab 3) | `NightSimulation` | Kontrol interaktif untuk mencoba simulasi 3 kondisi cuaca (**Cerah**, **Gerimis**, **Badai** lengkap dengan efek kilat petir saat malam) dan 4 waktu WIB (**Pagi**, **Siang**, **Sore**, **Malam**), dilengkapi tombol **"Kembali ke Auto Satelit + WIB"** dan tombol lipat panel (**ChevronDown** / **"Tampilkan Kontrol"**). |
| **Skala & Iklim Mikro** (Tab 4) | `ScaleMicroclimate` | Portal pratinjau 3D terpusat dengan **Penggaris Skala Vertikal** untuk mengubah ukuran miniatur dari `0.15 M` hingga `2.4 M` (preset cepat `0.3 M`, `0.6 M`, `1.2 M`, `2.4 M`) serta pengatur intensitas efek kabut dan kelembapan mikro (`fxScale 0.4x` sampai `3.0x`). |
| **Sinkronisasi Satelit** | `SatelliteSync` | Layar indikator proses pengambilan data cuaca terbaru dari satelit Open-Meteo, dilengkapi tombol kembali (`<`) di kiri atas. |
| **Mode Offline / Cache** | `OfflineCache` | Muncul **otomatis satu kali** ketika koneksi internet HP terputus saat menggunakan aplikasi. Pengguna tetap dapat memilih **"Lanjut Mode Manual"** atau kembali ke Beranda via tombol `<`, dan saat internet tersambung kembali aplikasi otomatis memperbarui data cuaca live. |

### C. Panduan 3 Fungsi Interaksi Wajib AR (Sesuai Kriteria Kominfo)

Seluruh layar 3D/AR (`Diorama3D`, `ARCamera`, `NightSimulation`, dan portal pratinjau `ScaleMicroclimate`) mendukung 3 fungsi wajib interaksi objek AR:

1. **Rotasi 360 Derajat:**
   - **Cara:** Geser **1 jari** di layar (saat pill gestur berada di mode **`Putar`**) atau putar/geser **2 jari** secara bersamaan (*twist* / *drag*).
   - **Perbedaan Mode:** Di **Mode Diorama 3D**, Anda dapat memutar bebas ke kanan-kiri maupun atas-bawah (**Free Rotation**). Di **Mode Kamera AR**, rotasi bekerja horizontal 360 derajat (**Orbit**) agar posisi dasar miniatur curug tetap menempel rata di bidang meja atau lantai.
2. **Zoom In & Zoom Out (Perbesar / Perkecil):**
   - **Cara:** Cubit atau renggangkan **2 jari** (*pinch*) langsung di layar 3D/AR, atau geser **penggaris skala vertikal** di layar `Skala` (`0.15 M` sampai `2.4 M`).
   - **Perilaku Cerdas:** Titik tengah objek dijaga otomatis tetap berada di pusat layar saat di-zoom sehingga miniatur tidak ikut melorot turun ketika diperkecil.
3. **Geser Posisi / Pan ke Segala Arah Layar (Kanan, Kiri, Atas, Bawah):**
   - **Cara 1 (Langsung 2 Jari):** Geser **2 jari bersamaan** ke kanan, kiri, atas, atau bawah kapan saja. Gestur ini bekerja beriringan dengan pinch zoom dan twist rotasi.
   - **Cara 2 (1 Jari lewat Mode `Geser`):** Ketuk tombol pill **`Putar | Geser`** di layar 3D/AR lalu pilih **`Geser`**, kemudian geser objek dengan **1 jari** ke seluruh arah layar.
   - **Reset Cepat:** Gunakan tombol **Reset** pada kontrol layar untuk mengembalikan posisi ke tengah layar dan rotasi ke sudut awal seketika.

### D. Fitur Pendukung Penting Lainnya
- **Cuaca Real-Time & Waktu WIB Otomatis:** Data suhu, kelembapan, curah hujan (`mm/jam`), dan kecepatan angin ditarik otomatis dari **Open-Meteo API** setiap 15 menit dan disimpan di cache lokal hingga 3 jam. Waktu harian juga mengikuti jam WIB lokal perangkat (`Pagi 05:30 - 09:30`, `Siang 09:30 - 15:30`, `Sore 15:30 - 18:00`, `Malam 18:00 - 05:30`).
- **Audio Alam 5 Layer & Auto-Stop:** Suara aliran air terjun, hutan siang, jangkrik malam, rintik hujan, dan petir berpadu dinamis sesuai cuaca/waktu yang dipilih. Suara dapat dimute lewat ikon speaker, dan otomatis dihentikan (`AudioListener.pause = true`) ketika Anda keluar ke `Beranda`, `Detail`, layar sistem, atau berpindah ke aplikasi lain.
- **Tangkap Foto AR:** Tombol kamera pada Mode Kamera AR menyimpan hasil foto langsung ke galeri HP dengan notifikasi toast konfirmasi.

---

## 3. Alur Produksi: Dari Aset 3D & Animasi hingga Aplikasi Jadi

Secara keseluruhan, proyek ini dibangun melalui pipa produksi 4 tahap:

```mermaid
flowchart LR
    A["1. Aset 3D & Video Animasi (Blender & MP4)"] --> B["2. Optimasi & Simulasi Unity 6 (Mesh, Shader, Cuaca, Audio, AR)"]
    B --> C["3. Ekspor UaaL ke Android (UnityExport/unityLibrary 42 MB)"]
    D["Desain UI & Logo Line 1:1 (Figma curug cipendok)"] --> E["4. Aplikasi Hybrid Android (Kotlin Jetpack Compose + Bridge)"]
    C --> E
    E --> F["APK Final Siap Pasang (app-release.apk · 74,93 MB)"]
```

### Tahap 1: Aset 3D & Video Animasi Sumber (`curug cipendok/`)
- **Model 3D Sumber:** File desain Blender (`curug.blend` dan `curug baked.blend` @ `566,14 MB`) serta file ekspor `curug baked.glb` (`827,63 MB`, sekitar `5,22 juta` triangle yang memuat tebing, aliran air, pohon pinus, pakis, dan rumput).
- **Video Animasi Referensi:** Render animasi 3 skenario cuaca (`curug cerah.mp4`, `curug gerimis.mp4`, `curug badai.mp4` beserta salinannya) yang menjadi patokan visual, atmosfer kabut, derasnya aliran air, dan intensitas hujan saat direalisasikan secara real-time di dalam engine AR.

### Tahap 2: Pengolahan 3D, Shader & Animasi Real-Time di Unity 6 (`CurugCipendok/`)
Agar model 3D berukuran `827,63 MB` tersebut dapat berjalan lancar `60 fps` di HP Android (bukan sekadar video pre-rendered), dilakukan beberapa tahap rekayasa real-time di Unity `6000.3.28f1`:
1. **Optimasi Mesh & Tekstur Mobile (`CurugMobileMeshOptimizer.cs` & `CurugTextureSetup.cs`):**
   - File asli `curug baked.glb` **tidak diubah sama sekali** (tetap aman sebagai arsip master).
   - Script editor otomatis membentuk salinan mesh vegetasi ringan di `Assets/Meshes/` (`CurugFerns_Mobile.asset`, `CurugGrass_Mobile.asset`, dan `CurugPine_Mobile.asset`) yang memangkas kepadatan polygon ekstrem dari sekitar `5,22 juta` triangle menjadi sekitar `300 ribu - 339 ribu` triangle (**hemat sekitar 94% beban GPU**), dipadukan kompresi tekstur **ASTC 6x6** dan `Universal Render Pipeline` (`Mobile_RPAsset`, MSAA dimatikan agar render kamera AR & transparansi stabil).
2. **Animasi Air, Angin & Cuaca Real-Time (`Shaders/` & `Scripts/`):**
   - **Shader Kustom:** `CurugWaterSurface.shader` (animasi aliran air terjun, sungai, dan riak kolam), `CurugVegetationSway.shader` (ayunan angin pada pakis/daun/rumput), `CurugNaturalRock.shader`, dan `CurugNaturalTerrain.shader`.
   - **Sistem Dinamis C#:** `ProceduralWaterMotion.cs`, `WaterFlow.cs`, `CurugWaterFX.cs`, `CurugSplashMistSystem.cs` (percikan dan kabut kolam yang responsif terhadap `fxScale`), `CurugRainSystem.cs` (partikel hujan), `CurugValleyFog.cs` (kabut lembah menyeluruh), `CurugSurfaceWetness.cs` (efek tebing/batu mengkilap basah saat hujan), `CurugWindController.cs`, `CurugWeatherVisuals.cs` (transisi halus `Cerah` / `Gerimis` / `Badai` + kilat petir saat badai malam), dan `CurugTimeOfDay.cs` (4 profil arah cahaya matahari/bulan, Trilight Ambient GI, serta warna air untuk Pagi, Siang, Sore, dan Malam).
   - **Audio 5 Layer (`Assets/Audio/`):** `SFX_Curug_Waterfall_Loop.wav`, `SFX_Curug_ForestAmbience_Loop.wav`, `SFX_Curug_NightAmbience_Loop.wav`, `SFX_Curug_Rain_Loop.wav`, dan `SFX_Curug_Thunder_OneShot.wav`.
3. **Ekspor UaaL Ramping (`CurugUaaLExporter.cs`):**
   - Saat mengekspor `SampleScene.unity` ke proyek Android (`UnityExport/unityLibrary`), root object GLB mentah nonaktif berukuran `827 MB` dibersihkan dari scene build dan dikompresi dengan `Lz4HC`, sehingga seluruh data asset 3D Unity menyusut drastis menjadi **`42,01 MB`** (`10` file, tanpa file pecahan `.split*`), hanya membundel `CurugCipendok_AR.prefab` yang sudah teroptimasi.

### Tahap 3: Arsitektur Hybrid Android + Unity as a Library (UaaL)
Aplikasi memakai pendekatan **2 lapis** di dalam satu `MainActivity` (turunan `UnityPlayerGameActivity`):
- **Lapisan Bawah (Surface 3D & Kamera):** Runtime Unity (`unityLibrary`) merender latar putih (Diorama 3D), kamera ARCore atau kamera `WebCamTexture` (Kamera AR), serta seluruh objek 3D Curug Cipendok.
- **Lapisan Atas (`Z = 100f` Overlay UI):** Seluruh tombol, kartu informasi, penggaris skala, toast, navigasi, dan kontrol gestur dibangun dengan **Jetpack Compose** (`CurugAppRoot`), dipisahkan ke arsitektur state immutable `CurugUiState` dan `CurugStateController` yang bebas ketergantungan UI sehingga dapat diuji via JVM unit test.

#### Jembatan Komunikasi Dua Arah (Android <-> Unity)
- **Android ke Unity (`UnityBridgeController.kt` -> GameObject `CurugNativeBridge` di `CurugNativeBridge.cs`):**
  - *Cuaca & Waktu:* `SetWeather`, `SetTimeOfDay`, `ResumeAutoWeatherAndTime`, `RefreshWeatherNow`
  - *Skala & Mikro-Iklim:* `SetScaleMeters`, `SetFxScale`
  - *Gestur & Kamera 3D/AR:* `OrbitByDegrees`, `FreeRotate`, `ResetOrbit`, `PanByViewportDelta`, `SetGestureMode`, `SetViewMode`, `SetViewportCenter`, `PlaceAtCenterOrFallback`, `SetPlacementLocked`, `ResetARPlacement`
  - *Audio, Lifecycle & Snapshot:* `SetAudioMuted`, `ToggleAudioMute`, `SetInputEnabled`, `SetSceneActive`, `CaptureSnapshot`, `NotifyCameraPermissionGranted`, `RequestStateSnapshot`
- **Unity ke Android (`CurugNativeBridge.cs` -> `UnityBridgeReceiver.kt` -> `CurugStateController.kt`):**
  - Unity mengirim JSON `NativeStateSnapshot` (status AR, jumlah bidang terdeteksi, skala, sudut rotasi, suhu, kelembapan, curah hujan, angin, periode waktu WIB, status audio, usia cache, dan pesan error) serta event hasil tangkapan foto `NativeCaptureResult`.

### Tahap 4: Desain UI & Identitas Logo (Figma -> Android)
- **Sistem Desain *Biophilic Nature*:** Dibangun dengan palet warna konsisten di [Color.kt](file:///D:/joki/curug%20cipendok-20261107T160458Z-1-001/app/src/main/java/com/curugcipendok/app/ui/theme/Color.kt):
  - Latar & Permukaan Utama: `BasaltForest` (`#16201A`), `BasaltCard` (`#223229`), `HighlandMist` (`#F3F5F2`), `PureCloud` (`#FFFFFF`)
  - Teks & Aksen: `InkPrimary` (`#141D18`), `FernLime` (`#8EEB65`), `CurugTealLight` (`#0F766E`), `CurugTealDark` (`#4FD1C5`)
  - Tipografi: **DM Sans** dan **IBM Plex Mono**.
- **Logo Aplikasi `1:1` (Figma -> Adaptive Icon Android):**
  - Desain logo **Line `1:1`** dibuat di file Figma `curug cipendok` (Section `04 · App Logo System (1:1 · Line & Fill)`), memadukan siluet tetes air dan lengkung tebing basalt membentuk huruf **C** dengan aliran terjun konsentris (`#F3F5F2`) serta aksen daun pakis Gunung Slamet (`#8EEB65`) di atas bidang dasar `#16201A`.
  - Dipasang penuh ke resource Android sebagai vektor Adaptive Icon (`ic_launcher_foreground.xml`, `ic_launcher_background.xml`, `ic_launcher_monochrome.xml` untuk Android 13+) serta 10 ikon raster PNG `mdpi` sampai `xxxhdpi`.

---

## 4. Struktur Folder & Inventaris File Proyek

### A. Peta Direktori Root Proyek

| Folder / File | Kegunaan | Ikut ke APK? |
| :--- | :--- | :--- |
| **`app/`** | Proyek aplikasi Android (Kotlin + Jetpack Compose), ikon launcher, resource gambar/teks, unit test JVM, dan hasil build APK di `app/build/outputs/apk/`. | **Ya** (inti aplikasi UI & shell) |
| **`CurugCipendok/`** | Proyek sumber **Unity 6 (`6000.3.28f1`)** berisi scene, prefab, script C#, shader, material, mesh teroptimasi, dan audio. | **Tidak langsung** (harus diekspor dulu ke `UnityExport/`) |
| **`UnityExport/`** | Hasil ekspor `unityLibrary` & `xrmanifest.androidlib` dari Unity yang dihubungkan ke Gradle melalui `settings.gradle.kts`. | **Ya** (dibundel Gradle ke dalam APK) |
| **`curug cipendok/`** | Arsip mentah aset 3D Blender (`.blend`, `.glb` `827,63 MB`) dan video animasi cuaca (`.mp4`). | **Tidak** (khusus arsip produksi/desain) |
| **`Backup_CurugCipendok_PreSetup/`** | Salinan cadangan proyek sebelum proses setup otomatis awal dilakukan. | **Tidak** |
| **`RENCANA_PERUBAHAN.md`** | Catatan histori teknis rincian perbaikan tiap fase (Part A-D & pengujian perangkat TECNO KJ6). | **Tidak** |
| **`Fitur Aplikasi AR Curug Cipendok - Google Gemini.pdf`** | Dokumen acuan spesifikasi fitur awal proyek. | **Tidak** |
| **`DOKUMENTASI_PROJECT.md`** | Dokumen serah-terima lengkap proyek ini. | **Tidak** |
| **`DRAF_SKRIPSI_BAB_4_DAN_5.md`** | Draf bahan penulisan Bab IV (Hasil & Pembahasan) dan Bab V (Penutup) skripsi. | **Tidak** |

### B. Ringkasan Modul Utama di Android (`app/src/main/java/com/curugcipendok/app/`)
- **`MainActivity.kt`:** Titik masuk aplikasi (`UnityPlayerGameActivity`), menanamkan `ComposeView` di lapisan atas, memantau izin kamera, lifecycle `onStart`/`onStop`/`onPause`/`onResume`, tombol Back Android, serta `ConnectivityManager.NetworkCallback` untuk deteksi putus internet real-time.
- **`bridge/` (`UnityBridgeController.kt`, `UnityBridgeModels.kt`, `UnityBridgeReceiver.kt`):** Kontrak pesan Kotlin <-> Unity, model enum `WeatherState`, `TimeOfDayPeriod`, `ARHealthStatus`, `WeatherSyncState`, parser JSON tanpa library eksternal (`UnityJsonParser`), dan utilitas matematika skala (`ScaleMath`).
- **`state/` (`CurugUiState.kt`, `CurugStateController.kt`):** Pengelola state layar immutable, back stack navigasi 9 layar, handler gestur & skala, serta sinkronisasi status online/offline dan Unity lifecycle.
- **`ui/` (`CurugAppRoot.kt`, `screens/`, `components/`, `theme/`, `preview/`):** Seluruh tampilan layar Compose, komponen dock melayang (`FloatingNavDock`), penggaris skala, toggle pill `Putar | Geser`, ikon vektor kustom (`CurugIcons.kt`), dan tema warna/tipografi.

### C. Ringkasan Menu Otomasi Editor Unity (`Tools > Curug AR`)
Proyek Unity dilengkapi script editor di `CurugCipendok/Assets/Editor/` agar konfigurasi ulang tidak perlu dilakukan manual satu per satu:
- `1. Setup Import Tekstur` & `1b. Optimasi Mesh Mobile (Decimate Vegetasi)`
- `2` / `3` / `4` / `5`..`5e`: Setup material air, material lingkungan, URP mobile AR, perakitan `CurugCipendok_AR.prefab`, 5 layer audio, efek badai/kabut, shading/shadow, dan sinkronisasi waktu WIB + Open-Meteo.
- `11. Prepare Scene & Settings for UaaL` & `12. Prepare & Export UaaL (unityLibrary)`: Menyiapkan shader ARCore, bridge, serta mengekspor folder `UnityExport/` siap pakai untuk Gradle Android.

---

## 5. Panduan Teknis: Tooling & Cara Build Ulang (Developer Lanjutan)

### A. Spesifikasi Versi Software & SDK
- **Unity Editor:** `6000.3.28f1` (modul Android Build Support, IL2CPP, Android NDK `27.2.12479018`)
- **Paket Unity Inti:** `com.unity.render-pipelines.universal` `17.3.0`, `com.unity.xr.arfoundation` `6.7.1`, `com.unity.xr.arcore` `6.7.1`, `com.unity.cloud.gltfast` `6.21.0`, `com.unity.inputsystem` `1.20.1`
- **Android Build Stack:** Android Gradle Plugin (AGP) `9.5.2`, Kotlin `2.2.10`, Jetpack Compose BOM `2026.02.01`, Java `17`

### B. Skenario 1: Hanya Mengubah UI / Logika Kotlin Android (Tanpa Mengubah 3D/Unity)
1. Ubah file sumber di dalam folder `app/`.
2. **Hapus APK lama terlebih dahulu** di `app/build/outputs/apk/release/` (atau `debug/`) agar AGP `zipflinger` tidak meninggalkan padding kosong yang membuat ukuran APK membengkak.
3. Buka terminal PowerShell di direktori root proyek, lalu jalankan:
   ```powershell
   .\gradlew.bat :app:testDebugUnitTest :app:assembleRelease
   ```
4. **Catatan penting:** Hindari menjalankan `.\gradlew.bat clean` kecuali memang diperlukan, karena perintah `clean` akan menghapus cache kompilasi native IL2CPP pada `:unityLibrary` sehingga build berikutnya memakan waktu jauh lebih lama.

### C. Skenario 2: Mengubah Model 3D, Animasi, Shader, Cuaca, atau Script C# Unity
1. Buka folder `CurugCipendok/` menggunakan Unity Editor **`6000.3.28f1`**.
2. Lakukan perubahan pada `Assets/Scenes/SampleScene.unity`, `Assets/Prefabs/CurugCipendok_AR.prefab`, atau script di `Assets/Scripts/`.
3. Pastikan modul **Build Profiles / Android** aktif, lalu jalankan menu:
   **`Tools > Curug AR > 12. Prepare & Export UaaL (unityLibrary)`** untuk memperbarui folder `UnityExport/`.
4. Setelah ekspor selesai (`Succeeded`), jalankan langkah pada **Skenario 1** di atas untuk mengemas ulang `app-release.apk`.

### D. Catatan Konfigurasi Penting yang Wajib Diketahui
1. **R8 Optimization Dinonaktifkan (`optimization { enable = false }` di `app/build.gradle.kts`):**
   - Sengaja dinonaktifkan karena R8 & resource shrinker pada AGP 9 menghapus resource Unity yang diakses dinamis (`game_view_content_description`, `staticSplashScreenBackgroundColor`) serta meng-obfuscate `kotlinx.coroutines.android.AndroidDispatcherFactory` yang memicu force close saat aplikasi dibuka. Jangan menyalakan kembali opsi ini tanpa menyertakan rule `-keep` lengkap dan menguji APK release langsung di perangkat.
2. **Signing APK & Publikasi ke Google Play Store:**
   - Saat ini `buildTypes.release` menggunakan `signingConfigs.getByName("debug")` supaya `app-release.apk` bisa langsung diinstal untuk pengujian, demo, dan serah-terima.
   - Jika suatu saat aplikasi akan diunggah ke **Google Play Store**, buat keystore `.jks` pribadi Anda (`keytool`), arahkan `signingConfig` release ke keystore tersebut (atau lewat `local.properties`/environment variable agar password aman), lalu bangun format `.aab` (`:app:bundleRelease`). Simpan file keystore baik-baik dan jangan pernah meng-commit password ke repositori Git.
3. **Konfigurasi Sumber Data Cuaca (`WeatherManager.cs`):**
   - Secara default aplikasi memakai **Open-Meteo API** (`useOpenMeteoWhenNoApiKey = true`) sehingga bekerja langsung tanpa biaya atau kunci API. Jika ingin mengganti ke akun **OpenWeatherMap**, isi kolom `apiKey` pada komponen `WeatherManager` di `SampleScene.unity`, lalu ekspor ulang UaaL dan rebuild APK.

---

## 6. Status Verifikasi Kualitas & Pemecahan Masalah (FAQ)

### A. Ringkasan Hasil Pengujian & Build Terakhir
- **Unity EditMode Tests (`Assembly-CSharp-Editor`):** **98/98 test lulus** (`0` gagal).
- **Android JVM Unit Tests (`:app:testDebugUnitTest`):** **19/19 test lulus** (`CurugStateControllerTest` 13 test, `UnityBridgeModelsTest` 5 test, `ExampleUnitTest` 1 test).
- **Build APK Release (`app/build/outputs/apk/release/app-release.apk`):**
  - Ukuran total bersih: **`74,93 MB`** (sudah termasuk R8 dimatikan dengan aman dan tanpa dependensi `material-icons-extended` yang tidak terpakai).
  - Rincian isi APK terkompresi: native libraries `lib/*.so` (`32,76 MB`), aset 3D Unity `assets/bin/Data/*` (`32,31 MB`, 10 file utuh), bytecode `classes*.dex` (`8,03 MB`, 2 file dex), UI & ikon Line `res/*` (`0,99 MB`), lain-lain (`0,77 MB`).
  - Verifikasi tanda tangan digital (`apksigner verify`): **LULUS (`EXITCODE=0`)**.
  - Layanan `META-INF/services/kotlinx.coroutines.*`: utuh tanpa obfuscation sehingga bebas dari bug startup force close.

### B. Pemecahan Masalah Umum (Troubleshooting / FAQ)

| Masalah yang Ditemui | Penyebab Utama | Solusi Cepat |
| :--- | :--- | :--- |
| **Muncul pesan perangkat belum mendukung ARCore / Play Services for AR** | Chipset atau tipe HP belum tersertifikasi ARCore oleh Google. | Aplikasi sudah menangani kondisi ini secara otomatis: **Mode Kamera AR** akan memakai kamera belakang HP (`WebCamTexture`), atau gunakan **Mode Diorama 3D** untuk melihat 3D tanpa kamera. |
| **Gagal instal APK (*App not installed*)** | Ada APK versi lama dengan signature berbeda, atau HP menggunakan OS di bawah Android 8.0 / non-64-bit. | Uninstall aplikasi Curug Cipendok AR yang lama terlebih dahulu, lalu instal ulang `app-release.apk`. Pastikan perangkat berjalan di Android 8.0+ (`arm64-v8a`). |
| **Kamera AR tampil hitam atau blank** | Izin akses Kamera belum disetujui pengguna. | Buka **Pengaturan HP > Aplikasi > Curug Cipendok AR > Izin**, aktifkan **Kamera**, lalu buka kembali **Mode Kamera AR**. |
| **Layar Mode Offline / Cache muncul terus** | Koneksi internet HP mati atau tidak tervalidasi akses internet. | Jika sedang demo offline tanpa internet, ketuk tombol **"Lanjut Mode Manual"**. Untuk cuaca live, nyalakan Wi-Fi/Data Seluler agar aplikasi otomatis sinkron ulang dengan Open-Meteo. |
| **Suara air terjun tidak terdengar** | Pengguna masih di Beranda, tombol Mute aktif, atau volume media HP kecil. | Suara 5 layer memang otomatis dimatikan saat berada di Beranda/Detail dan langsung aktif ketika masuk ke **Diorama 3D / Kamera AR / Atmosfer / Skala**. Pastikan ikon speaker tidak dalam status mute dan naikkan volume media HP. |
| **Objek 3D hilang ke samping atau ukuran terlalu besar/kecil** | Objek habis digeser (`Geser`) atau di-zoom (`0.15 M - 2.4 M`) keluar batas pandang nyaman. | Tekan tombol **Reset** pada layar 3D/AR agar posisi miniatur langsung kembali ke tengah layar dengan sudut rotasi awal. |
