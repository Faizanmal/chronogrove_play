"""
Chronogrove Phase 05 Master Asset Pipeline CLI (Idempotent Build + Validation).

Usage:
  tools/puzzle_gen/.venv/Scripts/python.exe tools/art_pipeline/exporters/build_all.py
"""
from __future__ import annotations

import hashlib
import json
import sys
from pathlib import Path

PIPELINE_ROOT = Path(__file__).resolve().parents[1]
REPO_ROOT = PIPELINE_ROOT.parents[1]
sys.path.insert(0, str(PIPELINE_ROOT))

from generators.audio_gen import generate_all_audio
from generators.companion_gen import generate_all_companions
from generators.icon_gen import generate_all_icons
from generators.landmark_gen import generate_all_landmarks
from generators.mesh_builder import ELEVATION_STEP, HEX_INNER_RADIUS, HEX_OUTER_RADIUS, write_master_mtl
from generators.palette import generate_palette_atlases
from generators.structure_gen import generate_all_structures
from generators.terrain_gen import generate_all_terrain
from generators.vegetation_gen import generate_all_vegetation
from validators.validate_assets import validate_manifest


def build_all() -> dict:
    art_root = REPO_ROOT / "unity" / "Assets" / "Chronogrove" / "Art"
    models_dir = art_root / "Models"
    textures_dir = art_root / "Textures"
    icons_dir = art_root / "Icons"
    audio_dir = art_root / "Audio"
    svg_dir = PIPELINE_ROOT / "icons_svg"

    textures = generate_palette_atlases(textures_dir)
    write_master_mtl(models_dir / "chronogrove_master.mtl", "../Textures/T_Chronogrove_Palette_D.png")

    meshes = []
    meshes.extend(generate_all_terrain(models_dir))
    meshes.extend(generate_all_structures(models_dir))
    meshes.extend(generate_all_landmarks(models_dir))
    meshes.extend(generate_all_vegetation(models_dir))
    meshes.extend(generate_all_companions(models_dir))

    icons = generate_all_icons(svg_dir, icons_dir)
    audio = generate_all_audio(audio_dir)

    manifest = {
        "schemaVersion": 1,
        "artStyle": "Enchanted Miniature Engineering",
        "generatorMode": "PurePythonProcedural (Blender 4.x bpy scripts ready in tools/art_pipeline/blender/)",
        "coordinateStandard": {
            "hexOuterRadius": HEX_OUTER_RADIUS,
            "hexInnerRadius": round(HEX_INNER_RADIUS, 6),
            "elevationStep": ELEVATION_STEP,
            "hexOrientation": "PointyTopAxial",
            "rotationStepDeg": 60,
            "primaryForwardAxis": "+X (HexDirection.East = 0)",
        },
        "textures": textures,
        "meshes": meshes,
        "icons": icons,
        "audio": audio,
    }

    # Deterministic content hash over all generated mesh OBJ files
    h = hashlib.sha256()
    for m in sorted(meshes, key=lambda x: x["assetId"]):
        h.update(m["assetId"].encode("utf-8"))
        h.update(Path(m["file"]).read_bytes())
    manifest["deterministicMeshDigest"] = h.hexdigest()

    validation = validate_manifest(manifest)
    manifest["validation"] = validation

    recipes_dir = PIPELINE_ROOT / "recipes"
    recipes_dir.mkdir(parents=True, exist_ok=True)
    manifest_json = json.dumps(manifest, indent=2)
    (recipes_dir / "asset_manifest.json").write_text(manifest_json, encoding="utf-8")
    (art_root / "asset_manifest.json").write_text(manifest_json, encoding="utf-8")

    return manifest


def main() -> None:
    manifest = build_all()
    val = manifest["validation"]
    print(json.dumps(val, indent=2))
    print(f"DETERMINISTIC_MESH_DIGEST={manifest['deterministicMeshDigest']}")
    if not val["valid"]:
        sys.exit(1)


if __name__ == "__main__":
    main()
