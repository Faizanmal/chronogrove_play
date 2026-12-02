# CHRONOGROVE — Phase 04 Prompt: Procedural Puzzle Generator & Mathematical Solver

## Role
Act as an operations research engineer, procedural content generation specialist, and Python/TypeScript systems developer.

## Objective
Build the offline Python (`3.13`) procedural puzzle generator, Google OR-Tools CP-SAT structural pre-filter, exact-kernel beam/evolutionary solver, strategy-diversity verifier, exploit detector, and verified fallback/rolling puzzle packs bundled for Chronogrove.

## Required Prior Documentation
- `AGENTS.md`
- `docs/PUZZLE_GENERATION_SPEC.md`
- `docs/SIMULATION_ENGINE_SPEC.md`
- `docs/GAME_DESIGN_DOCUMENT.md`
- `docs/PHASE_03_COMPLETION_REPORT.md`

## Scope
- Offline Python package in `tools/puzzle_gen/` + lightweight Node CLI wrapper (`tools/sim-cli.ts`) so Python verifies candidates against the exact authoritative TypeScript simulation kernel (`src/shared/simulation/`).
- Curated + generated verified puzzle packs exported to `src/shared/puzzles/`.

## Implementation Steps
1. Create `tools/sim-cli.ts` accepting JSON `{ puzzle, actions }` via stdin/batch file and returning exact `SimulationResult` JSON from `src/shared/simulation/`.
2. Initialize `tools/puzzle_gen/` (`pyproject.toml`, `requirements.txt` with `ortools`, `pytest`, `jsonschema`) and implement:
   - `terrain_gen.py`: deterministic Mulberry32 islet masking, elevation gradient sculpting, feature/hazard placement.
   - `cpsat_filter.py`: Google OR-Tools CP-SAT structural feasibility check (water/power/hazard cuts).
   - `solver.py`: exact-kernel beam + local search finding `minAP`, `bestScore`, and diverse alternative strategies (Jaccard `< 0.55`).
   - `auditor.py`: 0-action failure check, spam-exploit detector, difficulty estimator (`1..10`), and topology duplicate filter.
   - `cli.py`: generates and validates N-day packs across all 12 crisis families.
3. Generate and verify:
   - `src/shared/puzzles/fallbackPack.ts`: 14 guaranteed-valid puzzles (FTUE + all 12 crisis families + Weekly Boss) with >= 2 verified `referenceActions[]` each.
   - `src/shared/puzzles/season01Pack.ts`: 30-day rolling schedule matching Monday–Sunday difficulty rhythm.
4. Add TypeScript unit test `src/shared/puzzles/__tests__/packs.test.ts` validating every bundled puzzle fails at 0 actions and passes every bundled reference solution.

## Architectural Constraints
- Never run Python or OR-Tools at Devvit runtime; all runtime artifacts are static validated TypeScript/JSON modules.
- Every exported puzzle MUST conform to `shared-fixtures/schemas/puzzle-definition.schema.json`.
- Do not commit Python `.venv/` or `__pycache__/`.

## Testing Requirements
- `pytest` in `tools/puzzle_gen/tests/`.
- `npm run test:types`, `npx eslint "src/**/*.{ts,tsx}"`, and `npm run test:unit` (including `packs.test.ts`).

## Acceptance Criteria
- 100% of puzzles in `fallbackPack.ts` (14) and `season01Pack.ts` (30) fail with 0 actions, pass with >= 2 distinct strategies, reach 3-Crown threshold (`>= 8500`), and pass exploit/duplicate checks.

## Expected Deliverables
- `tools/sim-cli.ts`, `tools/puzzle_gen/`
- `src/shared/puzzles/fallbackPack.ts`, `src/shared/puzzles/season01Pack.ts`, tests
- `docs/PHASE_04_COMPLETION_REPORT.md`

## Completion Report
Include generator throughput stats, difficulty distribution across the 30-day pack, `pytest` and `npm run test:unit` outputs, and Phase 08 readiness verdict.
