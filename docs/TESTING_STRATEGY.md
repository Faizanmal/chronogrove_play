# CHRONOGROVE — Testing & Quality Assurance Strategy

**Document Status:** Phase 01 Baseline Specification  
**Core Mandate:** Never fabricate passing tests. Every phase must prove its acceptance criteria via automated, reproducible checks.

---

## 1. Test Pyramid & Toolchain

| Layer | Framework / Runner | Location | Target Runtime |
|---|---|---|---|
| **C# Pure Simulation Unit Tests** | Unity Test Framework (`1.8.0`) EditMode | `unity/Assets/Chronogrove/Tests/EditMode/` | `< 5s` |
| **TypeScript Simulation & Backend Unit Tests** | Node.js native test runner (`npm run test:unit`) | `src/**/*.test.ts` | `< 3s` |
| **Cross-Language Golden Conformance** | Both Unity EditMode + Node `test:unit` reading shared JSON | `shared-fixtures/golden/*.json` | `< 5s` |
| **Property-Based Simulation Tests** | Deterministic seeded fuzzing (1,000+ random boards/actions) in TS & C# | `src/shared/simulation/*.prop.test.ts` & EditMode | `< 10s` |
| **Python Puzzle Generator & Solver Tests** | `pytest` | `tools/puzzle_gen/tests/` | `< 15s` |
| **Unity PlayMode Integration Tests** | Unity Test Framework PlayMode | `unity/Assets/Chronogrove/Tests/PlayMode/` | `< 30s` |
| **Redis & Scheduler Integration Tests** | In-memory Redis mock / `@devvit/test` harness | `src/server/**/*.test.ts` | `< 5s` |
| **Browser / WebGL Smoke & Responsive Tests** | Local Vite preview / Playwright (desktop + mobile viewport emulation) | Phase 08 & Phase 18 QA | `< 60s` |
| **Real Reddit Playtest Verification** | `npm run dev` (`devvit playtest`) on `r/play_chronogrove_dev` | Phase 08, 10, 18, 19 | Manual + Checklist |

---

## 2. Specific Test Mandates

### 2.1 Cross-Language Determinism (Zero Drift Gate)
- Every PR modifying `unity/Assets/Chronogrove/Simulation/` or `src/shared/simulation/` MUST run all `shared-fixtures/golden/*.json` fixtures on **both** runtimes and verify:
  - Identical `victory` boolean
  - Identical `scoreBreakdown` fields
  - Identical `synergies[]`
  - Identical `tickHashes[]` on every tick `1..T`
  - Identical final SHA-256 `stateHash`

### 2.2 Property-Based Invariant Testing
- Seeded fuzzer generates 1,000 valid random `(island, actions)` pairs per run and asserts on every tick:
  - All tile metrics within legal integer bounds (no NaN, no negative water/moisture/energy/biodiversity, no integer overflow).
  - `Void` tiles without `SkyBridge` remain strictly zeroed.
  - Water conservation ceiling holds.
  - Idempotent re-execution (`Run(p, a) == Run(p, a)`).

### 2.3 Puzzle Solvability & Exploit Regression
- Every bundled puzzle in `src/shared/puzzles/` is tested automatically by `npm run test:unit`:
  - `actions = []` MUST fail (`victory == false`).
  - Every `referenceActions[]` entry MUST win (`victory == true`) with `spentAP <= maxAP`.
  - At least 2 distinct strategies verified for each daily puzzle.

### 2.4 Backend Security, Redis & Scheduler Idempotency
- Verify duplicate `X-CG-Request-Id` returns cached response without double-incrementing streaks or votes.
- Verify tampered client payloads (fake `score`, invalid `tileIndex`, `actions.length > 64`, forged `username`) are rejected with `400` / ignored.
- Verify calling `dailyRollover` 5 times concurrently/sequentially for the same `dayKey` mutates `WorldState` and writes `ChronicleEntry` **exactly once**.
- Verify spoiler gate returns `403 SPOILER_LOCKED` until solved or `/gallery/unlock` is called.

### 2.5 Mobile Performance, Accessibility & Human Playtesting
- **Mobile Performance Target (Phase 18):** Sustained `>= 30 FPS` (`>= 60 FPS` desktop), `< 256 MB` WASM heap, initial WebGL bundle `<= 25 MB`, inline splash load `< 1s`.
- **Accessibility Audit:** Keyboard-only navigation test on desktop, colorblind simulation check (deuteranopia/protanopia/tritanopia), minimum `44×44 px` touch targets on mobile, Reduced Motion verification.
- **Human Gameplay Testing (Phase 08 & Phase 18):** Unassisted 60-second FTUE test with fresh playtesters—verify players complete their first water connection and simulation run without external verbal instructions.

---

## 3. Baseline Command Hygiene Note (Windows Audit Finding)
During Phase 01 repository audit, we observed that `package.json`'s `"lint": "eslint 'src/**/*.{ts,tsx}'"` fails on Windows shells because single quotes are passed literally to ESLint. Until `package.json` is safely updated (or invoked cross-platform), agents on Windows should verify linting with `npx eslint "src/**/*.{ts,tsx}"` alongside `npm run test:types` and `npm run test:unit`.
