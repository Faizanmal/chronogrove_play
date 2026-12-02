# CHRONOGROVE — Shared Cross-Language Schemas & Test Fixtures

This directory is the **single source of truth** consumed by both:
- **TypeScript (`src/shared/simulation/`)** via `npm run test:unit`
- **C# (`unity/Assets/Chronogrove/Simulation/`)** via Unity EditMode Test Runner

## Layout
- `schemas/` — Strict JSON Schema (Draft 2020-12) definitions for `PuzzleDefinition`, `ActionSequence`, `PlanningState`, `SimulationState`, and `SimulationResult`.
- `golden/` — Five foundational cross-language golden fixtures whose expected state values, canonical strings, and SHA-256 digests were independently derived from `docs/DETERMINISM_AND_REPLAY_SPEC.md` and `docs/SIMULATION_ENGINE_SPEC.md`.
- `invalid/` — Negative fixtures verifying deterministic rejection, zero partial state mutation, and exact `ActionErrorCode` parity across both C# and TypeScript.

## Rules
- All identifiers match `^[A-Za-z0-9._-]{1,64}$`.
- All gameplay numbers are signed 32-bit integers (`int32`, `SCALE = 1000`); PRNG seeds/states are unsigned 32-bit integers (`0..4294967295`).
- All JSON DTOs remain flat and `UnityEngine.JsonUtility`-compatible (explicit arrays, no dynamic string-keyed maps).
