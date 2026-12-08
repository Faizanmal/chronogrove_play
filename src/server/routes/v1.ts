import { Hono } from 'hono';
import { context, reddit } from '@devvit/web/server';
import type { PlayerAction } from '../../shared/simulation/index.ts';
import { ChronogroveBackendService } from '../core/chronogroveService.ts';
import { getUtcDateKey, listAvailablePuzzles } from '../core/dailyContentService.ts';
import { createDevvitRedisStore } from '../core/storageAdapter.ts';

export const v1 = new Hono();

const service = new ChronogroveBackendService(createDevvitRedisStore());

function isRecord(val: unknown): val is Record<string, unknown> {
  return typeof val === 'object' && val !== null;
}

function parseActionsArray(raw: unknown): PlayerAction[] | null {
  if (!Array.isArray(raw)) return null;
  const out: PlayerAction[] = [];
  for (const item of raw) {
    if (!isRecord(item)) return null;
    if (typeof item['type'] !== 'string' || typeof item['tileIndex'] !== 'number') return null;
    out.push({
      type: item['type'] === 'place' || item['type'] === 'remove' || item['type'] === 'rotate' || item['type'] === 'carve'
        ? item['type']
        : 'place',
      tileIndex: item['tileIndex'],
      structureType: typeof item['structureType'] === 'number' ? item['structureType'] : 0,
      rotation: typeof item['rotation'] === 'number' ? item['rotation'] : 0,
    });
  }
  return out;
}

async function resolveIdentity(): Promise<{ readonly userId: string; readonly username: string }> {
  const userId = context.userId ?? '';
  const username = (await reddit.getCurrentUsername()) ?? '';
  return { userId, username };
}

v1.get('/daily/today', async (c) => {
  const dateKey = getUtcDateKey();
  const daily = await service.getDailyChallenge(dateKey);
  const { userId, username } = await resolveIdentity();
  const draft = userId ? await service.loadPlanningDraft(userId, dateKey) : [];
  const streak = userId ? await service.getUserStreak(userId) : { currentStreak: 0, lastDateKey: '' };
  const tallies = await service.getCouncilTallies(dateKey);

  const availableDigests: Record<string, string> = {};
  for (const p of listAvailablePuzzles()) {
    availableDigests[p.puzzleId] = p.puzzleDigest;
  }

  return c.json({
    ok: true,
    dateKey: daily.dateKey,
    user: { authenticated: Boolean(userId), username: username || 'Guest' },
    streak,
    puzzleRecord: daily.puzzleRecord,
    availableDigests,
    savedDraft: draft,
    worldState: daily.worldState,
    councilDirectives: daily.councilDirectives,
    councilTallies: tallies,
  });
});

v1.post('/session/draft', async (c) => {
  const { userId } = await resolveIdentity();
  const body: unknown = await c.req.json();
  if (!isRecord(body)) {
    return c.json({ ok: false, errorCode: 'ERR_INVALID_BODY', message: 'JSON object required.' }, 400);
  }
  const actions = parseActionsArray(body['actions']);
  if (!actions) {
    return c.json({ ok: false, errorCode: 'ERR_INVALID_ACTIONS', message: 'Valid actions[] required.' }, 400);
  }
  const dateKey = typeof body['dateKey'] === 'string' ? body['dateKey'] : getUtcDateKey();
  const res = await service.savePlanningDraft(userId, dateKey, actions);
  if (!res.ok) return c.json(res, res.status === 401 ? 401 : 400);
  return c.json(res);
});

v1.post('/solutions/submit', async (c) => {
  const { userId, username } = await resolveIdentity();
  const body: unknown = await c.req.json();
  if (!isRecord(body)) {
    return c.json({ ok: false, errorCode: 'ERR_INVALID_BODY', message: 'JSON object required.' }, 400);
  }
  const actions = parseActionsArray(body['actions']);
  if (
    !actions ||
    typeof body['puzzleId'] !== 'string' ||
    typeof body['puzzleDigest'] !== 'string' ||
    typeof body['rulesVersion'] !== 'string'
  ) {
    return c.json({ ok: false, errorCode: 'ERR_INVALID_SUBMISSION', message: 'Missing required submission fields.' }, 400);
  }

  const dateKey = typeof body['dateKey'] === 'string' ? body['dateKey'] : getUtcDateKey();
  const res = await service.submitSolution(userId, username, {
    dateKey,
    puzzleId: body['puzzleId'],
    puzzleDigest: body['puzzleDigest'],
    rulesVersion: body['rulesVersion'],
    actions,
    assisted: body['assisted'] === true,
    shareToGallery: body['shareToGallery'] !== false,
    parentSolutionId: typeof body['parentSolutionId'] === 'string' ? body['parentSolutionId'] : undefined,
  });

  if (!res.ok) {
    return c.json(res, res.status === 401 ? 401 : res.status === 404 ? 404 : 400);
  }
  return c.json(res);
});

v1.get('/leaderboard', async (c) => {
  const dateKey = c.req.query('dateKey') ?? getUtcDateKey();
  const boards = await service.getLeaderboards(dateKey, 25);
  return c.json({ ok: true, dateKey, ...boards });
});

v1.get('/gallery', async (c) => {
  const { userId } = await resolveIdentity();
  const dateKey = c.req.query('dateKey') ?? getUtcDateKey();
  const optIn = c.req.query('optIn') === 'true';
  const res = await service.getCommunityGallery(userId, dateKey, optIn);
  if (!res.ok) return c.json(res, 403);
  return c.json(res);
});

v1.post('/council/vote', async (c) => {
  const { userId } = await resolveIdentity();
  const body: unknown = await c.req.json();
  if (!isRecord(body) || typeof body['directiveId'] !== 'string') {
    return c.json({ ok: false, errorCode: 'ERR_INVALID_BODY', message: 'directiveId required.' }, 400);
  }
  const dateKey = typeof body['dateKey'] === 'string' ? body['dateKey'] : getUtcDateKey();
  const res = await service.submitCouncilVote(userId, dateKey, body['directiveId']);
  if (!res.ok) {
    return c.json(res, res.status === 401 ? 401 : res.status === 409 ? 409 : 400);
  }
  return c.json(res);
});

v1.get('/world/state', async (c) => {
  const state = await service.getWorldState();
  return c.json({ ok: true, worldState: state });
});
