from __future__ import annotations

import json
import time
from collections import Counter
from pathlib import Path
from typing import Any

from .gateway import SimulationGateway
from .intelligence import (
    evaluate_quality_gate,
    generate_progressive_hints,
    pareto_front,
    revalidate_world_variant,
)
from .models import (
    DifficultyTier,
    STRUCT_CISTERN,
    STRUCT_SEEDSHRINE,
    STRUCT_STONEBARRIER,
    WorldModifier,
)
from .scenarios import CRISIS_FAMILIES, generate_scenario
from .solver import solve_hybrid

FORBIDDEN_PLAYER_KEYS = frozenset({
    "winningActions",
    "verifiedSolutions",
    "solverLogs",
    "paretoSolutions",
    "privateEvidence",
    "referenceActions",
})


def build_verified_catalogue(
    repo_root: Path,
    gateway: SimulationGateway,
    *,
    target_count: int = 100,
    base_seed: int = 10000,
    max_attempts: int = 450,
    resume: bool = True,
) -> dict[str, Any]:
    """
    Resumable offline catalogue generator.
    Writes:
      - Player-facing puzzles: content/puzzles/<puzzleId>.json (NO winning actions!)
      - Runtime-safe manifest: content/manifests/catalogue.manifest.json
      - Private validation evidence: tools/puzzle_gen/private_evidence/<puzzleId>.evidence.json
      - Resumable checkpoint: tools/puzzle_gen/private_evidence/checkpoint.jsonl
    """
    content_puzzles_dir = repo_root / "content" / "puzzles"
    content_manifests_dir = repo_root / "content" / "manifests"
    private_dir = repo_root / "tools" / "puzzle_gen" / "private_evidence"
    for d in (content_puzzles_dir, content_manifests_dir, private_dir):
        d.mkdir(parents=True, exist_ok=True)

    checkpoint_path = private_dir / "checkpoint.jsonl"
    accepted_entries: list[dict[str, Any]] = []
    seen_fps: set[str] = set()
    seen_ids: set[str] = set()
    rejection_counts: Counter[str] = Counter()
    total_candidates = 0
    solver_times_ms: list[float] = []
    total_evals = 0

    if resume and checkpoint_path.exists():
        for line in checkpoint_path.read_text(encoding="utf-8").splitlines():
            if not line.strip():
                continue
            rec = json.loads(line)
            if rec.get("accepted"):
                accepted_entries.append(rec["manifestEntry"])
                seen_fps.add(rec["fingerprint"])
                seen_ids.add(rec["manifestEntry"]["puzzleId"])

    t0 = time.perf_counter()
    # Balanced schedule across all 12 crisis families and 5 difficulty targets
    diff_cycle = [
        DifficultyTier.DISCOVERY.value,
        DifficultyTier.EXPLORER.value,
        DifficultyTier.ARCHITECT.value,
        DifficultyTier.MASTER.value,
        DifficultyTier.LEGENDARY.value,
    ]
    radius_by_diff = {
        DifficultyTier.DISCOVERY.value: 2,
        DifficultyTier.EXPLORER.value: 3,
        DifficultyTier.ARCHITECT.value: 3,
        DifficultyTier.MASTER.value: 3,
        DifficultyTier.LEGENDARY.value: 4,
    }

    with checkpoint_path.open("a", encoding="utf-8") as ckpt:
        for attempt in range(max_attempts):
            if len(accepted_entries) >= target_count:
                break
            family = CRISIS_FAMILIES[attempt % len(CRISIS_FAMILIES)]
            diff_hint = diff_cycle[(attempt // len(CRISIS_FAMILIES)) % len(diff_cycle)]
            radius = radius_by_diff[diff_hint]
            if family in ("inter_island", "habitat_fragmentation", "combined_restoration") and radius < 3:
                radius = 3
            seed = base_seed + attempt * 17 + 3

            puzzle, meta = generate_scenario(family, seed, radius=radius, difficulty_hint=diff_hint)
            if puzzle["puzzleId"] in seen_ids:
                continue

            total_candidates += 1
            report = solve_hybrid(
                puzzle,
                gateway,
                beam_width=10,
                max_depth=4,
                timeout_sec=1.8,
                search_diverse=True,
            )
            solver_times_ms.append(report.solve_ms)
            total_evals += report.evaluations_used

            verdict = evaluate_quality_gate(
                puzzle,
                meta,
                report,
                gateway,
                seen_fps,
                is_tutorial=(diff_hint == DifficultyTier.DISCOVERY.value),
            )

            if not verdict.accepted:
                for code in verdict.rejection_codes:
                    rejection_counts[code] += 1
                ckpt.write(json.dumps({"puzzleId": puzzle["puzzleId"], "accepted": False, "codes": verdict.rejection_codes}) + "\n")
                continue

            seen_fps.add(verdict.fingerprint)
            seen_ids.add(puzzle["puzzleId"])

            # Player-facing payload (strictly NO solution actions or solver logs!)
            player_payload = {
                "puzzle": puzzle,
                "metadata": {
                    "title": meta["title"],
                    "crisisFamily": family,
                    "dispatch": meta["dispatch"],
                    "difficultyTier": verdict.difficulty["tier"],
                    "crownThresholds": {
                        "mode": verdict.crowns["mode"],
                        "crown1": verdict.crowns["crown1"],
                        "crown2": verdict.crowns["crown2"],
                        "crown3": verdict.crowns["crown3"],
                    },
                    "rulesVersion": puzzle["rulesVersion"],
                    "puzzleDigest": report.zero_action_eval.get("puzzleDigest", ""),
                },
            }
            (content_puzzles_dir / f"{puzzle['puzzleId']}.json").write_text(
                json.dumps(player_payload, indent=2), encoding="utf-8"
            )

            # Private validation evidence (strictly outside content/)
            pareto_sols = pareto_front(report.solutions)
            hints = generate_progressive_hints(puzzle, report.zero_action_eval, report.best_solution)
            evidence_payload = {
                "puzzleId": puzzle["puzzleId"],
                "puzzleDigest": report.zero_action_eval.get("puzzleDigest", ""),
                "solverStatus": report.status.value,
                "searchMethod": report.search_method,
                "evaluationsUsed": report.evaluations_used,
                "solveMs": round(report.solve_ms, 3),
                "difficulty": verdict.difficulty,
                "diversity": {
                    "distinctCount": verdict.diversity["distinct_count"],
                    "maxJaccardDistance": verdict.diversity["max_jaccard_distance"],
                    "distinctArchetypes": verdict.diversity["distinct_archetypes"],
                },
                "crownCalibration": verdict.crowns,
                "playtest": verdict.playtest,
                "fingerprint": verdict.fingerprint,
                "progressiveHints": hints,
                "plausibleFail": report.plausible_fail,
                "verifiedSolutions": [
                    {
                        "actions": s.actions,
                        "totalScore": s.total_score,
                        "crowns": s.crowns,
                        "scoreBreakdown": s.score_breakdown,
                        "remainingAP": s.remaining_ap,
                        "synergies": s.synergies,
                        "archetype": s.archetype,
                        "finalStateHash": s.final_state_hash,
                        "finalResultHash": s.final_result_hash,
                    }
                    for s in report.solutions[:5]
                ],
                "paretoCount": len(pareto_sols),
            }
            (private_dir / f"{puzzle['puzzleId']}.evidence.json").write_text(
                json.dumps(evidence_payload, indent=2), encoding="utf-8"
            )

            manifest_entry = {
                "puzzleId": puzzle["puzzleId"],
                "puzzleDigest": report.zero_action_eval.get("puzzleDigest", ""),
                "contentVersion": "1.0.0",
                "rulesVersion": puzzle["rulesVersion"],
                "crisisFamily": family,
                "difficultyTier": verdict.difficulty["tier"],
                "difficultyProxy": verdict.difficulty["proxyScore"],
                "radius": puzzle["radius"],
                "totalTicks": puzzle["totalTicks"],
                "distinctStrategyCount": verdict.diversity["distinct_count"],
                "crownThresholds": {
                    "crown1": verdict.crowns["crown1"],
                    "crown2": verdict.crowns["crown2"],
                    "crown3": verdict.crowns["crown3"],
                },
                "compatibilityTags": ["standard", family],
            }
            accepted_entries.append(manifest_entry)
            ckpt.write(
                json.dumps({"accepted": True, "fingerprint": verdict.fingerprint, "manifestEntry": manifest_entry}) + "\n"
            )
            ckpt.flush()

    elapsed_sec = time.perf_counter() - t0
    manifest_doc = {
        "schemaVersion": 1,
        "contentVersion": "1.0.0",
        "rulesVersion": "1.0.0",
        "count": len(accepted_entries),
        "puzzles": accepted_entries,
    }
    (content_manifests_dir / "catalogue.manifest.json").write_text(
        json.dumps(manifest_doc, indent=2), encoding="utf-8"
    )

    solver_times_ms.sort()
    median_ms = solver_times_ms[len(solver_times_ms) // 2] if solver_times_ms else 0.0
    p95_ms = solver_times_ms[int(len(solver_times_ms) * 0.95)] if solver_times_ms else 0.0

    return {
        "targetCount": target_count,
        "acceptedCount": len(accepted_entries),
        "totalCandidatesGenerated": total_candidates,
        "rejectedCount": max(0, total_candidates - len(accepted_entries)),
        "rejectionReasons": dict(rejection_counts),
        "familyDistribution": dict(Counter(e["crisisFamily"] for e in accepted_entries)),
        "difficultyDistribution": dict(Counter(e["difficultyTier"] for e in accepted_entries)),
        "elapsedSec": round(elapsed_sec, 3),
        "medianSolverMs": round(median_ms, 3),
        "p95SolverMs": round(p95_ms, 3),
        "totalAuthoritativeEvals": total_evals,
        "gatewayOverhead": gateway.overhead_summary(),
    }


def build_calendar_and_fallbacks(repo_root: Path, gateway: SimulationGateway, days: int = 30) -> dict[str, Any]:
    """
    Builds:
      - 30-day launch calendar (`content/calendars/launch-30-days.json`) avoiding consecutive repeats & advanced fatigue
      - 14 emergency fallback challenges (`content/fallback/emergency-14.json`) strictly disjoint from launch calendar
      - 4 weekly finale candidates (`content/calendars/weekly-finales.json`)
      - 3 WorldModifier branching variants (`content/world-variants/branching-sample.json`)
    """
    manifest = json.loads((repo_root / "content" / "manifests" / "catalogue.manifest.json").read_text(encoding="utf-8"))
    pool: list[dict[str, Any]] = list(manifest["puzzles"])

    used: set[str] = set()
    calendar: list[dict[str, Any]] = []
    weekly_finales: list[dict[str, Any]] = []

    # Day-of-week progression: Mon Discovery/Explorer -> Tue-Wed Explorer/Architect -> Thu-Fri Architect/Master -> Sat Master -> Sun Weekly Finale
    for day in range(1, days + 1):
        dow = (day - 1) % 7
        prev_family = calendar[-1]["crisisFamily"] if calendar else ""
        if dow == 6:
            preferred = ("Legendary", "Master", "Architect")
        elif dow == 0:
            preferred = ("Discovery", "Explorer")
        elif dow in (1, 2):
            preferred = ("Explorer", "Architect")
        else:
            preferred = ("Architect", "Master", "Explorer")

        chosen = None
        for tier in preferred:
            for item in pool:
                if item["puzzleId"] not in used and item["difficultyTier"] == tier and item["crisisFamily"] != prev_family:
                    chosen = item
                    break
            if chosen:
                break
        if chosen is None:
            for item in pool:
                if item["puzzleId"] not in used and item["crisisFamily"] != prev_family:
                    chosen = item
                    break
        if chosen is None:
            for item in pool:
                if item["puzzleId"] not in used:
                    chosen = item
                    break
        if chosen is None:
            break

        used.add(chosen["puzzleId"])
        entry = {
            "day": day,
            "isWeeklyFinale": dow == 6,
            "puzzleId": chosen["puzzleId"],
            "puzzleDigest": chosen["puzzleDigest"],
            "crisisFamily": chosen["crisisFamily"],
            "difficultyTier": chosen["difficultyTier"],
        }
        calendar.append(entry)
        if dow == 6 and len(weekly_finales) < 4:
            weekly_finales.append(entry)

    # 14 disjoint emergency fallbacks covering as many families as possible
    fallbacks: list[dict[str, Any]] = []
    fb_families: set[str] = set()
    for item in pool:
        if len(fallbacks) >= 14:
            break
        if item["puzzleId"] not in used and item["crisisFamily"] not in fb_families:
            fallbacks.append(item)
            used.add(item["puzzleId"])
            fb_families.add(item["crisisFamily"])
    for item in pool:
        if len(fallbacks) >= 14:
            break
        if item["puzzleId"] not in used:
            fallbacks.append(item)
            used.add(item["puzzleId"])

    (repo_root / "content" / "calendars").mkdir(parents=True, exist_ok=True)
    (repo_root / "content" / "fallback").mkdir(parents=True, exist_ok=True)
    (repo_root / "content" / "world-variants").mkdir(parents=True, exist_ok=True)

    (repo_root / "content" / "calendars" / "launch-30-days.json").write_text(
        json.dumps({"days": len(calendar), "schedule": calendar}, indent=2), encoding="utf-8"
    )
    (repo_root / "content" / "calendars" / "weekly-finales.json").write_text(
        json.dumps({"count": len(weekly_finales), "finales": weekly_finales}, indent=2), encoding="utf-8"
    )
    (repo_root / "content" / "fallback" / "emergency-14.json").write_text(
        json.dumps({"count": len(fallbacks), "puzzles": fallbacks}, indent=2), encoding="utf-8"
    )

    # Generate 3 branching WorldModifier variants from the first calendar puzzle
    base_id = calendar[0]["puzzleId"]
    base_doc = json.loads((repo_root / "content" / "puzzles" / f"{base_id}.json").read_text(encoding="utf-8"))
    base_puzzle = base_doc["puzzle"]
    modifiers = [
        WorldModifier("mod-verdant-canopy", "Verdant Canopy", "+120 initial soil moisture & +1 SeedShrine", moisture_delta=120, bonus_inventory={STRUCT_SEEDSHRINE: 1}),
        WorldModifier("mod-sky-cisterns", "Sky Cistern Reserves", "+1 AP & +1 Cistern for drought resilience", ap_delta=1, bonus_inventory={STRUCT_CISTERN: 1}),
        WorldModifier("mod-ember-bastion", "Ember Bastion", "+20 temp pressure & +1 StoneBarrier", temp_delta=20, bonus_inventory={STRUCT_STONEBARRIER: 1}),
    ]
    variants_public = []
    variants_private = []
    for mod in modifiers:
        res = revalidate_world_variant(base_puzzle, mod, gateway)
        variants_public.append({
            "modifierId": res["modifierId"],
            "modifierName": res["modifierName"],
            "variantPuzzleId": res["variantPuzzleId"],
            "valid": res["valid"],
            "fallbackRequired": res["fallbackRequired"],
            "puzzle": res["puzzle"],
        })
        variants_private.append({
            "modifierId": res["modifierId"],
            "variantPuzzleId": res["variantPuzzleId"],
            "valid": res["valid"],
            "bestKnownScore": res["bestKnownScore"],
            "bestActions": res["bestActions"],
        })

    (repo_root / "content" / "world-variants" / "branching-sample.json").write_text(
        json.dumps({"basePuzzleId": base_id, "variants": variants_public}, indent=2), encoding="utf-8"
    )
    (repo_root / "tools" / "puzzle_gen" / "private_evidence" / "branching-sample.evidence.json").write_text(
        json.dumps({"basePuzzleId": base_id, "variants": variants_private}, indent=2), encoding="utf-8"
    )

    return {
        "calendarDays": len(calendar),
        "weeklyFinales": len(weekly_finales),
        "fallbackCount": len(fallbacks),
        "validWorldVariants": sum(1 for v in variants_public if v["valid"]),
    }


def audit_content_leakage(repo_root: Path) -> dict[str, Any]:
    """Scans all player-facing JSON files under content/ to guarantee zero solution leakage."""
    content_dir = repo_root / "content"
    leaks: list[str] = []
    checked = 0
    if content_dir.exists():
        for p in content_dir.rglob("*.json"):
            checked += 1
            text = p.read_text(encoding="utf-8")
            data = json.loads(text)
            stack = [data]
            while stack:
                cur = stack.pop()
                if isinstance(cur, dict):
                    for k, v in cur.items():
                        if k in FORBIDDEN_PLAYER_KEYS:
                            leaks.append(f"{p.relative_to(repo_root)} contains forbidden key '{k}'")
                        stack.append(v)
                elif isinstance(cur, list):
                    stack.extend(cur)
    return {"filesChecked": checked, "leaks": leaks, "clean": len(leaks) == 0}
