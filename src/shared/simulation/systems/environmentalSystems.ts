import { clampInt, divTrunc, mulDiv } from '../fixedPointMath.ts';
import {
  HEX_DIRECTIONS,
  HexGrid,
  isHexDirection,
  oppositeDirection,
  type HexDirection,
} from '../hexGrid.ts';
import {
  BiomeType,
  EventType,
  FLAMMABLE_BIOMES,
  LUSH_BIOMES,
  ObjectiveType,
  StructureOwnership,
  StructureType,
  VALID_EVENT_TYPES,
  type ObjectiveEvaluationResult,
  type PuzzleDefinition,
  type ScheduledEvent,
  type ScoreBreakdown,
  type SimulationPhase,
  type SimulationPhaseId,
  type SimulationState,
  type TileState,
} from '../types.ts';

function compareAscii(a: string, b: string): number {
  if (a < b) return -1;
  if (a > b) return 1;
  return 0;
}

function recordCausal(
  state: SimulationState,
  phase: SimulationPhaseId,
  eventType: string,
  sourceTileIndex: number,
  targetTileIndex: number,
  sourceStructureId: number,
  beforeValue: number,
  afterValue: number,
  reasonCode: string
): void {
  if (!state.captureTelemetry || state.causalEvents.length >= state.maxTelemetryEvents) {
    return;
  }
  state.causalEvents.push({
    tick: state.tick,
    phase,
    eventId: state.nextCausalEventId++,
    eventType,
    sourceTileIndex,
    targetTileIndex,
    sourceStructureId,
    beforeValue,
    afterValue,
    reasonCode,
  });
}

function addUniqueSynergy(state: SimulationState, synergyId: string): void {
  if (!state.synergies.includes(synergyId)) {
    state.synergies.push(synergyId);
    state.synergies.sort(compareAscii);
  }
}

function hasAdjacentStructure(
  grid: HexGrid,
  tiles: readonly TileState[],
  tileIndex: number,
  targetType: number,
  requireIntact: boolean
): boolean {
  for (const dir of HEX_DIRECTIONS) {
    const nIdx = grid.getNeighborIndex(tileIndex, dir);
    if (nIdx < 0) continue;
    const nt = tiles[nIdx];
    if (!nt) continue;
    if (nt.structureType === targetType && (!requireIntact || nt.structureIntact === 1)) {
      return true;
    }
  }
  return false;
}

function isThermalSpireActive(
  grid: HexGrid,
  tiles: readonly TileState[],
  tileIndex: number
): boolean {
  const t = tiles[tileIndex];
  if (!t || t.structureType !== StructureType.ThermalSpire || t.structureIntact !== 1) {
    return false;
  }
  return (
    t.previousTickEnergy >= 250 ||
    hasAdjacentStructure(grid, tiles, tileIndex, StructureType.VolcanicVent, true)
  );
}

// ---------------------------------------------------------------------------
// Phase 1: EnvironmentalEventSystem
// ---------------------------------------------------------------------------
export function executeEnvironmentalEvents(state: SimulationState, puzzle: PuzzleDefinition): void {
  const m = state.activeModifiers;
  m.tempDelta = 0;
  m.evapDelta = 0;
  m.precipDelta = 0;
  m.springBoost = 0;
  m.sunDelta = 0;
  m.ashDelta = 0;
  m.windDirectionOverride = -1;
  m.windSpeedOverride = -1;
  m.energyPenaltyPermille = 0;
  m.springReductionPermille = 0;

  const sortedEvents: ScheduledEvent[] = [...puzzle.events].sort((a, b) => {
    if (a.tick !== b.tick) return a.tick - b.tick;
    return compareAscii(a.id, b.id);
  });

  for (const ev of sortedEvents) {
    if (!VALID_EVENT_TYPES.has(ev.eventType)) {
      throw new Error(`Unknown ScheduledEvent eventType ${ev.eventType} on event "${ev.id}"`);
    }
    const duration = ev.duration !== undefined && ev.duration > 0 ? ev.duration : 2;
    const isActiveWindow = state.tick >= ev.tick && state.tick < ev.tick + duration;
    const isTriggerTick = state.tick === ev.tick;

    switch (ev.eventType) {
      case EventType.Heatwave:
        if (isActiveWindow) {
          m.tempDelta += ev.paramA;
          m.evapDelta += ev.paramB;
        }
        break;
      case EventType.HeavyRainfall:
        if (isActiveWindow) {
          m.precipDelta += ev.paramA;
          m.springBoost += ev.paramB;
        }
        break;
      case EventType.WindShift:
        if (isActiveWindow) {
          if (isHexDirection(ev.paramA)) {
            m.windDirectionOverride = ev.paramA;
          }
          m.windSpeedOverride = clampInt(ev.paramB, 0, 1000);
        }
        break;
      case EventType.WildfireIgnition:
        if (isTriggerTick) {
          const t = state.tiles[ev.tileIndex];
          if (t && t.biome !== BiomeType.Void) {
            const before = t.fire;
            t.fire = clampInt(Math.max(t.fire, ev.paramA), 0, 1000);
            if (t.fire > 0) {
              state.tileEverBurned[ev.tileIndex] = true;
              state.anyHazardBreach = true;
            }
            recordCausal(
              state,
              'EnvironmentalEvents',
              'WILDFIRE_IGNITED',
              ev.tileIndex,
              ev.tileIndex,
              0,
              before,
              t.fire,
              ev.id
            );
          }
        }
        break;
      case EventType.ColdWave:
        if (isActiveWindow) {
          m.tempDelta += ev.paramA;
          m.sunDelta += ev.paramB;
        }
        break;
      case EventType.VolcanicAsh:
        if (isActiveWindow) {
          m.ashDelta += ev.paramA;
          m.tempDelta += ev.paramB;
        }
        break;
      case EventType.BlightOutbreak:
        if (isTriggerTick) {
          const t = state.tiles[ev.tileIndex];
          if (t && t.biome !== BiomeType.Void) {
            const before = t.blight;
            t.blight = clampInt(Math.max(t.blight, ev.paramA), 0, 1000);
            if (t.blight > 0) {
              state.tileEverBlighted[ev.tileIndex] = true;
              state.anyHazardBreach = true;
            }
            recordCausal(
              state,
              'EnvironmentalEvents',
              'BLIGHT_OUTBREAK',
              ev.tileIndex,
              ev.tileIndex,
              0,
              before,
              t.blight,
              ev.id
            );
          }
        }
        break;
      case EventType.Drought:
        if (isActiveWindow) {
          m.evapDelta += ev.paramA;
          m.precipDelta -= ev.paramB;
        }
        break;
      case EventType.FloodSurge:
        if (isTriggerTick) {
          if (ev.tileIndex >= 0) {
            const t = state.tiles[ev.tileIndex];
            if (t && t.biome !== BiomeType.Void) {
              m.springBoost += ev.paramA;
            }
          } else {
            m.springBoost += ev.paramA;
          }
        }
        break;
      case EventType.EnergyDisruption:
        if (isActiveWindow) {
          m.energyPenaltyPermille = clampInt(m.energyPenaltyPermille + ev.paramA, 0, 1000);
        }
        break;
      case EventType.ResourceDisruption:
        if (isActiveWindow) {
          m.springReductionPermille = clampInt(m.springReductionPermille + ev.paramA, 0, 1000);
        }
        break;
      case EventType.RecoveryEvent:
        if (isActiveWindow) {
          m.tempDelta += ev.paramA;
          m.ashDelta -= ev.paramB;
        }
        break;
    }
  }
}

// ---------------------------------------------------------------------------
// Phase 2: ClimateSystem
// ---------------------------------------------------------------------------
export function executeClimate(state: SimulationState, puzzle: PuzzleDefinition): void {
  const base = puzzle.initialEnvironment;
  const m = state.activeModifiers;
  const env = state.environment;

  env.baseTemperature = clampInt(base.baseTemperature + m.tempDelta, -300, 600);
  env.windDirection =
    m.windDirectionOverride >= 0 && isHexDirection(m.windDirectionOverride)
      ? m.windDirectionOverride
      : base.windDirection;
  env.windSpeed = clampInt(
    m.windSpeedOverride >= 0 ? m.windSpeedOverride : base.windSpeed,
    0,
    1000
  );
  env.sunlight = clampInt(base.sunlight + m.sunDelta, 0, 1000);
  env.precipitation = clampInt(base.precipitation + m.precipDelta, 0, 1000);
  env.evaporationRate = clampInt(base.evaporationRate + m.evapDelta, 0, 500);
  env.ashDensity = clampInt(base.ashDensity + m.ashDelta, 0, 1000);

  const grid = new HexGrid(state.radius);

  for (let i = 0; i < state.tiles.length; i++) {
    const t = state.tiles[i];
    if (!t || t.biome === BiomeType.Void) continue;

    let targetTemp = env.baseTemperature - (t.elevation - 1) * 15;

    if (t.biome === BiomeType.Forest) {
      targetTemp -= 20;
    }
    let adjForest = 0;
    let adjVent = false;
    let adjActiveThermal = false;
    for (const dir of HEX_DIRECTIONS) {
      const nIdx = grid.getNeighborIndex(i, dir);
      if (nIdx < 0) continue;
      const nt = state.tiles[nIdx];
      if (!nt) continue;
      if (nt.biome === BiomeType.Forest) adjForest++;
      if (nt.structureType === StructureType.VolcanicVent && nt.structureIntact === 1) {
        adjVent = true;
      }
      if (isThermalSpireActive(grid, state.tiles, nIdx)) {
        adjActiveThermal = true;
      }
    }

    targetTemp -= Math.min(3, adjForest) * 5;
    if (t.structureType === StructureType.VolcanicVent && t.structureIntact === 1) {
      targetTemp += 120;
    } else if (adjVent) {
      targetTemp += 60;
    }

    if (isThermalSpireActive(grid, state.tiles, i)) {
      targetTemp += 160;
    } else if (adjActiveThermal) {
      targetTemp += 120;
    }

    targetTemp = clampInt(targetTemp, -300, 600);
    const diff = targetTemp - t.temperature;
    const step = Math.abs(diff) <= 1 ? diff : divTrunc(diff, 2);
    t.temperature = clampInt(t.temperature + step, -300, 600);
  }
}

// ---------------------------------------------------------------------------
// Phase 3: HydrologySystem (Double-Buffered, Exact Conservation WaterLedger)
// ---------------------------------------------------------------------------
export function executeHydrology(state: SimulationState, _puzzle: PuzzleDefinition): void {
  const grid = new HexGrid(state.radius);
  const tiles = state.tiles;
  const n = tiles.length;
  const m = state.activeModifiers;

  let initialLiquidWater = 0;
  let initialStoredWater = 0;
  for (let i = 0; i < n; i++) {
    const t = tiles[i];
    if (!t) continue;
    initialLiquidWater += t.water;
    initialStoredWater += t.storedWater;
  }

  let externalGeneration = 0;
  let rainfallInput = 0;
  let internalTransfers = 0;
  let evaporationLoss = 0;
  let overflowLoss = 0;

  // 3A. External sources
  const springFactor = clampInt(1000 - m.springReductionPermille, 0, 1000);
  const rainPerTile = divTrunc(state.environment.precipitation, 2);

  for (let i = 0; i < n; i++) {
    const t = tiles[i];
    if (!t) continue;
    if (t.biome === BiomeType.Void && t.structureType !== StructureType.SkyBridge) continue;
    if (t.temperature < 0) continue; // Frozen

    if (t.structureType === StructureType.AncientSpring && t.structureIntact === 1) {
      const springAdd = clampInt(mulDiv(600, springFactor, 1000) + m.springBoost, 0, 1200);
      t.water += springAdd;
      externalGeneration += springAdd;
      recordCausal(state, 'Hydrology', 'SPRING_OUTPUT', i, i, t.structureId, t.water - springAdd, t.water, 'ANCIENT_SPRING');
    }

    if (t.biome !== BiomeType.Void && rainPerTile > 0) {
      t.water += rainPerTile;
      rainfallInput += rainPerTile;
    }

    if (
      t.structureType === StructureType.MistCondenser &&
      t.structureIntact === 1 &&
      t.previousTickEnergy >= 200
    ) {
      const mistAdd = 300;
      t.water += mistAdd;
      externalGeneration += mistAdd;
      recordCausal(state, 'Hydrology', 'MIST_CONDENSED', i, i, t.structureId, t.water - mistAdd, t.water, 'MIST_CONDENSER');
    }
  }

  // 3B. Cistern release (stored -> liquid; net conserved)
  for (let i = 0; i < n; i++) {
    const t = tiles[i];
    if (!t) continue;
    if (
      t.structureType === StructureType.Cistern &&
      t.structureIntact === 1 &&
      t.temperature >= 0 &&
      t.water < 400 &&
      t.storedWater > 0
    ) {
      const release = Math.min(300, t.storedWater);
      t.storedWater -= release;
      t.water += release;
    }
  }

  // 3C. Double-buffered propagation (2 sub-iterations, single-pass budget reservation)
  const deltaWater = new Int32Array(n);
  for (let sub = 0; sub < 2; sub++) {
    deltaWater.fill(0);

    for (let i = 0; i < n; i++) {
      const t = tiles[i];
      if (!t) continue;
      if (t.temperature < 0 || t.water <= 100) continue;
      if (t.biome === BiomeType.Void && t.structureType !== StructureType.SkyBridge) continue;

      const targets: number[] = [];
      let budget = 0;

      if (t.structureType === StructureType.Aqueduct && t.structureIntact === 1) {
        if (isHexDirection(t.structureRotation)) {
          const nIdx = grid.getNeighborIndex(i, t.structureRotation);
          if (nIdx >= 0) {
            const nt = tiles[nIdx];
            if (
              nt &&
              nt.structureType !== StructureType.StoneBarrier &&
              (nt.biome !== BiomeType.Void ||
                (nt.structureType === StructureType.SkyBridge && nt.structureIntact === 1)) &&
              (nt.biome === BiomeType.Void || nt.elevation <= t.elevation)
            ) {
              targets.push(nIdx);
              budget = mulDiv(t.water, 800, 1000);
            }
          }
        }
      } else if (t.structureType === StructureType.SkyBridge && t.structureIntact === 1) {
        if (isHexDirection(t.structureRotation)) {
          const dirs: readonly HexDirection[] = [
            t.structureRotation,
            oppositeDirection(t.structureRotation),
          ];
          for (const d of dirs) {
            const nIdx = grid.getNeighborIndex(i, d);
            if (nIdx < 0) continue;
            const nt = tiles[nIdx];
            if (!nt || nt.biome === BiomeType.Void || nt.structureType === StructureType.StoneBarrier) {
              continue;
            }
            if (nt.water < t.water) {
              targets.push(nIdx);
            }
          }
          if (targets.length > 0) {
            budget = mulDiv(t.water, 800, 1000);
            state.skyBridgeCarriedFlow = true;
          }
        }
      } else {
        // Natural gravity runoff to strictly lower neighbors first
        for (const d of HEX_DIRECTIONS) {
          const nIdx = grid.getNeighborIndex(i, d);
          if (nIdx < 0) continue;
          const nt = tiles[nIdx];
          if (!nt || nt.structureType === StructureType.StoneBarrier) continue;
          const isBridge = nt.structureType === StructureType.SkyBridge && nt.structureIntact === 1;
          if (nt.biome === BiomeType.Void && !isBridge) continue;
          if (isBridge || nt.elevation < t.elevation) {
            targets.push(nIdx);
          }
        }
        if (targets.length > 0 && t.water > 150) {
          budget = t.water - 150;
        } else if (targets.length === 0 && t.water > 500) {
          // Equal-elevation spill
          for (const d of HEX_DIRECTIONS) {
            const nIdx = grid.getNeighborIndex(i, d);
            if (nIdx < 0) continue;
            const nt = tiles[nIdx];
            if (!nt || nt.biome === BiomeType.Void || nt.structureType === StructureType.StoneBarrier) {
              continue;
            }
            if (nt.elevation === t.elevation) {
              targets.push(nIdx);
            }
          }
          if (targets.length > 0) {
            budget = divTrunc(t.water - 500, 2);
          }
        }
      }

      if (targets.length > 0 && budget > 0) {
        const baseShare = divTrunc(budget, targets.length);
        const remainder = budget % targets.length;
        deltaWater[i] = (deltaWater[i] ?? 0) - budget;
        internalTransfers += budget;
        for (let k = 0; k < targets.length; k++) {
          const targetIdx = targets[k];
          if (targetIdx === undefined) continue;
          const share = baseShare + (k < remainder ? 1 : 0);
          deltaWater[targetIdx] = (deltaWater[targetIdx] ?? 0) + share;
        }
      }
    }

    for (let i = 0; i < n; i++) {
      const t = tiles[i];
      if (!t) continue;
      const d = deltaWater[i] ?? 0;
      if (d !== 0) {
        t.water += d;
      }
    }
  }

  // 3D. Cistern storage absorption (liquid -> stored; net conserved)
  for (let i = 0; i < n; i++) {
    const t = tiles[i];
    if (!t) continue;
    if (
      t.structureType === StructureType.Cistern &&
      t.structureIntact === 1 &&
      t.temperature >= 0 &&
      t.water > 300 &&
      t.storedWater < 1500
    ) {
      const absorb = Math.min(t.water - 300, 1500 - t.storedWater);
      t.water -= absorb;
      t.storedWater += absorb;
    }
  }

  // 3E. Evaporation, overflow clamping, flood damage & normalized soil moisture
  let finalLiquidWater = 0;
  let finalStoredWater = 0;
  for (let i = 0; i < n; i++) {
    const t = tiles[i];
    if (!t) continue;

    if (t.biome === BiomeType.Void && t.structureType !== StructureType.SkyBridge) {
      if (t.water > 0) {
        overflowLoss += t.water;
        t.water = 0;
      }
      t.moisture = 0;
      finalStoredWater += t.storedWater;
      continue;
    }

    let evapRate = state.environment.evaporationRate;
    if (
      t.structureType === StructureType.Aqueduct ||
      t.structureType === StructureType.Cistern ||
      t.structureType === StructureType.SkyBridge
    ) {
      evapRate = divTrunc(evapRate, 4);
    } else if (t.biome === BiomeType.Forest) {
      evapRate = divTrunc(evapRate, 2);
    }

    const evap = Math.min(t.water, evapRate);
    t.water -= evap;
    evaporationLoss += evap;

    if (t.water > 2000) {
      overflowLoss += t.water - 2000;
      t.water = 2000;
    }

    if (
      t.water > 1400 &&
      t.structureOwnership === StructureOwnership.PlayerOwned &&
      t.structureType !== StructureType.Cistern &&
      t.structureType !== StructureType.Aqueduct &&
      t.structureType !== StructureType.StoneBarrier
    ) {
      t.structureIntact = 0;
      recordCausal(state, 'Hydrology', 'FLOOD_DESTROYED_STRUCTURE', i, i, t.structureId, 1, 0, 'FLOOD_SURGE');
    }

    if (t.biome !== BiomeType.Void) {
      const beforeMoisture = t.moisture;
      const mGain = Math.min(divTrunc(t.water, 2), 350);
      const mLoss =
        t.biome === BiomeType.Forest
          ? divTrunc(state.environment.evaporationRate, 2)
          : state.environment.evaporationRate;
      t.moisture = clampInt(t.moisture + mGain - mLoss, 0, 1000);
      if (t.moisture > beforeMoisture + 50) {
        recordCausal(state, 'Hydrology', 'MOISTURE_INCREASED', i, i, t.structureId, beforeMoisture, t.moisture, 'WATER_HYDRATION');
      }
    }

    finalLiquidWater += t.water;
    finalStoredWater += t.storedWater;
  }

  state.waterLedgers.push({
    tick: state.tick,
    initialLiquidWater,
    initialStoredWater,
    externalGeneration,
    rainfallInput,
    internalTransfers,
    storageDelta: finalStoredWater - initialStoredWater,
    evaporationLoss,
    overflowLoss,
    finalLiquidWater,
    finalStoredWater,
  });
}

// ---------------------------------------------------------------------------
// Phase 4: EnergySystem (Strictly Conserved Graph Allocation)
// ---------------------------------------------------------------------------
function getConsumerDemand(grid: HexGrid, tiles: readonly TileState[], idx: number): number {
  const t = tiles[idx];
  if (!t || t.structureIntact !== 1) return 0;
  switch (t.structureType) {
    case StructureType.Settlement:
      return 200;
    case StructureType.MistCondenser:
      return 200;
    case StructureType.ThermalSpire:
      return hasAdjacentStructure(grid, tiles, idx, StructureType.VolcanicVent, true) ? 0 : 250;
    case StructureType.AncientMonolith:
      return 400;
    case StructureType.SeedShrine:
      return 150;
    default:
      return 0;
  }
}

function isEnergyGenerator(grid: HexGrid, tiles: readonly TileState[], idx: number): boolean {
  const t = tiles[idx];
  if (!t || t.structureIntact !== 1) return false;
  if (
    t.structureType === StructureType.Waterwheel ||
    t.structureType === StructureType.SunSpire ||
    t.structureType === StructureType.WindTurbine
  ) {
    return true;
  }
  if (
    t.structureType === StructureType.ThermalSpire &&
    hasAdjacentStructure(grid, tiles, idx, StructureType.VolcanicVent, true)
  ) {
    return true;
  }
  return false;
}

function isEnergyNode(grid: HexGrid, tiles: readonly TileState[], idx: number): boolean {
  const t = tiles[idx];
  if (!t || t.structureIntact !== 1) return false;
  return (
    isEnergyGenerator(grid, tiles, idx) ||
    t.structureType === StructureType.RelayPylon ||
    t.structureType === StructureType.SkyBridge ||
    getConsumerDemand(grid, tiles, idx) > 0
  );
}

export function executeEnergy(state: SimulationState, _puzzle: PuzzleDefinition): void {
  const grid = new HexGrid(state.radius);
  const tiles = state.tiles;
  const n = tiles.length;
  const env = state.environment;
  const penaltyFactor = clampInt(1000 - state.activeModifiers.energyPenaltyPermille, 0, 1000);
  const effectiveSun = clampInt(env.sunlight - mulDiv(env.ashDensity, 800, 1000), 0, 1000);

  let totalGeneratedGlobal = 0;
  let totalDemandGlobal = 0;
  let totalAllocatedGlobal = 0;
  let unallocatedSurplusGlobal = 0;

  // 4A. Shift previous tick energy & compute generation
  for (let i = 0; i < n; i++) {
    const t = tiles[i];
    if (!t) continue;
    t.previousTickEnergy = t.allocatedEnergy;
    t.generatedEnergy = 0;
    t.allocatedEnergy = 0;

    if (t.structureIntact !== 1) continue;

    let rawGen = 0;
    if (t.structureType === StructureType.Waterwheel) {
      if (t.water >= 250 && t.temperature >= 0) {
        rawGen = 400;
      }
    } else if (t.structureType === StructureType.SunSpire) {
      rawGen = mulDiv(350, effectiveSun, 1000) + (t.elevation >= 3 ? 150 : 0);
    } else if (t.structureType === StructureType.WindTurbine) {
      rawGen = clampInt(150 + mulDiv(env.windSpeed, 350, 1000) + t.elevation * 40, 0, 600);
    } else if (
      t.structureType === StructureType.ThermalSpire &&
      hasAdjacentStructure(grid, tiles, i, StructureType.VolcanicVent, true)
    ) {
      rawGen = 250;
    }

    if (rawGen > 0) {
      t.generatedEnergy = clampInt(mulDiv(rawGen, penaltyFactor, 1000), 0, 2000);
      totalGeneratedGlobal += t.generatedEnergy;
    }
  }

  // 4B. Build explicit adjacency list for energy conductivity (no ordinary terrain conduction)
  const adj: number[][] = Array.from({ length: n }, () => []);
  const addEdge = (u: number, v: number): void => {
    const au = adj[u];
    const av = adj[v];
    if (au && av && !au.includes(v)) {
      au.push(v);
      av.push(u);
    }
  };

  for (let i = 0; i < n; i++) {
    const t = tiles[i];
    if (!t || !isEnergyNode(grid, tiles, i)) continue;

    if (t.structureType === StructureType.RelayPylon) {
      const within2 = grid.getWithinRadiusIndices(i, 2);
      for (const j of within2) {
        if (j === i || !isEnergyNode(grid, tiles, j)) continue;
        const nt = tiles[j];
        if (!nt) continue;
        if (nt.biome === BiomeType.Void && nt.structureType !== StructureType.SkyBridge) continue;
        addEdge(i, j);
      }
    } else if (t.structureType === StructureType.SkyBridge) {
      if (isHexDirection(t.structureRotation)) {
        const dirs: readonly HexDirection[] = [
          t.structureRotation,
          oppositeDirection(t.structureRotation),
        ];
        for (const d of dirs) {
          const j = grid.getNeighborIndex(i, d);
          if (j >= 0 && isEnergyNode(grid, tiles, j)) {
            addEdge(i, j);
          }
        }
      }
    } else if (isEnergyGenerator(grid, tiles, i)) {
      for (const d of HEX_DIRECTIONS) {
        const j = grid.getNeighborIndex(i, d);
        if (j < 0 || !isEnergyNode(grid, tiles, j)) continue;
        const nt = tiles[j];
        if (!nt) continue;
        if (nt.biome === BiomeType.Void && nt.structureType !== StructureType.SkyBridge) continue;
        addEdge(i, j);
      }
    }
  }

  // 4C. Connected components via deterministic BFS in canonical tileIndex order
  const visited = new Uint8Array(n);
  for (let start = 0; start < n; start++) {
    if (visited[start] === 1 || !isEnergyNode(grid, tiles, start)) continue;

    const comp: number[] = [];
    const queue: number[] = [start];
    visited[start] = 1;
    let head = 0;
    while (head < queue.length) {
      const u = queue[head++];
      if (u === undefined) continue;
      comp.push(u);
      const neighbors = adj[u];
      if (!neighbors) continue;
      neighbors.sort((a, b) => a - b);
      for (const v of neighbors) {
        if (visited[v] === 0) {
          visited[v] = 1;
          queue.push(v);
        }
      }
    }
    comp.sort((a, b) => a - b);

    let compGen = 0;
    let compDemand = 0;
    let hasWaterwheelGen = false;
    let hasSkyBridge = false;
    const consumers: Array<{ idx: number; demand: number }> = [];

    for (const idx of comp) {
      const t = tiles[idx];
      if (!t) continue;
      compGen += t.generatedEnergy;
      if (t.structureType === StructureType.Waterwheel && t.generatedEnergy >= 400) {
        hasWaterwheelGen = true;
      }
      if (t.structureType === StructureType.SkyBridge) {
        hasSkyBridge = true;
      }
      const dem = getConsumerDemand(grid, tiles, idx);
      if (dem > 0) {
        compDemand += dem;
        consumers.push({ idx, demand: dem });
      }
    }

    totalDemandGlobal += compDemand;

    if (compDemand === 0) {
      unallocatedSurplusGlobal += compGen;
      continue;
    }

    if (hasSkyBridge && compGen > 0) {
      state.skyBridgeCarriedFlow = true;
    }

    if (compGen >= compDemand) {
      for (const c of consumers) {
        const t = tiles[c.idx];
        if (!t) continue;
        t.allocatedEnergy = c.demand;
        totalAllocatedGlobal += c.demand;
        if (
          hasWaterwheelGen &&
          (t.structureType === StructureType.Settlement ||
            t.structureType === StructureType.AncientMonolith)
        ) {
          state.waterwheelPoweredSettlementOrMonolith = true;
        }
      }
      unallocatedSurplusGlobal += compGen - compDemand;
    } else {
      let distributed = 0;
      for (const c of consumers) {
        const t = tiles[c.idx];
        if (!t) continue;
        const share = mulDiv(c.demand, compGen, compDemand);
        t.allocatedEnergy = share;
        distributed += share;
      }
      let rem = compGen - distributed;
      for (const c of consumers) {
        if (rem <= 0) break;
        const t = tiles[c.idx];
        if (!t) continue;
        if (t.allocatedEnergy < c.demand) {
          t.allocatedEnergy += 1;
          distributed += 1;
          rem -= 1;
        }
      }
      totalAllocatedGlobal += distributed;
      unallocatedSurplusGlobal += compGen - distributed;
    }
  }

  state.energyLedgers.push({
    tick: state.tick,
    totalGenerated: totalGeneratedGlobal,
    totalDemand: totalDemandGlobal,
    totalAllocated: totalAllocatedGlobal,
    unallocatedSurplus: unallocatedSurplusGlobal,
  });
}

// ---------------------------------------------------------------------------
// Phase 5: TerrainSystem
// ---------------------------------------------------------------------------
export function executeTerrain(state: SimulationState, _puzzle: PuzzleDefinition): void {
  const grid = new HexGrid(state.radius);
  const tiles = state.tiles;
  const n = tiles.length;

  for (let i = 0; i < n; i++) {
    const t = tiles[i];
    if (!t || t.biome === BiomeType.Void) continue;

    // Thaw permafrost
    if (t.biome === BiomeType.Permafrost && t.temperature >= 10) {
      const before = t.biome;
      t.biome = BiomeType.AridSoil;
      recordCausal(state, 'Terrain', 'PERMAFROST_THAWED', i, i, 0, before, t.biome, 'TEMPERATURE_ABOVE_FREEZING');
    }

    // Soil fertility evolution
    if (t.moisture >= 350 && t.fire === 0 && t.blight === 0) {
      t.fertility = clampInt(t.fertility + 60, 0, 1000);
    } else if (t.moisture < 100 && t.temperature >= 320) {
      t.fertility = clampInt(t.fertility - 20, 0, 1000);
    }

    // Explicit biome transitions (never numeric range comparisons!)
    if (
      t.biome === BiomeType.AridSoil &&
      t.moisture >= 400 &&
      t.fertility >= 300 &&
      t.fire === 0 &&
      t.blight === 0
    ) {
      t.biome = BiomeType.FertileSoil;
      recordCausal(state, 'Terrain', 'BIOME_UPGRADED', i, i, 0, BiomeType.AridSoil, BiomeType.FertileSoil, 'MOIST_FERTILE');
    } else if (
      t.biome === BiomeType.FertileSoil &&
      t.moisture >= 450 &&
      t.fertility >= 450 &&
      t.fire === 0 &&
      t.blight === 0
    ) {
      t.biome = BiomeType.LushMeadow;
      recordCausal(state, 'Terrain', 'BIOME_UPGRADED', i, i, 0, BiomeType.FertileSoil, BiomeType.LushMeadow, 'VEGETATION_RECOVERED');
    } else if (t.biome === BiomeType.LushMeadow && t.moisture < 80 && t.temperature >= 320) {
      t.biome = BiomeType.AridSoil;
      recordCausal(state, 'Terrain', 'BIOME_DEGRADED', i, i, 0, BiomeType.LushMeadow, BiomeType.AridSoil, 'EXTREME_ARIDITY');
    } else if (t.biome === BiomeType.Scorched && t.moisture >= 450 && t.fire === 0) {
      t.biome = BiomeType.AridSoil;
      recordCausal(state, 'Terrain', 'SCORCHED_RECOVERED', i, i, 0, BiomeType.Scorched, BiomeType.AridSoil, 'MOISTURE_RECOVERY');
    }

    // Geothermal Mist synergy
    if (isThermalSpireActive(grid, tiles, i)) {
      let adjWater = false;
      for (const d of HEX_DIRECTIONS) {
        const nIdx = grid.getNeighborIndex(i, d);
        if (nIdx >= 0 && (tiles[nIdx]?.water ?? 0) >= 350) {
          adjWater = true;
          break;
        }
      }
      if (adjWater) {
        addUniqueSynergy(state, 'GEOTHERMAL_MIST');
        for (const d of HEX_DIRECTIONS) {
          const nIdx = grid.getNeighborIndex(i, d);
          const nt = nIdx >= 0 ? tiles[nIdx] : undefined;
          if (nt && nt.biome !== BiomeType.Void) {
            nt.moisture = clampInt(nt.moisture + 200, 0, 1000);
          }
        }
      }
    }
  }
}

// ---------------------------------------------------------------------------
// Phase 6: EcologySystem (Snapshot Wildfire/Blight + SeedShrine)
// ---------------------------------------------------------------------------
export function executeEcology(state: SimulationState, _puzzle: PuzzleDefinition): void {
  const grid = new HexGrid(state.radius);
  const tiles = state.tiles;
  const n = tiles.length;

  // 6A. SeedShrine growth & powered blight purge
  for (let i = 0; i < n; i++) {
    const t = tiles[i];
    if (!t || t.structureType !== StructureType.SeedShrine || t.structureIntact !== 1) continue;
    if (t.moisture < 350) continue;

    const affected = [i, ...grid.getNeighbors(i)];
    for (const idx of affected) {
      const target = tiles[idx];
      if (!target || target.biome === BiomeType.Void || target.fire > 0) continue;
      if (t.allocatedEnergy >= 150 && target.blight > 0) {
        target.blight = clampInt(target.blight - 400, 0, 1000);
      }
      if (target.blight === 0) {
        if (target.biome === BiomeType.AridSoil) {
          target.biome = BiomeType.FertileSoil;
        } else if (target.biome === BiomeType.FertileSoil) {
          target.biome = BiomeType.LushMeadow;
        } else if (target.biome === BiomeType.LushMeadow) {
          target.biome = BiomeType.Forest;
          recordCausal(state, 'Ecology', 'FOREST_DEVELOPED', i, idx, t.structureId, BiomeType.LushMeadow, BiomeType.Forest, 'SEED_SHRINE');
        }
      }
    }
  }

  // 6B. Water/Moisture fire suppression BEFORE spread
  for (let i = 0; i < n; i++) {
    const t = tiles[i];
    if (!t || t.fire <= 0) continue;
    if (t.water >= 250 || t.moisture >= 550) {
      const before = t.fire;
      t.fire = clampInt(t.fire - 500, 0, 1000);
      if (before > 0 && t.fire === 0) {
        state.fireQuenchedByWater = true;
        recordCausal(state, 'Ecology', 'FIRE_QUENCHED', i, i, 0, before, 0, 'WATER_SUPPRESSION');
      }
    }
  }

  // 6C. Snapshot-based Wildfire spread (prevents same-tick infinite chain)
  const prevFire = new Int32Array(n);
  const deltaFire = new Int32Array(n);
  for (let i = 0; i < n; i++) {
    prevFire[i] = tiles[i]?.fire ?? 0;
  }

  for (let i = 0; i < n; i++) {
    const pf = prevFire[i] ?? 0;
    const t = tiles[i];
    if (!t || pf < 200) continue;

    for (const dir of HEX_DIRECTIONS) {
      const nIdx = grid.getNeighborIndex(i, dir);
      if (nIdx < 0) continue;
      const nt = tiles[nIdx];
      if (!nt || nt.biome === BiomeType.Void) continue;
      if (nt.structureType === StructureType.StoneBarrier && nt.structureIntact === 1) continue;
      if (!FLAMMABLE_BIOMES.has(nt.biome) || nt.moisture >= 350) continue;

      let spread = 250;
      if (dir === state.environment.windDirection) {
        spread += divTrunc(state.environment.windSpeed, 4);
      }
      if (nt.elevation > t.elevation) {
        spread += 150;
      }
      deltaFire[nIdx] = (deltaFire[nIdx] ?? 0) + spread;
    }
  }

  for (let i = 0; i < n; i++) {
    const t = tiles[i];
    if (!t || t.biome === BiomeType.Void) continue;
    const df = deltaFire[i] ?? 0;
    if (df > 0) {
      t.fire = clampInt(t.fire + df, 0, 1000);
      state.tileEverBurned[i] = true;
      state.anyHazardBreach = true;
    }
    if (t.fire >= 600) {
      t.biome = BiomeType.Scorched;
      if (t.structureOwnership === StructureOwnership.PlayerOwned) {
        t.structureIntact = 0;
      }
      t.fire = clampInt(t.fire - 250, 0, 1000);
    }
  }

  // 6D. Snapshot-based Invasive Blight spread
  const prevBlight = new Int32Array(n);
  const deltaBlight = new Int32Array(n);
  for (let i = 0; i < n; i++) {
    prevBlight[i] = tiles[i]?.blight ?? 0;
  }

  for (let i = 0; i < n; i++) {
    if ((prevBlight[i] ?? 0) < 300) continue;
    for (const dir of HEX_DIRECTIONS) {
      const nIdx = grid.getNeighborIndex(i, dir);
      if (nIdx < 0) continue;
      const nt = tiles[nIdx];
      if (!nt || nt.biome === BiomeType.Void) continue;
      if (nt.structureType === StructureType.StoneBarrier && nt.structureIntact === 1) continue;
      if (!FLAMMABLE_BIOMES.has(nt.biome)) continue;
      deltaBlight[nIdx] = (deltaBlight[nIdx] ?? 0) + 200;
    }
  }

  for (let i = 0; i < n; i++) {
    const t = tiles[i];
    if (!t || t.biome === BiomeType.Void) continue;
    const db = deltaBlight[i] ?? 0;
    if (db > 0) {
      t.blight = clampInt(t.blight + db, 0, 1000);
      state.tileEverBlighted[i] = true;
      state.anyHazardBreach = true;
    }
  }
}

// ---------------------------------------------------------------------------
// Phase 7: BiodiversitySystem
// ---------------------------------------------------------------------------
export function executeBiodiversity(state: SimulationState, _puzzle: PuzzleDefinition): void {
  const grid = new HexGrid(state.radius);
  const tiles = state.tiles;
  const n = tiles.length;

  for (let i = 0; i < n; i++) {
    const t = tiles[i];
    if (!t || t.biome === BiomeType.Void) {
      if (t) t.biodiversity = 0;
      continue;
    }
    if (t.fire > 0 || t.blight > 300 || t.temperature < -50) {
      t.biodiversity = 0;
      continue;
    }
    let base = 0;
    if (t.biome === BiomeType.LushMeadow) base = 400;
    else if (t.biome === BiomeType.Forest) base = 700;
    else if (t.biome === BiomeType.Wetland) base = 600;
    if (t.structureType === StructureType.WildlifeHabitat && t.structureIntact === 1) {
      base = Math.max(base, 500);
    }
    t.biodiversity = base;
  }

  const comps = grid.getConnectedComponents((idx) => {
    const t = tiles[idx];
    if (!t) return false;
    if (t.fire > 0 || t.blight > 300) return false;
    return (
      LUSH_BIOMES.has(t.biome) ||
      (t.structureType === StructureType.WildlifeHabitat && t.structureIntact === 1) ||
      (t.structureType === StructureType.SkyBridge && t.structureIntact === 1)
    );
  });

  for (const comp of comps) {
    let greenCount = 0;
    let habitatCount = 0;
    for (const idx of comp) {
      const t = tiles[idx];
      if (!t || t.biome === BiomeType.Void) continue;
      greenCount++;
      if (t.structureType === StructureType.WildlifeHabitat && t.structureIntact === 1) {
        habitatCount++;
      }
    }

    const corridorBonus = (greenCount >= 4 ? 150 : 0) + (habitatCount >= 2 ? 200 : 0);
    if (habitatCount >= 2) {
      addUniqueSynergy(state, 'WILDLIFE_CORRIDOR');
    }
    if (corridorBonus > 0) {
      for (const idx of comp) {
        const t = tiles[idx];
        if (!t || t.biome === BiomeType.Void) continue;
        t.biodiversity = clampInt(t.biodiversity + corridorBonus, 0, 1000);
      }
    }
  }
}

// ---------------------------------------------------------------------------
// Phase 8: ResourceSystem (Islet Connectivity Graph)
// ---------------------------------------------------------------------------
export function executeResources(state: SimulationState, _puzzle: PuzzleDefinition): void {
  const grid = new HexGrid(state.radius);
  const tiles = state.tiles;

  const comps = grid.getConnectedComponents(
    (idx) => {
      const t = tiles[idx];
      if (!t) return false;
      return (
        t.biome !== BiomeType.Void ||
        (t.structureType === StructureType.SkyBridge && t.structureIntact === 1)
      );
    },
    (fromIdx, toIdx, dir) => {
      const fromT = tiles[fromIdx];
      const toT = tiles[toIdx];
      if (!fromT || !toT) return false;
      if (fromT.structureType === StructureType.SkyBridge && isHexDirection(fromT.structureRotation)) {
        if (dir !== fromT.structureRotation && dir !== oppositeDirection(fromT.structureRotation)) {
          return false;
        }
      }
      if (toT.structureType === StructureType.SkyBridge && isHexDirection(toT.structureRotation)) {
        const opp = oppositeDirection(dir);
        if (opp !== toT.structureRotation && opp !== oppositeDirection(toT.structureRotation)) {
          return false;
        }
      }
      return true;
    }
  );

  // Count components that contain at least one non-Void active tile
  let activeIsletComponents = 0;
  for (const comp of comps) {
    if (comp.some((idx) => tiles[idx]?.biome !== BiomeType.Void)) {
      activeIsletComponents++;
    }
  }
  state.connectedIsletCount = activeIsletComponents;
  state.allActiveIsletsConnected = activeIsletComponents <= 1;
}

// ---------------------------------------------------------------------------
// Phase 9: SettlementSystem (Settlements & Monoliths)
// ---------------------------------------------------------------------------
export function executeSettlements(state: SimulationState, _puzzle: PuzzleDefinition): void {
  const tiles = state.tiles;
  for (let i = 0; i < tiles.length; i++) {
    const t = tiles[i];
    if (!t) continue;

    if (t.structureType === StructureType.Settlement) {
      if (state.tileEverCollapsed[i]) {
        t.stability = 0;
        continue;
      }
      const waterOk = t.water >= 200 || t.moisture >= 300;
      const energyOk = t.allocatedEnergy >= 200;
      const hazardFree = t.fire === 0 && t.blight < 300 && t.water <= 1400;
      const before = t.stability;

      if (waterOk && energyOk && hazardFree) {
        t.stability = clampInt(t.stability + 120, 0, 1000);
      } else {
        let penalty = 0;
        if (!waterOk) penalty += 120;
        if (!energyOk) penalty += 120;
        if (t.fire > 0) penalty += 250;
        if (t.water > 1400 || t.blight >= 300) penalty += 150;
        t.stability = clampInt(t.stability - penalty, 0, 1000);
      }

      if (t.stability === 0) {
        state.tileEverCollapsed[i] = true;
        state.anySettlementCollapsed = true;
        recordCausal(state, 'Settlements', 'SETTLEMENT_COLLAPSED', i, i, t.structureId, before, 0, 'STABILITY_ZERO');
      }
    } else if (t.structureType === StructureType.AncientMonolith) {
      if (t.water >= 300 && t.allocatedEnergy >= 400 && t.structureIntact === 1 && t.fire === 0) {
        t.monolithStreak += 1;
        const prevMax = state.maxMonolithStreak[i] ?? 0;
        if (t.monolithStreak > prevMax) {
          state.maxMonolithStreak[i] = t.monolithStreak;
        }
        recordCausal(
          state,
          'Settlements',
          'MONOLITH_CHARGED',
          i,
          i,
          t.structureId,
          t.monolithStreak - 1,
          t.monolithStreak,
          'WATER_AND_ENERGY_MET'
        );
      } else {
        t.monolithStreak = 0;
      }
    }
  }
}

// ---------------------------------------------------------------------------
// Phase 10: SynergyScoringSystem & Objective Evaluation
// ---------------------------------------------------------------------------
export function executeSynergyDetection(state: SimulationState, _puzzle: PuzzleDefinition): void {
  const grid = new HexGrid(state.radius);
  const tiles = state.tiles;

  if (state.waterwheelPoweredSettlementOrMonolith) {
    addUniqueSynergy(state, 'HYDRO_ELECTRIC_CASCADE');
  }
  if (state.fireQuenchedByWater) {
    addUniqueSynergy(state, 'LIVING_FIREBREAK');
  }
  if (state.skyBridgeCarriedFlow && state.allActiveIsletsConnected) {
    addUniqueSynergy(state, 'SKYLINE_CONDUIT');
  }
  if (state.environment.baseTemperature >= 300) {
    for (let i = 0; i < tiles.length; i++) {
      const t = tiles[i];
      if (!t || t.biome !== BiomeType.Forest) continue;
      if (
        hasAdjacentStructure(grid, tiles, i, StructureType.Settlement, true) ||
        hasAdjacentStructure(grid, tiles, i, StructureType.Aqueduct, true)
      ) {
        addUniqueSynergy(state, 'COOLING_CANOPY');
        break;
      }
    }
  }
}

export function evaluateObjectives(
  state: SimulationState,
  puzzle: PuzzleDefinition
): ObjectiveEvaluationResult[] {
  const results: ObjectiveEvaluationResult[] = [];
  const tiles = state.tiles;

  for (const obj of puzzle.objectives) {
    switch (obj.objectiveType) {
      case ObjectiveType.SettlementStability: {
        const t = tiles[obj.targetTileIndex];
        const collapsed = state.tileEverCollapsed[obj.targetTileIndex] === true;
        const current = t ? t.stability : 0;
        const passed = !collapsed && current >= obj.threshold;
        results.push({
          id: obj.id,
          objectiveType: obj.objectiveType,
          targetTileIndex: obj.targetTileIndex,
          currentValue: current,
          targetValue: obj.threshold,
          passed,
          failureReason: passed
            ? ''
            : collapsed
              ? 'SETTLEMENT_COLLAPSED_PERMANENTLY'
              : 'SETTLEMENT_STABILITY_BELOW_THRESHOLD',
        });
        break;
      }
      case ObjectiveType.LushTileCount: {
        let count = 0;
        for (const t of tiles) {
          if (LUSH_BIOMES.has(t.biome)) count++;
        }
        const passed = count >= obj.threshold;
        results.push({
          id: obj.id,
          objectiveType: obj.objectiveType,
          targetTileIndex: obj.targetTileIndex,
          currentValue: count,
          targetValue: obj.threshold,
          passed,
          failureReason: passed ? '' : 'INSUFFICIENT_LUSH_TILES',
        });
        break;
      }
      case ObjectiveType.ZeroActiveFire: {
        let burning = 0;
        for (const t of tiles) {
          if (t.fire > 0) burning++;
        }
        const passed = burning <= obj.threshold;
        results.push({
          id: obj.id,
          objectiveType: obj.objectiveType,
          targetTileIndex: obj.targetTileIndex,
          currentValue: burning,
          targetValue: obj.threshold,
          passed,
          failureReason: passed ? '' : 'ACTIVE_WILDFIRE_REMAINING',
        });
        break;
      }
      case ObjectiveType.TileNeverBurned: {
        const burned = state.tileEverBurned[obj.targetTileIndex] === true;
        const passed = !burned;
        results.push({
          id: obj.id,
          objectiveType: obj.objectiveType,
          targetTileIndex: obj.targetTileIndex,
          currentValue: burned ? 1 : 0,
          targetValue: 0,
          passed,
          failureReason: passed ? '' : 'PROTECTED_TILE_BURNED',
        });
        break;
      }
      case ObjectiveType.MonolithStreak: {
        const streak = state.maxMonolithStreak[obj.targetTileIndex] ?? 0;
        const passed = streak >= obj.threshold;
        results.push({
          id: obj.id,
          objectiveType: obj.objectiveType,
          targetTileIndex: obj.targetTileIndex,
          currentValue: streak,
          targetValue: obj.threshold,
          passed,
          failureReason: passed ? '' : 'MONOLITH_STREAK_NOT_MET',
        });
        break;
      }
      case ObjectiveType.AllIsletsConnected: {
        const passed = state.allActiveIsletsConnected;
        results.push({
          id: obj.id,
          objectiveType: obj.objectiveType,
          targetTileIndex: obj.targetTileIndex,
          currentValue: state.connectedIsletCount,
          targetValue: 1,
          passed,
          failureReason: passed ? '' : 'ISLETS_DISCONNECTED',
        });
        break;
      }
      default:
        results.push({
          id: obj.id,
          objectiveType: obj.objectiveType,
          targetTileIndex: obj.targetTileIndex,
          currentValue: 0,
          targetValue: obj.threshold,
          passed: false,
          failureReason: 'UNSUPPORTED_OBJECTIVE_TYPE',
        });
        break;
    }
  }

  return results;
}

export function computeBoundedScore(
  state: SimulationState,
  victory: boolean
): { scoreBreakdown: ScoreBreakdown; totalScore: number; crowns: number } {
  if (!victory || !state.isCompleteEngine) {
    return {
      scoreBreakdown: {
        baseVictory: 0,
        efficiency: 0,
        biodiversity: 0,
        vegetation: 0,
        infrastructure: 0,
        synergy: 0,
      },
      totalScore: 0,
      crowns: 0,
    };
  }

  const baseVictory = 4000;
  const efficiency =
    state.maxAP === 0 ? 2500 : clampInt(mulDiv(state.remainingAP, 2500, state.maxAP), 0, 2500);

  let activeTiles = 0;
  let sumBio = 0;
  let lushCount = 0;
  let totalStructs = 0;
  let intactStructs = 0;

  for (const t of state.tiles) {
    if (t.biome !== BiomeType.Void) {
      activeTiles++;
      sumBio += t.biodiversity;
      if (LUSH_BIOMES.has(t.biome)) lushCount++;
    }
    if (t.structureId !== 0) {
      totalStructs++;
      if (t.structureIntact === 1) intactStructs++;
    }
  }

  const biodiversity =
    activeTiles === 0 ? 0 : clampInt(mulDiv(sumBio, 1000, activeTiles * 1000), 0, 1000);
  const vegetation = activeTiles === 0 ? 0 : clampInt(mulDiv(lushCount, 750, activeTiles), 0, 750);
  const infrastructure =
    totalStructs === 0 ? 750 : clampInt(mulDiv(intactStructs, 750, totalStructs), 0, 750);
  const synergy = clampInt(state.synergies.length * 250, 0, 1000);

  const totalScore = clampInt(
    baseVictory + efficiency + biodiversity + vegetation + infrastructure + synergy,
    0,
    10000
  );
  const crowns = totalScore >= 8500 ? 3 : totalScore >= 6800 ? 2 : totalScore >= 4000 ? 1 : 0;

  return {
    scoreBreakdown: {
      baseVictory,
      efficiency,
      biodiversity,
      vegetation,
      infrastructure,
      synergy,
    },
    totalScore,
    crowns,
  };
}

export function createCompletePhase03Pipeline(): readonly SimulationPhase[] {
  return [
    { id: 'EnvironmentalEvents', isImplemented: true, execute: executeEnvironmentalEvents },
    { id: 'Climate', isImplemented: true, execute: executeClimate },
    { id: 'Hydrology', isImplemented: true, execute: executeHydrology },
    { id: 'Energy', isImplemented: true, execute: executeEnergy },
    { id: 'Terrain', isImplemented: true, execute: executeTerrain },
    { id: 'Ecology', isImplemented: true, execute: executeEcology },
    { id: 'Biodiversity', isImplemented: true, execute: executeBiodiversity },
    { id: 'Resources', isImplemented: true, execute: executeResources },
    { id: 'Settlements', isImplemented: true, execute: executeSettlements },
    { id: 'DiscoveryAndScoring', isImplemented: true, execute: executeSynergyDetection },
  ];
}
