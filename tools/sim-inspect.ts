/**
 * CHRONOGROVE — Simulation Diagnostic CLI (`tools/sim-inspect.ts`)
 * Usage:
 *   node --experimental-strip-types tools/sim-inspect.ts <puzzle.json> [actions.json] [--json] [--telemetry] [--board] [--compare <actionsB.json>]
 */
import fs from 'node:fs';
import {
  BiomeType,
  SimulationEngine,
  type PuzzleDefinition,
  type SimulationResult,
} from '../src/shared/simulation/index.ts';

const BIOME_CHAR: Readonly<Record<number, string>> = {
  [BiomeType.Void]: '.',
  [BiomeType.Bedrock]: 'B',
  [BiomeType.AridSoil]: 'a',
  [BiomeType.FertileSoil]: 'f',
  [BiomeType.LushMeadow]: 'L',
  [BiomeType.Forest]: 'F',
  [BiomeType.Wetland]: 'W',
  [BiomeType.Scorched]: 'X',
  [BiomeType.Permafrost]: 'I',
  [BiomeType.VolcanicBasalt]: 'V',
  [BiomeType.AncientRuins]: 'R',
};

function renderAsciiHexBoard(res: SimulationResult): string {
  const tiles = res.finalState.tiles;
  const rows = new Map<number, string[]>();
  for (const t of tiles) {
    const arr = rows.get(t.r) ?? [];
    const ch = BIOME_CHAR[t.biome] ?? '?';
    const tag = t.structureType !== 0 ? `${ch}${t.structureType}` : `${ch} `;
    arr.push(tag.padEnd(4, ' '));
    rows.set(t.r, arr);
  }
  const sortedR = Array.from(rows.keys()).sort((a, b) => a - b);
  return sortedR
    .map((r) => {
      const indent = ' '.repeat(Math.abs(r) * 2);
      const cells = rows.get(r) ?? [];
      return `r=${String(r).padStart(2, ' ')} ${indent}${cells.join(' ')}`;
    })
    .join('\n');
}

function loadJson(filePath: string): unknown {
  return JSON.parse(fs.readFileSync(filePath, 'utf8'));
}

function main(): void {
  const args = process.argv.slice(2);
  if (args.length < 1) {
    console.error(
      'Usage: node --experimental-strip-types tools/sim-inspect.ts <puzzle.json> [actions.json] [--json] [--telemetry] [--board] [--compare <actionsB.json>]'
    );
    process.exit(1);
  }

  const puzzlePath = args[0];
  if (!puzzlePath) process.exit(1);

  const jsonMode = args.includes('--json');
  const telemetry = args.includes('--telemetry');
  const showBoard = args.includes('--board');
  const compareIdx = args.indexOf('--compare');
  const comparePath = compareIdx >= 0 ? args[compareIdx + 1] : undefined;

  const positional = args.filter(
    (a, idx) => !a.startsWith('--') && idx !== compareIdx + 1
  );
  const actionsPath = positional[1];

  const puzzle = JSON.parse(JSON.stringify(loadJson(puzzlePath))) as PuzzleDefinition;
  const actionsRaw = actionsPath ? loadJson(actionsPath) : [];
  const actions: readonly unknown[] = Array.isArray(actionsRaw)
    ? actionsRaw
    : typeof actionsRaw === 'object' &&
        actionsRaw !== null &&
        'actions' in actionsRaw &&
        Array.isArray((actionsRaw as { actions: unknown }).actions)
      ? (actionsRaw as { actions: readonly unknown[] }).actions
      : [];

  const engine = new SimulationEngine();
  const outcome = engine.run(puzzle, actions, { captureTelemetry: telemetry });

  if (!outcome.ok) {
    console.error(
      `VALIDATION_FAILED [${outcome.validation.errorCode}] at action ${outcome.validation.failedActionIndex}: ${outcome.validation.message}`
    );
    process.exit(2);
  }

  const res = outcome.result;

  if (jsonMode) {
    console.log(
      JSON.stringify(
        {
          puzzleId: res.puzzleId,
          puzzleDigest: res.puzzleDigest,
          planningStateHash: res.planningStateHash,
          tickHashes: res.tickHashes,
          finalStateHash: res.finalStateHash,
          finalResultHash: res.finalResultHash,
          victory: res.victory,
          crowns: res.crowns,
          totalScore: res.totalScore,
          scoreBreakdown: res.scoreBreakdown,
          synergies: res.finalState.synergies,
          objectiveResults: res.objectiveResults,
          waterLedgers: res.waterLedgers,
          energyLedgers: res.energyLedgers,
          causalEventCount: res.causalEvents.length,
        },
        null,
        2
      )
    );
    return;
  }

  console.log(`=== CHRONOGROVE SIM INSPECT: ${res.puzzleId} ===`);
  console.log(`PuzzleDigest:   ${res.puzzleDigest}`);
  console.log(`PlanningHash:   ${res.planningStateHash}`);
  console.log(`FinalStateHash: ${res.finalStateHash}`);
  console.log(`FinalResultHash:${res.finalResultHash}`);
  console.log(
    `Outcome:        victory=${res.victory} crowns=${res.crowns} totalScore=${res.totalScore} remainingAP=${res.finalState.remainingAP}/${res.finalState.maxAP}`
  );
  console.log(`Synergies:      ${res.finalState.synergies.join(', ') || '(none)'}`);
  console.log('--- Objectives ---');
  for (const o of res.objectiveResults) {
    console.log(
      `  [${o.passed ? 'PASS' : 'FAIL'}] ${o.id}: current=${o.currentValue} target=${o.targetValue} ${o.failureReason}`
    );
  }
  console.log('--- Per-Tick Ledgers ---');
  for (let i = 0; i < res.waterLedgers.length; i++) {
    const wl = res.waterLedgers[i];
    const el = res.energyLedgers[i];
    if (!wl || !el) continue;
    console.log(
      `  Tick ${wl.tick}: Water[init=${wl.initialLiquidWater}+${wl.initialStoredWater} src=${wl.externalGeneration}+${wl.rainfallInput} evap=${wl.evaporationLoss} ovf=${wl.overflowLoss} end=${wl.finalLiquidWater}+${wl.finalStoredWater}] Energy[gen=${el.totalGenerated} dem=${el.totalDemand} alloc=${el.totalAllocated} surp=${el.unallocatedSurplus}]`
    );
  }
  if (showBoard) {
    console.log('--- Final Hex Board ---');
    console.log(renderAsciiHexBoard(res));
  }
  if (comparePath) {
    const rawB = loadJson(comparePath);
    const actsB: readonly unknown[] = Array.isArray(rawB)
      ? rawB
      : typeof rawB === 'object' &&
          rawB !== null &&
          'actions' in rawB &&
          Array.isArray((rawB as { actions: unknown }).actions)
        ? (rawB as { actions: readonly unknown[] }).actions
        : [];
    const outB = engine.run(puzzle, actsB);
    if (!outB.ok) {
      console.log(`Compare B failed validation: ${outB.validation.errorCode}`);
    } else {
      const b = outB.result;
      let firstDiffTick = -1;
      for (let i = 0; i < Math.min(res.tickHashes.length, b.tickHashes.length); i++) {
        if (res.tickHashes[i] !== b.tickHashes[i]) {
          firstDiffTick = i + 1;
          break;
        }
      }
      console.log('--- Comparison ---');
      console.log(`  A: victory=${res.victory} score=${res.totalScore} crowns=${res.crowns}`);
      console.log(`  B: victory=${b.victory} score=${b.totalScore} crowns=${b.crowns}`);
      console.log(`  Earliest differing tick: ${firstDiffTick === -1 ? 'IDENTICAL' : firstDiffTick}`);
    }
  }
}

main();
