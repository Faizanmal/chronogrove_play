# CHRONOGROVE — Phase 06: Interactive 3D World Rendering & Simulation Presentation

## Context (Verified Phase 05 Baseline)
- **Simulation Kernel:** Pure C# (`Chronogrove.Shared`, `Chronogrove.Simulation`, zero `UnityEngine`) + TypeScript mirror (`59` TS tests, `140` standalone C# conformance tests, `103` verified puzzles across `12` crisis families).
- **Art Assets & Catalogues (Phase 05):**
  - `42` validated procedural 3D meshes (`11` biomes, `11` structures, `7` landmark meshes, `10` vegetation props, `3` companion prototypes) in `unity/Assets/Chronogrove/Art/Models/` (`6,511` total tris).
  - `4` original URP 17.6.0 GPU-instanced shaders (`ChronogroveStylizedLit`, `ChronogroveWater`, `ChronogroveEnergyPulse`, `ChronogroveFoliage`), `512×512` palette atlases, `24` original UI icons, `10` WAV audio clips.
  - `Chronogrove.Presentation` assembly with `ChronogroveAssetCatalog`, `ChronogroveHexCoordUtility`, `TileVisualStateDriver`, `EnergyConduitVisual`, and `StructureRotorAnimator`.

## Phase 06 Objectives
1. **Confirm Phase 05 Unity Editor Art Gallery & EditMode Tests:** Verify `Chronogrove > Art > Run All` and `10/10` EditMode tests pass cleanly in Unity `6000.6.10f1`.
2. **Authoritative Board Renderer (`IslandBoardRenderer`):** Spawn any `PuzzleDefinition` (`R=1..5`) from `ChronogroveAssetCatalog` using `ChronogroveHexCoordUtility`, including elevation columns, directional structure rotations, and landmark state switching (Settlement healthy/damaged/restored, Monolith dormant/charging/activated).
3. **Simulation Timeline Animator (`TimelineAnimator`):** Consume authoritative `SimulationResult` snapshots & `CausalEvent[]` to interpolate water levels, biome transitions, fire/blight/frost `MaterialPropertyBlock` parameters, rotor activation, energy conduit `PowerRatio`/`IsBrownout` states, and vegetation bloom — decoupled from frame rate, respecting `ReducedMotion`.
4. **Isometric Diorama Camera (`IsometricOrbitCamera`):** Smooth `FOV 34°` orbit/zoom/pan with auto-framing for `R=1..5` islands on both desktop (`16:9`) and mobile (`9:16`) viewports.
5. **Flow & Placement Preview Renderer (`FlowPreviewRenderer`):** Visual water-flow arrows, energy network lines, and valid/invalid placement ghosts using `MAT_Chronogrove_PreviewValid` / `Invalid`.
6. **Scene Builder (`ChronogroveMain.unity`) & PlayMode Tests:** Generate `ChronogroveMain.unity` via Editor automation and verify PlayMode playback across all 3 flagship puzzles (`01-the-parched-terrace`, `02-emberwind-ridge`, `03-the-split-meridian`) with `< 60` draw calls and `0` runtime exceptions.

## Constraints
- Preserve `SampleScene.unity` and `public/Build/SampleGame.*` until Phase 08.
- Keep `Chronogrove.Simulation` and `Chronogrove.Shared` strictly free of `UnityEngine` references.
- Do not deploy to Reddit or implement Phase 09 backend routes during Phase 06.
