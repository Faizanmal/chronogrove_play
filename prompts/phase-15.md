# CHRONOGROVE — Phase 15 Prompt: Community Expeditions & Weekly Bosses

## Role
Act as a live-ops systems designer, Devvit backend engineer, and Unity performance engineer.

## Objective
Implement **Weekly Environmental Boss Crises** (multi-islet `R=4–5`, 10–12 tick Sunday centerpiece challenges) and **Community Expeditions** (collective subreddit milestone bars scaling seamlessly from 1 to 10,000+ active players).

## Required Prior Documentation
- `AGENTS.md`
- `docs/GAME_DESIGN_DOCUMENT.md` (Section 9, 11, 16 Example 3)
- `docs/DEVVIT_ARCHITECTURE.md`
- `docs/SIMULATION_ENGINE_SPEC.md`
- `docs/PHASE_13_COMPLETION_REPORT.md` & `docs/PHASE_14_COMPLETION_REPORT.md`

## Scope
- `devvit.json` second cron task (`weekly-boss-rollover` at `0 0 * * 0`).
- `src/server/services/expeditionService.ts` + 4 verified multi-islet Weekly Boss puzzles (starting with *The Split Meridian*).
- Unity Expedition Progress HUD banner & Boss crisis intro styling.

## Implementation Steps
1. Register `weekly-boss-rollover` (`0 0 * * 0` → `/internal/scheduler/weekly-boss`) in `devvit.json` and `src/server/routes/scheduler.ts` (using 2 of 10 allowed Devvit recurring tasks).
2. Author and mathematically verify 4 multi-islet Weekly Boss puzzles (`R=4–5`, 10–12 ticks, 3+ coupled systems) in `src/shared/puzzles/weeklyBossPack.ts`.
3. Implement `src/server/services/expeditionService.ts`:
   - Tracks weekly collective goals (e.g., *Restore 500 Forest Tiles*, *Accumulate 10,000 Ecological Harmony Points*) in `cg:v1:expedition:{weekKey}`.
   - Dynamic target scaling: `target = max(singlePlayerTarget, rollingActiveUsers * perUserTarget)` so a 1-player subreddit can still complete the expedition through dedicated play/remixes!
   - Awards bonus World Health, Era XP, and exclusive Expedition Companion/Badge on completion.
4. Build Unity `ExpeditionBannerWidget` inside the World Map & Results screens showing live collective contribution and milestones.
5. Profile `R=5` (91-tile, 12-tick) Weekly Boss performance in Unity WebGL (`< 3 ms` sim, `>= 30 FPS` mobile).

## Architectural Constraints
- Total recurring cron tasks in `devvit.json` MUST remain `<= 10` (currently 2).
- Never deadlock expeditions in small subreddits (`activeUsers == 1`).

## Testing Requirements
- Backend tests (`src/server/__tests__/expedition.test.ts`): single-player completion, multi-player scaling, Sunday rollover idempotency, and all 4 Boss puzzles passing solvability/diversity checks.
- Unity performance & PlayMode smoke test on `R=5` Boss board.
- `npm run test:types`, `npx eslint "src/**/*.{ts,tsx}"`, `npm run test:unit`.

## Acceptance Criteria
- Weekly Boss crises launch cleanly on Sundays, run within performance budgets, and feed collective Expedition milestones reliably.

## Expected Deliverables
- `src/server/services/expeditionService.ts`, `src/shared/puzzles/weeklyBossPack.ts`, updated `devvit.json` & `scheduler.ts`
- Unity `ExpeditionBannerWidget`
- Tests + `docs/PHASE_15_COMPLETION_REPORT.md`

## Completion Report
Report `R=5` benchmark timings, single-player expedition test output, and Phase 18 readiness verdict.
