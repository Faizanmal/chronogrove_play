# CHRONOGROVE — Phase 06 Prompt: 3D World Rendering

## Role
Act as a senior Unity graphics and presentation engineer specializing in URP WebGL optimization and programmatic scene construction.

## Objective
Implement `Chronogrove.Presentation` and `Chronogrove.Editor` scene generation so any `PuzzleDefinition` and `SimulationResult` renders as a lush, responsive 3D floating-island diorama with smooth orbital camera controls, interpolated timeline animations, and live flow previews.

## Required Prior Documentation
- `AGENTS.md`
- `docs/UNITY_ARCHITECTURE.md`
- `docs/ART_DIRECTION.md`
- `docs/SIMULATION_ENGINE_SPEC.md`
- `docs/PHASE_03_COMPLETION_REPORT.md` & `docs/PHASE_05_COMPLETION_REPORT.md`

## Scope
- `Chronogrove.Presentation.asmdef` and `Chronogrove.Editor.asmdef`
- Data-driven hex island spawner, orbital camera, tick-interpolation animator, flow/range preview overlays, crisis atmosphere controller, and `ChronogroveSceneBuilder.cs`.

## Implementation Steps
1. Create `unity/Assets/Chronogrove/Presentation/Chronogrove.Presentation.asmdef` and `unity/Assets/Chronogrove/Editor/Chronogrove.Editor.asmdef`.
2. Implement `HexWorldMath.cs` converting axial `(q, r)` + `elevation` (`0.35f` step, `hexSize = 1.0f`) to 3D world coordinates and raycast-to-hex picking.
3. Implement `IslandBoardRenderer.cs`: pools and spawns beveled hex columns, tapered floating undersides, landmarks, player structures, water surface planes, and foliage clusters using `MaterialPropertyBlock` (`_Wetness`, `_Frost`, `_Scorch`) to preserve GPU instancing.
4. Implement `IsometricOrbitCamera.cs` (`FOV 34°`, clamped pitch `28°–62°`, damped orbit/pan/pinch-zoom, auto-framing to island bounds above bottom HUD safe area).
5. Implement `TimelineAnimator.cs`: smoothly interpolates `TickSnapshot[t-1] → TickSnapshot[t]` (`0.45s/tick`, `1x/2x/Step/Scrub`, instant snap in Reduced Motion mode), driving water rise, biome blooms, rotating waterwheels/turbines, fire/blight VFX, and crisis sky lighting.
6. Implement `FlowPreviewRenderer.cs`: displays live translucent hex range rings (Water, Energy, Barrier) and directional flow arrows during planning hover.
7. Implement `ChronogroveSceneBuilder.cs` (`Menu: Chronogrove/Build Main Scene`) generating `unity/Assets/Chronogrove/Scenes/ChronogroveMain.unity` cleanly with zero manual wiring required.

## Architectural Constraints
- Presentation MUST NOT mutate simulation state directly; it only reads `PuzzleDefinition`, `TileState[]`, and `TickSnapshot[]`.
- Keep draw calls `<= 60` and frame time `< 16.6 ms` (desktop) / `< 33.3 ms` (mobile) on `R=5` islands.
- Preserve `unity/Assets/Scenes/SampleScene.unity`.

## Testing Requirements
- PlayMode test (`WorldRenderingSmokeTests.cs`) spawning all 3 GDD puzzles, animating Ticks `1..T`, verifying zero null refs, zero console errors, and draw call budget.

## Acceptance Criteria
- `ChronogroveMain.unity` regenerates deterministically via `ChronogroveSceneBuilder`.
- All 3 GDD example puzzles render with crisp silhouettes, animated water/biome transitions, and smooth camera controls.

## Expected Deliverables
- `unity/Assets/Chronogrove/Presentation/`, `Editor/ChronogroveSceneBuilder.cs`, `Scenes/ChronogroveMain.unity`
- PlayMode tests + `docs/PHASE_06_COMPLETION_REPORT.md`

## Completion Report
Report draw call counts, frame timings, scene builder verification, and Phase 07 readiness verdict.
