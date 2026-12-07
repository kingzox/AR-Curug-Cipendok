# Curug Cipendok AR

Hybrid **Android (Kotlin + Jetpack Compose)** and **Unity 6 (`Unity as a Library` / UaaL)** markerless Augmented Reality application simulating the 92 m Curug Cipendok waterfall (Mount Slamet, Banyumas) with live weather telemetry, procedural water/foliage shaders, and 5-layer spatial ambience.

`Android 8.0+ (minSdk 26 / targetSdk 35)` · `ARM64 (arm64-v8a)` · `Kotlin 2.2.10` · `Compose BOM 2026.02.01` · `Unity 6000.3.28f1` · `URP 17.3.0` · `ARFoundation & ARCore 6.7.1`

---

## Architecture

The app hosts the Unity runtime inside a single `MainActivity` extending `UnityPlayerGameActivity`, with a Jetpack Compose UI overlay mounted on top (`Z = 100f`) and a deterministic state controller isolated from Android `Context` for fast JVM unit testing.

```mermaid
flowchart LR
    A["Compose UI Overlay (CurugAppRoot · Z=100f)"] <--> B["CurugStateController (Immutable StateFlow)"]
    B -->|"UnitySendMessage (22 cmds)"| C["CurugNativeBridge (Unity C#)"]
    C -->|"JSON Snapshot & Capture Events"| D["UnityBridgeReceiver & UnityJsonParser"]
    D --> B
    C --> E["ARPlacementController (ARCore + WebCamTexture Fallback)"]
    C --> F["WeatherManager (Open-Meteo / OWM + 3h Cache)"]
    C --> G["CurugWeatherVisuals & CurugTimeOfDay (URP Shaders + 5-Layer Audio)"]
```

### Engineering Highlights
- **Dual-Mode 3D/AR Pipeline:** Separates **Diorama 3D** (clean white viewport, fixed camera, 6-axis free rotation) from **AR Camera** (ARCore plane detection with automatic `WebCamTexture` rear-camera fallback after 1.5 s on non-ARCore devices such as TECNO KJ6).
- **Full 3D Manipulation:** 360-degree rotation (1-finger drag & 2-finger twist), pinch-to-zoom (`0.15 m - 2.40 m`) with viewport-locked centering (`Camera.ViewportToWorldPoint`), and omni-directional pan (2-finger drag + 1-finger `Putar | Geser` mode toggle).
- **Mobile 3D Asset Optimization:** `CurugMobileMeshOptimizer.cs` decimates source Blender vegetation (~5.22M triangles -> ~300k-339k triangles, ~94% reduction) non-destructively with ASTC 6x6 textures; `CurugUaaLExporter.cs` strips inactive raw GLB instances and applies `Lz4HC`, reducing `assets/bin/Data` from `1,503.92 MB` (`1,470` splits) to `42.01 MB` (`10` files).
- **Network & Lifecycle Resilience:** Real-time `ConnectivityManager.NetworkCallback` triggers offline recovery UX automatically; `SetSceneActive(false)` pauses `AudioListener` and hides the 3D scene on non-3D screens and background transitions.

---

## Repository Structure

```text
.
├── app/                              # Android shell (Kotlin, Jetpack Compose, Adaptive Icons, JVM tests)
│   ├── src/main/java/com/curugcipendok/app/
│   │   ├── MainActivity.kt           # UnityPlayerGameActivity host, ComposeView overlay, NetworkCallback
│   │   ├── bridge/                   # UnityBridgeController, UnityBridgeReceiver, UnityBridgeModels
│   │   ├── state/                    # CurugUiState, CurugStateController (back stack & command dispatch)
│   │   └── ui/                       # CurugAppRoot, screens/, components/, theme/
│   └── src/test/java/                # 19 JVM unit tests (CurugStateControllerTest, UnityBridgeModelsTest)
├── CurugCipendok/                    # Unity 6 (6000.3.28f1) source project
│   └── Assets/
│       ├── Editor/                   # Mesh optimizer, setup automation, UaaL exporter, 98 EditMode tests
│       ├── Scripts/                  # ARPlacementController, CurugNativeBridge, WeatherManager, FX & audio
│       ├── Shaders/                  # Custom URP shaders (WaterSurface, VegetationSway, Rock, Terrain)
│       ├── Prefabs/                  # CurugCipendok_AR.prefab, ARPlaneVisualizer.prefab
│       ├── Audio/                    # 5-layer nature ambience & weather SFX (.wav)
│       └── Scenes/                   # SampleScene.unity, CurugPreview.unity
├── UnityExport/                      # Generated UaaL export (git-ignored; create via Unity step 2 below)
├── docs/                             # PDF deliverables (User Manual, Technical Documentation)
├── gradle/                           # Version catalog (libs.versions.toml) & wrapper
├── build.gradle.kts                  # Root Gradle config (AGP 9.5.2)
└── settings.gradle.kts               # Includes :app, :unityLibrary, :unityLibrary:xrmanifest.androidlib
```

---

## Local Setup & Build

### Prerequisites
- **JDK:** 17
- **Android SDK:** `compileSdk 36`, `minSdk 26`, `targetSdk 35`, NDK `27.2.12479018`
- **Unity (only if modifying 3D/C# assets):** Unity `6000.3.28f1` with Android Build Support (IL2CPP + ARM64)

### 1. Android Build & JVM Tests (`app/` changes only)
Remove stale release APKs before packaging to prevent AGP `zipflinger` incremental padding, and avoid running `gradlew clean` unless intentionally rebuilding IL2CPP native caches:

```powershell
Remove-Item "app\build\outputs\apk\release\*.apk" -Force -ErrorAction SilentlyContinue
.\gradlew.bat :app:testDebugUnitTest :app:assembleRelease
```

### 2. Re-exporting Unity Library (`CurugCipendok/` changes)
1. Open `CurugCipendok/` in Unity `6000.3.28f1`.
2. Run **`Tools > Curug AR > 12. Prepare & Export UaaL (unityLibrary)`** to update `UnityExport/`.
3. Run the Gradle build command in step 1.

> **Build Notes (`app/build.gradle.kts`):**
> - `optimization { enable = false }` is intentionally set on `release` because AGP 9 R8/resource shrinking strips Unity dynamically resolved resources (`game_view_content_description`, `staticSplashScreenBackgroundColor`) and obfuscates `kotlinx.coroutines.android.AndroidDispatcherFactory`.
> - Unused `material-icons-extended` has been removed (custom SVG paths live in `CurugIcons.kt`), keeping the signed release APK at **`74.93 MB`** (`lib/*.so` `32.76 MB`, `assets/bin/Data` `32.31 MB`, `classes*.dex` `8.03 MB`, `res/` `0.99 MB`).
> - Release builds currently sign with `signingConfigs.getByName("debug")` for local testing; swap in a production `.jks` keystore and build `:app:bundleRelease` before Play Store upload.

---

## Weather API Configuration

`CurugCipendok/Assets/Scripts/WeatherManager.cs` targets coordinates `-7.3486, 109.1367` (`Asia/Jakarta`) with a 15-minute poll interval and 3-hour local cache:
- **Default (Keyless):** Queries Open-Meteo (`https://api.open-meteo.com/v1/forecast?...`) with zero API key setup.
- **Optional OpenWeatherMap:** Set `apiKey` on `WeatherManager` in `SampleScene.unity` and re-export UaaL to switch to `api.openweathermap.org/data/2.5/weather`.

---

## Bridge Contract Summary

- **Kotlin -> Unity (`UnityBridgeController` -> `CurugNativeBridge`):** `SetWeather`, `SetTimeOfDay`, `ResumeAutoWeatherAndTime`, `RefreshWeatherNow`, `SetScaleMeters`, `SetFxScale`, `OrbitByDegrees`, `FreeRotate`, `ResetOrbit`, `PanByViewportDelta`, `SetGestureMode`, `SetViewMode`, `SetViewportCenter`, `PlaceAtCenterOrFallback`, `SetPlacementLocked`, `ResetARPlacement`, `SetAudioMuted`, `ToggleAudioMute`, `SetInputEnabled`, `SetSceneActive`, `CaptureSnapshot`, `NotifyCameraPermissionGranted`, `RequestStateSnapshot`.
- **Unity -> Kotlin (`CurugNativeBridge` -> `UnityBridgeReceiver`):** Pushes JSON `NativeStateSnapshot` (23 state/telemetry fields) and `NativeCaptureResult`.

---

## Verification Status

| Suite / Check | Result |
| :--- | :--- |
| Unity EditMode (`Assembly-CSharp-Editor`) | `99 / 99` passed |
| Android JVM Unit Tests (`:app:testDebugUnitTest`) | `19 / 19` passed |
| Open-Meteo Live Endpoint Check (10 requests) | `10 / 10` `HTTP 200`, avg `0.907 s` |
| Release APK (`app/build/outputs/apk/release/app-release.apk`) | `74.93 MB`, `apksigner verify` `EXITCODE=0` |
