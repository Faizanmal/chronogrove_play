import type { HexDirection } from './hexGrid.ts';

export const CURRENT_SCHEMA_VERSION = 1;
export const CURRENT_HASH_VERSION = 1;
export const CURRENT_RULES_VERSION = '1.0.0';
export const MAX_ACTIONS = 64;

export type RuleSetVersion = {
  readonly major: number;
  readonly minor: number;
  readonly patch: number;
  readonly raw: string;
};

export function parseRuleSetVersion(raw: string): RuleSetVersion | null {
  const match = /^([0-9]+)\.([0-9]+)\.([0-9]+)$/.exec(raw);
  if (!match) {
    return null;
  }
  const major = Number(match[1]);
  const minor = Number(match[2]);
  const patch = Number(match[3]);
  if (!Number.isSafeInteger(major) || !Number.isSafeInteger(minor) || !Number.isSafeInteger(patch)) {
    return null;
  }
  return { major, minor, patch, raw };
}

export const BiomeType = {
  Void: 0,
  Bedrock: 1,
  AridSoil: 2,
  FertileSoil: 3,
  LushMeadow: 4,
  Forest: 5,
  Wetland: 6,
  Scorched: 7,
  Permafrost: 8,
  VolcanicBasalt: 9,
  AncientRuins: 10,
} as const;

export type BiomeTypeValue = (typeof BiomeType)[keyof typeof BiomeType];

export const VALID_BIOME_VALUES: ReadonlySet<number> = new Set<number>(Object.values(BiomeType));
export const LUSH_BIOMES: ReadonlySet<number> = new Set<number>([
  BiomeType.LushMeadow,
  BiomeType.Forest,
  BiomeType.Wetland,
]);
export const FLAMMABLE_BIOMES: ReadonlySet<number> = new Set<number>([
  BiomeType.FertileSoil,
  BiomeType.LushMeadow,
  BiomeType.Forest,
]);

export const StructureType = {
  None: 0,
  Aqueduct: 1,
  Cistern: 2,
  Waterwheel: 3,
  SunSpire: 4,
  WindTurbine: 5,
  RelayPylon: 6,
  SeedShrine: 7,
  MistCondenser: 8,
  ThermalSpire: 9,
  StoneBarrier: 10,
  SkyBridge: 11,
  AncientSpring: 100,
  Settlement: 101,
  AncientMonolith: 102,
  WildlifeHabitat: 103,
  VolcanicVent: 104,
} as const;

export type StructureTypeValue = (typeof StructureType)[keyof typeof StructureType];

export const VALID_STRUCTURE_VALUES: ReadonlySet<number> = new Set<number>(
  Object.values(StructureType)
);

export const StructureOwnership = {
  None: 0,
  PuzzleImmutable: 1,
  PuzzleRemovable: 2,
  PlayerOwned: 3,
} as const;

export type StructureOwnershipValue = (typeof StructureOwnership)[keyof typeof StructureOwnership];

export const EventType = {
  Heatwave: 1,
  HeavyRainfall: 2,
  WindShift: 3,
  WildfireIgnition: 4,
  ColdWave: 5,
  VolcanicAsh: 6,
  BlightOutbreak: 7,
  Drought: 8,
  FloodSurge: 9,
  EnergyDisruption: 10,
  ResourceDisruption: 11,
  RecoveryEvent: 12,
} as const;

export const VALID_EVENT_TYPES: ReadonlySet<number> = new Set<number>(Object.values(EventType));

export const ObjectiveType = {
  SettlementStability: 1,
  LushTileCount: 2,
  ZeroActiveFire: 3,
  TileNeverBurned: 4,
  MonolithStreak: 5,
  AllIsletsConnected: 6,
} as const;

export type StructureDefinition = {
  readonly structureType: StructureTypeValue;
  readonly name: string;
  readonly apCost: number;
  readonly playerPlaceable: boolean;
  readonly requiresVoid: boolean;
  readonly conductsEnergy: boolean;
  readonly energyDemand: number;
};

export const STRUCTURE_CATALOG: Readonly<Record<number, StructureDefinition>> = {
  [StructureType.Aqueduct]: {
    structureType: StructureType.Aqueduct,
    name: 'Aqueduct',
    apCost: 1,
    playerPlaceable: true,
    requiresVoid: false,
    conductsEnergy: false,
    energyDemand: 0,
  },
  [StructureType.Cistern]: {
    structureType: StructureType.Cistern,
    name: 'Cistern',
    apCost: 2,
    playerPlaceable: true,
    requiresVoid: false,
    conductsEnergy: false,
    energyDemand: 0,
  },
  [StructureType.Waterwheel]: {
    structureType: StructureType.Waterwheel,
    name: 'Waterwheel',
    apCost: 2,
    playerPlaceable: true,
    requiresVoid: false,
    conductsEnergy: true,
    energyDemand: 0,
  },
  [StructureType.SunSpire]: {
    structureType: StructureType.SunSpire,
    name: 'SunSpire',
    apCost: 2,
    playerPlaceable: true,
    requiresVoid: false,
    conductsEnergy: true,
    energyDemand: 0,
  },
  [StructureType.WindTurbine]: {
    structureType: StructureType.WindTurbine,
    name: 'WindTurbine',
    apCost: 2,
    playerPlaceable: true,
    requiresVoid: false,
    conductsEnergy: true,
    energyDemand: 0,
  },
  [StructureType.RelayPylon]: {
    structureType: StructureType.RelayPylon,
    name: 'RelayPylon',
    apCost: 1,
    playerPlaceable: true,
    requiresVoid: false,
    conductsEnergy: true,
    energyDemand: 0,
  },
  [StructureType.SeedShrine]: {
    structureType: StructureType.SeedShrine,
    name: 'SeedShrine',
    apCost: 2,
    playerPlaceable: true,
    requiresVoid: false,
    conductsEnergy: false,
    energyDemand: 150,
  },
  [StructureType.MistCondenser]: {
    structureType: StructureType.MistCondenser,
    name: 'MistCondenser',
    apCost: 2,
    playerPlaceable: true,
    requiresVoid: false,
    conductsEnergy: false,
    energyDemand: 200,
  },
  [StructureType.ThermalSpire]: {
    structureType: StructureType.ThermalSpire,
    name: 'ThermalSpire',
    apCost: 3,
    playerPlaceable: true,
    requiresVoid: false,
    conductsEnergy: false,
    energyDemand: 250,
  },
  [StructureType.StoneBarrier]: {
    structureType: StructureType.StoneBarrier,
    name: 'StoneBarrier',
    apCost: 1,
    playerPlaceable: true,
    requiresVoid: false,
    conductsEnergy: false,
    energyDemand: 0,
  },
  [StructureType.SkyBridge]: {
    structureType: StructureType.SkyBridge,
    name: 'SkyBridge',
    apCost: 2,
    playerPlaceable: true,
    requiresVoid: true,
    conductsEnergy: true,
    energyDemand: 0,
  },
};

export type InitialEnvironmentDefinition = {
  readonly baseTemperature: number;
  readonly windDirection: HexDirection;
  readonly windSpeed: number;
  readonly sunlight: number;
  readonly precipitation: number;
  readonly evaporationRate: number;
  readonly ashDensity: number;
};

export type EnvironmentState = {
  tick: number;
  baseTemperature: number;
  windDirection: HexDirection;
  windSpeed: number;
  sunlight: number;
  precipitation: number;
  evaporationRate: number;
  ashDensity: number;
  rngState: number;
};

export type InventoryEntry = {
  readonly structureType: number;
  readonly count: number;
};

export type InitialTileDefinition = {
  readonly q: number;
  readonly r: number;
  readonly elevation: number;
  readonly biome: number;
  readonly structureType: number;
  readonly structureOwnership: number;
  readonly structureRotation: number;
  readonly water: number;
  readonly moisture: number;
  readonly fertility: number;
  readonly temperature: number;
  readonly fire: number;
  readonly blight: number;
  readonly biodiversity: number;
  readonly storedWater: number;
  readonly stability: number;
};

export type ScheduledEvent = {
  readonly id: string;
  readonly tick: number;
  readonly eventType: number;
  readonly tileIndex: number;
  readonly paramA: number;
  readonly paramB: number;
  readonly duration?: number;
};

export type VictoryObjective = {
  readonly id: string;
  readonly objectiveType: number;
  readonly targetTileIndex: number;
  readonly threshold: number;
};

export type PuzzleDefinition = {
  readonly schemaVersion: number;
  readonly rulesVersion: string;
  readonly puzzleId: string;
  readonly radius: number;
  readonly totalTicks: number;
  readonly maxAP: number;
  readonly seed: number;
  readonly initialEnvironment: InitialEnvironmentDefinition;
  readonly inventory: readonly InventoryEntry[];
  readonly tiles: readonly InitialTileDefinition[];
  readonly events: readonly ScheduledEvent[];
  readonly objectives: readonly VictoryObjective[];
};

export type TileState = {
  readonly index: number;
  readonly q: number;
  readonly r: number;
  elevation: number;
  biome: number;
  structureId: number;
  structureType: number;
  structureOwnership: number;
  structureRotation: number;
  structureIntact: number;
  paidApCost: number;
  water: number;
  moisture: number;
  generatedEnergy: number;
  allocatedEnergy: number;
  previousTickEnergy: number;
  fertility: number;
  temperature: number;
  fire: number;
  blight: number;
  biodiversity: number;
  storedWater: number;
  stability: number;
  monolithStreak: number;
};

export type PlaceStructureAction = {
  readonly type: 'place';
  readonly tileIndex: number;
  readonly structureType: number;
  readonly rotation: number;
};

export type RemoveStructureAction = {
  readonly type: 'remove';
  readonly tileIndex: number;
};

export type RotateStructureAction = {
  readonly type: 'rotate';
  readonly tileIndex: number;
  readonly rotation: number;
};

export type TerraformCarveAction = {
  readonly type: 'carve';
  readonly tileIndex: number;
};

export type PlayerAction =
  | PlaceStructureAction
  | RemoveStructureAction
  | RotateStructureAction
  | TerraformCarveAction;

export type ActionSequence = {
  readonly schemaVersion: number;
  readonly rulesVersion: string;
  readonly puzzleId: string;
  readonly actions: readonly PlayerAction[];
};

export type ActionErrorCode =
  | 'NONE'
  | 'ERR_ACTION_LIMIT_EXCEEDED'
  | 'ERR_INVALID_ACTION_TYPE'
  | 'ERR_INVALID_FIELD_VALUE'
  | 'ERR_TILE_OUT_OF_BOUNDS'
  | 'ERR_INVALID_ROTATION'
  | 'ERR_INVALID_STRUCTURE_TYPE'
  | 'ERR_TILE_OCCUPIED'
  | 'ERR_TILE_EMPTY'
  | 'ERR_VOID_PLACEMENT_FORBIDDEN'
  | 'ERR_SKYBRIDGE_REQUIRES_VOID'
  | 'ERR_INSUFFICIENT_INVENTORY'
  | 'ERR_INSUFFICIENT_AP'
  | 'ERR_STRUCTURE_NOT_REMOVABLE'
  | 'ERR_STRUCTURE_NOT_ROTATABLE'
  | 'ERR_VOID_TERRAFORM_FORBIDDEN'
  | 'ERR_ELEVATION_TOO_LOW';

export type ActionValidationResult = {
  readonly valid: boolean;
  readonly errorCode: ActionErrorCode;
  readonly failedActionIndex: number;
  readonly message: string;
};

export type WaterLedger = {
  readonly tick: number;
  readonly initialLiquidWater: number;
  readonly initialStoredWater: number;
  readonly externalGeneration: number;
  readonly rainfallInput: number;
  readonly internalTransfers: number;
  readonly storageDelta: number;
  readonly evaporationLoss: number;
  readonly overflowLoss: number;
  readonly finalLiquidWater: number;
  readonly finalStoredWater: number;
};

export type EnergyLedger = {
  readonly tick: number;
  readonly totalGenerated: number;
  readonly totalDemand: number;
  readonly totalAllocated: number;
  readonly unallocatedSurplus: number;
};

export type CausalEvent = {
  readonly tick: number;
  readonly phase: SimulationPhaseId;
  readonly eventId: number;
  readonly eventType: string;
  readonly sourceTileIndex: number;
  readonly targetTileIndex: number;
  readonly sourceStructureId: number;
  readonly beforeValue: number;
  readonly afterValue: number;
  readonly reasonCode: string;
};

export type ObjectiveEvaluationResult = {
  readonly id: string;
  readonly objectiveType: number;
  readonly targetTileIndex: number;
  readonly currentValue: number;
  readonly targetValue: number;
  readonly passed: boolean;
  readonly failureReason: string;
};

export type ActiveTickModifiers = {
  tempDelta: number;
  evapDelta: number;
  precipDelta: number;
  springBoost: number;
  sunDelta: number;
  ashDelta: number;
  windDirectionOverride: number; // -1 if none
  windSpeedOverride: number; // -1 if none
  energyPenaltyPermille: number;
  springReductionPermille: number;
};

export type PlanningState = {
  readonly schemaVersion: number;
  readonly rulesVersion: string;
  readonly puzzleId: string;
  readonly puzzleDigest: string;
  readonly radius: number;
  readonly maxAP: number;
  remainingAP: number;
  nextEntityId: number;
  appliedActionCount: number;
  inventory: Map<number, number>;
  tiles: TileState[];
};

export type SimulationState = {
  readonly schemaVersion: number;
  readonly rulesVersion: string;
  readonly puzzleId: string;
  readonly puzzleDigest: string;
  readonly radius: number;
  readonly maxAP: number;
  tick: number;
  remainingAP: number;
  nextEntityId: number;
  inventory: Map<number, number>;
  environment: EnvironmentState;
  anySettlementCollapsed: boolean;
  anyHazardBreach: boolean;
  isCompleteEngine: boolean;
  synergies: string[];
  tiles: TileState[];
  // Phase 03 deterministic tracking (auxiliary to canonical state)
  activeModifiers: ActiveTickModifiers;
  tileEverBurned: boolean[];
  tileEverBlighted: boolean[];
  tileEverCollapsed: boolean[];
  maxMonolithStreak: number[];
  connectedIsletCount: number;
  allActiveIsletsConnected: boolean;
  skyBridgeCarriedFlow: boolean;
  waterwheelPoweredSettlementOrMonolith: boolean;
  fireQuenchedByWater: boolean;
  waterLedgers: WaterLedger[];
  energyLedgers: EnergyLedger[];
  objectiveResults: ObjectiveEvaluationResult[];
  causalEvents: CausalEvent[];
  captureTelemetry: boolean;
  maxTelemetryEvents: number;
  nextCausalEventId: number;
};

export type TickSnapshot = {
  readonly tick: number;
  readonly stateHash: string;
  readonly environment: Readonly<EnvironmentState>;
  readonly anySettlementCollapsed: boolean;
  readonly anyHazardBreach: boolean;
  readonly tiles: readonly Readonly<TileState>[];
};

export type ScoreBreakdown = {
  readonly baseVictory: number;
  readonly efficiency: number;
  readonly biodiversity: number;
  readonly vegetation: number;
  readonly infrastructure: number;
  readonly synergy: number;
};

export type SimulationRunOptions = {
  readonly captureHashes?: boolean;
  readonly captureSnapshots?: boolean;
  readonly captureTelemetry?: boolean;
  readonly maxTelemetryEvents?: number;
};

export type SimulationResult = {
  readonly schemaVersion: number;
  readonly hashVersion: number;
  readonly rulesVersion: string;
  readonly puzzleId: string;
  readonly puzzleDigest: string;
  readonly isCompleteEngine: boolean;
  readonly victory: boolean;
  readonly crowns: number;
  readonly totalScore: number;
  readonly scoreBreakdown: ScoreBreakdown;
  readonly planningStateHash: string;
  readonly finalStateHash: string;
  readonly finalResultHash: string;
  readonly tickHashes: readonly string[];
  readonly snapshots: readonly TickSnapshot[];
  readonly waterLedgers: readonly WaterLedger[];
  readonly energyLedgers: readonly EnergyLedger[];
  readonly objectiveResults: readonly ObjectiveEvaluationResult[];
  readonly causalEvents: readonly CausalEvent[];
  readonly finalState: SimulationState;
};

export type SimulationPhaseId =
  | 'EnvironmentalEvents'
  | 'Climate'
  | 'Hydrology'
  | 'Energy'
  | 'Terrain'
  | 'Ecology'
  | 'Biodiversity'
  | 'Resources'
  | 'Settlements'
  | 'DiscoveryAndScoring';

export type SimulationPhase = {
  readonly id: SimulationPhaseId;
  readonly isImplemented: boolean;
  execute(state: SimulationState, puzzle: PuzzleDefinition): void;
};
