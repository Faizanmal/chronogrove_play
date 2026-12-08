using System;
using Chronogrove.Simulation;
using UnityEngine;

namespace Chronogrove.Presentation
{
    /// <summary>
    /// Deterministic simulation-driven visual playback consuming actual TickSnapshots and CausalEvents.
    /// Never fabricates victory or restoration effects when objectives fail; decoupled from simulation rules.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SimulationTimelineAnimator : MonoBehaviour
    {
        public ChronogroveWorldRenderer worldRenderer;
        public float secondsPerTick = 0.85f;
        public bool reducedMotion;

        public bool IsPlaying { get; private set; }
        public int CurrentTickIndex { get; private set; } = -1;
        public SimulationResult ActiveResult { get; private set; }

        public event Action<int, TickSnapshot> OnTickPresented;
        public event Action<SimulationResult> OnPlaybackCompleted;

        private float _timer;

        public void LoadSimulationResult(SimulationResult result, bool autoPlay = false)
        {
            ActiveResult = result;
            CurrentTickIndex = -1;
            _timer = 0f;
            IsPlaying = autoPlay;

            if (result?.Snapshots != null && result.Snapshots.Length > 0)
            {
                SeekTick(0);
            }
        }

        public void Play() => IsPlaying = ActiveResult != null && ActiveResult.Snapshots != null && ActiveResult.Snapshots.Length > 0;
        public void Pause() => IsPlaying = false;

        public void SkipToFinal()
        {
            if (ActiveResult?.Snapshots == null || ActiveResult.Snapshots.Length == 0) return;
            IsPlaying = false;
            SeekTick(ActiveResult.Snapshots.Length - 1);
            OnPlaybackCompleted?.Invoke(ActiveResult);
        }

        public void SeekTick(int snapshotIndex)
        {
            if (ActiveResult?.Snapshots == null || ActiveResult.Snapshots.Length == 0) return;
            int clamped = Mathf.Clamp(snapshotIndex, 0, ActiveResult.Snapshots.Length - 1);
            CurrentTickIndex = clamped;
            TickSnapshot snap = ActiveResult.Snapshots[clamped];
            bool isFinalVictory = (clamped == ActiveResult.Snapshots.Length - 1) && ActiveResult.Victory;
            if (worldRenderer != null)
            {
                worldRenderer.reducedMotion = reducedMotion;
                worldRenderer.ApplySnapshot(snap, isFinalVictory);
            }
            OnTickPresented?.Invoke(clamped, snap);
        }

        private void Update()
        {
            if (!IsPlaying || ActiveResult?.Snapshots == null || ActiveResult.Snapshots.Length == 0) return;
            float stepDuration = reducedMotion ? Mathf.Max(0.25f, secondsPerTick * 0.5f) : secondsPerTick;
            _timer += Time.deltaTime;
            if (_timer >= stepDuration)
            {
                _timer -= stepDuration;
                if (CurrentTickIndex + 1 < ActiveResult.Snapshots.Length)
                {
                    SeekTick(CurrentTickIndex + 1);
                }
                else
                {
                    IsPlaying = false;
                    OnPlaybackCompleted?.Invoke(ActiveResult);
                }
            }
        }
    }
}
