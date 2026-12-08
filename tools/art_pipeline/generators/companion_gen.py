"""
Chronogrove Original Companion Procedural Prototypes (Mossback, Ripple, Ember).

Status: ProceduralPrototype (honestly tagged; no local AI 3D weights installed on workstation).
Each prototype obeys the exact silhouette, proportions, palette, and game-scale visibility
specifications in docs/COMPANION_ART_SPEC.md.
"""
from __future__ import annotations

import math
from pathlib import Path
from typing import Any, Dict, List

from .mesh_builder import MeshBuilder


def _build_mossback() -> MeshBuilder:
    """Mossback: Miniature turtle-like forest guardian with mossy stone shell & back sprout."""
    mb = MeshBuilder("SM_Companion_Mossback_v01")
    mb.set_group("mossback_body")
    mb.set_material("MAT_Chronogrove_Master")
    # Rounded mossy stone carapace
    mb.add_dome((0.0, 0.14, 0.0), 0.24, 0.18, "shell_stone", rings=3, segments=8)
    mb.add_prism((0.0, 0.0), 0.10, 0.16, 0.25, 0.24, 8, "moss_guardian", "moss_guardian")
    # 4 sturdy stubby stone-and-earth legs
    for lx, lz in ((0.16, 0.14), (0.16, -0.14), (-0.16, 0.14), (-0.16, -0.14)):
        mb.add_prism((lx, lz), 0.0, 0.12, 0.06, 0.05, 5, "fertile_loam")
    # Friendly rounded head facing +X + expressive warm eyes
    mb.add_dome((0.26, 0.15, 0.0), 0.09, 0.08, "meadow_sage", rings=2, segments=6, full_sphere=True)
    mb.add_dome((0.32, 0.17, 0.045), 0.022, 0.022, "ember_eye", rings=1, segments=5, full_sphere=True)
    mb.add_dome((0.32, 0.17, -0.045), 0.022, 0.022, "ember_eye", rings=1, segments=5, full_sphere=True)
    # Miniature forest sprout growing on top of Mossback's shell
    mb.set_group("mossback_sprout")
    mb.set_material("MAT_Chronogrove_Foliage")
    mb.add_prism((0.0, 0.0), 0.31, 0.42, 0.025, 0.015, 5, "wood_warm")
    mb.add_dome((0.04, 0.43, 0.0), 0.08, 0.06, "meadow_sunlit", rings=2, segments=6, full_sphere=True)
    mb.add_dome((-0.05, 0.41, 0.03), 0.06, 0.05, "forest_canopy", rings=2, segments=5, full_sphere=True)
    return mb


def _build_ripple() -> MeshBuilder:
    """Ripple: Expressive translucent turquoise water spirit with flowing crest & orbital droplet ring."""
    mb = MeshBuilder("SM_Companion_Ripple_v01")
    mb.set_group("ripple_body")
    mb.set_material("MAT_Chronogrove_Water")
    # Hovering stylized teardrop aquatic body (ground clearance at y=0.06)
    mb.add_dome((0.0, 0.24, 0.0), 0.18, 0.18, "ripple_spirit", rings=3, segments=8, full_sphere=True)
    mb.add_prism((0.0, 0.0), 0.36, 0.56, 0.13, 0.01, 8, "water_foam", "water_foam")
    # Flowing aquatic wave ribbon halo
    for i in range(6):
        ang = math.radians(60.0 * i)
        px, pz = 0.25 * math.cos(ang), 0.25 * math.sin(ang)
        mb.add_dome((px, 0.16 + 0.04 * math.sin(ang * 2), pz), 0.045, 0.035, "water_turquoise", rings=1, segments=5, full_sphere=True)
    # Bright luminous eyes facing +X
    mb.set_group("ripple_eyes")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_dome((0.16, 0.26, 0.06), 0.026, 0.030, "highlight_white", rings=1, segments=5, full_sphere=True)
    mb.add_dome((0.16, 0.26, -0.06), 0.026, 0.030, "highlight_white", rings=1, segments=5, full_sphere=True)
    return mb


def _build_ember() -> MeshBuilder:
    """Ember: Ancient brass-and-stone mechanical lantern guardian with luminous golden energy core."""
    mb = MeshBuilder("SM_Companion_Ember_v01")
    mb.set_group("ember_chassis")
    mb.set_material("MAT_Chronogrove_Master")
    # Compact weathered stone & brass lantern body hovering over articulated footpads
    mb.add_box((0.0, 0.04, 0.10), (0.14, 0.08, 0.08), "bronze_aged", bevel=0.01)
    mb.add_box((0.0, 0.04, -0.10), (0.14, 0.08, 0.08), "bronze_aged", bevel=0.01)
    mb.add_prism((0.0, 0.0), 0.12, 0.42, 0.17, 0.15, 6, "stone_ruins", "brass_ancient", 30.0)
    # Protective brass lantern ribs & antenna crown
    mb.add_prism((0.0, 0.0), 0.42, 0.50, 0.18, 0.10, 6, "brass_ancient", "brass_ancient", 30.0)
    mb.add_prism((0.0, 0.0), 0.50, 0.62, 0.03, 0.01, 5, "brass_ancient")
    # Floating mechanical side-wings
    mb.add_box((0.0, 0.30, 0.22), (0.12, 0.16, 0.04), "brass_ancient", bevel=0.01)
    mb.add_box((0.0, 0.30, -0.22), (0.12, 0.16, 0.04), "brass_ancient", bevel=0.01)
    # Warm luminous core & visor eye facing +X
    mb.set_group("ember_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_dome((0.15, 0.30, 0.0), 0.055, 0.055, "ember_eye", rings=2, segments=6, full_sphere=True)
    mb.add_dome((0.0, 0.63, 0.0), 0.04, 0.04, "energy_core", rings=1, segments=5, full_sphere=True)
    return mb


def generate_all_companions(models_dir: Path) -> List[Dict[str, Any]]:
    out_dir = models_dir / "Companions"
    specs = [
        ("Mossback", _build_mossback(), 800),
        ("Ripple", _build_ripple(), 800),
        ("Ember", _build_ember(), 800),
    ]
    entries: List[Dict[str, Any]] = []
    for name, mb, budget in specs:
        asset_id = mb.name
        obj_path = out_dir / f"{asset_id}.obj"
        stats = mb.export_obj(obj_path, mtl_filename="../chronogrove_master.mtl")
        entries.append(
            {
                "assetId": asset_id,
                "category": "Companion",
                "enumType": "CompanionId",
                "enumName": name,
                "enumValue": len(entries),
                "file": str(obj_path.as_posix()),
                "budgetMaxTris": budget,
                "directionalPorts": [],
                "status": "ProceduralPrototype",
                **stats,
            }
        )
    return entries
