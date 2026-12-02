# CHRONOGROVE — Unity Engineering Architecture

**Document Status:** Phase 01 Baseline Specification  
**Unity Editor Version:** `6000.6.10f1 (40e81493c67d)` (Do not silently upgrade)  
**Render Pipeline:** Universal Render Pipeline (URP) `17.6.0` (already installed and active)  
**Target Platform:** Unity Web (WebGL / WebAssembly, single-threaded, Gzip + uncompressed framework two-build workflow)  
**Repository Path:** `unity/` (nested Git repository cloned from `reddit/devvit-unity-project`)

---

## 1. Render Pipeline & Project Settings Evaluation

Audit of `unity/Packages/manifest.json` and `unity/ProjectSettings/` confirms:
- **URP 17.6.0 is already configured** (`m_CustomRenderPipeline` active in `GraphicsSettings.asset`), with pre-configured `PC_RPAsset.asset`, `PC_Renderer.asset`, `Mobile_RPAsset.asset`, and `Mobile_Renderer.asset` under `unity/Assets/Settings/`. **No pipeline migration is required.**
- **Color Space:** Linear (`m_ActiveColorSpace: 1`) — keep Linear for crisp PBR/stylized lighting and bloom.
- **WebGL Threading:** `webGLThreadsSupport: 0` — MUST remain disabled so the build does not require `Cross-Origin-Opener-Policy` / `Cross-Origin-Embedder-Policy` headers inside Reddit's iframe.
- **Code Stripping:** `stripEngineCode: 1` — keep enabled; maintain a `link.xml` for JSON serialization DTOs so IL2CPP does not strip reflection-accessed fields.
- **Memory Growth:** Initial `32 MB`, Max `2048 MB`, Geometric growth (`webGLMemoryGrowthMode: 2`) — appropriate for mobile Safari/Chrome WebViews; target peak runtime heap `< 256 MB` on mobile.
- **API Compatibility:** `.NET Standard 2.1` (`apiCompatibilityLevel: 6`) — supports `System.Security.Cryptography.SHA256`, `Span<T>`, and clean pure-C# assemblies.

---

## 2. Assembly Definition (`.asmdef`) Architecture & Module Boundaries

To enforce strict decoupling, fast incremental compiles, and coding-agent-friendly testing, all Chronogrove code lives under `unity/Assets/Chronogrove/` (leaving the existing sample under `unity/Assets/Scripts/` and `unity/Assets/Scenes/SampleScene.unity` intact until cutover):

```
unity/Assets/Chronogrove/
├── Simulation/            [Chronogrove.Simulation.asmdef]      (NO UnityEngine ref!)
├── Shared/                [Chronogrove.Shared.asmdef]          (DTOs, JSON contracts, NO UnityEngine ref)
├── Bridge/                [Chronogrove.Bridge.asmdef]          (HTTP/Devvit transport + Local Mock)
├── Application/           [Chronogrove.Application.asmdef]     (Game state machine, Undo/Redo, Session)
├── Presentation/          [Chronogrove.Presentation.asmdef]    (3D Hex World, Camera, VFX, Animation)
├── UI/                    [Chronogrove.UI.asmdef]              (UGUI/TMP HUD, Inspectors, Galleries)
├── Editor/                [Chronogrove.Editor.asmdef]          (Scene builders, Build automation, Validators)
└── Tests/
    ├── EditMode/          [Chronogrove.Tests.EditMode.asmdef]  (Pure C# sim, golden fixtures, bridge mock)
    └── PlayMode/          [Chronogrove.Tests.PlayMode.asmdef]  (Scene bootstrap, input, UI smoke tests)
```

### Dependency DAG (Strict — Zero Circular References)
- `Chronogrove.Shared` → *(none)*
- `Chronogrove.Simulation` → `Chronogrove.Shared`
- `Chronogrove.Bridge` → `Chronogrove.Shared`, `UnityEngine.UnityWebRequestModule`
- `Chronogrove.Application` → `Chronogrove.Simulation`, `Chronogrove.Shared`, `Chronogrove.Bridge`
- `Chronogrove.Presentation` → `Chronogrove.Application`, `Chronogrove.Simulation`, `Chronogrove.Shared`, `Unity.InputSystem`, `Unity.RenderPipelines.Universal.Runtime`
- `Chronogrove.UI` → `Chronogrove.Application`, `Chronogrove.Simulation`, `Chronogrove.Shared`, `Unity.TextMeshPro`
- `Chronogrove.Editor` → all runtime assemblies (Editor-only)

---

## 3. Core Runtime Modules

### 3.1 Pure C# Simulation (`Chronogrove.Simulation`)
- Implements the exact 10-phase fixed-point integer kernel from `docs/SIMULATION_ENGINE_SPEC.md`.
- Zero `MonoBehaviour`, zero `UnityEngine`, zero `float`.
- Exposes `SimulationEngine.Run(PuzzleDefinition puzzle, IReadOnlyList<PlayerAction> actions)` returning `SimulationResult` (final state, per-tick snapshots, synergies, score breakdown, SHA-256 `stateHash`).

### 3.2 Application Services (`Chronogrove.Application`)
- **`GameSessionController`**: Owns the high-level state machine:
  `Boot → LoadingChallenge → Planning → Simulating → VictoryReview → CouncilVote → GalleryInspect / RemixPlanning`.
- **`CommandHistoryService`**: Deterministic Undo/Redo stack (`IPlayerAction`) preserving the exact committed action sequence (no unsafe action compaction; Undo/Redo reconstructs identical authoritative planning state from `P_0`).
- **`PreviewService`**: Runs `SimulationEngine.Run(...)` synchronously (`< 3 ms`) whenever a player hovers or places a structure to compute live projected flow lines and resource deltas without mutating committed state.
- **`DraftPersistenceService`**: Saves/restores in-progress daily placements via `PlayerPrefs` (keyed by `postId + puzzleId`) for seamless same-day resume.

### 3.3 Bridge & Local Mock Transport (`Chronogrove.Bridge`)
- Defines `IDevvitTransport` interface with `Task<ApiResult<T>>` / coroutine adapters.
- **`HttpDevvitTransport`**: Uses `UnityWebRequest` against relative `/api/v1/*` routes (preserving Reddit's proven same-origin pattern from `DevvitBridge.cs`), with request correlation IDs, exponential backoff retries on `5xx`/network errors, and strict timeouts.
- **`LocalMockDevvitTransport`**: Automatically active in Unity Editor (or when `ChronogroveConfig.UseMockBackend` is enabled), serving deterministic local daily puzzles, mock leaderboards, remix trees, and World Council votes from `StreamingAssets/MockData/` so developers and coding agents can build and test 100% of gameplay inside Unity without deploying to Reddit.

### 3.4 World Rendering & Prefab Architecture (`Chronogrove.Presentation`)
- **Data-Driven Island Spawner (`IslandBoardRenderer`)**: Instantiates hex terrain columns from `PuzzleDefinition` using axial-to-world conversion (`hexSize = 1.0f`, elevation step `0.35f` world units).
- **GPU Instancing & Pooling:** Hex tiles, foliage clusters, water surface planes, and particle bursts use pooled prefabs and instanced URP Lit/Stylized materials to keep draw calls `< 60` on mobile WebGL.
- **Animation Orchestrator (`TimelineAnimator`)**: Decouples visual playback speed (`1x`, `2x`, `Step`, `Scrub`) from deterministic `TickSnapshot[]` data. Interpolates water heights, biome color blends, structure build pop-ins, wildfire embers, and companion reactions smoothly over `0.45s` per tick (or instant snap in Reduced Motion mode).

### 3.5 Input & Camera (`Chronogrove.Presentation`)
- Uses installed **Unity Input System (`1.20.1`)** via a dedicated `ChronogroveInput.inputactions` asset supporting unified Pointer (mouse + single-touch), Pinch-to-Zoom, Two-Finger Pan, and Keyboard shortcuts.
- **`IsometricOrbitCamera`**: Smooth damped orbital camera clamped to safe pitch (`28°–62°`) and zoom bounds (`radius 6–18`), auto-framed to the island's bounding sphere on load.

### 3.6 UI Architecture (`Chronogrove.UI`)
- Uses **UGUI + TextMeshPro** (already installed and battle-tested in Unity WebGL; avoids UI Toolkit WebGL font/layout edge cases on iOS Safari).
- **Responsive Safe-Area Canvas Scaler:** `Scale With Screen Size` (`1080x1920` reference with dynamic match `0.5` switching smoothly between portrait mobile and 16:9 desktop).
- **View-Model Binding:** UI panels subscribe to C# events on `GameSessionController` (never polling in `Update()`).

### 3.7 ScriptableObject Configuration
- `ChronogroveConfig.asset`: Environment flags, API timeouts, mock mode toggle.
- `StructureCatalog.asset`: Maps `StructureType` enum → display name, icon, prefab, audio cue, tooltip, AP cost.
- `BiomePaletteAsset.asset`: Maps `BiomeType` → material, albedo tint, foliage prefab, transition VFX.
- `QualityTierConfig.asset`: Desktop vs. Mobile WebGL shadow, MSAA, particle cap, and DPR settings.

---

## 4. Coding-Agent-Friendly Scene & Editor Tooling (`Chronogrove.Editor`)

Manual Unity Inspector wiring is error-prone for coding agents. Therefore, **scenes must be reproducibly generated/verified by Editor scripts**:
1. **`ChronogroveSceneBuilder.cs`** (`Menu: Chronogrove/Build Main Scene`): Programmatically constructs `unity/Assets/Chronogrove/Scenes/ChronogroveMain.unity` with Lighting, URP Volume, IsometricOrbitCamera, BoardRoot, AudioManager, and Responsive UI Canvas wired to prefabs.
2. **`ChronogroveBuildPipeline.cs`** (`Menu: Chronogrove/Build WebGL for Devvit`): Automates Reddit's required **two-build WebGL compression workflow**:
   - Build 1 (Gzip): exports `Chronogrove.data.unityweb`, `Chronogrove.wasm.unityweb`, `Chronogrove.loader.js`.
   - Build 2 (Uncompressed): exports `Chronogrove.framework.js`.
   - Validates total artifact size `< 30 MB` target (`< 100 MB` hard Devvit limit) and copies artifacts to `public/Build/` only when explicitly invoked (never overwriting `SampleGame.*` until Phase 08 vertical slice cutover).
3. **`GoldenFixtureSyncValidator.cs`**: Verifies `shared-fixtures/golden/*.json` are readable by EditMode tests and have valid schemas.

---

## 5. Audio & Asset Loading

- **Audio:** Lightweight `AudioClip` bank (water splash, wood/stone placement click, harmonic bloom chime, wind loop, victory chord) using Vorbis compression (quality `0.5`) to stay `< 2 MB` total. Respects WebGL browser autoplay policy (unlocks `AudioContext` on first pointer tap).
- **Asset Loading:** All core Phase 02–16 prefabs and materials are bundled directly into the primary scene/Resources catalog for zero secondary network stalls; heavy optional companion cosmetics can be loaded on-demand if needed.
