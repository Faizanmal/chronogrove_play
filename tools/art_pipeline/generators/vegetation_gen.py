"""
Chronogrove Procedural Vegetation & Ecological Prop Collection (Instancing-Compatible).

Covers full ecological lifecycle:
  - Sapling, Mature Broadleaf Tree, Mature Conifer Pine
  - Lush Bush, Grass Tuft, Wildflower Cluster, Wetland Reeds
  - Blight Fungus Cluster, Burned Snag Tree, Snow-Covered Pine
"""
from __future__ import annotations

import math
from pathlib import Path
from typing import Any, Dict, List

from .mesh_builder import MeshBuilder


def _build_sapling() -> MeshBuilder:
    mb = MeshBuilder("SM_Foliage_Sapling_v01")
    mb.set_group("sapling")
    mb.set_material("MAT_Chronogrove_Foliage")
    mb.add_prism((0.0, 0.0), 0.0, 0.22, 0.035, 0.02, 5, "wood_timber")
    mb.add_dome((0.0, 0.24, 0.0), 0.13, 0.14, "meadow_sunlit", rings=2, segments=6, full_sphere=True)
    return mb


def _build_broadleaf_tree() -> MeshBuilder:
    mb = MeshBuilder("SM_Foliage_TreeBroadleaf_v01")
    mb.set_group("tree_trunk")
    mb.set_material("MAT_Chronogrove_Master")
    mb.add_prism((0.0, 0.0), 0.0, 0.42, 0.08, 0.05, 6, "wood_timber")
    mb.set_group("tree_canopy")
    mb.set_material("MAT_Chronogrove_Foliage")
    mb.add_dome((0.0, 0.56, 0.0), 0.28, 0.24, "forest_canopy", rings=2, segments=7, full_sphere=True)
    mb.add_dome((0.14, 0.46, 0.10), 0.18, 0.16, "meadow_sunlit", rings=2, segments=6, full_sphere=True)
    mb.add_dome((-0.14, 0.48, -0.09), 0.17, 0.15, "forest_deep", rings=2, segments=6, full_sphere=True)
    return mb


def _build_conifer_pine(snow: bool = False) -> MeshBuilder:
    name = "SM_Foliage_PineSnow_v01" if snow else "SM_Foliage_Pine_v01"
    mb = MeshBuilder(name)
    mb.set_group("trunk")
    mb.set_material("MAT_Chronogrove_Master")
    mb.add_prism((0.0, 0.0), 0.0, 0.24, 0.06, 0.04, 5, "wood_dark")
    mb.set_group("canopy")
    mb.set_material("MAT_Chronogrove_Foliage")
    c_main = "snow_fresh" if snow else "forest_deep"
    c_top = "snow_fresh" if snow else "forest_canopy"
    mb.add_prism((0.0, 0.0), 0.20, 0.48, 0.28, 0.04, 6, c_main, c_top)
    mb.add_prism((0.0, 0.0), 0.40, 0.68, 0.22, 0.03, 6, c_top, c_top, 30.0)
    mb.add_prism((0.0, 0.0), 0.58, 0.84, 0.15, 0.01, 6, c_top, c_top)
    return mb


def _build_bush() -> MeshBuilder:
    mb = MeshBuilder("SM_Foliage_Bush_v01")
    mb.set_group("bush")
    mb.set_material("MAT_Chronogrove_Foliage")
    mb.add_dome((0.0, 0.0, 0.0), 0.21, 0.19, "forest_canopy", rings=2, segments=6)
    mb.add_dome((0.13, 0.0, 0.08), 0.14, 0.13, "meadow_sunlit", rings=2, segments=5)
    mb.add_dome((-0.12, 0.0, -0.06), 0.13, 0.12, "meadow_sage", rings=2, segments=5)
    return mb


def _build_grass_tuft() -> MeshBuilder:
    mb = MeshBuilder("SM_Foliage_GrassTuft_v01")
    mb.set_group("grass")
    mb.set_material("MAT_Chronogrove_Foliage")
    for i in range(5):
        ang = math.radians(72.0 * i)
        px, pz = 0.08 * math.cos(ang), 0.08 * math.sin(ang)
        mb.add_prism((px, pz), 0.0, 0.16 + (i % 2) * 0.05, 0.045, 0.005, 4, "meadow_sunlit")
    return mb


def _build_wildflowers() -> MeshBuilder:
    mb = MeshBuilder("SM_Foliage_Wildflowers_v01")
    mb.set_group("flowers")
    mb.set_material("MAT_Chronogrove_Foliage")
    swatches = ("flower_gold", "flower_coral", "flower_violet")
    for i in range(6):
        ang = math.radians(60.0 * i)
        r = 0.10 + (i % 2) * 0.07
        px, pz = r * math.cos(ang), r * math.sin(ang)
        h = 0.14 + (i % 3) * 0.03
        mb.add_prism((px, pz), 0.0, h, 0.015, 0.01, 4, "meadow_sage")
        mb.add_dome((px, h + 0.02, pz), 0.045, 0.03, swatches[i % 3], rings=1, segments=5, full_sphere=True)
    return mb


def _build_wetland_reeds() -> MeshBuilder:
    mb = MeshBuilder("SM_Foliage_WetlandReeds_v01")
    mb.set_group("reeds")
    mb.set_material("MAT_Chronogrove_Foliage")
    for i in range(6):
        ang = math.radians(60.0 * i + 12.0)
        r = 0.06 + (i % 3) * 0.05
        px, pz = r * math.cos(ang), r * math.sin(ang)
        h = 0.34 + (i % 2) * 0.10
        mb.add_prism((px, pz), 0.0, h, 0.022, 0.008, 4, "wetland_reed")
        mb.add_prism((px, pz), h - 0.08, h, 0.032, 0.028, 5, "wood_dark")
    return mb


def _build_blight_fungi() -> MeshBuilder:
    mb = MeshBuilder("SM_Foliage_BlightFungi_v01")
    mb.set_group("blight_fungi")
    mb.set_material("MAT_Chronogrove_Master")
    specs = [(0.0, 0.0, 0.24, 0.16), (0.14, 0.10, 0.16, 0.11), (-0.13, 0.08, 0.18, 0.12)]
    for px, pz, h, cap_r in specs:
        mb.add_prism((px, pz), 0.0, h, cap_r * 0.28, cap_r * 0.22, 5, "stone_shadow")
        mb.add_dome((px, h, pz), cap_r, cap_r * 0.55, "blight_violet", rings=2, segments=6)
        mb.add_dome((px, h + cap_r * 0.45, pz), cap_r * 0.35, cap_r * 0.25, "blight_spore", rings=1, segments=5)
    return mb


def _build_burned_snag() -> MeshBuilder:
    mb = MeshBuilder("SM_Foliage_BurnedSnag_v01")
    mb.set_group("burned_snag")
    mb.set_material("MAT_Chronogrove_Master")
    mb.add_prism((0.0, 0.0), 0.0, 0.56, 0.07, 0.025, 5, "scorched_char")
    mb.add_box((0.10, 0.34, 0.0), (0.20, 0.04, 0.04), "scorched_char", rot_deg=15.0)
    mb.add_box((-0.09, 0.42, 0.04), (0.16, 0.035, 0.035), "scorched_char", rot_deg=-25.0)
    return mb


def generate_all_vegetation(models_dir: Path) -> List[Dict[str, Any]]:
    out_dir = models_dir / "Vegetation"
    builders = [
        ("Sapling", _build_sapling(), 250),
        ("TreeBroadleaf", _build_broadleaf_tree(), 450),
        ("Pine", _build_conifer_pine(False), 300),
        ("PineSnow", _build_conifer_pine(True), 300),
        ("Bush", _build_bush(), 300),
        ("GrassTuft", _build_grass_tuft(), 200),
        ("Wildflowers", _build_wildflowers(), 350),
        ("WetlandReeds", _build_wetland_reeds(), 250),
        ("BlightFungi", _build_blight_fungi(), 350),
        ("BurnedSnag", _build_burned_snag(), 200),
    ]

    entries: List[Dict[str, Any]] = []
    for name, mb, budget in builders:
        asset_id = mb.name
        obj_path = out_dir / f"{asset_id}.obj"
        stats = mb.export_obj(obj_path, mtl_filename="../chronogrove_master.mtl")
        entries.append(
            {
                "assetId": asset_id,
                "category": "Vegetation",
                "enumType": "VegetationKind",
                "enumName": name,
                "enumValue": len(entries),
                "file": str(obj_path.as_posix()),
                "budgetMaxTris": budget,
                "directionalPorts": [],
                "status": "ProductionProcedural",
                **stats,
            }
        )
    return entries
