"""
Chronogrove Procedural Terrain Tile Collection (All 11 Simulation Biomes).

Every biome matches exact BiomeType enum values (0..10) in Chronogrove.Shared.
Each tile uses canonical pointy-top hex dimensions (HEX_OUTER_RADIUS = 1.0, pivot at top center y=0).
"""
from __future__ import annotations

import math
from pathlib import Path
from typing import Any, Dict, List

from .mesh_builder import HEX_INNER_RADIUS, HEX_OUTER_RADIUS, MeshBuilder, hex_corners


def _build_void_support() -> MeshBuilder:
    """BiomeType.Void (0): Subtle luminous floating tether-ring indicating SkyBridge-buildable void."""
    mb = MeshBuilder("SM_Terrain_Void_v01")
    mb.set_group("void_ring")
    mb.set_material("MAT_Chronogrove_Master")
    # Thin floating octagonal/hexagonal perimeter ring at y=-0.04 so players can spot buildable void
    outer = hex_corners(0.72, -0.02)
    inner = hex_corners(0.62, -0.02)
    outer_b = hex_corners(0.72, -0.09)
    inner_b = hex_corners(0.62, -0.09)
    for i in range(6):
        ni = (i + 1) % 6
        mb.add_quad(inner[i], inner[ni], outer[ni], outer[i], "void_ring")
        mb.add_quad(outer_b[i], outer_b[ni], outer[ni], outer[i], "stone_shadow")
        mb.add_quad(inner[i], inner[ni], inner_b[ni], inner_b[i], "stone_shadow")
    # Corner anchor crystal pins
    for pt in hex_corners(0.67, 0.0):
        mb.add_prism((pt[0], pt[2]), -0.14, 0.03, 0.05, 0.02, 4, "void_ring")
    return mb


def _build_standard_biome(
    name: str,
    top_swatch: str,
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
        side_swatch,
        cliff_swatch,
        underside_depth=underside_depth,
        underside_tip_offset=tip_offset,
        include_underside=True,
    )

    mb.set_group("biome_detail")
    if detail_kind == "bedrock":
        # Stylized stepped rock outcrop slabs near edge
        mb.add_prism((-0.42, 0.25), 0.0, 0.09, 0.24, 0.19, 6, "stone_limestone", "stone_warm", 15.0)
        mb.add_prism((0.46, -0.22), 0.0, 0.06, 0.18, 0.14, 5, "bedrock_slate", "stone_limestone", 35.0)
    elif detail_kind == "arid":
        # Recessed crack lines + sun-baked ochre pebbles
        mb.add_box((0.0, 0.008, 0.0), (0.62, 0.016, 0.045), "arid_crack", rot_deg=25.0)
        mb.add_box((0.12, 0.008, -0.05), (0.44, 0.016, 0.04), "arid_crack", rot_deg=-42.0)
        mb.add_prism((-0.48, -0.24), 0.0, 0.05, 0.12, 0.08, 5, "stone_warm")
    elif detail_kind == "fertile":
        # Subtle tilled/rich loam terrace ridges
        for dz in (-0.34, 0.0, 0.34):
            mb.add_box((0.0, 0.012, dz), (0.85 - abs(dz) * 0.5, 0.024, 0.11), "fertile_rich", bevel=0.008)
    elif detail_kind == "meadow":
        # Soft sunlit grass border patches around perimeter
        for i in range(6):
            ang = math.radians(60.0 * i + 15.0)
            px, pz = 0.62 * math.cos(ang), 0.62 * math.sin(ang)
            mb.add_prism((px, pz), 0.0, 0.045, 0.14, 0.06, 5, "meadow_sunlit")
    elif detail_kind == "forest":
        # Mossy forest floor rim + fallen timber accent
        for i in range(5):
            ang = math.radians(72.0 * i + 10.0)
            px, pz = 0.64 * math.cos(ang), 0.64 * math.sin(ang)
            mb.add_prism((px, pz), 0.0, 0.05, 0.16, 0.10, 6, "moss_guardian")
        mb.add_box((-0.46, 0.035, 0.28), (0.28, 0.07, 0.07), "wood_dark", rot_deg=35.0, bevel=0.015)
    elif detail_kind == "wetland":
        # Shallow turquoise pool inset + mossy stones
        mb.set_group("wetland_water")
        mb.set_material("MAT_Chronogrove_Water")
        mb.add_prism((0.05, -0.04), 0.004, 0.022, 0.52, 0.50, 6, "water_turquoise", "water_turquoise", 30.0)
        mb.set_group("biome_detail")
        mb.set_material("MAT_Chronogrove_Master")
        mb.add_prism((-0.52, 0.24), 0.0, 0.065, 0.16, 0.11, 5, "wetland_moss")
        mb.add_prism((0.48, 0.32), 0.0, 0.055, 0.14, 0.09, 5, "wetland_reed")
    elif detail_kind == "scorched":
        # Charred ridge + glowing ember fissures
        mb.add_box((-0.18, 0.012, 0.12), (0.52, 0.024, 0.06), "scorched_ember", rot_deg=18.0)
        mb.add_box((0.22, 0.012, -0.18), (0.38, 0.024, 0.05), "scorched_ember", rot_deg=-52.0)
        mb.add_prism((0.44, 0.24), 0.0, 0.07, 0.15, 0.09, 5, "scorched_char")
    elif detail_kind == "permafrost":
        # Crystalline pale-blue frost facets + snow drift rim
        for ang_deg, r in ((20, 0.58), (140, 0.56), (260, 0.60)):
            ang = math.radians(ang_deg)
            px, pz = r * math.cos(ang), r * math.sin(ang)
            mb.add_prism((px, pz), 0.0, 0.14, 0.11, 0.02, 5, "frost_crystal")
        mb.add_prism((-0.25, -0.35), 0.0, 0.045, 0.28, 0.22, 6, "snow_fresh")
    elif detail_kind == "basalt":
        # Stepped hexagonal basalt columns near edges
        for px, pz, h in ((-0.52, 0.22, 0.14), (-0.36, 0.42, 0.10), (0.50, -0.26, 0.12)):
            mb.add_prism((px, pz), 0.0, h, 0.13, 0.12, 6, "basalt_dark", "basalt_rim", 30.0)
    elif detail_kind == "ruins":
        # Carved ancient flagstones + broken perimeter cornice + inlaid rune accent
        mb.add_box((0.0, 0.015, 0.0), (0.56, 0.03, 0.56), "stone_warm", bevel=0.01)
        mb.add_box((-0.52, 0.07, 0.26), (0.24, 0.14, 0.12), "stone_ruins", rot_deg=30.0, bevel=0.015)
        mb.add_box((0.50, 0.05, -0.30), (0.20, 0.10, 0.11), "stone_ruins", rot_deg=-30.0, bevel=0.015)
        mb.add_prism((0.0, 0.0), 0.028, 0.036, 0.18, 0.16, 6, "monolith_rune", "monolith_rune", 30.0)

    return mb


def generate_all_terrain(models_dir: Path) -> List[Dict[str, Any]]:
    """Generate all 11 simulation biome meshes and return asset manifest entries."""
    out_dir = models_dir / "Terrain"
    specs = [
        (0, "Void", None),
        (1, "Bedrock", ("SM_Terrain_Bedrock_v01", "bedrock_slate", "stone_shadow", "cliff_under", 1.75, (0.04, -0.02), "bedrock")),
        (2, "AridSoil", ("SM_Terrain_AridSoil_v01", "arid_ochre", "arid_crack", "cliff_under", 1.55, (-0.03, 0.04), "arid")),
        (3, "FertileSoil", ("SM_Terrain_FertileSoil_v01", "fertile_loam", "fertile_rich", "cliff_under", 1.65, (0.02, 0.03), "fertile")),
        (4, "LushMeadow", ("SM_Terrain_LushMeadow_v01", "meadow_sage", "fertile_loam", "cliff_under", 1.70, (-0.02, -0.03), "meadow")),
        (5, "Forest", ("SM_Terrain_Forest_v01", "forest_deep", "fertile_rich", "cliff_under", 1.85, (0.03, 0.02), "forest")),
        (6, "Wetland", ("SM_Terrain_Wetland_v01", "wetland_moss", "wet_mud", "cliff_under", 1.60, (-0.04, 0.02), "wetland")),
        (7, "Scorched", ("SM_Terrain_Scorched_v01", "scorched_char", "basalt_dark", "cliff_under", 1.65, (0.05, -0.03), "scorched")),
        (8, "Permafrost", ("SM_Terrain_Permafrost_v01", "permafrost_ice", "stone_shadow", "cliff_under", 1.80, (-0.02, 0.05), "permafrost")),
        (9, "VolcanicBasalt", ("SM_Terrain_VolcanicBasalt_v01", "basalt_dark", "basalt_rim", "stone_shadow", 1.95, (0.04, 0.04), "basalt")),
        (10, "AncientRuins", ("SM_Terrain_AncientRuins_v01", "stone_ruins", "stone_limestone", "cliff_under", 1.90, (0.0, 0.0), "ruins")),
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
                "budgetMaxTris": 500,
                "directionalPorts": [],
                "status": "ProductionProcedural",
                **stats,
            }
        )
    return entries
