# CHRONOGROVE — Interactive 3D World Rendering Architecture

**Phase:** Phase 06 — Interactive 3D World Rendering & Premium Environment Enhancement  
**Scene:** [`unity/Assets/Chronogrove/Scenes/ChronogroveWorld.unity`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Scenes/ChronogroveWorld.unity)  
**Assembly:** `Chronogrove.Presentation` (references `Chronogrove.Shared` & `Chronogrove.Simulation`; pure simulation assemblies remain 100% free of `UnityEngine`).

---

## 1. Layered Architecture

```mermaid
flowchart LR
  Sim["Chronogrove.Simulation (Pure C#)\nPuzzleDefinition / PlanningState / SimulationResult"] --> Ctrl["ChronogroveWorldController"]
  Ctrl --> Renderer["ChronogroveWorldRenderer"]
  Ctrl --> Anim["SimulationTimelineAnimator"]
  Ctrl --> Inter["TileInteractionController"]
  Ctrl --> Overlays["VisualizationOverlayController"]
  Ctrl --> Cam["IsometricStrategyCamera"]
  Renderer --> IslandGen["ConnectedIslandMeshGenerator"]
  Renderer --> Catalog["ChronogroveAssetCatalog"]
```

- **Single Source of Truth:** Presentation code NEVER duplicates placement legality, hydrology, energy, or scoring logic. `TileInteractionController` calls `ActionValidator.ValidateAction(...)` directly; `SimulationTimelineAnimator` consumes authoritative `TickSnapshot[]` and `CausalEvent[]` from `SimulationEngine.Run(...)`.
- **Unknown Asset Safety:** Any unsupported `StructureType` logs a warning, increments `UnknownAssetFallbackCount`, and renders `explicitFallbackStructurePrefab` rather than silently displaying the wrong building.
- **Preserved Baselines:** `ChronogroveArtGallery.unity`, `SampleScene.unity`, and `public/Build/SampleGame.*` remain completely intact.
