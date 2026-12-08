# CHRONOGROVE — Procedural 3D Asset & Optimization Pipeline

**Document Status:** Phase 05 Production Specification  
**Pipeline Location:** [`tools/art_pipeline/`](file:///j:/Hackathons/Devpost/play-chronogrove/tools/art_pipeline/README.md)  
**Unity Output Root:** `unity/Assets/Chronogrove/Art/`

---

## 1. Pipeline Architecture

Because Blender is not currently installed on the development workstation (audited in Phase 05A), Chronogrove implements a **dual-path deterministic pipeline**:

1. **Active Pure-Python Procedural Engine (`tools/art_pipeline/generators/`):**
   - Generates all **42 production `.obj` 3D meshes** (`Terrain`, `Structures`, `Landmarks`, `Vegetation`, `Companions`), `chronogrove_master.mtl`, **2 `512×512` palette atlas PNGs**, **24 original SVG + 128×128 PNG UI icons**, and **10 procedural 22050 Hz WAV audio clips**.
   - Single idempotent command: `tools\puzzle_gen\.venv\Scripts\python.exe tools\art_pipeline\exporters\build_all.py`.
   - Verified bit-for-bit deterministic (`DETERMINISTIC_MESH_DIGEST = a75272d4cb7a3f1164314a03a08a90edb6805899ed616384391c2a56679ced4d`).
2. **Ready Blender 4.x `bpy` Batch Script (`tools/art_pipeline/blender/export_blender_assets.py`):**
   - Prepared for optional stylized bevel refinement, LOD1 decimation, and `.blend`/`.fbx` archival once Blender 4.2+ LTS is installed locally.
3. **Unity Editor Automation (`unity/Assets/Chronogrove/Editor/ChronogroveArtPipelineEditor.cs`):**
   - One-click idempotent menu `Chronogrove > Art > Run All (Imports + Prefabs + Gallery + Audit)` configures WebGL import settings, builds 6 shared GPU-instanced URP materials, generates all prefabs with colliders/rotors, populates `ChronogroveAssetCatalog.asset`, builds `ChronogroveArtGallery.unity`, and runs the Art Audit.

---

## 2. Naming Conventions

| Category | Prefix | Example |
| :--- | :--- | :--- |
| 3D Meshes | `SM_<Category>_<Name>_v01.obj` | `SM_Struct_Waterwheel_v01.obj` |
| Shared Materials | `MAT_Chronogrove_<Name>.mat` | `MAT_Chronogrove_Master.mat` |
| URP Shaders | `Chronogrove<Name>.shader` | `ChronogroveStylizedLit.shader` |
| Palette Atlases | `T_Chronogrove_Palette_<D\|M>.png` | `T_Chronogrove_Palette_D.png` |
| UI Icons | `ICON_<Category>_<Name>.png/.svg` | `ICON_Struct_Aqueduct.png` |
| Prefabs | `PF_<Category>_<Name>.prefab` | `PF_Struct_Waterwheel.prefab` |
| Audio | `SFX_<Name>.wav` / `AMB_<Name>.wav` | `SFX_WaterActivate.wav` |
