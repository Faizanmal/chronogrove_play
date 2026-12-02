# CHRONOGROVE — Progressive Solver-Derived Hint Engine Specification

**Document Status:** Phase 04 Implemented (`tools/puzzle_gen/puzzle_gen/intelligence.py::generate_progressive_hints`)

---

## 1. Six-Level Progressive Hint Ladder

Every hint is derived strictly from real authoritative simulation outcomes (zero-action diagnostic failure + verified solver evidence), never invented narrative text:

| Level | Kind | Description | Affects Independent Leaderboard? |
|---|---|---|---|
| **1** | `failing_objective` | Names the exact failing objective ID and deterministic `failureReason` from zero-action replay. | No (diagnostic clarity) |
| **2** | `responsible_system` | Identifies the environmental subsystem driving failure (Hydrology/Energy, Wildfire/Ecology, SkyBridge connectivity, etc.). | No (conceptual nudge) |
| **3** | `relevant_region` | Points to the axial coordinate `(q, r)` neighborhood of the failing landmark. | Yes (marks run Assisted) |
| **4** | `construction_category` | Suggests a high-leverage structure category used in a verified solution (e.g., `SunSpire`, `Waterwheel`). | Yes (marks run Assisted) |
| **5** | `interaction_opportunity` | Hints at an achievable chain-reaction synergy (e.g., `COOLING_CANOPY`, `HYDRO_ELECTRIC_CASCADE`). | Yes (marks run Assisted) |
| **6** | `explicit_single_action` | Reveals a single concrete placement `(structureType, (q, r))` only when explicitly requested. | Yes (marks run Assisted) |

## 2. Security & Anti-Leakage Boundary
- Complete solution sequences and Level 4–6 hint evidence are stored exclusively in offline `tools/puzzle_gen/private_evidence/` (and server-side Redis in Phase 09+), NEVER shipped in player-facing `content/puzzles/` payloads.
- We acknowledge that deterministic puzzles can always be solved or reverse-engineered by determined players; hint gating protects normal spoiler-free play and leaderboard integrity rather than claiming cryptographic secrecy.
