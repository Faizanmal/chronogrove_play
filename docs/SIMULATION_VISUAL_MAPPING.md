# CHRONOGROVE — Authoritative Simulation-to-Visual Mapping

**Implementations:** [`ChronogroveWorldRenderer.cs`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Presentation/World/ChronogroveWorldRenderer.cs), [`SimulationTimelineAnimator.cs`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Presentation/World/SimulationTimelineAnimator.cs)

---

## 1. Exact State-to-Visual Contracts

| Simulation Field (`TileState` / `SimulationResult`) | Visual Representation | Accessibility / Reduced Motion |
| :--- | :--- | :--- |
| `Biome` (`BiomeType 0..10`) | Cached flush hex top plate (`BuildTileTopPlateMesh`) + connected island strata UV | Distinct silhouette props + biome color |
| `Elevation` (`1..5`) | `y = elevation * 0.35m` + stepped terrace risers on elevation drops | Elevation overlay height markers |
| `Water` (`0..1500+`) | Animated turquoise `WaterSheet` (`MAT_Chronogrove_Water`), height scaled by `Water / 1000` | Static foam contrast when `ReducedMotion` |
| `Moisture` (`0..1000`) | `TileVisualStateDriver._Wetness` via `MaterialPropertyBlock` | Preserves GPU instancing |
| `Temperature < 0` / `Permafrost` | `TileVisualStateDriver._Frost = 1.0` + `PineSnow` foliage variant | Pale ice facets + frost tint |
| `Fire > 0` / `Scorched` | `TileVisualStateDriver._Scorch` + `BurnedSnag` | Fire overlay high-contrast marker |
| `Blight > 0` | `TileVisualStateDriver._Blight` + `BlightFungi` cluster | Distinct violet fungal silhouette |
| `StructureType` + `StructureRotation` (`0..5`) | Catalog prefab rotated `Euler(0, rot * 60, 0)` | Exact 6-dir port alignment |
| `StructureIntact == 0` | `TileVisualStateDriver._DisabledAmount = 0.85` + `StructureRotorAnimator.isActive = false` | Halted rotors + desaturated body |
| `Settlement` (`Stability`, `Victory`) | `Damaged` (`Stability < 550` or collapsed), `Healthy`, `Restored` (`Victory` or `>= 820`) | Never shows Restored if objectives fail! |
| `Biodiversity` / `LushMeadow` / `Forest` | Deterministic clustered foliage (`TreeBroadleaf`, `Pine`, `Bush`, `Wildflowers`, `GrassTuft`, `WetlandReeds`) | Static clusters in `ReducedMotion` |

---

## 2. Real Parched Terrace Authoritative Demonstration

Executed via `ChronogroveWorldController.RunParchedTerraceRestorationDemo()` using developer-only `shared-fixtures/solutions/01-the-parched-terrace.solutions.json` (never stored in player-facing `content/`):
- **Engine Output:** `victory = True`, `totalScore = 5999`, `ticks = 6`, `causalEvents = 35`.
- **Visual Evidence:** [`phase06_parched_terrace_crisis_desktop.png`](file:///j:/Hackathons/Devpost/play-chronogrove/docs/screenshots/phase06_parched_terrace_crisis_desktop.png) → [`phase06_parched_terrace_restored_desktop.png`](file:///j:/Hackathons/Devpost/play-chronogrove/docs/screenshots/phase06_parched_terrace_restored_desktop.png).
