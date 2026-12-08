"""
Chronogrove Phase 05B Upgraded Immutable Landmark Collection (All 5 Hero Landmarks).

  100 AncientSpring    - Multi-tiered carved limestone sanctuary fountain with 6 brass spouts & turquoise pool
  101 Settlement       - Multi-building miniature hillside village (Healthy, Damaged, Restored) with pitched gable roofs,
                         chimneys, wooden trim, arched doors, glowing windows, cobblestone plaza & planters
  102 AncientMonolith  - Towering carved runic twin-pillar obelisk with 3-tier dais, brass arch & floating rune core
  103 WildlifeHabitat  - Ancient mossy stone sanctuary arch with root-entwined pillars, multi-lobe canopy & flowers
  104 VolcanicVent     - Multi-tiered jagged basalt caldera with fractured rim crags & glowing magma throat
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

    mb.add_prism((0.0, 0.0), 0.0, 0.14, 0.76, 0.70, 8, "stone_shadow", "stone_limestone")
    mb.add_prism((0.0, 0.0), 0.14, 0.36, 0.64, 0.60, 8, "stone_limestone", "stone_warm")
    # 8 carved basin rim coping blocks
    for i in range(8):
        ang = math.radians(45.0 * i)
        px, pz = 0.60 * math.cos(ang), 0.60 * math.sin(ang)
        mb.add_box((px, 0.39, pz), (0.14, 0.08, 0.22), "stone_warm", rot_deg=45.0 * i, bevel=0.015)
    # Fluted central spring obelisk + brass lotus collar
    mb.add_prism((0.0, 0.0), 0.22, 0.82, 0.24, 0.14, 8, "stone_ruins", "brass_ancient")
    mb.add_prism((0.0, 0.0), 0.56, 0.64, 0.26, 0.22, 8, "brass_ancient")
    for i in range(6):
        ang = math.radians(60.0 * i)
        px, pz = 0.25 * math.cos(ang), 0.25 * math.sin(ang)
        mb.add_box((px, 0.60, pz), (0.18, 0.06, 0.075), "brass_ancient", rot_deg=60.0 * i, bevel=0.01)

    mb.set_group("water_surface")
    mb.set_material("MAT_Chronogrove_Water")
    mb.add_prism((0.0, 0.0), 0.24, 0.33, 0.54, 0.54, 8, "water_turquoise", "water_turquoise")
    mb.add_dome((0.0, 0.80, 0.0), 0.18, 0.20, "water_foam", rings=3, segments=8)
    return mb


def _build_settlement(variant: str = "healthy") -> MeshBuilder:
    suffix = {"healthy": "v01", "damaged": "Damaged_v01", "restored": "Restored_v01"}[variant]
    mb = MeshBuilder(f"SM_Landmark_Settlement_{suffix}")
    mb.set_group("village_base")
    mb.set_material("MAT_Chronogrove_Master")

    roof_swatch = "roof_terracotta" if variant != "damaged" else "scorched_char"
    roof_alt = "roof_slate" if variant != "damaged" else "basalt_dark"
    wall_swatch = "plaster_cream" if variant != "damaged" else "stone_shadow"
    win_swatch = "window_warm" if variant != "damaged" else "disabled_gray"

    # Terraced cobblestone village plaza
    mb.add_prism((0.0, 0.0), 0.0, 0.10, 0.78, 0.74, 6, "stone_shadow", "stone_warm", 30.0)
    mb.add_prism((0.0, 0.0), 0.10, 0.14, 0.66, 0.64, 6, "stone_limestone", "stone_warm", 30.0)

    # Central guildhall / watchtower with timber trim, chimney, pitched gable roof & brass spire
    tower_h = 0.56 if variant != "damaged" else 0.32
    mb.add_box((0.0, 0.14 + tower_h * 0.5, -0.06), (0.38, tower_h, 0.36), wall_swatch, bevel=0.015)
    mb.add_box((0.0, 0.14 + tower_h * 0.5, 0.125), (0.12, 0.22, 0.03), "wood_dark")  # Front door
    if variant != "damaged":
        mb.add_gable_roof((0.0, 0.14 + tower_h, -0.06), 0.40, 0.28, 0.38, roof_swatch, rot_deg=0.0)
        mb.add_box((-0.14, 0.14 + tower_h + 0.18, -0.16), (0.09, 0.22, 0.09), "stone_limestone", bevel=0.01)
        mb.add_prism((0.0, -0.06), 0.14 + tower_h + 0.26, 0.14 + tower_h + 0.44, 0.035, 0.01, 6, "brass_ancient")

    # 3 distinct miniature cottages with pitched gable roofs & chimneys
    cottages = [
        (-0.36, 0.24, 24.0, 0.28, 0.26, 0.26, roof_swatch),
        (0.36, 0.20, -28.0, 0.30, 0.25, 0.25, roof_alt),
        (0.18, -0.38, 16.0, 0.27, 0.24, 0.24, roof_swatch),
    ]
    for cx, cz, rot, sx, sy, sz, rcol in cottages:
        h = sy if variant != "damaged" else sy * 0.55
        mb.add_box((cx, 0.14 + h * 0.5, cz), (sx, h, sz), wall_swatch, rot_deg=rot, bevel=0.012)
        if variant != "damaged":
            mb.add_gable_roof((cx, 0.14 + h, cz), sx, 0.18, sz, rcol, rot_deg=rot)

    if variant == "restored":
        mb.set_group("village_foliage")
        mb.set_material("MAT_Chronogrove_Foliage")
        mb.add_dome((-0.38, 0.14, -0.28), 0.16, 0.14, "meadow_sunlit", rings=2, segments=7)
        mb.add_dome((-0.26, 0.14, -0.36), 0.12, 0.11, "forest_canopy", rings=2, segments=6)
        mb.add_dome((-0.36, 0.27, -0.28), 0.05, 0.04, "flower_gold", rings=1, segments=5, full_sphere=True)

    # Warm illuminated windows & lantern beacon
    mb.set_group("lantern_windows")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_box((0.0, 0.44, 0.125), (0.12, 0.12, 0.02), win_swatch)
    mb.add_box((0.195, 0.44, -0.06), (0.02, 0.12, 0.11), win_swatch)
    mb.add_box((-0.195, 0.44, -0.06), (0.02, 0.12, 0.11), win_swatch)
    if variant == "restored":
        mb.add_dome((0.0, 0.14 + tower_h + 0.46, -0.06), 0.065, 0.065, "energy_core", rings=2, segments=8, full_sphere=True)
    return mb


def _build_ancient_monolith() -> MeshBuilder:
    mb = MeshBuilder("SM_Landmark_AncientMonolith_v01")
    mb.set_group("monolith_stone")
    mb.set_material("MAT_Chronogrove_Master")

    mb.add_prism((0.0, 0.0), 0.0, 0.12, 0.72, 0.64, 6, "stone_shadow", "stone_ruins", 30.0)
    mb.add_prism((0.0, 0.0), 0.12, 0.24, 0.58, 0.50, 6, "stone_ruins", "stone_warm", 30.0)
    mb.add_prism((0.0, 0.0), 0.24, 0.32, 0.44, 0.38, 6, "brass_ancient", "stone_ruins", 30.0)
    # Twin carved monolith pillars with stepped brass bindings
    for px in (-0.23, 0.23):
        mb.add_box((px, 0.96, 0.0), (0.17, 1.28, 0.26), "stone_ruins", bevel=0.025)
        mb.add_box((px, 0.68, 0.0), (0.20, 0.07, 0.29), "brass_ancient", bevel=0.01)
        mb.add_box((px, 1.24, 0.0), (0.20, 0.07, 0.29), "brass_ancient", bevel=0.01)
    # Grand capstone arch + brass finial
    mb.add_box((0.0, 1.64, 0.0), (0.70, 0.14, 0.30), "brass_ancient", bevel=0.025)
    mb.add_prism((0.0, 0.0), 1.71, 1.94, 0.12, 0.01, 6, "brass_ancient")

    mb.set_group("monolith_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_prism((0.0, 0.0), 0.58, 0.96, 0.02, 0.16, 6, "monolith_rune")
    mb.add_prism((0.0, 0.0), 0.96, 1.34, 0.16, 0.02, 6, "monolith_rune")
    return mb


def _build_wildlife_habitat() -> MeshBuilder:
    mb = MeshBuilder("SM_Landmark_WildlifeHabitat_v01")
    mb.set_group("habitat_sanctuary")
    mb.set_material("MAT_Chronogrove_Master")

    mb.add_prism((0.0, 0.0), 0.0, 0.15, 0.72, 0.62, 8, "fertile_loam", "moss_guardian")
    mb.add_box((-0.32, 0.38, 0.0), (0.20, 0.50, 0.26), "stone_limestone", bevel=0.03)
    mb.add_box((0.32, 0.38, 0.0), (0.20, 0.50, 0.26), "stone_limestone", bevel=0.03)
    mb.add_box((0.0, 0.66, 0.0), (0.86, 0.18, 0.28), "stone_warm", bevel=0.035)
    mb.add_box((0.0, 0.22, -0.14), (0.36, 0.14, 0.24), "wood_warm", bevel=0.02)

    mb.set_group("habitat_foliage")
    mb.set_material("MAT_Chronogrove_Foliage")
    mb.add_dome((-0.26, 0.74, 0.04), 0.28, 0.24, "forest_canopy", rings=3, segments=8)
    mb.add_dome((0.26, 0.72, -0.04), 0.26, 0.22, "meadow_sunlit", rings=3, segments=8)
    mb.add_dome((0.0, 0.80, 0.0), 0.22, 0.18, "forest_deep", rings=2, segments=7)
    for fx, fz, col in ((-0.20, 0.34, "flower_gold"), (0.02, 0.38, "flower_coral"), (0.22, 0.32, "flower_violet")):
        mb.add_dome((fx, 0.18, fz), 0.07, 0.06, col, rings=2, segments=6, full_sphere=True)
    return mb


def _build_volcanic_vent() -> MeshBuilder:
    mb = MeshBuilder("SM_Landmark_VolcanicVent_v01")
    mb.set_group("volcano_cone")
    mb.set_material("MAT_Chronogrove_Master")

    mb.add_prism((0.0, 0.0), 0.0, 0.24, 0.78, 0.62, 8, "basalt_dark", "basalt_rim")
    mb.add_prism((0.0, 0.0), 0.24, 0.66, 0.58, 0.36, 8, "basalt_dark", "basalt_rim", 22.5)
    for i in range(6):
        ang = math.radians(60.0 * i + 18.0)
        px, pz = 0.50 * math.cos(ang), 0.50 * math.sin(ang)
        mb.add_prism((px, pz), 0.0, 0.36 + (i % 3) * 0.11, 0.16, 0.04, 6, "basalt_dark", "basalt_rim")

    mb.set_group("magma_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_prism((0.0, 0.0), 0.60, 0.70, 0.28, 0.26, 8, "lava_magma", "wildfire_yellow")
    return mb


def generate_all_landmarks(models_dir: Path) -> List[Dict[str, Any]]:
    out_dir = models_dir / "Landmarks"
    specs = [
        (100, "AncientSpring", _build_ancient_spring(), 2000),
        (101, "Settlement", _build_settlement("healthy"), 2500),
        (101, "Settlement_Damaged", _build_settlement("damaged"), 2500),
        (101, "Settlement_Restored", _build_settlement("restored"), 2500),
        (102, "AncientMonolith", _build_ancient_monolith(), 2000),
        (103, "WildlifeHabitat", _build_wildlife_habitat(), 2000),
        (104, "VolcanicVent", _build_volcanic_vent(), 2000),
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
