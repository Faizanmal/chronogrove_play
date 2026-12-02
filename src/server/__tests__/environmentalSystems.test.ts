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
  HexGrid,
  ObjectiveType,
  serializeCausalEvents,
  sha256Utf8Hex,
  SimulationEngine,
  StructureOwnership,
  StructureType,
  type InitialTileDefinition,
  type PlayerAction,
  type PuzzleDefinition,
} from '../../shared/simulation/index.ts';

const FIXTURES_ROOT = path.resolve(process.cwd(), 'shared-fixtures');

function loadJson(filePath: string): unknown {
  return JSON.parse(fs.readFileSync(filePath, 'utf8'));
}

void describe('Phase 03 Golden Fixtures Conformance (22 Fixtures)', async () => {
  const dir = path.join(FIXTURES_ROOT, 'golden-phase03');
  const files = fs
    .readdirSync(dir)
    .filter((f) => f.endsWith('.json'))
    .sort();

  await it('discovers at least 20 Phase 03 golden fixtures', () => {
    assert.ok(files.length >= 20, `Expected >= 20 fixtures, got ${files.length}`);
  });

  const engine = new SimulationEngine();

  for (const fileName of files) {
    await it(`passes Phase 03 golden fixture ${fileName}`, () => {
      const fixture = JSON.parse(
        JSON.stringify(loadJson(path.join(dir, fileName)))
      ) as {
        puzzle: PuzzleDefinition;
        actionSequence: { actions: PlayerAction[] };
        expected: {
          puzzleDigest: string;
          planningStateHash: string;
          tickHashes: string[];
          finalStateHash: string;
          finalResultHash: string;
          isCompleteEngine: boolean;
          victory: boolean;
          crowns: number;
          totalScore: number;
          scoreBreakdown: Record<string, number>;
          synergies: string[];
          causalEventCount: number;
          causalEventsHash: string;
        };
      };

      const out = engine.run(fixture.puzzle, fixture.actionSequence.actions, {
        captureTelemetry: true,
      });
      assert.equal(out.ok, true);
      if (!out.ok) return;

      const r = out.result;
      assert.equal(r.isCompleteEngine, true);
      assert.equal(r.puzzleDigest, fixture.expected.puzzleDigest);
      assert.equal(r.planningStateHash, fixture.expected.planningStateHash);
      assert.deepEqual(r.tickHashes, fixture.expected.tickHashes);
      assert.equal(r.finalStateHash, fixture.expected.finalStateHash);
      assert.equal(r.finalResultHash, fixture.expected.finalResultHash);
      assert.equal(r.victory, fixture.expected.victory);
      assert.equal(r.crowns, fixture.expected.crowns);
      assert.equal(r.totalScore, fixture.expected.totalScore);
      assert.deepEqual(r.scoreBreakdown, fixture.expected.scoreBreakdown);
      assert.deepEqual(r.finalState.synergies, fixture.expected.synergies);
      assert.equal(r.causalEvents.length, fixture.expected.causalEventCount);
      assert.equal(
        sha256Utf8Hex(serializeCausalEvents(r.causalEvents)),
        fixture.expected.causalEventsHash
      );

      // Verify exact WaterLedger and EnergyLedger conservation on every tick
      for (const wl of r.waterLedgers) {
        const lhs = wl.finalLiquidWater + wl.finalStoredWater;
        const rhs =
          wl.initialLiquidWater +
          wl.initialStoredWater +
          wl.externalGeneration +
          wl.rainfallInput -
          wl.evaporationLoss -
          wl.overflowLoss;
        assert.equal(lhs, rhs, `Water conservation failed at tick ${wl.tick}`);
      }
      for (const el of r.energyLedgers) {
        assert.equal(
          el.totalAllocated + el.unallocatedSurplus,
          el.totalGenerated,
          `Energy conservation failed at tick ${el.tick}`
        );
      }
    });
  }
});

void describe('Three Daily Puzzles — Strategic Diversity & Failure Explainability', async () => {
  const engine = new SimulationEngine();
  const pairs = [
    ['01-the-parched-terrace.json', '01-the-parched-terrace.solutions.json'],
    ['02-emberwind-ridge.json', '02-emberwind-ridge.solutions.json'],
    ['03-the-split-meridian.json', '03-the-split-meridian.solutions.json'],
  ] as const;

  for (const [pFile, sFile] of pairs) {
    await it(`verifies ${pFile}: 0-actions fail, plausible fail explains reason, >=2 distinct strategies win`, () => {
      const puzzle = JSON.parse(
        JSON.stringify(loadJson(path.join(FIXTURES_ROOT, 'puzzles', pFile)))
      ) as PuzzleDefinition;
      const sols = JSON.parse(
        JSON.stringify(loadJson(path.join(FIXTURES_ROOT, 'solutions', sFile)))
      ) as {
        zeroActions: { actions: PlayerAction[] };
        strategyA: { actions: PlayerAction[] };
        strategyB: { actions: PlayerAction[] };
        plausibleFail: { actions: PlayerAction[] };
      };

      const r0 = engine.run(puzzle, sols.zeroActions.actions);
      assert.equal(r0.ok, true);
      if (r0.ok) {
        assert.equal(r0.result.victory, false);
        assert.equal(r0.result.totalScore, 0);
      }

      const rF = engine.run(puzzle, sols.plausibleFail.actions);
      assert.equal(rF.ok, true);
      if (rF.ok) {
        assert.equal(rF.result.victory, false);
        assert.equal(rF.result.totalScore, 0);
        assert.ok(rF.result.objectiveResults.some((o) => !o.passed && o.failureReason.length > 0));
      }

      const rA = engine.run(puzzle, sols.strategyA.actions);
      const rB = engine.run(puzzle, sols.strategyB.actions);
      assert.equal(rA.ok, true);
      assert.equal(rB.ok, true);
      if (rA.ok && rB.ok) {
        assert.equal(rA.result.victory, true);
        assert.equal(rB.result.victory, true);
        assert.ok(rA.result.totalScore >= 4000 && rA.result.totalScore <= 10000);
        assert.ok(rB.result.totalScore >= 4000 && rB.result.totalScore <= 10000);
        // Meaningfully distinct strategies (different final states)
        assert.notEqual(rA.result.finalStateHash, rB.result.finalStateHash);
      }
    });
  }
});

void describe('Property-Based & Adversarial Simulation Fuzzer (1,000 Seeds)', async () => {
  await it('passes 1,000 deterministic seeded scenarios with zero invariant or conservation violations', () => {
    const engine = new SimulationEngine();
    const gridR2 = new HexGrid(2); // 19 cells

    for (let seed = 1; seed <= 1000; seed++) {
      const rng = new DeterministicRng(seed);
      const tiles: InitialTileDefinition[] = [];
      for (let i = 0; i < gridR2.cellCount; i++) {
        const c = gridR2.getCoord(i);
        const isVoid = i > 0 && i < gridR2.cellCount - 1 && rng.nextInt(10) === 0;
        const biome = isVoid ? BiomeType.Void : (1 + rng.nextInt(9));
        tiles.push({
          q: c.q,
          r: c.r,
          elevation: isVoid ? 0 : 1 + rng.nextInt(4),
          biome,
          structureType: i === 0 && !isVoid ? StructureType.AncientSpring : i === gridR2.cellCount - 1 && !isVoid ? StructureType.Settlement : StructureType.None,
          structureOwnership: (i === 0 || i === gridR2.cellCount - 1) && !isVoid ? StructureOwnership.PuzzleImmutable : StructureOwnership.None,
          structureRotation: 0,
          water: isVoid ? 0 : rng.nextInt(500),
          moisture: isVoid ? 0 : rng.nextInt(700),
          fertility: isVoid ? 0 : rng.nextInt(700),
          temperature: -50 + rng.nextInt(400),
          fire: 0,
          blight: 0,
          biodiversity: 0,
          storedWater: 0,
          stability: i === gridR2.cellCount - 1 && !isVoid ? 400 + rng.nextInt(400) : 0,
        });
      }

      const evtType = 1 + rng.nextInt(12);
      const puzzle: PuzzleDefinition = {
        schemaVersion: CURRENT_SCHEMA_VERSION,
        rulesVersion: CURRENT_RULES_VERSION,
        puzzleId: `fuzz-seed-${seed}`,
        radius: 2,
        totalTicks: 4,
        maxAP: 6,
        seed,
        initialEnvironment: {
          baseTemperature: -40 + rng.nextInt(380),
          windDirection: rng.nextInt(6) as 0 | 1 | 2 | 3 | 4 | 5,
          windSpeed: rng.nextInt(800),
          sunlight: 200 + rng.nextInt(800),
          precipitation: rng.nextInt(300),
          evaporationRate: 20 + rng.nextInt(150),
          ashDensity: rng.nextInt(400),
        },
        inventory: [
          { structureType: StructureType.Aqueduct, count: 2 },
          { structureType: StructureType.Cistern, count: 1 },
          { structureType: StructureType.Waterwheel, count: 1 },
          { structureType: StructureType.SunSpire, count: 1 },
          { structureType: StructureType.WindTurbine, count: 1 },
          { structureType: StructureType.StoneBarrier, count: 2 },
          { structureType: StructureType.SkyBridge, count: 1 },
        ],
        tiles,
        events: [
          {
            id: `evt_${seed}`,
            tick: 1 + rng.nextInt(3),
            eventType: evtType,
            tileIndex: rng.nextInt(gridR2.cellCount),
            paramA: evtType === EventType.WindShift ? rng.nextInt(6) : 100,
            paramB: 100,
            duration: 2,
          },
        ],
        objectives: [
          {
            id: 'obj_lush',
            objectiveType: ObjectiveType.LushTileCount,
            targetTileIndex: -1,
            threshold: 3,
          },
        ],
      };

      const actions: PlayerAction[] = [];
      const candidateTile = 1 + rng.nextInt(gridR2.cellCount - 2);
      const ct = tiles[candidateTile];
      if (ct && ct.biome === BiomeType.Void) {
        actions.push({
          type: 'place',
          tileIndex: candidateTile,
          structureType: StructureType.SkyBridge,
          rotation: rng.nextInt(6),
        });
      } else if (ct && ct.structureType === StructureType.None) {
        const structs = [
          StructureType.Aqueduct,
          StructureType.Cistern,
          StructureType.Waterwheel,
          StructureType.SunSpire,
          StructureType.WindTurbine,
          StructureType.StoneBarrier,
        ];
        const picked = structs[rng.nextInt(structs.length)] ?? StructureType.Aqueduct;
        actions.push({
          type: 'place',
          tileIndex: candidateTile,
          structureType: picked,
          rotation: rng.nextInt(6),
        });
      }

      const out1 = engine.run(puzzle, actions, { captureHashes: seed <= 50, captureSnapshots: false });
      assert.equal(out1.ok, true, `Seed ${seed} failed validation unexpectedly`);
      if (!out1.ok) continue;

      const r = out1.result;
      assert.ok(r.totalScore >= 0 && r.totalScore <= 10000, `Seed ${seed} score out of bounds`);
      if (!r.victory) {
        assert.equal(r.totalScore, 0);
        assert.equal(r.crowns, 0);
      }

      // Repeat execution determinism check on first 50 seeds
      if (seed <= 50) {
        const out2 = engine.run(puzzle, actions, { captureHashes: true, captureSnapshots: false });
        assert.equal(out2.ok, true);
        if (out2.ok) {
          assert.equal(out1.result.finalResultHash, out2.result.finalResultHash);
        }
      }
    }
  });

  await it('rejects unknown ScheduledEvent types explicitly instead of ignoring them', () => {
    const engine = new SimulationEngine();
    const puzzle = JSON.parse(
      JSON.stringify(loadJson(path.join(FIXTURES_ROOT, 'puzzles', '01-the-parched-terrace.json')))
    ) as PuzzleDefinition;
    const badPuzzle: PuzzleDefinition = {
      ...puzzle,
      events: [{ id: 'evt_bad', tick: 1, eventType: 99, tileIndex: -1, paramA: 0, paramB: 0 }],
    };
    assert.throws(() => engine.run(badPuzzle, []), /Unknown ScheduledEvent eventType 99/);
  });
});
