import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { describe, it } from 'node:test';
import {
  hashPuzzleDefinition,
  SimulationEngine,
  type PlayerAction,
  type PuzzleDefinition,
} from '../../shared/simulation/index.ts';

const REPO_ROOT = process.cwd();
const CONTENT_DIR = path.join(REPO_ROOT, 'content');
const PRIVATE_EVIDENCE_DIR = path.join(REPO_ROOT, 'tools/puzzle_gen/private_evidence');

const FORBIDDEN_PLAYER_KEYS = new Set([
  'winningActions',
  'verifiedSolutions',
  'solverLogs',
  'paretoSolutions',
  'privateEvidence',
  'referenceActions',
]);

function scanNoForbiddenKeys(obj: unknown, fileLabel: string): void {
  if (Array.isArray(obj)) {
    for (const item of obj) scanNoForbiddenKeys(item, fileLabel);
    return;
  }
  if (typeof obj === 'object' && obj !== null) {
    for (const [k, v] of Object.entries(obj)) {
      assert.ok(
        !FORBIDDEN_PLAYER_KEYS.has(k),
        `Solution leakage detected in ${fileLabel}: forbidden key "${k}"`
      );
      scanNoForbiddenKeys(v, fileLabel);
    }
  }
}

void describe('Phase 04 — Verified Content Catalogue, Manifest & Zero Solution Leakage', async () => {
  await it('verifies zero private solution leakage across all player-facing content/ JSON files', () => {
    const manifestPath = path.join(CONTENT_DIR, 'manifests/catalogue.manifest.json');
    assert.ok(fs.existsSync(manifestPath), 'catalogue.manifest.json must exist');

    const walk = (dir: string): string[] => {
      const out: string[] = [];
      for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
        const full = path.join(dir, entry.name);
        if (entry.isDirectory()) out.push(...walk(full));
        else if (entry.name.endsWith('.json')) out.push(full);
      }
      return out;
    };

    const files = walk(CONTENT_DIR);
    assert.ok(files.length >= 10, `Expected >= 10 content files, found ${files.length}`);
    for (const file of files) {
      const parsed: unknown = JSON.parse(fs.readFileSync(file, 'utf8'));
      scanNoForbiddenKeys(parsed, path.relative(REPO_ROOT, file));
    }
  });

  await it('authoritatively replays every published puzzle in catalogue.manifest.json against private winning evidence', () => {
    const manifest = JSON.parse(
      fs.readFileSync(path.join(CONTENT_DIR, 'manifests/catalogue.manifest.json'), 'utf8')
    ) as {
      count: number;
      puzzles: Array<{ puzzleId: string; puzzleDigest: string; crisisFamily: string }>;
    };

    assert.equal(manifest.count, manifest.puzzles.length);
    assert.ok(manifest.count >= 1, 'Catalogue must contain verified puzzles');

    const engine = new SimulationEngine();
    for (const entry of manifest.puzzles) {
      const playerDoc = JSON.parse(
        fs.readFileSync(path.join(CONTENT_DIR, 'puzzles', `${entry.puzzleId}.json`), 'utf8')
      ) as { puzzle: PuzzleDefinition };
      const evidenceDoc = JSON.parse(
        fs.readFileSync(
          path.join(PRIVATE_EVIDENCE_DIR, `${entry.puzzleId}.evidence.json`),
          'utf8'
        )
      ) as {
        verifiedSolutions: Array<{
          actions: PlayerAction[];
          totalScore: number;
          finalResultHash: string;
        }>;
      };

      assert.equal(hashPuzzleDefinition(playerDoc.puzzle), entry.puzzleDigest);

      // Zero-action must fail
      const r0 = engine.run(playerDoc.puzzle, [], { captureHashes: false, captureSnapshots: false });
      assert.equal(r0.ok, true);
      if (r0.ok) assert.equal(r0.result.victory, false);

      // Top verified solution must win with identical authoritative hash
      const best = evidenceDoc.verifiedSolutions[0];
      assert.ok(best, `Missing verified solution for ${entry.puzzleId}`);
      const rBest = engine.run(playerDoc.puzzle, best.actions, {
        captureHashes: true,
        captureSnapshots: false,
      });
      assert.equal(rBest.ok, true);
      if (rBest.ok) {
        assert.equal(rBest.result.victory, true);
        assert.equal(rBest.result.totalScore, best.totalScore);
        assert.equal(rBest.result.finalResultHash, best.finalResultHash);
      }
    }
  });

  await it('verifies 30-day launch calendar and 14 emergency fallbacks are disjoint and valid', () => {
    const cal = JSON.parse(
      fs.readFileSync(path.join(CONTENT_DIR, 'calendars/launch-30-days.json'), 'utf8')
    ) as { days: number; schedule: Array<{ day: number; puzzleId: string }> };
    const fb = JSON.parse(
      fs.readFileSync(path.join(CONTENT_DIR, 'fallback/emergency-14.json'), 'utf8')
    ) as { count: number; puzzles: Array<{ puzzleId: string }> };

    assert.equal(cal.days, 30);
    assert.equal(fb.count, 14);
    const calIds = new Set(cal.schedule.map((e) => e.puzzleId));
    assert.equal(calIds.size, 30);
    for (const f of fb.puzzles) {
      assert.ok(!calIds.has(f.puzzleId), `Fallback ${f.puzzleId} overlaps launch calendar`);
    }
  });
});
