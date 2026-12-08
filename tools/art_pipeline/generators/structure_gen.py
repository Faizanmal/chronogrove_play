"""
Chronogrove Phase 05B Upgraded Construction Structure Collection (All 11 Structures).

Detailed Enchanted Miniature Engineering silhouettes with foundations, stone arches,
timber framing, brass/copper machinery, glowing crystals, exact 6-dir hex ports,
and separately animatable rotors (wheel_rotor, blade_rotor).
"""
from __future__ import annotations

import math
from pathlib import Path
from typing import Any, Dict, List

from .mesh_builder import HEX_INNER_RADIUS, MeshBuilder


def _build_aqueduct() -> MeshBuilder:
    """Multi-arch stone viaduct spanning [-HEX_INNER_RADIUS, +HEX_INNER_RADIUS] along +X."""
    mb = MeshBuilder("SM_Struct_Aqueduct_v01")
    mb.set_group("stone_channel")
    mb.set_material("MAT_Chronogrove_Master")
    span = HEX_INNER_RADIUS * 2.0

    # 4 battered masonry piers with plinths and capitals
    for px in (-0.68, -0.22, 0.22, 0.68):
        mb.add_box((px, 0.04, 0.0), (0.24, 0.08, 0.44), "stone_shadow", bevel=0.015)
        mb.add_box((px, 0.18, 0.0), (0.18, 0.22, 0.36), "stone_limestone", bevel=0.015)
        mb.add_box((px, 0.31, 0.0), (0.22, 0.05, 0.40), "stone_warm", bevel=0.01)

    # Keystone arch ribs between piers
    for ax in (-0.45, 0.0, 0.45):
        mb.add_box((ax, 0.28, 0.16), (0.28, 0.07, 0.08), "stone_warm", bevel=0.01)
        mb.add_box((ax, 0.28, -0.16), (0.28, 0.07, 0.08), "stone_warm", bevel=0.01)

    # Full-span carved channel deck & molded side parapets
    mb.add_box((0.0, 0.36, 0.0), (span, 0.08, 0.42), "stone_warm", bevel=0.012)
    mb.add_box((0.0, 0.48, 0.17), (span, 0.18, 0.09), "stone_limestone", top_swatch="stone_warm", bevel=0.014)
    mb.add_box((0.0, 0.48, -0.17), (span, 0.18, 0.09), "stone_limestone", top_swatch="stone_warm", bevel=0.014)

    # Brass directional flow brackets pointing +X
    for bx in (-0.42, 0.0, 0.42):
        mb.add_box((bx, 0.58, 0.17), (0.12, 0.035, 0.06), "brass_ancient")
        mb.add_box((bx, 0.58, -0.17), (0.12, 0.035, 0.06), "brass_ancient")
    mb.add_prism((0.68, 0.17), 0.57, 0.66, 0.045, 0.015, 6, "brass_ancient")
    mb.add_prism((0.68, -0.17), 0.57, 0.66, 0.045, 0.015, 6, "brass_ancient")

    # Animated turquoise water canal surface
    mb.set_group("water_surface")
    mb.set_material("MAT_Chronogrove_Water")
    mb.add_box((0.0, 0.46, 0.0), (span - 0.01, 0.04, 0.24), "water_turquoise")
    return mb


def _build_cistern() -> MeshBuilder:
    """Octagonal masonry reservoir with brass tension bands, buttresses, and overflow spouts."""
    mb = MeshBuilder("SM_Struct_Cistern_v01")
    mb.set_group("basin_body")
    mb.set_material("MAT_Chronogrove_Master")

    mb.add_prism((0.0, 0.0), 0.0, 0.12, 0.70, 0.65, 8, "stone_shadow", "stone_limestone", 22.5)
    mb.add_prism((0.0, 0.0), 0.12, 0.56, 0.60, 0.59, 8, "stone_limestone", "stone_warm", 22.5)
    # Two riveted brass tension hoops
    mb.add_prism((0.0, 0.0), 0.24, 0.29, 0.62, 0.62, 8, "bronze_aged", "brass_ancient", 22.5)
    mb.add_prism((0.0, 0.0), 0.46, 0.51, 0.62, 0.62, 8, "bronze_aged", "brass_ancient", 22.5)
    # 8 stone & brass buttress pilasters around rim
    for i in range(8):
        ang = math.radians(45.0 * i + 22.5)
        px, pz = 0.59 * math.cos(ang), 0.59 * math.sin(ang)
        mb.add_box((px, 0.36, pz), (0.10, 0.50, 0.10), "stone_warm" if i % 2 == 0 else "brass_ancient", rot_deg=45.0 * i, bevel=0.015)
        if i % 2 == 0:
            mb.add_prism((px, pz), 0.61, 0.70, 0.05, 0.015, 6, "brass_ancient")
    # Rim coping collar
    mb.add_prism((0.0, 0.0), 0.56, 0.63, 0.64, 0.62, 8, "stone_warm", "brass_ancient", 22.5)

    mb.set_group("water_surface")
    mb.set_material("MAT_Chronogrove_Water")
    mb.add_prism((0.0, 0.0), 0.50, 0.56, 0.51, 0.51, 8, "water_turquoise", "water_turquoise", 22.5)
    return mb


def _build_waterwheel() -> MeshBuilder:
    """Timber-framed stone watermill with pitched terracotta roof, flume, and 12-paddle spoked wheel_rotor."""
    mb = MeshBuilder("SM_Struct_Waterwheel_v01")
    mb.set_group("mill_base")
    mb.set_material("MAT_Chronogrove_Master")

    # Stone foundation & timber-framed millhouse (-Z side)
    mb.add_box((0.0, 0.07, -0.32), (0.72, 0.14, 0.42), "stone_shadow", bevel=0.015)
    mb.add_box((0.0, 0.34, -0.32), (0.64, 0.42, 0.36), "plaster_cream", bevel=0.015)
    # Corner timber posts
    for tx in (-0.31, 0.31):
        for tz in (-0.49, -0.15):
            mb.add_box((tx, 0.34, tz), (0.06, 0.44, 0.06), "wood_dark")
    # Pitched terracotta gable roof + chimney
    mb.add_gable_roof((0.0, 0.54, -0.32), 0.42, 0.28, 0.70, "roof_terracotta", rot_deg=90.0)
    mb.add_box((-0.20, 0.74, -0.40), (0.11, 0.24, 0.11), "stone_limestone", bevel=0.01)

    # Stone water flume & brass axle pier (+Z side)
    mb.add_box((0.0, 0.08, 0.18), (HEX_INNER_RADIUS * 1.90, 0.16, 0.38), "stone_limestone", bevel=0.015)
    mb.add_box((0.0, 0.36, 0.44), (0.20, 0.56, 0.14), "stone_warm", bevel=0.02)
    mb.add_box((0.0, 0.46, 0.44), (0.24, 0.10, 0.18), "brass_ancient", bevel=0.015)

    # Glowing window & roof generator crystal
    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_box((0.0, 0.36, -0.505), (0.14, 0.16, 0.02), "window_warm")
    mb.add_prism((0.18, -0.32), 0.76, 0.98, 0.09, 0.02, 6, "energy_gold")

    # Water ribbon in flume
    mb.set_group("water_surface")
    mb.set_material("MAT_Chronogrove_Water")
    mb.add_box((0.0, 0.165, 0.18), (HEX_INNER_RADIUS * 1.88, 0.025, 0.26), "water_turquoise")

    # Separately animatable 10-paddle spoked wheel_rotor centered at (0, 0.46, 0.18)
    mb.set_group("wheel_rotor")
    mb.set_material("MAT_Chronogrove_Master")
    mb.add_box((0.0, 0.46, 0.18), (0.13, 0.13, 0.56), "brass_ancient", bevel=0.015)
    for i in range(10):
        ang = math.radians(36.0 * i)
        px = 0.36 * math.cos(ang)
        py = 0.46 + 0.36 * math.sin(ang)
        mb.add_box((px, py, 0.18), (0.14, 0.055, 0.28), "wood_timber", bevel=0.008)
        sx = 0.19 * math.cos(ang)
        sy = 0.46 + 0.19 * math.sin(ang)
        mb.add_box((sx, sy, 0.18), (0.22, 0.04, 0.06), "wood_warm")
    return mb


def _build_sun_spire() -> MeshBuilder:
    """Fluted octagonal limestone & brass solar obelisk with 6 reflector petals and golden crystal."""
    mb = MeshBuilder("SM_Struct_SunSpire_v01")
    mb.set_group("spire_body")
    mb.set_material("MAT_Chronogrove_Master")

    mb.add_prism((0.0, 0.0), 0.0, 0.12, 0.62, 0.54, 8, "stone_shadow", "stone_limestone", 22.5)
    mb.add_prism((0.0, 0.0), 0.12, 0.24, 0.50, 0.42, 8, "stone_limestone", "brass_ancient", 22.5)
    mb.add_prism((0.0, 0.0), 0.24, 0.96, 0.30, 0.18, 8, "stone_warm", "brass_ancient", 22.5)
    # Decorative brass collar rings
    mb.add_prism((0.0, 0.0), 0.52, 0.58, 0.30, 0.29, 8, "brass_ancient", "brass_ancient", 22.5)
    mb.add_prism((0.0, 0.0), 0.86, 0.94, 0.25, 0.28, 8, "brass_ancient", "brass_ancient", 22.5)
    # 6 angled solar mirror petals
    for i in range(6):
        ang = math.radians(60.0 * i)
        px, pz = 0.32 * math.cos(ang), 0.32 * math.sin(ang)
        mb.add_box((px, 0.78, pz), (0.22, 0.38, 0.05), "brass_ancient", rot_deg=60.0 * i, bevel=0.01)

    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_prism((0.0, 0.0), 0.96, 1.26, 0.14, 0.24, 6, "solar_crystal")
    mb.add_prism((0.0, 0.0), 1.26, 1.60, 0.24, 0.01, 6, "energy_core")
    return mb


def _build_wind_turbine() -> MeshBuilder:
    """Tapered stone-and-plaster windmill tower with balcony, wooden door, brass nacelle, and 3-blade rotor."""
    mb = MeshBuilder("SM_Struct_WindTurbine_v01")
    mb.set_group("tower_body")
    mb.set_material("MAT_Chronogrove_Master")

    mb.add_prism((0.0, 0.0), 0.0, 0.22, 0.52, 0.44, 8, "stone_limestone", "stone_warm")
    mb.add_prism((0.0, 0.0), 0.22, 1.24, 0.34, 0.16, 8, "plaster_cream", "wood_warm")
    # Timber observation gallery ring
    mb.add_prism((0.0, 0.0), 0.78, 0.86, 0.36, 0.38, 8, "wood_timber", "wood_warm")
    # Arched wooden entrance door
    mb.add_box((0.0, 0.18, 0.38), (0.16, 0.26, 0.08), "wood_dark", bevel=0.01)
    # Brass nacelle + tail vane facing +X
    mb.add_box((0.06, 1.32, 0.0), (0.40, 0.20, 0.20), "brass_ancient", bevel=0.025)
    mb.add_box((-0.24, 1.38, 0.0), (0.22, 0.16, 0.03), "copper_patina")

    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_dome((-0.14, 1.32, 0.0), 0.07, 0.07, "energy_gold", rings=2, segments=6, full_sphere=True)

    # Separately animatable 3-blade sail rotor
    mb.set_group("blade_rotor")
    mb.set_material("MAT_Chronogrove_Master")
    mb.add_dome((0.28, 1.32, 0.0), 0.09, 0.09, "brass_ancient", rings=2, segments=8, full_sphere=True)
    for i in range(3):
        ang = math.radians(120.0 * i)
        dy = math.cos(ang)
        dz = math.sin(ang)
        mb.add_box((0.29, 1.32 + dy * 0.36, dz * 0.36), (0.035, 0.62 * abs(dy) + 0.09, 0.62 * abs(dz) + 0.09), "cloth_sail", bevel=0.008)
        mb.add_box((0.27, 1.32 + dy * 0.26, dz * 0.26), (0.045, 0.44 * abs(dy) + 0.04, 0.44 * abs(dz) + 0.04), "wood_warm")
    return mb


def _build_relay_pylon() -> MeshBuilder:
    """Sculpted tripod stone-and-bronze energy tower with insulator coils and levitating golden orb."""
    mb = MeshBuilder("SM_Struct_RelayPylon_v01")
    mb.set_group("pylon_frame")
    mb.set_material("MAT_Chronogrove_Master")

    mb.add_prism((0.0, 0.0), 0.0, 0.14, 0.50, 0.40, 6, "stone_shadow", "stone_limestone", 30.0)
    for i in range(3):
        ang = math.radians(120.0 * i)
        px, pz = 0.22 * math.cos(ang), 0.22 * math.sin(ang)
        mb.add_prism((px, pz), 0.14, 0.96, 0.09, 0.05, 6, "bronze_aged", "brass_ancient")
    # 3 copper/brass insulator rings
    for ry, rr in ((0.42, 0.28), (0.66, 0.25), (0.90, 0.30)):
        mb.add_prism((0.0, 0.0), ry, ry + 0.06, rr, rr * 0.92, 6, "brass_ancient", "copper_patina", 30.0)
    # 6 directional emitter prongs
    for i in range(6):
        ang = math.radians(60.0 * i)
        px, pz = 0.30 * math.cos(ang), 0.30 * math.sin(ang)
        mb.add_box((px, 0.94, pz), (0.14, 0.04, 0.04), "brass_ancient", rot_deg=60.0 * i)

    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_dome((0.0, 1.18, 0.0), 0.18, 0.20, "energy_core", rings=3, segments=10, full_sphere=True)
    return mb


def _build_seed_shrine() -> MeshBuilder:
    """Terraced botanical sanctuary with 6 fluted pillars, mossy dome roof, brass finial, and floating seed crystal."""
    mb = MeshBuilder("SM_Struct_SeedShrine_v01")
    mb.set_group("shrine_body")
    mb.set_material("MAT_Chronogrove_Master")

    mb.add_prism((0.0, 0.0), 0.0, 0.12, 0.62, 0.56, 8, "stone_shadow", "stone_limestone")
    mb.add_prism((0.0, 0.0), 0.12, 0.20, 0.52, 0.48, 8, "stone_limestone", "moss_guardian")
    for i in range(6):
        ang = math.radians(60.0 * i)
        px, pz = 0.38 * math.cos(ang), 0.38 * math.sin(ang)
        mb.add_prism((px, pz), 0.20, 0.78, 0.075, 0.06, 6, "stone_warm", "brass_ancient")
    # Carved ring cornice
    mb.add_prism((0.0, 0.0), 0.76, 0.84, 0.50, 0.48, 8, "stone_warm", "brass_ancient")
    mb.add_prism((0.0, 0.0), 1.08, 1.28, 0.09, 0.01, 6, "brass_ancient")

    mb.set_group("shrine_foliage")
    mb.set_material("MAT_Chronogrove_Foliage")
    mb.add_dome((0.0, 0.82, 0.0), 0.48, 0.30, "forest_canopy", rings=3, segments=10)
    mb.add_dome((0.20, 0.86, 0.12), 0.16, 0.12, "meadow_sunlit", rings=2, segments=6)

    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_prism((0.0, 0.0), 0.30, 0.50, 0.02, 0.15, 6, "valid_teal")
    mb.add_prism((0.0, 0.0), 0.50, 0.70, 0.15, 0.02, 6, "valid_teal")
    return mb


def _build_mist_condenser() -> MeshBuilder:
    """Copper-patina & glass atmospheric condenser with 8 curved cooling ribs and mist core."""
    mb = MeshBuilder("SM_Struct_MistCondenser_v01")
    mb.set_group("condenser_frame")
    mb.set_material("MAT_Chronogrove_Master")

    mb.add_prism((0.0, 0.0), 0.0, 0.16, 0.56, 0.50, 8, "stone_limestone", "copper_patina")
    mb.add_prism((0.0, 0.0), 0.16, 0.26, 0.44, 0.42, 8, "brass_ancient", "copper_patina")
    for i in range(8):
        ang = math.radians(45.0 * i)
        px, pz = 0.34 * math.cos(ang), 0.34 * math.sin(ang)
        mb.add_box((px, 0.64, pz), (0.06, 0.78, 0.18), "copper_patina", rot_deg=45.0 * i, bevel=0.012)
    mb.add_prism((0.0, 0.0), 1.02, 1.12, 0.38, 0.24, 8, "brass_ancient", "brass_ancient")
    mb.add_prism((0.0, 0.0), 1.12, 1.24, 0.10, 0.02, 6, "brass_ancient")

    mb.set_group("water_surface")
    mb.set_material("MAT_Chronogrove_Water")
    mb.add_prism((0.0, 0.0), 0.22, 1.02, 0.21, 0.18, 8, "mist_glass", "water_turquoise")
    return mb


def _build_thermal_spire() -> MeshBuilder:
    """Basalt & brass geothermal furnace tower with 5 heat-exchanger fins and glowing core."""
    mb = MeshBuilder("SM_Struct_ThermalSpire_v01")
    mb.set_group("spire_frame")
    mb.set_material("MAT_Chronogrove_Master")

    mb.add_prism((0.0, 0.0), 0.0, 0.18, 0.58, 0.48, 6, "basalt_dark", "basalt_rim", 30.0)
    mb.add_prism((0.0, 0.0), 0.18, 1.00, 0.32, 0.22, 6, "iron_forged", "brass_ancient", 30.0)
    for ry in (0.30, 0.46, 0.62, 0.78, 0.94):
        mb.add_prism((0.0, 0.0), ry, ry + 0.055, 0.44 - ry * 0.08, 0.42 - ry * 0.08, 6, "bronze_aged", "brass_ancient", 30.0)
    # 3 vertical heat pipes
    for i in range(3):
        ang = math.radians(120.0 * i + 30.0)
        px, pz = 0.34 * math.cos(ang), 0.34 * math.sin(ang)
        mb.add_prism((px, pz), 0.16, 0.96, 0.055, 0.05, 6, "brass_ancient")

    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_prism((0.0, 0.0), 1.00, 1.32, 0.19, 0.13, 6, "thermal_core", "wildfire_yellow", 30.0)
    return mb


def _build_stone_barrier() -> MeshBuilder:
    """Fortified crenellated bastion wall with battered base, 3 heavy buttresses, and iron tie-beams."""
    mb = MeshBuilder("SM_Struct_StoneBarrier_v01")
    mb.set_group("barrier_wall")
    mb.set_material("MAT_Chronogrove_Master")

    mb.add_box((0.26, 0.08, 0.0), (0.42, 0.16, 1.18), "stone_shadow", bevel=0.02)
    mb.add_box((0.28, 0.36, 0.0), (0.30, 0.48, 1.10), "stone_limestone", top_swatch="stone_warm", bevel=0.025)
    for bz in (-0.40, 0.0, 0.40):
        mb.add_box((0.06, 0.22, bz), (0.26, 0.44, 0.20), "stone_shadow", bevel=0.02)
        mb.add_box((0.28, 0.67, bz), (0.26, 0.16, 0.24), "stone_warm", bevel=0.018)
    # Iron reinforcement band & timber walkway
    mb.add_box((0.435, 0.34, 0.0), (0.04, 0.08, 1.06), "iron_forged")
    mb.add_box((0.12, 0.46, 0.0), (0.16, 0.05, 1.04), "wood_timber")
    return mb


def _build_sky_bridge() -> MeshBuilder:
    """Arched floating stone-and-brass viaduct spanning exact [-HEX_INNER_RADIUS, +HEX_INNER_RADIUS] along +X."""
    mb = MeshBuilder("SM_Struct_SkyBridge_v01")
    mb.set_group("bridge_arch")
    mb.set_material("MAT_Chronogrove_Master")
    span = HEX_INNER_RADIUS * 2.0

    # Deck & side parapet walls
    mb.add_box((0.0, 0.05, 0.0), (span, 0.10, 0.62), "stone_warm", bevel=0.015)
    mb.add_box((0.0, 0.17, 0.28), (span, 0.14, 0.08), "stone_limestone", top_swatch="stone_warm", bevel=0.012)
    mb.add_box((0.0, 0.17, -0.28), (span, 0.14, 0.08), "stone_limestone", top_swatch="stone_warm", bevel=0.012)

    # Segmented curved underside masonry arch
    arch_pts = [(-0.64, -0.18, 0.24), (-0.36, -0.10, 0.16), (0.0, -0.06, 0.12), (0.36, -0.10, 0.16), (0.64, -0.18, 0.24)]
    for ax, ay, ah in arch_pts:
        mb.add_box((ax, ay, 0.0), (0.34, ah, 0.48), "stone_shadow", bevel=0.018)

    # 4 Brass lantern posts
    for lx in (-0.56, 0.56):
        for lz in (-0.28, 0.28):
            mb.add_prism((lx, lz), 0.24, 0.42, 0.04, 0.035, 6, "brass_ancient")

    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_box((0.0, 0.105, 0.0), (span - 0.04, 0.025, 0.10), "energy_gold")
    for lx in (-0.56, 0.56):
        for lz in (-0.28, 0.28):
            mb.add_dome((lx, 0.45, lz), 0.045, 0.045, "energy_core", rings=2, segments=6, full_sphere=True)
    return mb


def generate_all_structures(models_dir: Path) -> List[Dict[str, Any]]:
    out_dir = models_dir / "Structures"
    builders = [
        (1, "Aqueduct", _build_aqueduct, [0, 3], 1400),
        (2, "Cistern", _build_cistern, [0, 1, 2, 3, 4, 5], 1400),
        (3, "Waterwheel", _build_waterwheel, [0, 3], 1800),
        (4, "SunSpire", _build_sun_spire, [], 1500),
        (5, "WindTurbine", _build_wind_turbine, [0], 1600),
        (6, "RelayPylon", _build_relay_pylon, [0, 1, 2, 3, 4, 5], 1400),
        (7, "SeedShrine", _build_seed_shrine, [], 1600),
        (8, "MistCondenser", _build_mist_condenser, [], 1500),
        (9, "ThermalSpire", _build_thermal_spire, [], 1500),
        (10, "StoneBarrier", _build_stone_barrier, [0], 1200),
        (11, "SkyBridge", _build_sky_bridge, [0, 3], 1500),
    ]

    entries: List[Dict[str, Any]] = []
    for enum_val, name, fn, ports, budget in builders:
        mb = fn()
        asset_id = mb.name
        obj_path = out_dir / f"{asset_id}.obj"
        stats = mb.export_obj(obj_path, mtl_filename="../chronogrove_master.mtl")
        entries.append(
            {
                "assetId": asset_id,
                "category": "Structure",
                "enumType": "StructureType",
                "enumName": name,
                "enumValue": enum_val,
                "file": str(obj_path.as_posix()),
                "budgetMaxTris": budget,
                "directionalPorts": ports,
                "status": "ProductionProcedural",
                **stats,
            }
        )
    return entries
