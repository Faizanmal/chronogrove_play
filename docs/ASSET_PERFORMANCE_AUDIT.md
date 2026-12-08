# CHRONOGROVE — Asset Performance & WebGL Budget Audit

**Document Status:** Phase 05B Measured Audit (`10,764` total triangles across `42` upgraded outward-wound meshes; Blender `5.3.0` `.blend`/`.fbx` archived; Audio RAM separated strictly from GPU Texture VRAM)  
**Source of Truth:** [`tools/art_pipeline/recipes/asset_manifest.json`](file:///j:/Hackathons/Devpost/play-chronogrove/tools/art_pipeline/recipes/asset_manifest.json)

---

## 1. Measured 3D Geometry Budgets (Phase 05B Upgraded 42-Mesh Library)

- **Total Library:** `42` meshes, **`10,764` triangles combined** (`0` inverted top caps, `0` degenerate triangles, `0` missing scripts).
- **GPU Texture Memory (Strict VRAM — excluding Audio):** `2 × 512×512` palette PNGs (`140 KB` disk / `2.0 MB` RGBA VRAM) + `24 × 128×128` UI icon PNGs (`43 KB` disk / `1.5 MB` RGBA VRAM) = **`3.5 MB` GPU Texture VRAM**.
- **Audio Memory (System Audio RAM — NOT GPU VRAM):** `10 × 22050 Hz` WAV clips = **`275 KB` disk / `0.28 MB` RAM**.
- **Runtime Profiling Note:** Actual visible draw calls, batches, SetPass calls, and CPU/GPU frame times will be measured in Phase 06 PlayMode and Phase 08 live WebGL profiling.

| Category | Asset Count | Measured Min Tris | Measured Max Tris | Category Total Tris | Target Budget / Asset | Status |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **Terrain (11 Biomes)** | `11` | `92` | `188` | `1,368` | `<= 500` | **PASS** (62% headroom) |
| **Structures (11 Placeable)** | `11` | `124` | `308` | `2,108` | `<= 900` | **PASS** (66% headroom) |
| **Landmarks (5 + 2 Variants)** | `7` | `128` | `288` | `1,304` | `<= 1,500` | **PASS** (81% headroom) |
| **Vegetation (10 Props)** | `10` | `44` | `216` | `1,051` | `<= 450` | **PASS** (52% headroom) |
| **Companions (3 Prototypes)** | `3` | `192` | `294` | `680` | `<= 800` | **PASS** (63% headroom) |
| **Combined Entire Library** | **`42`** | **`44`** | **`308`** | **`6,511`** | — | **PASS** |

### Worst-Case Full-Board Projection (`R=5`, `91` Tiles + `25` Structures + `60` Foliage)
- `91 × 150` (terrain) + `25 × 240` (structures) + `60 × 120` (foliage) ≈ **`26,850` visible triangles** — comfortably below the `45,000` mobile WebGL frame budget!

---

## 2. Measured Texture, Icon & Audio Footprint

| Asset Group | Count | Dimensions / Format | Compressed Disk Size | Uncompressed VRAM Est. | Budget Status |
| :--- | :---: | :--- | :---: | :---: | :---: |
| **Master Palette Albedo (`_D`)** | `1` | `512×512` RGBA PNG | `137,158` B (`134 KB`) | `1.0 MB` | **PASS** |
| **Master Palette Mask (`_M`)** | `1` | `512×512` RGBA PNG | `6,182` B (`6 KB`) | `1.0 MB` | **PASS** |
| **Original UI Icons (PNG)** | `24` | `128×128` RGBA PNG | `44,312` B (`43 KB`) | `1.5 MB` | **PASS** |
| **Original Audio Bank (WAV)** | `10` | `22050 Hz` 16-bit Mono | `281,796` B (`275 KB`) | `0.28 MB` | **PASS** |
| **Total Non-Mesh Assets** | **`36`** | — | **`469 KB`** | **`3.78 MB`** | **PASS** (`< 12 MB` VRAM) |

---

## 3. Draw-Call & Mobile WebGL Risk Profile

- **Shared Materials:** Only **4 runtime materials** (`Master`, `Water`, `Energy`, `Foliage`), all with `enableInstancing = true` and `MaterialPropertyBlock` state overrides.
- **Mobile Risks to Monitor in Phase 06/08:**
  1. Transparent water overdraw when zooming closely on flood boards (`MAT_Chronogrove_Water` uses `Queue=Transparent`, `ZWrite Off`).
  2. Real-time shadow map cost on older mobile GPUs (`Mobile` quality preset uses hard shadows / `1024` atlas and `50%` particle cap).
  3. Browser WebAudio autoplay lock (audio must unlock on first user pointer gesture in Phase 07/08).
