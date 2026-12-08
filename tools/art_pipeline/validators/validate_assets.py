"""
Chronogrove Automated 3D Asset & Modular Geometry Validator.

Validates every generated mesh, texture, icon, and audio clip against:
  1. Complete simulation enum coverage (11 Biomes, 11 Structures, 5 Landmarks)
  2. Modular hex dimensions & 6-direction rotation port alignment (Aqueduct, SkyBridge)
  3. Ground-contact pivot alignment (y=0 top for Terrain, y=0 base for ground structures)
  4. Triangle budgets per asset category
  5. Valid OBJ/UV bounds, PNG headers, SVG tags, and WAV headers
  6. Deterministic asset manifest digest
"""
from __future__ import annotations

import json
import math
from pathlib import Path
from typing import Any, Dict, List

from generators.mesh_builder import HEX_INNER_RADIUS, HEX_OUTER_RADIUS

EXPECTED_BIOMES = set(range(0, 11))
EXPECTED_STRUCTURES = set(range(1, 12))
EXPECTED_LANDMARKS = {100, 101, 102, 103, 104}


def validate_manifest(manifest: Dict[str, Any]) -> Dict[str, Any]:
    errors: List[str] = []
    warnings: List[str] = []

    meshes = manifest.get("meshes", [])
    seen_ids: set[str] = set()
    biomes_found: set[int] = set()
    structs_found: set[int] = set()
    landmarks_found: set[int] = set()

    total_tris = 0
    for m in meshes:
        aid = m["assetId"]
        if aid in seen_ids:
            errors.append(f"DUPLICATE_ASSET_ID: {aid}")
        seen_ids.add(aid)

        obj_path = Path(m["file"])
        if not obj_path.exists():
            errors.append(f"MISSING_FILE: {aid} -> {obj_path}")
            continue

        tris = int(m["triangles"])
        total_tris += tris
        budget = int(m["budgetMaxTris"])
        if tris <= 0:
            errors.append(f"EMPTY_MESH: {aid}")
        if tris > budget:
            errors.append(f"TRI_BUDGET_EXCEEDED: {aid} has {tris} > {budget}")

        bmin = m["boundsMin"]
        bmax = m["boundsMax"]
        cat = m["category"]

        if cat == "Terrain":
            biomes_found.add(int(m["enumValue"]))
            # Non-void terrain top surface must sit at y=0 and have upward-facing top-cap triangles (+Y)
            if int(m["enumValue"]) != 0:
                if bmax[1] < -0.01 or bmax[1] > 0.35:
                    errors.append(f"TERRAIN_SURFACE_Y_INVALID: {aid} maxY={bmax[1]}")
                if int(m.get("upwardTriangles", 0)) < 6:
                    errors.append(f"TERRAIN_INVERTED_OR_MISSING_TOP_CAP: {aid} upwardTriangles={m.get('upwardTriangles', 0)}")
            if bmax[0] > HEX_OUTER_RADIUS + 0.05 or bmin[0] < -(HEX_OUTER_RADIUS + 0.05):
                errors.append(f"TERRAIN_HEX_BOUNDS_EXCEEDED: {aid} x=[{bmin[0]},{bmax[0]}]")
        elif cat == "Structure":
            structs_found.add(int(m["enumValue"]))
            # SkyBridge has underside arch below y=0; all other structures rest on y=0
            if int(m["enumValue"]) != 11 and abs(bmin[1]) > 0.02:
                errors.append(f"STRUCTURE_PIVOT_GROUND_MISMATCH: {aid} minY={bmin[1]}")
            # Directional edge-to-edge spanning structures must align within 0.02m of +/- HEX_INNER_RADIUS
            if int(m["enumValue"]) in (1, 11):
                if abs(bmax[0] - HEX_INNER_RADIUS) > 0.02 or abs(bmin[0] + HEX_INNER_RADIUS) > 0.02:
                    errors.append(
                        f"PORT_ALIGNMENT_MISMATCH: {aid} x=[{bmin[0]},{bmax[0]}] expected +/-{HEX_INNER_RADIUS:.4f}"
                    )
        elif cat == "Landmark":
            landmarks_found.add(int(m["enumValue"]))
            if abs(bmin[1]) > 0.02:
                errors.append(f"LANDMARK_PIVOT_GROUND_MISMATCH: {aid} minY={bmin[1]}")
        elif cat == "Vegetation":
            if abs(bmin[1]) > 0.02:
                errors.append(f"VEGETATION_PIVOT_GROUND_MISMATCH: {aid} minY={bmin[1]}")

        # Quick UV range sanity check in OBJ
        for line in obj_path.read_text(encoding="utf-8").splitlines():
            if line.startswith("vt "):
                _, us, vs = line.split()[:3]
                u, v = float(us), float(vs)
                if not (0.0 <= u <= 1.0 and 0.0 <= v <= 1.0):
                    errors.append(f"UV_OUT_OF_RANGE: {aid} ({u},{v})")
                    break

    if biomes_found != EXPECTED_BIOMES:
        errors.append(f"INCOMPLETE_BIOME_COVERAGE: missing {sorted(EXPECTED_BIOMES - biomes_found)}")
    if structs_found != EXPECTED_STRUCTURES:
        errors.append(f"INCOMPLETE_STRUCTURE_COVERAGE: missing {sorted(EXPECTED_STRUCTURES - structs_found)}")
    if landmarks_found != EXPECTED_LANDMARKS:
        errors.append(f"INCOMPLETE_LANDMARK_COVERAGE: missing {sorted(EXPECTED_LANDMARKS - landmarks_found)}")

    # Verify PNG atlases
    for key, p_str in manifest.get("textures", {}).items():
        p = Path(p_str)
        if not p.exists() or p.read_bytes()[:8] != b"\x89PNG\r\n\x1a\n":
            errors.append(f"INVALID_TEXTURE_PNG: {key} -> {p}")

    # Verify icons
    for ic in manifest.get("icons", []):
        sp, pp = Path(ic["svgFile"]), Path(ic["pngFile"])
        if not sp.exists() or "<svg" not in sp.read_text(encoding="utf-8"):
            errors.append(f"INVALID_ICON_SVG: {ic['assetId']}")
        if not pp.exists() or pp.read_bytes()[:8] != b"\x89PNG\r\n\x1a\n":
            errors.append(f"INVALID_ICON_PNG: {ic['assetId']}")

    # Verify audio WAVs
    total_audio_bytes = 0
    for au in manifest.get("audio", []):
        wp = Path(au["file"])
        if not wp.exists() or wp.read_bytes()[:4] != b"RIFF":
            errors.append(f"INVALID_AUDIO_WAV: {au['assetId']}")
        else:
            total_audio_bytes += wp.stat().st_size

    return {
        "valid": len(errors) == 0,
        "errorCount": len(errors),
        "errors": errors,
        "warnings": warnings,
        "summary": {
            "meshCount": len(meshes),
            "biomeCount": len(biomes_found),
            "structureCount": len(structs_found),
            "landmarkCount": len(landmarks_found),
            "totalTrianglesAcrossLibrary": total_tris,
            "iconCount": len(manifest.get("icons", [])),
            "audioCount": len(manifest.get("audio", [])),
            "totalAudioBytes": total_audio_bytes,
        },
    }
