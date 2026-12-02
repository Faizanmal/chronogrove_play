# CHRONOGROVE — Phase 09 Prompt: Authoritative Devvit Backend & Persistence

## Role
Act as a senior backend/distributed systems engineer specializing in Reddit Devvit Web (Hono, TypeScript, Redis) and anti-cheat server verification.

## Objective
Implement Chronogrove's authoritative `/api/v1/*` Hono backend, server-derived Reddit identity, deterministic TypeScript replay verification, Redis persistence layer, dual leaderboards, rate limiting, idempotency guards, and Unity `HttpDevvitTransport` integration.

## Required Prior Documentation
- `AGENTS.md`
- `docs/DEVVIT_ARCHITECTURE.md`
- `docs/BRIDGE_PROTOCOL.md`
- `docs/DETERMINISM_AND_REPLAY_SPEC.md`
- `docs/SECURITY_AND_RELIABILITY.md`
- `docs/PHASE_03_COMPLETION_REPORT.md` & `docs/PHASE_08_COMPLETION_REPORT.md`

## Scope
- Server core middleware (`auth.ts`, `rateLimit.ts`, `idempotency.ts`, global error handler).
- Versioned routes `/api/v1/bootstrap`, `/api/v1/splash-summary`, `/api/v1/daily/today`, `/api/v1/solutions/submit`, `/api/v1/results/:dayKey`, `/api/v1/user/me` (`DELETE`).
- Unity `HttpDevvitTransport.cs` replacing mock mode in WebGL builds.

## Implementation Steps
1. Define all shared `v1` request/response DTOs in `src/shared/apiV1.ts` (strictly `JsonUtility`-compatible flat objects/arrays, zero TypeScript casts).
2. Implement `src/server/core/`:
   - `auth.ts`: reads `context.userId`, `context.subredditName`, `context.postId`, `reddit.getCurrentUsername()`, snoovatar URL, and moderator status.
   - `rateLimit.ts`: fixed-window Redis limiter (`cg:v1:rl:{userId}:{bucket}`, `60s` TTL).
   - `idempotency.ts`: `X-CG-Request-Id` guard (`cg:v1:idem:{userId}:{reqId}`, `300s` TTL).
3. Implement `src/server/services/verifyService.ts` running `src/shared/simulation/` on submitted `actions[]`, rejecting invalid/non-winning submissions, logging any `clientStateHash` divergence, and generating spoiler-free `dnaShareText`.
4. Implement `src/server/services/leaderboardService.ts` and `userService.ts` (Redis Sorted Sets `cg:v1:lb:ind:{dayKey}` & `cg:v1:lb:rmx:{dayKey}`, profile hash `cg:v1:user:profile:{userId}`, and `DELETE /api/v1/user/me` data deletion).
5. Mount `/api/v1` routes in `src/server/index.ts` alongside a global Hono `onError` handler returning structured `ApiError` envelopes.
6. Implement `HttpDevvitTransport.cs` in `unity/Assets/Chronogrove/Bridge/` with `X-CG-Request-Id`, timeouts (`10s` GET / `15s` POST), exponential backoff retries, and wire `src/client/splash.ts` to `GET /api/v1/splash-summary`.

## Architectural Constraints
- NEVER trust client-supplied `username`, `userId`, `score`, or `victory`.
- NEVER use Redis `KEYS` or global scans; all keys must follow `cg:v1:*` schema in `docs/DEVVIT_ARCHITECTURE.md`.
- Keep total verification request latency `< 50 ms` (`< 15 ms` sim).

## Testing Requirements
- Comprehensive Node tests (`src/server/__tests__/v1Api.test.ts`) using an in-memory Redis/Devvit mock covering: valid submit, forged score ignored, invalid actions rejected (`400`), duplicate `X-CG-Request-Id` idempotency, rate limit (`429`), guest read-only vs auth required (`401`), and `DELETE /api/v1/user/me`.
- `npm run test:types`, `npx eslint "src/**/*.{ts,tsx}"`, `npm run test:unit`, `npm run build`.

## Acceptance Criteria
- Authoritative backend passes 100% of security, verification, and Redis tests; Unity WebGL connects cleanly to `/api/v1/*` with matching `stateHash`.

## Expected Deliverables
- `src/shared/apiV1.ts`, `src/server/core/*`, `src/server/services/*`, `src/server/routes/v1/*`
- `unity/Assets/Chronogrove/Bridge/HttpDevvitTransport.cs`
- Server test suite + `docs/PHASE_09_COMPLETION_REPORT.md`

## Completion Report
Report all test results, measured verification latency, Redis key audit, and Phase 10 readiness verdict.
