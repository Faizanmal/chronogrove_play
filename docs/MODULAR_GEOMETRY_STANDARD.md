# CHRONOGROVE — Modular Geometry & Coordinate Standard

**Document Status:** Phase 05 Production Specification  
**Enforced By:** [`tools/art_pipeline/validators/validate_assets.py`](file:///j:/Hackathons/Devpost/play-chronogrove/tools/art_pipeline/validators/validate_assets.py) and [`ChronogroveHexCoordUtility`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Presentation/Visuals/VisualStatePrimitives.cs)

---

## 1. Canonical Pointy-Top Axial Hex Coordinates

- **World Units:** `1.0` Unity unit = `1.0` meter (Y-up, left-handed: `+X` East, `+Z` North, `+Y` Up).
- **Hex Outer Radius (`HEX_OUTER_RADIUS`):** `1.000000` m (center to corner vertex at `30°, 90°, 150°, 210°, 270°, 330°`).
- **Hex Inner Radius / Apothem (`HEX_INNER_RADIUS`):** $\frac{\sqrt{3}}{2} \approx 0.866025$ m (center to flat edge midpoint).
- **Flat-to-Flat Width:** $\sqrt{3} \approx 1.732051$ m.
- **Axial `(q, r)` to World `(x, y, z)`:**
  - `x = 1.0 * sqrt(3) * (q + r * 0.5)`
  - `z = -1.0 * 1.5 * r`
  - `y = elevation * 0.35` (`elevation` in `1..5` → `0.35m .. 1.75m`).

---

## 2. Pivots, Ground Contact & 6-Direction Port Alignment

| Category | Pivot `(0, 0, 0)` | Bounds Rule | Rotation Rule |
| :--- | :--- | :--- | :--- |
| **Terrain Tiles (`0..10`)** | Center of buildable top surface (`y = 0`) | Top surface at `y = 0`; bevel `-0.035m`; skirt `-0.42m`; floating underside `-1.55m..-1.95m` | Non-rotated (canonical pointy-top) |
| **Ground Structures & Landmarks** | Ground contact center (`min_y = 0.00 ± 0.02m`) | Fits cleanly inside hex radius (`<= 0.866m` apothem) | Primary port faces `+X` (`HexDirection.East = 0`); rotate by `Euler(0, dir * 60°, 0)` |
| **Edge-Spanning Connectors (`Aqueduct`, `SkyBridge`)** | Center at `y = 0` (`SkyBridge` arch extends `-0.27m` underneath) | Spans exact `[-0.866025, +0.866025]` along `X` (tolerance `<= 0.02m`) | Seamless 0-gap edge connection across all 6 directions (`0°..300°`) |
| **Vegetation & Companions** | Ground contact center (`min_y = 0.00 ± 0.02m`) | Compact diorama scale (`0.16m..0.84m` height) | Free yaw rotation |

---

## 3. Animatable Submesh Contract

- `SM_Struct_Waterwheel_v01.obj`: group `wheel_rotor` (spins around local `Z` axis).
- `SM_Struct_WindTurbine_v01.obj`: group `blade_rotor` (spins around local `X` axis).
- `SM_Struct_Aqueduct_v01.obj`, `SM_Struct_Cistern_v01.obj`, `SM_Landmark_AncientSpring_v01.obj`: group `water_surface` (assigned `MAT_Chronogrove_Water`).
- `SM_Struct_SunSpire_v01.obj`, `SM_Struct_RelayPylon_v01.obj`, `SM_Struct_ThermalSpire_v01.obj`, `SM_Landmark_AncientMonolith_v01.obj`: group `energy_core` / `monolith_core` (assigned `MAT_Chronogrove_Energy`).
