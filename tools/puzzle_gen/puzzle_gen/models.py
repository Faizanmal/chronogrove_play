from __future__ import annotations

from dataclasses import dataclass, field
from enum import Enum
from typing import Any

RULES_VERSION = "1.0.0"
SCHEMA_VERSION = 1

# Mirrors src/shared/simulation/types.ts
BIOME_VOID = 0
BIOME_BEDROCK = 1
BIOME_ARID = 2
BIOME_FERTILE = 3
BIOME_LUSH = 4
BIOME_FOREST = 5
BIOME_WETLAND = 6
BIOME_SCORCHED = 7
BIOME_PERMAFROST = 8
BIOME_VOLCANIC = 9
BIOME_RUINS = 10

LUSH_BIOMES = frozenset({BIOME_LUSH, BIOME_FOREST, BIOME_WETLAND})
FLAMMABLE_BIOMES = frozenset({BIOME_FERTILE, BIOME_LUSH, BIOME_FOREST})

STRUCT_NONE = 0
STRUCT_AQUEDUCT = 1
STRUCT_CISTERN = 2
STRUCT_WATERWHEEL = 3
STRUCT_SUNSPIRE = 4
STRUCT_WINDTURBINE = 5
STRUCT_RELAY = 6
STRUCT_SEEDSHRINE = 7
STRUCT_MISTCONDENSER = 8
STRUCT_THERMALSPIRE = 9
STRUCT_STONEBARRIER = 10
STRUCT_SKYBRIDGE = 11
STRUCT_SPRING = 100
STRUCT_SETTLEMENT = 101
STRUCT_MONOLITH = 102
STRUCT_HABITAT = 103
STRUCT_VENT = 104

OWN_NONE = 0
OWN_IMMUTABLE = 1
OWN_REMOVABLE = 2
OWN_PLAYER = 3

AP_COSTS: dict[int, int] = {
    STRUCT_AQUEDUCT: 1,
    STRUCT_CISTERN: 2,
    STRUCT_WATERWHEEL: 2,
    STRUCT_SUNSPIRE: 2,
    STRUCT_WINDTURBINE: 2,
    STRUCT_RELAY: 1,
    STRUCT_SEEDSHRINE: 2,
    STRUCT_MISTCONDENSER: 2,
    STRUCT_THERMALSPIRE: 3,
    STRUCT_STONEBARRIER: 1,
    STRUCT_SKYBRIDGE: 2,
}

STRUCT_NAMES: dict[int, str] = {
    STRUCT_AQUEDUCT: "Aqueduct",
    STRUCT_CISTERN: "Cistern",
    STRUCT_WATERWHEEL: "Waterwheel",
    STRUCT_SUNSPIRE: "SunSpire",
    STRUCT_WINDTURBINE: "WindTurbine",
    STRUCT_RELAY: "RelayPylon",
    STRUCT_SEEDSHRINE: "SeedShrine",
    STRUCT_MISTCONDENSER: "MistCondenser",
    STRUCT_THERMALSPIRE: "ThermalSpire",
    STRUCT_STONEBARRIER: "StoneBarrier",
    STRUCT_SKYBRIDGE: "SkyBridge",
}

EVENT_HEATWAVE = 1
EVENT_RAIN = 2
EVENT_WIND = 3
EVENT_IGNITION = 4
EVENT_COLD = 5
EVENT_ASH = 6
EVENT_BLIGHT = 7
EVENT_DROUGHT = 8
EVENT_FLOOD = 9
EVENT_ENERGY_DISRUPT = 10
EVENT_RESOURCE_DISRUPT = 11
EVENT_RECOVERY = 12

OBJ_SETTLEMENT = 1
OBJ_LUSH = 2
OBJ_ZERO_FIRE = 3
OBJ_NEVER_BURNED = 4
OBJ_MONOLITH = 5
OBJ_ALL_ISLETS = 6

DIRECTION_DELTAS: tuple[tuple[int, int], ...] = (
    (1, 0),
    (0, 1),
    (-1, 1),
    (-1, 0),
    (0, -1),
    (1, -1),
)


class SolverStatus(str, Enum):
    PROVEN_OPTIMAL = "PROVEN_OPTIMAL"
    FEASIBLE_FOUND = "FEASIBLE_FOUND"
    BEST_KNOWN = "BEST_KNOWN"
    PROVEN_INFEASIBLE = "PROVEN_INFEASIBLE"
    EXHAUSTED = "EXHAUSTED"
    TIMEOUT = "TIMEOUT"
    UNKNOWN = "UNKNOWN"


class DifficultyTier(str, Enum):
    DISCOVERY = "Discovery"
    EXPLORER = "Explorer"
    ARCHITECT = "Architect"
    MASTER = "Master"
    LEGENDARY = "Legendary"


class DeterministicRng:
    """Exact uint32 Mulberry32 matching C# and TypeScript implementations."""

    def __init__(self, seed: int) -> None:
        self.state = seed & 0xFFFFFFFF

    def next_u32(self) -> int:
        self.state = (self.state + 0x6D2B79F5) & 0xFFFFFFFF
        t = self.state
        t = ((t ^ (t >> 15)) * (t | 1)) & 0xFFFFFFFF
        t = (t ^ (t + (((t ^ (t >> 7)) * (t | 61)) & 0xFFFFFFFF))) & 0xFFFFFFFF
        return (t ^ (t >> 14)) & 0xFFFFFFFF

    def next_int(self, max_exclusive: int) -> int:
        if max_exclusive <= 0:
            raise ValueError(f"max_exclusive must be > 0, got {max_exclusive}")
        raw = self.next_u32()
        return 0 if max_exclusive == 1 else int(raw % max_exclusive)

    def choice(self, seq: list[Any]) -> Any:
        return seq[self.next_int(len(seq))]


class HexGrid:
    """Canonical pointy-top axial hex grid ordered strictly by ascending (r, q)."""

    def __init__(self, radius: int) -> None:
        if radius < 1 or radius > 5:
            raise ValueError(f"Radius must be in [1, 5], got {radius}")
        self.radius = radius
        self.coords: list[tuple[int, int]] = []
        self.coord_to_index: dict[tuple[int, int], int] = {}
        for r in range(-radius, radius + 1):
            q_min = max(-radius, -r - radius)
            q_max = min(radius, -r + radius)
            for q in range(q_min, q_max + 1):
                idx = len(self.coords)
                self.coords.append((q, r))
                self.coord_to_index[(q, r)] = idx
        self.cell_count = len(self.coords)

    @staticmethod
    def distance(a: tuple[int, int], b: tuple[int, int]) -> int:
        dq = abs(a[0] - b[0])
        dr = abs(a[1] - b[1])
        ds = abs((-a[0] - a[1]) - (-b[0] - b[1]))
        return (dq + dr + ds) // 2

    def index_of(self, q: int, r: int) -> int:
        return self.coord_to_index.get((q, r), -1)

    def neighbor_index(self, idx: int, direction: int) -> int:
        q, r = self.coords[idx]
        dq, dr = DIRECTION_DELTAS[direction]
        return self.index_of(q + dq, r + dr)

    def neighbors(self, idx: int) -> list[int]:
        out: list[int] = []
        for d in range(6):
            n = self.neighbor_index(idx, d)
            if n >= 0:
                out.append(n)
        return out

    def within_radius(self, center_idx: int, max_dist: int) -> list[int]:
        c = self.coords[center_idx]
        return [i for i, xy in enumerate(self.coords) if self.distance(c, xy) <= max_dist]


@dataclass
class VerifiedSolution:
    actions: list[dict[str, Any]]
    victory: bool
    total_score: int
    crowns: int
    score_breakdown: dict[str, int]
    remaining_ap: int
    synergies: list[str]
    final_state_hash: str
    final_result_hash: str
    archetype: str = "Balanced Worldkeeper"
    objective_results: list[dict[str, Any]] = field(default_factory=list)


@dataclass
class WorldModifier:
    modifier_id: str
    name: str
    description: str
    ap_delta: int = 0
    temp_delta: int = 0
    evap_delta: int = 0
    moisture_delta: int = 0
    bonus_inventory: dict[int, int] = field(default_factory=dict)
