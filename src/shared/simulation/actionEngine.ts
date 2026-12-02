import { assertValidIdentifier } from './canonicalSerializer.ts';
import { isInt32, isUInt32 } from './fixedPointMath.ts';
import { compareHexCoordsCanonical, HexGrid, isHexDirection } from './hexGrid.ts';
import { hashPuzzleDefinition } from './stateHasher.ts';
import {
  BiomeType,
  CURRENT_SCHEMA_VERSION,
  MAX_ACTIONS,
  STRUCTURE_CATALOG,
  StructureOwnership,
  StructureType,
  VALID_BIOME_VALUES,
  VALID_STRUCTURE_VALUES,
  type ActionErrorCode,
  type ActionValidationResult,
  type PlanningState,
  type PlayerAction,
  type PuzzleDefinition,
  type TileState,
} from './types.ts';

function okValidation(): ActionValidationResult {
  return { valid: true, errorCode: 'NONE', failedActionIndex: -1, message: '' };
}

function failValidation(
  errorCode: ActionErrorCode,
  failedActionIndex: number,
  message: string
): ActionValidationResult {
  return { valid: false, errorCode, failedActionIndex, message };
}

export function validatePuzzleDefinition(puzzle: PuzzleDefinition): void {
  if (puzzle.schemaVersion !== CURRENT_SCHEMA_VERSION) {
    throw new Error(`Unsupported puzzle schemaVersion: ${puzzle.schemaVersion}`);
  }
  assertValidIdentifier(puzzle.rulesVersion, 'rulesVersion');
  assertValidIdentifier(puzzle.puzzleId, 'puzzleId');
  const grid = new HexGrid(puzzle.radius);
  if (!isInt32(puzzle.totalTicks) || puzzle.totalTicks < 1 || puzzle.totalTicks > 24) {
    throw new RangeError(`Invalid totalTicks: ${puzzle.totalTicks}`);
  }
  if (!isInt32(puzzle.maxAP) || puzzle.maxAP < 0 || puzzle.maxAP > 64) {
    throw new RangeError(`Invalid maxAP: ${puzzle.maxAP}`);
  }
  if (!isUInt32(puzzle.seed)) {
    throw new RangeError(`Invalid seed: ${puzzle.seed}`);
  }
  if (puzzle.tiles.length !== grid.cellCount) {
    throw new Error(
      `Expected ${grid.cellCount} canonical tiles for radius ${puzzle.radius}, received ${puzzle.tiles.length}`
    );
  }
  const sorted = [...puzzle.tiles].sort(compareHexCoordsCanonical);
  for (let i = 0; i < grid.cellCount; i++) {
    const t = sorted[i];
    const expectedCoord = grid.getCoord(i);
    if (!t || t.q !== expectedCoord.q || t.r !== expectedCoord.r) {
      throw new Error(`Missing or duplicate tile at canonical index ${i}`);
    }
    if (!VALID_BIOME_VALUES.has(t.biome)) {
      throw new Error(`Invalid biome ${t.biome} at tile ${i}`);
    }
    if (!VALID_STRUCTURE_VALUES.has(t.structureType)) {
      throw new Error(`Invalid structureType ${t.structureType} at tile ${i}`);
    }
  }
}

export function createPlanningState(puzzle: PuzzleDefinition): PlanningState {
  validatePuzzleDefinition(puzzle);
  const puzzleDigest = hashPuzzleDefinition(puzzle);
  const sortedTiles = [...puzzle.tiles].sort(compareHexCoordsCanonical);

  let nextEntityId = 1;
  const tiles: TileState[] = sortedTiles.map((t, index) => {
    const hasStruct = t.structureType !== StructureType.None;
    const structureId = hasStruct ? nextEntityId++ : 0;
    return {
      index,
      q: t.q,
      r: t.r,
      elevation: t.elevation,
      biome: t.biome,
      structureId,
      structureType: t.structureType,
      structureOwnership: hasStruct ? t.structureOwnership : StructureOwnership.None,
      structureRotation: t.structureRotation,
      structureIntact: hasStruct ? 1 : 0,
      paidApCost: 0,
      water: t.water,
      moisture: t.moisture,
      generatedEnergy: 0,
      allocatedEnergy: 0,
      previousTickEnergy: 0,
      fertility: t.fertility,
      temperature: t.temperature,
      fire: t.fire,
      blight: t.blight,
      biodiversity: t.biodiversity,
      storedWater: t.storedWater,
      stability: t.stability,
      monolithStreak: 0,
    };
  });

  const inventory = new Map<number, number>();
  for (const entry of puzzle.inventory) {
    inventory.set(entry.structureType, entry.count);
  }

  return {
    schemaVersion: CURRENT_SCHEMA_VERSION,
    rulesVersion: puzzle.rulesVersion,
    puzzleId: puzzle.puzzleId,
    puzzleDigest,
    radius: puzzle.radius,
    maxAP: puzzle.maxAP,
    remainingAP: puzzle.maxAP,
    nextEntityId,
    appliedActionCount: 0,
    inventory,
    tiles,
  };
}

export function clonePlanningState(state: PlanningState): PlanningState {
  return {
    schemaVersion: state.schemaVersion,
    rulesVersion: state.rulesVersion,
    puzzleId: state.puzzleId,
    puzzleDigest: state.puzzleDigest,
    radius: state.radius,
    maxAP: state.maxAP,
    remainingAP: state.remainingAP,
    nextEntityId: state.nextEntityId,
    appliedActionCount: state.appliedActionCount,
    inventory: new Map(state.inventory),
    tiles: state.tiles.map((t) => ({ ...t })),
  };
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

/**
 * Strict boundary parser for untrusted JSON action objects.
 */
export function parseUntrustedAction(
  raw: unknown,
  actionIndex: number
): { action: PlayerAction } | { error: ActionValidationResult } {
  if (!isRecord(raw)) {
    return {
      error: failValidation('ERR_INVALID_ACTION_TYPE', actionIndex, 'Action must be an object'),
    };
  }
  const typeVal = raw['type'];
  if (typeof typeVal !== 'string') {
    return {
      error: failValidation('ERR_INVALID_ACTION_TYPE', actionIndex, 'Action type must be a string'),
    };
  }
  const tileIndexVal = raw['tileIndex'];
  if (typeof tileIndexVal !== 'number' || !isInt32(tileIndexVal)) {
    return {
      error: failValidation('ERR_INVALID_FIELD_VALUE', actionIndex, 'tileIndex must be an int32'),
    };
  }

  if (typeVal === 'place') {
    const structureTypeVal = raw['structureType'];
    const rotationVal = raw['rotation'];
    if (typeof structureTypeVal !== 'number' || !isInt32(structureTypeVal)) {
      return {
        error: failValidation(
          'ERR_INVALID_FIELD_VALUE',
          actionIndex,
          'structureType must be an int32'
        ),
      };
    }
    if (typeof rotationVal !== 'number' || !isInt32(rotationVal)) {
      return {
        error: failValidation('ERR_INVALID_FIELD_VALUE', actionIndex, 'rotation must be an int32'),
      };
    }
    return {
      action: {
        type: 'place',
        tileIndex: tileIndexVal,
        structureType: structureTypeVal,
        rotation: rotationVal,
      },
    };
  }

  if (typeVal === 'remove') {
    return { action: { type: 'remove', tileIndex: tileIndexVal } };
  }

  if (typeVal === 'rotate') {
    const rotationVal = raw['rotation'];
    if (typeof rotationVal !== 'number' || !isInt32(rotationVal)) {
      return {
        error: failValidation('ERR_INVALID_FIELD_VALUE', actionIndex, 'rotation must be an int32'),
      };
    }
    return { action: { type: 'rotate', tileIndex: tileIndexVal, rotation: rotationVal } };
  }

  if (typeVal === 'carve') {
    return { action: { type: 'carve', tileIndex: tileIndexVal } };
  }

  return {
    error: failValidation('ERR_INVALID_ACTION_TYPE', actionIndex, `Unknown action type: ${typeVal}`),
  };
}

export function validateAction(
  state: PlanningState,
  action: PlayerAction,
  actionIndex = 0
): ActionValidationResult {
  if (!isInt32(action.tileIndex)) {
    return failValidation('ERR_INVALID_FIELD_VALUE', actionIndex, 'tileIndex must be int32');
  }
  if (action.tileIndex < 0 || action.tileIndex >= state.tiles.length) {
    return failValidation(
      'ERR_TILE_OUT_OF_BOUNDS',
      actionIndex,
      `tileIndex ${action.tileIndex} out of bounds`
    );
  }
  const tile = state.tiles[action.tileIndex];
  if (!tile) {
    return failValidation('ERR_TILE_OUT_OF_BOUNDS', actionIndex, 'Tile not found');
  }

  switch (action.type) {
    case 'place': {
      if (!isInt32(action.rotation) || !isHexDirection(action.rotation)) {
        return failValidation(
          'ERR_INVALID_ROTATION',
          actionIndex,
          `Invalid rotation ${action.rotation}`
        );
      }
      if (!isInt32(action.structureType)) {
        return failValidation(
          'ERR_INVALID_FIELD_VALUE',
          actionIndex,
          'structureType must be int32'
        );
      }
      const def = STRUCTURE_CATALOG[action.structureType];
      if (!def || !def.playerPlaceable) {
        return failValidation(
          'ERR_INVALID_STRUCTURE_TYPE',
          actionIndex,
          `StructureType ${action.structureType} is not player-placeable`
        );
      }
      if (tile.structureId !== 0 || tile.structureOwnership !== StructureOwnership.None) {
        return failValidation(
          'ERR_TILE_OCCUPIED',
          actionIndex,
          `Tile ${action.tileIndex} is already occupied`
        );
      }
      if (tile.biome === BiomeType.Void && !def.requiresVoid) {
        return failValidation(
          'ERR_VOID_PLACEMENT_FORBIDDEN',
          actionIndex,
          `Cannot place ${def.name} on Void tile`
        );
      }
      if (def.requiresVoid && tile.biome !== BiomeType.Void) {
        return failValidation(
          'ERR_SKYBRIDGE_REQUIRES_VOID',
          actionIndex,
          'SkyBridge can only be placed on a Void tile'
        );
      }
      const stock = state.inventory.get(action.structureType) ?? 0;
      if (stock <= 0) {
        return failValidation(
          'ERR_INSUFFICIENT_INVENTORY',
          actionIndex,
          `No remaining stock for ${def.name}`
        );
      }
      if (state.remainingAP < def.apCost) {
        return failValidation(
          'ERR_INSUFFICIENT_AP',
          actionIndex,
          `Requires ${def.apCost} AP, remaining ${state.remainingAP}`
        );
      }
      return okValidation();
    }

    case 'remove': {
      if (tile.structureId === 0 || tile.structureOwnership === StructureOwnership.None) {
        return failValidation('ERR_TILE_EMPTY', actionIndex, `Tile ${action.tileIndex} is empty`);
      }
      if (
        tile.structureOwnership !== StructureOwnership.PlayerOwned &&
        tile.structureOwnership !== StructureOwnership.PuzzleRemovable
      ) {
        return failValidation(
          'ERR_STRUCTURE_NOT_REMOVABLE',
          actionIndex,
          `Structure at tile ${action.tileIndex} is immutable`
        );
      }
      return okValidation();
    }

    case 'rotate': {
      if (!isInt32(action.rotation) || !isHexDirection(action.rotation)) {
        return failValidation(
          'ERR_INVALID_ROTATION',
          actionIndex,
          `Invalid rotation ${action.rotation}`
        );
      }
      if (tile.structureId === 0 || tile.structureOwnership === StructureOwnership.None) {
        return failValidation('ERR_TILE_EMPTY', actionIndex, `Tile ${action.tileIndex} is empty`);
      }
      if (tile.structureOwnership !== StructureOwnership.PlayerOwned) {
        return failValidation(
          'ERR_STRUCTURE_NOT_ROTATABLE',
          actionIndex,
          `Structure at tile ${action.tileIndex} is not player-owned`
        );
      }
      return okValidation();
    }

    case 'carve': {
      if (tile.biome === BiomeType.Void) {
        return failValidation(
          'ERR_VOID_TERRAFORM_FORBIDDEN',
          actionIndex,
          'Cannot carve Void tile'
        );
      }
      if (tile.structureId !== 0 || tile.structureOwnership !== StructureOwnership.None) {
        return failValidation(
          'ERR_TILE_OCCUPIED',
          actionIndex,
          `Cannot carve occupied tile ${action.tileIndex}`
        );
      }
      if (tile.elevation <= 1) {
        return failValidation(
          'ERR_ELEVATION_TOO_LOW',
          actionIndex,
          `Tile ${action.tileIndex} elevation ${tile.elevation} cannot be lowered`
        );
      }
      if (state.remainingAP < 1) {
        return failValidation('ERR_INSUFFICIENT_AP', actionIndex, 'Carving requires 1 AP');
      }
      return okValidation();
    }
  }
}

function applyValidatedActionInPlace(state: PlanningState, action: PlayerAction): void {
  const tile = state.tiles[action.tileIndex];
  if (!tile) {
    throw new Error(`Missing tile ${action.tileIndex}`);
  }

  switch (action.type) {
    case 'place': {
      const def = STRUCTURE_CATALOG[action.structureType];
      if (!def) {
        throw new Error(`Missing definition for structureType ${action.structureType}`);
      }
      tile.structureId = state.nextEntityId;
      state.nextEntityId += 1;
      tile.structureType = action.structureType;
      tile.structureOwnership = StructureOwnership.PlayerOwned;
      tile.structureRotation = action.rotation;
      tile.structureIntact = 1;
      tile.paidApCost = def.apCost;
      state.remainingAP -= def.apCost;
      const prevStock = state.inventory.get(action.structureType) ?? 0;
      state.inventory.set(action.structureType, prevStock - 1);
      state.appliedActionCount += 1;
      break;
    }

    case 'remove': {
      if (tile.structureOwnership === StructureOwnership.PlayerOwned) {
        const prevStock = state.inventory.get(tile.structureType) ?? 0;
        state.inventory.set(tile.structureType, prevStock + 1);
      }
      const refunded = state.remainingAP + tile.paidApCost;
      state.remainingAP = refunded > state.maxAP ? state.maxAP : refunded;
      tile.structureId = 0;
      tile.structureType = StructureType.None;
      tile.structureOwnership = StructureOwnership.None;
      tile.structureRotation = 0;
      tile.structureIntact = 0;
      tile.paidApCost = 0;
      state.appliedActionCount += 1;
      break;
    }

    case 'rotate': {
      tile.structureRotation = action.rotation;
      state.appliedActionCount += 1;
      break;
    }

    case 'carve': {
      tile.elevation -= 1;
      state.remainingAP -= 1;
      state.appliedActionCount += 1;
      break;
    }
  }
}

export type ApplyActionSequenceResult = {
  readonly validation: ActionValidationResult;
  readonly state: PlanningState;
};

/**
 * Applies a full action sequence atomically on a cloned state.
 * On any error, returns the unmodified input state (zero partial mutation).
 */
export function applyActionSequence(
  initialState: PlanningState,
  rawActions: readonly unknown[]
): ApplyActionSequenceResult {
  if (rawActions.length > MAX_ACTIONS) {
    return {
      validation: failValidation(
        'ERR_ACTION_LIMIT_EXCEEDED',
        0,
        `Action count ${rawActions.length} exceeds maximum ${MAX_ACTIONS}`
      ),
      state: clonePlanningState(initialState),
    };
  }

  const working = clonePlanningState(initialState);

  for (let i = 0; i < rawActions.length; i++) {
    const parsed = parseUntrustedAction(rawActions[i], i);
    if ('error' in parsed) {
      return {
        validation: parsed.error,
        state: clonePlanningState(initialState),
      };
    }
    const check = validateAction(working, parsed.action, i);
    if (!check.valid) {
      return {
        validation: check,
        state: clonePlanningState(initialState),
      };
    }
    applyValidatedActionInPlace(working, parsed.action);
  }

  return { validation: okValidation(), state: working };
}

/**
 * Deterministic replay reconstruction from puzzle definition + committed action prefix.
 */
export function reconstructPlanningState(
  puzzle: PuzzleDefinition,
  actions: readonly unknown[]
): ApplyActionSequenceResult {
  const initial = createPlanningState(puzzle);
  return applyActionSequence(initial, actions);
}
