# CHRONOGROVE — Unity Art Gallery Generation & Review Guide

**Scene Path:** `unity/Assets/Chronogrove/Scenes/ChronogroveArtGallery.unity`  
**Editor Tool:** [`unity/Assets/Chronogrove/Editor/ChronogroveArtPipelineEditor.cs`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Editor/ChronogroveArtPipelineEditor.cs)

---

## 1. Generating & Opening the Art Gallery in Your Open Unity Editor

Because your Unity `6000.6.10f1` Editor is currently open (`unity\Temp\UnityLockfile` active), run the one-click idempotent generator directly inside Unity:

1. Focus your open Unity `6000.6.10f1` Editor so it imports the new Phase 05 scripts, shaders, textures, icons, audio, and 42 OBJ models.
2. In the Unity top menu bar, click:
   **`Chronogrove` → `Art` → `Run All (Imports + Prefabs + Gallery + Audit)`**
3. Unity will automatically:
   - Configure WebGL texture/sprite/model import settings and create the 6 GPU-instanced URP materials in `Assets/Chronogrove/Art/Materials/`.
   - Generate all prefabs (`PF_Terrain_*`, `PF_Struct_*`, `PF_Landmark_*`, `PF_Foliage_*`, `PF_Companion_*`) and populate `Assets/Chronogrove/Art/Catalogues/ChronogroveAssetCatalog.asset`.
   - Build and save `Assets/Chronogrove/Scenes/ChronogroveArtGallery.unity` (leaving `SampleScene.unity` untouched!).
   - Log `[Chronogrove Audit] PASS` in the Unity Console.
4. Also open **Window → General → Test Runner → EditMode** and click **Run All** to verify all `10` EditMode tests (`8` determinism tests including `causalEventsHash` + `2` new `ArtCatalogueValidationTests`).

---

## 2. Gallery Layout & Showcase Sections

| Section Root | Contents |
| :--- | :--- |
| `01_Biomes_Showcase` | All `11` simulation biomes (`Void`..`AncientRuins`) side by side |
| `02_Structures_And_Landmarks` | All `11` player-placeable structures + `5` immutable landmarks on terrain |
| `03_Directional_Connection_Ring` | 6-direction `Aqueduct` hex ring proving zero-gap `60°` port alignment |
| `04_Vegetation_And_Companions` | All `10` vegetation props + `Mossback`, `Ripple`, and `Ember` prototypes |
| `05_Island_ParchedTerrace_Crisis` | Actual verified `01-the-parched-terrace.json` initial crisis layout |
| `05_Island_ParchedTerrace_ArtPreview_Restored` | **Art Preview (Manually Staged Restored)** visual comparison |
| `06_Island_EmberwindRidge_Crisis` | Actual verified `02-emberwind-ridge.json` initial crisis layout |
| `07_Island_SplitMeridian_Crisis` | Actual verified `03-the-split-meridian.json` initial crisis layout |
