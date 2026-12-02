# CHRONOGROVE — Puzzle Solvability & Strategic Diversity Verification

**Document Status:** Phase 03 Verified (Both TypeScript and C# produce bit-identical outcomes and hashes)  
**Payload Separation:** Player-facing puzzles live in `shared-fixtures/puzzles/`; verified solution sequences live strictly separately in `shared-fixtures/solutions/`.

---

## 1. Verified Results Summary

| Puzzle | Zero Actions | Plausible Incorrect Solution | Strategy A (Verified Win) | Strategy B (Verified Win) |
|---|---|---|---|---|
| **01 — The Parched Terrace** (`R=3`, 37 cells: 19 active + 18 Void, 6 ticks, `6 AP`) | **FAIL** (`SETTLEMENT_COLLAPSED_PERMANENTLY`) | **FAIL** (Aqueduct + Cistern + SeedShrine, no power → `SETTLEMENT_COLLAPSED_PERMANENTLY`) | **WIN** (`5/6 AP`, `5999` pts, 1 Crown, `COOLING_CANOPY` + `HYDRO_ELECTRIC_CASCADE`, Hydro-Electric + SeedShrine) | **WIN** (`6/6 AP`, `4991` pts, 1 Crown, Solar-Cistern + Relay) |
| **02 — Emberwind Ridge** (`R=3`, 37 cells: 27 active + 10 Void, 8 ticks, `8 AP`) | **FAIL** (`SETTLEMENT_COLLAPSED_PERMANENTLY`, `PROTECTED_TILE_BURNED`) | **FAIL** (Powers Settlement `1000/800`, omits firebreak → `PROTECTED_TILE_BURNED`) | **WIN** (`5/8 AP`, `6593` pts, 1 Crown, `COOLING_CANOPY`, West Firebreak + WindTurbine + Aqueduct) | **WIN** (`4/8 AP`, `6934` pts, **2 Crowns**, `COOLING_CANOPY` + `HYDRO_ELECTRIC_CASCADE`, Central Firebreak + Hydro Waterwheel) |
| **03 — The Split Meridian** (`R=4`, 61 cells: 38 active across 3 islets + 23 Void, 10 ticks, `12 AP`) | **FAIL** (`MONOLITH_STREAK_NOT_MET`, `SETTLEMENT_COLLAPSED_PERMANENTLY`, `ISLETS_DISCONNECTED`) | **FAIL** (Connects both SkyBridges & powers grid, omits West ThermalSpire → Spring stays frozen, `MONOLITH_STREAK_NOT_MET`) | **WIN** (`12/12 AP`, `5326` pts, 1 Crown, `GEOTHERMAL_MIST` + `SKYLINE_CONDUIT`, West Dual-Wind + ThermalSpire + 2 SkyBridges + Relay) | **WIN** (`12/12 AP`, `5326` pts, 1 Crown, `GEOTHERMAL_MIST` + `SKYLINE_CONDUIT`, Split West+East Wind Network + ThermalSpire + 2 SkyBridges + Relay) |

## 2. Transparent Parameter Tuning Notes (No Invariants Weakened)
- **Puzzle 01:** Raised perimeter non-channel valley tiles to Elevation `3` so spring runoff funnels naturally down the terrace `(0,-2) → (0,-1) → (0,0) → (0,1)` instead of leaking off the west ridge.
- **Puzzle 02:** Placed `(1,0)` at Elevation `1` (matching Settlement `(2,0)`) and `(0,-1)` at Elevation `4` so the Spring feeds `(1,0)` strongly enough for the Hydro Waterwheel strategy (`water >= 250`) while also supporting the WindTurbine + Aqueduct strategy.
- **Puzzle 03:** Set Void chasm air temperature to `20` (`2.0°C`) so `SkyBridge` conduits spanning Void chasms do not freeze solid while West Islet `Permafrost` and `AncientSpring` remain frozen at `-60` (`-6.0°C`) until warmed by a powered `ThermalSpire`.
