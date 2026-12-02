using System;
using System.Collections.Generic;
using Chronogrove.Shared;
using Chronogrove.Simulation.Systems;

namespace Chronogrove.Simulation
{
    public enum SimulationPhaseId
    {
        EnvironmentalEvents = 0,
        Climate = 1,
        Hydrology = 2,
        Energy = 3,
        Terrain = 4,
        Ecology = 5,
        Biodiversity = 6,
        Resources = 7,
        Settlements = 8,
        DiscoveryAndScoring = 9
    }

    public interface ISimulationPhase
    {
        SimulationPhaseId Id { get; }
        bool IsImplemented { get; }
        void Execute(SimulationState state, PuzzleDefinition puzzle);
    }

    internal sealed class PlaceholderSimulationPhase : ISimulationPhase
    {
        public SimulationPhaseId Id { get; }
        public bool IsImplemented => false;

        public PlaceholderSimulationPhase(SimulationPhaseId id)
        {
            Id = id;
        }

        public void Execute(SimulationState state, PuzzleDefinition puzzle)
        {
            // Phase 02 placeholder retained for foundational regression fixtures.
        }
    }

    public readonly struct SimulationRunOutcome
    {
        public bool Ok { get; }
        public SimulationResult Result { get; }
        public ActionValidationResult Validation { get; }

        public SimulationRunOutcome(bool ok, SimulationResult result, ActionValidationResult validation)
        {
            Ok = ok;
            Result = result;
            Validation = validation;
        }
    }

    public sealed class SimulationEngine
    {
        public static readonly SimulationPhaseId[] PHASE_ORDER =
        {
            SimulationPhaseId.EnvironmentalEvents,
            SimulationPhaseId.Climate,
            SimulationPhaseId.Hydrology,
            SimulationPhaseId.Energy,
            SimulationPhaseId.Terrain,
            SimulationPhaseId.Ecology,
            SimulationPhaseId.Biodiversity,
            SimulationPhaseId.Resources,
            SimulationPhaseId.Settlements,
            SimulationPhaseId.DiscoveryAndScoring
        };

        private readonly ISimulationPhase[] _phases;
        public bool IsCompleteEngine { get; }

        public static ISimulationPhase[] CreatePhase02PlaceholderPipeline()
        {
            var phases = new ISimulationPhase[PHASE_ORDER.Length];
            for (int i = 0; i < PHASE_ORDER.Length; i++)
            {
                phases[i] = new PlaceholderSimulationPhase(PHASE_ORDER[i]);
            }
            return phases;
        }

        public SimulationEngine(ISimulationPhase[] phases = null)
        {
            if (phases == null)
            {
                phases = EnvironmentalSystems.CreateCompletePhase03Pipeline();
            }

            if (phases.Length != PHASE_ORDER.Length)
            {
                throw new ArgumentException($"SimulationEngine requires exactly {PHASE_ORDER.Length} phases");
            }

            bool allImplemented = true;
            for (int i = 0; i < PHASE_ORDER.Length; i++)
            {
                if (phases[i].Id != PHASE_ORDER[i])
                {
                    throw new ArgumentException($"Phase mismatch at index {i}: expected {PHASE_ORDER[i]}, got {phases[i].Id}");
                }
                if (!phases[i].IsImplemented) allImplemented = false;
            }

            _phases = phases;
            IsCompleteEngine = allImplemented;
        }

        public static SimulationState BeginSimulationFromPlanning(
            PuzzleDefinition puzzle,
            PlanningState planning,
            bool isCompleteEngine,
            SimulationRunOptions options = null)
        {
            var e = puzzle.initialEnvironment;
            int n = planning.Tiles.Length;
            var tiles = new TileState[n];
            var everBurned = new bool[n];
            var everBlighted = new bool[n];
            for (int i = 0; i < n; i++)
            {
                tiles[i] = planning.Tiles[i].Clone();
                everBurned[i] = tiles[i].Fire > 0;
                everBlighted[i] = tiles[i].Blight > 0;
            }

            return new SimulationState
            {
                SchemaVersion = RuleSetVersion.CURRENT_SCHEMA_VERSION,
                RulesVersion = planning.RulesVersion,
                PuzzleId = planning.PuzzleId,
                PuzzleDigest = planning.PuzzleDigest,
                Radius = planning.Radius,
                MaxAP = planning.MaxAP,
                Tick = 0,
                RemainingAP = planning.RemainingAP,
                NextEntityId = planning.NextEntityId,
                Inventory = new SortedDictionary<int, int>(planning.Inventory),
                Environment = new EnvironmentState
                {
                    Tick = 0,
                    BaseTemperature = e.baseTemperature,
                    WindDirection = e.windDirection,
                    WindSpeed = e.windSpeed,
                    Sunlight = e.sunlight,
                    Precipitation = e.precipitation,
                    EvaporationRate = e.evaporationRate,
                    AshDensity = e.ashDensity,
                    RngState = (uint)puzzle.seed
                },
                AnySettlementCollapsed = false,
                AnyHazardBreach = false,
                IsCompleteEngine = isCompleteEngine,
                Synergies = new List<string>(),
                Tiles = tiles,
                ActiveModifiers = new ActiveTickModifiers(),
                TileEverBurned = everBurned,
                TileEverBlighted = everBlighted,
                TileEverCollapsed = new bool[n],
                MaxMonolithStreak = new int[n],
                ConnectedIsletCount = 1,
                AllActiveIsletsConnected = true,
                SkyBridgeCarriedFlow = false,
                WaterwheelPoweredSettlementOrMonolith = false,
                FireQuenchedByWater = false,
                WaterLedgers = new List<WaterLedger>(puzzle.totalTicks),
                EnergyLedgers = new List<EnergyLedger>(puzzle.totalTicks),
                ObjectiveResults = new List<ObjectiveEvaluationResult>(),
                CausalEvents = new List<CausalEvent>(),
                CaptureTelemetry = options != null && options.CaptureTelemetry,
                MaxTelemetryEvents = options != null ? options.MaxTelemetryEvents : 512,
                NextCausalEventId = 1
            };
        }

        private static TickSnapshot CaptureSnapshot(SimulationState state, string stateHash)
        {
            var tilesCopy = new TileState[state.Tiles.Length];
            for (int i = 0; i < state.Tiles.Length; i++) tilesCopy[i] = state.Tiles[i].Clone();
            return new TickSnapshot(
                state.Tick,
                stateHash,
                state.Environment.Clone(),
                state.AnySettlementCollapsed,
                state.AnyHazardBreach,
                tilesCopy);
        }

        public SimulationRunOutcome Run(
            PuzzleDefinition puzzle,
            IReadOnlyList<PlayerAction> actions,
            SimulationRunOptions options = null)
        {
            bool captureHashes = options == null || options.CaptureHashes;
            bool captureSnapshots = options == null || options.CaptureSnapshots;

            ApplySequenceResult replay = ReplayEngine.ReconstructPlanningState(puzzle, actions);
            if (!replay.Validation.Valid)
            {
                return new SimulationRunOutcome(false, null, replay.Validation);
            }

            string planningHash = captureHashes ? StateHasher.HashPlanningState(replay.State) : string.Empty;
            SimulationState state = BeginSimulationFromPlanning(puzzle, replay.State, IsCompleteEngine, options);

            var tickHashes = captureHashes ? new string[puzzle.totalTicks] : Array.Empty<string>();
            var snapshots = captureSnapshots ? new TickSnapshot[puzzle.totalTicks] : Array.Empty<TickSnapshot>();

            for (int tick = 1; tick <= puzzle.totalTicks; tick++)
            {
                state.Tick = tick;
                state.Environment.Tick = tick;

                for (int p = 0; p < _phases.Length; p++)
                {
                    _phases[p].Execute(state, puzzle);
                }

                List<InvariantViolation> violations = SimulationInvariantValidator.Validate(state);
                if (violations.Count > 0)
                {
                    throw new InvalidOperationException(
                        $"Simulation invariant violated at tick {tick}: {violations[0].Code} ({violations[0].Message})");
                }

                string tickHash = captureHashes ? StateHasher.HashSimulationState(state) : string.Empty;
                if (captureHashes) tickHashes[tick - 1] = tickHash;
                if (captureSnapshots) snapshots[tick - 1] = CaptureSnapshot(state, tickHash);
            }

            string finalStateHash = captureHashes
                ? (tickHashes.Length > 0 ? tickHashes[tickHashes.Length - 1] : StateHasher.HashSimulationState(state))
                : string.Empty;

            ObjectiveEvaluationResult[] objResults = IsCompleteEngine
                ? EnvironmentalSystems.EvaluateObjectives(state, puzzle)
                : Array.Empty<ObjectiveEvaluationResult>();
            state.ObjectiveResults.AddRange(objResults);

            bool victory = IsCompleteEngine && objResults.Length > 0;
            if (victory)
            {
                for (int i = 0; i < objResults.Length; i++)
                {
                    if (!objResults[i].Passed) { victory = false; break; }
                }
            }

            var (scoreBreakdown, totalScore, crowns) = EnvironmentalSystems.ComputeBoundedScore(state, victory);

            string finalResultHash = captureHashes
                ? StateHasher.HashFinalResult(
                    state.RulesVersion,
                    state.PuzzleId,
                    state.PuzzleDigest,
                    IsCompleteEngine,
                    victory,
                    crowns,
                    totalScore,
                    scoreBreakdown,
                    finalStateHash)
                : string.Empty;

            var result = new SimulationResult
            {
                SchemaVersion = RuleSetVersion.CURRENT_SCHEMA_VERSION,
                HashVersion = RuleSetVersion.CURRENT_HASH_VERSION,
                RulesVersion = state.RulesVersion,
                PuzzleId = state.PuzzleId,
                PuzzleDigest = state.PuzzleDigest,
                IsCompleteEngine = IsCompleteEngine,
                Victory = victory,
                Crowns = crowns,
                TotalScore = totalScore,
                ScoreBreakdown = scoreBreakdown,
                PlanningStateHash = planningHash,
                FinalStateHash = finalStateHash,
                FinalResultHash = finalResultHash,
                TickHashes = tickHashes,
                Snapshots = snapshots,
                WaterLedgers = state.WaterLedgers.ToArray(),
                EnergyLedgers = state.EnergyLedgers.ToArray(),
                ObjectiveResults = objResults,
                CausalEvents = state.CausalEvents.ToArray(),
                FinalState = state
            };

            return new SimulationRunOutcome(true, result, ActionValidationResult.Ok());
        }
    }
}
