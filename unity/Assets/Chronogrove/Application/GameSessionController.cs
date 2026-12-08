using System;
using System.Collections.Generic;
using Chronogrove.Presentation;
using Chronogrove.Shared;
using Chronogrove.Simulation;
using UnityEngine;

namespace Chronogrove.Application
{
    /// <summary>
    /// Cohesive application-level gameplay session controller.
    /// Owns immutable PuzzleDefinition, deterministic PlanningState, Undo/Redo command history,
    /// authoritative SimulationEngine preview, calibrated_v1 crowns, Solution DNA, and progressive hints.
    /// Prevents conflicting actions or duplicate submissions while transitioning.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameSessionController : MonoBehaviour
    {
        public ChronogroveWorldRenderer worldRenderer;
        public IsometricStrategyCamera strategyCamera;
        public TileInteractionController interactionController;
        public VisualizationOverlayController overlayController;
        public SimulationTimelineAnimator timelineAnimator;
        public AudioFeedbackController audioController;

        public GameSessionPhase CurrentPhase { get; private set; } = GameSessionPhase.Loading;
        public PuzzleDefinition ActivePuzzle { get; private set; }
        public CrownThresholdsConfig ActiveCrowns { get; private set; } = new CrownThresholdsConfig();
        public PlanningState CurrentPlanning { get; private set; }
        public SimulationResult LastPreviewResult { get; private set; }
        public SolutionDnaProfile LastDna { get; private set; }
        public bool IsRankedDaily { get; private set; }
        public bool UsedHints { get; private set; }
        public int HintLevelRevealed { get; private set; }
        public bool IsSubmitting { get; private set; }
        public string LastStatusMessage { get; private set; } = string.Empty;

        private readonly List<PlayerAction> _committedActions = new List<PlayerAction>();
        private readonly List<PlayerAction> _redoStack = new List<PlayerAction>();
        private readonly SimulationEngine _engine = new SimulationEngine();

        public IReadOnlyList<PlayerAction> CommittedActions => _committedActions;
        public bool CanUndo => _committedActions.Count > 0 && IsPlanningEditable();
        public bool CanRedo => _redoStack.Count > 0 && IsPlanningEditable();
        public int RemainingAP => CurrentPlanning != null ? CurrentPlanning.RemainingAP : 0;
        public int UsedAP => ActivePuzzle != null && CurrentPlanning != null ? ActivePuzzle.maxAP - CurrentPlanning.RemainingAP : 0;

        public event Action<GameSessionPhase> OnPhaseChanged;
        public event Action<PlanningState> OnPlanningUpdated;
        public event Action<SimulationResult, int, SolutionDnaProfile> OnSimulationCompleted;
        public event Action<string> OnStatusNotification;

        public void StartMission(PuzzleDefinition puzzle, CrownThresholdsConfig crowns = null, bool isRankedDaily = true, bool showIntro = true)
        {
            if (puzzle == null)
            {
                TransitionTo(GameSessionPhase.ErrorRecovery, "Cannot start mission: PuzzleDefinition is null.");
                return;
            }

            ActivePuzzle = puzzle;
            ActiveCrowns = crowns ?? new CrownThresholdsConfig();
            IsRankedDaily = isRankedDaily;
            UsedHints = false;
            HintLevelRevealed = 0;
            IsSubmitting = false;
            LastPreviewResult = null;
            LastDna = null;
            _committedActions.Clear();
            _redoStack.Clear();

            CurrentPlanning = ActionApplier.CreatePlanningState(puzzle);

            if (worldRenderer != null)
            {
                worldRenderer.RenderPuzzle(puzzle);
                worldRenderer.SetVoidTilesVisible(false);
            }
            if (interactionController != null)
            {
                interactionController.BindPlanningState(CurrentPlanning);
                interactionController.SelectTool(StructureType.None);
            }
            if (strategyCamera != null && worldRenderer != null)
            {
                strategyCamera.FrameBounds(worldRenderer.ActiveBoardBounds, immediate: true);
            }

            OnPlanningUpdated?.Invoke(CurrentPlanning);
            TransitionTo(showIntro ? GameSessionPhase.MissionIntroduction : GameSessionPhase.Planning, $"Loaded {puzzle.puzzleId}");
        }

        public void DismissIntroduction()
        {
            if (CurrentPhase == GameSessionPhase.MissionIntroduction)
            {
                TransitionTo(GameSessionPhase.Planning, "Planning phase active.");
            }
        }

        public bool TryCommitAction(PlayerAction action, out ActionValidationResult validation)
        {
            if (!IsPlanningEditable() || CurrentPlanning == null)
            {
                validation = ActionValidationResult.Fail(ActionErrorCode.ERR_INVALID_ACTION_TYPE, -1, "Actions are locked outside Planning phase.");
                Notify(validation.Message);
                return false;
            }

            validation = ActionValidator.ValidateAction(CurrentPlanning, action, _committedActions.Count);
            if (!validation.Valid)
            {
                audioController?.PlayClip("SFX_Warning");
                Notify(validation.Message);
                return false;
            }

            _committedActions.Add(action);
            _redoStack.Clear();
            RebuildPlanningFromPrefix();

            if (action.type == "rotate") audioController?.PlayClip("SFX_Rotate");
            else audioController?.PlayClip("SFX_Place");

            Notify($"Applied {action.type} (AP left: {RemainingAP})");
            return true;
        }

        public bool TryPlaceStructure(int tileIndex, StructureType structureType, int rotation, out ActionValidationResult validation) =>
            TryCommitAction(PlayerAction.Place(tileIndex, structureType, rotation), out validation);

        public bool TryRemoveStructure(int tileIndex, out ActionValidationResult validation) =>
            TryCommitAction(PlayerAction.Remove(tileIndex), out validation);

        public bool TryRotateStructure(int tileIndex, int newRotation, out ActionValidationResult validation) =>
            TryCommitAction(PlayerAction.Rotate(tileIndex, newRotation), out validation);

        public bool TryCarveTerrain(int tileIndex, out ActionValidationResult validation) =>
            TryCommitAction(PlayerAction.Carve(tileIndex), out validation);

        public bool Undo()
        {
            if (!CanUndo) return false;
            PlayerAction last = _committedActions[_committedActions.Count - 1];
            _committedActions.RemoveAt(_committedActions.Count - 1);
            _redoStack.Add(last);
            RebuildPlanningFromPrefix();
            audioController?.PlayClip("SFX_Rotate");
            Notify($"Undid {last.type} (AP left: {RemainingAP})");
            return true;
        }

        public bool Redo()
        {
            if (!CanRedo) return false;
            PlayerAction next = _redoStack[_redoStack.Count - 1];
            _redoStack.RemoveAt(_redoStack.Count - 1);
            _committedActions.Add(next);
            RebuildPlanningFromPrefix();
            audioController?.PlayClip("SFX_Place");
            Notify($"Redid {next.type} (AP left: {RemainingAP})");
            return true;
        }

        public void RestartPlanning()
        {
            if (ActivePuzzle == null || IsSubmitting) return;
            _committedActions.Clear();
            _redoStack.Clear();
            LastPreviewResult = null;
            RebuildPlanningFromPrefix();
            TransitionTo(GameSessionPhase.Planning, "Board reset to initial state.");
        }

        public SimulationResult RunSimulationPreview(bool autoPlay = true)
        {
            if (ActivePuzzle == null || IsSubmitting) return null;
            TransitionTo(GameSessionPhase.Simulating, "Running deterministic environmental simulation...");

            var outcome = _engine.Run(ActivePuzzle, _committedActions.ToArray(), new SimulationRunOptions
            {
                CaptureHashes = true,
                CaptureSnapshots = true,
                CaptureTelemetry = true
            });

            if (!outcome.Ok)
            {
                TransitionTo(GameSessionPhase.Planning, $"Simulation rejected: {outcome.Validation.Message}");
                audioController?.PlayClip("SFX_Warning");
                return null;
            }

            LastPreviewResult = outcome.Result;
            int calibratedCrowns = ActiveCrowns.ComputeCrowns(outcome.Result.Victory, outcome.Result.TotalScore);
            LastDna = SolutionDnaProfile.FromResult(outcome.Result, ActivePuzzle.maxAP, UsedAP);

            if (timelineAnimator != null)
            {
                timelineAnimator.LoadSimulationResult(outcome.Result, autoPlay: autoPlay);
            }

            TransitionTo(autoPlay ? GameSessionPhase.Playback : GameSessionPhase.Results,
                outcome.Result.Victory
                    ? $"Restoration Succeeded! Score {outcome.Result.TotalScore} ({calibratedCrowns} Crowns)"
                    : BuildFailureExplanation(outcome.Result));

            audioController?.PlayClip(outcome.Result.Victory ? "SFX_Victory" : "SFX_Warning");
            OnSimulationCompleted?.Invoke(outcome.Result, calibratedCrowns, LastDna);
            return outcome.Result;
        }

        public void ReturnToPlanningFromPreview()
        {
            if (IsSubmitting || ActivePuzzle == null) return;
            timelineAnimator?.Pause();
            RebuildPlanningFromPrefix();
            TransitionTo(GameSessionPhase.Planning, "Returned to Planning.");
        }

        public void OpenResults()
        {
            if (LastPreviewResult == null) return;
            timelineAnimator?.SkipToFinal();
            TransitionTo(GameSessionPhase.Results, "Viewing Results.");
        }

        public string RequestProgressiveHint()
        {
            if (ActivePuzzle == null || CurrentPlanning == null) return string.Empty;
            UsedHints = true;
            HintLevelRevealed = Mathf.Min(3, HintLevelRevealed + 1);

            if (HintLevelRevealed == 1)
            {
                return "Hint 1 (Objective): Trace water flow downhill from Ancient Springs toward distressed Settlements and fertile soil.";
            }
            if (HintLevelRevealed == 2)
            {
                return $"Hint 2 (Budget & Tools): You have {RemainingAP} AP left. Combine Aqueducts to route water with Waterwheels or Seed Shrines for ecological recovery.";
            }
            return "Hint 3 (Strategy): Avoid placing energy structures without an adjacent water or wind source; test your plan with Simulate at any time without penalty!";
        }

        public int GetCalibratedCrowns() =>
            LastPreviewResult != null ? ActiveCrowns.ComputeCrowns(LastPreviewResult.Victory, LastPreviewResult.TotalScore) : 0;

        public string BuildFailureExplanation(SimulationResult result)
        {
            if (result == null) return "Simulation did not complete.";
            if (result.Victory) return "All primary objectives achieved!";
            if (result.FinalState != null)
            {
                for (int i = 0; i < result.FinalState.Tiles.Length; i++)
                {
                    TileState t = result.FinalState.Tiles[i];
                    if (t.StructureType == StructureType.Settlement && t.Stability < 700)
                    {
                        return $"Settlement at ({t.Q},{t.R}) dropped to {t.Stability}/1000 stability — route water or shelter it from hazards.";
                    }
                    if (t.Fire > 0)
                    {
                        return $"Active wildfire remained burning at ({t.Q},{t.R}) — quench with water or block with a Stone Barrier.";
                    }
                }
            }
            return "One or more mandatory restoration objectives were not met. Scrub the timeline to inspect which tick failed.";
        }

        private void RebuildPlanningFromPrefix()
        {
            PlanningState initial = ActionApplier.CreatePlanningState(ActivePuzzle);
            var applied = ActionApplier.ApplyActionSequence(initial, _committedActions.ToArray());
            CurrentPlanning = applied.State;
            worldRenderer?.ApplyPlanningState(CurrentPlanning);
            interactionController?.BindPlanningState(CurrentPlanning);
            OnPlanningUpdated?.Invoke(CurrentPlanning);
        }

        private bool IsPlanningEditable() =>
            CurrentPhase == GameSessionPhase.Planning || CurrentPhase == GameSessionPhase.PlacementPreview;

        private void TransitionTo(GameSessionPhase next, string msg)
        {
            CurrentPhase = next;
            Notify(msg);
            OnPhaseChanged?.Invoke(next);
        }

        private void Notify(string msg)
        {
            LastStatusMessage = msg;
            OnStatusNotification?.Invoke(msg);
        }
    }
}
