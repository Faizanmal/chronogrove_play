from __future__ import annotations

from typing import Any

from .models import (
    BIOME_ARID,
    BIOME_BEDROCK,
    BIOME_FERTILE,
    BIOME_FOREST,
    BIOME_PERMAFROST,
    BIOME_RUINS,
    BIOME_VOID,
    BIOME_VOLCANIC,
    BIOME_WETLAND,
    DeterministicRng,
    HexGrid,
    OWN_NONE,
    STRUCT_NONE,
)


def make_blank_tiles(
    radius: int,
    default_biome: int = BIOME_VOID,
    default_elev: int = 0,
    default_temp: int = 220,
) -> list[dict[str, Any]]:
    grid = HexGrid(radius)
    tiles: list[dict[str, Any]] = []
    for q, r in grid.coords:
        is_void = default_biome == BIOME_VOID
        tiles.append(
            {
                "q": q,
                "r": r,
                "elevation": 0 if is_void else default_elev,
                "biome": default_biome,
                "structureType": STRUCT_NONE,
                "structureOwnership": OWN_NONE,
                "structureRotation": 0,
                "water": 0,
                "moisture": 0 if is_void else 150,
                "fertility": 0 if is_void else 300,
                "temperature": default_temp,
                "fire": 0,
                "blight": 0,
                "biodiversity": 0,
                "storedWater": 0,
                "stability": 0,
            }
        )
    return tiles


def generate_island_terrain(
    radius: int,
    seed: int,
    archetype: str = "terraced_valley",
    base_temp: int = 240,
) -> tuple[HexGrid, list[dict[str, Any]], dict[str, int]]:
    """
    Deterministic, graph-aware procedural terrain generator supporting R=1..5.
    Returns (grid, canonical_tiles, landmark_slots).
    """
    rng = DeterministicRng(seed)
    grid = HexGrid(radius)
    tiles = make_blank_tiles(radius, BIOME_VOID, 0, base_temp)

    if archetype == "split_islets" and radius >= 3:
        # Two or three disconnected islets separated by 1-tile Void chasm at q=0 (bridgeable at (0,0) and (0,-1)/(0,1))
        for i, (q, r) in enumerate(grid.coords):
            dist = HexGrid.distance((0, 0), (q, r))
            if dist > radius - 1 and radius >= 4:
                continue
            if q == 0:
                tiles[i]["temperature"] = max(20, base_temp)
                continue
            elev = 3 if q < 0 else 1
            biome = BIOME_PERMAFROST if base_temp < 0 else (BIOME_FERTILE if q > 0 else BIOME_ARID)
            tiles[i].update(
                elevation=elev,
                biome=biome,
                moisture=180 if q < 0 else 320,
                fertility=300 if q < 0 else 450,
                temperature=base_temp,
            )
        slots = {
            "spring": grid.index_of(-1, 0),
            "mid": grid.index_of(-1, 1),
            "bridge": grid.index_of(0, 0),
            "settlement": grid.index_of(1, 0),
            "ridge": grid.index_of(-2, 1) if radius >= 3 else grid.index_of(-1, 1),
            "east_wing": grid.index_of(1, -1),
            "habitat": grid.index_of(1, 1) if grid.index_of(1, 1) >= 0 else grid.index_of(1, -1),
        }
        return grid, tiles, slots

    # Single-island terraced / ridged / forest / wetland / volcanic layouts
    active_dist = max(1, radius - 1) if radius >= 3 else radius
    # Deterministic organic perimeter trimming for visual variety
    for i, (q, r) in enumerate(grid.coords):
        dist = HexGrid.distance((0, 0), (q, r))
        if dist <= active_dist or (dist == active_dist + 1 and rng.next_int(3) == 0):
            # Default terraced slope from north (r < 0) to south (r > 0)
            if archetype == "mountain_ridge":
                elev = max(1, min(4, 3 - r))
            elif archetype == "wetland_basin":
                elev = 3 if dist >= active_dist else (2 if dist == 1 else 1)
            else:
                elev = 3 if (q != 0 and r <= 0) else max(1, min(4, 2 - r))

            if archetype == "forest_ridge":
                biome = BIOME_FOREST if rng.next_int(3) != 0 else BIOME_FERTILE
                moist = 200 + rng.next_int(150)
            elif archetype == "wetland_basin":
                biome = BIOME_WETLAND if dist <= 1 else BIOME_FERTILE
                moist = 400 + rng.next_int(200)
            elif archetype == "frozen_peaks":
                biome = BIOME_PERMAFROST if r <= 0 else BIOME_ARID
                moist = 200
            elif archetype == "volcanic_caldera":
                biome = BIOME_VOLCANIC if r < 0 else BIOME_FERTILE
                moist = 180
            elif archetype == "ancient_ruins":
                biome = BIOME_RUINS if dist <= 1 else BIOME_FERTILE
                moist = 250
            else:
                biome = BIOME_FERTILE if (q == 0 or rng.next_int(2) == 0) else BIOME_ARID
                moist = 180 + rng.next_int(140)

            tiles[i].update(
                elevation=elev,
                biome=biome,
                moisture=moist,
                fertility=350 + rng.next_int(200),
                temperature=base_temp,
            )

    # Guarantee key central corridor tiles are active
    spring_coord = (0, -2) if radius >= 2 else (0, -1)
    mid_coord = (0, -1) if radius >= 2 else (0, 0)
    center_coord = (0, 0)
    settle_coord = (0, 1)
    ridge_coord = (1, -1)
    east_coord = (1, 0)
    west_coord = (-1, 0)
    hab_coord = (-1, 1)

    for c in (spring_coord, mid_coord, center_coord, settle_coord, ridge_coord, east_coord, west_coord, hab_coord):
        idx = grid.index_of(c[0], c[1])
        if idx >= 0 and tiles[idx]["biome"] == BIOME_VOID:
            tiles[idx].update(elevation=2, biome=BIOME_FERTILE, moisture=220, fertility=400, temperature=base_temp)

    # Funnel valley elevations so hydrology is clear & legible
    s_idx = grid.index_of(*spring_coord)
    m_idx = grid.index_of(*mid_coord)
    c_idx = grid.index_of(*center_coord)
    st_idx = grid.index_of(*settle_coord)
    r_idx = grid.index_of(*ridge_coord)
    e_idx = grid.index_of(*east_coord)
    w_idx = grid.index_of(*west_coord)
    h_idx = grid.index_of(*hab_coord)

    tiles[s_idx]["elevation"] = 4
    tiles[s_idx]["biome"] = BIOME_BEDROCK
    if m_idx != c_idx:
        tiles[m_idx]["elevation"] = 3
    tiles[c_idx]["elevation"] = 2
    tiles[st_idx]["elevation"] = 1
    tiles[r_idx]["elevation"] = 3
    tiles[e_idx]["elevation"] = 1

    slots = {
        "spring": s_idx,
        "mid": m_idx,
        "center": c_idx,
        "settlement": st_idx,
        "ridge": r_idx,
        "east": e_idx,
        "west": w_idx,
        "habitat": h_idx,
    }
    return grid, tiles, slots
