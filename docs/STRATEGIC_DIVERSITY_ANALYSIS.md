# Chronogrove — Strategic Diversity & Pareto-Front Analysis

**Version:** `1.0.0` (Phase 04)  
**Implementation:** [`tools/puzzle_gen/puzzle_gen/intelligence.py`](file:///j:/Hackathons/Devpost/play-chronogrove/tools/puzzle_gen/puzzle_gen/intelligence.py), [`tools/puzzle_gen/puzzle_gen/solver.py`](file:///j:/Hackathons/Devpost/play-chronogrove/tools/puzzle_gen/puzzle_gen/solver.py)

---

## 1. Pillar Alignment: *One Day, Many Futures*

Every non-tutorial Chronogrove daily puzzle must support **at least two genuinely distinct winning strategies** — not merely cosmetic order permutations or redundant extra placements on top of the same core plan.

---

## 2. Diversity Metrics Computed Authoritatively

For every puzzle's verified winning solution set `S`:

1. **Canonical Action-Set Signature:** Order-independent set of `(actionType, tileIndex, structureType, rotation)` tuples, eliminating trivial placement-order permutations.
2. **Pairwise Jaccard Distance:**
   $$d_J(A, B) = 1 - \frac{|A \cap B|}{|A \cup B|}$$
   The quality gate enforces `maxJaccardDistance >= 0.40` (and `distinctCount >= 2`) for all non-tutorial puzzles, ensuring materially different spatial/structural approaches exist.
3. **Strategy Archetype Classification:** Each winning solution is classified by its dominant structural/causal profile (e.g., `hydro_routing`, `energy_grid`, `ecological_restoration`, `defensive_shielding`, `hybrid_infrastructure`).
4. **Multi-Objective Pareto Front:** Non-dominated solutions across `(totalScore, remainingAP, synergyCount, ecologicalVitality)` are extracted and stored in private validation evidence (`paretoCount`), proving meaningful trade-offs between AP efficiency, maximum score, and ecological restoration.

---

## 3. Empirical Diversity Results Across the 103-Puzzle Catalogue

| Metric | Minimum | Median | Maximum | Quality Gate Requirement |
| :--- | :---: | :---: | :---: | :--- |
| **Distinct Verified Winning Strategies** | `2` | **`104`** | `277` | `>= 2` (non-tutorial) |
| **Max Pairwise Jaccard Distance** | `0.400` | **`0.800`** | `1.000` | `>= 0.400` |
| **Multi-Objective Pareto Front Size** | `1` | **`4`** | `22` | Informational (logged in evidence) |

### Key Takeaway
- Across the 378 total generated candidates, **`186` rejections** triggered `QG_INSUFFICIENT_STRATEGIC_DIVERSITY` (`139` in the initial 260-candidate batch + `47` in the 118-candidate top-up).
- Every single one of the **`103`** accepted puzzles has a verified `maxJaccardDistance >= 0.400` (median **`0.800`**) and median **`104`** distinct winning action sets — giving Chronogrove's Solution Remix gallery rich, genuinely divergent player strategies to fork and compare.
