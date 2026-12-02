# CHRONOGROVE — Procedural Puzzle Intelligence & Validation Specification

**Document Status:** Phase 01 Baseline Specification  
**Offline Tooling Runtime:** Python `3.13` (`tools/puzzle_gen/`)  
**Runtime Delivery:** Pre-validated deterministic JSON packs bundled into Devvit (`src/shared/puzzles/`) + optional runtime modifier overlay from `WorldState`.

---

## 1. Architectural Strategy: Offline Intelligence, Deterministic Runtime

Running a heavy constraint solver inside a 30-second Devvit serverless HTTP request risks timeouts and nondeterminism. Chronogrove uses a **two-tier architecture**:
1. **Offline Python Generation & Verification Pipeline (`tools/puzzle_gen/`):** Generates candidate islands, solves them with mathematical optimization (Google OR-Tools CP-SAT + A*/Beam search over the exact simulation kernel), measures strategy diversity, detects exploits, and exports cryptographically signed/hashed JSON puzzle packs (`PuzzlePackV1`).
2. **Runtime World-State Composition (`src/server/services/dailyService.ts`):** At daily rollover, selects a verified puzzle matching the day-of-week difficulty tier and the subreddit's active `WorldState` modifiers, then runs a fast (`< 15 ms`) TypeScript simulation verification check against the puzzle's bundled reference solution(s) before publishing. If any modified variant fails verification, the server automatically falls back to the guaranteed-valid base puzzle or curated fallback pack.

---

## 2. Deterministic Terrain & Archipelago Generation

Given `(seed: uint32, radius: int, family: CrisisFamily, worldModifiers)`:
1. **Islet Masking (Graph-Based):**
   - Uses Mulberry32 PRNG + cellular smoothing to carve `1` (single island, `R=3`) or `2–3` floating islets (`R=4–5`) separated by `1`-tile `Void` chasms (guaranteed bridgeable by `SkyBridge`).
   - Validates reachability via BFS: every non-Void islet must be at `hexDist <= 2` from at least one other islet.
2. **Elevation & Hydrology Skeleton:**
   - Places `1–2` `AncientSpring` tiles on ridge peaks (`Elevation 3–4`), carves a monotonic downhill elevation gradient toward `Settlement` basins (`Elevation 1–2`) using a randomized shortest-path terrain sculptor so gravity water flow is physically intuitive.
3. **Feature & Hazard Placement:**
   - Places `Settlements`, `WildlifeHabitats`, `VolcanicVents`, or `AncientMonoliths` with minimum hex-distance constraints (`dist >= 2` from springs so the puzzle is never trivially pre-solved at 0 AP!).
   - Verifies **Non-Triviality Invariant:** Running `Simulate(puzzle, actions=[])` (0 actions) MUST result in `victory == false`!

---

## 3. Mathematical Solvability & Multi-Strategy Verification

### Stage A: Graph & CP-SAT Structural Pre-Filter (OR-Tools)
Before expensive full-kernel search, a fast **Google OR-Tools CP-SAT** model checks necessary structural feasibility:
- **Water Flow Cut:** Can a valid Aqueduct/Cistern/Bridge subgraph connect springs/condensers to required water consumers within `maxAP`?
- **Power Connectivity Cut:** Can generators + Relay Pylons cover all Settlements/Monoliths within `maxAP`?
- **Hazard Cut:** Can Stone Barriers or moisture corridors separate ignition/blight origins from protected habitats?
- Rejects mathematically impossible boards in `< 20 ms`.

### Stage B: Exact Kernel Solver (Beam Search + Evolutionary Local Search)
Because full 10-phase chain reactions (e.g., *Waterwheel → MistCondenser → SeedShrine → Forest Cooling*) are non-linear across ticks, the Python verifier executes the **exact authoritative simulation** (via Node.js CLI bridge to `src/shared/simulation` or a conformance-verified Python mirror):
- Finds **minimum-AP winning solution** (`minAP`) and **maximum-score winning solution** (`bestScore`).
- Runs **Strategy Diversity Search**: iteratively forbids the dominant structure types of Solution 1 (e.g., ban `Waterwheel` or ban `SunSpire`) and searches again.
- **Acceptance Gate for Publication:**
  1. `0-action` run MUST fail (`victory == false`).
  2. `minAP <= maxAP - 1` (leaves at least 1 AP headroom for optimization/Remix).
  3. At least **`>= 2` distinct winning strategies** (Jaccard similarity of placed `(tileIndex, structureType)` sets `< 0.55`, or different primary energy/water archetype).
  4. `bestScore >= 8500` (3-Crown threshold is mathematically reachable).

---

## 4. Difficulty Estimation, Exploit Detection & Duplicate Prevention

- **Difficulty Score (`1..10`):** Composite metric derived from:
  - `minAP / maxAP` tightness ratio
  - Number of coupled subsystems required (`1` = Monday, `2` = Tue–Wed, `3+` = Thu–Sun)
  - Solution density (% of random valid AP-budget configurations that win; target `< 0.5%` for mid-week, `< 5%` for Monday).
- **Exploit Detection:**
  - Automatically tests **spam patterns** (e.g., all-SunSpire, all-Aqueduct, wall-off-everything) and flags puzzles where a single structure type solves the board with `> 9000` points.
  - Verifies no infinite resource loop or integer overflow occurs across `T` ticks.
- **Duplicate & Similarity Filter:**
  - Computes a canonical **Board Topology Fingerprint** (islet shape + feature distance vector + crisis family). Rejects candidates with cosine similarity `> 0.88` to any puzzle scheduled within the past 30 days.

---

## 5. World-Dependent Compatibility & Curated Fallback Packs

- Every puzzle declares `compatibleWorldTags[]` (e.g., `["any"]`, `["post_flood_cistern"]`, `["ash_fertile"]`, `["sky_roots"]`).
- When a World Council vote activates a modifier (e.g., `+1 free StoneBarrier`), the runtime `dailyService` applies the modifier and immediately verifies the bundled `referenceActions[]` still wins AND `0-action` still fails.
- **Curated Fallback Pack (`src/shared/puzzles/fallbackPack.ts`):** 14 hand-tuned, mathematically verified puzzles (covering all 12 crisis families + FTUE + Weekly Boss) are always compiled directly into the server bundle so the game can NEVER fail to serve a playable daily puzzle.

---

## 6. AI-Assisted Content Proposals & Human Approval Gate (Phase 17)

When using LLMs/AI offline to propose creative crisis themes, narrative dispatches, or puzzle layouts:
1. AI outputs MUST conform strictly to `puzzle-definition.schema.json`.
2. Every AI-proposed puzzle passes through the exact same **deterministic solver + exploit detector + diversity gate** as procedural puzzles.
3. Unverified AI proposals are NEVER published to live subreddits. Approved packs enter a versioned `content/approved/` manifest reviewed by a human maintainer before bundling.
