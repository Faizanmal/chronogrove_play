/**
 * CHRONOGROVE — TypeScript Simulation Benchmark (`tools/sim-benchmark.ts`)
 * Benchmarks 37-tile (R=3), 61-tile (R=4), and 91-tile (R=5) 12-tick dense simulations
 * both WITH and WITHOUT SHA-256 hashing & telemetry.
 */
import { performance } from 'node:perf_hooks';
import {
  BiomeType,
  CURRENT_RULES_VERSION,
  CURRENT_SCHEMA_VERSION,
  EventType,
  HexGrid,
  ObjectiveType,
  SimulationEngine,
  StructureOwnership,
  StructureType,
  type InitialTileDefinition,
  type PlayerAction,
  type PuzzleDefinition,
} from '../src/shared/simulation/index.ts';

function makeDensePuzzle(radius: number): { puzzle: PuzzleDefinition; actions: PlayerAction[] } {
  const g = new HexGrid(radius);
  const tiles: InitialTileDefinition[] = [];
  for (let i = 0; i < g.cellCount; i++) {
    const c = g.getCoord(i);
    tiles.push({
      q: c.q,
      r: c.r,
      elevation: Math.max(1, 4 - Math.floor(Math.max(Math.abs(c.q), Math.abs(c.r)) / 2)),
      biome: i % 3 === 0 ? BiomeType.Forest : BiomeType.FertileSoil,
      structureType:
        i === 0
          ? StructureType.AncientSpring
          : i === g.cellCount - 1
            ? StructureType.Settlement
            : StructureType.None,
      structureOwnership:
        i === 0 || i === g.cellCount - 1
          ? StructureOwnership.PuzzleImmutable
          : StructureOwnership.None,
      structureRotation: 0,
      water: i < 5 ? 500 : 100,
      moisture: 350,
      fertility: 400,
      temperature: 240,
      fire: 0,
      blight: 0,
      biodiversity: 0,
      storedWater: 0,
      stability: i === g.cellCount - 1 ? 700 : 0,
    });
  }

  const puzzle: PuzzleDefinition = {
    schemaVersion: CURRENT_SCHEMA_VERSION,
    rulesVersion: CURRENT_RULES_VERSION,
    puzzleId: `bench-r${radius}-12t`,
    radius,
    totalTicks: 12,
    maxAP: 24,
    seed: 999,
    initialEnvironment: {
      baseTemperature: 260,
      windDirection: 0,
      windSpeed: 400,
      sunlight: 850,
      precipitation: 80,
      evaporationRate: 60,
      ashDensity: 50,
    },
    inventory: [
      { structureType: StructureType.Aqueduct, count: 6 },
      { structureType: StructureType.Waterwheel, count: 3 },
      { structureType: StructureType.WindTurbine, count: 3 },
      { structureType: StructureType.RelayPylon, count: 4 },
      { structureType: StructureType.SeedShrine, count: 2 },
    ],
    tiles,
    events: [
      { id: 'e1', tick: 3, eventType: EventType.Heatwave, tileIndex: -1, paramA: 80, paramB: 60, duration: 3 },
      { id: 'e2', tick: 6, eventType: EventType.WildfireIgnition, tileIndex: Math.floor(g.cellCount / 2), paramA: 400, paramB: 0, duration: 1 },
    ],
    objectives: [
      { id: 'o1', objectiveType: ObjectiveType.SettlementStability, targetTileIndex: g.cellCount - 1, threshold: 700 },
    ],
  };

  const actions: PlayerAction[] = [
    { type: 'place', tileIndex: 1, structureType: StructureType.Aqueduct, rotation: 1 },
    { type: 'place', tileIndex: 2, structureType: StructureType.Waterwheel, rotation: 0 },
    { type: 'place', tileIndex: 3, structureType: StructureType.RelayPylon, rotation: 0 },
    { type: 'place', tileIndex: 4, structureType: StructureType.WindTurbine, rotation: 0 },
    { type: 'place', tileIndex: 5, structureType: StructureType.SeedShrine, rotation: 0 },
  ];
  return { puzzle, actions };
}

function measure(
  label: string,
  fn: () => void,
  iterations = 100
): { medianMs: number; p95Ms: number; maxMs: number } {
  // Warmup
  for (let i = 0; i < 15; i++) fn();
  const times: number[] = [];
  for (let i = 0; i < iterations; i++) {
    const t0 = performance.now();
    fn();
    times.push(performance.now() - t0);
  }
  times.sort((a, b) => a - b);
  const medianMs = times[Math.floor(times.length / 2)] ?? 0;
  const p95Ms = times[Math.floor(times.length * 0.95)] ?? 0;
  const maxMs = times[times.length - 1] ?? 0;
  console.log(
    `${label.padEnd(42)} median=${medianMs.toFixed(3)}ms  p95=${p95Ms.toFixed(3)}ms  max=${maxMs.toFixed(3)}ms`
  );
  return { medianMs, p95Ms, maxMs };
}

const engine = new SimulationEngine();
console.log('=== CHRONOGROVE TYPESCRIPT SIMULATION BENCHMARKS (12 Ticks, 100 iters) ===');
for (const radius of [3, 4, 5]) {
  const { puzzle, actions } = makeDensePuzzle(radius);
  const cells = new HexGrid(radius).cellCount;
  measure(`R=${radius} (${cells} cells) sim-only (no hash)`, () => {
    engine.run(puzzle, actions, { captureHashes: false, captureSnapshots: false, captureTelemetry: false });
  });
  measure(`R=${radius} (${cells} cells) full (hash+snap+telem)`, () => {
    engine.run(puzzle, actions, { captureHashes: true, captureSnapshots: true, captureTelemetry: true });
  });
}
