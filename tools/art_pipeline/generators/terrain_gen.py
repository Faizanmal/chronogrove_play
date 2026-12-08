"""
Chronogrove Phase 05B Upgraded Terrain Collection (All 11 Simulation Biomes).

Features:
  - Solid, watertight, outward-wound pointy-top hex tiles (top cap normal = +Y)
  - Layered geological soil/turf strata lip + flush edge walls so adjacent tiles form coherent islands
  - Tapered multi-tier floating cliff undersides with craggy stone outcrops
  - Rich biome-specific surface details (cracks, grass tufts, rock ledges, moss, frost shards, basalt columns, carved ruins)
"""
from __future__ import annotations

import math
from pathlib import Path
from typing import Any, Dict, List

from .mesh_builder import HEX_OUTER_RADIUS, MeshBuilder, hex_corners


def _build_void_support() -> MeshBuilder:
    """BiomeType.Void (0): Stylized floating brass-and-crystal SkyBridge anchor ring (intentionally open center)."""
    mb = MeshBuilder("SM_Terrain_Void_v01")
    mb.set_group("void_ring")
    mb.set_material("MAT_Chronogrove_Master")
    outer = hex_corners(0.76, -0.02)
    inner = hex_corners(0.64, -0.02)
    outer_b = hex_corners(0.76, -0.10)
    inner_b = hex_corners(0.64, -0.10)
    for i in range(6):
        ni = (i + 1) % 6
        # Top cap (+Y)
        mb.add_quad(outer[i], outer[ni], inner[ni], inner[i], "void_ring")
        # Bottom cap (-Y)
        mb.add_quad(inner_b[i], inner_b[ni], outer_b[ni], outer_b[i], "stone_shadow")
        # Outer wall
        mb.add_quad(outer_b[i], outer[i], outer[ni], outer_b[ni], "brass_ancient")
        # Inner wall
        mb.add_quad(inner[i], inner_b[i], inner_b[ni], inner[ni], "stone_shadow")
    for pt in hex_corners(0.70, 0.0):
        mb.add_prism((pt[0], pt[2]), -0.16, 0.05, 0.06, 0.02, 6, "void_ring", "brass_ancient")
    return mb


def _build_standard_biome(
    name: str,
    top_swatch: str,
    strata_swatch: str,
    side_swatch: str,
    cliff_swatch: str,
    underside_depth: float,
    tip_offset: tuple[float, float],
    detail_kind: str,
) -> MeshBuilder:
    mb = MeshBuilder(name)
    mb.set_group("hex_body")
    mb.set_material("MAT_Chronogrove_Master")
    mb.add_beveled_hex_tile(
        top_swatch,
        strata_swatch,
        side_swatch,
        cliff_swatch,
        underside_depth=underside_depth,
        underside_tip_offset=tip_offset,
        include_underside=True,
    )

    # Subtle suspended cliff rock outcrops on underside for rich floating-island silhouette
    for i in range(3):
        ang = math.radians(120.0 * i + 25.0)
        rx, rz = 0.68 * math.cos(ang), 0.68 * math.sin(ang)
        mb.add_prism((rx, rz), -0.95 - (i % 2) * 0.25, -0.36, 0.08, 0.20, 5, cliff_swatch, side_swatch)

    mb.set_group("biome_detail")
    if detail_kind == "bedrock":
        mb.add_prism((-0.44, 0.24), 0.0, 0.11, 0.26, 0.20, 6, "stone_limestone", "stone_warm", 15.0)
        mb.add_prism((0.46, -0.24), 0.0, 0.08, 0.20, 0.15, 6, "bedrock_slate", "stone_limestone", 35.0)
        mb.add_prism((0.18, 0.48), 0.0, 0.06, 0.15, 0.11, 5, "stone_shadow", "stone_limestone", 10.0)
    elif detail_kind == "arid":
        # Raised sun-baked cracked soil plates + dry ochre pebbles
        mb.add_box((0.0, 0.010, 0.0), (0.64, 0.02, 0.045), "arid_crack", rot_deg=24.0)
        mb.add_box((0.14, 0.010, -0.06), (0.48, 0.02, 0.04), "arid_crack", rot_deg=-42.0)
        mb.add_box((-0.24, 0.010, 0.22), (0.34, 0.02, 0.035), "arid_crack", rot_deg=72.0)
        for px, pz, r in ((-0.52, -0.22, 0.12), (0.50, 0.18, 0.10), (-0.18, -0.52, 0.09)):
            mb.add_prism((px, pz), 0.0, 0.055, r, r * 0.65, 5, "stone_warm", "arid_ochre")
    elif detail_kind == "fertile":
        # Rich terraced garden furrows + warm border stones
        for dz in (-0.36, -0.12, 0.12, 0.36):
            mb.add_box((0.0, 0.014, dz), (0.86 - abs(dz) * 0.55, 0.028, 0.10), "fertile_rich", bevel=0.01)
        mb.add_prism((-0.54, 0.22), 0.0, 0.05, 0.12, 0.09, 6, "stone_limestone")
    elif detail_kind == "meadow":
        # Lush grass perimeter cushions + golden wildflower accents
        mb.set_group("biome_foliage")
        mb.set_material("MAT_Chronogrove_Foliage")
        for i in range(6):
            ang = math.radians(60.0 * i + 12.0)
            px, pz = 0.64 * math.cos(ang), 0.64 * math.sin(ang)
            mb.add_dome((px, 0.0, pz), 0.15, 0.075, "meadow_sunlit" if i % 2 == 0 else "meadow_sage", rings=2, segments=6)
            if i % 2 == 0:
                mb.add_dome((px * 0.88, 0.065, pz * 0.88), 0.04, 0.035, "flower_gold", rings=1, segments=5, full_sphere=True)
    elif detail_kind == "forest":
        # Mossy forest floor cushions + fallen timber + perimeter saplings
        for i in range(6):
            ang = math.radians(60.0 * i + 20.0)
            px, pz = 0.64 * math.cos(ang), 0.64 * math.sin(ang)
            mb.add_dome((px, 0.0, pz), 0.18, 0.08, "moss_guardian", rings=2, segments=6)
        mb.add_box((-0.44, 0.04, 0.28), (0.34, 0.08, 0.08), "wood_dark", rot_deg=35.0, bevel=0.02)
        mb.set_group("biome_foliage")
        mb.set_material("MAT_Chronogrove_Foliage")
        mb.add_prism((0.52, -0.32), 0.0, 0.26, 0.14, 0.02, 6, "forest_canopy")
        mb.add_prism((-0.54, -0.26), 0.0, 0.22, 0.12, 0.02, 6, "forest_deep")
    elif detail_kind == "wetland":
        # Sunken turquoise marsh pool + mossy stepping stones + cattail reeds
        mb.set_group("wetland_water")
        mb.set_material("MAT_Chronogrove_Water")
        mb.add_prism((0.04, -0.02), 0.004, 0.024, 0.56, 0.54, 8, "water_turquoise", "water_turquoise", 22.5)
        mb.set_group("biome_detail")
        mb.set_material("MAT_Chronogrove_Master")
        mb.add_dome((-0.54, 0.0, 0.24), 0.17, 0.08, "wetland_moss", rings=2, segments=6)
        mb.add_dome((0.50, 0.0, 0.30), 0.15, 0.07, "wetland_moss", rings=2, segments=6)
        mb.set_group("biome_foliage")
        mb.set_material("MAT_Chronogrove_Foliage")
        for rx, rz in ((-0.46, 0.34), (-0.54, 0.26), (0.48, 0.34), (0.54, 0.24)):
            mb.add_prism((rx, rz), 0.0, 0.28, 0.022, 0.008, 5, "wetland_reed")
    elif detail_kind == "scorched":
        # Charred ridges + glowing ember fissures
        mb.add_box((-0.18, 0.012, 0.12), (0.56, 0.024, 0.06), "scorched_ember", rot_deg=18.0)
        mb.add_box((0.22, 0.012, -0.18), (0.42, 0.024, 0.05), "scorched_ember", rot_deg=-52.0)
        mb.add_prism((0.46, 0.24), 0.0, 0.09, 0.17, 0.10, 6, "scorched_char")
        mb.add_prism((-0.48, -0.26), 0.0, 0.07, 0.14, 0.08, 5, "basalt_dark")
    elif detail_kind == "permafrost":
        # Crystalline pale-blue ice spires + soft snowdrifts
        for ang_deg, r, h in ((20, 0.58, 0.18), (140, 0.56, 0.15), (260, 0.60, 0.16), (310, 0.52, 0.12)):
            ang = math.radians(ang_deg)
            px, pz = r * math.cos(ang), r * math.sin(ang)
            mb.add_prism((px, pz), 0.0, h, 0.11, 0.02, 5, "frost_crystal")
        mb.add_dome((-0.24, 0.0, -0.34), 0.30, 0.06, "snow_fresh", rings=2, segments=6)
    elif detail_kind == "basalt":
        # Stepped hexagonal volcanic basalt columns
        for px, pz, h, r in ((-0.54, 0.20, 0.16, 0.14), (-0.38, 0.42, 0.12, 0.12), (0.52, -0.24, 0.14, 0.13), (0.36, -0.44, 0.10, 0.11)):
            mb.add_prism((px, pz), 0.0, h, r, r * 0.94, 6, "basalt_dark", "basalt_rim", 30.0)
    elif detail_kind == "ruins":
        # Carved ancient flagstones + broken columns + glowing inlaid rune ring
        mb.add_box((0.0, 0.018, 0.0), (0.62, 0.036, 0.62), "stone_warm", bevel=0.014)
        mb.add_prism((-0.54, 0.26), 0.0, 0.22, 0.11, 0.10, 8, "stone_ruins", "stone_warm")
        mb.add_prism((0.52, -0.28), 0.0, 0.16, 0.10, 0.09, 8, "stone_ruins", "stone_warm")
        mb.set_group("energy_core")
        mb.set_material("MAT_Chronogrove_Energy")
        mb.add_prism((0.0, 0.0), 0.034, 0.044, 0.20, 0.18, 6, "monolith_rune", "monolith_rune", 30.0)

    return mb


def generate_all_terrain(models_dir: Path) -> List[Dict[str, Any]]:
    out_dir = models_dir / "Terrain"
    specs = [
        (0, "Void", None),
        (1, "Bedrock", ("SM_Terrain_Bedrock_v01", "bedrock_slate", "stone_limestone", "stone_shadow", "cliff_under", 1.75, (0.04, -0.02), "bedrock")),
        (2, "AridSoil", ("SM_Terrain_AridSoil_v01", "arid_ochre", "arid_crack", "stone_limestone", "cliff_under", 1.55, (-0.03, 0.04), "arid")),
        (3, "FertileSoil", ("SM_Terrain_FertileSoil_v01", "fertile_loam", "fertile_rich", "stone_limestone", "cliff_under", 1.65, (0.02, 0.03), "fertile")),
        (4, "LushMeadow", ("SM_Terrain_LushMeadow_v01", "meadow_sage", "fertile_loam", "stone_limestone", "cliff_under", 1.70, (-0.02, -0.03), "meadow")),
        (5, "Forest", ("SM_Terrain_Forest_v01", "forest_deep", "fertile_rich", "stone_limestone", "cliff_under", 1.85, (0.03, 0.02), "forest")),
        (6, "Wetland", ("SM_Terrain_Wetland_v01", "wetland_moss", "wet_mud", "stone_limestone", "cliff_under", 1.60, (-0.04, 0.02), "wetland")),
        (7, "Scorched", ("SM_Terrain_Scorched_v01", "scorched_char", "basalt_dark", "stone_shadow", "cliff_under", 1.65, (0.05, -0.03), "scorched")),
        (8, "Permafrost", ("SM_Terrain_Permafrost_v01", "permafrost_ice", "snow_fresh", "stone_shadow", "cliff_under", 1.80, (-0.02, 0.05), "permafrost")),
        (9, "VolcanicBasalt", ("SM_Terrain_VolcanicBasalt_v01", "basalt_dark", "basalt_rim", "stone_shadow", "basalt_dark", 1.95, (0.04, 0.04), "basalt")),
        (10, "AncientRuins", ("SM_Terrain_AncientRuins_v01", "stone_ruins", "stone_warm", "stone_limestone", "cliff_under", 1.90, (0.0, 0.0), "ruins")),
    ]

    entries: List[Dict[str, Any]] = []
    for enum_val, biome_name, cfg in specs:
        if cfg is None:
            mb = _build_void_support()
            asset_id = "SM_Terrain_Void_v01"
        else:
            asset_id = cfg[0]
            mb = _build_standard_biome(*cfg)

        obj_path = out_dir / f"{asset_id}.obj"
        stats = mb.export_obj(obj_path, mtl_filename="../chronogrove_master.mtl")
        entries.append(
            {
                "assetId": asset_id,
                "category": "Terrain",
                "enumType": "BiomeType",
                "enumName": biome_name,
                "enumValue": enum_val,
                "file": str(obj_path.as_posix()),
                "budgetMaxTris": 800,
                "directionalPorts": [],
                "status": "ProductionProcedural",
                **stats,
            }
        )
    return entries
