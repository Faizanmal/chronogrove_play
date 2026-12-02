# CHRONOGROVE — Environmental Systems Implementation Guide

**Document Status:** Phase 03 Complete (`RulesVersion: 1.0.0`, `isCompleteEngine: true`)  
**Implementations:**
- TypeScript: `src/shared/simulation/systems/environmentalSystems.ts`
- C# (Pure, zero `UnityEngine`): `unity/Assets/Chronogrove/Simulation/Systems/EnvironmentalSystems.cs`

---

## 1. Ten-Phase Deterministic Tick Pipeline

Every tick `t = 1..T` executes these 10 phases in strict canonical order, followed by `SimulationInvariantValidator` and canonical `CG_SIM_V1` SHA-256 hashing:

| # | Phase ID | Core Responsibility | Key Determinism Safeguard |
|---|---|---|---|
| 1 | `EnvironmentalEvents` | Applies all 12 event families (`Heatwave`, `HeavyRainfall`, `WindShift`, `WildfireIgnition`, `ColdWave`, `VolcanicAsh`, `BlightOutbreak`, `Drought`, `FloodSurge`, `EnergyDisruption`, `ResourceDisruption`, `RecoveryEvent`). | Events sorted by `(tick, id)` ASCII; modifiers recomputed fresh from `initialEnvironment` every tick (no permanent drift); unknown `eventType` throws explicitly. |
| 2 | `Climate` | Computes global environment & per-tile temperatures (altitude lapse `-15`/tier, Forest cooling `-20`/`-5` adj, `VolcanicVent` `+120`/`+60`, active `ThermalSpire` `+160`/`+120`). | Bounded integer clamps `[-300, 600]` tenths °C; truncation-toward-zero convergence step. |
| 3 | `Hydrology` | Springs, precipitation, powered `MistCondenser`, `Cistern` release/absorption, 2-sub-iteration double-buffered Aqueduct/SkyBridge/gravity/flood flow, evaporation, overflow clamp, and normalized soil `moisture`. | Single-pass outflow budget per tile; canonical `HexDirection` remainder `+1`; exact `WaterLedger` conservation enforced every tick. |
| 4 | `Energy` | `Waterwheel`, `SunSpire` (ash-attenuated + Elev `>= 3` bonus), `WindTurbine`, vent-fed `ThermalSpire`; explicit conductivity graph (`RelayPylon` radius 2, `SkyBridge` endpoint-only, generators radius 1; ordinary terrain does NOT conduct). | BFS in ascending `tileIndex`; strict `allocated + surplus == generated`; proportional brownout with canonical `+1` remainder. |
| 5 | `Terrain` | `Permafrost` thaw (`temp >= 10`), fertility evolution, explicit biome membership transitions (`AridSoil → FertileSoil → LushMeadow`, `Scorched → AridSoil`), `GEOTHERMAL_MIST` synergy. | Explicit biome sets (`LUSH_BIOMES`, `FLAMMABLE_BIOMES`) — zero numeric enum range comparisons; never mutates `Void` or immutable landmarks. |
| 6 | `Ecology` | `SeedShrine` foresting & powered blight purge, water/moisture fire quenching (`LIVING_FIREBREAK`), snapshot-based Wildfire (wind + uphill, blocked by `StoneBarrier`) and Invasive Blight spread. | Snapshot `prevFire`/`prevBlight` arrays prevent single-tick runaway; tracks `tileEverBurned[]` and `tileEverBlighted[]`. |
| 7 | `Biodiversity` | Base lush/forest/wetland/habitat biodiversity + green-corridor BFS (`>= 4` green tiles `+150`; `>= 2` linked `WildlifeHabitat` `+200` & `WILDLIFE_CORRIDOR`). | Zeroed on burning, blighted (`> 300`), or frozen (`< -50`) tiles; strictly bounded `[0, 1000]`. |
| 8 | `Resources` | Active islet connectivity BFS across non-Void tiles + intact directional `SkyBridge` tiles (`connectedIsletCount`, `allActiveIsletsConnected`). | Zero inventory mutation or duplication during simulation ticks. |
| 9 | `Settlements` | Settlement water/energy/hazard stability (`+120` or penalties), permanent collapse tracking (`tileEverCollapsed[]`), and `AncientMonolith` consecutive activation streak (`maxMonolithStreak[]`). | Permanent collapse tracked independently of numeric stability; Monolith resets streak immediately on unmet tick. |
| 10 | `DiscoveryAndScoring` | Unique synergy detection (`HYDRO_ELECTRIC_CASCADE`, `COOLING_CANOPY`, `GEOTHERMAL_MIST`, `LIVING_FIREBREAK`, `WILDLIFE_CORRIDOR`, `SKYLINE_CONDUIT`), structured objective evaluation, and bounded `0..10000` integer scoring. | Synergies stored in unique sorted list (awarded once); failed runs always score `0` with `0` crowns. |
