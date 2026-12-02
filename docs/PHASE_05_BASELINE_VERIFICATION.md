# CHRONOGROVE — Phase 05A Baseline Verification

**Date:** 2026-12-03  
**Phase:** Phase 05A — Pre-Art-Pipeline Baseline Verification & Corrections  
**Unity Version:** `6000.6.10f1` (URP `17.6.0`)

---

## 1. Phase Sequencing Correction

`docs/PHASE_04_COMPLETION_REPORT.md` previously misstated Phase 05 as Devvit backend development. This has been corrected to align strictly with [`docs/IMPLEMENTATION_ROADMAP.md`](file:///j:/Hackathons/Devpost/play-chronogrove/docs/IMPLEMENTATION_ROADMAP.md):
- **Phase 05:** Premium Art Direction, Original 3D Assets & Visual Engineering Pipeline
- **Phase 06:** Interactive 3D World Rendering
- **Phase 07:** Gameplay Interaction & UI/UX
- **Phase 08:** Daily Crises, Chain Reactions & Early Web Deployment
- **Phase 09:** Authoritative Devvit Backend & Persistence

---

## 2. Verification Checklist (Items 1–9)

| # | Check | Verified Result | Notes / Action |
| :---: | :--- | :--- | :--- |
| 1 | **Unity Editor EditMode Results** | Baseline `8/8` passed (`0.131s`) recorded; lockfile active | User's Unity `6000.6.10f1` Editor holds `unity\Temp\UnityLockfile`; never terminated. Updated `KernelDeterminismTests.cs` (`causalEventsHash`) was compiled and passed via standalone `.NET 8.0.318` (`140/140`); user should click **Run All** in Unity Test Runner for in-Editor confirmation. |
| 2 | **Unity `.meta` Completeness** | `0` missing `.meta` files across `unity/Assets/Chronogrove/` | Verified via recursive filesystem audit before Phase 05 asset creation. |
| 3 | **Recoverable Git Checkpoint** | Phase 04 committed cleanly on `main` | Clean rollback boundary established prior to adding Phase 05 art assets. |
| 4 | **Node Runtime Verification** | `v26.13.1` active (`.nvmrc` pins `24.18.0`, `package.json` requires `>= 24.0.0`) | All TS typecheck, ESLint, Node native test runner (`59/59`), and Vite build pass on `v26.13.1`. Exact `.nvmrc` `24.18.0` is not installed on this workstation (non-blocking). |
| 5 | **Phase 03 vs Phase 04 Balance Discrepancies** | Reconciled | Phase 03 hand-authored puzzles (`daily-01`, `daily-02`, `daily-03`) score `6657`, `7468`, and `5326` respectively due to board-wide vegetation/biodiversity normalization on compact `R=2..3`, `6..8`-tick crisis maps. Raw simulation scoring was preserved unchanged; per-puzzle `calibrated_v1` crown thresholds resolve attainability. |
| 6 | **Epistemic Honesty (Optimality Claims)** | Audited & enforced | All hybrid beam-search results carry `SolverStatus.SATISFIABLE_HEURISTIC` or `EXHAUSTED` (never `PROVEN_OPTIMAL` or `PROVEN_INFEASIBLE`). Only bounded exact exhaustive search (`solve_exhaustive_small`) emits `PROVEN_OPTIMAL` / `PROVEN_INFEASIBLE`. |
| 7 | **Calibrated Crown Contract (`calibrated_v1`)** | Versioned & specified | Every puzzle in `content/puzzles/*.json` and `content/manifests/catalogue.manifest.json` carries `crownThresholds: { mode: "calibrated_v1", crown1, crown2, crown3 }` with `crown1 < crown2 < crown3 <= bestKnownScore`. Phase 08/09 client & server will compute crowns using puzzle metadata thresholds when present, falling back to global `(4500, 6800, 8500)`. |
| 8 | **C# Solution Replay Coverage** | `140 / 140` passed (`0` failed, `2.06s`) | Standalone `.NET 8.0.318` compiled exact repo `Chronogrove.Shared` + `Chronogrove.Simulation` sources and verified: `5` Phase 02 golden, `10` negative invalid, `22` Phase 03 golden (with `causalEventsHash`), and the top verified solution for all `103 / 103` published catalogue puzzles (`puzzleDigest`, `victory=true`, `totalScore`, `finalStateHash`, `finalResultHash`). Note: secondary solutions (`solutions[1..4]`) were verified in TS during generation and remain stored in `tools/puzzle_gen/private_evidence/`. |
| 9 | **Content vs Solver Evidence Separation** | Clean (`0` leaks across `108` files) | `content/` contains zero winning actions, solver logs, or private evidence; enforced automatically by `catalogueConformance.test.ts` and `audit_content_leakage`. |

---

## 3. External Tooling Audit (Phase 05)

- **Blender:** **Not installed** (`Get-Command blender` empty; `C:\Program Files\Blender Foundation` absent).
  - *Honest Strategy:* Implement reproducible Blender `bpy` pipeline scripts in `tools/art_pipeline/blender/` (with exact installation and CLI instructions) **AND** implement a pure-Python deterministic procedural 3D mesh generator in `tools/art_pipeline/generators/` (using `Python 3.13.11` + `numpy`) that produces real, beveled, multi-part, UV-mapped, multi-material `.obj` + `.mtl` production 3D models directly in `unity/Assets/Chronogrove/Art/Models/` right now.
- **Local AI 3D Models (TRELLIS.2 / Hunyuan3D):** **Not installed / no local model weights or external API credentials configured.**
  - *Honest Strategy:* Do not invent or fabricate AI-generated outputs. Produce original procedural companion prototypes for **Mossback**, **Ripple**, and **Ember** with full concept specifications in `docs/COMPANION_ART_SPEC.md`, clearly labeled as procedural prototypes (`ProceduralPrototype`) ready for optional future sculpt/retopo upgrades.
- **Unity `6000.6.10f1` URP `17.6.0`:** Verified in `unity/Packages/manifest.json`.
