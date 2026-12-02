from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from puzzle_gen.director import (
    audit_content_leakage,
    build_calendar_and_fallbacks,
    build_verified_catalogue,
)
from puzzle_gen.gateway import SimulationGateway
from puzzle_gen.intelligence import (
    calibrate_crown_thresholds,
    estimate_difficulty,
    evaluate_quality_gate,
    generate_progressive_hints,
    measure_diversity,
    pareto_front,
)
from puzzle_gen.scenarios import CRISIS_FAMILIES, generate_scenario
from puzzle_gen.solver import solve_exhaustive_small, solve_hybrid


def _repo_root() -> Path:
    return Path(__file__).resolve().parents[2]


def _load_puzzle_any(path: Path) -> tuple[dict, dict]:
    raw = json.loads(path.read_text(encoding="utf-8"))
    if "puzzle" in raw and isinstance(raw["puzzle"], dict):
        return raw["puzzle"], raw.get("metadata", {})
    return raw, {"title": raw.get("puzzleId", "Untitled"), "dispatch": "Custom puzzle"}


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(prog="puzzle-gen", description="CHRONOGROVE Procedural Puzzle Intelligence CLI")
    sub = parser.add_subparsers(dest="cmd", required=True)

    p_gen = sub.add_parser("generate")
    p_gen.add_argument("--family", choices=CRISIS_FAMILIES, default="drought")
    p_gen.add_argument("--seed", type=int, default=42)
    p_gen.add_argument("--radius", type=int, default=3)
    p_gen.add_argument("--difficulty", default="Explorer")

    p_solve = sub.add_parser("solve")
    p_solve.add_argument("--puzzle", required=True)
    p_solve.add_argument("--exhaustive", action="store_true")
    p_solve.add_argument("--max-depth", type=int, default=5)
    p_solve.add_argument("--timeout", type=float, default=4.0)

    p_opt = sub.add_parser("optimize")
    p_opt.add_argument("--puzzle", required=True)

    p_an = sub.add_parser("analyze")
    p_an.add_argument("--puzzle", required=True)

    p_val = sub.add_parser("validate")
    p_val.add_argument("--puzzle", required=True)

    p_cmp = sub.add_parser("compare")
    p_cmp.add_argument("--puzzle", required=True)
    p_cmp.add_argument("--actions-a", required=True)
    p_cmp.add_argument("--actions-b", required=True)

    p_bench = sub.add_parser("benchmark")
    p_bench.add_argument("--count", type=int, default=12)

    p_cat = sub.add_parser("build-catalogue")
    p_cat.add_argument("--target", type=int, default=100)
    p_cat.add_argument("--seed", type=int, default=10000)
    p_cat.add_argument("--max-attempts", type=int, default=450)
    p_cat.add_argument("--no-resume", action="store_true")

    p_cal = sub.add_parser("build-calendar")
    p_cal.add_argument("--days", type=int, default=30)

    sub.add_parser("export")
    sub.add_parser("audit")

    args = parser.parse_args(argv)
    root = _repo_root()

    if args.cmd == "generate":
        puzzle, meta = generate_scenario(args.family, args.seed, radius=args.radius, difficulty_hint=args.difficulty)
        print(json.dumps({"puzzle": puzzle, "metadata": meta}, indent=2))
        return 0

    if args.cmd == "audit":
        res = audit_content_leakage(root)
        print(json.dumps(res, indent=2))
        return 0 if res["clean"] else 1

    with SimulationGateway(root) as gw:
        if args.cmd == "solve":
            puzzle, _ = _load_puzzle_any(Path(args.puzzle))
            rep = (
                solve_exhaustive_small(puzzle, gw, max_depth=args.max_depth, timeout_sec=args.timeout)
                if args.exhaustive
                else solve_hybrid(puzzle, gw, max_depth=args.max_depth, timeout_sec=args.timeout)
            )
            print(json.dumps({
                "status": rep.status.value,
                "solutionCount": len(rep.solutions),
                "bestScore": rep.best_solution.total_score if rep.best_solution else 0,
                "bestActions": rep.best_solution.actions if rep.best_solution else [],
                "evaluationsUsed": rep.evaluations_used,
                "solveMs": round(rep.solve_ms, 3),
            }, indent=2))
            return 0

        if args.cmd == "optimize":
            puzzle, _ = _load_puzzle_any(Path(args.puzzle))
            rep = solve_hybrid(puzzle, gw, beam_width=14, max_depth=5, timeout_sec=5.0)
            front = pareto_front(rep.solutions)
            print(json.dumps({
                "status": rep.status.value,
                "totalSolutions": len(rep.solutions),
                "paretoCount": len(front),
                "paretoFront": [
                    {"score": s.total_score, "remainingAP": s.remaining_ap, "archetype": s.archetype, "synergies": s.synergies}
                    for s in front
                ],
            }, indent=2))
            return 0

        if args.cmd == "analyze":
            puzzle, meta = _load_puzzle_any(Path(args.puzzle))
            rep = solve_hybrid(puzzle, gw, beam_width=12, max_depth=5, timeout_sec=4.0)
            div = measure_diversity(rep.solutions)
            diff = estimate_difficulty(puzzle, rep, div)
            crowns = calibrate_crown_thresholds(rep.solutions)
            hints = generate_progressive_hints(puzzle, rep.zero_action_eval, rep.best_solution)
            print(json.dumps({
                "puzzleId": puzzle["puzzleId"],
                "solverStatus": rep.status.value,
                "distinctStrategies": div["distinct_count"],
                "archetypes": div["distinct_archetypes"],
                "difficulty": diff,
                "crowns": crowns,
                "hints": hints,
            }, indent=2))
            return 0

        if args.cmd == "validate":
            puzzle, meta = _load_puzzle_any(Path(args.puzzle))
            rep = solve_hybrid(puzzle, gw, beam_width=12, max_depth=5, timeout_sec=4.0)
            verdict = evaluate_quality_gate(puzzle, meta, rep, gw, set())
            print(json.dumps({
                "accepted": verdict.accepted,
                "rejectionCodes": verdict.rejection_codes,
                "fingerprint": verdict.fingerprint,
                "crowns": verdict.crowns,
            }, indent=2))
            return 0 if verdict.accepted else 1

        if args.cmd == "compare":
            puzzle, _ = _load_puzzle_any(Path(args.puzzle))
            a = json.loads(Path(args.actions_a).read_text(encoding="utf-8"))
            b = json.loads(Path(args.actions_b).read_text(encoding="utf-8"))
            ra = gw.evaluate(puzzle, a if isinstance(a, list) else a.get("actions", []), capture_hashes=True)
            rb = gw.evaluate(puzzle, b if isinstance(b, list) else b.get("actions", []), capture_hashes=True)
            print(json.dumps({"a": {"victory": ra.get("victory"), "score": ra.get("totalScore")}, "b": {"victory": rb.get("victory"), "score": rb.get("totalScore")}}, indent=2))
            return 0

        if args.cmd == "benchmark":
            res = build_verified_catalogue(root, gw, target_count=args.count, base_seed=50000, max_attempts=args.count * 2, resume=False)
            print(json.dumps(res, indent=2))
            return 0

        if args.cmd == "build-catalogue":
            res = build_verified_catalogue(
                root, gw, target_count=args.target, base_seed=args.seed, max_attempts=args.max_attempts, resume=not args.no_resume
            )
            print(json.dumps(res, indent=2))
            return 0

        if args.cmd == "build-calendar" or args.cmd == "export":
            res = build_calendar_and_fallbacks(root, gw, days=getattr(args, "days", 30))
            print(json.dumps(res, indent=2))
            return 0

    return 0


if __name__ == "__main__":
    sys.exit(main())
