from __future__ import annotations

import hashlib
from dataclasses import dataclass
from typing import Any

from .gateway import SimulationGateway
from .models import (
    AP_COSTS,
    BIOME_VOID,
    DeterministicRng,
    DifficultyTier,
    HexGrid,
    STRUCT_AQUEDUCT,
    STRUCT_NAMES,
    STRUCT_SKYBRIDGE,
    VerifiedSolution,
    WorldModifier,
)
from .solver import SolverReport, solve_hybrid


# ---------------------------------------------------------------------------
# 1. Strategic Diversity Intelligence
# ---------------------------------------------------------------------------
def strategy_feature_set(sol: VerifiedSolution) -> set[tuple[int, int]]:
    return {(int(a["tileIndex"]), int(a["structureType"])) for a in sol.actions if a.get("type") == "place"}


def strategy_type_set(sol: VerifiedSolution) -> set[int]:
    return {int(a["structureType"]) for a in sol.actions if a.get("type") == "place"}


def jaccard_distance(a: set[Any], b: set[Any]) -> float:
    if not a and not b:
        return 0.0
    union = a | b
    return 1.0 - (len(a & b) / len(union))


def measure_diversity(solutions: list[VerifiedSolution]) -> dict[str, Any]:
    """
    Computes pairwise Jaccard distance, structure-type divergence, outcome-vector distance,
    and counts meaningfully distinct strategies (ignoring action-order permutations).
    """
    if len(solutions) < 2:
        return {
            "distinct_count": len(solutions),
            "max_jaccard_distance": 0.0,
            "distinct_archetypes": list({s.archetype for s in solutions}),
            "distinct_pair_indices": [],
        }

    distinct: list[VerifiedSolution] = []
    max_jacc = 0.0
    for sol in solutions:
        f_sol = strategy_feature_set(sol)
        t_sol = strategy_type_set(sol)
        is_distinct = True
        for prev in distinct:
            f_prev = strategy_feature_set(prev)
            t_prev = strategy_type_set(prev)
            jd = jaccard_distance(f_sol, f_prev)
            td = jaccard_distance(t_sol, t_prev)
            max_jacc = max(max_jacc, jd)
            # Meaningfully different if Jaccard placement distance >= 0.40 OR distinct structure-type set + different final state
            if jd < 0.40 and (td == 0.0 or sol.final_state_hash == prev.final_state_hash):
                is_distinct = False
                break
        if is_distinct:
            distinct.append(sol)

    return {
        "distinct_count": len(distinct),
        "max_jaccard_distance": round(max_jacc, 3),
        "distinct_archetypes": sorted({s.archetype for s in distinct}),
        "distinct_solutions": distinct,
    }


# ---------------------------------------------------------------------------
# 2. Multi-Objective Pareto Front Optimization
# ---------------------------------------------------------------------------
def pareto_front(solutions: list[VerifiedSolution]) -> list[VerifiedSolution]:
    """Extracts nondominated solutions across (total_score, remaining_ap, biodiversity+vegetation, synergy)."""
    def vec(s: VerifiedSolution) -> tuple[int, int, int, int]:
        sb = s.score_breakdown
        return (
            s.total_score,
            s.remaining_ap,
            int(sb.get("biodiversity", 0)) + int(sb.get("vegetation", 0)),
            int(sb.get("synergy", 0)),
        )

    front: list[VerifiedSolution] = []
    for i, s in enumerate(solutions):
        vs = vec(s)
        dominated = False
        for j, o in enumerate(solutions):
            if i == j:
                continue
            vo = vec(o)
            if all(vo[k] >= vs[k] for k in range(4)) and any(vo[k] > vs[k] for k in range(4)):
                dominated = True
                break
        if not dominated:
            front.append(s)
    return front


# ---------------------------------------------------------------------------
# 3. Multidimensional Difficulty Proxy Estimator
# ---------------------------------------------------------------------------
def estimate_difficulty(
    puzzle: dict[str, Any],
    report: SolverReport,
    diversity_info: dict[str, Any],
) -> dict[str, Any]:
    """
    Computational proxy for puzzle difficulty (NOT a substitute for human playtesting).
    Classifies into Discovery / Explorer / Architect / Master / Legendary.
    """
    radius = int(puzzle["radius"])
    ticks = int(puzzle["totalTicks"])
    max_ap = max(1, int(puzzle["maxAP"]))
    events_n = len(puzzle.get("events", []))
    objs_n = len(puzzle.get("objectives", []))
    min_ap_used = min(
        (max_ap - s.remaining_ap for s in report.solutions),
        default=max_ap,
    )
    ap_tightness = min_ap_used / max_ap
    distinct_n = int(diversity_info.get("distinct_count", 0))

    raw_score = (
        (radius - 2) * 1.5
        + (ticks - 5) * 0.6
        + events_n * 1.1
        + (objs_n - 1) * 1.4
        + ap_tightness * 2.5
        + (0.8 if distinct_n <= 2 else 0.0)
    )
    score_10 = round(max(1.0, min(10.0, raw_score)), 2)

    if score_10 < 2.6:
        tier = DifficultyTier.DISCOVERY
    elif score_10 < 4.4:
        tier = DifficultyTier.EXPLORER
    elif score_10 < 6.2:
        tier = DifficultyTier.ARCHITECT
    elif score_10 < 8.0:
        tier = DifficultyTier.MASTER
    else:
        tier = DifficultyTier.LEGENDARY

    return {
        "tier": tier.value,
        "proxyScore": score_10,
        "minApUsed": min_ap_used,
        "apTightness": round(ap_tightness, 3),
        "eventCount": events_n,
        "objectiveCount": objs_n,
        "calibrationNote": "Computational proxy only; requires human playtest calibration in Phase 08/18.",
    }


# ---------------------------------------------------------------------------
# 4. Crown & Reward Calibration (Versioned Per-Puzzle Verified Thresholds)
# ---------------------------------------------------------------------------
def calibrate_crown_thresholds(solutions: list[VerifiedSolution]) -> dict[str, Any]:
    """
    Preserves raw authoritative 0..10000 score while computing attainable verified crown thresholds
    so every published puzzle has a mathematically demonstrated path to its advertised 3-Crown tier.
    """
    if not solutions:
        return {"crown1": 4000, "crown2": 6800, "crown3": 8500, "attainable3Crown": False, "bestKnownScore": 0}
    scores = sorted(s.total_score for s in solutions)
    low, high = scores[0], scores[-1]
    # Global thresholds if 8500 is demonstrated; otherwise calibrated attainable thresholds anchored to best known
    if high >= 8500:
        c1, c2, c3, mode = 4000, 6800, 8500, "global_v1"
    else:
        c1 = 4000
        c3 = max(4200, high - 50)
        c2 = max(4100, (c1 + c3) // 2)
        mode = "calibrated_v1"
    return {
        "mode": mode,
        "crown1": c1,
        "crown2": c2,
        "crown3": c3,
        "lowestWinningScore": low,
        "bestKnownScore": high,
        "attainable3Crown": high >= c3,
    }


# ---------------------------------------------------------------------------
# 5. Progressive 6-Level Solver-Derived Hints (Zero Full-Solution Exposure)
# ---------------------------------------------------------------------------
def generate_progressive_hints(
    puzzle: dict[str, Any],
    zero_eval: dict[str, Any],
    best_solution: VerifiedSolution | None,
) -> list[dict[str, Any]]:
    grid = HexGrid(int(puzzle["radius"]))
    failed_objs = [o for o in zero_eval.get("objectiveResults", []) if not o.get("passed")]
    primary_fail = failed_objs[0] if failed_objs else None

    hints: list[dict[str, Any]] = []
    if primary_fail:
        hints.append({
            "level": 1,
            "kind": "failing_objective",
            "text": f"Objective '{primary_fail['id']}' fails without intervention ({primary_fail['failureReason']}).",
            "affectsIndependentScore": False,
        })
        reason = str(primary_fail.get("failureReason", ""))
        sys_hint = (
            "Hydrology and Energy networks"
            if "SETTLEMENT" in reason
            else "Wildfire containment and Ecology"
            if "BURNED" in reason or "FIRE" in reason
            else "Inter-island SkyBridge connectivity"
            if "ISLETS" in reason
            else "Hydrology and Vegetation recovery"
        )
        hints.append({
            "level": 2,
            "kind": "responsible_system",
            "text": f"Focus on {sys_hint} to prevent this failure.",
            "affectsIndependentScore": False,
        })
        target_idx = int(primary_fail.get("targetTileIndex", -1))
        if 0 <= target_idx < grid.cell_count:
            q, r = grid.coords[target_idx]
            hints.append({
                "level": 3,
                "kind": "relevant_region",
                "text": f"Inspect tiles surrounding axial coordinate ({q}, {r}).",
                "affectsIndependentScore": True,
            })

    if best_solution and best_solution.actions:
        first_act = best_solution.actions[0]
        st_name = STRUCT_NAMES.get(int(first_act.get("structureType", 0)), "Structure")
        hints.append({
            "level": 4,
            "kind": "construction_category",
            "text": f"Consider deploying a {st_name} early in your plan.",
            "affectsIndependentScore": True,
        })
        if best_solution.synergies:
            hints.append({
                "level": 5,
                "kind": "interaction_opportunity",
                "text": f"A strong chain reaction can trigger {best_solution.synergies[0]}.",
                "affectsIndependentScore": True,
            })
        ti = int(first_act.get("tileIndex", 0))
        q, r = grid.coords[ti]
        hints.append({
            "level": 6,
            "kind": "explicit_single_action",
            "text": f"Explicit hint (marks run Assisted): place {st_name} at ({q}, {r}).",
            "affectsIndependentScore": True,
        })

    return hints


# ---------------------------------------------------------------------------
# 6. Adversarial Automated Playtester Policies
# ---------------------------------------------------------------------------
def run_adversarial_playtest(
    puzzle: dict[str, Any],
    gateway: SimulationGateway,
    seed: int = 777,
) -> dict[str, Any]:
    """
    Runs deterministic RandomBeginner and ExploitSeeker (repeated place/remove refund check) policies.
    """
    rng = DeterministicRng(seed)
    tiles = puzzle["tiles"]
    inv = {int(e["structureType"]): int(e["count"]) for e in puzzle["inventory"]}
    empty_active = [i for i, t in enumerate(tiles) if int(t["biome"]) != BIOME_VOID and int(t["structureType"]) == 0]

    # Policy 1: RandomBeginner (3 random trials)
    random_wins = 0
    for _ in range(3):
        acts = []
        if empty_active:
            ti = rng.choice(empty_active)
            placeable = [st for st, c in inv.items() if c > 0 and st != STRUCT_SKYBRIDGE]
            if placeable:
                acts.append({"type": "place", "tileIndex": ti, "structureType": rng.choice(placeable), "rotation": rng.next_int(6)})
        res = gateway.evaluate(puzzle, acts)
        if res.get("ok") and res.get("victory"):
            random_wins += 1

    # Policy 2: ExploitSeeker (place + remove refund loop must not inflate AP or win)
    exploit_flagged = False
    if empty_active:
        ti = empty_active[0]
        placeable = [st for st, c in inv.items() if c > 0 and st != STRUCT_SKYBRIDGE]
        if placeable:
            st = placeable[0]
            loop_acts = [
                {"type": "place", "tileIndex": ti, "structureType": st, "rotation": 0},
                {"type": "remove", "tileIndex": ti},
                {"type": "place", "tileIndex": ti, "structureType": st, "rotation": 0},
                {"type": "remove", "tileIndex": ti},
            ]
            res = gateway.evaluate(puzzle, loop_acts)
            if not res.get("ok") or int(res.get("remainingAP", -1)) != int(puzzle["maxAP"]) or res.get("victory"):
                exploit_flagged = True

    return {
        "trivialOneActionWin": random_wins > 0,
        "refundExploitDetected": exploit_flagged,
    }


# ---------------------------------------------------------------------------
# 7. Novelty & Duplicate Fingerprinting
# ---------------------------------------------------------------------------
def topology_fingerprint(puzzle: dict[str, Any]) -> str:
    """
    Canonical structural fingerprint combining board radius, active biome layout,
    immutable landmarks, event types/ticks, and objective types (direction-aware).
    """
    parts = [
        f"R{puzzle['radius']}",
        f"T{puzzle['totalTicks']}",
        ",".join(f"{t['biome']}:{t['elevation']}:{t['structureType']}" for t in puzzle["tiles"]),
        ",".join(f"{e['eventType']}@{e['tick']}" for e in puzzle.get("events", [])),
        ",".join(f"{o['objectiveType']}:{o['threshold']}" for o in puzzle.get("objectives", [])),
    ]
    return hashlib.sha256("|".join(parts).encode("utf-8")).hexdigest()[:24]


# ---------------------------------------------------------------------------
# 8. Publication Quality Gate
# ---------------------------------------------------------------------------
@dataclass
class QualityGateVerdict:
    accepted: bool
    rejection_codes: list[str]
    diversity: dict[str, Any]
    difficulty: dict[str, Any]
    crowns: dict[str, Any]
    playtest: dict[str, Any]
    fingerprint: str


def evaluate_quality_gate(
    puzzle: dict[str, Any],
    metadata: dict[str, Any],
    report: SolverReport,
    gateway: SimulationGateway,
    seen_fingerprints: set[str],
    *,
    is_tutorial: bool = False,
) -> QualityGateVerdict:
    rejections: list[str] = []

    if report.zero_action_eval.get("victory"):
        rejections.append("QG_ZERO_ACTION_VICTORY")
    if not report.solutions:
        rejections.append(f"QG_NO_VERIFIED_SOLUTION_{report.status.value}")

    diversity = measure_diversity(report.solutions)
    min_strategies = 1 if is_tutorial else 2
    if int(diversity["distinct_count"]) < min_strategies:
        rejections.append("QG_INSUFFICIENT_STRATEGIC_DIVERSITY")

    if report.plausible_fail is None and not is_tutorial:
        rejections.append("QG_NO_PLAUSIBLE_FAIL_FOUND")

    crowns = calibrate_crown_thresholds(report.solutions)
    if not crowns.get("attainable3Crown"):
        rejections.append("QG_UNATTAINABLE_CROWN_TIER")

    playtest = run_adversarial_playtest(puzzle, gateway)
    if playtest["refundExploitDetected"]:
        rejections.append("QG_CRITICAL_REFUND_EXPLOIT")

    fp = topology_fingerprint(puzzle)
    if fp in seen_fingerprints:
        rejections.append("QG_DUPLICATE_TOPOLOGY")

    if not metadata.get("title") or not metadata.get("dispatch"):
        rejections.append("QG_INCOMPLETE_METADATA")

    difficulty = estimate_difficulty(puzzle, report, diversity)
    return QualityGateVerdict(
        accepted=len(rejections) == 0,
        rejection_codes=rejections,
        diversity=diversity,
        difficulty=difficulty,
        crowns=crowns,
        playtest=playtest,
        fingerprint=fp,
    )


# ---------------------------------------------------------------------------
# 9. WorldModifier Compatibility & Revalidation
# ---------------------------------------------------------------------------
def apply_world_modifier(puzzle: dict[str, Any], mod: WorldModifier) -> dict[str, Any]:
    """Returns a new modified PuzzleDefinition candidate (must be revalidated before use!)."""
    import copy

    p = copy.deepcopy(puzzle)
    p["puzzleId"] = f"{puzzle['puzzleId']}-{mod.modifier_id}"
    p["maxAP"] = max(2, min(16, int(p["maxAP"]) + mod.ap_delta))
    p["initialEnvironment"]["baseTemperature"] = max(
        -250, min(500, int(p["initialEnvironment"]["baseTemperature"]) + mod.temp_delta)
    )
    p["initialEnvironment"]["evaporationRate"] = max(
        10, min(400, int(p["initialEnvironment"]["evaporationRate"]) + mod.evap_delta)
    )
    if mod.moisture_delta != 0:
        for t in p["tiles"]:
            if int(t["biome"]) != BIOME_VOID:
                t["moisture"] = max(0, min(1000, int(t["moisture"]) + mod.moisture_delta))
    if mod.bonus_inventory:
        inv_map = {int(e["structureType"]): int(e["count"]) for e in p["inventory"]}
        for st, delta in mod.bonus_inventory.items():
            inv_map[st] = max(0, inv_map.get(st, 0) + delta)
        p["inventory"] = [{"structureType": k, "count": v} for k, v in sorted(inv_map.items())]
    return p


def revalidate_world_variant(
    base_puzzle: dict[str, Any],
    mod: WorldModifier,
    gateway: SimulationGateway,
) -> dict[str, Any]:
    modified = apply_world_modifier(base_puzzle, mod)
    report = solve_hybrid(modified, gateway, beam_width=10, max_depth=4, timeout_sec=2.5)
    valid = (not report.zero_action_eval.get("victory")) and (len(report.solutions) >= 1)
    return {
        "modifierId": mod.modifier_id,
        "modifierName": mod.name,
        "variantPuzzleId": modified["puzzleId"],
        "valid": valid,
        "fallbackRequired": not valid,
        "bestKnownScore": report.best_solution.total_score if report.best_solution else 0,
        "solutionCount": len(report.solutions),
        "puzzle": modified if valid else None,
        "bestActions": report.best_solution.actions if report.best_solution else [],
    }
