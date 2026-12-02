import { reconstructPlanningState } from './actionEngine.ts';
import { validateSimulationInvariants } from './invariantValidator.ts';
import { hashFinalResult, hashPlanningState, hashSimulationState } from './stateHasher.ts';
import {
  computeBoundedScore,
  createCompletePhase03Pipeline,
  evaluateObjectives,
} from './systems/environmentalSystems.ts';
import {
  CURRENT_HASH_VERSION,
  CURRENT_SCHEMA_VERSION,
  type ActionValidationResult,
  type PlanningState,
  type PuzzleDefinition,
  type SimulationPhase,
  type SimulationPhaseId,
  type SimulationResult,
  type SimulationRunOptions,
  type SimulationState,
  type TickSnapshot,
} from './types.ts';

export const SIMULATION_PHASE_ORDER: readonly SimulationPhaseId[] = [
  'EnvironmentalEvents',
  'Climate',
  'Hydrology',
  'Energy',
  'Terrain',
  'Ecology',
  'Biodiversity',
  'Resources',
  'Settlements',
  'DiscoveryAndScoring',
];

function createPlaceholderPhase(id: SimulationPhaseId): SimulationPhase {
  return {
    id,
    isImplemented: false,
    execute(): void {
      // Phase 02 placeholder retained for foundational regression fixtures.
    },
  };
}

export function createDefaultPhase02Pipeline(): readonly SimulationPhase[] {
  return SIMULATION_PHASE_ORDER.map(createPlaceholderPhase);
}

export function beginSimulationFromPlanning(
  puzzle: PuzzleDefinition,
  planning: PlanningState,
  isCompleteEngine: boolean,
  options?: SimulationRunOptions
): SimulationState {
  const e = puzzle.initialEnvironment;
  const cellCount = planning.tiles.length;
  return {
    schemaVersion: CURRENT_SCHEMA_VERSION,
    rulesVersion: planning.rulesVersion,
    puzzleId: planning.puzzleId,
    puzzleDigest: planning.puzzleDigest,
    radius: planning.radius,
    maxAP: planning.maxAP,
    tick: 0,
    remainingAP: planning.remainingAP,
    nextEntityId: planning.nextEntityId,
    inventory: new Map(planning.inventory),
    environment: {
      tick: 0,
      baseTemperature: e.baseTemperature,
      windDirection: e.windDirection,
      windSpeed: e.windSpeed,
      sunlight: e.sunlight,
      precipitation: e.precipitation,
      evaporationRate: e.evaporationRate,
      ashDensity: e.ashDensity,
      rngState: puzzle.seed >>> 0,
    },
    anySettlementCollapsed: false,
    anyHazardBreach: false,
    isCompleteEngine,
    synergies: [],
    tiles: planning.tiles.map((t) => ({ ...t })),
    activeModifiers: {
      tempDelta: 0,
      evapDelta: 0,
      precipDelta: 0,
      springBoost: 0,
      sunDelta: 0,
      ashDelta: 0,
      windDirectionOverride: -1,
      windSpeedOverride: -1,
      energyPenaltyPermille: 0,
      springReductionPermille: 0,
    },
    tileEverBurned: planning.tiles.map((t) => t.fire > 0),
    tileEverBlighted: planning.tiles.map((t) => t.blight > 0),
    tileEverCollapsed: new Array<boolean>(cellCount).fill(false),
    maxMonolithStreak: new Array<number>(cellCount).fill(0),
    connectedIsletCount: 1,
    allActiveIsletsConnected: true,
    skyBridgeCarriedFlow: false,
    waterwheelPoweredSettlementOrMonolith: false,
    fireQuenchedByWater: false,
    waterLedgers: [],
    energyLedgers: [],
    objectiveResults: [],
    causalEvents: [],
    captureTelemetry: options?.captureTelemetry === true,
    maxTelemetryEvents: options?.maxTelemetryEvents ?? 512,
    nextCausalEventId: 1,
  };
}

function captureTickSnapshot(state: SimulationState, stateHash: string): TickSnapshot {
  return {
    tick: state.tick,
    stateHash,
    environment: { ...state.environment },
    anySettlementCollapsed: state.anySettlementCollapsed,
    anyHazardBreach: state.anyHazardBreach,
    tiles: state.tiles.map((t) => ({ ...t })),
  };
}

export type SimulationRunOutcome =
  | { readonly ok: true; readonly result: SimulationResult }
  | { readonly ok: false; readonly validation: ActionValidationResult };

/**
 * Orchestrates deterministic action replay + 10-phase tick progression.
 * Defaults to the complete Phase 03 environmental pipeline (isCompleteEngine = true).
 * Incomplete pipelines fail closed (victory = false, totalScore = 0).
 */
export class SimulationEngine {
  private readonly phases: readonly SimulationPhase[];
  public readonly isCompleteEngine: boolean;

  constructor(phases: readonly SimulationPhase[] = createCompletePhase03Pipeline()) {
    if (phases.length !== SIMULATION_PHASE_ORDER.length) {
      throw new Error(
        `SimulationEngine requires exactly ${SIMULATION_PHASE_ORDER.length} ordered phases`
      );
    }
    for (let i = 0; i < SIMULATION_PHASE_ORDER.length; i++) {
      if (phases[i]?.id !== SIMULATION_PHASE_ORDER[i]) {
        throw new Error(
          `Phase mismatch at index ${i}: expected ${SIMULATION_PHASE_ORDER[i]}, got ${phases[i]?.id}`
        );
      }
    }
    this.phases = phases;
    this.isCompleteEngine = phases.every((p) => p.isImplemented);
  }

  public run(
    puzzle: PuzzleDefinition,
    rawActions: readonly unknown[],
    options?: SimulationRunOptions
  ): SimulationRunOutcome {
    const captureHashes = options?.captureHashes !== false;
    const captureSnapshots = options?.captureSnapshots !== false;

    const replay = reconstructPlanningState(puzzle, rawActions);
    if (!replay.validation.valid) {
      return { ok: false, validation: replay.validation };
    }

    const planningStateHash = captureHashes ? hashPlanningState(replay.state) : '';
    const state = beginSimulationFromPlanning(puzzle, replay.state, this.isCompleteEngine, options);

    const tickHashes: string[] = [];
    const snapshots: TickSnapshot[] = [];

    for (let tick = 1; tick <= puzzle.totalTicks; tick++) {
      state.tick = tick;
      state.environment.tick = tick;

      for (const phase of this.phases) {
        phase.execute(state, puzzle);
      }

      const violations = validateSimulationInvariants(state);
      if (violations.length > 0) {
        const first = violations[0];
        throw new Error(
          `Simulation invariant violated at tick ${tick}: ${first?.code} (${first?.message})`
        );
      }

      const tickHash = captureHashes ? hashSimulationState(state) : '';
      if (captureHashes) {
        tickHashes.push(tickHash);
      }
      if (captureSnapshots) {
        snapshots.push(captureTickSnapshot(state, tickHash));
      }
    }

    const finalStateHash = captureHashes
      ? (tickHashes[tickHashes.length - 1] ?? hashSimulationState(state))
      : '';

    const objectiveResults = this.isCompleteEngine ? evaluateObjectives(state, puzzle) : [];
    state.objectiveResults = objectiveResults;

    const victory =
      this.isCompleteEngine &&
      objectiveResults.length > 0 &&
      objectiveResults.every((o) => o.passed);

    const { scoreBreakdown, totalScore, crowns } = computeBoundedScore(state, victory);

    const finalResultHash = captureHashes
      ? hashFinalResult({
          rulesVersion: state.rulesVersion,
          puzzleId: state.puzzleId,
          puzzleDigest: state.puzzleDigest,
          isCompleteEngine: this.isCompleteEngine,
          victory,
          crowns,
          totalScore,
          scoreBreakdown,
          finalStateHash,
        })
      : '';

    return {
      ok: true,
      result: {
        schemaVersion: CURRENT_SCHEMA_VERSION,
        hashVersion: CURRENT_HASH_VERSION,
        rulesVersion: state.rulesVersion,
        puzzleId: state.puzzleId,
        puzzleDigest: state.puzzleDigest,
        isCompleteEngine: this.isCompleteEngine,
        victory,
        crowns,
        totalScore,
        scoreBreakdown,
        planningStateHash,
        finalStateHash,
        finalResultHash,
        tickHashes,
        snapshots,
        waterLedgers: state.waterLedgers,
        energyLedgers: state.energyLedgers,
        objectiveResults,
        causalEvents: state.causalEvents,
        finalState: state,
      },
    };
  }
}
