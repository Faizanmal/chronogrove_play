# CHRONOGROVE — Deterministic Simulation Engine Specification

**Document Status:** Phase 02A Corrected Baseline Specification (`RulesVersion: 1.0.0`)  
**Target Implementations:**
- C# Pure Kernel: `unity/Assets/Chronogrove/Simulation/` (`Chronogrove.Simulation.asmdef`, zero `UnityEngine` dependency)
- C# Shared DTOs: `unity/Assets/Chronogrove/Shared/` (`Chronogrove.Shared.asmdef`, zero `UnityEngine` dependency)
- TypeScript Authoritative Mirror: `src/shared/simulation/` (portable pure TS; Node.js 24+ Devvit serverless backend)

---

## 1. Architectural Mandate

The Chronogrove Simulation Engine is a **pure, deterministic, fixed-point state machine**:

$$S_{t+1} = \text{Step}(S_t, E_t, R)$$

- $P_0 = \text{InitPlanning}(D)$ builds the initial `PlanningState` from immutable `PuzzleDefinition` $D$.
- $P_k = \text{ApplyActions}(P_0, A)$ validates and applies the ordered committed `PlayerAction[]` sequence $A$ (`length <= 64`) without partial mutation on error.
- $S_0 = \text{BeginSimulation}(P_k)$ freezes planning state into tick-0 `SimulationState`.
- $S_t = \text{Step}(S_{t-1}, E_t, R)$ executes 10 ordered deterministic phases for $t \in \{1, \dots, T\}$.

**Strict Invariants:**
1. **Zero Unity / Browser Dependencies:** No `UnityEngine`, `MonoBehaviour`, `Time.deltaTime`, `UnityEngine.Random`, `Mathf`, or DOM APIs.
2. **Zero Floating-Point Arithmetic:** All gameplay math uses signed 32-bit integer state (`int32`, `SCALE = 1000`) with checked/widened intermediate arithmetic (`int64` in C#, safe integer / checked helpers in TS).
3. **No Unimplemented Ranked Scoring:** Until all 10 simulation phases are fully implemented in Phase 03, `SimulationResult.isCompleteEngine` is `false`, `victory` is forced `false`, and `totalScore` is `0` so incomplete simulations can never produce ranked scores.

---

## 2. Hexagonal Grid Topology & Coordinate System

### Pointy-Top Axial Coordinates
Chronogrove uses a **pointy-top hexagonal grid** indexed by **Axial Coordinates** `(q, r)` with derived cube coordinate `s = -q - r`.

- **Supported Board Radii (`R`):** `1 <= R <= 5`. Valid canonical cells satisfy `max(|q|, |r|, |s|) <= R`:

| Radius `R` | Total Canonical Board Cells (`1 + 3R(R+1)`) | Typical Usage |
|---|---|---|
| `R = 1` | `7` cells | Unit tests / micro-fixtures |
| `R = 2` | `19` cells | Compact tutorial / mini-island |
| `R = 3` | `37` cells | Standard daily board (e.g., `19` active terrain cells + `18` `Void` cells) |
| `R = 4` | `61` cells | Multi-islet mid/late-week archipelago |
| `R = 5` | `91` cells | Weekly Environmental Boss archipelago |

- **Total Board Cells vs. Active Island Tiles:** Every `HexGrid(R)` always contains all `1 + 3R(R+1)` canonical cells. Cells with `biome == BiomeType.Void` are sky-chasm cells; all other biomes are **active terrain tiles**. Never conflate total canonical cell count with active terrain count.
- **Canonical Cell Ordering:** Flat array `TileState[]` sorted strictly by **`r` ascending, then `q` ascending**. `tileIndex` (`0 .. cellCount - 1`) is the sole canonical tile identifier.
- **Canonical Neighbor Directions (`HexDirection`, clockwise from East `0..5`):**

| Dir ID | Name | `(dq, dr)` | Opposite Dir |
|---|---|---|---|
| `0` | East (`E`) | `(+1, 0)` | `3` (`W`) |
| `1` | Southeast (`SE`) | `(0, +1)` | `4` (`NW`) |
| `2` | Southwest (`SW`) | `(-1, +1)` | `5` (`NE`) |
| `3` | West (`W`) | `(-1, 0)` | `0` (`E`) |
| `4` | Northwest (`NW`) | `(0, -1)` | `1` (`SE`) |
| `5` | Northeast (`NE`) | `(+1, -1)` | `2` (`SW`) |

- **Hex Distance:** `dist(a, b) = (|a.q - b.q| + |a.q + a.r - b.q - b.r| + |a.r - b.r|) / 2` (exact integer).
- **Void & Connectivity:** `Void` cells have `elevation == 0`, cannot hold water/moisture/fire/blight/biodiversity, and cannot host structures except `SkyBridge`. Active island connectivity traverses non-Void tiles plus intact `SkyBridge` tiles via BFS in ascending `tileIndex` order.

---

## 3. Entity Identifiers, Ownership & State Representation

### Enums (Explicit Integer Values — Never Compare Biomes by Numeric Range)

```ts
type BiomeType =
  | 0  // Void
  | 1  // Bedrock
  | 2  // AridSoil
  | 3  // FertileSoil
  | 4  // LushMeadow
  | 5  // Forest
  | 6  // Wetland
  | 7  // Scorched
  | 8  // Permafrost
  | 9  // VolcanicBasalt
  | 10; // AncientRuins

type StructureType =
  | 0   // None
  | 1   // Aqueduct
  | 2   // Cistern
  | 3   // Waterwheel
  | 4   // SunSpire
  | 5   // WindTurbine
  | 6   // RelayPylon
  | 7   // SeedShrine
  | 8   // MistCondenser
  | 9   // ThermalSpire
  | 10  // StoneBarrier
  | 11  // SkyBridge
  | 100 // AncientSpring
  | 101 // Settlement
  | 102 // AncientMonolith
  | 103 // WildlifeHabitat
  | 104; // VolcanicVent

type StructureOwnership =
  | 0 // None (empty tile)
  | 1 // PuzzleImmutable (cannot be removed or rotated)
  | 2 // PuzzleRemovable (pre-placed by puzzle, explicitly marked removable)
  | 3; // PlayerOwned (placed by player; removable & rotatable)
```

> **Explicit Biome Sets:** Rules MUST check explicit membership (e.g., `LushBiomes = { LushMeadow, Forest, Wetland }`, `FlammableBiomes = { FertileSoil, LushMeadow, Forest }`), NEVER numeric inequalities like `biome >= LushMeadow`.

### TileState (All `int32` Fields)

```ts
type TileState = {
  index: number;             // 0..cellCount-1 canonical (r, q) order
  q: number;
  r: number;
  elevation: number;         // 0 (Void) .. 5
  biome: BiomeType;
  structureId: number;       // 0 if none; monotonically assigned from nextEntityId
  structureType: StructureType;
  structureOwnership: StructureOwnership;
  structureRotation: number; // 0..5
  structureIntact: number;   // 0 = destroyed/disabled, 1 = intact
  paidApCost: number;        // exact AP paid when placed (0 for pre-placed)
  water: number;             // 0..2000 liquid water milli-units
  moisture: number;          // 0..1000 normalized soil-saturation metric (not liquid volume)
  generatedEnergy: number;   // 0..2000 generated this tick
  allocatedEnergy: number;   // 0..2000 allocated this tick (conserved <= totalGen)
  previousTickEnergy: number;// 0..2000 allocated in tick t-1
  fertility: number;         // 0..1000
  temperature: number;       // -300..600 tenths of °C
  fire: number;              // 0..1000
  blight: number;            // 0..1000
  biodiversity: number;      // 0..1000
  storedWater: number;       // 0..1500 (Cistern buffer)
  stability: number;         // 0..1000 (Settlement health)
  monolithStreak: number;    // consecutive ticks Monolith met requirements
};
```

---

## 4. Authoritative Action Engine & Validation Contracts

- **Max Replay Length:** `MAX_ACTIONS = 64` committed actions per replay.
- **No Unsafe Compaction:** Committed actions are preserved in exact sequence so Undo/Redo and server replay reconstruct identical `nextEntityId`, AP, and inventory state.
- **Atomic Rejection:** Every action is fully validated *before* mutating state. Any failure returns a deterministic `ActionErrorCode` with zero partial mutation.

### Supported Discriminated Actions
1. `PlaceStructure { tileIndex, structureType, rotation }`
   - Validation order:
     1. `ERR_ACTION_LIMIT_EXCEEDED` (sequence length > 64)
     2. `ERR_INVALID_ACTION_TYPE` / `ERR_INVALID_FIELD_VALUE` (non-integer, out-of-range, overflow)
     3. `ERR_TILE_OUT_OF_BOUNDS` (`tileIndex < 0 || tileIndex >= cellCount`)
     4. `ERR_INVALID_ROTATION` (`rotation < 0 || rotation > 5`)
     5. `ERR_INVALID_STRUCTURE_TYPE` (not player-placeable `1..11`)
     6. `ERR_TILE_OCCUPIED` (`structureId != 0` or `structureOwnership != None`)
     7. `ERR_VOID_PLACEMENT_FORBIDDEN` (`biome == Void && structureType != SkyBridge`)
     8. `ERR_SKYBRIDGE_REQUIRES_VOID` (`structureType == SkyBridge && biome != Void`)
     9. `ERR_INSUFFICIENT_INVENTORY` (`inventory[structureType] <= 0`)
     10. `ERR_INSUFFICIENT_AP` (`remainingAP < structureDef.apCost`)
   - Effect: Assigns `structureId = nextEntityId++`, sets `structureOwnership = PlayerOwned`, `paidApCost = structureDef.apCost`, `structureIntact = 1`, decrements `remainingAP` and `inventory[structureType]`.
2. `RemoveStructure { tileIndex }`
   - Validation order: bounds → `ERR_TILE_EMPTY` (`structureId == 0`) → `ERR_STRUCTURE_NOT_REMOVABLE` (`structureOwnership != PlayerOwned && structureOwnership != PuzzleRemovable`).
   - Effect: Refunds exact `paidApCost` to `remainingAP` (clamped `<= maxAP`); if `PlayerOwned`, increments `inventory[structureType]` by 1; resets structure fields to `0` / `None`.
3. `RotateStructure { tileIndex, rotation }`
   - Validation order: bounds → rotation `0..5` → `ERR_TILE_EMPTY` → `ERR_STRUCTURE_NOT_ROTATABLE` (`structureOwnership != PlayerOwned`).
   - Effect: Updates `structureRotation = rotation`.
4. `TerraformCarve { tileIndex }`
   - Validation order: bounds → `ERR_VOID_TERRAFORM_FORBIDDEN` (`biome == Void`) → `ERR_TILE_OCCUPIED` (`structureId != 0`) → `ERR_ELEVATION_TOO_LOW` (`elevation <= 1`) → `ERR_INSUFFICIENT_AP` (`remainingAP < 1`).
   - Effect: Decrements `elevation` by 1, decrements `remainingAP` by 1.

---

## 5. Deterministic 10-Phase Tick Ordering & Conservation Contracts

Each tick `t = 1..T` runs 10 ordered phases (framework implemented in Phase 02; full environmental physics implemented in Phase 03):

1. `EnvironmentalEventsPhase` — Applies scheduled crisis events for tick `t` sorted by `event.id` ascending.
2. `ClimatePhase` — Computes altitude lapse (`-15` per elevation tier above 1), forest cooling, volcanic/thermal heating, and solar attenuation.
3. `HydrologyPhase` — **Conserved Double-Buffered Water Accounting:**
   - **External Sources (recorded in `WaterLedger.totalSources`):** `AncientSpring` (`temperature >= 0`), `Precipitation` (non-Void unfrozen tiles), active powered `MistCondenser`, `Cistern` release (transfer from `storedWater` → `water`).
   - **Directional & Natural Outflows (Single-Pass Budget Reservation):** Each unfrozen tile (`temperature >= 0`) computes its single `availableOutflowBudget` once, so competing directions NEVER double-spend water.
     - `Aqueduct` ports: entry from `(rotation + 3) % 6`, primary exit at `rotation`, optional T-junction side exits if configured; transfers up to `80%` (`(water * 800) / 1000`) to valid lower-or-equal elevation neighbors not blocked by `StoneBarrier`.
     - `SkyBridge`: conducts water across `Void` between opposite edges `(rotation)` and `(rotation + 3) % 6`.
     - Natural gravity runoff: excess above `200` splits across strictly lower non-Void, non-Barrier neighbors. Equal-elevation flood spill: excess above `600` splits across equal-elevation neighbors.
     - **Deterministic Remainder Handling:** When splitting `amount` across `K` valid neighbors, each receives `base = amount / K` and the first `rem = amount % K` neighbors in ascending `HexDirection` (`0..5`) receive `+1`.
   - **External Sinks (recorded in `WaterLedger.totalSinks`):** `Cistern` absorption (`water` → `storedWater`), `Evaporation`, `OverflowLoss` (water clamped above `2000`).
   - **Soil Moisture Clarification:** `moisture` (`0..1000`) is a **normalized soil-saturation metric** derived from surface water presence minus evaporation—it is NOT deducted from liquid `water` volume and is tracked separately from `WaterLedger`.
   - **Accounting Invariant:** `EndLiquidWater + EndStoredWater == StartLiquidWater + StartStoredWater + totalSources - totalSinks`.
4. `EnergyPhase` — **Strictly Conserved Graph Allocation:**
   - **Shift:** Copy `tile.allocatedEnergy` → `tile.previousTickEnergy`, then zero `generatedEnergy` and `allocatedEnergy`.
   - **Generation (Intact structures only):**
     - `Waterwheel`: `400` if `water >= 300 && temperature >= 0`.
     - `SunSpire`: `(350 * effectiveSun) / 1000 + (elevation >= 3 ? 150 : 0)`.
     - `WindTurbine`: `clamp(150 + (windSpeed * 350) / 1000 + elevation * 40, 0, 600)`.
     - `ThermalSpire` adjacent to `VolcanicVent`: `250` geothermal generation.
   - **Conductivity Rules (Zero Accidental Void Bridging):**
     - Ordinary terrain does **NOT** conduct power.
     - Destroyed structures (`structureIntact == 0`) do NOT generate, consume, or conduct.
     - An intact Generator connects to immediate non-Void neighbors (`hexDist == 1`).
     - An intact `RelayPylon` connects to all non-Void tiles (and intact `SkyBridge` tiles) within `hexDist <= 2`.
     - An intact `SkyBridge` connects ONLY to its two endpoint neighbors (`rotation` and `(rotation + 3) % 6`), preventing sideways Void leakage.
   - **Conservation & Proportional Allocation (Per Connected Component, Canonical `tileIndex` Order):**
     - `totalGen = sum(tile.generatedEnergy)`
     - `totalDemand = sum(consumerDemand)` (`Settlement: 200`, `MistCondenser: 200`, `ThermalSpire: 250` unless vent-adjacent, `AncientMonolith: 400`).
     - If `totalGen >= totalDemand`: every consumer receives its exact `consumerDemand`; `componentSurplus = totalGen - totalDemand` (recorded in `EnergyLedger.unallocatedSurplus`, NEVER double-assigned to consumers).
     - If `totalGen < totalDemand`: each consumer receives `floor_zero(consumerDemand * totalGen / totalDemand)` using widened `int64` multiplication; remaining `rem = totalGen - sum(allocated)` is distributed `+1` to consumers in ascending `tileIndex` order until `rem == 0` (never exceeding any consumer's demand).
     - **Conservation Invariant:** `sum(allocatedEnergy) + unallocatedSurplus == sum(generatedEnergy)`.
5. `TerrainPhase` — Permafrost thaw, fertility growth, biome upgrades/degradation, Geothermal Mist synergy.
6. `EcologyPhase` — SeedShrine foresting/purification, double-buffered Wildfire & Invasive Blight spread.
7. `BiodiversityPhase` — Base habitat biodiversity + green-corridor BFS (`LushBiomes` + `WildlifeHabitat` + `SkyBridge`).
8. `ResourcesPhase` — Aggregate island metrics & islet connectivity count.
9. `SettlementsPhase` — Settlement stability updates, collapse tracking (`anySettlementCollapsed`), Monolith streak updates.
10. `DiscoveryAndScoringPhase` — Deterministic synergy flags, `TickSnapshot`, victory evaluation, and bounded `0..10000` scoring.

---

## 6. Bounded Integer Scoring Specification (`0..10000`)

Balance coefficients are versioned under `RuleSetVersion` (`1.0.0`). Failed runs (`victory == false`) ALWAYS receive `totalScore = 0` and `crowns = 0`.

For verified winning runs (`victory == true`):

| Component | Max Points | Exact Integer Formula (`int64` intermediate, truncate toward 0) | Zero-Denominator Rule |
|---|---|---|---|
| **Base Victory** | `4,000` | `4000` | N/A |
| **Efficiency** | `2,500` | `clamp((remainingAP * 2500) / maxAP, 0, 2500)` | If `maxAP == 0` → `2500` |
| **Biodiversity** | `1,000` | `clamp((sumBiodiversityActiveTiles * 1000) / (activeTileCount * 1000), 0, 1000)` | If `activeTileCount == 0` → `0` |
| **Vegetation Restoration** | `750` | `clamp((lushOrForestOrWetlandCount * 750) / activeTileCount, 0, 750)` | If `activeTileCount == 0` → `0` |
| **Infrastructure Preservation** | `750` | `clamp((intactPlayerAndFeatureStructures * 750) / totalPlayerAndFeatureStructures, 0, 750)` | If `total == 0` → `750` |
| **Unique Synergies** | `1,000` | `clamp(uniqueSynergyCount * 250, 0, 1000)` | `0` if none |
| **Total Score** | **`10,000`** | Sum of 6 components (mathematically bounded `[4000, 10000]`) | — |

- **Crown Thresholds:** `1 Crown >= 4,000` | `2 Crowns >= 6,800` | `3 Crowns >= 8,500`.
