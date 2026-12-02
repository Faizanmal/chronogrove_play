# CHRONOGROVE — Phase 05 Prompt: Original Art & Asset Pipeline

## Role
Act as a technical art director, Unity URP shader engineer, and low-poly 3D pipeline specialist.

## Objective
Establish Chronogrove's original miniature fantasy diorama art kit inside `unity/Assets/Chronogrove/Art/`, including URP 17.6.0 Shader Graphs, palette texture atlases, procedural/low-poly meshes for hex tiles, all 12 structures, landmarks, foliage, companions, VFX, audio bank, and asset provenance tracking.

## Required Prior Documentation
- `AGENTS.md`
- `docs/ART_DIRECTION.md`
- `docs/ASSET_PIPELINE.md`
- `docs/UNITY_ARCHITECTURE.md`

## Scope
- Original stylized assets optimized for Unity WebGL 2.0 + URP 17.6.0 (PC & Mobile renderers).
- ScriptableObject catalogs (`StructureCatalog.asset`, `BiomePaletteAsset.asset`) and automated Editor asset-budget validator.

## Implementation Steps
1. Create `unity/Assets/Chronogrove/Art/` folder hierarchy (`Meshes`, `Materials`, `Shaders`, `Textures`, `Prefabs`, `VFX`, `Audio`).
2. Author shared stylized palette atlases (`T_Palette_Terrain_D.png` `512x512`, `T_Palette_Structures_D.png` `1024x1024`) with colorblind-conscious hues from `docs/ART_DIRECTION.md`.
3. Author URP 17.6.0 Shader Graphs (WebGL 2.0 safe, no compute/geometry shaders):
   - `SG_ChronogroveLit.shadergraph` (GPU instancing, `_Wetness`, `_Frost`, `_Scorch`, Fresnel rim)
   - `SG_ChronogroveWater.shadergraph` (animated flow UV, foam edge, sun glint)
   - `SG_EnergyPulse.shadergraph` (scrolling gold conduit pulse)
4. Generate/author clean low-poly meshes (via procedural Unity/Blender scripts) and prefabs for:
   - Beveled hex column + tapered floating underside (`<= 140` tris)
   - All 11 player structures (`Aqueduct`, `Cistern`, `Waterwheel`, `SunSpire`, `WindTurbine`, `RelayPylon`, `SeedShrine`, `MistCondenser`, `ThermalSpire`, `StoneBarrier`, `SkyBridge`, `<= 750` tris each)
   - 5 landmarks (`AncientSpring`, `Settlement`, `AncientMonolith`, `WildlifeHabitat`, `VolcanicVent`, `<= 1,500` tris)
   - Foliage clusters (meadow grass, stylized trees, wildflowers) and 4 initial Companion miniatures (`Dewling`, `Sparkmoth`, `Mossback`, `Emberfin`).
5. Create lightweight stylized VFX prefabs (water splash, biome bloom, wildfire embers, blight spores, victory confetti) and `< 2 MB` Vorbis audio cues.
6. Create `StructureCatalog.asset` and `BiomePaletteAsset.asset`, plus an Editor validator (`AssetBudgetValidator.cs`) checking triangle caps, texture caps, and GPU instancing.
7. Create `docs/ASSET_PROVENANCE.md` logging every asset's origin and license.

## Architectural Constraints
- Preserve all `.meta` files; keep existing `unity/Assets/Materials/` untouched.
- Zero unlicensed third-party assets; total raw art footprint aligned to `<= 25 MB` final WebGL budget.

## Testing Requirements
- Run `AssetBudgetValidator` in Unity Editor (zero errors/warnings).
- Verify all shaders compile cleanly for WebGL 2.0 / URP 17.6.0 (`PC_RPAsset` and `Mobile_RPAsset`).

## Acceptance Criteria
- Every `StructureType` and `BiomeType` resolves to a valid prefab/material in `StructureCatalog` and `BiomePaletteAsset`.
- All meshes pass triangle caps and GPU instancing checks; `docs/ASSET_PROVENANCE.md` is complete.

## Expected Deliverables
- `unity/Assets/Chronogrove/Art/` complete asset kit
- `AssetBudgetValidator.cs`, `docs/ASSET_PROVENANCE.md`, `docs/PHASE_05_COMPLETION_REPORT.md`

## Completion Report
Report triangle counts, texture memory totals, shader compile status, provenance summary, and Phase 06 readiness verdict.
