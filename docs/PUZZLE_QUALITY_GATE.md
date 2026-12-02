# CHRONOGROVE — Publication Quality Gate & Competition Rubric

**Document Status:** Phase 04 Implemented (`tools/puzzle_gen/puzzle_gen/intelligence.py::evaluate_quality_gate`)

---

## 1. Automated Rejection Codes

Every candidate puzzle must pass ALL gates below (zero unverified candidates may be published):

| Rejection Code | Gate Enforced |
|---|---|
| `QG_ZERO_ACTION_VICTORY` | Zero-action replay must fail (`victory == false`). |
| `QG_NO_VERIFIED_SOLUTION_*` | Authoritative solver must find >= 1 verified winning action sequence. |
| `QG_INSUFFICIENT_STRATEGIC_DIVERSITY` | Standard puzzles require >= 2 meaningfully distinct winning strategies (Jaccard distance `>= 0.40` or distinct structure-type set + distinct final state). Tutorial (`Discovery`) puzzles may have 1 canonical strategy. |
| `QG_NO_PLAUSIBLE_FAIL_FOUND` | Standard puzzles must demonstrate at least 1 plausible non-trivial failing attempt with structured explanation. |
| `QG_UNATTAINABLE_CROWN_TIER` | Advertised 3-Crown threshold must be mathematically demonstrated by a verified solution. |
| `QG_CRITICAL_REFUND_EXPLOIT` | Adversarial `ExploitSeeker` place/remove refund loop must not inflate AP or trigger victory. |
| `QG_DUPLICATE_TOPOLOGY` | Canonical direction-aware `topology_fingerprint` must not collide with any previously accepted puzzle. |
| `QG_INCOMPLETE_METADATA` | Title and crisis dispatch must be non-empty. |

---

## 2. Competition Content Quality Rubric (Reddit Game of the Day 2026)

| Judging Pillar | Enforced Content Characteristics |
|---|---|
| **Delightful UX** | Compact `R=2..4` legible boards, clear landmark silhouettes, immediate tick-1 water/energy feedback, progressive 6-level hints. |
| **Polish** | Zero invariant/conservation violations, 100% C#/TS bit-identical hashes, calibrated attainable 1–3 Crown tiers. |
| **Reddit-Native Integration** | `>= 2` distinct strategy archetypes per daily puzzle fueling organic comment discussion & Solution Remix trees; branching WorldModifier variants. |
| **Daily Content Quality** | 12 crisis families rotated across a 30-day launch calendar without consecutive repeats or advanced-difficulty fatigue, backed by 14 disjoint emergency fallbacks. |
