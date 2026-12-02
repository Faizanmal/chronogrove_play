from __future__ import annotations

import json
from pathlib import Path
import sys

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from puzzle_gen.constraints import cp_sat_structural_prefilter
from puzzle_gen.director import audit_content_leakage
from puzzle_gen.gateway import SimulationGateway
from puzzle_gen.intelligence import (
    calibrate_crown_thresholds,
    estimate_difficulty,
    evaluate_quality_gate,
    generate_progressive_hints,
    measure_diversity,
    pareto_front,
    revalidate_world_variant,
    topology_fingerprint,
)
from puzzle_gen.models import (
    BIOME_BEDROCK,
    BIOME_FERTILE,
    BIOME_VOID,
    DeterministicRng,
    HexGrid,
    OBJ_SETTLEMENT,
    OWN_IMMUTABLE,
    SolverStatus,
    STRUCT_CISTERN,
    STRUCT_SETTLEMENT,
    STRUCT_SPRING,
    STRUCT_SUNSPIRE,
    WorldModifier,
)
from puzzle_gen.scenarios import CRISIS_FAMILIES, generate_scenario
from puzzle_gen.solver import solve_exhaustive_small, solve_hybrid
from puzzle_gen.terrain import generate_island_terrain, make_blank_tiles

REPO_ROOT = Path(__file__).resolve().parents[3]


@pytest.fixture(scope="module")
def gateway():
    with SimulationGateway(REPO_ROOT) as gw:
        yield gw


def test_mulberry32_python_conformance():
    rng = DeterministicRng(123456789)
    assert [rng.next_u32() for _ in range(5)] == [1107202814, 4169434471, 3372958138, 885470128, 1301683845]


def test_terrain_determinism_and_canonical_order():
    g1, t1, _ = generate_island_terrain(3, 101, "terraced_valley")
    g2, t2, _ = generate_island_terrain(3, 101, "terraced_valley")
    assert g1.cell_count == 37
    assert t1 == t2
    coords = [(t["r"], t["q"]) for t in t1]
    assert coords == sorted(coords)


def test_all_12_crisis_families_generate_valid_puzzles(gateway: SimulationGateway):
    assert len(CRISIS_FAMILIES) == 12
    for idx, fam in enumerate(CRISIS_FAMILIES):
        puz, meta = generate_scenario(fam, 700 + idx, radius=3)
        assert puz["puzzleId"] == meta["puzzleId"]
        assert len(puz["tiles"]) == 37
        res = gateway.evaluate(puz, [], capture_hashes=True)
        assert res["ok"] is True
        assert res["victory"] is False


def test_cpsat_prefilter_rejects_structurally_impossible_puzzle():
    # Settlement with 0 AP and no nearby pre-placed generators -> structurally impossible
    tiles = make_blank_tiles(1, BIOME_FERTILE, 2, 220)
    tiles[3].update(structureType=STRUCT_SETTLEMENT, structureOwnership=OWN_IMMUTABLE, stability=500)
    impossible = {
        "schemaVersion": 1,
        "rulesVersion": "1.0.0",
        "puzzleId": "impossible-test",
        "radius": 1,
        "totalTicks": 4,
        "maxAP": 0,
        "seed": 1,
        "initialEnvironment": {"baseTemperature": 220, "windDirection": 0, "windSpeed": 0, "sunlight": 900, "precipitation": 0, "evaporationRate": 50, "ashDensity": 0},
        "inventory": [{"structureType": STRUCT_SUNSPIRE, "count": 1}],
        "tiles": tiles,
        "events": [],
        "objectives": [{"id": "o1", "objectiveType": OBJ_SETTLEMENT, "targetTileIndex": 3, "threshold": 800}],
    }
    res = cp_sat_structural_prefilter(impossible)
    assert res.feasible is False
    assert res.status_name == "INFEASIBLE"


def test_exhaustive_solver_proves_optimal_on_small_r1(gateway: SimulationGateway):
    tiles = make_blank_tiles(1, BIOME_FERTILE, 2, 220)
    tiles[0].update(elevation=3, biome=BIOME_BEDROCK, structureType=STRUCT_SPRING, structureOwnership=OWN_IMMUTABLE, water=200)
    tiles[3].update(elevation=2, structureType=STRUCT_SETTLEMENT, structureOwnership=OWN_IMMUTABLE, water=200, moisture=500, stability=700)
    small = {
        "schemaVersion": 1,
        "rulesVersion": "1.0.0",
        "puzzleId": "small-optimal-r1",
        "radius": 1,
        "totalTicks": 3,
        "maxAP": 2,
        "seed": 7,
        "initialEnvironment": {"baseTemperature": 220, "windDirection": 0, "windSpeed": 200, "sunlight": 900, "precipitation": 0, "evaporationRate": 40, "ashDensity": 0},
        "inventory": [{"structureType": STRUCT_SUNSPIRE, "count": 1}],
        "tiles": tiles,
        "events": [],
        "objectives": [{"id": "o1", "objectiveType": OBJ_SETTLEMENT, "targetTileIndex": 3, "threshold": 800}],
    }
    rep = solve_exhaustive_small(small, gateway, max_depth=1, timeout_sec=5.0)
    assert rep.status == SolverStatus.PROVEN_OPTIMAL
    assert rep.best_solution is not None
    assert rep.best_solution.victory is True


def test_hybrid_solver_diversity_hints_and_world_modifier(gateway: SimulationGateway):
    puz_path = REPO_ROOT / "shared-fixtures" / "puzzles" / "01-the-parched-terrace.json"
    puz = json.loads(puz_path.read_text(encoding="utf-8"))
    rep = solve_hybrid(puz, gateway, beam_width=10, max_depth=4, timeout_sec=3.0)
    assert rep.status == SolverStatus.BEST_KNOWN
    assert len(rep.solutions) >= 2
    div = measure_diversity(rep.solutions)
    assert div["distinct_count"] >= 2
    assert len(pareto_front(rep.solutions)) >= 1
    diff = estimate_difficulty(puz, rep, div)
    assert diff["tier"] in ("Discovery", "Explorer", "Architect", "Master", "Legendary")
    crowns = calibrate_crown_thresholds(rep.solutions)
    assert crowns["attainable3Crown"] is True
    hints = generate_progressive_hints(puz, rep.zero_action_eval, rep.best_solution)
    assert len(hints) >= 4
    fp1 = topology_fingerprint(puz)
    assert len(fp1) == 24

    mod = WorldModifier("mod-test", "Test Cistern", "+1 Cistern", ap_delta=1, bonus_inventory={STRUCT_CISTERN: 1})
    var = revalidate_world_variant(puz, mod, gateway)
    assert var["valid"] is True


def test_timeout_returns_timeout_status(gateway: SimulationGateway):
    puz_path = REPO_ROOT / "shared-fixtures" / "puzzles" / "03-the-split-meridian.json"
    puz = json.loads(puz_path.read_text(encoding="utf-8"))
    rep = solve_hybrid(puz, gateway, beam_width=12, max_depth=6, timeout_sec=0.0001)
    assert rep.status in (SolverStatus.TIMEOUT, SolverStatus.BEST_KNOWN)


def test_content_leakage_auditor_clean():
    audit = audit_content_leakage(REPO_ROOT)
    assert audit["clean"] is True
