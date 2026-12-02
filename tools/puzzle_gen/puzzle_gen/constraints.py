from __future__ import annotations

from dataclasses import dataclass
from typing import Any

from ortools.sat.python import cp_model

from .models import (
    AP_COSTS,
    BIOME_VOID,
    HexGrid,
    OBJ_ALL_ISLETS,
    OBJ_MONOLITH,
    OBJ_SETTLEMENT,
    STRUCT_AQUEDUCT,
    STRUCT_MONOLITH,
    STRUCT_RELAY,
    STRUCT_SETTLEMENT,
    STRUCT_SKYBRIDGE,
    STRUCT_SUNSPIRE,
    STRUCT_THERMALSPIRE,
    STRUCT_VENT,
    STRUCT_WATERWHEEL,
    STRUCT_WINDTURBINE,
)

ENERGY_GENERATORS = (STRUCT_WATERWHEEL, STRUCT_SUNSPIRE, STRUCT_WINDTURBINE)


@dataclass
class PreFilterResult:
    feasible: bool
    status_name: str
    reason: str
    solve_ms: float
    candidate_hints: list[dict[str, Any]]


def cp_sat_structural_prefilter(puzzle: dict[str, Any], time_limit_sec: float = 0.25) -> PreFilterResult:
    """
    OR-Tools CP-SAT structural pre-filter encoding NECESSARY conditions only:
      1. Tile occupancy & Void/SkyBridge compatibility
      2. Inventory caps & AP budget
      3. Structural power reachability to every Settlement/Monolith objective
         (either an adjacent generator OR a RelayPylon within hexDist<=2 of consumer & generator)
      4. Bridge opportunity existence when AllIsletsConnected is required and Void chasms exist

    IMPORTANT: This is a sound necessary-condition relaxation, NOT a full physics solver.
    INFEASIBLE => guaranteed structurally impossible in the real engine.
    FEASIBLE => candidate may proceed to the authoritative TypeScript simulation solver.
    """
    import time

    t0 = time.perf_counter()
    grid = HexGrid(int(puzzle["radius"]))
    tiles: list[dict[str, Any]] = puzzle["tiles"]
    inv: dict[int, int] = {int(e["structureType"]): int(e["count"]) for e in puzzle["inventory"]}
    max_ap = int(puzzle["maxAP"])

    model = cp_model.CpModel()
    # x[(tile_idx, struct_type)] in {0, 1}
    x: dict[tuple[int, int], cp_model.IntVar] = {}

    for i, t in enumerate(tiles):
        if int(t["structureType"]) != 0:
            continue
        is_void = int(t["biome"]) == BIOME_VOID
        for st, count in inv.items():
            if count <= 0:
                continue
            if st == STRUCT_SKYBRIDGE and not is_void:
                continue
            if st != STRUCT_SKYBRIDGE and is_void:
                continue
            x[(i, st)] = model.new_bool_var(f"x_{i}_{st}")

    # 1. At most 1 structure per empty tile
    for i in range(grid.cell_count):
        tile_vars = [v for (ti, _), v in x.items() if ti == i]
        if len(tile_vars) > 1:
            model.add(sum(tile_vars) <= 1)

    # 2. Inventory limits
    for st, count in inv.items():
        st_vars = [v for (_, s), v in x.items() if s == st]
        if st_vars:
            model.add(sum(st_vars) <= count)

    # 3. AP budget
    ap_terms = [AP_COSTS[st] * v for (_, st), v in x.items() if st in AP_COSTS]
    if ap_terms:
        model.add(sum(ap_terms) <= max_ap)

    # 4. Necessary structural power reachability for Settlement / Monolith objectives
    for obj in puzzle.get("objectives", []):
        otype = int(obj["objectiveType"])
        target = int(obj["targetTileIndex"])
        if otype in (OBJ_SETTLEMENT, OBJ_MONOLITH) and 0 <= target < grid.cell_count:
            # Must have at least 1 generator/relay/skybridge within hexDist <= 2 of target
            nearby_power = []
            for j in grid.within_radius(target, 2):
                if j == target:
                    continue
                for st in (*ENERGY_GENERATORS, STRUCT_RELAY, STRUCT_SKYBRIDGE, STRUCT_THERMALSPIRE):
                    if (j, st) in x:
                        nearby_power.append(x[(j, st)])
            # Also allow pre-existing VolcanicVent/ThermalSpire if present
            has_pre_gen = any(
                int(tiles[j]["structureType"]) in (*ENERGY_GENERATORS, STRUCT_VENT)
                for j in grid.within_radius(target, 2)
            )
            if not has_pre_gen:
                if not nearby_power:
                    return PreFilterResult(
                        False,
                        "INFEASIBLE",
                        f"No legal power source/relay slot within distance 2 of tile {target}",
                        (time.perf_counter() - t0) * 1000.0,
                        [],
                    )
                model.add(sum(nearby_power) >= 1)

        if otype == OBJ_ALL_ISLETS:
            # Check if active tiles are currently disconnected
            active_set = {i for i, t in enumerate(tiles) if int(t["biome"]) != BIOME_VOID}
            if active_set:
                start = min(active_set)
                seen = {start}
                q = [start]
                while q:
                    cur = q.pop()
                    for nb in grid.neighbors(cur):
                        if nb in active_set and nb not in seen:
                            seen.add(nb)
                            q.append(nb)
                if len(seen) < len(active_set):
                    bridge_vars = [v for (_, st), v in x.items() if st == STRUCT_SKYBRIDGE]
                    if not bridge_vars:
                        return PreFilterResult(
                            False,
                            "INFEASIBLE",
                            "Disconnected islets require SkyBridge but none available/placeable",
                            (time.perf_counter() - t0) * 1000.0,
                            [],
                        )
                    model.add(sum(bridge_vars) >= 1)

    # Prefer compact structural hints
    if ap_terms:
        model.minimize(sum(ap_terms))

    solver = cp_model.CpSolver()
    solver.parameters.max_time_in_seconds = time_limit_sec
    solver.parameters.num_search_workers = 1  # Deterministic single-threaded CP-SAT
    status = solver.solve(model)
    elapsed_ms = (time.perf_counter() - t0) * 1000.0

    if status == cp_model.INFEASIBLE:
        return PreFilterResult(False, "INFEASIBLE", "CP-SAT proved structural infeasibility", elapsed_ms, [])

    hints: list[dict[str, Any]] = []
    if status in (cp_model.OPTIMAL, cp_model.FEASIBLE):
        for (ti, st), var in sorted(x.items()):
            if solver.value(var) == 1:
                hints.append({"type": "place", "tileIndex": ti, "structureType": st, "rotation": 0})
        return PreFilterResult(True, solver.status_name(status), "Structurally feasible", elapsed_ms, hints)

    return PreFilterResult(True, solver.status_name(status), "Pre-filter inconclusive; deferring to authoritative solver", elapsed_ms, [])
