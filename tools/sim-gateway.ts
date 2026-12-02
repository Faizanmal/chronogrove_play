/**
 * CHRONOGROVE — Persistent Authoritative Simulation Gateway (`tools/sim-gateway.ts`)
 * Machine-oriented JSON Lines (JSONL) protocol over stdin/stdout.
 * Zero human-readable noise on stdout; diagnostics go to stderr only.
 */
import { performance } from 'node:perf_hooks';
import readline from 'node:readline';
import {
  CURRENT_RULES_VERSION,
  serializeCausalEvents,
  sha256Utf8Hex,
  SimulationEngine,
  type PuzzleDefinition,
  type SimulationRunOptions,
} from '../src/shared/simulation/index.ts';

type GatewayOptions = {
  readonly captureHashes?: boolean;
  readonly captureSnapshots?: boolean;
  readonly captureTelemetry?: boolean;
  readonly includeLedgers?: boolean;
  readonly includeCausalEvents?: boolean;
};

const engine = new SimulationEngine();

function evaluateOne(
  puzzle: PuzzleDefinition,
  actions: readonly unknown[],
  opts?: GatewayOptions
): Record<string, unknown> {
  const t0 = performance.now();
  const runOpts: SimulationRunOptions = {
    captureHashes: opts?.captureHashes ?? false,
    captureSnapshots: opts?.captureSnapshots ?? false,
    captureTelemetry: opts?.captureTelemetry ?? false,
  };
  const outcome = engine.run(puzzle, actions, runOpts);
  const simMs = performance.now() - t0;

  if (!outcome.ok) {
    return {
      ok: false,
      validation: outcome.validation,
      simMs,
    };
  }

  const r = outcome.result;
  const payload: Record<string, unknown> = {
    ok: true,
    puzzleId: r.puzzleId,
    puzzleDigest: r.puzzleDigest,
    planningStateHash: r.planningStateHash,
    finalStateHash: r.finalStateHash,
    finalResultHash: r.finalResultHash,
    tickHashes: r.tickHashes,
    isCompleteEngine: r.isCompleteEngine,
    victory: r.victory,
    crowns: r.crowns,
    totalScore: r.totalScore,
    scoreBreakdown: r.scoreBreakdown,
    remainingAP: r.finalState.remainingAP,
    maxAP: r.finalState.maxAP,
    synergies: r.finalState.synergies,
    objectiveResults: r.objectiveResults,
    anySettlementCollapsed: r.finalState.anySettlementCollapsed,
    anyHazardBreach: r.finalState.anyHazardBreach,
    connectedIsletCount: r.finalState.connectedIsletCount,
    simMs,
  };

  if (opts?.includeLedgers) {
    payload['waterLedgers'] = r.waterLedgers;
    payload['energyLedgers'] = r.energyLedgers;
  }
  if (opts?.captureTelemetry) {
    payload['causalEventCount'] = r.causalEvents.length;
    payload['causalEventsHash'] = sha256Utf8Hex(serializeCausalEvents(r.causalEvents));
    if (opts.includeCausalEvents) {
      payload['causalEvents'] = r.causalEvents;
    }
  }
  if (opts?.captureSnapshots) {
    payload['snapshots'] = r.snapshots;
  }

  return payload;
}

function handleLine(line: string): void {
  const trimmed = line.trim();
  if (!trimmed) return;

  let reqId = '';
  try {
    const req = JSON.parse(trimmed) as Record<string, unknown>;
    reqId = typeof req['reqId'] === 'string' ? req['reqId'] : '';
    const op = req['op'];

    if (op === 'ping') {
      process.stdout.write(
        `${JSON.stringify({ reqId, ok: true, rulesVersion: CURRENT_RULES_VERSION })}\n`
      );
      return;
    }

    if (op === 'evaluate') {
      const puzzle = req['puzzle'] as PuzzleDefinition;
      const actions = Array.isArray(req['actions']) ? req['actions'] : [];
      const opts = req['options'] as GatewayOptions | undefined;
      const result = evaluateOne(puzzle, actions, opts);
      process.stdout.write(`${JSON.stringify({ reqId, ...result })}\n`);
      return;
    }

    if (op === 'evaluateBatch') {
      const t0 = performance.now();
      const puzzle = req['puzzle'] as PuzzleDefinition;
      const actionLists = Array.isArray(req['actionLists']) ? req['actionLists'] : [];
      const opts = req['options'] as GatewayOptions | undefined;
      const results = actionLists.map((acts) =>
        evaluateOne(puzzle, Array.isArray(acts) ? acts : [], opts)
      );
      process.stdout.write(
        `${JSON.stringify({ reqId, ok: true, results, batchMs: performance.now() - t0 })}\n`
      );
      return;
    }

    if (op === 'evaluatePuzzleBatch') {
      const t0 = performance.now();
      const items = Array.isArray(req['items']) ? req['items'] : [];
      const opts = req['options'] as GatewayOptions | undefined;
      const results = items.map((item) => {
        const rec = item as { puzzle: PuzzleDefinition; actions?: unknown[] };
        return evaluateOne(rec.puzzle, Array.isArray(rec.actions) ? rec.actions : [], opts);
      });
      process.stdout.write(
        `${JSON.stringify({ reqId, ok: true, results, batchMs: performance.now() - t0 })}\n`
      );
      return;
    }

    process.stdout.write(
      `${JSON.stringify({ reqId, ok: false, error: `Unknown op: ${String(op)}` })}\n`
    );
  } catch (err) {
    const message = err instanceof Error ? err.message : String(err);
    process.stdout.write(`${JSON.stringify({ reqId, ok: false, error: message })}\n`);
  }
}

const rl = readline.createInterface({
  input: process.stdin,
  crlfDelay: Infinity,
});

rl.on('line', handleLine);
