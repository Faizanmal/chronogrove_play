"""Automated verification tests for Chronogrove Phase 05 Procedural Art Pipeline."""
from __future__ import annotations

import json
import math
import sys
from pathlib import Path

PIPELINE_ROOT = Path(__file__).resolve().parents[1]
REPO_ROOT = PIPELINE_ROOT.parents[1]
sys.path.insert(0, str(PIPELINE_ROOT))

from exporters.build_all import build_all
from generators.mesh_builder import HEX_INNER_RADIUS, hex_direction_vector, rot_y
from validators.validate_assets import validate_manifest


def test_build_all_is_valid_and_deterministic() -> None:
    m1 = build_all()
    m2 = build_all()
    assert m1["validation"]["valid"] is True
    assert m1["validation"]["errorCount"] == 0
    assert m1["deterministicMeshDigest"] == m2["deterministicMeshDigest"]
    assert m1["validation"]["summary"]["biomeCount"] == 11
    assert m1["validation"]["summary"]["structureCount"] == 11
    assert m1["validation"]["summary"]["landmarkCount"] == 5
    assert m1["validation"]["summary"]["meshCount"] == 42
    assert m1["validation"]["summary"]["iconCount"] == 24
    assert m1["validation"]["summary"]["audioCount"] == 10


def test_six_direction_hex_rotation_port_alignment() -> None:
    """Verify rotating primary +X port by 60*d aligns exactly with all 6 HexDirection edge midpoints."""
    expected_dirs = [
        (1.0, 0.0, 0.0),          # 0 East
        (0.5, 0.0, -0.8660254),   # 1 Southeast
        (-0.5, 0.0, -0.8660254),  # 2 Southwest
        (-1.0, 0.0, 0.0),         # 3 West
        (-0.5, 0.0, 0.8660254),   # 4 Northwest
        (0.5, 0.0, 0.8660254),    # 5 Northeast
    ]
    port_pos = (HEX_INNER_RADIUS, 0.0, 0.0)
    for d in range(6):
        vec = hex_direction_vector(d)
        ex, ey, ez = expected_dirs[d]
        assert math.isclose(vec[0], ex, abs_tol=1e-5)
        assert math.isclose(vec[1], ey, abs_tol=1e-5)
        assert math.isclose(vec[2], ez, abs_tol=1e-5)

        rotated = rot_y(port_pos, d * 60.0)
        dist = math.sqrt(rotated[0] ** 2 + rotated[2] ** 2)
        assert math.isclose(dist, HEX_INNER_RADIUS, abs_tol=1e-5)


def test_animatable_submeshes_present_in_waterwheel_and_wind_turbine() -> None:
    manifest = json.loads((PIPELINE_ROOT / "recipes" / "asset_manifest.json").read_text(encoding="utf-8"))
    by_name = {m["enumName"]: m for m in manifest["meshes"] if m["category"] == "Structure"}
    assert "wheel_rotor" in by_name["Waterwheel"]["groups"]
    assert "blade_rotor" in by_name["WindTurbine"]["groups"]
    assert "water_surface" in by_name["Aqueduct"]["groups"]
    assert "water_surface" in by_name["Cistern"]["groups"]
    assert "energy_core" in by_name["RelayPylon"]["groups"]
    assert "energy_core" in by_name["ThermalSpire"]["groups"]


def test_published_unity_manifest_validates_cleanly() -> None:
    unity_manifest = json.loads(
        (REPO_ROOT / "unity" / "Assets" / "Chronogrove" / "Art" / "asset_manifest.json").read_text(encoding="utf-8")
    )
    result = validate_manifest(unity_manifest)
    assert result["valid"] is True
    assert result["errorCount"] == 0
