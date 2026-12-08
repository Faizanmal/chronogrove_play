# CHRONOGROVE — Mesh Geometry & Winding Validation Report

**Date:** 2026-12-08  
**Phase:** Phase 05B — Critical Asset Repair

---

## 1. Root Cause of Hollow / Missing Terrain Tops

Forensic inspection of Phase 05 `SM_Terrain_Forest_v01.obj` (lines 5–7) revealed:
- `hex_corners()` generated vertices in CCW order (`30°, 90°, ...`) in Unity left-handed space (`+X` East, `+Y` Up, `+Z` North).
- In Unity left-handed coordinates, front-facing triangles must be **CW when viewed from outside** (equivalently, `(p1 - p0) x_RH (p2 - p0)` points outward).
- The Phase 05 top-cap triangle `(0,0,0) -> (+0.827, 0, +0.477) -> (0, 0, +0.955)` produced a right-handed normal of **`(0, -0.790, 0)` (pointing straight DOWN `-Y`)**.
- Consequently, standard backface culling erased every terrain top cap and bevel, making the islands appear hollow and recessed.

---

## 2. Mathematical Fix & Dual-Stage Validation

1. **Outward-Wound Geometry (`tools/art_pipeline/generators/mesh_builder.py`):**
   - `hex_corners()` now emits pointy-top corners in CW order from `+Y` (`90°, 30°, -30°, -90°, -150°, 150°`).
   - All boxes, prisms, domes, gable roofs, and beveled hex tiles emit verified outward-facing triangles (zero degenerate triangles; top-cap normal = `(0, +1, 0)`).
   - OBJ export flips `X -> -X` and writes `f v0 v2 v1` with `vn (-nx, ny, nz)` so both **Blender 5.3.0** and **Unity `6000.6.10f1`** import exact outward normals without disabling backface culling.
2. **Real Blender 5.3.0 Pipeline (`tools/art_pipeline/blender/export_blender_assets.py`):**
   - Executed `Blender 5.3.0 --background` over all `42` upgraded meshes, saving `42` editable `.blend` source archives and `42` `.fbx` exports under `tools/art_pipeline/blender/output/`.
3. **Dual-Runtime Automated Geometry Gate:**
   - **Python Validator (`validate_assets.py`):** Asserts `upwardTriangles >= 6` on every non-Void terrain tile, exact `±0.866025m` 6-direction port alignment on `Aqueduct` and `SkyBridge`, ground-contact pivots (`minY ≈ 0`), UV `[0,1]` bounds, and triangle budgets (`0` errors).
   - **Unity EditMode Validator (`AssetCatalog_CoversAllEnumsWithValidMaterialsAndOutwardTerrainTopCaps`):** Inspects the **actual imported Unity `Mesh.normals` and `Mesh.triangles`** on every non-Void terrain prefab and asserts `>= 6` upward-facing (`normal.y > 0.85f`) top-cap triangles (**PASSED** in Unity `6000.6.10f1`).

---

## 3. Upgraded Library Measurements (`10,764` Total Triangles)

- **42 / 42 meshes validated** (`DETERMINISTIC_MESH_DIGEST = c43aed7276932ba2a1f06cd47033328db4b4d825b1280672cbfe405b439543c3`).
- Zero backface culling workarounds; all opaque materials remain single-sided.
