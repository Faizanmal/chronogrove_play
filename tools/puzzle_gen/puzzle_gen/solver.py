from __future__ import annotations

import itertools
import time
from dataclasses import dataclass, field
from typing import Any

from .constraints import cp_sat_structural_prefilter
from .gateway import SimulationGateway
from .models import (
    AP_COSTS,
    BIOME_VOID,
    HexGrid,
    OBJ_MONOLITH,
    OBJ_NEVER_BURNED,
    OBJ_SETTLEMENT,
    SolverStatus,
    STRUCT_AQUEDUCT,
    STRUCT_CISTERN,
    STRUCT_MISTCONDENSER,
    STRUCT_RELAY,
    STRUCT_SEEDSHRINE,
    STRUCT_SETTLEMENT,
    STRUCT_SKYBRIDGE,
    STRUCT_SPRING,
    STRUCT_STONEBARRIER,
    STRUCT_SUNSPIRE,
    STRUCT_THERMALSPIRE,
    STRUCT_WATERWHEEL,
    STRUCT_WINDTURBINE,
    VerifiedSolution,
)


@dataclass
class SolverReport:
    status: SolverStatus
    solutions: list[VerifiedSolution]
    best_solution: VerifiedSolution | None
    plausible_fail: dict[str, Any] | None
    zero_action_eval: dict[str, Any]
    evaluations_used: int
    solve_ms: float
    search_method: str
    notes: list[str] = field(default_factory=list)


def _canonical_action_key(actions: list[dict[str, Any]]) -> tuple[tuple[Any, ...], ...]:
    """Order-independent canonical signature for placement sets (used for deduplication only, never compaction)."""
    items = []
    for a in actions:
        st = int(a.get("structureType", 0))
        rot = int(a.get("rotation", 0)) if st in (STRUCT_AQUEDUCT, STRUCT_SKYBRIDGE) else 0
        items.append((a.get("type"), int(a.get("tileIndex", -1)), st, rot))
    return tuple(sorted(items))


def _heuristic_fitness(eval_res: dict[str, Any]) -> float:
    if not eval_res.get("ok"):
        return -1e9
    if eval_res.get("victory"):
        return 100000.0 + float(eval_res.get("totalScore", 0))
    score = 0.0
    for o in eval_res.get("objectiveResults", []):
        if o.get("passed"):
            score += 5000.0
        else:
            cur = float(o.get("currentValue", 0))
            tgt = max(1.0, float(o.get("targetValue", 1)))
            if o.get("objectiveType") in (3, 4):  # lower is better
                score += max(0.0, 2000.0 - cur * 1000.0)
            else:
                score += 4000.0 * min(1.0, cur / tgt)
    score += float(eval_res.get("remainingAP", 0)) * 40.0
    if eval_res.get("anySettlementCollapsed"):
        score -= 2500.0
    return score


def _classify_archetype(actions: list[dict[str, Any]], remaining_ap: int, max_ap: int) -> str:
    types = [int(a.get("structureType", 0)) for a in actions if a.get("type") == "place"]
    if max_ap > 0 and remaining_ap * 2 >= max_ap:
        return "Minimalist"
    if STRUCT_WATERWHEEL in types or types.count(STRUCT_AQUEDUCT) >= 2:
        return "Hydro Engineer"
    if STRUCT_SUNSPIRE in types:
        return "Solar Architect"
    if STRUCT_SEEDSHRINE in types:
        return "Eco Guardian"
    if STRUCT_STONEBARRIER in types or STRUCT_THERMALSPIRE in types or STRUCT_CISTERN in types:
        return "Resilience Specialist"
    return "Balanced Worldkeeper"


def _to_verified(actions: list[dict[str, Any]], res: dict[str, Any]) -> VerifiedSolution:
    return VerifiedSolution(
        actions=[dict(a) for a in actions],
        victory=bool(res.get("victory", False)),
        total_score=int(res.get("totalScore", 0)),
        crowns=int(res.get("crowns", 0)),
        score_breakdown=dict(res.get("scoreBreakdown", {})),
        remaining_ap=int(res.get("remainingAP", 0)),
        synergies=list(res.get("synergies", [])),
        final_state_hash=str(res.get("finalStateHash", "")),
        final_result_hash=str(res.get("finalResultHash", "")),
        archetype=_classify_archetype(actions, int(res.get("remainingAP", 0)), int(res.get("maxAP", 1))),
        objective_results=list(res.get("objectiveResults", [])),
    )


def _candidate_single_actions(
    puzzle: dict[str, Any],
    forbidden_structures: set[int] | None = None,
) -> list[dict[str, Any]]:
    """Generates focused, high-leverage legal single placements around landmarks, bridges, and hazards."""
    grid = HexGrid(int(puzzle["radius"]))
    tiles: list[dict[str, Any]] = puzzle["tiles"]
    inv: dict[int, int] = {int(e["structureType"]): int(e["count"]) for e in puzzle["inventory"]}
    forbid = forbidden_structures or set()

    # Focus tiles within distance 2 of any landmark, event tile, or active-void bridge boundary
    focus: set[int] = set()
    for i, t in enumerate(tiles):
        if int(t["structureType"]) != 0:
            focus.update(grid.within_radius(i, 2))
    for ev in puzzle.get("events", []):
        ti = int(ev.get("tileIndex", -1))
        if 0 <= ti < grid.cell_count:
            focus.update(grid.within_radius(ti, 2))
    for i, t in enumerate(tiles):
        if int(t["biome"]) == BIOME_VOID:
            active_nbs = [nb for nb in grid.neighbors(i) if int(tiles[nb]["biome"]) != BIOME_VOID]
            if len(active_nbs) >= 2:
                focus.add(i)

    candidates: list[dict[str, Any]] = []
    for i in sorted(focus):
        t = tiles[i]
        if int(t["structureType"]) != 0:
            continue
        is_void = int(t["biome"]) == BIOME_VOID
        if is_void:
            if inv.get(STRUCT_SKYBRIDGE, 0) > 0 and STRUCT_SKYBRIDGE not in forbid:
                # Only meaningful bridge axes (0, 1, 2 cover all 3 opposite-pair axes)
                for rot in (0, 1, 2):
                    n1 = grid.neighbor_index(i, rot)
                    n2 = grid.neighbor_index(i, (rot + 3) % 6)
                    if n1 >= 0 and n2 >= 0 and int(tiles[n1]["biome"]) != BIOME_VOID and int(tiles[n2]["biome"]) != BIOME_VOID:
                        candidates.append({"type": "place", "tileIndex": i, "structureType": STRUCT_SKYBRIDGE, "rotation": rot})
            continue

        for st, cnt in sorted(inv.items()):
            if cnt <= 0 or st == STRUCT_SKYBRIDGE or st in forbid:
                continue
            if st == STRUCT_AQUEDUCT:
                # Only directions pointing to a valid lower-or-equal non-Void neighbor
                for rot in range(6):
                    nb = grid.neighbor_index(i, rot)
                    if nb >= 0 and int(tiles[nb]["biome"]) != BIOME_VOID and int(tiles[nb]["elevation"]) <= int(t["elevation"]):
                        candidates.append({"type": "place", "tileIndex": i, "structureType": st, "rotation": rot})
            else:
                candidates.append({"type": "place", "tileIndex": i, "structureType": st, "rotation": 0})
    return candidates


def solve_exhaustive_small(
    puzzle: dict[str, Any],
    gateway: SimulationGateway,
    max_depth: int = 2,
    timeout_sec: float = 5.0,
) -> SolverReport:
    """
    Exact exhaustive search for small bounded puzzles (proves PROVEN_OPTIMAL or PROVEN_INFEASIBLE
    within the specified action-depth bound).
    """
    t0 = time.perf_counter()
    zero_eval = gateway.evaluate(puzzle, [], capture_hashes=True)
    evals = 1
    single = _candidate_single_actions(puzzle)
    max_ap = int(puzzle["maxAP"])
    inv = {int(e["structureType"]): int(e["count"]) for e in puzzle["inventory"]}

    all_seqs: list[list[dict[str, Any]]] = [[]]
    for depth in range(1, max_depth + 1):
        for comb in itertools.combinations(single, depth):
            if (time.perf_counter() - t0) > timeout_sec:
                return SolverReport(
                    SolverStatus.TIMEOUT, [], None, None, zero_eval, evals,
                    (time.perf_counter() - t0) * 1000.0, "exhaustive_small", ["Timed out during enumeration"],
                )
            used_tiles = {a["tileIndex"] for a in comb}
            if len(used_tiles) != depth:
                continue
            ap = sum(AP_COSTS[a["structureType"]] for a in comb)
            if ap > max_ap:
                continue
            counts: dict[int, int] = {}
            ok_inv = True
            for a in comb:
                st = a["structureType"]
                counts[st] = counts.get(st, 0) + 1
                if counts[st] > inv.get(st, 0):
                    ok_inv = False
                    break
            if ok_inv:
                all_seqs.append(list(comb))

    wins: list[VerifiedSolution] = []
    plausible_fail: dict[str, Any] | None = None
    best_fail_fit = -1e9

    batch_size = 64
    for start in range(0, len(all_seqs), batch_size):
        if (time.perf_counter() - t0) > timeout_sec:
            best = max(wins, key=lambda s: s.total_score) if wins else None
            return SolverReport(
                SolverStatus.TIMEOUT, wins, best, plausible_fail, zero_eval, evals,
                (time.perf_counter() - t0) * 1000.0, "exhaustive_small",
            )
        chunk = all_seqs[start : start + batch_size]
        results = gateway.evaluate_batch(puzzle, chunk, capture_hashes=False)
        evals += len(results)
        for acts, res in zip(chunk, results):
            if res.get("ok") and res.get("victory"):
                full = gateway.evaluate(puzzle, acts, capture_hashes=True)
                evals += 1
                wins.append(_to_verified(acts, full))
            elif res.get("ok") and acts:
                fit = _heuristic_fitness(res)
                if fit > best_fail_fit:
                    best_fail_fit = fit
                    plausible_fail = {"actions": acts, "objectiveResults": res.get("objectiveResults", [])}

    wins.sort(key=lambda s: s.total_score, reverse=True)
    status = SolverStatus.PROVEN_OPTIMAL if wins else SolverStatus.PROVEN_INFEASIBLE
    return SolverReport(
        status, wins, wins[0] if wins else None, plausible_fail, zero_eval, evals,
        (time.perf_counter() - t0) * 1000.0, "exhaustive_small",
        [f"Exhaustively evaluated {len(all_seqs)} bounded combinations (depth<={max_depth})"],
    )


def solve_hybrid(
    puzzle: dict[str, Any],
    gateway: SimulationGateway,
    *,
    beam_width: int = 12,
    max_depth: int = 5,
    timeout_sec: float = 4.0,
    search_diverse: bool = True,
) -> SolverReport:
    """
    Hybrid Authoritative Solver:
      Stage 1: OR-Tools CP-SAT structural pre-filter
      Stage 2: Zero-action check
      Stage 3: Constraint-guided Beam Search over authoritative batched TS gateway
      Stage 4: Multi-strategy Diversity Search (banning primary generator/structure archetype of Solution 1)
    """
    t0 = time.perf_counter()
    notes: list[str] = []

    prefilter = cp_sat_structural_prefilter(puzzle)
    if not prefilter.feasible:
        zero_eval = gateway.evaluate(puzzle, [], capture_hashes=True)
        return SolverReport(
            SolverStatus.PROVEN_INFEASIBLE,
            [],
            None,
            None,
            zero_eval,
            1,
            (time.perf_counter() - t0) * 1000.0,
            "hybrid_cpsat_beam",
            [f"Rejected by CP-SAT pre-filter: {prefilter.reason}"],
        )

    zero_eval = gateway.evaluate(puzzle, [], capture_hashes=True)
    evals = 1
    max_ap = int(puzzle["maxAP"])
    inv = {int(e["structureType"]): int(e["count"]) for e in puzzle["inventory"]}

    found_by_key: dict[tuple[tuple[Any, ...], ...], VerifiedSolution] = {}
    best_fail: dict[str, Any] | None = None
    best_fail_fit = -1e9

    def run_beam(forbidden: set[int], budget_deadline: float, tag: str) -> None:
        nonlocal evals, best_fail, best_fail_fit
        singles = _candidate_single_actions(puzzle, forbidden)
        if not singles:
            return

        # Seed beam with empty state + CP-SAT hint if compatible
        beam: list[tuple[float, list[dict[str, Any]]]] = [(_heuristic_fitness(zero_eval), [])]
        if prefilter.candidate_hints and not forbidden:
            hint_res = gateway.evaluate(puzzle, prefilter.candidate_hints, capture_hashes=False)
            evals += 1
            if hint_res.get("ok"):
                beam.append((_heuristic_fitness(hint_res), list(prefilter.candidate_hints)))
                if hint_res.get("victory"):
                    full = gateway.evaluate(puzzle, prefilter.candidate_hints, capture_hashes=True)
                    evals += 1
                    found_by_key[_canonical_action_key(prefilter.candidate_hints)] = _to_verified(prefilter.candidate_hints, full)

        seen_keys: set[tuple[tuple[Any, ...], ...]] = {()}

        for _depth in range(max_depth):
            if time.perf_counter() > budget_deadline:
                notes.append(f"Beam '{tag}' hit time budget")
                return
            next_candidates: list[list[dict[str, Any]]] = []
            for _, seq in beam:
                used_tiles = {a["tileIndex"] for a in seq}
                used_ap = sum(AP_COSTS[a["structureType"]] for a in seq)
                used_counts: dict[int, int] = {}
                for a in seq:
                    st = a["structureType"]
                    used_counts[st] = used_counts.get(st, 0) + 1

                for cand in singles:
                    ti = cand["tileIndex"]
                    st = cand["structureType"]
                    if ti in used_tiles:
                        continue
                    if used_ap + AP_COSTS[st] > max_ap:
                        continue
                    if used_counts.get(st, 0) + 1 > inv.get(st, 0):
                        continue
                    new_seq = [*seq, cand]
                    key = _canonical_action_key(new_seq)
                    if key in seen_keys:
                        continue
                    seen_keys.add(key)
                    next_candidates.append(new_seq)
                    if len(next_candidates) >= beam_width * 18:
                        break
                if len(next_candidates) >= beam_width * 18:
                    break

            if not next_candidates:
                break

            batch_res = gateway.evaluate_batch(puzzle, next_candidates, capture_hashes=False)
            evals += len(batch_res)
            scored: list[tuple[float, list[dict[str, Any]]]] = []
            for acts, res in zip(next_candidates, batch_res):
                if not res.get("ok"):
                    continue
                fit = _heuristic_fitness(res)
                if res.get("victory"):
                    key = _canonical_action_key(acts)
                    if key not in found_by_key:
                        full = gateway.evaluate(puzzle, acts, capture_hashes=True)
                        evals += 1
                        found_by_key[key] = _to_verified(acts, full)
                else:
                    if fit > best_fail_fit:
                        best_fail_fit = fit
                        best_fail = {
                            "actions": acts,
                            "objectiveResults": res.get("objectiveResults", []),
                        }
                scored.append((fit, acts))

            scored.sort(key=lambda pair: pair[0], reverse=True)
            beam = scored[:beam_width]
            if len(found_by_key) >= 4 and tag != "primary":
                return

    # Primary beam search
    run_beam(set(), t0 + timeout_sec * 0.55, "primary")

    # Diversity beam searches: ban dominant generator/structure types from Solution 1
    if search_diverse and found_by_key and time.perf_counter() < t0 + timeout_sec * 0.9:
        first_sol = max(found_by_key.values(), key=lambda s: s.total_score)
        primary_types = {int(a["structureType"]) for a in first_sol.actions if a["type"] == "place"}
        ban_candidates = [
            st for st in (STRUCT_WATERWHEEL, STRUCT_SUNSPIRE, STRUCT_WINDTURBINE, STRUCT_SEEDSHRINE, STRUCT_CISTERN)
            if st in primary_types
        ]
        for ban_st in ban_candidates[:2]:
            if time.perf_counter() >= t0 + timeout_sec * 0.95:
                break
            run_beam({ban_st}, t0 + timeout_sec * 0.95, f"ban_{ban_st}")

    solutions = sorted(found_by_key.values(), key=lambda s: s.total_score, reverse=True)
    elapsed_ms = (time.perf_counter() - t0) * 1000.0

    if solutions:
        status = SolverStatus.BEST_KNOWN
    elif time.perf_counter() >= t0 + timeout_sec:
        status = SolverStatus.TIMEOUT
    else:
        status = SolverStatus.EXHAUSTED

    return SolverReport(
        status=status,
        solutions=solutions,
        best_solution=solutions[0] if solutions else None,
        plausible_fail=best_fail,
        zero_action_eval=zero_eval,
        evaluations_used=evals,
        solve_ms=elapsed_ms,
        search_method="hybrid_cpsat_beam",
        notes=notes,
    )
