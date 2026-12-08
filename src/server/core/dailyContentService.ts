import {
  CURRENT_RULES_VERSION,
  hashPuzzleDefinition,
  type PuzzleDefinition,
} from '../../shared/simulation/index.ts';
import parchedTerraceJson from '../../../shared-fixtures/puzzles/01-the-parched-terrace.json' with { type: 'json' };
import emberwindRidgeJson from '../../../shared-fixtures/puzzles/02-emberwind-ridge.json' with { type: 'json' };
import splitMeridianJson from '../../../shared-fixtures/puzzles/03-the-split-meridian.json' with { type: 'json' };

export type CrownThresholds = {
  readonly mode: 'calibrated_v1' | 'global';
  readonly crown1: number;
  readonly crown2: number;
  readonly crown3: number;
};

export type DailyPuzzleRecord = {
  readonly puzzleId: string;
  readonly title: string;
  readonly crisisFamily: string;
  readonly difficultyTier: string;
  readonly dispatch: string;
  readonly rulesVersion: string;
  readonly puzzleDigest: string;
  readonly crownThresholds: CrownThresholds;
  readonly puzzle: PuzzleDefinition;
};

export function computeCalibratedCrowns(
  victory: boolean,
  totalScore: number,
  thresholds: CrownThresholds
): number {
  if (!victory) return 0;
  if (totalScore >= thresholds.crown3) return 3;
  if (totalScore >= thresholds.crown2) return 2;
  if (totalScore >= thresholds.crown1) return 1;
  return 1;
}

function isPuzzleDefinition(val: unknown): val is PuzzleDefinition {
  if (typeof val !== 'object' || val === null) return false;
  return (
    'puzzleId' in val &&
    typeof val.puzzleId === 'string' &&
    'tiles' in val &&
    Array.isArray(val.tiles) &&
    'radius' in val &&
    typeof val.radius === 'number'
  );
}

function buildRecord(
  raw: unknown,
  title: string,
  crisisFamily: string,
  difficultyTier: string,
  dispatch: string,
  crownThresholds: CrownThresholds
): DailyPuzzleRecord {
  if (!isPuzzleDefinition(raw)) {
    throw new Error(`Invalid bundled puzzle definition for ${title}`);
  }
  return {
    puzzleId: raw.puzzleId,
    title,
    crisisFamily,
    difficultyTier,
    dispatch,
    rulesVersion: CURRENT_RULES_VERSION,
    puzzleDigest: hashPuzzleDefinition(raw),
    crownThresholds,
    puzzle: raw,
  };
}

const CURATED_ROTATION: readonly DailyPuzzleRecord[] = [
  buildRecord(
    parchedTerraceJson,
    'The Parched Terrace',
    'drought',
    'Explorer',
    'Channel the Ancient Spring across sun-baked terraces before the village dries out.',
    { mode: 'calibrated_v1', crown1: 4500, crown2: 5858, crown3: 6607 }
  ),
  buildRecord(
    emberwindRidgeJson,
    'Emberwind Ridge',
    'wildfire',
    'Architect',
    'Contain wind-driven wildfire along the ridge while shielding the highland settlement.',
    { mode: 'calibrated_v1', crown1: 4500, crown2: 6572, crown3: 7418 }
  ),
  buildRecord(
    splitMeridianJson,
    'The Split Meridian',
    'inter_island',
    'Master',
    'Span the fractured chasm with SkyBridges and balance volcanic heat against permafrost.',
    { mode: 'calibrated_v1', crown1: 3835, crown2: 4687, crown3: 5276 }
  ),
];

export function getUtcDateKey(now: Date = new Date()): string {
  const y = now.getUTCFullYear();
  const m = String(now.getUTCMonth() + 1).padStart(2, '0');
  const d = String(now.getUTCDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

export function selectDailyPuzzleForDate(
  dateKey: string,
  directiveOverride?: string
): DailyPuzzleRecord {
  if (directiveOverride === 'directive_hydro_focus') {
    return CURATED_ROTATION[0]!;
  }
  if (directiveOverride === 'directive_firebreak_watch') {
    return CURATED_ROTATION[1]!;
  }
  if (directiveOverride === 'directive_skybridge_expedition') {
    return CURATED_ROTATION[2]!;
  }

  // Deterministic day index from YYYY-MM-DD
  let hash = 0;
  for (let i = 0; i < dateKey.length; i++) {
    hash = (hash * 31 + dateKey.charCodeAt(i)) | 0;
  }
  const idx = Math.abs(hash) % CURATED_ROTATION.length;
  return CURATED_ROTATION[idx]!;
}

export function getPuzzleById(puzzleId: string): DailyPuzzleRecord | undefined {
  return CURATED_ROTATION.find((p) => p.puzzleId === puzzleId);
}

export function listAvailablePuzzles(): readonly DailyPuzzleRecord[] {
  return CURATED_ROTATION;
}
