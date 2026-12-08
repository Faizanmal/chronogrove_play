"""
Chronogrove Procedural Construction Structure Collection (All 11 Player-Placeable Structures).

Exact StructureType enum mapping (1..11):
  1  Aqueduct       - Directional stone water channel (+X output, -X intake) with turquoise water ribbon
  2  Cistern        - Octagonal stone & brass water reservoir with visible water level surface
  3  Waterwheel     - Stone flume + brass bearings + separately animatable 'wheel_rotor' submesh
  4  SunSpire       - Fluted ancient limestone & brass solar obelisk with glowing solar crystal
  5  WindTurbine    - Tapered timber/stone tower + nacelle + separately animatable 'blade_rotor' submesh
  6  RelayPylon     - Tripod brass & stone energy tower with luminous golden orb & 6-dir beacon ring
  7  SeedShrine     - Terraced botanical sanctuary pavilion with glowing emerald seed crystal
  8  MistCondenser  - Copper-patina & glass atmospheric condenser ribs with turquoise mist core
  9  ThermalSpire   - Basalt & brass geothermal radiator tower with glowing orange-gold thermal coils
  10 StoneBarrier   - Fortified crenellated limestone & timber firebreak/floodwall perpendicular to +X
  11 SkyBridge      - Arched stone & brass floating viaduct spanning hex edge -X to +X across Void
"""
from __future__ import annotations

import math
from pathlib import Path
from typing import Any, Dict, List

from .mesh_builder import HEX_INNER_RADIUS, MeshBuilder


def _build_aqueduct() -> MeshBuilder:
    mb = MeshBuilder("SM_Struct_Aqueduct_v01")
    mb.set_group("stone_channel")
    mb.set_material("MAT_Chronogrove_Master")
    # Spanning from -HEX_INNER_RADIUS (-0.866) to +HEX_INNER_RADIUS (+0.866) along +X (HexDirection.East=0)
    span = HEX_INNER_RADIUS * 2.0
    # 3 support piers
    for px in (-0.58, 0.0, 0.58):
        mb.add_box((px, 0.14, 0.0), (0.20, 0.28, 0.36), "stone_limestone", bevel=0.015)
    # Channel deck & raised side parapet walls
    mb.add_box((0.0, 0.31, 0.0), (span, 0.08, 0.38), "stone_warm", bevel=0.01)
    mb.add_box((0.0, 0.42, 0.15), (span, 0.16, 0.08), "stone_limestone", bevel=0.012)
    mb.add_box((0.0, 0.42, -0.15), (span, 0.16, 0.08), "stone_limestone", bevel=0.012)
    # Brass directional flow chevron markers pointing +X
    mb.add_box((0.46, 0.51, 0.15), (0.14, 0.03, 0.05), "brass_ancient")
    mb.add_box((0.46, 0.51, -0.15), (0.14, 0.03, 0.05), "brass_ancient")
    # Animated water ribbon inside channel
    mb.set_group("water_surface")
    mb.set_material("MAT_Chronogrove_Water")
    mb.add_box((0.0, 0.41, 0.0), (span - 0.01, 0.04, 0.21), "water_turquoise")
    return mb


def _build_cistern() -> MeshBuilder:
    mb = MeshBuilder("SM_Struct_Cistern_v01")
    mb.set_group("basin_body")
    mb.set_material("MAT_Chronogrove_Master")
    # Stepped octagonal limestone foundation & outer walls
    mb.add_prism((0.0, 0.0), 0.0, 0.10, 0.66, 0.62, 8, "stone_shadow", "stone_limestone", 22.5)
    mb.add_prism((0.0, 0.0), 0.10, 0.52, 0.58, 0.58, 8, "stone_limestone", "stone_warm", 22.5)
    # 4 brass buttress ribs & corner finial posts
    for i in range(4):
        ang = math.radians(45.0 + 90.0 * i)
        px, pz = 0.56 * math.cos(ang), 0.56 * math.sin(ang)
        mb.add_box((px, 0.34, pz), (0.11, 0.48, 0.11), "brass_ancient", rot_deg=45.0 + 90.0 * i, bevel=0.015)
    # Brass rim collar
    mb.add_prism((0.0, 0.0), 0.52, 0.58, 0.61, 0.59, 8, "bronze_aged", "brass_ancient", 22.5)
    # Fillable water surface submesh (can be scaled/translated vertically in Phase 06)
    mb.set_group("water_surface")
    mb.set_material("MAT_Chronogrove_Water")
    mb.add_prism((0.0, 0.0), 0.46, 0.51, 0.49, 0.49, 8, "water_turquoise", "water_turquoise", 22.5)
    return mb


def _build_waterwheel() -> MeshBuilder:
    mb = MeshBuilder("SM_Struct_Waterwheel_v01")
    mb.set_group("mill_base")
    mb.set_material("MAT_Chronogrove_Master")
    # Compact stone millhouse flanking the wheel (-Z side) + stone flume trough
    mb.add_box((0.0, 0.24, -0.32), (0.64, 0.48, 0.34), "plaster_cream", bevel=0.02)
    mb.add_box((0.0, 0.52, -0.32), (0.70, 0.14, 0.40), "roof_terracotta", bevel=0.04)
    # Stone flume channel along +X
    mb.add_box((0.0, 0.08, 0.16), (HEX_INNER_RADIUS * 1.85, 0.16, 0.34), "stone_limestone", bevel=0.015)
    # Brass axle pier
    mb.add_box((0.0, 0.38, 0.42), (0.16, 0.52, 0.12), "stone_warm", bevel=0.015)
    # Energy output crystal on millhouse roof
    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_prism((0.0, -0.32), 0.59, 0.78, 0.09, 0.02, 6, "energy_gold")

    # Separately animatable wheel rotor submesh centered at (0, 0.44, 0.16)
    mb.set_group("wheel_rotor")
    mb.set_material("MAT_Chronogrove_Master")
    # Axle hub
    mb.add_box((0.0, 0.44, 0.16), (0.12, 0.12, 0.52), "brass_ancient")
    # 8 wooden paddles radiating around Z axis at (0, 0.44, 0.16)
    for i in range(8):
        ang = math.radians(45.0 * i)
        px = 0.34 * math.cos(ang)
        py = 0.44 + 0.34 * math.sin(ang)
        mb.add_box((px, py, 0.16), (0.14, 0.05, 0.24), "wood_timber")
        sx = 0.18 * math.cos(ang)
        sy = 0.44 + 0.18 * math.sin(ang)
        mb.add_box((sx, sy, 0.16), (0.20, 0.04, 0.06), "wood_warm")
    return mb


def _build_sun_spire() -> MeshBuilder:
    mb = MeshBuilder("SM_Struct_SunSpire_v01")
    mb.set_group("spire_body")
    mb.set_material("MAT_Chronogrove_Master")
    # Tiered hexagonal stone plinth
    mb.add_prism((0.0, 0.0), 0.0, 0.14, 0.54, 0.46, 6, "stone_shadow", "stone_limestone", 30.0)
    mb.add_prism((0.0, 0.0), 0.14, 0.88, 0.32, 0.18, 6, "stone_warm", "brass_ancient", 30.0)
    # 4 brass solar reflector petals angled outward
    for i in range(4):
        ang = math.radians(90.0 * i + 45.0)
        px, pz = 0.28 * math.cos(ang), 0.28 * math.sin(ang)
        mb.add_box((px, 0.72, pz), (0.24, 0.34, 0.05), "brass_ancient", rot_deg=90.0 * i + 45.0, bevel=0.01)
    # Luminous solar collector crystal crown
    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_prism((0.0, 0.0), 0.90, 1.18, 0.16, 0.22, 6, "solar_crystal")
    mb.add_prism((0.0, 0.0), 1.18, 1.48, 0.22, 0.01, 6, "energy_core")
    return mb


def _build_wind_turbine() -> MeshBuilder:
    mb = MeshBuilder("SM_Struct_WindTurbine_v01")
    mb.set_group("tower_body")
    mb.set_material("MAT_Chronogrove_Master")
    # Stone base + tapered timber/plaster wind-mill tower
    mb.add_prism((0.0, 0.0), 0.0, 0.18, 0.46, 0.38, 8, "stone_limestone", "stone_warm")
    mb.add_prism((0.0, 0.0), 0.18, 1.24, 0.30, 0.14, 8, "plaster_cream", "brass_ancient")
    # Brass nacelle facing +X
    mb.add_box((0.06, 1.28, 0.0), (0.34, 0.18, 0.18), "brass_ancient", bevel=0.02)
    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_box((-0.12, 1.28, 0.0), (0.06, 0.08, 0.08), "energy_gold")

    # Separately animatable 3-blade cloth-and-timber rotor at (+0.24, 1.28, 0)
    mb.set_group("blade_rotor")
    mb.set_material("MAT_Chronogrove_Master")
    mb.add_dome((0.25, 1.28, 0.0), 0.07, 0.07, "brass_ancient", rings=2, segments=6, full_sphere=True)
    for i in range(3):
        ang = math.radians(120.0 * i)
        # Blade spar & stylized sail extending in YZ plane
        dy = math.cos(ang)
        dz = math.sin(ang)
        mb.add_box((0.26, 1.28 + dy * 0.34, dz * 0.34), (0.03, 0.56 * abs(dy) + 0.08, 0.56 * abs(dz) + 0.08), "cloth_sail")
        mb.add_box((0.24, 1.28 + dy * 0.22, dz * 0.22), (0.04, 0.36 * abs(dy) + 0.04, 0.36 * abs(dz) + 0.04), "wood_warm")
    return mb


def _build_relay_pylon() -> MeshBuilder:
    mb = MeshBuilder("SM_Struct_RelayPylon_v01")
    mb.set_group("pylon_frame")
    mb.set_material("MAT_Chronogrove_Master")
    # Tri-leg stone & bronze pedestal
    mb.add_prism((0.0, 0.0), 0.0, 0.12, 0.44, 0.36, 6, "stone_shadow", "stone_limestone", 30.0)
    for i in range(3):
        ang = math.radians(120.0 * i)
        px, pz = 0.20 * math.cos(ang), 0.20 * math.sin(ang)
        mb.add_prism((px, pz), 0.12, 0.92, 0.08, 0.05, 5, "bronze_aged", "brass_ancient")
    # Upper brass collector collar (network connection anchor at y=0.96)
    mb.add_prism((0.0, 0.0), 0.86, 0.98, 0.26, 0.22, 6, "brass_ancient", "brass_ancient", 30.0)
    # Glowing energy relay orb
    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_dome((0.0, 1.12, 0.0), 0.16, 0.18, "energy_core", rings=3, segments=8, full_sphere=True)
    return mb


def _build_seed_shrine() -> MeshBuilder:
    mb = MeshBuilder("SM_Struct_SeedShrine_v01")
    mb.set_group("shrine_body")
    mb.set_material("MAT_Chronogrove_Master")
    # Mossy circular sanctuary terrace
    mb.add_prism((0.0, 0.0), 0.0, 0.12, 0.56, 0.50, 8, "stone_limestone", "moss_guardian")
    # 4 carved botanical arches / pillars
    for i in range(4):
        ang = math.radians(90.0 * i + 45.0)
        px, pz = 0.34 * math.cos(ang), 0.34 * math.sin(ang)
        mb.add_prism((px, pz), 0.12, 0.72, 0.07, 0.06, 6, "stone_warm", "wood_warm")
    # Stylized domed canopy roof
    mb.add_dome((0.0, 0.72, 0.0), 0.46, 0.28, "forest_canopy", rings=3, segments=8)
    mb.add_prism((0.0, 0.0), 0.98, 1.14, 0.08, 0.01, 6, "brass_ancient")
    # Floating luminous seed crystal at shrine heart
    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_prism((0.0, 0.0), 0.26, 0.44, 0.02, 0.13, 6, "valid_teal")
    mb.add_prism((0.0, 0.0), 0.44, 0.62, 0.13, 0.02, 6, "valid_teal")
    return mb


def _build_mist_condenser() -> MeshBuilder:
    mb = MeshBuilder("SM_Struct_MistCondenser_v01")
    mb.set_group("condenser_frame")
    mb.set_material("MAT_Chronogrove_Master")
    # Catch-basin pedestal
    mb.add_prism((0.0, 0.0), 0.0, 0.16, 0.50, 0.46, 8, "stone_limestone", "copper_patina")
    # 6 copper-patina atmospheric condenser fins
    for i in range(6):
        ang = math.radians(60.0 * i)
        px, pz = 0.30 * math.cos(ang), 0.30 * math.sin(ang)
        mb.add_box((px, 0.58, pz), (0.06, 0.80, 0.18), "copper_patina", rot_deg=60.0 * i, bevel=0.01)
    # Top collector crown
    mb.add_prism((0.0, 0.0), 0.96, 1.06, 0.34, 0.22, 6, "brass_ancient")
    # Translucent glass & water-mist column inside
    mb.set_group("water_surface")
    mb.set_material("MAT_Chronogrove_Water")
    mb.add_prism((0.0, 0.0), 0.18, 0.94, 0.18, 0.15, 8, "mist_glass", "water_turquoise")
    return mb


def _build_thermal_spire() -> MeshBuilder:
    mb = MeshBuilder("SM_Struct_ThermalSpire_v01")
    mb.set_group("spire_frame")
    mb.set_material("MAT_Chronogrove_Master")
    # Dark basalt & bronze thermal radiator housing
    mb.add_prism((0.0, 0.0), 0.0, 0.16, 0.52, 0.44, 6, "basalt_dark", "basalt_rim", 30.0)
    mb.add_prism((0.0, 0.0), 0.16, 0.94, 0.30, 0.20, 6, "iron_forged", "brass_ancient", 30.0)
    # 3 radiator heat-sink rings
    for ry in (0.36, 0.58, 0.80):
        mb.add_prism((0.0, 0.0), ry, ry + 0.06, 0.40, 0.38, 6, "bronze_aged", "brass_ancient", 30.0)
    # Glowing orange-gold geothermal core & chimney
    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_prism((0.0, 0.0), 0.94, 1.22, 0.17, 0.12, 6, "thermal_core", "wildfire_yellow", 30.0)
    return mb


def _build_stone_barrier() -> MeshBuilder:
    mb = MeshBuilder("SM_Struct_StoneBarrier_v01")
    mb.set_group("barrier_wall")
    mb.set_material("MAT_Chronogrove_Master")
    # Fortified curved/crenellated wall facing +X (blocks wind/fire/flood along facing edge)
    mb.add_box((0.28, 0.28, 0.0), (0.28, 0.56, 1.06), "stone_limestone", bevel=0.025)
    # Stepped buttresses on leeward side
    for bz in (-0.36, 0.0, 0.36):
        mb.add_box((0.08, 0.18, bz), (0.22, 0.36, 0.18), "stone_shadow", bevel=0.02)
    # Crenellations + brass reinforcement bands
    for bz in (-0.38, 0.0, 0.38):
        mb.add_box((0.28, 0.62, bz), (0.24, 0.14, 0.22), "stone_warm", bevel=0.015)
    mb.add_box((0.42, 0.32, 0.0), (0.04, 0.08, 1.02), "iron_forged")
    return mb


def _build_sky_bridge() -> MeshBuilder:
    mb = MeshBuilder("SM_Struct_SkyBridge_v01")
    mb.set_group("bridge_arch")
    mb.set_material("MAT_Chronogrove_Master")
    # Arched floating viaduct spanning exact hex edge-to-edge (-HEX_INNER_RADIUS to +HEX_INNER_RADIUS) along +X
    span = HEX_INNER_RADIUS * 2.0
    # Main stone deck
    mb.add_box((0.0, 0.04, 0.0), (span, 0.10, 0.58), "stone_warm", bevel=0.015)
    # Parapet railings
    mb.add_box((0.0, 0.16, 0.26), (span, 0.14, 0.07), "stone_limestone", bevel=0.01)
    mb.add_box((0.0, 0.16, -0.26), (span, 0.14, 0.07), "stone_limestone", bevel=0.01)
    # Underside floating stone arch ribs + brass lanterns
    mb.add_box((-0.54, -0.14, 0.0), (0.34, 0.26, 0.44), "stone_shadow", bevel=0.02)
    mb.add_box((0.54, -0.14, 0.0), (0.34, 0.26, 0.44), "stone_shadow", bevel=0.02)
    mb.add_box((0.0, -0.06, 0.0), (0.76, 0.12, 0.40), "bronze_aged")
    # Glowing bridge energy conduit strip along center deck
    mb.set_group("energy_core")
    mb.set_material("MAT_Chronogrove_Energy")
    mb.add_box((0.0, 0.095, 0.0), (span - 0.04, 0.02, 0.09), "energy_gold")
    return mb


def generate_all_structures(models_dir: Path) -> List[Dict[str, Any]]:
    """Generate all 11 player-placeable structures matching StructureType 1..11."""
    out_dir = models_dir / "Structures"
    builders = [
        (1, "Aqueduct", _build_aqueduct, [0, 3], 600),
        (2, "Cistern", _build_cistern, [0, 1, 2, 3, 4, 5], 600),
        (3, "Waterwheel", _build_waterwheel, [0, 3], 900),
        (4, "SunSpire", _build_sun_spire, [], 750),
        (5, "WindTurbine", _build_wind_turbine, [0], 850),
        (6, "RelayPylon", _build_relay_pylon, [0, 1, 2, 3, 4, 5], 750),
        (7, "SeedShrine", _build_seed_shrine, [], 850),
        (8, "MistCondenser", _build_mist_condenser, [], 800),
        (9, "ThermalSpire", _build_thermal_spire, [], 800),
        (10, "StoneBarrier", _build_stone_barrier, [0], 600),
        (11, "SkyBridge", _build_sky_bridge, [0, 3], 650),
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
