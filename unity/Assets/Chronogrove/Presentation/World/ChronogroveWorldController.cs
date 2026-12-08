using System;
using System.IO;
using Chronogrove.Shared;
using Chronogrove.Simulation;
using UnityEngine;

namespace Chronogrove.Presentation
{
    [Serializable]
    internal sealed class DevSolutionVariantDto
    {
        public PlayerAction[] actions;
    }

    [Serializable]
    internal sealed class DevSolutionsFileDto
    {
        public DevSolutionVariantDto strategyA;
        public DevSolutionVariantDto strategyB;
    }

    /// <summary>
    /// Top-level coordinator for ChronogroveWorld.unity:
    ///   - Loads real verified PuzzleDefinitions (Parched Terrace, Emberwind Ridge, Split Meridian, or catalogue puzzles)
    ///   - Connects ChronogroveWorldRenderer, IsometricStrategyCamera, TileInteractionController,
    ///     VisualizationOverlayController, and SimulationTimelineAnimator
    ///   - Executes real authoritative SimulationEngine runs for the developer restoration demonstration
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChronogroveWorldController : MonoBehaviour
    {
        public ChronogroveWorldRenderer worldRenderer;
        public IsometricStrategyCamera strategyCamera;
        public TileInteractionController interactionController;
        public VisualizationOverlayController overlayController;
        public SimulationTimelineAnimator timelineAnimator;
        public AtmosphereBackdropController atmosphereController;

        public string defaultPuzzleFileName = "01-the-parched-terrace.json";

        public PuzzleDefinition LoadedPuzzle { get; private set; }
        public PlanningState CurrentPlanningState { get; private set; }
        public SimulationResult LastSimulationResult { get; private set; }

        private readonly SimulationEngine _engine = new SimulationEngine();

        private void Start()
        {
            if (LoadedPuzzle == null && !string.IsNullOrEmpty(defaultPuzzleFileName))
            {
                LoadPuzzleFromSharedFixtures(defaultPuzzleFileName);
            }
        }

        public bool LoadPuzzleFromSharedFixtures(string fileName)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "shared-fixtures", "puzzles", fileName));
            if (!File.Exists(fullPath))
            {
                Debug.LogError($"[ChronogroveWorldController] Puzzle file not found: {fullPath}");
                return false;
            }
            var puzzle = JsonUtility.FromJson<PuzzleDefinition>(File.ReadAllText(fullPath));
            return LoadPuzzle(puzzle);
        }

        public bool LoadPuzzle(PuzzleDefinition puzzle)
        {
            if (puzzle == null || worldRenderer == null) return false;
            LoadedPuzzle = puzzle;
            CurrentPlanningState = ActionApplier.CreatePlanningState(puzzle);
            LastSimulationResult = null;

            worldRenderer.RenderPuzzle(puzzle);
            worldRenderer.SetVoidTilesVisible(false);

            if (interactionController != null)
            {
                interactionController.BindPlanningState(CurrentPlanningState);
            }
            if (overlayController != null)
            {
                overlayController.SetOverlay(VisualizationOverlayMode.None, CurrentPlanningState.Tiles, puzzle);
            }
            if (strategyCamera != null)
            {
                strategyCamera.FrameBounds(worldRenderer.ActiveBoardBounds, immediate: true);
            }
            return true;
        }

        /// <summary>
        /// Developer-only authoritative simulation demonstration for The Parched Terrace.
        /// Reads the verified strategy strictly from shared-fixtures/solutions/ (never from player-facing content/)
        /// and executes the real SimulationEngine, presenting actual TickSnapshots.
        /// </summary>
        public SimulationResult RunParchedTerraceRestorationDemo(bool skipToFinal = false)
        {
            if (LoadedPuzzle == null || LoadedPuzzle.puzzleId != "daily-01-parched-terrace")
            {
                LoadPuzzleFromSharedFixtures("01-the-parched-terrace.json");
            }

            string solPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "shared-fixtures", "solutions", "01-the-parched-terrace.solutions.json"));
            if (!File.Exists(solPath))
            {
                Debug.LogError($"[ChronogroveWorldController] Developer solution file missing: {solPath}");
                return null;
            }

            var sols = JsonUtility.FromJson<DevSolutionsFileDto>(File.ReadAllText(solPath));
            PlayerAction[] actions = sols?.strategyA?.actions ?? Array.Empty<PlayerAction>();

            var outcome = _engine.Run(LoadedPuzzle, actions, new SimulationRunOptions
            {
                CaptureHashes = true,
                CaptureSnapshots = true,
                CaptureTelemetry = true
            });

            if (!outcome.Ok)
            {
                Debug.LogError($"[ChronogroveWorldController] Simulation failed: {outcome.Validation.ErrorCode} - {outcome.Validation.Message}");
                return null;
            }

            LastSimulationResult = outcome.Result;
            if (timelineAnimator != null)
            {
                timelineAnimator.LoadSimulationResult(outcome.Result, autoPlay: !skipToFinal);
                if (skipToFinal) timelineAnimator.SkipToFinal();
            }
            else if (outcome.Result.Snapshots.Length > 0)
            {
                worldRenderer.ApplySnapshot(outcome.Result.Snapshots[outcome.Result.Snapshots.Length - 1], outcome.Result.Victory);
            }

            Debug.Log($"[ChronogroveWorldController] Authoritative Parched Terrace demo ran: victory={outcome.Result.Victory} score={outcome.Result.TotalScore} ticks={outcome.Result.Snapshots.Length} causalEvents={outcome.Result.CausalEvents.Length}");
            return outcome.Result;
        }
    }
}
