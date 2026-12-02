import { reconstructPlanningState } from './actionEngine.ts';
import { validateSimulationInvariants } from './invariantValidator.ts';
import { hashFinalResult, hashPlanningState, hashSimulationState } from './stateHasher.ts';
import {
  CURRENT_HASH_VERSION,
  CURRENT_SCHEMA_VERSION,
  type ActionValidationResult,
  type PlanningState,
  type PuzzleDefinition,
  type ScoreBreakdown,
  type SimulationPhase,
  type SimulationPhaseId,
  type SimulationResult,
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
      // Phase 02 foundational framework placeholder.
      // Full environmental subsystem logic is implemented in Phase 03.
    },
  };
}

export function createDefaultPhase02Pipeline(): readonly SimulationPhase[] {
  return SIMULATION_PHASE_ORDER.map(createPlaceholderPhase);
}

export function beginSimulationFromPlanning(
  puzzle: PuzzleDefinition,
  planning: PlanningState,
  isCompleteEngine: boolean
): SimulationState {
  const e = puzzle.initialEnvironment;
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
 * Explicitly prevents incomplete engines from producing victory or ranked scores.
 */
export class SimulationEngine {
  private readonly phases: readonly SimulationPhase[];
  public readonly isCompleteEngine: boolean;

  constructor(phases: readonly SimulationPhase[] = createDefaultPhase02Pipeline()) {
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

  public run(puzzle: PuzzleDefinition, rawActions: readonly unknown[]): SimulationRunOutcome {
    const replay = reconstructPlanningState(puzzle, rawActions);
    if (!replay.validation.valid) {
      return { ok: false, validation: replay.validation };
    }

    const planningStateHash = hashPlanningState(replay.state);
    const state = beginSimulationFromPlanning(puzzle, replay.state, this.isCompleteEngine);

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

      const tickHash = hashSimulationState(state);
      tickHashes.push(tickHash);
      snapshots.push(captureTickSnapshot(state, tickHash));
    }

    const finalStateHash = tickHashes[tickHashes.length - 1] ?? hashSimulationState(state);

    // Incomplete engine MUST NEVER grant victory or a ranked score.
    const zeroBreakdown: ScoreBreakdown = {
      baseVictory: 0,
      efficiency: 0,
      biodiversity: 0,
      vegetation: 0,
      infrastructure: 0,
      synergy: 0,
    };

    const victory = false;
    const crowns = 0;
    const totalScore = 0;

    const finalResultHash = hashFinalResult({
      rulesVersion: state.rulesVersion,
      puzzleId: state.puzzleId,
      puzzleDigest: state.puzzleDigest,
      isCompleteEngine: this.isCompleteEngine,
      victory,
      crowns,
      totalScore,
      scoreBreakdown: zeroBreakdown,
      finalStateHash,
    });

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
        scoreBreakdown: zeroBreakdown,
        planningStateHash,
        finalStateHash,
        finalResultHash,
        tickHashes,
        snapshots,
        finalState: state,
      },
    };
  }
}
