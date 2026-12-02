# CHRONOGROVE — Phase 04A Baseline Verification Report

**Date:** 2026-12-03  
**Scope:** Pre-generation simulation verification, `.meta` & Git checkpoint audit, puzzle digest completeness, complete causal-event content parity, WaterLedger accounting audit, 5,000-seed extended property testing, and reward balance analysis of the first 3 daily puzzles.

---

## 1. Repository, `.meta` & Runtime Baseline

- **Unity `.meta` Verification:** `21/21` Chronogrove directories, scripts, and assemblies have valid Unity-generated `.meta` files (`MISSING_META: 0`).
- **Recoverable Git Checkpoints:** `d746f7f` (Phase 00–02 + Phase 03A) and `d6ff1f9` (Phase 03 complete environmental simulation) committed cleanly on `main`.
- **Owner-Supplied Unity Editor EditMode Baseline:** Recorded separately as **`8 passed, 0 failed, 0 skipped` (`0.131s`)** in Unity `6000.6.10f1` Editor Test Runner.
- **Node & Python Runtimes:** Pinned Node `>= 24.0.0` (`.nvmrc` `24.18.0`, verified locally `v26.13.1`); isolated Python `3.13.11` venv at `tools/puzzle_gen/.venv` with pinned `ortools==9.15.6755`, `pydantic==2.14.4`, `pytest==9.2.0`, `jsonschema==4.26.0`.
- **Sample Preservation:** `public/Build/SampleGame.*`, `unity/Assets/Scenes/SampleScene.unity`, and `src/server/routes/api.ts` remain preserved untouched.

---

## 2. Puzzle Digest Completeness Fix & Mutation Verification

- **Gap Found:** `ScheduledEvent.duration` (added in Phase 03) was not yet included in `CG_PUZZLE_V1`.
- **Fix Applied (C# & TypeScript):** Appended `,${effDur}` to event serialization whenever `effDur !== 2` (the default duration), preserving 100% backward compatibility with Phase 02 golden fixtures while ensuring every distinct effective duration maps injectively to a distinct SHA-256 `puzzleDigest`.
- **Mutation Proof (`src/server/__tests__/phase04Baseline.test.ts`):** Tested 13 targeted single-field mutations (`rulesVersion`, `puzzleId`, `totalTicks`, `maxAP`, `seed`, `baseTemperature`, `evaporationRate`, `inventory.count`, `tile.elevation`, `tile.moisture`, `event.duration`, `event.paramA`, `objective.threshold`) — **`13/13` mutated `puzzleDigest`**.

---

## 3. Complete Causal-Event Content Parity

- Added `serializeCausalEvents` (`CG_CAUSAL_V1|...`) in both `src/shared/simulation/canonicalSerializer.ts` and `unity/Assets/Chronogrove/Simulation/CanonicalSerializer.cs`, serializing `tick,phase,eventId,eventType,sourceTileIndex,targetTileIndex,sourceStructureId,beforeValue,afterValue,reasonCode` in deterministic order.
- All **22/22** Phase 03 golden fixtures now verify exact `causalEventsHash` (SHA-256 of full event contents), not merely event counts.

---

## 4. Independent WaterLedger Accounting Audit

- Verified in `phase04Baseline.test.ts` that `WaterLedger.finalLiquidWater` and `finalStoredWater` exactly equal independent sums of `snap.tiles[i].water` and `snap.tiles[i].storedWater` on every tick, and that `finalLiquid + finalStored == initialLiquid + initialStored + externalGen + rainfall - evap - overflow`.
- Confirmed soil `moisture` (`0..1000`) is a normalized soil-saturation metric derived from surface water presence and does NOT silently remove liquid water from `WaterLedger`.

---

## 5. Extended 5,000-Seed Property-Based Fuzzer

- Executed **5,000** additional reproducible multi-crisis scenarios spanning `6`, `8`, `10`, and `12` ticks (**`45,000` simulated ticks**, combined with Phase 03's `1,000` seeds = **`49,000` total fuzzed ticks**) with dual events, multiple settlements/habitats, Void bridges, and legal action sequences: **`0` invariant or conservation violations** (`7.56s`).

---

## 6. First Three Daily Puzzles — Reward Balance & Crown Analysis

Solver analysis (`tools/puzzle_gen/cli.py analyze`) on the original 3 daily puzzles revealed:
- **Puzzle 01 (*The Parched Terrace*):** `154` distinct winning strategies discovered (`Hydro Engineer`, `Minimalist`, `Solar Architect`), `minApUsed = 2/6 AP`, `bestKnownScore = 6657`. Because `19` active tiles with `5` lush tiles naturally caps vegetation/biodiversity components well below `1750`, global `8500` is structurally unreachable on arid single-valley maps without inflating raw scores.
- **Puzzle 02 (*Emberwind Ridge*):** `125` distinct strategies (`Hydro Engineer`, `Minimalist`, `Resilience Specialist`), `minApUsed = 3/8 AP`, `bestKnownScore = 7468`.
- **Puzzle 03 (*The Split Meridian*):** Requires depth-6 multi-islet coordination (`5326` pts on verified 12/12 AP strategies); bounded depth-5 search honestly reported `EXHAUSTED` without fabricating a higher score.
- **Architectural Resolution:** Retain the raw authoritative `0..10000` score unchanged (preserving fair within-day comparison and exact replay verification), and introduce **versioned per-puzzle calibrated crown thresholds (`calibrated_v1`)** derived from verified attainable scores whenever `bestKnownScore < 8500`, guaranteeing every published puzzle has a mathematically demonstrated path to 3 Crowns.
