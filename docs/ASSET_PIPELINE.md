# CHRONOGROVE — 3D Asset & Optimization Pipeline

**Document Status:** Phase 01 Baseline Specification  
**WebGL Build Target:** Total `public/Build/` compressed size **`<= 25 MB`** (hard Devvit upload ceiling `100 MB`; sample baseline is `17.78 MB` before our assets).

---

## 1. Asset Naming & Folder Conventions

All assets live under `unity/Assets/Chronogrove/Art/`:
- `Meshes/` → `SM_<Category>_<Name>_v<NN>.fbx` (or `.glb` converted to `.fbx`/prefab) — e.g., `SM_Struct_Waterwheel_v01.fbx`
- `Materials/` → `MAT_<Category>_<Name>.mat`
- `Shaders/` → `SG_<Name>.shadergraph`
- `Textures/` → `T_<Category>_<Name>_<Channel>.png` (`_D` albedo/palette, `_N` normal, `_M` mask)
- `Prefabs/` → `PF_<Category>_<Name>.prefab`
- `VFX/` → `VFX_<Name>.prefab`
- `Audio/` → `SFX_<Name>.ogg` / `AMB_<Name>.ogg`

---

## 2. Geometry, Texture & Draw Call Budgets

| Asset Category | Max Triangles (LOD0) | Texture Budget | Instancing |
|---|---|---|---|
| Hex Terrain Column (Base + Underside) | `80 – 140` tris | Shared `512x512` Palette Atlas | GPU Instanced (`MaterialPropertyBlock`) |
| Core Player Structures (Aqueduct, Spire, etc.) | `250 – 750` tris | Shared `1024x1024` Structure Atlas | GPU Instanced |
| Hero Landmarks (Settlement, Monolith, Spring) | `800 – 1,500` tris | Shared `1024x1024` Landmark Atlas | Pooled / Static Batch |
| Foliage Clusters (Tree, Bush, Wildflower) | `60 – 180` tris | Shared `512x512` Palette Atlas | GPU Instanced |
| Collectible Companions | `300 – 600` tris | Shared `512x512` Companion Atlas | Pooled |
| **Full Island Frame Budget (Mobile WebGL)** | **`<= 45,000` visible tris** | **`<= 12 MB` uncompressed VRAM** | **`<= 60` draw calls** |

---

## 3. Production Pipeline Evaluation: Procedural vs. Blender vs. AI 3D (TRELLIS.2 / Hunyuan3D)

To ship a cohesive, original, high-polish look within WebGL size budgets, we adopt a **hybrid three-tier pipeline**:

1. **Procedural / Code-Generated Geometry (Unity C# / Blender Python `bpy`) — *Primary for Terrain & Modular Connectors*:**
   - Hex columns, beveled tiles, tapered floating rock undersides, aqueduct channels, stone barriers, and sky-bridge arcs are generated cleanly via deterministic Blender Python scripts (or Unity mesh builders).
   - **Pros:** Exact hex-edge alignment (`hexSize = 1.0`), ultra-low poly (`< 150` tris), zero UV seams, instant re-generation.
2. **Blender Hand-Crafted Stylized Low-Poly — *Primary for Functional Structures & Silhouettes*:**
   - Waterwheels, Wind Turbines, Sun Spires, Cisterns, Relay Pylons, and Settlements require clean pivots (e.g., rotating turbine blades, spinning wheel hub) and crisp geometric silhouettes.
   - Modeled directly in Blender using a shared color-palette UV workflow (zero per-model 2K texture bloat).
3. **AI-Assisted 3D Generation (TRELLIS.2 / Hunyuan3D) — *Optional Concepting & Organic Hero Props Only*:**
   - **Evaluation:** TRELLIS.2 and Hunyuan3D excel at rapid organic ideation (ancient monoliths, gnarled sky-roots, wildlife companion sculpts), **but** raw outputs are high-poly (`20k–100k` tris), have messy topology/UVs, and ship heavy 2K–4K textures that will blow up WebGL build size.
   - **Mandatory Post-Processing Gate:** Any mesh originating from TRELLIS.2 or Hunyuan3D MUST pass through Blender decimation/retopology (`<= 1,000` tris), pivot normalization, and rebaking onto the shared `1024x1024` atlas before entering `unity/Assets/Chronogrove/Art/`.
   - **Phase 01 Constraint:** Do not download or generate large asset collections during Phase 01.

---

## 4. WebGL Texture & Mesh Optimization Rules

- **Texture Compression:** ASTC 6x6 / Crunch DXT5 (with WebGL fallback), mipmaps enabled on 3D textures, disabled on UI sprites; `Max Size` capped at `1024` (UI icons `256`).
- **Mesh Import:** `Mesh Compression = Medium`, `Read/Write Enabled = false` (except meshes read procedurally), `Import Cameras/Lights = false`, `Optimize Mesh = Everything`.
- **Splash Screen Asset Audit:** Note that template `public/Snoo_Yes.png` is currently `3.04 MB`—when Chronogrove replaces the splash screen in Phase 07/08, splash artwork MUST be optimized WebP/PNG **`< 150 KB`** for instant Reddit feed rendering.

---

## 5. Licensing & Asset Provenance

- Maintain `docs/ASSET_PROVENANCE.md` (created in Phase 05) logging every mesh, texture, font, and audio clip with:
  - Source (`Original Blender`, `Procedural C#`, `AI-assisted + Blender Retopo`, or `CC0 / MIT Third-Party`)
  - License & attribution requirements
  - Verification that no unlicensed commercial/copyrighted assets are included (critical for hackathon compliance).
