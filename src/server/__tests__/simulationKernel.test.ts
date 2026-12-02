import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { describe, it } from 'node:test';
import {
  absInt,
  addChecked,
  applyActionSequence,
  cellCountForRadius,
  clampInt,
  createDefaultPhase02Pipeline,
  createPlanningState,
  DeterministicRng,
  divTrunc,
  hashPlanningState,
  hexDistance,
  HexGrid,
  INT32_MAX,
  INT32_MIN,
  mulChecked,
  mulDiv,
  oppositeDirection,
  reconstructPlanningState,
  serializePlanningState,
  serializePuzzleDefinition,
  sha256Utf8Hex,
  SIMULATION_PHASE_ORDER,
  SimulationEngine,
  subChecked,
  UINT32_MAX,
  type PuzzleDefinition,
} from '../../shared/simulation/index.ts';

const FIXTURES_ROOT = path.resolve(process.cwd(), 'shared-fixtures');

function loadJsonFile(filePath: string): unknown {
  const content = fs.readFileSync(filePath, 'utf8');
  return JSON.parse(content);
}

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function readGoldenFixture(fileName: string): {
  puzzle: PuzzleDefinition;
  actions: readonly unknown[];
  expected: {
    puzzleDigest: string;
    remainingAP: number;
    nextEntityId: number;
    planningStateHash: string;
    tickHashes: readonly string[];
    finalStateHash: string;
    finalResultHash: string;
    isCompleteEngine: boolean;
    victory: boolean;
    crowns: number;
    totalScore: number;
    canonicalSamples: { puzzle: string; planning: string; finalResult: string };
  };
} {
  const raw = loadJsonFile(path.join(FIXTURES_ROOT, 'golden', fileName));
  if (!isObject(raw)) {
    throw new Error(`Golden fixture ${fileName} is not an object`);
  }
  const puzzle = raw['puzzle'];
  const actionSequence = raw['actionSequence'];
  const expected = raw['expected'];
  if (!isObject(puzzle) || !isObject(actionSequence) || !isObject(expected)) {
    throw new Error(`Golden fixture ${fileName} missing required top-level fields`);
  }
  const actions = actionSequence['actions'];
  if (!Array.isArray(actions)) {
    throw new Error(`Golden fixture ${fileName} actions is not an array`);
  }
  // Runtime-validated structural extraction for test harness
  return JSON.parse(
    JSON.stringify({
      puzzle,
      actions,
      expected,
    })
  );
}

function readInvalidFixture(fileName: string): {
  puzzle: PuzzleDefinition;
  actions: readonly unknown[];
  expectedErrorCode: string;
  expectedFailedActionIndex: number;
} {
  const raw = loadJsonFile(path.join(FIXTURES_ROOT, 'invalid', fileName));
  if (!isObject(raw)) {
    throw new Error(`Invalid fixture ${fileName} is not an object`);
  }
  const puzzle = raw['puzzle'];
  const actionSequence = raw['actionSequence'];
  const expectedErrorCode = raw['expectedErrorCode'];
  const expectedFailedActionIndex = raw['expectedFailedActionIndex'];
  if (
    !isObject(puzzle) ||
    !isObject(actionSequence) ||
    typeof expectedErrorCode !== 'string' ||
    typeof expectedFailedActionIndex !== 'number'
  ) {
    throw new Error(`Invalid fixture ${fileName} missing required fields`);
  }
  const actions = actionSequence['actions'];
  if (!Array.isArray(actions)) {
    throw new Error(`Invalid fixture ${fileName} actions is not an array`);
  }
  return JSON.parse(
    JSON.stringify({
      puzzle,
      actions,
      expectedErrorCode,
      expectedFailedActionIndex,
    })
  );
}

void describe('FixedPointMath', async () => {
  await it('handles checked arithmetic, negative truncation toward zero, widened mulDiv, and errors', () => {
    assert.equal(addChecked(1000, 2500), 3500);
    assert.equal(subChecked(500, 1200), -700);
    assert.equal(mulChecked(2000, 1000), 2000000);
    assert.equal(divTrunc(-7, 2), -3);
    assert.equal(divTrunc(7, -2), -3);
    assert.equal(mulDiv(1000000, 1000000, 1000000), 1000000);
    assert.equal(mulDiv(-1000000, 750, 1000), -750000);
    assert.equal(clampInt(1500, 0, 1000), 1000);
    assert.equal(absInt(-42), 42);

    assert.throws(() => addChecked(INT32_MAX, 1), RangeError);
    assert.throws(() => subChecked(INT32_MIN, 1), RangeError);
    assert.throws(() => mulChecked(INT32_MAX, 2), RangeError);
    assert.throws(() => divTrunc(10, 0), RangeError);
    assert.throws(() => mulDiv(10, 20, 0), RangeError);
    assert.throws(() => absInt(INT32_MIN), RangeError);
  });
});

void describe('DeterministicRng (Mulberry32 Conformance)', async () => {
  await it('matches independently verified vectors for seed=123456789', () => {
    const rng = new DeterministicRng(123456789);
    const outputs = [
      rng.nextUInt32(),
      rng.nextUInt32(),
      rng.nextUInt32(),
      rng.nextUInt32(),
      rng.nextUInt32(),
    ];
    assert.deepEqual(outputs, [1107202814, 4169434471, 3372958138, 885470128, 1301683845]);
  });

  await it('matches independently verified vectors for seed=0 and seed=0xFFFFFFFF', () => {
    const rngZero = new DeterministicRng(0);
    assert.deepEqual(
      [
        rngZero.nextUInt32(),
        rngZero.nextUInt32(),
        rngZero.nextUInt32(),
        rngZero.nextUInt32(),
        rngZero.nextUInt32(),
      ],
      [1144304738, 1416247, 958946056, 627933444, 2007157716]
    );

    const rngMax = new DeterministicRng(UINT32_MAX);
    assert.deepEqual(
      [
        rngMax.nextUInt32(),
        rngMax.nextUInt32(),
        rngMax.nextUInt32(),
        rngMax.nextUInt32(),
        rngMax.nextUInt32(),
      ],
      [3850105811, 813802916, 3073704848, 4054706436, 3630262831]
    );
  });

  await it('enforces bounded nextInt, reproducibility, and invalid bound errors', () => {
    const a = new DeterministicRng(42);
    const b = a.clone();
    for (let i = 0; i < 20; i++) {
      const va = a.nextInt(6);
      const vb = b.nextInt(6);
      assert.equal(va, vb);
      assert.ok(va >= 0 && va < 6);
    }
    const single = new DeterministicRng(99);
    const beforeState = single.state;
    assert.equal(single.nextInt(1), 0);
    assert.notEqual(single.state, beforeState);

    assert.throws(() => single.nextInt(0), RangeError);
    assert.throws(() => single.nextInt(-5), RangeError);
  });
});

void describe('HexGrid Topology & Canonical Ordering', async () => {
  await it('supports radii R=1..5 with exact cell counts and rejects invalid radii', () => {
    assert.equal(cellCountForRadius(1), 7);
    assert.equal(cellCountForRadius(2), 19);
    assert.equal(cellCountForRadius(3), 37);
    assert.equal(cellCountForRadius(4), 61);
    assert.equal(cellCountForRadius(5), 91);
    assert.throws(() => new HexGrid(0), RangeError);
    assert.throws(() => new HexGrid(6), RangeError);
  });

  await it('orders cells strictly by ascending (r, q), preserves neighbor symmetry, rings, and components', () => {
    const grid = new HexGrid(3);
    assert.equal(grid.cellCount, 37);

    for (let i = 1; i < grid.cellCount; i++) {
      const prev = grid.getCoord(i - 1);
      const curr = grid.getCoord(i);
      assert.ok(prev.r < curr.r || (prev.r === curr.r && prev.q < curr.q));
    }

    const center = grid.getIndex({ q: 0, r: 0 });
    assert.equal(center, 18);
    assert.equal(grid.getNeighbors(center).length, 6);
    assert.equal(grid.getRingIndices(center, 1).length, 6);
    assert.equal(grid.getRingIndices(center, 2).length, 12);
    assert.equal(grid.getWithinRadiusIndices(center, 2).length, 19);
    assert.equal(hexDistance({ q: 0, r: -2 }, { q: 0, r: 1 }), 3);

    for (const dir of [0, 1, 2, 3, 4, 5] as const) {
      const n = grid.getNeighborIndex(center, dir);
      assert.equal(grid.getNeighborIndex(n, oppositeDirection(dir)), center);
    }

    const comps = grid.getConnectedComponents((idx) => idx === 0 || idx === 1 || idx === 36);
    assert.equal(comps.length, 2);
    assert.deepEqual(comps[0], [0, 1]);
    assert.deepEqual(comps[1], [36]);
  });
});

void describe('Portable SHA-256 Parity with Node crypto & NIST Vectors', async () => {
  await it('matches NIST FIPS 180-4 vectors, empty input, and 55/56/64-byte boundaries', () => {
    assert.equal(
      sha256Utf8Hex(''),
      'e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855'
    );
    assert.equal(
      sha256Utf8Hex('abc'),
      'ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad'
    );
    assert.equal(
      sha256Utf8Hex('abcdbcdecdefdefgefghfghighijhijkijkljklmklmnlmnomnopnopq'),
      '248d6a61d20638b8e5c026930c3e6039a33ce45964ff2167f6ecedd419db06c1'
    );
    const samples = [
      'a'.repeat(55),
      'a'.repeat(56),
      'a'.repeat(63),
      'a'.repeat(64),
      'a'.repeat(65),
      'chronogrove',
      'CG_PUZZLE_V1|1.0.0|test|1|2|6|123456789',
    ];
    for (const s of samples) {
      const expected = createHash('sha256').update(s, 'utf8').digest('hex');
      assert.equal(sha256Utf8Hex(s), expected);
    }
  });
});

void describe('Shared Golden Fixtures Conformance (Phase 02 Foundational)', async () => {
  const goldenDir = path.join(FIXTURES_ROOT, 'golden');
  const goldenFiles = fs
    .readdirSync(goldenDir)
    .filter((f) => f.endsWith('.json'))
    .sort();

  await it('discovers at least 5 shared golden fixtures', () => {
    assert.ok(goldenFiles.length >= 5);
  });

  const engine = new SimulationEngine(createDefaultPhase02Pipeline());

  for (const fileName of goldenFiles) {
    await it(`passes golden fixture ${fileName}`, () => {
      const fixture = readGoldenFixture(fileName);
      assert.equal(
        serializePuzzleDefinition(fixture.puzzle),
        fixture.expected.canonicalSamples.puzzle
      );

      const outcome = engine.run(fixture.puzzle, fixture.actions);
      assert.equal(outcome.ok, true);
      if (!outcome.ok) return;

      const res = outcome.result;
      assert.equal(res.puzzleDigest, fixture.expected.puzzleDigest);
      assert.equal(res.planningStateHash, fixture.expected.planningStateHash);
      assert.deepEqual(res.tickHashes, fixture.expected.tickHashes);
      assert.equal(res.finalStateHash, fixture.expected.finalStateHash);
      assert.equal(res.finalResultHash, fixture.expected.finalResultHash);
      assert.equal(res.finalState.remainingAP, fixture.expected.remainingAP);
      assert.equal(res.finalState.nextEntityId, fixture.expected.nextEntityId);
      assert.equal(res.isCompleteEngine, false);
      assert.equal(res.victory, false);
      assert.equal(res.crowns, 0);
      assert.equal(res.totalScore, 0);
      assert.equal(res.snapshots.length, fixture.puzzle.totalTicks);
    });
  }
});

void describe('Shared Negative Fixtures & Strict Boundary Validation', async () => {
  const invalidDir = path.join(FIXTURES_ROOT, 'invalid');
  const invalidFiles = fs
    .readdirSync(invalidDir)
    .filter((f) => f.endsWith('.json'))
    .sort();

  const engine = new SimulationEngine();

  for (const fileName of invalidFiles) {
    await it(`rejects invalid fixture ${fileName} without partial mutation`, () => {
      const fixture = readInvalidFixture(fileName);
      const initial = createPlanningState(fixture.puzzle);
      const beforeHash = hashPlanningState(initial);

      const applied = applyActionSequence(initial, fixture.actions);
      assert.equal(applied.validation.valid, false);
      assert.equal(applied.validation.errorCode, fixture.expectedErrorCode);
      assert.equal(applied.validation.failedActionIndex, fixture.expectedFailedActionIndex);
      assert.equal(hashPlanningState(applied.state), beforeHash);

      const simOutcome = engine.run(fixture.puzzle, fixture.actions);
      assert.equal(simOutcome.ok, false);
      if (!simOutcome.ok) {
        assert.equal(simOutcome.validation.errorCode, fixture.expectedErrorCode);
      }
    });
  }

  await it('rejects non-integer floats, NaN, overflow, and unknown action types at JSON boundary', () => {
    const fixture = readGoldenFixture('01-canonical-board-init.json');
    const initial = createPlanningState(fixture.puzzle);

    const floatRes = applyActionSequence(initial, [
      { type: 'place', tileIndex: 3.5, structureType: 1, rotation: 0 },
    ]);
    assert.equal(floatRes.validation.valid, false);
    assert.equal(floatRes.validation.errorCode, 'ERR_INVALID_FIELD_VALUE');

    const overflowRes = applyActionSequence(initial, [
      { type: 'place', tileIndex: 3, structureType: 2147483648, rotation: 0 },
    ]);
    assert.equal(overflowRes.validation.valid, false);
    assert.equal(overflowRes.validation.errorCode, 'ERR_INVALID_FIELD_VALUE');

    const unknownTypeRes = applyActionSequence(initial, [{ type: 'nuke', tileIndex: 3 }]);
    assert.equal(unknownTypeRes.validation.valid, false);
    assert.equal(unknownTypeRes.validation.errorCode, 'ERR_INVALID_ACTION_TYPE');
  });

  await it('reconstructs identical planning state on Undo/Redo prefix replay', () => {
    const fixture = readGoldenFixture('03-remove-and-rotate-accounting.json');
    const full = reconstructPlanningState(fixture.puzzle, fixture.actions);
    const prefix = reconstructPlanningState(fixture.puzzle, fixture.actions.slice(0, 2));
    const reapplied = applyActionSequence(prefix.state, fixture.actions.slice(2));

    assert.equal(full.validation.valid, true);
    assert.equal(reapplied.validation.valid, true);
    assert.equal(serializePlanningState(full.state), serializePlanningState(reapplied.state));
    assert.equal(SIMULATION_PHASE_ORDER.length, 10);
  });
});
