# CHRONOGROVE — Phase 11 Prompt: Persistent World Evolution & Chronicle

## Role
Act as a full-stack game systems engineer (TypeScript backend + Unity C# UI/Presentation).

## Objective
Implement each subreddit's persistent evolving archipelago (`WorldState`), World Era progression, `World Chronicle` historical log, `/api/v1/world/history` & `/api/v1/daily/:dayKey` archive replay endpoints, and the Unity World Map & Chronicle interface.

## Required Prior Documentation
- `AGENTS.md`
- `docs/GAME_DESIGN_DOCUMENT.md` (Section 12 & 13)
- `docs/DEVVIT_ARCHITECTURE.md`
- `docs/UX_DESIGN_SPEC.md`
- `docs/PHASE_10_COMPLETION_REPORT.md`

## Scope
- `src/server/services/worldService.ts`, `/api/v1/world/history`, `/api/v1/daily/:dayKey`.
- Unity `WorldChroniclePanel` + Era visual badge/skybox hooks + "Replay Past Day" practice mode.

## Implementation Steps
1. Implement `src/server/services/worldService.ts`:
   - Manages `cg:v1:world:state` (`eraName`, `eraIndex`, `worldHealth 0..1000`, `dayNumber`, `totalSolves`, `activeModifiers[]`, `lastRolloverDay`).
   - Transitions World Eras deterministically at community milestones (e.g., *Age of Embers → Age of Springs → Age of Canopies → Age of Resonance*), scaling cleanly for 1+ active players.
   - Appends bounded `ChronicleEntry` records (capped at 365) to `cg:v1:world:chronicle` on each daily rollover.
2. Add `GET /api/v1/world/history` (paginated chronicle + current `WorldState`) and `GET /api/v1/daily/:dayKey` (archived puzzle for practice replay—practice replays do not overwrite daily streaks or historical leaderboards).
3. Update Unity `Chronogrove.UI` with a clean **World Map & Chronicle** modal showing:
   - Subreddit archipelago health bar, current Era badge, active World Modifiers.
   - Scrollable Chronicle timeline of past days, winning directives, solve counts, and **"Replay Past Day"** button.
4. Connect `WorldState.eraIndex` to subtle skybox/island ambient accents in `Chronogrove.Presentation`.

## Architectural Constraints
- Chronicle storage MUST remain bounded (<= 365 entries) to protect Redis storage budget.
- Every world milestone must remain achievable by a single active player over consecutive days.

## Testing Requirements
- Multi-day simulated evolution test (`src/server/__tests__/worldEvolution.test.ts`) verifying 10 simulated rollovers, Era transition, Chronicle cap, and archived day replay.
- Unity PlayMode test opening Chronicle and loading an archived day.
- `npm run test:types`, `npx eslint "src/**/*.{ts,tsx}"`, `npm run test:unit`.

## Acceptance Criteria
- Subreddit world persists and visibly evolves across days; players can browse history and replay past crises cleanly.

## Expected Deliverables
- `src/server/services/worldService.ts`, `/api/v1/world/history`, `/api/v1/daily/:dayKey`
- Unity `WorldChroniclePanel` + Era presentation hooks
- Tests + `docs/PHASE_11_COMPLETION_REPORT.md`

## Completion Report
Summarize backend & Unity deliverables, test outputs, and Phase 13/14 readiness verdict.
