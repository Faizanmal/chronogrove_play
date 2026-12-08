# CHRONOGROVE — Asset Provenance & Intellectual Property Ledger

**Document Status:** Phase 05 Production Ledger  
**Compliance:** 100% original Chronogrove procedural assets + preserved upstream Reddit Devvit Unity template attribution. Zero unlicensed third-party models, textures, icons, or audio.

---

## 1. Asset Provenance Table

| Asset Family / ID | Count | Generation Method / Tool | License | Source Location | Exported Runtime Location | Verification Status |
| :--- | :---: | :--- | :--- | :--- | :--- | :--- |
| **Terrain Meshes (`SM_Terrain_*_v01`)** | `11` | Original Python Procedural (`terrain_gen.py`) | Project Proprietary / Original | `tools/art_pipeline/generators/terrain_gen.py` | `unity/Assets/Chronogrove/Art/Models/Terrain/` | Validated (`0` errors) |
| **Structure Meshes (`SM_Struct_*_v01`)** | `11` | Original Python Procedural (`structure_gen.py`) | Project Proprietary / Original | `tools/art_pipeline/generators/structure_gen.py` | `unity/Assets/Chronogrove/Art/Models/Structures/` | Validated (`0` errors) |
| **Landmark Meshes (`SM_Landmark_*_v01`)** | `7` | Original Python Procedural (`landmark_gen.py`) | Project Proprietary / Original | `tools/art_pipeline/generators/landmark_gen.py` | `unity/Assets/Chronogrove/Art/Models/Landmarks/` | Validated (`0` errors) |
| **Vegetation Meshes (`SM_Foliage_*_v01`)** | `10` | Original Python Procedural (`vegetation_gen.py`) | Project Proprietary / Original | `tools/art_pipeline/generators/vegetation_gen.py` | `unity/Assets/Chronogrove/Art/Models/Vegetation/` | Validated (`0` errors) |
| **Companion Prototypes (`SM_Companion_*_v01`)** | `3` | Original Python Procedural (`companion_gen.py`) | Project Proprietary / Original | `tools/art_pipeline/generators/companion_gen.py` | `unity/Assets/Chronogrove/Art/Models/Companions/` | Validated (`ProceduralPrototype`) |
| **Palette Atlases (`T_Chronogrove_Palette_D/M`)** | `2` | Original Python PNG Synth (`palette.py`) | Project Proprietary / Original | `tools/art_pipeline/generators/palette.py` | `unity/Assets/Chronogrove/Art/Textures/` | Validated (`512×512` PNG) |
| **Original UI Icons (`ICON_*`)** | `24` | Original SVG + PNG Synth (`icon_gen.py`) | Project Proprietary / Original | `tools/art_pipeline/icons_svg/` | `unity/Assets/Chronogrove/Art/Icons/` | Validated (`24` SVG + `24` PNG) |
| **Procedural Audio Bank (`SFX_*`, `AMB_*`)** | `10` | Original Python DSP Synth (`audio_gen.py`) | Project Proprietary / Original | `tools/art_pipeline/generators/audio_gen.py` | `unity/Assets/Chronogrove/Art/Audio/` | Validated (`10` WAV, `275 KB`) |
| **URP Shaders (`Chronogrove*.shader`)** | `4` | Original HLSL URP 17.6.0 Shaders (Phase 05B Hemisphere Wrap Lit) | Project Proprietary / Original | `unity/Assets/Chronogrove/Art/Shaders/` | `unity/Assets/Chronogrove/Art/Shaders/` | Compiled & verified in Unity `6000.6.10f1` |
| **Blender 5.3.0 Source Archives (`.blend` / `.fbx`)** | `42` | Real Blender `5.3.0` batch export (`export_blender_assets.py`) | Project Proprietary / Original | `tools/art_pipeline/blender/output/blend/` | `tools/art_pipeline/blender/output/fbx/` | Exported & verified (`42/42`) |
| **Quaternius Ultimate Fantasy RTS (Cherry-Picked CC0)** | `14` | Third-party CC0 3D Pack by `@Quaternius` (`TownCenter_*`, `Wonder_*`, `Temple_*`, `Windmill_SecondAge`, `Wall_SecondAge`, `Farm_SecondAge_Level2`, `Resource_Tree*`, `Resource_PineTree*`), auto-scaled to `1.0m` hex footprint & converted to GPU-instanced URP materials | **CC0 1.0 Universal (Public Domain)** | `unity/Assets/Chronogrove/Art/Models/ThirdParty_Quaternius/License_Quaternius_CC0.txt` | `unity/Assets/Chronogrove/Art/Models/ThirdParty_Quaternius/` | Integrated & logged |
| **Upstream Devvit Unity Sample (`SampleScene`, `SampleGame.*`)** | Baseline | Reddit `devvit-unity-project` template | Upstream BSD-3-Clause / Template License | `unity/Assets/Scenes/SampleScene.unity`, `public/Build/SampleGame.*` | Preserved intact until Phase 08 cutover | Preserved untouched |
