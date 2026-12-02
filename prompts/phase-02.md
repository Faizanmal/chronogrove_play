# CHRONOGROVE — Phase 02 Prompt: Deterministic Simulation Kernel

## Role
Act as a senior gameplay systems engineer and distributed determinism specialist proficient in pure C# (.NET Standard 2.1) and strict TypeScript (Node.js 24+).

## Objective
Implement the foundational, bit-identical deterministic simulation kernel in both C# (`unity/Assets/Chronogrove/Simulation/`) and TypeScript (`src/shared/simulation/`), along with shared JSON schemas and initial golden conformance fixtures.

## Required Prior Documentation
Read before writing code:
- `AGENTS.md`
- `docs/SIMULATION_ENGINE_SPEC.md`
- `docs/DETERMINISM_AND_REPLAY_SPEC.md`
- `docs/UNITY_ARCHITECTURE.md`

## Scope
- Pure integer fixed-point math (`SCALE = 1000`), hex axial coordinate system, canonical `(r, q)` tile indexing, Mulberry32 `uint32` PRNG, core state types (`TileState`, `EnvironmentState`, `PuzzleDefinition`, `PlayerAction`, `SimulationResult`), action validation & application (`ApplyActions`), canonical pipe-delimited serialization, and SHA-256 `stateHash`.
- Do NOT implement the full 10 environmental tick physics yet (stub the tick loop cleanly for Phase 03).

## Implementation Steps
1. Create `shared-fixtures/schemas/` with `puzzle-definition.schema.json`, `action-sequence.schema.json`, and `simulation-result.schema.json`.
2. Create Unity `.asmdef` files:
   - `unity/Assets/Chronogrove/Shared/Chronogrove.Shared.asmdef` (no UnityEngine ref)
   - `unity/Assets/Chronogrove/Simulation/Chronogrove.Simulation.asmdef` (refs `Chronogrove.Shared` only, NO `UnityEngine`)
   - `unity/Assets/Chronogrove/Tests/EditMode/Chronogrove.Tests.EditMode.asmdef`
3. Implement C# kernel types, `HexCoord`, `DeterministicRng` (Mulberry32), `ActionValidator`, `ActionApplier`, `CanonicalStateHasher` (SHA-256), and `SimulationEngine` skeleton.
4. Implement the exact TypeScript mirror in `src/shared/simulation/` (`hex.ts`, `rng.ts`, `types.ts`, `actions.ts`, `hasher.ts`, `engine.ts`, `index.ts`).
5. Create 5 initial golden fixtures in `shared-fixtures/golden/` testing: Mulberry32 vectors (`seed=123456789`), hex distances/neighbors, valid placement/rotation/carve actions, budget/inventory rejection, and identical `stateHash`.

## Architectural Constraints
- Zero `UnityEngine` references in `Chronogrove.Shared` and `Chronogrove.Simulation`.
- Zero `float`/`double` arithmetic anywhere in simulation code; use `Math.trunc(a / b) | 0` and `Math.imul` in TypeScript.
- Follow `AGENTS.md` TypeScript style: `type` over `interface`, named exports, zero type casts (`as`).
- Do not modify `public/Build/SampleGame.*` or existing sample scripts.

## Testing Requirements
- TypeScript tests in `src/shared/simulation/__tests__/kernel.test.ts` run via `npm run test:unit`.
- C# EditMode tests in `unity/Assets/Chronogrove/Tests/EditMode/KernelDeterminismTests.cs`.
- Run `npm run test:types` and ESLint (`npx eslint "src/**/*.{ts,tsx}"`).

## Acceptance Criteria
- Both C# and TypeScript produce identical first-5 Mulberry32 outputs for `seed = 123456789`.
- All 5 golden fixtures produce bit-identical SHA-256 `stateHash` in TypeScript and C#.
- Invalid actions (out of bounds, over AP, immutable tile, non-Void SkyBridge) are deterministically rejected with matching error codes.

## Expected Deliverables
- `shared-fixtures/schemas/*.json` and 5 starter `shared-fixtures/golden/*.json`
- `unity/Assets/Chronogrove/Shared/`, `Simulation/`, `Tests/EditMode/`
- `src/shared/simulation/` + unit tests
- `docs/PHASE_02_COMPLETION_REPORT.md`

## Completion Report
Summarize created files, exact test command outputs (C# & TS), verified Mulberry32 vectors, any edge cases discovered, and Phase 03 readiness verdict.
