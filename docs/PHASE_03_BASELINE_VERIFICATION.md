# CHRONOGROVE — Phase 03A Baseline Verification Report

**Date:** 2026-12-02  
**Scope:** Pre-Phase-03B repository hygiene, `.meta` verification, identifier grammar standardization, SHA-256 boundary test readiness, and Phase 02 regression baseline.

---

## 1. Unity `.meta` & Monorepo Hygiene Audit

- **Chronogrove Asset & Script Metadata Check:** Audited `unity/Assets/Chronogrove` recursively (`19` directories/scripts/assemblies): **`19/19` have valid Unity-generated `.meta` files (`MISSING_META: 0`)**.
- **Single Monorepo Tracking:** Root `.git` tracks `unity/Assets/`, `unity/Packages/`, and `unity/ProjectSettings/` cleanly with `0` leaked files from `Library/`, `Temp/`, `Logs/`, `Gzip/`, `UserSettings/`, `.csproj`, or `.slnx`.
- **Preserved Sample Baseline:** `public/Build/SampleGame.*`, `unity/Assets/Scenes/SampleScene.unity`, `unity/Assets/Scripts/*`, and `src/server/routes/api.ts` remain intact and unmodified.
- **Recoverable Git Baseline:** Created initial monorepo baseline commit on `main` prior to Phase 03B changes.

---

## 2. Identifier Grammar Standardization

- **Discrepancy Identified:** `docs/PHASE_02_ARCHITECTURE_CORRECTIONS.md` row G listed `^[A-Za-z0-9_-]{1,64}$`, whereas `docs/DETERMINISM_AND_REPLAY_SPEC.md`, all 5 JSON schemas (`shared-fixtures/schemas/*.json`), `src/shared/simulation/canonicalSerializer.ts`, and `unity/Assets/Chronogrove/Simulation/CanonicalSerializer.cs` standardized on `^[A-Za-z0-9._-]{1,64}$` (required for SemVer `rulesVersion` like `1.0.0` while excluding all canonical delimiters `|`, `,`, `;`, `:`, and whitespace).
- **Resolution:** Updated `docs/PHASE_02_ARCHITECTURE_CORRECTIONS.md` to match `^[A-Za-z0-9._-]{1,64}$` uniformly across docs, schemas, TypeScript, and C#.

---

## 3. Runtime & Toolchain Verification

- **Pinned Node (`package.json` / `.nvmrc`):** `engines.node >= 24.0.0`, `.nvmrc` = `24.18.0`.
- **Local Verified Runtime:** Node `v26.13.1`, npm `11.20.0`, Python `3.13.11`, Unity `6000.6.10f1`, Unity bundled `.NET SDK 8.0.318`.
- **Unity Editor Process Status:** `unity\Temp\UnityLockfile` is held by open Unity Editor (`PID 20132`). Per safety constraints, user processes are not terminated.

---

## 4. Phase 02 Regression Baseline (Separate Test Counts Maintained)

| Test Suite | Runner | Result | Notes |
|---|---|---|---|
| TypeScript Type Check | `npm run test:types` (`tsc --build`) | **PASS** (exit `0`) | Zero errors |
| ESLint (Portable) | `npm run lint` (`eslint "src/**/*.{ts,tsx}"`) | **PASS** (exit `0`) | Zero errors/warnings |
| TypeScript Unit & Golden | `npm run test:unit` | **25 passed, 0 failed** | 5 golden + 10 invalid + kernel tests |
| Standalone C# Conformance | Unity `.NET SDK 8.0.318` harness | **20 passed, 0 failed** | Exact repo `Shared/*.cs` + `Simulation/*.cs` |
| Actual Unity Editor EditMode | Unity `6000.6.10f1` Test Runner (owner-reported) | **7 passed, 0 failed, 0 skipped** (`0.102s`) | Separate from standalone C# count; covers all 7 `[Test]` methods in `KernelDeterminismTests.cs` |

---

## 5. Phase 03B Entry Verdict

**GO** — Baseline verified, `.meta` complete, identifier grammar unified, and recoverable Git baseline established.
