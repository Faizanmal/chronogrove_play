import { compareHexCoordsCanonical } from './hexGrid.ts';
import type {
  InventoryEntry,
  PlanningState,
  PuzzleDefinition,
  ScoreBreakdown,
  SimulationState,
  TileState,
} from './types.ts';

const SAFE_IDENTIFIER_REGEX = /^[A-Za-z0-9._-]{1,64}$/;

export function isValidIdentifier(value: string): boolean {
  return SAFE_IDENTIFIER_REGEX.test(value);
}

export function assertValidIdentifier(value: string, label: string): string {
  if (!isValidIdentifier(value)) {
    throw new Error(`Invalid canonical identifier for ${label}: "${value}"`);
  }
  return value;
}

function compareAscii(a: string, b: string): number {
  if (a < b) return -1;
  if (a > b) return 1;
  return 0;
}

function serializeInventoryList(entries: readonly InventoryEntry[]): string {
  const sorted = [...entries].sort((a, b) => a.structureType - b.structureType);
  return sorted.map((e) => `${e.structureType}:${e.count}`).join(';');
}

function serializeInventoryMap(inv: ReadonlyMap<number, number>): string {
  const keys = Array.from(inv.keys()).sort((a, b) => a - b);
  return keys.map((k) => `${k}:${inv.get(k) ?? 0}`).join(';');
}

function serializeTileState(t: TileState): string {
  return [
    t.index,
    t.q,
    t.r,
    t.elevation,
    t.biome,
    t.structureId,
    t.structureType,
    t.structureOwnership,
    t.structureRotation,
    t.structureIntact,
    t.paidApCost,
    t.water,
    t.moisture,
    t.generatedEnergy,
    t.allocatedEnergy,
    t.previousTickEnergy,
    t.fertility,
    t.temperature,
    t.fire,
    t.blight,
    t.biodiversity,
    t.storedWater,
    t.stability,
    t.monolithStreak,
  ].join(',');
}

export function serializePuzzleDefinition(puzzle: PuzzleDefinition): string {
  assertValidIdentifier(puzzle.rulesVersion, 'rulesVersion');
  assertValidIdentifier(puzzle.puzzleId, 'puzzleId');

  const e = puzzle.initialEnvironment;
  const envStr = [
    e.baseTemperature,
    e.windDirection,
    e.windSpeed,
    e.sunlight,
    e.precipitation,
    e.evaporationRate,
    e.ashDensity,
  ].join(',');

  const invStr = serializeInventoryList(puzzle.inventory);

  const sortedTiles = [...puzzle.tiles].sort(compareHexCoordsCanonical);
  const tilesStr = sortedTiles
    .map((t) =>
      [
        t.q,
        t.r,
        t.elevation,
        t.biome,
        t.structureType,
        t.structureOwnership,
        t.structureRotation,
        t.water,
        t.moisture,
        t.fertility,
        t.temperature,
        t.fire,
        t.blight,
        t.biodiversity,
        t.storedWater,
        t.stability,
      ].join(',')
    )
    .join(';');

  const sortedEvents = [...puzzle.events].sort((a, b) => {
    if (a.tick !== b.tick) return a.tick - b.tick;
    return compareAscii(a.id, b.id);
  });
  const eventsStr = sortedEvents
    .map((ev) => {
      assertValidIdentifier(ev.id, 'event.id');
      const effDur = ev.duration !== undefined && ev.duration > 0 ? ev.duration : 2;
      const durSuffix = effDur !== 2 ? `,${effDur}` : '';
      return `${ev.id},${ev.tick},${ev.eventType},${ev.tileIndex},${ev.paramA},${ev.paramB}${durSuffix}`;
    })
    .join(';');

  const sortedObjectives = [...puzzle.objectives].sort((a, b) => compareAscii(a.id, b.id));
  const objectivesStr = sortedObjectives
    .map((obj) => {
      assertValidIdentifier(obj.id, 'objective.id');
      return `${obj.id},${obj.objectiveType},${obj.targetTileIndex},${obj.threshold}`;
    })
    .join(';');

  return [
    'CG_PUZZLE_V1',
    puzzle.rulesVersion,
    puzzle.puzzleId,
    puzzle.radius,
    puzzle.totalTicks,
    puzzle.maxAP,
    puzzle.seed >>> 0,
    envStr,
    invStr,
    tilesStr,
    eventsStr,
    objectivesStr,
  ].join('|');
}

export function serializePlanningState(state: PlanningState): string {
  const invStr = serializeInventoryMap(state.inventory);
  const tilesStr = state.tiles.map(serializeTileState).join(';');
  return [
    'CG_PLAN_V1',
    state.rulesVersion,
    state.puzzleId,
    state.puzzleDigest,
    state.remainingAP,
    state.nextEntityId,
    invStr,
    state.appliedActionCount,
    tilesStr,
  ].join('|');
}

export function serializeSimulationState(state: SimulationState): string {
  const invStr = serializeInventoryMap(state.inventory);
  const env = state.environment;
  const envStr = [
    env.baseTemperature,
    env.windDirection,
    env.windSpeed,
    env.sunlight,
    env.precipitation,
    env.evaporationRate,
    env.ashDensity,
    env.rngState >>> 0,
  ].join(',');

  const flagsStr = [
    state.anySettlementCollapsed ? 1 : 0,
    state.anyHazardBreach ? 1 : 0,
    state.isCompleteEngine ? 1 : 0,
  ].join(',');

  const synergiesStr = [...state.synergies]
    .map((s) => assertValidIdentifier(s, 'synergy'))
    .sort(compareAscii)
    .join(',');

  const tilesStr = state.tiles.map(serializeTileState).join(';');

  return [
    'CG_SIM_V1',
    state.rulesVersion,
    state.puzzleId,
    state.puzzleDigest,
    state.tick,
    state.remainingAP,
    state.nextEntityId,
    invStr,
    envStr,
    flagsStr,
    synergiesStr,
    tilesStr,
  ].join('|');
}

export function serializeFinalResult(params: {
  readonly rulesVersion: string;
  readonly puzzleId: string;
  readonly puzzleDigest: string;
  readonly isCompleteEngine: boolean;
  readonly victory: boolean;
  readonly crowns: number;
  readonly totalScore: number;
  readonly scoreBreakdown: ScoreBreakdown;
  readonly finalStateHash: string;
}): string {
  const sb = params.scoreBreakdown;
  const scoreStr = [
    sb.baseVictory,
    sb.efficiency,
    sb.biodiversity,
    sb.vegetation,
    sb.infrastructure,
    sb.synergy,
  ].join(',');

  return [
    'CG_RESULT_V1',
    params.rulesVersion,
    params.puzzleId,
    params.puzzleDigest,
    params.isCompleteEngine ? 1 : 0,
    params.victory ? 1 : 0,
    params.crowns,
    params.totalScore,
    scoreStr,
    params.finalStateHash,
  ].join('|');
}

export function serializeCausalEvents(
  events: readonly {
    readonly tick: number;
    readonly phase: string;
    readonly eventId: number;
    readonly eventType: string;
    readonly sourceTileIndex: number;
    readonly targetTileIndex: number;
    readonly sourceStructureId: number;
    readonly beforeValue: number;
    readonly afterValue: number;
    readonly reasonCode: string;
  }[]
): string {
  return (
    'CG_CAUSAL_V1|' +
    events
      .map((e) =>
        [
          e.tick,
          e.phase,
          e.eventId,
          e.eventType,
          e.sourceTileIndex,
          e.targetTileIndex,
          e.sourceStructureId,
          e.beforeValue,
          e.afterValue,
          e.reasonCode,
        ].join(',')
      )
      .join(';')
  );
}
