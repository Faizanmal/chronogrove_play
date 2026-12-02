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
    EVENT_ASH,
    EVENT_BLIGHT,
    EVENT_COLD,
    EVENT_DROUGHT,
    EVENT_ENERGY_DISRUPT,
    EVENT_FLOOD,
    EVENT_HEATWAVE,
    EVENT_IGNITION,
    EVENT_RAIN,
    EVENT_RECOVERY,
    EVENT_RESOURCE_DISRUPT,
    EVENT_WIND,
    HexGrid,
    OBJ_ALL_ISLETS,
    OBJ_LUSH,
    OBJ_MONOLITH,
    OBJ_NEVER_BURNED,
    OBJ_SETTLEMENT,
    OBJ_ZERO_FIRE,
    OWN_IMMUTABLE,
    RULES_VERSION,
    SCHEMA_VERSION,
    STRUCT_AQUEDUCT,
    STRUCT_CISTERN,
    STRUCT_HABITAT,
    STRUCT_MISTCONDENSER,
    STRUCT_MONOLITH,
    STRUCT_RELAY,
    STRUCT_SEEDSHRINE,
    STRUCT_SETTLEMENT,
    STRUCT_SKYBRIDGE,
    STRUCT_SPRING,
    STRUCT_STONEBARRIER,
    STRUCT_SUNSPIRE,
    STRUCT_THERMALSPIRE,
    STRUCT_VENT,
    STRUCT_WATERWHEEL,
    STRUCT_WINDTURBINE,
)
from .terrain import generate_island_terrain

CRISIS_FAMILIES: tuple[str, ...] = (
    "drought",
    "flood",
    "wildfire",
    "freezing",
    "energy_network",
    "volcanic_ash",
    "blight",
    "habitat_fragmentation",
    "storm_resilience",
    "inter_island",
    "monolith_activation",
    "combined_restoration",
)

FAMILY_TITLES: dict[str, tuple[str, str]] = {
    "drought": ("Parched", "Restore water and power before the heatwave drains the valley."),
    "flood": ("Deluge", "Channel monsoon surges safely while keeping settlements energized."),
    "wildfire": ("Emberwind", "Contain advancing flames and safeguard the surviving grove."),
    "freezing": ("Frostbound", "Thaw the frozen source and stabilize the highland settlement."),
    "energy_network": ("Blackout", "Rebuild resilient power conduits across the fractured plateau."),
    "volcanic_ash": ("Ashfall", "Overcome choking volcanic ash that dims solar collectors."),
    "blight": ("Withering", "Purify spreading blight before it consumes the fertile basin."),
    "habitat_fragmentation": ("Sundered", "Reconnect isolated sanctuaries into a thriving green corridor."),
    "storm_resilience": ("Tempest", "Harness gale winds while shielding vulnerable lowlands."),
    "inter_island": ("Skybridge", "Bridge the sky chasm to unite separated floating islets."),
    "monolith_activation": ("Resonance", "Sustain water and power to awaken the Ancient Monolith."),
    "combined_restoration": ("Cataclysm", "Balance multi-system crises across terrain, water, and energy."),
}


def generate_scenario(
    family: str,
    seed: int,
    radius: int = 3,
    difficulty_hint: str = "Explorer",
) -> tuple[dict[str, Any], dict[str, Any]]:
    """
    Generates a deterministic PuzzleDefinition and display metadata for one of the 12 crisis families.
    Uses ONLY supported engine events and objectives.
    """
    if family not in CRISIS_FAMILIES:
        raise ValueError(f"Unsupported crisis family: {family}")

    rng = DeterministicRng(seed)
    tick_by_diff = {"Discovery": 4, "Explorer": 6, "Architect": 7, "Master": 8, "Legendary": 10}
    total_ticks = tick_by_diff.get(difficulty_hint, 6)
    ap_base = {"Discovery": 6, "Explorer": 7, "Architect": 8, "Master": 9, "Legendary": 11}.get(difficulty_hint, 7)

    is_split = family in ("inter_island", "habitat_fragmentation", "combined_restoration") and radius >= 3
    if family == "wildfire":
        archetype, base_temp = "forest_ridge", 290 + rng.next_int(30)
    elif family == "flood":
        archetype, base_temp = "wetland_basin", 200 + rng.next_int(40)
    elif family == "freezing":
        archetype, base_temp = "frozen_peaks", -50 - rng.next_int(30)
    elif family == "volcanic_ash":
        archetype, base_temp = "volcanic_caldera", 280 + rng.next_int(40)
    elif family == "monolith_activation":
        archetype, base_temp = "ancient_ruins", 220 + rng.next_int(40)
    elif is_split:
        archetype, base_temp = "split_islets", 220 + rng.next_int(40)
    else:
        archetype, base_temp = "terraced_valley", 250 + rng.next_int(40)

    grid, tiles, slots = generate_island_terrain(radius, seed, archetype, base_temp)

    s_idx = slots["spring"]
    st_idx = slots["settlement"]
    c_idx = slots.get("center", slots.get("mid", st_idx))
    r_idx = slots.get("ridge", s_idx)
    h_idx = slots.get("habitat", slots.get("east", st_idx))

    # Place immutable AncientSpring & Settlement
    tiles[s_idx].update(
        structureType=STRUCT_SPRING,
        structureOwnership=OWN_IMMUTABLE,
        water=600 if base_temp >= 0 else 0,
        moisture=400 if base_temp >= 0 else 150,
    )
    tiles[st_idx].update(
        structureType=STRUCT_SETTLEMENT,
        structureOwnership=OWN_IMMUTABLE,
        water=250 if not is_split else 350,
        moisture=380,
        stability=560 + rng.next_int(90),
    )

    env: dict[str, Any] = {
        "baseTemperature": base_temp,
        "windDirection": rng.next_int(6),
        "windSpeed": 250 + rng.next_int(350),
        "sunlight": 850 - rng.next_int(150),
        "precipitation": 0,
        "evaporationRate": 60 + rng.next_int(30),
        "ashDensity": 0,
    }
    events: list[dict[str, Any]] = []
    objectives: list[dict[str, Any]] = [
        {"id": "obj_settle", "objectiveType": OBJ_SETTLEMENT, "targetTileIndex": st_idx, "threshold": 800}
    ]
    inventory: list[dict[str, int]] = [
        {"structureType": STRUCT_AQUEDUCT, "count": 3},
        {"structureType": STRUCT_CISTERN, "count": 2},
        {"structureType": STRUCT_WATERWHEEL, "count": 2},
        {"structureType": STRUCT_SUNSPIRE, "count": 2},
        {"structureType": STRUCT_WINDTURBINE, "count": 2},
        {"structureType": STRUCT_RELAY, "count": 2},
        {"structureType": STRUCT_SEEDSHRINE, "count": 2},
        {"structureType": STRUCT_STONEBARRIER, "count": 2},
    ]

    # Family-specific mechanics
    if family == "drought":
        env["evaporationRate"] = 75 + rng.next_int(25)
        events.append({"id": "evt_heat", "tick": max(2, total_ticks - 2), "eventType": EVENT_HEATWAVE, "tileIndex": -1, "paramA": 80, "paramB": 60, "duration": 2})
        objectives.append({"id": "obj_lush", "objectiveType": OBJ_LUSH, "targetTileIndex": -1, "threshold": 3})
    elif family == "flood":
        env["precipitation"] = 120
        events.append({"id": "evt_rain", "tick": 2, "eventType": EVENT_RAIN, "tileIndex": -1, "paramA": 180, "paramB": 250, "duration": 2})
        events.append({"id": "evt_surge", "tick": 3, "eventType": EVENT_FLOOD, "tileIndex": s_idx, "paramA": 300, "paramB": 0, "duration": 1})
        objectives.append({"id": "obj_lush", "objectiveType": OBJ_LUSH, "targetTileIndex": -1, "threshold": 3})
    elif family == "wildfire":
        # Pick an ignition tile at distance >= 2 from settlement and habitat
        ign_candidates = [
            i for i, t in enumerate(tiles)
            if t["biome"] != BIOME_VOID and t["structureType"] == 0 and HexGrid.distance(grid.coords[i], grid.coords[st_idx]) >= 2
        ]
        ign_idx = rng.choice(ign_candidates) if ign_candidates else r_idx
        tiles[h_idx].update(biome=BIOME_FOREST, structureType=STRUCT_HABITAT, structureOwnership=OWN_IMMUTABLE, moisture=350)
        events.append({"id": "evt_ign", "tick": 2, "eventType": EVENT_IGNITION, "tileIndex": ign_idx, "paramA": 450, "paramB": 0, "duration": 1})
        events.append({"id": "evt_wind", "tick": 3, "eventType": EVENT_WIND, "tileIndex": -1, "paramA": env["windDirection"], "paramB": 550, "duration": 2})
        objectives.append({"id": "obj_hab_safe", "objectiveType": OBJ_NEVER_BURNED, "targetTileIndex": h_idx, "threshold": 0})
        objectives.append({"id": "obj_lush", "objectiveType": OBJ_LUSH, "targetTileIndex": -1, "threshold": 3})
    elif family == "freezing":
        inventory.append({"structureType": STRUCT_THERMALSPIRE, "count": 2})
        env["baseTemperature"] = -20 - rng.next_int(20)
        tiles[s_idx]["temperature"] = -20
        tiles[st_idx]["temperature"] = 20
        tiles[st_idx]["water"] = 400
        tiles[st_idx]["moisture"] = 450
        events.append({"id": "evt_cold", "tick": 3, "eventType": EVENT_COLD, "tileIndex": -1, "paramA": -20, "paramB": -100, "duration": 2})
        tiles[r_idx].update(structureType=STRUCT_VENT, structureOwnership=OWN_IMMUTABLE, biome=BIOME_VOLCANIC, temperature=120)
        ap_base += 2
    elif family == "energy_network":
        env["sunlight"] = 750
        events.append({"id": "evt_edis", "tick": 3, "eventType": EVENT_ENERGY_DISRUPT, "tileIndex": -1, "paramA": 250, "paramB": 0, "duration": 2})
        inventory.append({"structureType": STRUCT_MISTCONDENSER, "count": 1})
        objectives.append({"id": "obj_lush", "objectiveType": OBJ_LUSH, "targetTileIndex": -1, "threshold": 2})
    elif family == "volcanic_ash":
        env["ashDensity"] = 300
        env["windSpeed"] = 450 + rng.next_int(250)
        events.append({"id": "evt_ash", "tick": 2, "eventType": EVENT_ASH, "tileIndex": -1, "paramA": 450, "paramB": 30, "duration": 3})
        events.append({"id": "evt_rec", "tick": max(4, total_ticks - 1), "eventType": EVENT_RECOVERY, "tileIndex": -1, "paramA": -20, "paramB": 300, "duration": 2})
        objectives.append({"id": "obj_lush", "objectiveType": OBJ_LUSH, "targetTileIndex": -1, "threshold": 2})
    elif family == "blight":
        blight_candidates = [
            i for i, t in enumerate(tiles)
            if t["biome"] != BIOME_VOID and t["structureType"] == 0 and i != c_idx
        ]
        b_idx = rng.choice(blight_candidates) if blight_candidates else r_idx
        events.append({"id": "evt_blight", "tick": 2, "eventType": EVENT_BLIGHT, "tileIndex": b_idx, "paramA": 400, "paramB": 0, "duration": 1})
        objectives.append({"id": "obj_lush", "objectiveType": OBJ_LUSH, "targetTileIndex": -1, "threshold": 3})
    elif family == "habitat_fragmentation":
        inventory.append({"structureType": STRUCT_SKYBRIDGE, "count": 2})
        tiles[h_idx].update(biome=BIOME_FOREST, structureType=STRUCT_HABITAT, structureOwnership=OWN_IMMUTABLE, moisture=450)
        if is_split:
            objectives.append({"id": "obj_islets", "objectiveType": OBJ_ALL_ISLETS, "targetTileIndex": -1, "threshold": 1})
        objectives.append({"id": "obj_lush", "objectiveType": OBJ_LUSH, "targetTileIndex": -1, "threshold": 3})
    elif family == "storm_resilience":
        env["windSpeed"] = 550 + rng.next_int(250)
        env["sunlight"] = 500
        events.append({"id": "evt_storm", "tick": 2, "eventType": EVENT_WIND, "tileIndex": -1, "paramA": rng.next_int(6), "paramB": 750, "duration": 3})
        events.append({"id": "evt_rain", "tick": 2, "eventType": EVENT_RAIN, "tileIndex": -1, "paramA": 150, "paramB": 120, "duration": 2})
        objectives.append({"id": "obj_lush", "objectiveType": OBJ_LUSH, "targetTileIndex": -1, "threshold": 3})
    elif family == "inter_island":
        inventory.append({"structureType": STRUCT_SKYBRIDGE, "count": 2})
        events.append({"id": "evt_rdis", "tick": 3, "eventType": EVENT_RESOURCE_DISRUPT, "tileIndex": -1, "paramA": 200, "paramB": 0, "duration": 2})
        objectives.append({"id": "obj_islets", "objectiveType": OBJ_ALL_ISLETS, "targetTileIndex": -1, "threshold": 1})
        ap_base += 1
    elif family == "monolith_activation":
        tiles[c_idx].update(
            biome=BIOME_RUINS,
            elevation=1,
            structureType=STRUCT_MONOLITH,
            structureOwnership=OWN_IMMUTABLE,
            water=600,
            moisture=500,
        )
        tiles[st_idx]["water"] = 400
        tiles[st_idx]["moisture"] = 450
        env["sunlight"] = 950
        env["windSpeed"] = 550
        events.append({"id": "evt_edis", "tick": max(4, total_ticks - 1), "eventType": EVENT_ENERGY_DISRUPT, "tileIndex": -1, "paramA": 100, "paramB": 0, "duration": 1})
        objectives.append({"id": "obj_mono", "objectiveType": OBJ_MONOLITH, "targetTileIndex": c_idx, "threshold": 2})
        ap_base += 2
    elif family == "combined_restoration":
        inventory.append({"structureType": STRUCT_SKYBRIDGE, "count": 2})
        inventory.append({"structureType": STRUCT_MISTCONDENSER, "count": 1})
        events.append({"id": "evt_drought", "tick": 2, "eventType": EVENT_DROUGHT, "tileIndex": -1, "paramA": 70, "paramB": 0, "duration": 2})
        events.append({"id": "evt_ash", "tick": 4, "eventType": EVENT_ASH, "tileIndex": -1, "paramA": 300, "paramB": 20, "duration": 2})
        if is_split:
            objectives.append({"id": "obj_islets", "objectiveType": OBJ_ALL_ISLETS, "targetTileIndex": -1, "threshold": 1})
        objectives.append({"id": "obj_lush", "objectiveType": OBJ_LUSH, "targetTileIndex": -1, "threshold": 3})
        ap_base += 1

    # Ensure Settlement tile is never initially over-supplied with energy (guarantees 0-action fails!)
    tiles[st_idx]["stability"] = min(tiles[st_idx]["stability"], 620)

    prefix, desc = FAMILY_TITLES[family]
    puzzle_id = f"cg-{family.replace('_', '-')}-r{radius}-s{seed}"
    puzzle: dict[str, Any] = {
        "schemaVersion": SCHEMA_VERSION,
        "rulesVersion": RULES_VERSION,
        "puzzleId": puzzle_id,
        "radius": radius,
        "totalTicks": total_ticks,
        "maxAP": min(14, ap_base),
        "seed": seed & 0xFFFFFFFF,
        "initialEnvironment": env,
        "inventory": inventory,
        "tiles": tiles,
        "events": events,
        "objectives": objectives,
    }
    metadata: dict[str, Any] = {
        "puzzleId": puzzle_id,
        "title": f"{prefix} Isle #{seed % 1000:03d}",
        "crisisFamily": family,
        "dispatch": desc,
        "difficultyTarget": difficulty_hint,
        "terrainArchetype": archetype,
        "seed": seed,
    }
    return puzzle, metadata
