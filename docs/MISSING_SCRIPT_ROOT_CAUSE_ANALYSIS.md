# CHRONOGROVE — Missing Script Reference Root Cause Analysis

**Date:** 2026-12-08  
**Phase:** Phase 05B — Critical Asset Repair  
**Symptom Reported:** `798` Unity Console warnings on `ChronogroveArtGallery.unity` Play Mode:
> `The referenced script on this Behaviour (Game Object 'PF_Terrain_Void') is missing!`  
> `The referenced script on this Behaviour (Game Object 'PF_Terrain_Forest') is missing!`  
> `The referenced script on this Behaviour (Game Object 'PF_Terrain_AridSoil') is missing!`  
> `The referenced script on this Behaviour (Game Object 'Struct_MistCondenser') is missing!`

---

## 1. Forensic Evidence & Exact Root Cause

Direct inspection of `unity/Assets/Chronogrove/Art/Prefabs/Terrain/PF_Terrain_Forest.prefab` (line 88) prior to Phase 05B repair showed:
```yaml
MonoBehaviour:
  m_Script: {fileID: 0}
```

### Root Cause
In Phase 05, three `MonoBehaviour` classes (`TileVisualStateDriver`, `EnergyConduitVisual`, `StructureRotorAnimator`) and one static helper (`ChronogroveHexCoordUtility`) were authored inside a single file named `VisualStatePrimitives.cs`.

In Unity's `MonoScript` serialization model, **a `MonoBehaviour` class can only be serialized on a prefab or scene asset when its `.cs` filename matches the class name identically**. Because `VisualStatePrimitives.cs` did not match `TileVisualStateDriver` or `StructureRotorAnimator`, `PrefabUtility.SaveAsPrefabAsset` serialized `m_Script: {fileID: 0}` on every single generated prefab (`42` prefabs) and every instantiated tile/structure/vegetation object in `ChronogroveArtGallery.unity` — resulting in `798` warnings on load/Play Mode.

---

## 2. Permanent Fix Implemented

1. **Split into exact single-class files** in `unity/Assets/Chronogrove/Presentation/Visuals/`:
   - [`ChronogroveHexCoordUtility.cs`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Presentation/Visuals/ChronogroveHexCoordUtility.cs)
   - [`TileVisualStateDriver.cs`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Presentation/Visuals/TileVisualStateDriver.cs)
   - [`EnergyConduitVisual.cs`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Presentation/Visuals/EnergyConduitVisual.cs)
   - [`StructureRotorAnimator.cs`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Presentation/Visuals/StructureRotorAnimator.cs)
   - [`GalleryCameraController.cs`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Presentation/Visuals/GalleryCameraController.cs)
2. **Removed** obsolete `VisualStatePrimitives.cs` and `VisualStatePrimitives.cs.meta`.
3. **Preserved all required components:** Every prefab retains its valid `TileVisualStateDriver`, `BoxCollider`, and (for `Waterwheel`/`WindTurbine`) `StructureRotorAnimator` wired to `wheel_rotor`/`blade_rotor`.
4. **Hardened Regression Guard:** Added `ChronogroveArtPipelineEditor.CountMissingScriptsAcrossProject` (`GameObjectUtility.GetMonoBehavioursWithMissingScriptCount` + `PrefabUtility.LoadPrefabContents`) and EditMode test `GeneratedPrefabsAndGalleryScene_HaveZeroMissingScripts` which fails the pipeline immediately if `missing > 0`.

---

## 3. Verified Post-Repair Result

- **Unity `6000.6.10f1` `RunAll` Audit:** `0 missing scripts` across all `42` prefabs and all `ChronogroveArtGallery.unity` objects (`UNITY_RUNALL_EXIT=0`).
- **Unity `6000.6.10f1` EditMode Test `GeneratedPrefabsAndGalleryScene_HaveZeroMissingScripts`:** **PASSED** (`0.374s`).
