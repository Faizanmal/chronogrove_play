# Chronogrove — Procedural 3D Art & Asset Generation Pipeline

Deterministic, reproducible asset-generation pipeline for **CHRONOGROVE — The World We Make** (*Enchanted Miniature Engineering*).

## Structure

- `generators/` — Pure-Python procedural 3D mesh builders (`terrain_gen.py`, `structure_gen.py`, `landmark_gen.py`, `vegetation_gen.py`, `companion_gen.py`), palette atlas PNG generator (`palette.py`), SVG+PNG icon generator (`icon_gen.py`), and procedural WAV audio generator (`audio_gen.py`).
- `blender/` — Reproducible Blender 4.x `bpy` batch refinement/export script (`export_blender_assets.py`) for when Blender 4.2+ LTS is installed.
- `validators/` — Automated geometry, pivot, hex-edge port alignment, triangle budget, UV, and file-header validator (`validate_assets.py`).
- `exporters/` — Idempotent single-command build entrypoint (`build_all.py`).
- `recipes/` — Generated deterministic `asset_manifest.json`.
- `icons_svg/` — Editable SVG source files for all 24 original UI icons.
- `tests/` — Automated `pytest` verification suite (`test_art_pipeline.py`).

## Quick Start

```powershell
# Regenerate all 42 3D meshes, 2 palette atlases, 24 SVG+PNG icons, 10 WAV audio clips & validate:
tools\puzzle_gen\.venv\Scripts\python.exe tools\art_pipeline\exporters\build_all.py

# Run automated art pipeline tests:
tools\puzzle_gen\.venv\Scripts\pytest.exe tools\art_pipeline\tests -v
```

## Optional Blender 4.x Refinement (When Blender is Installed)

```powershell
blender --background --python tools/art_pipeline/blender/export_blender_assets.py -- `
  --input unity/Assets/Chronogrove/Art/Models `
  --output tools/art_pipeline/blender/output
```
