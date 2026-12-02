# CHRONOGROVE — Security, Anti-Cheat & Production Reliability Specification

**Document Status:** Phase 01 Baseline Specification  
**Threat Model Scope:** Unity WebGL client (untrusted), Browser JS host (untrusted), Devvit Serverless Backend (trusted), Devvit Redis (trusted, subreddit-siloed).

---

## 1. Security Threat Matrix & Mitigations

| Threat Vector | Concrete Attack Scenario | Authoritative Mitigation |
|---|---|---|
| **Score Manipulation** | Attacker intercepts `POST /api/v1/solutions/submit` and injects `"score": 10000`. | Endpoint does NOT accept a score field. Server replays `actions[]` deterministically through `src/shared/simulation/` and computes score & victory authoritatively. |
| **Identity Spoofing** | Attacker sends another user's `username` in JSON body (as seen in the starter sample's `/api/level-completed`). | Server ignores any client-supplied username/userId and reads `context.userId` + `reddit.getCurrentUsername()` exclusively. |
| **Invalid Action Sequences** | Out-of-bounds `tileIndex`, placing on immutable features, exceeding `maxAP`, or spamming 50,000 actions for DoS. | Strict schema validator enforces `actions.length <= 64`, integer bounds, tool stock caps, and AP budget before simulation runs. |
| **Replay Tampering / Remix Spoofing** | Attacker copies a top solution and submits it as `independent` after viewing it, or fakes `parentSolutionId`. | Server tracks `cg:v1:sol:user:{dayKey}:{userId}` field `galleryUnlocked`. Any call to `GET /api/v1/solutions/*` before an independent solve requires `POST /api/v1/gallery/unlock`, permanently locking that user's `dayKey` to `remixed` mode. `parentSolutionId` is verified to exist for `dayKey`. |
| **Request Replay Attacks / Double-Submit** | Network retry or scripted replay submits the same `POST` 20 times to inflate streak/XP or vote count. | Mandatory `X-CG-Request-Id` checked against `cg:v1:idem:{userId}:{reqId}` (`300s` TTL). Streaks check `lastSolvedDay != dayKey`. Votes use `HSETNX` on `cg:v1:council:votes:{dayKey}` (atomic 1 vote per `userId`). |
| **Unauthorized Admin / Mod Access** | Regular user posts to `/internal/scheduler/*` or moderator endpoints. | `/internal/*` endpoints are only callable by Devvit platform triggers/schedulers/menus (configured with `forUserType: "moderator"` in `devvit.json`). Any mod API route additionally verifies moderator permissions via Reddit API. |
| **Cross-Subreddit Data Leakage** | Subreddit A reads or mutates Subreddit B's archipelago or leaderboard. | Devvit Redis is natively siloed per subreddit installation; every response also validates `context.subredditName` and `context.postId`. |
| **Rate Limiting & Resource Exhaustion** | Scripted flood of `submit` calls attempting to saturate serverless CPU/Redis. | Per-user fixed-window Redis rate limiter (`cg:v1:rl:{userId}:{bucket}`, `60s` TTL): `15/min` submit, `10/min` vote, `60/min` read, `3/day` Forge create. Returns `429 RATE_LIMITED`. |
| **UGC Moderation (Puzzle Forge)** | Malicious user submits offensive puzzle title/description or impossible troll puzzle. | Titles/descriptions restricted to `<= 80` / `<= 240` chars, stripped of HTML/control chars, checked against profanity/blocklist; solvability mathematically verified via author's winning replay; moderators have 1-click Hide/Remove controls. |
| **Privacy & Data Deletion** | User requests deletion of personal data or deletes Reddit account. | `DELETE /api/v1/user/me` purges `cg:v1:user:profile:{userId}`, removes `userId` from leaderboards, and anonymizes solution attribution to `[deleted]`. Zero PII beyond Reddit username/userId is ever stored. |

---

## 2. Production Reliability & Failure Recovery

### 2.1 Scheduler Failure & Missed Rollovers
- **Problem:** Devvit cron (`0 0 * * *`) may experience transient delay or miss a tick during platform maintenance.
- **Solution:** Dual-trigger idempotent rollover. `dailyService.getOrCreateToday()` checks if `cg:v1:daily:{todayUtc}` exists; if missing, it acquires a `30s` Redis `SET ... NX` lock (`cg:v1:rollover:lock:{todayUtc}`) and executes the exact same rollover routine cleanly on demand.

### 2.2 Partial World-State Updates
- **Problem:** Serverless process crash mid-rollover between resolving council vote and writing `WorldState`.
- **Solution:** Compute the entire next `WorldState`, `ChronicleEntry`, and `DailyChallengeRecord` in memory first; write `daily:{todayUtc}` and `world:state` atomically or with idempotent version checks (`worldState.lastRolloverDay === todayUtc`) so any retry converges cleanly to the identical state without double-applying modifiers.

### 2.3 Malformed Bridge Messages & Runtime Errors
- **Client (`src/client/script.ts` + Unity):** Wrap all `JsonUtility.FromJson` and `SendMessage` handlers in defensive `try/catch` blocks; never crash the WebGL runtime on unexpected fields.
- **Server (`src/server/`):** Global Hono `app.onError(...)` catches unhandled exceptions, logs structured error context with `requestId` (never leaking stack traces to clients), and returns a clean `500 ApiError`.

### 2.4 Asset Loading Failures & Unsupported Devices
- **WebGL 2.0 Capability Check (`src/client/script.ts`):** Before downloading the `.wasm.unityweb` bundle, check `canvas.getContext('webgl2')`. If unavailable (or on severely constrained legacy browsers), render a crisp HTML fallback card explaining device/browser requirements instead of a broken black screen.
- **WASM Download Failure:** Provide a clear **"Retry Loading Island"** button with progress indicator and cache-busting query guard if network drops mid-fetch.
