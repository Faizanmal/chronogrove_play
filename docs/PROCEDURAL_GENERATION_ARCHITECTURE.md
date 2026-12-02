# CHRONOGROVE — Procedural Puzzle Generation Architecture

**Document Status:** Phase 04 Implemented (`tools/puzzle_gen/` + `tools/sim-gateway.ts`)

---

## 1. Single-Ruleset Architecture

Chronogrove strictly avoids implementing a third conflicting simulation engine in Python:

```
┌───────────────────────────────────────────────┐
│  Python Offline Intelligence (tools/puzzle_gen)│
│  • Terrain & 12-Family Scenario Generator      │
│  • OR-Tools CP-SAT Structural Pre-Filter       │
│  • Hybrid Authoritative Solver (Beam/Exhaust)  │
│  • Diversity, Pareto, Difficulty, Hints, QG    │
│  • Daily Content Director & Leakage Auditor    │
└──────────────────────┬────────────────────────┘
                       │ Persistent JSONL IPC (stdin/stdout)
┌──────────────────────▼────────────────────────┐
│  Authoritative TS Gateway (tools/sim-gateway)  │
│  • Exact src/shared/simulation/ 10-Phase Kernel│
│  • Single & Batched Evaluation + SHA-256       │
└──────────────────────┬────────────────────────┘
                       │ Cross-Language Verification
┌──────────────────────▼────────────────────────┐
│  Pure C# Simulation (Chronogrove.Simulation)   │
│  • Independent Replay of Published Evidence    │
└───────────────────────────────────────────────┘
```

---

## 2. Package Layout & Artifact Separation

- **Generator Package:** `tools/puzzle_gen/` (isolated venv `tools/puzzle_gen/.venv`, pinned `requirements.lock.txt`).
- **Player-Facing Puzzles (Public):** `content/puzzles/<puzzleId>.json` — contains ONLY `puzzle` and display `metadata` (title, family, dispatch, difficulty tier, calibrated crown thresholds, `puzzleDigest`). **Zero winning action sequences or solver logs.**
- **Runtime-Safe Manifests (Public):** `content/manifests/catalogue.manifest.json`, `content/calendars/launch-30-days.json`, `content/calendars/weekly-finales.json`, `content/fallback/emergency-14.json`, `content/world-variants/branching-sample.json`.
- **Private Validation Evidence (Offline / Server-Only):** `tools/puzzle_gen/private_evidence/<puzzleId>.evidence.json` + resumable `checkpoint.jsonl`. Never copied into `public/`, `dist/client/`, or `unity/Assets/StreamingAssets/`.
