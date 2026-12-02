using System;
using System.Collections.Generic;
using Chronogrove.Shared;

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
            // Phase 02 foundational framework placeholder.
            // Full environmental subsystem logic is implemented in Phase 03.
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

        public SimulationEngine(ISimulationPhase[] phases = null)
        {
            if (phases == null)
            {
                phases = new ISimulationPhase[PHASE_ORDER.Length];
                for (int i = 0; i < PHASE_ORDER.Length; i++)
                {
                    phases[i] = new PlaceholderSimulationPhase(PHASE_ORDER[i]);
                }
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
            bool isCompleteEngine)
        {
            var e = puzzle.initialEnvironment;
            var tiles = new TileState[planning.Tiles.Length];
            for (int i = 0; i < planning.Tiles.Length; i++) tiles[i] = planning.Tiles[i].Clone();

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
                Tiles = tiles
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

        public SimulationRunOutcome Run(PuzzleDefinition puzzle, IReadOnlyList<PlayerAction> actions)
        {
            ApplySequenceResult replay = ReplayEngine.ReconstructPlanningState(puzzle, actions);
            if (!replay.Validation.Valid)
            {
                return new SimulationRunOutcome(false, null, replay.Validation);
            }

            string planningHash = StateHasher.HashPlanningState(replay.State);
            SimulationState state = BeginSimulationFromPlanning(puzzle, replay.State, IsCompleteEngine);

            var tickHashes = new string[puzzle.totalTicks];
            var snapshots = new TickSnapshot[puzzle.totalTicks];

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

                string tickHash = StateHasher.HashSimulationState(state);
                tickHashes[tick - 1] = tickHash;
                snapshots[tick - 1] = CaptureSnapshot(state, tickHash);
            }

            string finalStateHash = tickHashes.Length > 0
                ? tickHashes[tickHashes.Length - 1]
                : StateHasher.HashSimulationState(state);

            // Incomplete engine MUST NEVER grant victory or ranked scores.
            var zeroScore = new ScoreBreakdown();
            const bool victory = false;
            const int crowns = 0;
            const int totalScore = 0;

            string finalResultHash = StateHasher.HashFinalResult(
                state.RulesVersion,
                state.PuzzleId,
                state.PuzzleDigest,
                IsCompleteEngine,
                victory,
                crowns,
                totalScore,
                zeroScore,
                finalStateHash);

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
                ScoreBreakdown = zeroScore,
                PlanningStateHash = planningHash,
                FinalStateHash = finalStateHash,
                FinalResultHash = finalResultHash,
                TickHashes = tickHashes,
                Snapshots = snapshots,
                FinalState = state
            };

            return new SimulationRunOutcome(true, result, ActionValidationResult.Ok());
        }
    }
}
