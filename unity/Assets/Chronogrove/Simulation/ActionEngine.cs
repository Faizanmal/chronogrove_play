using System;
using System.Collections.Generic;
using Chronogrove.Shared;

namespace Chronogrove.Simulation
{
    public static class ActionValidator
    {
        public static void ValidatePuzzleDefinition(PuzzleDefinition puzzle)
        {
            if (puzzle == null) throw new ArgumentNullException(nameof(puzzle));
            if (puzzle.schemaVersion != RuleSetVersion.CURRENT_SCHEMA_VERSION)
            {
                throw new ArgumentException($"Unsupported schemaVersion: {puzzle.schemaVersion}");
            }
            CanonicalSerializer.AssertValidIdentifier(puzzle.rulesVersion, nameof(puzzle.rulesVersion));
            CanonicalSerializer.AssertValidIdentifier(puzzle.puzzleId, nameof(puzzle.puzzleId));
            var grid = new HexGrid(puzzle.radius);
            if (puzzle.totalTicks < 1 || puzzle.totalTicks > 24)
            {
                throw new ArgumentOutOfRangeException(nameof(puzzle.totalTicks));
            }
            if (puzzle.maxAP < 0 || puzzle.maxAP > 64)
            {
                throw new ArgumentOutOfRangeException(nameof(puzzle.maxAP));
            }
            if (puzzle.seed < 0 || puzzle.seed > uint.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(puzzle.seed));
            }
            if (puzzle.tiles == null || puzzle.tiles.Length != grid.CellCount)
            {
                throw new ArgumentException($"Expected {grid.CellCount} tiles for radius {puzzle.radius}");
            }

            var sorted = new List<InitialTileDto>(puzzle.tiles);
            sorted.Sort((a, b) =>
            {
                int rCmp = a.r.CompareTo(b.r);
                return rCmp != 0 ? rCmp : a.q.CompareTo(b.q);
            });

            for (int i = 0; i < grid.CellCount; i++)
            {
                var expected = grid.GetCoord(i);
                var t = sorted[i];
                if (t.q != expected.Q || t.r != expected.R)
                {
                    throw new ArgumentException($"Missing or duplicate tile at canonical index {i}");
                }
                if (!Enum.IsDefined(typeof(BiomeType), t.biome))
                {
                    throw new ArgumentException($"Invalid biome {t.biome} at tile {i}");
                }
                if (!Enum.IsDefined(typeof(StructureType), t.structureType))
                {
                    throw new ArgumentException($"Invalid structureType {t.structureType} at tile {i}");
                }
            }
        }

        public static ActionValidationResult ValidateAction(PlanningState state, PlayerAction action, int actionIndex = 0)
        {
            if (action == null || string.IsNullOrEmpty(action.type))
            {
                return ActionValidationResult.Fail(ActionErrorCode.ERR_INVALID_ACTION_TYPE, actionIndex, "Action type is null or empty");
            }
            if (action.type != "place" && action.type != "remove" && action.type != "rotate" && action.type != "carve")
            {
                return ActionValidationResult.Fail(ActionErrorCode.ERR_INVALID_ACTION_TYPE, actionIndex, $"Unknown action type: {action.type}");
            }
            if (action.tileIndex < 0 || action.tileIndex >= state.Tiles.Length)
            {
                return ActionValidationResult.Fail(ActionErrorCode.ERR_TILE_OUT_OF_BOUNDS, actionIndex, $"tileIndex {action.tileIndex} out of bounds");
            }

            TileState tile = state.Tiles[action.tileIndex];

            switch (action.type)
            {
                case "place":
                {
                    if (!HexGrid.IsValidDirection(action.rotation))
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_INVALID_ROTATION, actionIndex, $"Invalid rotation {action.rotation}");
                    }
                    if (!StructureCatalog.TryGetPlayerPlaceable(action.structureType, out StructureDefinition def))
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_INVALID_STRUCTURE_TYPE, actionIndex, $"StructureType {action.structureType} not player-placeable");
                    }
                    if (tile.StructureId != 0 || tile.StructureOwnership != StructureOwnership.None)
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_TILE_OCCUPIED, actionIndex, $"Tile {action.tileIndex} already occupied");
                    }
                    if (tile.Biome == BiomeType.Void && !def.RequiresVoid)
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_VOID_PLACEMENT_FORBIDDEN, actionIndex, $"Cannot place {def.Name} on Void tile");
                    }
                    if (def.RequiresVoid && tile.Biome != BiomeType.Void)
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_SKYBRIDGE_REQUIRES_VOID, actionIndex, "SkyBridge requires Void tile");
                    }
                    int stock = state.Inventory.TryGetValue(action.structureType, out int count) ? count : 0;
                    if (stock <= 0)
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_INSUFFICIENT_INVENTORY, actionIndex, $"No remaining stock for {def.Name}");
                    }
                    if (state.RemainingAP < def.ApCost)
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_INSUFFICIENT_AP, actionIndex, $"Requires {def.ApCost} AP, remaining {state.RemainingAP}");
                    }
                    return ActionValidationResult.Ok();
                }
                case "remove":
                {
                    if (tile.StructureId == 0 || tile.StructureOwnership == StructureOwnership.None)
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_TILE_EMPTY, actionIndex, $"Tile {action.tileIndex} is empty");
                    }
                    if (tile.StructureOwnership != StructureOwnership.PlayerOwned &&
                        tile.StructureOwnership != StructureOwnership.PuzzleRemovable)
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_STRUCTURE_NOT_REMOVABLE, actionIndex, $"Structure at tile {action.tileIndex} is immutable");
                    }
                    return ActionValidationResult.Ok();
                }
                case "rotate":
                {
                    if (!HexGrid.IsValidDirection(action.rotation))
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_INVALID_ROTATION, actionIndex, $"Invalid rotation {action.rotation}");
                    }
                    if (tile.StructureId == 0 || tile.StructureOwnership == StructureOwnership.None)
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_TILE_EMPTY, actionIndex, $"Tile {action.tileIndex} is empty");
                    }
                    if (tile.StructureOwnership != StructureOwnership.PlayerOwned)
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_STRUCTURE_NOT_ROTATABLE, actionIndex, $"Structure at tile {action.tileIndex} is not player-owned");
                    }
                    return ActionValidationResult.Ok();
                }
                case "carve":
                {
                    if (tile.Biome == BiomeType.Void)
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_VOID_TERRAFORM_FORBIDDEN, actionIndex, "Cannot carve Void tile");
                    }
                    if (tile.StructureId != 0 || tile.StructureOwnership != StructureOwnership.None)
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_TILE_OCCUPIED, actionIndex, $"Cannot carve occupied tile {action.tileIndex}");
                    }
                    if (tile.Elevation <= 1)
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_ELEVATION_TOO_LOW, actionIndex, $"Tile {action.tileIndex} elevation {tile.Elevation} too low");
                    }
                    if (state.RemainingAP < 1)
                    {
                        return ActionValidationResult.Fail(ActionErrorCode.ERR_INSUFFICIENT_AP, actionIndex, "Carving requires 1 AP");
                    }
                    return ActionValidationResult.Ok();
                }
                default:
                    return ActionValidationResult.Fail(ActionErrorCode.ERR_INVALID_ACTION_TYPE, actionIndex, "Unknown action");
            }
        }
    }

    public readonly struct ApplySequenceResult
    {
        public ActionValidationResult Validation { get; }
        public PlanningState State { get; }

        public ApplySequenceResult(ActionValidationResult validation, PlanningState state)
        {
            Validation = validation;
            State = state;
        }
    }

    public static class ActionApplier
    {
        public static PlanningState CreatePlanningState(PuzzleDefinition puzzle)
        {
            ActionValidator.ValidatePuzzleDefinition(puzzle);
            string puzzleDigest = StateHasher.HashPuzzleDefinition(puzzle);

            var sorted = new List<InitialTileDto>(puzzle.tiles);
            sorted.Sort((a, b) =>
            {
                int rCmp = a.r.CompareTo(b.r);
                return rCmp != 0 ? rCmp : a.q.CompareTo(b.q);
            });

            int nextEntityId = 1;
            var tiles = new TileState[sorted.Count];
            for (int i = 0; i < sorted.Count; i++)
            {
                var t = sorted[i];
                bool hasStruct = t.structureType != (int)StructureType.None;
                int sid = hasStruct ? nextEntityId++ : 0;
                tiles[i] = new TileState
                {
                    Index = i,
                    Q = t.q,
                    R = t.r,
                    Elevation = t.elevation,
                    Biome = (BiomeType)t.biome,
                    StructureId = sid,
                    StructureType = (StructureType)t.structureType,
                    StructureOwnership = hasStruct ? (StructureOwnership)t.structureOwnership : StructureOwnership.None,
                    StructureRotation = t.structureRotation,
                    StructureIntact = hasStruct ? 1 : 0,
                    PaidApCost = 0,
                    Water = t.water,
                    Moisture = t.moisture,
                    GeneratedEnergy = 0,
                    AllocatedEnergy = 0,
                    PreviousTickEnergy = 0,
                    Fertility = t.fertility,
                    Temperature = t.temperature,
                    Fire = t.fire,
                    Blight = t.blight,
                    Biodiversity = t.biodiversity,
                    StoredWater = t.storedWater,
                    Stability = t.stability,
                    MonolithStreak = 0
                };
            }

            var inv = new SortedDictionary<int, int>();
            if (puzzle.inventory != null)
            {
                for (int i = 0; i < puzzle.inventory.Length; i++)
                {
                    inv[puzzle.inventory[i].structureType] = puzzle.inventory[i].count;
                }
            }

            return new PlanningState
            {
                SchemaVersion = RuleSetVersion.CURRENT_SCHEMA_VERSION,
                RulesVersion = puzzle.rulesVersion,
                PuzzleId = puzzle.puzzleId,
                PuzzleDigest = puzzleDigest,
                Radius = puzzle.radius,
                MaxAP = puzzle.maxAP,
                RemainingAP = puzzle.maxAP,
                NextEntityId = nextEntityId,
                AppliedActionCount = 0,
                Inventory = inv,
                Tiles = tiles
            };
        }

        private static void ApplyValidatedInPlace(PlanningState state, PlayerAction action)
        {
            TileState tile = state.Tiles[action.tileIndex];

            switch (action.type)
            {
                case "place":
                {
                    StructureCatalog.TryGetPlayerPlaceable(action.structureType, out StructureDefinition def);
                    tile.StructureId = state.NextEntityId++;
                    tile.StructureType = def.StructureType;
                    tile.StructureOwnership = StructureOwnership.PlayerOwned;
                    tile.StructureRotation = action.rotation;
                    tile.StructureIntact = 1;
                    tile.PaidApCost = def.ApCost;
                    state.RemainingAP -= def.ApCost;
                    state.Inventory[action.structureType] = state.Inventory[action.structureType] - 1;
                    state.AppliedActionCount += 1;
                    break;
                }
                case "remove":
                {
                    if (tile.StructureOwnership == StructureOwnership.PlayerOwned)
                    {
                        int key = (int)tile.StructureType;
                        int prev = state.Inventory.TryGetValue(key, out int c) ? c : 0;
                        state.Inventory[key] = prev + 1;
                    }
                    int refunded = state.RemainingAP + tile.PaidApCost;
                    state.RemainingAP = refunded > state.MaxAP ? state.MaxAP : refunded;
                    tile.StructureId = 0;
                    tile.StructureType = StructureType.None;
                    tile.StructureOwnership = StructureOwnership.None;
                    tile.StructureRotation = 0;
                    tile.StructureIntact = 0;
                    tile.PaidApCost = 0;
                    state.AppliedActionCount += 1;
                    break;
                }
                case "rotate":
                {
                    tile.StructureRotation = action.rotation;
                    state.AppliedActionCount += 1;
                    break;
                }
                case "carve":
                {
                    tile.Elevation -= 1;
                    state.RemainingAP -= 1;
                    state.AppliedActionCount += 1;
                    break;
                }
            }
        }

        public static ApplySequenceResult ApplyActionSequence(PlanningState initialState, IReadOnlyList<PlayerAction> actions)
        {
            if (actions == null)
            {
                return new ApplySequenceResult(ActionValidationResult.Ok(), initialState.Clone());
            }
            if (actions.Count > RuleSetVersion.MAX_ACTIONS)
            {
                return new ApplySequenceResult(
                    ActionValidationResult.Fail(ActionErrorCode.ERR_ACTION_LIMIT_EXCEEDED, 0, $"Action count {actions.Count} exceeds maximum {RuleSetVersion.MAX_ACTIONS}"),
                    initialState.Clone());
            }

            PlanningState working = initialState.Clone();
            for (int i = 0; i < actions.Count; i++)
            {
                var check = ActionValidator.ValidateAction(working, actions[i], i);
                if (!check.Valid)
                {
                    return new ApplySequenceResult(check, initialState.Clone());
                }
                ApplyValidatedInPlace(working, actions[i]);
            }

            return new ApplySequenceResult(ActionValidationResult.Ok(), working);
        }
    }

    public static class ReplayEngine
    {
        public static ApplySequenceResult ReconstructPlanningState(PuzzleDefinition puzzle, IReadOnlyList<PlayerAction> actions)
        {
            PlanningState initial = ActionApplier.CreatePlanningState(puzzle);
            return ActionApplier.ApplyActionSequence(initial, actions);
        }
    }
}
