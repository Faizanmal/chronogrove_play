# CHRONOGROVE — Phased Implementation Roadmap (Phases 02–19)

**Document Status:** Phase 01 Baseline Specification  
**Early Live Deployment Milestone:** **Phase 08** (first custom Chronogrove Unity Web build deployed to `r/play_chronogrove_dev` once a complete, playable vertical slice exists—replacing `SampleGame.*` only at that gate).

---

## Dependency Overview

```mermaid
flowchart TD
  P01["Phase 01: Architecture"] --> P02["Phase 02: Sim Kernel (C# + TS)"]
  P02 --> P03["Phase 03: Env Subsystems & Golden Suite"]
  P03 --> P04["Phase 04: Python Puzzle Gen & Solver"]
  P03 --> P06["Phase 06: 3D World Rendering"]
  P01 --> P05["Phase 05: Original Art & Asset Pipeline"]
  P05 --> P06
  P06 --> P07["Phase 07: Gameplay Interaction & UX"]
  P04 --> P08["Phase 08: Daily Crisis Vertical Slice + 1st Web Deploy"]
  P07 --> P08
  P03 --> P09["Phase 09: Authoritative Devvit Backend & Redis"]
  P08 --> P10["Phase 10: Daily Challenge Lifecycle & Scheduler"]
  P09 --> P10
  P10 --> P11["Phase 11: Persistent World Evolution & Chronicle"]
  P10 --> P12["Phase 12: Solution Remix & Genealogy"]
  P11 --> P13["Phase 13: World Council"]
  P11 --> P14["Phase 14: Discoveries & Companions"]
  P13 --> P15["Phase 15: Expeditions & Weekly Bosses"]
  P14 --> P15
  P12 --> P16["Phase 16: Puzzle Forge UGC"]
  P04 --> P17["Phase 17: AI-Assisted Content Pipeline"]
  P15 --> P18["Phase 18: Optimization, Security & Production QA"]
  P16 --> P18
  P17 --> P18
  P18 --> P19["Phase 19: Hackathon Submission"]
```

---

## Phase Specifications

### Phase 02 — Deterministic Simulation Kernel
- **Dependencies:** Phase 01.
- **Tasks:** Implement `Chronogrove.Shared` & `Chronogrove.Simulation` (pure C#, zero `UnityEngine`) and TypeScript mirror (`src/shared/simulation/`); hex axial grid, `TileState`, `EnvironmentState`, Mulberry32 PRNG, action validation/application, canonical serialization, SHA-256 `stateHash`, and shared JSON schemas (`shared-fixtures/schemas/`).
- **Deliverables:** C# assemblies, TS kernel, Mulberry32 conformance vectors, 5 starter golden fixtures.
- **Tests:** Unity EditMode + `npm run test:unit` asserting bit-identical PRNG, hex math, action validation, and `stateHash`.
- **Acceptance Criteria:** Zero `UnityEngine` refs in `Chronogrove.Simulation`; 100% pass on C# and TS suites.
- **Rollback:** Isolated in new `unity/Assets/Chronogrove/` and `src/shared/simulation/` directories; zero impact on working sample.

### Phase 03 — Environmental Simulation Subsystems
- **Dependencies:** Phase 02.
- **Tasks:** Implement all 10 deterministic tick phases (Events, Climate, Hydrology, Energy BFS, Terrain, Ecology/Wildfire/Blight, Biodiversity Corridors, Resources, Settlements/Monoliths, Synergies & Scoring) identically in C# and TS. Encode all 3 example puzzles from GDD.
- **Deliverables:** Complete 10-phase engine in C# & TS; 20+ golden fixtures covering all 12 crisis families + edge cases; property-based fuzzer (1,000 seeds).
- **Tests:** Zero hash mismatches across all 20+ golden fixtures in C# & TS; `< 3 ms` C# / `< 15 ms` TS for 91-tile 12-tick run; 0 invariant violations in fuzzer.
- **Acceptance Criteria:** All 3 GDD example puzzles solve with >= 2 strategies and fail with 0 actions on both runtimes.
- **Rollback:** Revert `Simulation` & `src/shared/simulation` commits; sample unaffected.

### Phase 04 — Procedural Puzzle Generator & Solver
- **Dependencies:** Phase 03.
- **Tasks:** Build `tools/puzzle_gen/` in Python 3.13: archipelago terrain generator, OR-Tools CP-SAT structural pre-filter, exact kernel solver (calling TS kernel CLI), strategy diversity verifier, exploit detector, duplicate filter, and `src/shared/puzzles/fallbackPack.ts` (14 verified puzzles).
- **Deliverables:** Python CLI generator, `pytest` suite, validated 30-day rolling pack + 14-puzzle fallback pack.
- **Tests:** `pytest` + `npm run test:unit` validating every exported puzzle fails at 0 AP and passes with >= 2 distinct strategies.
- **Acceptance Criteria:** 100% of generated/bundled puzzles pass deterministic solvability and diversity gates.
- **Rollback:** Fall back to hand-authored 3 GDD example puzzles in `src/shared/puzzles/`.

### Phase 05 — Original Art & Asset Pipeline
- **Dependencies:** Phase 01.
- **Tasks:** Create original stylized palette atlas (`512x512` / `1024x1024`), URP 17.6.0 Shader Graphs (`SG_ChronogroveLit`, `SG_ChronogroveWater`, `SG_EnergyPulse`), procedural/Blender low-poly hex tiles, 12 structures, landmarks, foliage, companions, and `docs/ASSET_PROVENANCE.md`.
- **Deliverables:** `unity/Assets/Chronogrove/Art/` prefabs, materials, shaders, audio bank, `StructureCatalog.asset`, `BiomePaletteAsset.asset`, provenance log.
- **Tests:** Unity Editor asset audit script verifying triangle budgets (`<= 750` structures), texture sizes (`<= 1024`), GPU instancing enabled, and 0 missing shader/material refs.
- **Acceptance Criteria:** All core visual assets load cleanly in URP PC & Mobile renderers with `< 5 MB` combined raw texture memory.
- **Rollback:** Keep fallback primitive placeholder prefabs in `Art/Fallback/`.

### Phase 06 — 3D World Rendering
- **Dependencies:** Phases 03, 05.
- **Tasks:** Build `Chronogrove.Presentation`: `IslandBoardRenderer` (hex spawner + floating undersides), `IsometricOrbitCamera`, `TimelineAnimator` (interpolated water/biome/fire/energy transitions), `FlowPreviewRenderer`, `QualityTierConfig`, and `ChronogroveSceneBuilder.cs` editor generator.
- **Deliverables:** Generated `ChronogroveMain.unity` scene, rendering adapters, camera & animation controllers.
- **Tests:** Unity PlayMode test loading all 3 GDD puzzles, stepping 1..T ticks, verifying `< 60` draw calls and 0 runtime exceptions.
- **Acceptance Criteria:** Smooth 60 FPS desktop / 30+ FPS mobile simulation playback decoupled from frame rate.
- **Rollback:** Revert `Presentation/` and re-run `ChronogroveSceneBuilder`.

### Phase 07 — Gameplay Interaction & UX
- **Dependencies:** Phase 06.
- **Tasks:** Implement `Chronogrove.Application` (`GameSessionController`, `CommandHistoryService`, `PreviewService`, `DraftPersistenceService`), `Chronogrove.UI` (Top Bar, Timeline Scrubber, Bottom Tool Dock, Tile Inspector, Victory/Results + Solution DNA, Settings/Accessibility), Input System (`ChronogroveInput.inputactions`), and `< 60s` contextual FTUE.
- **Deliverables:** Fully interactive local game loop + `LocalMockDevvitTransport` + redesigned fast `< 150 KB` `src/client/splash.html`.
- **Tests:** PlayMode UI & input tests (place, rotate, undo, redo, simulate, rewind, win); viewport checks at `375×667` and `1280×720`.
- **Acceptance Criteria:** Unassisted player can complete *"The Parched Terrace"* in `< 60s` in Unity Editor.
- **Rollback:** Keep `SampleScene.unity` intact until Phase 08 cutover.

### Phase 08 — Daily Crisis Gameplay, Chain Reactions & Early Web Deployment
- **Dependencies:** Phases 04, 07.
- **Tasks:** Wire all 12 crisis families, chain-reaction VFX/audio, synergy banners, adaptive hints, `ChronogroveBuildPipeline.cs` (two-build Gzip + uncompressed framework WebGL export), `src/client/bridgeHost.ts` + `.jslib`, and **first custom Chronogrove Unity Web deployment** to `r/play_chronogrove_dev` via `devvit playtest`.
- **Deliverables:** Playable Chronogrove WebGL build in `public/Build/` (`<= 25 MB`), live playtest verification report on desktop & mobile Reddit.
- **Tests:** WebGL browser smoke test + live `r/play_chronogrove_dev` verification checklist.
- **Acceptance Criteria:** End-to-end playable vertical slice loads cleanly inside Reddit post on desktop and mobile with `< 25 MB` build size.
- **Rollback:** Tag/archive previous `public/Build/SampleGame.*` prior to replacing.

### Phase 09 — Authoritative Backend & Persistence
- **Dependencies:** Phase 03.
- **Tasks:** Implement `src/server/core/` (auth, rateLimit, idempotency) and `src/server/routes/v1/` (`bootstrap`, `daily/today`, `solutions/submit`, `results`, `splash-summary`, `user/me`), Redis repository layer, and Unity `HttpDevvitTransport` integration.
- **Deliverables:** Authoritative server verification, Redis storage, dual leaderboards, server unit & integration test suite.
- **Tests:** `npm run test:types`, `eslint`, `npm run test:unit` (tampering rejection, idempotency, rate limit, Redis isolation).
- **Acceptance Criteria:** Server rejects forged scores/actions and matches C# `stateHash` 100% on live submissions.
- **Rollback:** Keep legacy `/api/*` routes untouched until client cutover is verified.

### Phase 10 — Daily Challenge Lifecycle
- **Dependencies:** Phases 08, 09.
- **Tasks:** Configure `devvit.json` Scheduler (`0 0 * * *` `daily-rollover`), implement `dailyService` dual-trigger idempotent rollover, automated Daily Custom Post creation, moderator manual-rollover menu item, and streak/XP tracking.
- **Deliverables:** `src/server/routes/scheduler.ts`, updated `devvit.json`, `dailyService.ts`.
- **Tests:** Concurrent rollover idempotency tests, missed-cron lazy recovery tests, streak rollover edge-case tests.
- **Acceptance Criteria:** Daily challenge rolls over cleanly at `00:00 UTC` (or on first request) with zero duplicate posts or state corruption.
- **Rollback:** Moderator menu item can pin/fallback to curated puzzle pack.

### Phase 11 — Persistent World Evolution & Chronicle
- **Dependencies:** Phase 10.
- **Tasks:** Implement `worldService.ts`, `WorldState` Era progression, `ChronicleEntry` history storage, `/api/v1/world/history`, Unity World Map & Chronicle UI, and "Replay Past Day" archive mode.
- **Deliverables:** Persistent subreddit world state, Chronicle UI, Era visual skybox/badge hooks.
- **Tests:** Multi-day simulated evolution tests verifying single-player and multi-player progression.
- **Acceptance Criteria:** Subreddit world visibly records history and applies modifiers across consecutive days.
- **Rollback:** `WorldState` schema includes `version` field for safe default reset.

### Phase 12 — Solution Remix & Genealogy
- **Dependencies:** Phase 10.
- **Tasks:** Implement `solutionService.ts` spoiler gating (`/gallery/unlock`), Solution Gallery pagination, Replay viewer, Remix fork flow (`parentSolutionId`, `rootSolutionId`, `depth`, `scoreDelta`), Mentor Sparks, and dual Independent/Remixed leaderboards.
- **Deliverables:** Backend Remix API + Unity Gallery/Replay/Remix UI + DNA share card.
- **Tests:** Spoiler-lock enforcement tests (`403 SPOILER_LOCKED`), genealogy integrity tests, leaderboard separation tests.
- **Acceptance Criteria:** Players cannot inspect solutions before solving/opting in; forked solutions preserve full attribution.
- **Rollback:** Feature-flag `galleryEnabled` in bootstrap response.

### Phase 13 — World Council
- **Dependencies:** Phase 11.
- **Tasks:** Implement `councilService.ts` (1 vote per solved user via atomic `HSETNX`, live tallies, optional Devvit Realtime broadcast), rollover vote resolution applying winning modifier to tomorrow's puzzle, and Unity World Council voting modal.
- **Deliverables:** Council API, Realtime push hook, Council UI.
- **Tests:** Duplicate vote prevention, 0-vote default fallback, 1-player tie-break, Realtime fallback-to-poll test.
- **Acceptance Criteria:** Winning vote deterministically mutates next day's `WorldState` and puzzle parameters.
- **Rollback:** Default neutral directive if tally fails.

### Phase 14 — Discoveries & Companions
- **Dependencies:** Phase 11.
- **Tasks:** Implement 18+ deterministic synergy discoveries, `discoveryService.ts`, subreddit-first discovery badges, 6+ collectible Grove Companions (`Dewling`, `Sparkmoth`, `Mossback`, `Emberfin`, etc.), and Unity Codex + companion island spawning.
- **Deliverables:** Discovery engine hooks, Companion prefabs/animations, Codex UI.
- **Tests:** Golden fixtures triggering every discovery; unlock persistence tests.
- **Acceptance Criteria:** Triggering hidden combos awards Codex entry and spawns unlocked companion on island.
- **Rollback:** Purely additive cosmetic/progression layer.

### Phase 15 — Expeditions & Weekly Bosses
- **Dependencies:** Phases 13, 14.
- **Tasks:** Add Sunday `weekly-boss-rollover` scheduler (`0 0 * * 0`), `R=4–5` multi-islet boss puzzles (`The Split Meridian` family), and `expeditionService.ts` collective progress milestones scaling smoothly from 1 to 10,000+ players.
- **Deliverables:** Weekly Boss pipeline, Expedition progress bar UI, bonus community rewards.
- **Tests:** Single-player expedition completion test; `R=5` WebGL performance check (`< 3 ms` sim, `>= 30 FPS`).
- **Acceptance Criteria:** Weekly Boss runs smoothly on mobile and awards collective milestone cleanly.
- **Rollback:** Disable Sunday override to fall back to standard daily pool.

### Phase 16 — Puzzle Forge
- **Dependencies:** Phase 12.
- **Tasks:** Implement 3-step Unity Puzzle Forge editor (Paint → Configure → Beat to Verify), `forgeService.ts` (server-side solvability check, text sanitization, rate limit 3/day), moderator Hide/Remove menu actions, and Forge browser UI.
- **Deliverables:** Forge editor, backend UGC routes, moderation controls.
- **Tests:** Reject unsolvable/profane Forge submissions; verify moderator hide removes puzzle from index.
- **Acceptance Criteria:** Community players can create, verify, share, and play custom islands safely.
- **Rollback:** Toggle `forgeEnabled` flag in `ChronogroveConfig`.

### Phase 17 — AI-Assisted Content Engineering
- **Dependencies:** Phase 04.
- **Tasks:** Build offline `tools/content_pipeline/` scripts that draft themed crisis dispatches, council directives, and candidate puzzle JSONs, then gate 100% of proposals through the Phase 04 deterministic solver, exploit detector, and human approval manifest (`content/approved/`).
- **Deliverables:** Offline content authoring CLI, validation report generator, approved 60-day seasonal pack.
- **Tests:** 100% of approved proposals pass schema + solver + diversity + zero-action-failure checks.
- **Acceptance Criteria:** Zero runtime external AI APIs; all shipped content mathematically verified.
- **Rollback:** Revert to `fallbackPack.ts`.

### Phase 18 — Optimization, Security & Production QA
- **Dependencies:** Phases 15, 16, 17.
- **Tasks:** WebGL build size audit (`<= 25 MB`), memory/FPS profiling on mobile Safari & Android Chrome, full security penetration checklist (tampering, replay, rate limit, data deletion), accessibility audit (colorblind, Reduced Motion, touch targets), fix Windows `npm run lint` script, and human playtest polish pass.
- **Deliverables:** Production QA report, optimized WebGL build, zero P0/P1 bugs.
- **Tests:** Full C#, TS, Python, PlayMode, and live `r/play_chronogrove_dev` regression suite.
- **Acceptance Criteria:** All performance, security, and accessibility targets met and documented.
- **Rollback:** Pin last-known-good build tag prior to optimization pass.

### Phase 19 — Hackathon Submission
- **Dependencies:** Phase 18.
- **Tasks:** Finalize root `README.md`, update `docs/HACKATHON_COMPLIANCE_MATRIX.md` with verified evidence, deploy final version to `r/play_chronogrove_dev` (public subreddit `< 200` members), record `< 60s` gameplay demo video, and prepare Devpost submission package.
- **Deliverables:** Live public demo post, polished `README.md`, compliance evidence, demo video, Devpost copy.
- **Tests:** Live end-to-end smoke test from a fresh Reddit account on desktop and mobile.
- **Acceptance Criteria:** Every item in `docs/HACKATHON_COMPLIANCE_MATRIX.md` verified compliant.
- **Rollback:** Maintain previous uploaded Devvit app version in Developer Portal.
