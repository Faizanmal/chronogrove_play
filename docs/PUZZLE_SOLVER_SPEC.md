# CHRONOGROVE — Hybrid Authoritative Puzzle Solver Specification

**Document Status:** Phase 04 Implemented (`tools/puzzle_gen/puzzle_gen/constraints.py`, `solver.py`)

---

## 1. Stage 1: OR-Tools CP-SAT Structural Pre-Filter (`constraints.py`)

- **Model:** Deterministic single-threaded CP-SAT (`num_search_workers = 1`) over binary placement variables `x[tile, struct]` enforcing ONLY **necessary conditions**:
  1. Tile occupancy (`<= 1` structure per empty tile) & Void/SkyBridge compatibility.
  2. Exact inventory caps and AP budget (`sum(AP_COSTS[st] * x) <= maxAP`).
  3. Structural power reachability (at least one legal generator/relay/bridge within `hexDist <= 2` of every Settlement/Monolith objective).
  4. Bridge existence when `AllIsletsConnected` is required on disconnected active tiles.
- **Soundness:** Relaxations omit tick-by-tick hydrology, evaporation, wildfire spread, and thermal thawing. Therefore:
  - `INFEASIBLE` → **mathematically guaranteed structurally impossible** (safe early rejection).
  - `FEASIBLE` → **necessary but NOT sufficient**; candidate proceeds to the authoritative simulation solver.

---

## 2. Stage 2: Hybrid Authoritative Solver (`solver.py`)

1. **Exact Exhaustive Search (`solve_exhaustive_small`):** Evaluates all bounded valid combinations up to `max_depth` on small puzzles (`R=1..2`), returning `PROVEN_OPTIMAL` or `PROVEN_INFEASIBLE` within the stated depth bound.
2. **Constraint-Guided Beam Search + Archetype-Banning Diversity Search (`solve_hybrid`):**
   - Seeds beam with `[]` and CP-SAT structural hint, expands focused high-leverage placements (within `hexDist <= 2` of landmarks/hazards/chasm edges), evaluates batches via persistent `SimulationGateway.evaluate_batch(...)`, and ranks by multi-objective heuristic fitness.
   - Once an initial solution is found, runs secondary diversity beams banning primary structure archetypes (e.g. banning `Waterwheel` or `SunSpire`) to uncover meaningfully distinct strategies.
   - Records closest-to-winning invalid attempt as `plausibleFail` for failure explainability testing.

---

## 3. Strict Result Classification (`SolverStatus`)

| Status | Meaning |
|---|---|
| `PROVEN_OPTIMAL` | Exhaustive search over bounded space proved no higher-scoring solution exists within bound. |
| `FEASIBLE_FOUND` | At least one valid solution found without optimization sweep. |
| `BEST_KNOWN` | Heuristic beam/diversity search found verified winning solution(s); global optimality is NOT claimed. |
| `PROVEN_INFEASIBLE` | CP-SAT necessary-condition model or exhaustive search proved impossibility. |
| `EXHAUSTED` | Heuristic beam search exhausted its candidate frontier without finding a win (NOT proof of impossibility). |
| `TIMEOUT` | Search budget expired before completion (NOT proof of impossibility). |
| `UNKNOWN` | Search terminated without conclusive status. |
