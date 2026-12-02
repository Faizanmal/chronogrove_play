# CHRONOGROVE — Phase 12 Prompt: Solution Remix & Genealogy

## Role
Act as a social gameplay systems engineer and backend security specialist.

## Objective
Implement Chronogrove's signature **Solution Remix** system: spoiler-gated Solution Gallery, tick-by-tick community Replay viewer, Fork-to-Plan workflow, full Remix genealogy & attribution (`parentSolutionId`, `rootSolutionId`, `depth`, `scoreDelta`, Mentor Sparks), and strictly separated Independent vs. Remixed leaderboards.

## Required Prior Documentation
- `AGENTS.md`
- `docs/GAME_DESIGN_DOCUMENT.md` (Section 12)
- `docs/DEVVIT_ARCHITECTURE.md`
- `docs/BRIDGE_PROTOCOL.md`
- `docs/UX_DESIGN_SPEC.md`
- `docs/SECURITY_AND_RELIABILITY.md`
- `docs/PHASE_10_COMPLETION_REPORT.md`

## Scope
- Backend `solutionService.ts` and routes: `POST /api/v1/gallery/unlock`, `GET /api/v1/solutions/:dayKey`, `GET /api/v1/solutions/detail/:solutionId`, plus Remix ancestry handling in `POST /api/v1/solutions/submit`.
- Unity `SolutionGalleryPanel`, Replay mode banner, Remix fork flow, and Genealogy badge UI.

## Implementation Steps
1. Implement `src/server/services/solutionService.ts`:
   - Enforce spoiler gate: `GET /api/v1/solutions/*` returns `403 SPOILER_LOCKED` unless `cg:v1:sol:user:{dayKey}:{userId}` has `indSolutionId` OR `galleryUnlocked == "1"`.
   - `POST /api/v1/gallery/unlock` sets `galleryUnlocked = "1"` (irreversibly switching that user's `dayKey` eligibility to `remixed` if they have not yet submitted an independent solve).
   - On `submit`: verify `parentSolutionId` exists for `dayKey`, compute `rootSolutionId`, `generationDepth`, `scoreDelta`, award `+1` Mentor Spark to `parent.authorId` (if `parent.authorId !== userId`), prune `cg:v1:sol:day:{dayKey}` to top 200.
   - Route Independent solves to `cg:v1:lb:ind:{dayKey}` and Remixed solves to `cg:v1:lb:rmx:{dayKey}`.
2. Build Unity `SolutionGalleryPanel` (Independent Top / Remix Innovation / Recent tabs, blurred Spoiler Veil state with explicit opt-in dialog).
3. Implement **Watch Replay** (loads solution's `actions[]` into read-only playback mode with author & genealogy header) and **Remix This** (loads `actions[]` into Planning Mode with `parentSolutionId` attached and live score delta indicator).
4. Wire `CG_CopyToClipboard` for spoiler-free Solution DNA cards (showing Remix attribution when remixed).

## Architectural Constraints
- Spoiler gate MUST be enforced server-side (never client-only).
- Players cannot farm Mentor Sparks by remixing their own solutions.
- Solution archive per day bounded to 200 entries + user's own.

## Testing Requirements
- Backend tests (`src/server/__tests__/remix.test.ts`): `403 SPOILER_LOCKED` before solve, unlock switches mode to `remixed`, valid fork preserves `rootSolutionId`/`depth`/`scoreDelta`, self-remix awards 0 Mentor Sparks, dual leaderboards stay strictly separated.
- Unity PlayMode test for Gallery Veil → Unlock → Replay → Remix flow.
- `npm run test:types`, `npx eslint "src/**/*.{ts,tsx}"`, `npm run test:unit`.

## Acceptance Criteria
- Full spoiler-safe inspect, replay, fork, attribution, and dual-leaderboard loop works end-to-end.

## Expected Deliverables
- `src/server/services/solutionService.ts`, gallery/solution routes
- Unity Gallery, Replay, and Remix UI/application flows
- Tests + `docs/PHASE_12_COMPLETION_REPORT.md`

## Completion Report
Report security/spoiler test results, PlayMode results, and Phase 16 readiness verdict.
