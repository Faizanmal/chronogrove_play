# CHRONOGROVE — Phase 03 Prompt: Environmental Simulation Subsystems

## Role
Act as a senior simulation engineer and systems designer specializing in deterministic cellular/graph simulations in C# and TypeScript.

## Objective
Implement all 10 deterministic simulation tick phases in both C# (`unity/Assets/Chronogrove/Simulation/`) and TypeScript (`src/shared/simulation/`), encode the 3 GDD example puzzles, and prove bit-identical cross-language conformance across 20+ golden fixtures and property-based invariant fuzzing.

## Required Prior Documentation
- `AGENTS.md`
- `docs/GAME_DESIGN_DOCUMENT.md` (Section 16: Three Example Daily Puzzles)
- `docs/SIMULATION_ENGINE_SPEC.md`
- `docs/DETERMINISM_AND_REPLAY_SPEC.md`
- `docs/PHASE_02_COMPLETION_REPORT.md`

## Scope
- Full implementation of Phases 1–10 per tick: EnvironmentalEvents, Climate, Hydrology (double-buffered gravity + aqueduct/cistern/mist/flood), Energy (generation + BFS distribution + proportional brownout), Terrain, Ecology (SeedShrine, Wildfire downwind/uphill, Invasive Blight), Biodiversity (corridor BFS), Resources, Settlements & Monoliths, Discovery Synergies & Scoring.
- 20+ golden fixtures covering all 12 crisis families + edge cases + property-based fuzzer.

## Implementation Steps
1. Implement the 10 modular phase processors in `unity/Assets/Chronogrove/Simulation/Phases/` and `src/shared/simulation/phases/` using pre-allocated delta buffers.
2. Implement deterministic synergy detection (`HYDRO_CASCADE`, `COOLING_CANOPY`, `GEOTHERMAL_MIST`, `LIVING_FIREBREAK`, `WILDLIFE_CORRIDOR`, `SOLAR_RESERVE`) and 4-pillar integer scoring (`0..10000` + 1–3 Crowns).
3. Encode the 3 fully specified GDD example puzzles (*The Parched Terrace*, *Emberwind Ridge*, *The Split Meridian*) as JSON fixtures in `shared-fixtures/puzzles/` with >= 2 verified winning action sequences each.
4. Expand `shared-fixtures/golden/` to >= 20 fixtures covering all 12 crisis families, freezing/thawing, flood destruction, brownouts, wildfire spread, blight containment, SkyBridge traversal, and failure states.
5. Implement a deterministic 1,000-seed property-based fuzzer in TS (`src/shared/simulation/__tests__/invariants.prop.test.ts`) and C# EditMode asserting all conservation and bounds invariants.
6. Benchmark 91-tile (`R=5`) 12-tick execution time in both TS (`< 15 ms`) and C# (`< 3 ms`).

## Architectural Constraints
- Strict integer fixed-point math (`int32`, `SCALE = 1000`), double-buffered spatial propagation, canonical `(r, q)` iteration order.
- Zero `UnityEngine` dependencies in `Chronogrove.Simulation`.
- Zero per-tick heap allocations in C# inner loops where practical.

## Testing Requirements
- `npm run test:types`, `npm run lint`, `npm run test:unit` (all 20+ golden fixtures + 1,000-seed invariant fuzzer).
- Unity EditMode test suite passing 100% of the exact same 20+ golden fixtures with identical `tickHashes[]` and `finalStateHash`.
- Verify and tune the 3 **Candidate Solutions** in `docs/GAME_DESIGN_DOCUMENT.md` (*The Parched Terrace*, *Emberwind Ridge*, *The Split Meridian*) against the complete 10-phase engine before marking them verified.

## Acceptance Criteria
- 0 hash mismatches between C# and TypeScript across all 20+ golden fixtures.
- All 3 GDD example puzzles fail with 0 actions and win with >= 2 distinct strategies.
- Performance budgets met (`< 3 ms` C#, `< 15 ms` TS on `R=5`, 12 ticks).

## Expected Deliverables
- Complete C# & TS 10-phase simulation engines
- `shared-fixtures/puzzles/` (3 GDD puzzles) and `shared-fixtures/golden/` (20+ fixtures)
- Performance benchmark numbers in `docs/PHASE_03_COMPLETION_REPORT.md`

## Completion Report
Report exact test results, benchmark timings, any balance adjustments made to satisfy multi-strategy solvability, and Phase 04/06 readiness verdict.
