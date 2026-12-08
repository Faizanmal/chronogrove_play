"""
Chronogrove Procedural Immutable Landmark Collection (All 5 Simulation Landmarks).

Exact StructureType enum mapping (100..104):
  100 AncientSpring    - Sculpted tiered stone fountain basin with luminous turquoise spring surge
  101 Settlement       - Miniature fantasy village cluster (healthy, damaged/collapsed, restored variants)
  102 AncientMonolith  - Towering carved runic obelisk with floating crystal core (dormant/charging/active)
  103 WildlifeHabitat  - Sheltered ancient stone arch & mossy hollow sanctuary
  104 VolcanicVent     - Jagged dark basalt caldera chimney with glowing magma core
"""
from __future__ import annotations

import math
from pathlib import Path
from typing import Any, Dict, List

from .mesh_builder import MeshBuilder


def _build_ancient_spring() -> MeshBuilder:
    mb = MeshBuilder("SM_Landmark_AncientSpring_v01")
    mb.set_group("fountain_stone")
    mb.set_material("MAT_Chronogrove_Master")
    # Tiered carved stone amphitheater basin
    mb.add_prism((0.0, 0.0), 0.0, 0.14, 0.72, 0.66, 8, "stone_shadow", "stone_limestone")
    mb.add_prism((0.0, 0.0), 0.14, 0.34, 0.62, 0.58, 8, "stone_limestone", "stone_warm")
    # Central ancient spring spout obelisk
    mb.add_prism((0.0, 0.0), 0.24, 0.74, 0.22, 0.14, 6, "stone_ruins", "brass_ancient", 30.0)
    # 6 brass spout nozzles radiating toward hex directions
    for i in range(6):
        ang = math.radians(60.0 * i)
        px, pz = 0.22 * math.cos(ang), 0.22 * math.sin(ang)
        mb.add_box((px, 0.56, pz), (0.16, 0.06, 0.07), "brass_ancient", rot_deg=60.0 * i)
    # Turquoise spring pool + cresting water dome
    mb.set_group("water_surface")
    mb.set_material("MAT_Chronogrove_Water")
    mb.add_prism((0.0, 0.0), 0.22, 0.31, 0.52, 0.52, 8, "water_turquoise", "water_turquoise")
    mb.add_dome((0.0, 0.74, 0.0), 0.16, 0.18, "water_foam", rings=2, segments=6)
    return mb


def _build_settlement(variant: str = "healthy") -> MeshBuilder:
    suffix = {"healthy": "v01", "damaged": "Damaged_v01", "restored": "Restored_v01"}[variant]
    mb = MeshBuilder(f"SM_Landmark_Settlement_{suffix}")
    mb.set_group("village_base")
    mb.set_material("MAT_Chronogrove_Master")

    roof_swatch = "roof_terracotta" if variant != "damaged" else "scorched_char"
    wall_swatch = "plaster_cream" if variant != "damaged" else "stone_shadow"
    win_swatch = "window_warm" if variant != "damaged" else "disabled_gray"

    # Cobblestone village plaza plinth
    mb.add_prism((0.0, 0.0), 0.0, 0.10, 0.74, 0.70, 6, "stone_shadow", "stone_warm", 30.0)

    # Central guildhall / watchtower
    tower_h = 0.58 if variant != "damaged" else 0.34
    mb.add_box((0.0, 0.10 + tower_h * 0.5, -0.04), (0.36, tower_h, 0.34), wall_swatch, bevel=0.015)
    if variant != "damaged":
        mb.add_prism((0.0, -0.04), 0.10 + tower_h, 0.10 + tower_h + 0.26, 0.28, 0.02, 4, roof_swatch, roof_swatch, 45.0)
        mb.add_box((0.0, 0.10 + tower_h + 0.26, -0.04), (0.04, 0.14, 0.04), "brass_ancient")

    # 3 charming miniature surrounding cottages
    cottages = [
        (-0.36, 0.24, 25.0, 0.26, 0.26, 0.24),
        (0.36, 0.22, -30.0, 0.28, 0.24, 0.24),
        (0.18, -0.38, 15.0, 0.25, 0.22, 0.22),
    ]
    for cx, cz, rot, sx, sy, sz in cottages:
        h = sy if variant != "damaged" else sy * 0.55
        mb.add_box((cx, 0.10 + h * 0.5, cz), (sx, h, sz), wall_swatch, rot_deg=rot, bevel=0.01)
        if variant != "damaged":
            mb.add_prism((cx, cz), 0.10 + h, 0.10 + h + 0.16, max(sx, sz) * 0.72, 0.02, 4, roof_swatch, roof_swatch, rot + 45.0)

    # Restored variant adds warm lantern & garden bloom accents
    if variant == "restored":
        mb.add_prism((-0.38, -0.28), 0.10, 0.28, 0.12, 0.04, 6, "meadow_sunlit")
        mb.add_prism((-0.26, -0.34), 0.10, 0.22, 0.09, 0.03, 6, "flower_gold")

    # Warm glowing windows / central lantern beacon
    mb.set_group("lantern_windows")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_box((0.0, 0.36, 0.135), (0.11, 0.12, 0.02), win_swatch)
    mb.add_box((0.185, 0.36, -0.04), (0.02, 0.12, 0.10), win_swatch)
    if variant == "restored":
        mb.add_dome((0.0, 0.10 + tower_h + 0.36, -0.04), 0.06, 0.06, "energy_core", rings=2, segments=6, full_sphere=True)
    return mb


def _build_ancient_monolith() -> MeshBuilder:
    mb = MeshBuilder("SM_Landmark_AncientMonolith_v01")
    mb.set_group("monolith_stone")
    mb.set_material("MAT_Chronogrove_Master")
    # Stepped hexagonal runic dais
    mb.add_prism((0.0, 0.0), 0.0, 0.14, 0.68, 0.60, 6, "stone_shadow", "stone_ruins", 30.0)
    mb.add_prism((0.0, 0.0), 0.14, 0.26, 0.52, 0.44, 6, "stone_ruins", "brass_ancient", 30.0)
    # Split twin ancient obelisk pillars framing the floating rune core
    mb.add_box((-0.22, 0.88, 0.0), (0.16, 1.24, 0.24), "stone_ruins", bevel=0.02)
    mb.add_box((0.22, 0.88, 0.0), (0.16, 1.24, 0.24), "stone_ruins", bevel=0.02)
    # Brass capstone arch
    mb.add_box((0.0, 1.54, 0.0), (0.64, 0.12, 0.26), "brass_ancient", bevel=0.02)
    # Floating luminous rune crystal core (driven by dormant/charging/activated state in Phase 06)
    mb.set_group("monolith_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_prism((0.0, 0.0), 0.56, 0.90, 0.02, 0.14, 6, "monolith_rune")
    mb.add_prism((0.0, 0.0), 0.90, 1.24, 0.14, 0.02, 6, "monolith_rune")
    return mb


def _build_wildlife_habitat() -> MeshBuilder:
    mb = MeshBuilder("SM_Landmark_WildlifeHabitat_v01")
    mb.set_group("habitat_sanctuary")
    mb.set_material("MAT_Chronogrove_Master")
    # Mossy earthen mound & stone arch sanctuary
    mb.add_prism((0.0, 0.0), 0.0, 0.14, 0.68, 0.58, 8, "fertile_loam", "moss_guardian")
    mb.add_box((-0.30, 0.36, 0.0), (0.18, 0.48, 0.24), "stone_limestone", bevel=0.025)
    mb.add_box((0.30, 0.36, 0.0), (0.18, 0.48, 0.24), "stone_limestone", bevel=0.025)
    mb.add_box((0.0, 0.62, 0.0), (0.80, 0.16, 0.26), "stone_warm", bevel=0.03)
    # Lush canopy crown & wildflower cluster
    mb.set_group("habitat_foliage")
    mb.set_material("MAT_Chronogrove_Foliage")
    mb.add_dome((-0.24, 0.72, 0.04), 0.26, 0.22, "forest_canopy", rings=2, segments=7)
    mb.add_dome((0.26, 0.70, -0.04), 0.24, 0.20, "meadow_sunlit", rings=2, segments=7)
    mb.add_prism((0.0, 0.32), 0.14, 0.24, 0.10, 0.04, 5, "flower_gold")
    return mb


def _build_volcanic_vent() -> MeshBuilder:
    mb = MeshBuilder("SM_Landmark_VolcanicVent_v01")
    mb.set_group("volcano_cone")
    mb.set_material("MAT_Chronogrove_Master")
    # Jagged layered basalt caldera cone
    mb.add_prism((0.0, 0.0), 0.0, 0.24, 0.74, 0.58, 7, "basalt_dark", "basalt_rim")
    mb.add_prism((0.0, 0.0), 0.24, 0.62, 0.56, 0.34, 7, "basalt_dark", "basalt_rim", 20.0)
    # Perimeter jagged crags
    for i in range(4):
        ang = math.radians(90.0 * i + 25.0)
        px, pz = 0.48 * math.cos(ang), 0.48 * math.sin(ang)
        mb.add_prism((px, pz), 0.0, 0.38 + (i % 2) * 0.12, 0.16, 0.04, 5, "basalt_dark")
    # Glowing magma caldera throat
    mb.set_group("magma_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_prism((0.0, 0.0), 0.56, 0.65, 0.26, 0.24, 7, "lava_magma", "wildfire_yellow")
    return mb


def generate_all_landmarks(models_dir: Path) -> List[Dict[str, Any]]:
    """Generate all 5 immutable landmarks (+ Settlement damage/restored variants)."""
    out_dir = models_dir / "Landmarks"
    specs = [
        (100, "AncientSpring", _build_ancient_spring(), 1500),
        (101, "Settlement", _build_settlement("healthy"), 1500),
        (101, "Settlement_Damaged", _build_settlement("damaged"), 1500),
        (101, "Settlement_Restored", _build_settlement("restored"), 1500),
        (102, "AncientMonolith", _build_ancient_monolith(), 1500),
        (103, "WildlifeHabitat", _build_wildlife_habitat(), 1500),
        (104, "VolcanicVent", _build_volcanic_vent(), 1500),
    ]

    entries: List[Dict[str, Any]] = []
    for enum_val, name, mb, budget in specs:
        asset_id = mb.name
        obj_path = out_dir / f"{asset_id}.obj"
        stats = mb.export_obj(obj_path, mtl_filename="../chronogrove_master.mtl")
        entries.append(
            {
                "assetId": asset_id,
                "category": "Landmark",
                "enumType": "StructureType",
                "enumName": name,
                "enumValue": enum_val,
                "file": str(obj_path.as_posix()),
                "budgetMaxTris": budget,
                "directionalPorts": [],
                "status": "ProductionProcedural",
                **stats,
            }
        )
    return entries
