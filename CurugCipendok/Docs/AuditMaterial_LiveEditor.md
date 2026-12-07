# Audit Live Unity Editor — AR Curug Cipendok

- **Unity:** 6000.3.28f1
- **Build Target Aktif:** Android
- **Color Space:** Linear
- **Active Render Pipeline:** PC_RPAsset
- **Quality Render Pipeline:** PC_RPAsset
- **RenderSettings.sun:** Directional Light

## 1. Audit Material di Folder Assets/
| Path | Shader | Status |
|---|---|---|
| `Assets/curug baked.glb` | `Shader Graphs/glTF-pbrMetallicRoughness` | OK |
| `Assets/Mat_River.mat` | `Universal Render Pipeline/Lit` | OK |
| `Assets/Mat_WaterStream.mat` | `Universal Render Pipeline/Lit` | OK |
| `Assets/Materials/Environment/M_Env_Fern.mat` | `Curug/VegetationSway` | OK |
| `Assets/Materials/Environment/M_Env_Grass.mat` | `Curug/VegetationSway` | OK |
| `Assets/Materials/Environment/M_Env_Ground.mat` | `Curug/NaturalTerrain` | OK |
| `Assets/Materials/Environment/M_Env_Leaf.mat` | `Curug/VegetationSway` | OK |
| `Assets/Materials/Environment/M_Env_PineBark.mat` | `Universal Render Pipeline/Lit` | OK |
| `Assets/Materials/Environment/M_Env_PineFoliage.mat` | `Curug/VegetationSway` | OK |
| `Assets/Materials/Environment/M_Env_RockMoss.mat` | `Curug/NaturalRock` | OK |
| `Assets/Materials/Environment/M_Env_TreeAtlas.mat` | `Curug/VegetationSway` | OK |
| `Assets/Materials/water/M_ARPlaneVisual.mat` | `Universal Render Pipeline/Unlit` | OK |
| `Assets/Materials/water/M_Basin.mat` | `Curug/WaterSurface` | OK |
| `Assets/Materials/water/M_Basin_Lit.mat` | `Universal Render Pipeline/Lit` | OK |
| `Assets/Materials/water/M_Rain.mat` | `Universal Render Pipeline/Particles/Unlit` | OK |
| `Assets/Materials/water/M_River.mat` | `Curug/WaterSurface` | OK |
| `Assets/Materials/water/M_River_Lit.mat` | `Universal Render Pipeline/Lit` | OK |
| `Assets/Materials/water/M_Waterfall.mat` | `Curug/WaterSurface` | OK |
| `Assets/Materials/water/M_Waterfall_Lit.mat` | `Universal Render Pipeline/Lit` | OK |
| `Assets/Materials/water/M_WaterfallMist.mat` | `Universal Render Pipeline/Particles/Unlit` | OK |
| `Assets/Materials/water/M_WaterfallSplash.mat` | `Universal Render Pipeline/Particles/Unlit` | OK |
| `Assets/Materials/waterfall_realistic.mat` | `Shader Graphs/glTF-pbrMetallicRoughness` | OK |
| `Assets/Materials/waterfall_stream.mat` | `Shader Graphs/glTF-pbrMetallicRoughness` | OK |

Total material diaudit: **23**, rusak/magenta: **0**.

## 2. Audit Renderer di Scene Aktif
| GameObject | Aktif | Vertex | Triangle | Submesh | Material Slots | Status |
|---|---|---:|---:|---:|---|---|
| `dead_needle` | Ya | 84 | 34 | 2 | M_Env_PineBark (Universal Render Pipeline/Lit), M_Env_Leaf (Curug/VegetationSway) | OK |
| `terrain - grass` | Ya | 91,264 | 45,632 | 1 | M_Env_Grass (Curug/VegetationSway) | OK |
| `terrain - trees` | Ya | 54,501 | 53,519 | 1 | M_Env_TreeAtlas (Curug/VegetationSway) | OK |
| `terrain - boulders` | Ya | 29,308 | 22,352 | 1 | M_Env_RockMoss (Curug/NaturalRock) | OK |
| `puddle` | Ya | 1,007 | 1,850 | 1 | M_Basin (Curug/WaterSurface) | OK |
| `terrain - ferns` | Ya | 176,165 | 67,760 | 1 | M_Env_Fern (Curug/VegetationSway) | OK |
| `Monterey pine_02` | Ya | 22,517 | 26,881 | 2 | M_Env_PineBark (Universal Render Pipeline/Lit), M_Env_Ground (Curug/NaturalTerrain) | OK |
| `Pine_needle_1` | Ya | 366 | 138 | 2 | M_Env_PineBark (Universal Render Pipeline/Lit), M_Env_Leaf (Curug/VegetationSway) | OK |
| `Monterey pine_02.001` | Ya | 22,517 | 26,881 | 2 | M_Env_PineBark (Universal Render Pipeline/Lit), M_Env_Ground (Curug/NaturalTerrain) | OK |
| `terrain - pebbles` | Ya | 10,227 | 5,991 | 1 | M_Env_RockMoss (Curug/NaturalRock) | OK |
| `terrain` | Ya | 3,494 | 5,235 | 1 | M_Env_Ground (Curug/NaturalTerrain) | OK |
| `river` | Ya | 1,813 | 3,366 | 1 | M_River (Curug/WaterSurface) | OK |
| `Pine_needle_2` | Ya | 363 | 137 | 2 | M_Env_PineBark (Universal Render Pipeline/Lit), M_Env_Leaf (Curug/VegetationSway) | OK |
| `TableReferencePlane` | Ya | 121 | 200 | 1 | Lit (Universal Render Pipeline/Lit) | OK |
| `dead_needle.001` | Ya | 84 | 34 | 2 | M_Env_PineBark (Universal Render Pipeline/Lit), M_Env_Leaf (Curug/VegetationSway) | OK |
| `waterfall` | Ya | 16 | 14 | 1 | M_Waterfall (Curug/WaterSurface) | OK |
| `terrain - path` | Ya | 7,816 | 6,148 | 1 | M_Env_RockMoss (Curug/NaturalRock) | OK |
| `terrain - rocks` | Ya | 87,345 | 68,136 | 1 | M_Env_RockMoss (Curug/NaturalRock) | OK |
| `basin` | Ya | 2,576 | 5,148 | 1 | M_Basin (Curug/WaterSurface) | OK |

Renderer aktif di scene: **19**, total triangle aktif: **339,456**, missing material slot: **0**.
