# CHRONOGROVE — Phase 10 Prompt: Daily Challenge Lifecycle & Scheduler

## Role
Act as a distributed systems and Devvit platform specialist focused on reliable scheduling, idempotent state transitions, and daily retention loops.

## Objective
Implement the complete automated Daily Challenge Lifecycle: `00:00 UTC` Devvit Scheduler rollover, dual-trigger lazy self-healing fallback, automated Daily Custom Post creation, streak/XP calculation, and moderator recovery menu actions.

## Required Prior Documentation
- `AGENTS.md`
- `docs/DEVVIT_ARCHITECTURE.md`
- `docs/PUZZLE_GENERATION_SPEC.md`
- `docs/SECURITY_AND_RELIABILITY.md`
- `docs/PHASE_09_COMPLETION_REPORT.md`

## Scope
- `devvit.json` scheduler registration (`daily-rollover` at `0 0 * * *`).
- `src/server/routes/scheduler.ts`, `src/server/services/dailyService.ts`, moderator menu items in `src/server/routes/menu.ts`, and `onAppInstall` initialization.

## Implementation Steps
1. Update `devvit.json` to register:
   - `scheduler.tasks["daily-rollover"]`: `{ "endpoint": "/internal/scheduler/daily-rollover", "cron": "0 0 * * *" }`
   - Moderator menu items: *"Create Today's Chronogrove Post"* and *"Force Daily Rollover (Recovery)"*.
2. Implement `src/server/services/dailyService.ts`:
   - `getUtcDayKey(date)` (`YYYY-MM-DD`).
   - `ensureDailyChallenge(dayKey)`: acquires short `30s` Redis `SET ... NX` lock (`cg:v1:rollover:lock:{dayKey}`), checks if `cg:v1:daily:{dayKey}` exists, selects next puzzle from `season01Pack` / `fallbackPack` matching day-of-week difficulty & `WorldState` modifiers, verifies bundled `referenceActions[0]` deterministically (`< 15 ms`), falls back automatically if invalid, writes `cg:v1:daily:{dayKey}` and `cg:v1:daily:index`.
3. Implement `src/server/routes/scheduler.ts` invoking `ensureDailyChallenge(todayUtc)` and submitting the subreddit's Daily Custom Post (guarded by `postCreated` flag so retries never create duplicate posts).
4. Implement daily streak & Worldkeeper XP updates in `userService.ts` (consecutive UTC days increment streak; missed days reset to 1; same-day re-solves never double-increment).
5. Update `src/server/routes/triggers.ts` (`onAppInstall`) to initialize `WorldState` and Day 1 challenge cleanly.

## Architectural Constraints
- All `/internal/*` endpoints MUST match `devvit.json` exactly.
- Rollover MUST be 100% idempotent under concurrent calls or scheduler retries.
- Must work seamlessly for a subreddit with `1` active player.

## Testing Requirements
- Unit & concurrency tests (`src/server/__tests__/rollover.test.ts`): 5 simultaneous `ensureDailyChallenge` calls create exactly 1 record and 1 post; missed-cron lazy recovery on `GET /api/v1/daily/today`; broken-modifier fallback verification; streak boundary tests (same-day, next-day, skipped-day).
- `npm run test:types`, `npx eslint "src/**/*.{ts,tsx}"`, `npm run test:unit`.

## Acceptance Criteria
- Automated and lazy rollovers converge deterministically with zero duplicate posts or corrupted daily records.

## Expected Deliverables
- Updated `devvit.json`, `src/server/routes/scheduler.ts`, `src/server/services/dailyService.ts`, updated `menu.ts` & `triggers.ts`
- Rollover test suite + `docs/PHASE_10_COMPLETION_REPORT.md`

## Completion Report
Report test outputs, `devvit.json` schema validation, idempotency verification, and Phase 11/12 readiness verdict.
