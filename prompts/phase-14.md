# CHRONOGROVE — Phase 14 Prompt: Discoveries & Collectible Companions

## Role
Act as a gameplay progression designer, Unity presentation engineer, and backend persistence engineer.

## Objective
Implement 18+ deterministic environmental **Rare Discoveries** (hidden cross-system synergies), subreddit-first discovery announcements, 6+ original collectible **Grove Companions** that inhabit the player's 3D island, and the Unity Codex UI.

## Required Prior Documentation
- `AGENTS.md`
- `docs/GAME_DESIGN_DOCUMENT.md` (Section 13)
- `docs/SIMULATION_ENGINE_SPEC.md`
- `docs/ART_DIRECTION.md`
- `docs/UX_DESIGN_SPEC.md`
- `docs/PHASE_11_COMPLETION_REPORT.md`

## Scope
- Expand deterministic synergy detection (both C# & TS, keeping golden conformance 100%) to 18 named discoveries.
- `src/server/services/discoveryService.ts` persisting player & subreddit-first unlocks.
- Unity `CompanionController` (spawning unlocked companions onto restored tiles with procedural bob/hop animations) and `CodexPanel`.

## Implementation Steps
1. Define 18 deterministic cross-system synergies in `Chronogrove.Simulation` and `src/shared/simulation/` (e.g., *Hydro-Electric Cascade*, *Cooling Canopy*, *Geothermal Mist*, *Living Firebreak*, *Wildlife Corridor*, *Solar Reserve*, *Glacial Thaw*, *Skyline Conduit*, *Purified Bloom*, etc.) with golden fixture tests proving every single one triggers identically in C# and TS.
2. Implement `src/server/services/discoveryService.ts`:
   - Records newly triggered discoveries in `cg:v1:user:profile:{userId}` (`discoveriesJson`, `companionsJson`) and checks subreddit-first unlock (`cg:v1:world:discoveries` Hash `discoveryId → firstAuthor`).
   - Maps ecological/discovery milestones to 6 collectible Companions (`Dewling`, `Sparkmoth`, `Mossback`, `Emberfin`, `Frostwisp`, `Galewing`).
3. Implement Unity `CompanionSpawner.cs` spawning the player's selected/unlocked companions onto matching restored tiles (e.g., `Dewling` near water, `Sparkmoth` near energized relays) with lightweight procedural idle/victory animations (zero heavy skeletal skinning).
4. Build Unity `CodexPanel` displaying silhouette/unlocked Discovery cards (with subreddit-first attribution) and Companion equip toggles.

## Architectural Constraints
- All 18 discoveries MUST remain 100% deterministic across C# and TypeScript (`shared-fixtures/golden/` updated & passing).
- Companion meshes `<= 600` tris each; zero WebGL frame-rate regression.

## Testing Requirements
- Cross-language golden fixture test triggering all 18 discoveries identically in C# and TS.
- Backend unlock & subreddit-first persistence tests (`src/server/__tests__/discovery.test.ts`).
- `npm run test:types`, `npx eslint "src/**/*.{ts,tsx}"`, `npm run test:unit`.

## Acceptance Criteria
- Every discovery triggers deterministically, persists to player profile & subreddit-first record, unlocks Companions, and renders visibly on the 3D island.

## Expected Deliverables
- Expanded C#/TS synergy engine + golden fixtures
- `src/server/services/discoveryService.ts`
- Unity `CompanionSpawner.cs` & `CodexPanel`
- `docs/PHASE_14_COMPLETION_REPORT.md`

## Completion Report
List all 18 verified discoveries, test outputs, draw-call impact, and Phase 15 readiness verdict.
