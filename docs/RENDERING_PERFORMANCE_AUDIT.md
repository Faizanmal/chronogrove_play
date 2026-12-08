# CHRONOGROVE — Phase 06 Rendering Performance Audit

**Date:** 2026-12-08  
**Measurement Environment:** Unity `6000.6.10f1` Editor (`ChronogroveWorldEditor.RunRenderingPerformanceAudit` on `ChronogroveWorld.unity`, *The Parched Terrace* loaded).

> [!NOTE]
> These measurements are **actual Unity Editor scene metrics**, NOT fabricated mobile WebGL browser FPS numbers. Real WebGL browser profiling (Chrome/Safari mobile & desktop) will be measured in Phase 08 after the custom Unity Web build cutover.

---

## 1. Measured Unity Editor Scene Metrics (`ChronogroveWorld.unity`)

| Metric | Measured Value | Target / Budget | Status |
| :--- | :---: | :---: | :---: |
| **Missing MonoBehaviour Scripts** | **`0`** | `0` | **PASS** |
| **Active Mesh Renderers (Board + Atmosphere + Clouds)** | **`53`** | `<= 120` | **PASS** |
| **Total Visible Scene Triangles** | **`16,644`** | `<= 45,000` (Mobile WebGL) | **PASS** (63% headroom) |
| **Connected Floating Island Cliff Meshes (`Parched Terrace`)** | **`1`** (was `19` cones!) | `1` per connected component | **PASS** (95% reduction in island objects) |
| **Shared Runtime Materials** | **`4` core + `3` atmosphere** | `<= 10` | **PASS** (GPU instancing enabled) |
| **GPU Texture VRAM (Atlases + Icons)** | **`3.5 MB`** | `<= 12 MB` | **PASS** |

---

## 2. Optimizations Implemented in Phase 06

1. **Connected-Island Cliff Merging:** Merged all exterior cliffs and underside keels per connected component into 1 mesh, eliminating all redundant internal cliff faces.
2. **Cached Biome Top Plates:** `ChronogroveWorldRenderer` caches one shared `Mesh` per `BiomeType` (`<= 10` top-plate meshes reused across all tiles) and disposes owned runtime meshes cleanly on `ClearBoard()` / `OnDestroy()`.
3. **Contextual Void Culling:** Void tile meshes are deactivated (`SetActive(false)`) unless `SkyBridge` or `ConstructionValidity` is active.
4. **GPU-Instanced `MaterialPropertyBlock` State:** Wetness, frost, scorch, blight, and disabled states mutate zero material instances.
