# CHRONOGROVE — Phase 13 Prompt: World Council & Branching Futures

## Role
Act as a community systems engineer and Devvit Realtime / Redis concurrency specialist.

## Objective
Implement the **World Council** voting system (`councilService.ts`, `POST /api/v1/council/vote`, optional Devvit Realtime live tally updates, rollover directive resolution mutating tomorrow's `WorldState` and puzzle modifiers, and Unity World Council UI).

## Required Prior Documentation
- `AGENTS.md`
- `docs/GAME_DESIGN_DOCUMENT.md` (Section 12)
- `docs/DEVVIT_ARCHITECTURE.md`
- `docs/BRIDGE_PROTOCOL.md`
- `docs/UX_DESIGN_SPEC.md`
- `docs/PHASE_11_COMPLETION_REPORT.md`

## Scope
- Atomic 1-vote-per-solved-user backend (`HSETNX` + `HINCRBY`), tie-breaking & 0-vote fallback, rollover integration into `worldService` + `dailyService`, optional Devvit Realtime channel (`cg_world_{dayKey}`), and Unity `WorldCouncilModal`.

## Implementation Steps
1. Implement `src/server/services/councilService.ts`:
   - `castVote(dayKey, userId, optionId)`: verifies user solved `dayKey` (`cg:v1:sol:user:{dayKey}:{userId}`), validates `optionId` against `daily:{dayKey}.councilOptions`, atomically writes `cg:v1:council:votes:{dayKey}` (`HSETNX` — returns `409 ALREADY_VOTED` on duplicate), increments `cg:v1:council:tally:{dayKey}`, returns live tallies.
   - `resolveCouncil(dayKey)`: idempotent lock on `cg:v1:council:resolved:{dayKey}`; picks highest tally (deterministic tie-break by option order; default option 0 if 0 votes); returns winning `WorldModifier`.
2. Wire `resolveCouncil(yesterdayKey)` into `dailyService.ensureDailyChallenge(todayKey)` so the winning directive deterministically modifies today's `WorldState` and puzzle parameters (verified via `referenceActions`).
3. Enable `realtime: true` in `devvit.json` and add `src/server/services/realtimeService.ts` + `src/client/bridgeHost.ts` subscription forwarding `council_tally` events to Unity via `SendMessage` (with graceful silent fallback if Realtime is unavailable).
4. Build Unity `WorldCouncilModal` showing 2–3 illustrated Directive Cards with explicit tomorrow-modifier previews, 1-tap vote, animated percentage bars, and `00:00 UTC` countdown.

## Architectural Constraints
- Strict 1 vote per authenticated solved user; works cleanly when only 1 player votes.
- Realtime payload `< 1 KB` (well under 1 MB limit) and throttled so bursts never approach 100 msg/s.

## Testing Requirements
- Backend tests (`src/server/__tests__/council.test.ts`): unsolved user rejected (`403`), duplicate vote rejected (`409`), 1-player vote wins cleanly, 0-vote default fallback, rollover applies winning modifier exactly once.
- `npm run test:types`, `npx eslint "src/**/*.{ts,tsx}"`, `npm run test:unit`.

## Acceptance Criteria
- Solving a daily crisis unlocks World Council voting; rollover deterministically applies the community's winning choice to the next day's world.

## Expected Deliverables
- `src/server/services/councilService.ts`, `realtimeService.ts`, updated `devvit.json`, `dailyService.ts`, `bridgeHost.ts`
- Unity `WorldCouncilModal`
- Tests + `docs/PHASE_13_COMPLETION_REPORT.md`

## Completion Report
Report concurrency/vote test results, Realtime fallback verification, and Phase 15 readiness verdict.
