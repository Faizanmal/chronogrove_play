import {
  CURRENT_RULES_VERSION,
  MAX_ACTIONS,
  SimulationEngine,
  type PlayerAction,
} from '../../shared/simulation/index.ts';
import {
  computeCalibratedCrowns,
  getPuzzleById,
  selectDailyPuzzleForDate,
  type DailyPuzzleRecord,
} from './dailyContentService.ts';
import type { KeyValueStore, SortedEntry } from './storageAdapter.ts';

export type CouncilDirectiveOption = {
  readonly id: string;
  readonly label: string;
  readonly description: string;
  readonly compatibleCrisisFamily: string;
};

export const COUNCIL_DIRECTIVES: readonly CouncilDirectiveOption[] = [
  {
    id: 'directive_hydro_focus',
    label: 'Watershed Renewal',
    description: 'Prioritize drought and watershed restoration challenges tomorrow.',
    compatibleCrisisFamily: 'drought',
  },
  {
    id: 'directive_firebreak_watch',
    label: 'Ember Watch',
    description: 'Focus the archipelago on wildfire containment and windbreaks tomorrow.',
    compatibleCrisisFamily: 'wildfire',
  },
  {
    id: 'directive_skybridge_expedition',
    label: 'Archipelago Link',
    description: 'Launch an inter-island SkyBridge reconnection expedition tomorrow.',
    compatibleCrisisFamily: 'inter_island',
  },
];

export type VerifiedSubmissionRecord = {
  readonly solutionId: string;
  readonly userId: string;
  readonly username: string;
  readonly dateKey: string;
  readonly puzzleId: string;
  readonly puzzleDigest: string;
  readonly rulesVersion: string;
  readonly victory: boolean;
  readonly totalScore: number;
  readonly crowns: number;
  readonly usedAP: number;
  readonly finalStateHash: string;
  readonly finalResultHash: string;
  readonly actions: readonly PlayerAction[];
  readonly isRemix: boolean;
  readonly assisted: boolean;
  readonly parentSolutionId: string | null;
  readonly rootSolutionId: string | null;
  readonly originalCreator: string | null;
  readonly scoreDelta: number;
  readonly submittedAtUtc: string;
};

export type WorldStateRecord = {
  readonly worldVersion: number;
  readonly lastRolloverDate: string;
  readonly activeDirectiveId: string;
  readonly totalRestorations: number;
  readonly chronicle: readonly {
    readonly dateKey: string;
    readonly winningDirectiveId: string;
    readonly restorations: number;
  }[];
};

export type SubmitSolutionInput = {
  readonly dateKey: string;
  readonly puzzleId: string;
  readonly puzzleDigest: string;
  readonly rulesVersion: string;
  readonly actions: readonly PlayerAction[];
  readonly assisted?: boolean;
  readonly shareToGallery?: boolean;
  readonly parentSolutionId?: string;
};

export type ServiceResult<T> =
  | { readonly ok: true; readonly data: T }
  | { readonly ok: false; readonly status: number; readonly errorCode: string; readonly message: string };

const KEY_PREFIX = 'cg:v1';

export class ChronogroveBackendService {
  private readonly _store: KeyValueStore;
  private readonly _engine: SimulationEngine;

  constructor(store: KeyValueStore) {
    this._store = store;
    this._engine = new SimulationEngine();
  }

  public async getWorldState(): Promise<WorldStateRecord> {
    const raw = await this._store.get(`${KEY_PREFIX}:world:state`);
    if (raw) {
      const parsed: unknown = JSON.parse(raw);
      if (isWorldStateRecord(parsed)) {
        return parsed;
      }
    }
    return {
      worldVersion: 1,
      lastRolloverDate: '',
      activeDirectiveId: '',
      totalRestorations: 0,
      chronicle: [],
    };
  }

  public async getDailyChallenge(dateKey: string): Promise<{
    readonly dateKey: string;
    readonly puzzleRecord: DailyPuzzleRecord;
    readonly worldState: WorldStateRecord;
    readonly councilDirectives: readonly CouncilDirectiveOption[];
  }> {
    const worldState = await this.getWorldState();
    const directiveForDay =
      worldState.lastRolloverDate === dateKey ? worldState.activeDirectiveId : undefined;
    const puzzleRecord = selectDailyPuzzleForDate(dateKey, directiveForDay);
    return {
      dateKey,
      puzzleRecord,
      worldState,
      councilDirectives: COUNCIL_DIRECTIVES,
    };
  }

  public async savePlanningDraft(
    userId: string,
    dateKey: string,
    actions: readonly PlayerAction[]
  ): Promise<ServiceResult<{ readonly savedCount: number }>> {
    if (!userId) {
      return { ok: false, status: 401, errorCode: 'ERR_UNAUTHENTICATED', message: 'Reddit user identity required.' };
    }
    if (!Array.isArray(actions) || actions.length > MAX_ACTIONS) {
      return { ok: false, status: 400, errorCode: 'ERR_ACTION_LIMIT_EXCEEDED', message: `Actions must be <= ${MAX_ACTIONS}.` };
    }
    await this._store.set(`${KEY_PREFIX}:draft:${dateKey}:${userId}`, JSON.stringify(actions));
    return { ok: true, data: { savedCount: actions.length } };
  }

  public async loadPlanningDraft(userId: string, dateKey: string): Promise<readonly PlayerAction[]> {
    const raw = await this._store.get(`${KEY_PREFIX}:draft:${dateKey}:${userId}`);
    if (!raw) return [];
    const parsed: unknown = JSON.parse(raw);
    return Array.isArray(parsed) ? parsed.filter(isPlayerAction) : [];
  }

  public async submitSolution(
    userId: string,
    username: string,
    input: SubmitSolutionInput
  ): Promise<ServiceResult<VerifiedSubmissionRecord>> {
    if (!userId || !username) {
      return { ok: false, status: 401, errorCode: 'ERR_UNAUTHENTICATED', message: 'Native Reddit identity required.' };
    }
    if (input.rulesVersion !== CURRENT_RULES_VERSION) {
      return {
        ok: false,
        status: 400,
        errorCode: 'ERR_UNSUPPORTED_RULES_VERSION',
        message: `Expected rulesVersion ${CURRENT_RULES_VERSION}, got ${input.rulesVersion}.`,
      };
    }
    if (!Array.isArray(input.actions) || input.actions.length > MAX_ACTIONS) {
      return {
        ok: false,
        status: 400,
        errorCode: 'ERR_ACTION_LIMIT_EXCEEDED',
        message: `Replay actions must be <= ${MAX_ACTIONS}.`,
      };
    }

    const { puzzleRecord: dailyRecord } = await this.getDailyChallenge(input.dateKey);
    const puzzleRecord =
      input.puzzleId === dailyRecord.puzzleId ? dailyRecord : getPuzzleById(input.puzzleId);
    if (!puzzleRecord) {
      return {
        ok: false,
        status: 400,
        errorCode: 'ERR_PUZZLE_MISMATCH',
        message: `Expected daily puzzle ${dailyRecord.puzzleId}, got ${input.puzzleId}.`,
      };
    }
    if (input.puzzleDigest !== puzzleRecord.puzzleDigest) {
      return {
        ok: false,
        status: 400,
        errorCode: 'ERR_TAMPERED_PUZZLE_DIGEST',
        message: 'Puzzle digest does not match authoritative server definition.',
      };
    }

    // Validate Remix parent ancestry if parentSolutionId is provided
    let isRemix = false;
    let parentSolutionId: string | null = null;
    let rootSolutionId: string | null = null;
    let originalCreator: string | null = null;
    let parentScore = 0;

    if (input.parentSolutionId) {
      const parentRaw = await this._store.hGet(`${KEY_PREFIX}:solutions:${input.dateKey}`, input.parentSolutionId);
      if (!parentRaw) {
        return {
          ok: false,
          status: 404,
          errorCode: 'ERR_PARENT_SOLUTION_NOT_FOUND',
          message: `Parent solution ${input.parentSolutionId} not found for ${input.dateKey}.`,
        };
      }
      const parentParsed: unknown = JSON.parse(parentRaw);
      if (!isVerifiedSubmissionRecord(parentParsed) || parentParsed.puzzleId !== puzzleRecord.puzzleId) {
        return {
          ok: false,
          status: 400,
          errorCode: 'ERR_CROSS_PUZZLE_REMIX_FORBIDDEN',
          message: 'Cannot remix a solution belonging to a different puzzle.',
        };
      }
      isRemix = true;
      parentSolutionId = parentParsed.solutionId;
      rootSolutionId = parentParsed.rootSolutionId ?? parentParsed.solutionId;
      originalCreator = parentParsed.originalCreator ?? parentParsed.username;
      parentScore = parentParsed.totalScore;
    }

    // Authoritative server-side deterministic simulation replay (NEVER trust client score or victory!)
    const outcome = this._engine.run(puzzleRecord.puzzle, input.actions, {
      captureHashes: true,
      captureSnapshots: false,
      captureTelemetry: false,
    });

    if (!outcome.ok) {
      return {
        ok: false,
        status: 400,
        errorCode: outcome.validation.errorCode,
        message: outcome.validation.message,
      };
    }

    const res = outcome.result;
    const crowns = computeCalibratedCrowns(res.victory, res.totalScore, puzzleRecord.crownThresholds);
    const usedAP = input.actions.length;
    const assisted = Boolean(input.assisted) || isRemix;

    // Idempotent deterministic solution ID per user + date + finalResultHash
    const solutionId = `${input.dateKey}_${userId}_${res.finalResultHash.slice(0, 10)}`;
    const existingRaw = await this._store.hGet(`${KEY_PREFIX}:solutions:${input.dateKey}`, solutionId);
    if (existingRaw) {
      const existing: unknown = JSON.parse(existingRaw);
      if (isVerifiedSubmissionRecord(existing)) {
        return { ok: true, data: existing };
      }
    }

    const record: VerifiedSubmissionRecord = {
      solutionId,
      userId,
      username,
      dateKey: input.dateKey,
      puzzleId: puzzleRecord.puzzleId,
      puzzleDigest: puzzleRecord.puzzleDigest,
      rulesVersion: CURRENT_RULES_VERSION,
      victory: res.victory,
      totalScore: res.totalScore,
      crowns,
      usedAP,
      finalStateHash: res.finalStateHash,
      finalResultHash: res.finalResultHash,
      actions: input.actions,
      isRemix,
      assisted,
      parentSolutionId,
      rootSolutionId,
      originalCreator,
      scoreDelta: isRemix ? res.totalScore - parentScore : 0,
      submittedAtUtc: new Date().toISOString(),
    };

    if (res.victory) {
      await this._store.hSet(`${KEY_PREFIX}:solutions:${input.dateKey}`, solutionId, JSON.stringify(record));
      await this._store.hSet(`${KEY_PREFIX}:completed:${input.dateKey}`, userId, solutionId);

      // Dual leaderboards: Independent vs Remixed/Assisted
      const lbKey = assisted
        ? `${KEY_PREFIX}:lb:remixed:${input.dateKey}`
        : `${KEY_PREFIX}:lb:independent:${input.dateKey}`;
      await this._store.zAdd(lbKey, res.totalScore, `${username}|${solutionId}`);

      if (input.shareToGallery !== false) {
        await this._store.hSet(`${KEY_PREFIX}:gallery:${input.dateKey}`, solutionId, JSON.stringify(record));
      }

      await this.incrementUserStreak(userId, input.dateKey);
    }

    return { ok: true, data: record };
  }

  public async getLeaderboards(
    dateKey: string,
    limit = 20
  ): Promise<{ readonly independent: readonly SortedEntry[]; readonly remixed: readonly SortedEntry[] }> {
    const [independent, remixed] = await Promise.all([
      this._store.zRangeDesc(`${KEY_PREFIX}:lb:independent:${dateKey}`, limit),
      this._store.zRangeDesc(`${KEY_PREFIX}:lb:remixed:${dateKey}`, limit),
    ]);
    return { independent, remixed };
  }

  public async getCommunityGallery(
    userId: string,
    dateKey: string,
    explicitSpoilerOptIn: boolean
  ): Promise<ServiceResult<readonly VerifiedSubmissionRecord[]>> {
    const completed = await this._store.hGet(`${KEY_PREFIX}:completed:${dateKey}`, userId);
    if (!completed && !explicitSpoilerOptIn) {
      return {
        ok: false,
        status: 403,
        errorCode: 'ERR_SPOILER_LOCKED',
        message: 'Complete today’s puzzle or opt in to unlock the Community Solution Gallery.',
      };
    }

    const rawAll = await this._store.hGetAll(`${KEY_PREFIX}:gallery:${dateKey}`);
    const list: VerifiedSubmissionRecord[] = [];
    for (const val of Object.values(rawAll)) {
      const parsed: unknown = JSON.parse(val);
      if (isVerifiedSubmissionRecord(parsed)) {
        list.push(parsed);
      }
    }
    list.sort((a, b) => b.totalScore - a.totalScore);
    return { ok: true, data: list };
  }

  public async submitCouncilVote(
    userId: string,
    dateKey: string,
    directiveId: string
  ): Promise<ServiceResult<{ readonly directiveId: string; readonly tallies: Record<string, number> }>> {
    if (!userId) {
      return { ok: false, status: 401, errorCode: 'ERR_UNAUTHENTICATED', message: 'Reddit user identity required.' };
    }
    const valid = COUNCIL_DIRECTIVES.some((d) => d.id === directiveId);
    if (!valid) {
      return { ok: false, status: 400, errorCode: 'ERR_INVALID_DIRECTIVE', message: `Unknown Council directive: ${directiveId}` };
    }

    const accepted = await this._store.hSetNx(`${KEY_PREFIX}:council:votes:${dateKey}`, userId, directiveId);
    if (!accepted) {
      return { ok: false, status: 409, errorCode: 'ERR_DUPLICATE_VOTE', message: 'You have already cast your World Council vote today.' };
    }

    const tallies = await this.getCouncilTallies(dateKey);
    return { ok: true, data: { directiveId, tallies } };
  }

  public async getCouncilTallies(dateKey: string): Promise<Record<string, number>> {
    const votes = await this._store.hGetAll(`${KEY_PREFIX}:council:votes:${dateKey}`);
    const tallies: Record<string, number> = {};
    for (const d of COUNCIL_DIRECTIVES) {
      tallies[d.id] = 0;
    }
    for (const dirId of Object.values(votes)) {
      if (dirId in tallies) {
        tallies[dirId] = (tallies[dirId] ?? 0) + 1;
      }
    }
    return tallies;
  }

  /**
   * Idempotent daily rollover: resolves Council vote with deterministic tie-breaking,
   * updates WorldState version & Chronicle, and binds nextDateKey's compatible challenge.
   */
  public async resolveDailyRollover(
    completedDateKey: string,
    nextDateKey: string
  ): Promise<{ readonly alreadyApplied: boolean; readonly worldState: WorldStateRecord }> {
    const lockKey = `${KEY_PREFIX}:rollover:${completedDateKey}->${nextDateKey}`;
    const existing = await this._store.get(lockKey);
    if (existing) {
      return { alreadyApplied: true, worldState: await this.getWorldState() };
    }

    const tallies = await this.getCouncilTallies(completedDateKey);
    let winningId = COUNCIL_DIRECTIVES[0]!.id;
    let bestCount = -1;
    // Deterministic tie-breaking by canonical directive order
    for (const d of COUNCIL_DIRECTIVES) {
      const c = tallies[d.id] ?? 0;
      if (c > bestCount) {
        bestCount = c;
        winningId = d.id;
      }
    }

    const completedUsers = await this._store.hGetAll(`${KEY_PREFIX}:completed:${completedDateKey}`);
    const restorations = Object.keys(completedUsers).length;
    const prev = await this.getWorldState();

    const nextState: WorldStateRecord = {
      worldVersion: prev.worldVersion + 1,
      lastRolloverDate: nextDateKey,
      activeDirectiveId: winningId,
      totalRestorations: prev.totalRestorations + restorations,
      chronicle: [
        ...prev.chronicle.slice(-29),
        { dateKey: completedDateKey, winningDirectiveId: winningId, restorations },
      ],
    };

    await this._store.set(`${KEY_PREFIX}:world:state`, JSON.stringify(nextState));
    await this._store.set(lockKey, new Date().toISOString());
    return { alreadyApplied: false, worldState: nextState };
  }

  public async getUserStreak(userId: string): Promise<{ readonly currentStreak: number; readonly lastDateKey: string }> {
    const raw = await this._store.get(`${KEY_PREFIX}:streak:${userId}`);
    if (!raw) return { currentStreak: 0, lastDateKey: '' };
    const parsed: unknown = JSON.parse(raw);
    if (
      typeof parsed === 'object' &&
      parsed !== null &&
      'currentStreak' in parsed &&
      typeof parsed.currentStreak === 'number' &&
      'lastDateKey' in parsed &&
      typeof parsed.lastDateKey === 'string'
    ) {
      return { currentStreak: parsed.currentStreak, lastDateKey: parsed.lastDateKey };
    }
    return { currentStreak: 0, lastDateKey: '' };
  }

  private async incrementUserStreak(userId: string, dateKey: string): Promise<void> {
    const prev = await this.getUserStreak(userId);
    if (prev.lastDateKey === dateKey) return;
    await this._store.set(
      `${KEY_PREFIX}:streak:${userId}`,
      JSON.stringify({ currentStreak: prev.currentStreak + 1, lastDateKey: dateKey })
    );
  }
}

function isPlayerAction(val: unknown): val is PlayerAction {
  if (typeof val !== 'object' || val === null) return false;
  return 'type' in val && typeof val.type === 'string' && 'tileIndex' in val && typeof val.tileIndex === 'number';
}

function isVerifiedSubmissionRecord(val: unknown): val is VerifiedSubmissionRecord {
  if (typeof val !== 'object' || val === null) return false;
  return (
    'solutionId' in val &&
    typeof val.solutionId === 'string' &&
    'puzzleId' in val &&
    typeof val.puzzleId === 'string' &&
    'totalScore' in val &&
    typeof val.totalScore === 'number'
  );
}

function isWorldStateRecord(val: unknown): val is WorldStateRecord {
  if (typeof val !== 'object' || val === null) return false;
  return (
    'worldVersion' in val &&
    typeof val.worldVersion === 'number' &&
    'lastRolloverDate' in val &&
    typeof val.lastRolloverDate === 'string'
  );
}
