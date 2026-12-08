import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { describe, it } from 'node:test';
import { CURRENT_RULES_VERSION, type PlayerAction } from '../../shared/simulation/index.ts';
import { ChronogroveBackendService } from '../core/chronogroveService.ts';
import { createInMemoryStore } from '../core/storageAdapter.ts';

function loadDevStrategy(fileName: string, key: 'strategyA' | 'strategyB'): PlayerAction[] {
  const fullPath = path.resolve(process.cwd(), 'shared-fixtures', 'solutions', fileName);
  const parsed: unknown = JSON.parse(fs.readFileSync(fullPath, 'utf8'));
  if (typeof parsed !== 'object' || parsed === null || !(key in parsed)) {
    throw new Error(`Missing ${key} in ${fileName}`);
  }
  const entry = Reflect.get(parsed, key);
  if (typeof entry !== 'object' || entry === null || !('actions' in entry)) {
    throw new Error(`Missing actions in ${fileName}.${key}`);
  }
  const actions = Reflect.get(entry, 'actions');
  if (!Array.isArray(actions)) throw new Error('Expected actions array');
  return actions;
}

void describe('Phase 07E/07F — Authoritative Devvit Backend, Remix, World Council & Rollover', async () => {
  await it('verifies authoritative replay, calibrated_v1 crowns, idempotency, and tamper rejection', async () => {
    const store = createInMemoryStore();
    const svc = new ChronogroveBackendService(store);

    // Rollover to bind Parched Terrace explicitly via directive_hydro_focus
    await svc.submitCouncilVote('u_mod', '2026-12-07', 'directive_hydro_focus');
    const roll = await svc.resolveDailyRollover('2026-12-07', '2026-12-08');
    assert.equal(roll.alreadyApplied, false);

    // Repeated rollover is strictly idempotent
    const roll2 = await svc.resolveDailyRollover('2026-12-07', '2026-12-08');
    assert.equal(roll2.alreadyApplied, true);
    assert.equal(roll2.worldState.worldVersion, roll.worldState.worldVersion);

    const daily = await svc.getDailyChallenge('2026-12-08');
    assert.equal(daily.puzzleRecord.puzzleId, 'daily-01-parched-terrace');

    const actionsA = loadDevStrategy('01-the-parched-terrace.solutions.json', 'strategyA');

    // Reject tampered puzzle digest
    const tampered = await svc.submitSolution('u_alice', 'alice', {
      dateKey: '2026-12-08',
      puzzleId: daily.puzzleRecord.puzzleId,
      puzzleDigest: '0000000000000000000000000000000000000000000000000000000000000000',
      rulesVersion: CURRENT_RULES_VERSION,
      actions: actionsA,
    });
    assert.equal(tampered.ok, false);
    if (!tampered.ok) assert.equal(tampered.errorCode, 'ERR_TAMPERED_PUZZLE_DIGEST');

    // Reject unsupported rulesVersion
    const badRules = await svc.submitSolution('u_alice', 'alice', {
      dateKey: '2026-12-08',
      puzzleId: daily.puzzleRecord.puzzleId,
      puzzleDigest: daily.puzzleRecord.puzzleDigest,
      rulesVersion: '9.9.9',
      actions: actionsA,
    });
    assert.equal(badRules.ok, false);
    if (!badRules.ok) assert.equal(badRules.errorCode, 'ERR_UNSUPPORTED_RULES_VERSION');

    // Valid authoritative submission
    const subA = await svc.submitSolution('u_alice', 'alice', {
      dateKey: '2026-12-08',
      puzzleId: daily.puzzleRecord.puzzleId,
      puzzleDigest: daily.puzzleRecord.puzzleDigest,
      rulesVersion: CURRENT_RULES_VERSION,
      actions: actionsA,
    });
    assert.equal(subA.ok, true);
    if (!subA.ok) return;
    assert.equal(subA.data.victory, true);
    assert.equal(subA.data.totalScore, 5999);
    assert.equal(subA.data.crowns, 2); // calibrated_v1: 5999 >= crown2(5858) < crown3(6607)

    // Duplicate submission returns identical idempotent record
    const dupA = await svc.submitSolution('u_alice', 'alice', {
      dateKey: '2026-12-08',
      puzzleId: daily.puzzleRecord.puzzleId,
      puzzleDigest: daily.puzzleRecord.puzzleDigest,
      rulesVersion: CURRENT_RULES_VERSION,
      actions: actionsA,
    });
    assert.equal(dupA.ok, true);
    if (dupA.ok) assert.equal(dupA.data.solutionId, subA.data.solutionId);

    // Spoiler lock enforced for u_bob before completing or opting in
    const locked = await svc.getCommunityGallery('u_bob', '2026-12-08', false);
    assert.equal(locked.ok, false);
    if (!locked.ok) assert.equal(locked.errorCode, 'ERR_SPOILER_LOCKED');

    // Unlocked after explicit opt-in
    const unlocked = await svc.getCommunityGallery('u_bob', '2026-12-08', true);
    assert.equal(unlocked.ok, true);
    if (unlocked.ok) assert.equal(unlocked.data.length, 1);

    // Remix by u_bob preserves ancestry and posts to separate Remixed leaderboard
    const actionsB = loadDevStrategy('01-the-parched-terrace.solutions.json', 'strategyB');
    const remix = await svc.submitSolution('u_bob', 'bob', {
      dateKey: '2026-12-08',
      puzzleId: daily.puzzleRecord.puzzleId,
      puzzleDigest: daily.puzzleRecord.puzzleDigest,
      rulesVersion: CURRENT_RULES_VERSION,
      actions: actionsB,
      parentSolutionId: subA.data.solutionId,
    });
    assert.equal(remix.ok, true);
    if (!remix.ok) return;
    assert.equal(remix.data.isRemix, true);
    assert.equal(remix.data.originalCreator, 'alice');
    assert.equal(remix.data.parentSolutionId, subA.data.solutionId);

    const lbs = await svc.getLeaderboards('2026-12-08');
    assert.equal(lbs.independent.length, 1);
    assert.equal(lbs.remixed.length, 1);

    // World Council duplicate vote prevention
    const v1 = await svc.submitCouncilVote('u_alice', '2026-12-08', 'directive_firebreak_watch');
    assert.equal(v1.ok, true);
    const v2 = await svc.submitCouncilVote('u_alice', '2026-12-08', 'directive_skybridge_expedition');
    assert.equal(v2.ok, false);
    if (!v2.ok) assert.equal(v2.errorCode, 'ERR_DUPLICATE_VOTE');

    // Draft save & resume + streak
    await svc.savePlanningDraft('u_alice', '2026-12-08', actionsA);
    const draft = await svc.loadPlanningDraft('u_alice', '2026-12-08');
    assert.equal(draft.length, actionsA.length);
    const streak = await svc.getUserStreak('u_alice');
    assert.equal(streak.currentStreak, 1);
  });
});
