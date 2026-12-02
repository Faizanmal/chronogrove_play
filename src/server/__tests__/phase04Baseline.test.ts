import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { describe, it } from 'node:test';
import {
  BiomeType,
  CURRENT_RULES_VERSION,
  CURRENT_SCHEMA_VERSION,
  DeterministicRng,
  EventType,
  hashPuzzleDefinition,
  HexGrid,
  ObjectiveType,
  SimulationEngine,
  StructureOwnership,
  StructureType,
  type InitialTileDefinition,
  type PlayerAction,
  type PuzzleDefinition,
  type WaterLedger,
} from '../../shared/simulation/index.ts';

const FIXTURES_ROOT = path.resolve(process.cwd(), 'shared-fixtures');

function loadPuzzle(fileName: string): PuzzleDefinition {
  return JSON.parse(
    fs.readFileSync(path.join(FIXTURES_ROOT, 'puzzles', fileName), 'utf8')
  ) as PuzzleDefinition;
}

void describe('Phase 04A — Puzzle Digest Completeness Mutation Suite', async () => {
  await it('mutates puzzleDigest when any gameplay-relevant field changes (including event duration)', () => {
    const base = loadPuzzle('01-the-parched-terrace.json');
    const baseDigest = hashPuzzleDefinition(base);

    const mutations: Array<[string, PuzzleDefinition]> = [
      ['rulesVersion', { ...base, rulesVersion: '1.0.1' }],
      ['puzzleId', { ...base, puzzleId: 'daily-01-mutated' }],
      ['totalTicks', { ...base, totalTicks: base.totalTicks + 1 }],
      ['maxAP', { ...base, maxAP: base.maxAP + 1 }],
      ['seed', { ...base, seed: base.seed + 1 }],
      [
        'initialEnvironment.baseTemperature',
        { ...base, initialEnvironment: { ...base.initialEnvironment, baseTemperature: 281 } },
      ],
      [
        'initialEnvironment.evaporationRate',
        { ...base, initialEnvironment: { ...base.initialEnvironment, evaporationRate: 71 } },
      ],
      [
        'inventory.count',
        {
          ...base,
          inventory: base.inventory.map((e, i) => (i === 0 ? { ...e, count: e.count + 1 } : e)),
        },
      ],
      [
        'tile.elevation',
        {
          ...base,
          tiles: base.tiles.map((t, i) => (i === 18 ? { ...t, elevation: t.elevation + 1 } : t)),
        },
      ],
      [
        'tile.moisture',
        {
          ...base,
          tiles: base.tiles.map((t, i) => (i === 18 ? { ...t, moisture: t.moisture + 1 } : t)),
        },
      ],
      [
        'event.duration',
        {
          ...base,
          events: base.events.map((e, i) => (i === 0 ? { ...e, duration: 3 } : e)),
        },
      ],
      [
        'event.paramA',
        {
          ...base,
          events: base.events.map((e, i) => (i === 0 ? { ...e, paramA: e.paramA + 10 } : e)),
        },
      ],
      [
        'objective.threshold',
        {
          ...base,
          objectives: base.objectives.map((o, i) =>
            i === 0 ? { ...o, threshold: o.threshold + 1 } : o
          ),
        },
      ],
    ];

    for (const [label, mutated] of mutations) {
      const digest = hashPuzzleDefinition(mutated);
      assert.notEqual(digest, baseDigest, `Mutation "${label}" failed to change puzzleDigest`);
    }
  });
});

void describe('Phase 04A — Independent WaterLedger & Tile Totals Audit', async () => {
  await it('verifies WaterLedger final totals match independent tile water/storedWater sums every tick', () => {
    const engine = new SimulationEngine();
    const puzzle = loadPuzzle('01-the-parched-terrace.json');
    const sols = JSON.parse(
      fs.readFileSync(
        path.join(FIXTURES_ROOT, 'solutions', '01-the-parched-terrace.solutions.json'),
        'utf8'
      )
    ) as { strategyB: { actions: PlayerAction[] } };

    const out = engine.run(puzzle, sols.strategyB.actions, { captureSnapshots: true });
    assert.equal(out.ok, true);
    if (!out.ok) return;

    for (let i = 0; i < out.result.snapshots.length; i++) {
      const snap = out.result.snapshots[i];
      const ledger: WaterLedger | undefined = out.result.waterLedgers[i];
      if (snap === undefined || ledger === undefined) {
        throw new Error(`Missing snapshot or ledger at index ${i}`);
      }
      let sumLiquid = 0;
      let sumStored = 0;
      for (const t of snap.tiles) {
        sumLiquid += t.water;
        sumStored += t.storedWater;
      }
      assert.equal(ledger.finalLiquidWater, sumLiquid, `Tick ${ledger.tick} liquid sum mismatch`);
      assert.equal(ledger.finalStoredWater, sumStored, `Tick ${ledger.tick} stored sum mismatch`);
      assert.equal(
        ledger.finalLiquidWater + ledger.finalStoredWater,
        ledger.initialLiquidWater +
          ledger.initialStoredWater +
          ledger.externalGeneration +
          ledger.rainfallInput -
          ledger.evaporationLoss -
          ledger.overflowLoss,
        `Tick ${ledger.tick} conservation mismatch`
      );
    }
  });
});

void describe('Phase 04A — Extended 5,000-Seed Property Fuzzer (6/8/10/12 Ticks)', async () => {
  await it('passes 5,000 reproducible multi-crisis scenarios (45,000 simulated ticks) with 0 violations', () => {
    const engine = new SimulationEngine();
    const gridR2 = new HexGrid(2);
    const tickChoices = [6, 8, 10, 12] as const;
    let totalSimulatedTicks = 0;

    for (let seed = 1001; seed <= 6000; seed++) {
      const rng = new DeterministicRng(seed);
      const totalTicks = tickChoices[(seed - 1001) % tickChoices.length] ?? 6;
      const tiles: InitialTileDefinition[] = [];
      for (let i = 0; i < gridR2.cellCount; i++) {
        const c = gridR2.getCoord(i);
        const isVoid = i > 1 && i < gridR2.cellCount - 2 && rng.nextInt(8) === 0;
        const biome = isVoid ? BiomeType.Void : 1 + rng.nextInt(9);
        const isSpring = i === 0;
        const isSettle1 = i === gridR2.cellCount - 1;
        const isSettle2 = i === gridR2.cellCount - 2 && !isVoid;
        const isHab = i === 1 && !isVoid;
        tiles.push({
          q: c.q,
          r: c.r,
          elevation: isVoid ? 0 : 1 + rng.nextInt(4),
          biome,
          structureType: isSpring
            ? StructureType.AncientSpring
            : isSettle1 || isSettle2
              ? StructureType.Settlement
              : isHab
                ? StructureType.WildlifeHabitat
                : StructureType.None,
          structureOwnership:
            isSpring || isSettle1 || isSettle2 || isHab
              ? StructureOwnership.PuzzleImmutable
              : StructureOwnership.None,
          structureRotation: 0,
          water: isVoid ? 0 : rng.nextInt(600),
          moisture: isVoid ? 0 : rng.nextInt(700),
          fertility: isVoid ? 0 : rng.nextInt(700),
          temperature: -80 + rng.nextInt(420),
          fire: 0,
          blight: 0,
          biodiversity: 0,
          storedWater: 0,
          stability: isSettle1 || isSettle2 ? 200 + rng.nextInt(600) : 0,
        });
      }

      const evt1 = 1 + rng.nextInt(12);
      const evt2 = 1 + rng.nextInt(12);
      const puzzle: PuzzleDefinition = {
        schemaVersion: CURRENT_SCHEMA_VERSION,
        rulesVersion: CURRENT_RULES_VERSION,
        puzzleId: `p4a-fuzz-${seed}`,
        radius: 2,
        totalTicks,
        maxAP: 10,
        seed,
        initialEnvironment: {
          baseTemperature: -60 + rng.nextInt(400),
          windDirection: (rng.nextInt(6) as 0 | 1 | 2 | 3 | 4 | 5),
          windSpeed: rng.nextInt(900),
          sunlight: 200 + rng.nextInt(800),
          precipitation: rng.nextInt(400),
          evaporationRate: 20 + rng.nextInt(180),
          ashDensity: rng.nextInt(500),
        },
        inventory: [
          { structureType: StructureType.Aqueduct, count: 3 },
          { structureType: StructureType.Cistern, count: 2 },
          { structureType: StructureType.Waterwheel, count: 2 },
          { structureType: StructureType.SunSpire, count: 2 },
          { structureType: StructureType.WindTurbine, count: 2 },
          { structureType: StructureType.RelayPylon, count: 2 },
          { structureType: StructureType.ThermalSpire, count: 1 },
          { structureType: StructureType.StoneBarrier, count: 2 },
          { structureType: StructureType.SkyBridge, count: 2 },
        ],
        tiles,
        events: [
          {
            id: `e1_${seed}`,
            tick: 1 + rng.nextInt(totalTicks - 2),
            eventType: evt1,
            tileIndex: rng.nextInt(gridR2.cellCount),
            paramA: evt1 === EventType.WindShift ? rng.nextInt(6) : 120,
            paramB: 100,
            duration: 2 + rng.nextInt(3),
          },
          {
            id: `e2_${seed}`,
            tick: 2 + rng.nextInt(totalTicks - 2),
            eventType: evt2,
            tileIndex: rng.nextInt(gridR2.cellCount),
            paramA: evt2 === EventType.WindShift ? rng.nextInt(6) : 100,
            paramB: 80,
            duration: 2,
          },
        ],
        objectives: [
          {
            id: 'obj_settle',
            objectiveType: ObjectiveType.SettlementStability,
            targetTileIndex: gridR2.cellCount - 1,
            threshold: 700,
          },
          {
            id: 'obj_hab',
            objectiveType: ObjectiveType.TileNeverBurned,
            targetTileIndex: 1,
            threshold: 0,
          },
        ],
      };

      const actions: PlayerAction[] = [];
      const used = new Set<number>();
      const stockLeft = new Map<number, number>(puzzle.inventory.map((e) => [e.structureType, e.count]));
      for (let a = 0; a < 3; a++) {
        const ti = 2 + rng.nextInt(gridR2.cellCount - 4);
        if (used.has(ti)) continue;
        const ct = tiles[ti];
        if (!ct || ct.structureType !== StructureType.None) continue;
        if (ct.biome === BiomeType.Void) {
          const left = stockLeft.get(StructureType.SkyBridge) ?? 0;
          if (left <= 0) continue;
          stockLeft.set(StructureType.SkyBridge, left - 1);
          used.add(ti);
          actions.push({
            type: 'place',
            tileIndex: ti,
            structureType: StructureType.SkyBridge,
            rotation: rng.nextInt(6),
          });
        } else {
          const choices = [
            StructureType.Aqueduct,
            StructureType.Cistern,
            StructureType.Waterwheel,
            StructureType.SunSpire,
            StructureType.WindTurbine,
            StructureType.RelayPylon,
            StructureType.StoneBarrier,
          ];
          const picked = choices[rng.nextInt(choices.length)] ?? StructureType.Aqueduct;
          const left = stockLeft.get(picked) ?? 0;
          if (left <= 0) continue;
          stockLeft.set(picked, left - 1);
          used.add(ti);
          actions.push({
            type: 'place',
            tileIndex: ti,
            structureType: picked,
            rotation: rng.nextInt(6),
          });
        }
      }

      const out = engine.run(puzzle, actions, { captureHashes: false, captureSnapshots: false });
      assert.equal(out.ok, true, `Extended seed ${seed} failed validation`);
      if (!out.ok) continue;
      totalSimulatedTicks += totalTicks;
      assert.ok(out.result.totalScore >= 0 && out.result.totalScore <= 10000);
      if (!out.result.victory) {
        assert.equal(out.result.totalScore, 0);
      }
    }

    assert.equal(totalSimulatedTicks, 45000);
  });
});
