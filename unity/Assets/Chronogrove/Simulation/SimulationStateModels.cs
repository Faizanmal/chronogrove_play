using System;
using System.Collections.Generic;
using Chronogrove.Shared;

namespace Chronogrove.Simulation
{
    public static class StructureCatalog
    {
        private static readonly Dictionary<StructureType, StructureDefinition> DEFINITIONS =
            new Dictionary<StructureType, StructureDefinition>
            {
                [StructureType.Aqueduct] = new StructureDefinition(StructureType.Aqueduct, "Aqueduct", 1, true, false, false, 0),
                [StructureType.Cistern] = new StructureDefinition(StructureType.Cistern, "Cistern", 2, true, false, false, 0),
                [StructureType.Waterwheel] = new StructureDefinition(StructureType.Waterwheel, "Waterwheel", 2, true, false, true, 0),
                [StructureType.SunSpire] = new StructureDefinition(StructureType.SunSpire, "SunSpire", 2, true, false, true, 0),
                [StructureType.WindTurbine] = new StructureDefinition(StructureType.WindTurbine, "WindTurbine", 2, true, false, true, 0),
                [StructureType.RelayPylon] = new StructureDefinition(StructureType.RelayPylon, "RelayPylon", 1, true, false, true, 0),
                [StructureType.SeedShrine] = new StructureDefinition(StructureType.SeedShrine, "SeedShrine", 2, true, false, false, 150),
                [StructureType.MistCondenser] = new StructureDefinition(StructureType.MistCondenser, "MistCondenser", 2, true, false, false, 200),
                [StructureType.ThermalSpire] = new StructureDefinition(StructureType.ThermalSpire, "ThermalSpire", 3, true, false, false, 250),
                [StructureType.StoneBarrier] = new StructureDefinition(StructureType.StoneBarrier, "StoneBarrier", 1, true, false, false, 0),
                [StructureType.SkyBridge] = new StructureDefinition(StructureType.SkyBridge, "SkyBridge", 2, true, true, true, 0)
            };

        public static bool TryGetPlayerPlaceable(int rawStructureType, out StructureDefinition def)
        {
            if (Enum.IsDefined(typeof(StructureType), rawStructureType) &&
                DEFINITIONS.TryGetValue((StructureType)rawStructureType, out def) &&
                def.PlayerPlaceable)
            {
                return true;
            }
            def = default;
            return false;
        }
    }

    public sealed class EnvironmentState
    {
        public int Tick;
        public int BaseTemperature;
        public int WindDirection;
        public int WindSpeed;
        public int Sunlight;
        public int Precipitation;
        public int EvaporationRate;
        public int AshDensity;
        public uint RngState;

        public EnvironmentState Clone() => new EnvironmentState
        {
            Tick = Tick,
            BaseTemperature = BaseTemperature,
            WindDirection = WindDirection,
            WindSpeed = WindSpeed,
            Sunlight = Sunlight,
            Precipitation = Precipitation,
            EvaporationRate = EvaporationRate,
            AshDensity = AshDensity,
            RngState = RngState
        };
    }

    public sealed class TileState
    {
        public int Index;
        public int Q;
        public int R;
        public int Elevation;
        public BiomeType Biome;
        public int StructureId;
        public StructureType StructureType;
        public StructureOwnership StructureOwnership;
        public int StructureRotation;
        public int StructureIntact;
        public int PaidApCost;
        public int Water;
        public int Moisture;
        public int GeneratedEnergy;
        public int AllocatedEnergy;
        public int PreviousTickEnergy;
        public int Fertility;
        public int Temperature;
        public int Fire;
        public int Blight;
        public int Biodiversity;
        public int StoredWater;
        public int Stability;
        public int MonolithStreak;

        public TileState Clone() => new TileState
        {
            Index = Index,
            Q = Q,
            R = R,
            Elevation = Elevation,
            Biome = Biome,
            StructureId = StructureId,
            StructureType = StructureType,
            StructureOwnership = StructureOwnership,
            StructureRotation = StructureRotation,
            StructureIntact = StructureIntact,
            PaidApCost = PaidApCost,
            Water = Water,
            Moisture = Moisture,
            GeneratedEnergy = GeneratedEnergy,
            AllocatedEnergy = AllocatedEnergy,
            PreviousTickEnergy = PreviousTickEnergy,
            Fertility = Fertility,
            Temperature = Temperature,
            Fire = Fire,
            Blight = Blight,
            Biodiversity = Biodiversity,
            StoredWater = StoredWater,
            Stability = Stability,
            MonolithStreak = MonolithStreak
        };
    }

    public sealed class PlanningState
    {
        public int SchemaVersion;
        public string RulesVersion;
        public string PuzzleId;
        public string PuzzleDigest;
        public int Radius;
        public int MaxAP;
        public int RemainingAP;
        public int NextEntityId;
        public int AppliedActionCount;
        public SortedDictionary<int, int> Inventory;
        public TileState[] Tiles;

        public PlanningState Clone()
        {
            var tilesCopy = new TileState[Tiles.Length];
            for (int i = 0; i < Tiles.Length; i++) tilesCopy[i] = Tiles[i].Clone();
            return new PlanningState
            {
                SchemaVersion = SchemaVersion,
                RulesVersion = RulesVersion,
                PuzzleId = PuzzleId,
                PuzzleDigest = PuzzleDigest,
                Radius = Radius,
                MaxAP = MaxAP,
                RemainingAP = RemainingAP,
                NextEntityId = NextEntityId,
                AppliedActionCount = AppliedActionCount,
                Inventory = new SortedDictionary<int, int>(Inventory),
                Tiles = tilesCopy
            };
        }
    }

    public sealed class WaterLedger
    {
        public int Tick;
        public int InitialLiquidWater;
        public int InitialStoredWater;
        public int ExternalGeneration;
        public int RainfallInput;
        public int InternalTransfers;
        public int StorageDelta;
        public int EvaporationLoss;
        public int OverflowLoss;
        public int FinalLiquidWater;
        public int FinalStoredWater;
    }

    public sealed class EnergyLedger
    {
        public int Tick;
        public int TotalGenerated;
        public int TotalDemand;
        public int TotalAllocated;
        public int UnallocatedSurplus;
    }

    public sealed class CausalEvent
    {
        public int Tick;
        public SimulationPhaseId Phase;
        public int EventId;
        public string EventType;
        public int SourceTileIndex;
        public int TargetTileIndex;
        public int SourceStructureId;
        public int BeforeValue;
        public int AfterValue;
        public string ReasonCode;
    }

    public sealed class ObjectiveEvaluationResult
    {
        public string Id;
        public int ObjectiveType;
        public int TargetTileIndex;
        public int CurrentValue;
        public int TargetValue;
        public bool Passed;
        public string FailureReason;
    }

    public sealed class ActiveTickModifiers
    {
        public int TempDelta;
        public int EvapDelta;
        public int PrecipDelta;
        public int SpringBoost;
        public int SunDelta;
        public int AshDelta;
        public int WindDirectionOverride = -1;
        public int WindSpeedOverride = -1;
        public int EnergyPenaltyPermille;
        public int SpringReductionPermille;
    }

    public sealed class SimulationRunOptions
    {
        public bool CaptureHashes = true;
        public bool CaptureSnapshots = true;
        public bool CaptureTelemetry = false;
        public int MaxTelemetryEvents = 512;
    }

    public sealed class SimulationState
    {
        public int SchemaVersion;
        public string RulesVersion;
        public string PuzzleId;
        public string PuzzleDigest;
        public int Radius;
        public int MaxAP;
        public int Tick;
        public int RemainingAP;
        public int NextEntityId;
        public SortedDictionary<int, int> Inventory;
        public EnvironmentState Environment;
        public bool AnySettlementCollapsed;
        public bool AnyHazardBreach;
        public bool IsCompleteEngine;
        public List<string> Synergies;
        public TileState[] Tiles;
        public ActiveTickModifiers ActiveModifiers;
        public bool[] TileEverBurned;
        public bool[] TileEverBlighted;
        public bool[] TileEverCollapsed;
        public int[] MaxMonolithStreak;
        public int ConnectedIsletCount;
        public bool AllActiveIsletsConnected;
        public bool SkyBridgeCarriedFlow;
        public bool WaterwheelPoweredSettlementOrMonolith;
        public bool FireQuenchedByWater;
        public List<WaterLedger> WaterLedgers;
        public List<EnergyLedger> EnergyLedgers;
        public List<ObjectiveEvaluationResult> ObjectiveResults;
        public List<CausalEvent> CausalEvents;
        public bool CaptureTelemetry;
        public int MaxTelemetryEvents;
        public int NextCausalEventId;
    }

    public sealed class TickSnapshot
    {
        public int Tick { get; }
        public string StateHash { get; }
        public EnvironmentState Environment { get; }
        public bool AnySettlementCollapsed { get; }
        public bool AnyHazardBreach { get; }
        public TileState[] Tiles { get; }

        public TickSnapshot(
            int tick,
            string stateHash,
            EnvironmentState environment,
            bool anySettlementCollapsed,
            bool anyHazardBreach,
            TileState[] tiles)
        {
            Tick = tick;
            StateHash = stateHash;
            Environment = environment;
            AnySettlementCollapsed = anySettlementCollapsed;
            AnyHazardBreach = anyHazardBreach;
            Tiles = tiles;
        }
    }

    public readonly struct ActionValidationResult
    {
        public bool Valid { get; }
        public ActionErrorCode ErrorCode { get; }
        public int FailedActionIndex { get; }
        public string Message { get; }

        public ActionValidationResult(bool valid, ActionErrorCode errorCode, int failedActionIndex, string message)
        {
            Valid = valid;
            ErrorCode = errorCode;
            FailedActionIndex = failedActionIndex;
            Message = message;
        }

        public static ActionValidationResult Ok() => new ActionValidationResult(true, ActionErrorCode.NONE, -1, string.Empty);

        public static ActionValidationResult Fail(ActionErrorCode code, int actionIndex, string message) =>
            new ActionValidationResult(false, code, actionIndex, message);
    }

    public sealed class SimulationResult
    {
        public int SchemaVersion;
        public int HashVersion;
        public string RulesVersion;
        public string PuzzleId;
        public string PuzzleDigest;
        public bool IsCompleteEngine;
        public bool Victory;
        public int Crowns;
        public int TotalScore;
        public ScoreBreakdown ScoreBreakdown;
        public string PlanningStateHash;
        public string FinalStateHash;
        public string FinalResultHash;
        public string[] TickHashes;
        public TickSnapshot[] Snapshots;
        public WaterLedger[] WaterLedgers;
        public EnergyLedger[] EnergyLedgers;
        public ObjectiveEvaluationResult[] ObjectiveResults;
        public CausalEvent[] CausalEvents;
        public SimulationState FinalState;
    }
}
