# CHRONOGROVE — Devvit Backend Architecture

**Document Status:** Phase 02A Corrected Baseline Specification (Verified against `@devvit/redis` SDK in `node_modules`)  
**Platform:** Reddit Devvit Web (`@devvit/web` `0.15.6`, Hono `4.13.17`, Node.js `>= 24.0.0`)  
**Persistence:** Devvit Redis (strictly siloed per subreddit installation)  
**Entrypoint:** `src/server/index.ts` → compiled to `dist/server/index.cjs`

---

## 1. Verified Platform & `@devvit/redis` SDK Capabilities

Directly verified against `node_modules/@devvit/redis/types/redis.d.ts`:
- **Supported Redis Primitives:**
  - Strings: `get`, `set(key, val, { nx?, xx?, expiration? })`, `mGet`, `mSet`, `incrBy`, `del`, `expire`.
  - Hashes: `hGet`, `hSet`, `hSetNX`, `hIncrBy`, `hGetAll`, `hDel`, `hScan`.
  - Sorted Sets: `zAdd`, `zRange`, `zScore`, `zRank`, `zCard`, `zRem`, `zRemRangeByRank`, `zScan`.
  - Optimistic Transactions: `watch(...keys)` → `multi()` → queued commands → `exec()` / `discard()`.
- **NOT Supported in `@devvit/redis`:**
  - Global key scans (`KEYS`), Redis `LIST` commands (`lPush`, `rPush`, `lRange`, `lTrim`), Lua scripts (`EVAL`).
  - Therefore, ALL ordered logs (including `World Chronicle`) MUST use **Sorted Sets** (`zAdd` + `zRemRangeByRank`), NEVER Lists.
- **Platform Quotas:**
  - HTTP request timeout: `30s`; Request payload: `4 MB`; Response payload: `10 MB`.
  - Scheduler: max `10` recurring cron tasks per installation (`/internal/.+`).
  - Realtime: `realtime: true` in `devvit.json`, `1 MB` max message, `100 msg/s`.
  - Redis storage: conservatively budget `< 100 MB` per subreddit installation.

---

## 2. Server Directory Layout (`src/server/`)

```
src/server/
├── index.ts                  # Hono app mounting /api, /api/v1, /internal
├── core/
│   ├── auth.ts               # Server-derived Reddit identity & moderator checks
│   ├── rateLimit.ts          # Per-user Redis fixed-window rate limiter
│   └── idempotency.ts        # Request correlation & idempotency cache
├── services/
│   ├── dailyService.ts       # Durable checkpointed daily rollover & fallback packs
│   ├── verifyService.ts      # Authoritative TypeScript simulation replay & scoring
│   ├── solutionService.ts    # Solution storage, spoiler gating, Remix genealogy
│   ├── leaderboardService.ts # Independent & Remixed ZSets with deterministic tie-break
│   ├── councilService.ts     # Optimistic-TX / recoverable World Council voting
│   ├── worldService.ts       # Subreddit WorldState, Era progression, Chronicle ZSet
│   ├── discoveryService.ts   # Player stats, streaks, companions, discoveries
│   ├── expeditionService.ts  # Community expeditions & weekly boss progress
│   ├── forgeService.ts       # Puzzle Forge user-created challenges + moderation
│   └── realtimeService.ts    # Optional Devvit Realtime broadcast helper
└── routes/
    ├── api.ts                # Legacy sample endpoints (preserved until vertical slice cutover)
    ├── v1/                   # Chronogrove versioned API routes (/api/v1/*)
    ├── scheduler.ts          # /internal/scheduler/daily-rollover & weekly-boss
    ├── menu.ts               # Moderator actions
    ├── forms.ts              # Moderator / Forge forms
    └── triggers.ts           # onAppInstall, onAppUpgrade
```

---

## 3. Redis Data Model (Zero-Scan, Bounded, Complete Player Indexing)

| Key Pattern | Redis Type | Contents & Bounds | TTL |
|---|---|---|---|
| `cg:v1:world:state` | String (JSON) | `WorldState` (`eraIndex`, `worldHealth`, `dayNumber`, `appliedTransitionIds[]` / `lastTransitionId`, `activeModifiers[]`) | Persistent |
| `cg:v1:world:chronicle` | **Sorted Set** | Score = `YYYYMMDD` int, Member = compact `ChronicleEntry` JSON; trimmed via `zRemRangeByRank(key, 0, -366)` to keep latest 365 days | Persistent |
| `cg:v1:rollover:checkpoint:{dayKey}` | Hash | Durable rollover state machine: `transitionId`, `status` (`pending\|council_resolved\|world_updated\|daily_created\|post_created\|complete`), `postId`, `updatedAt` | Persistent |
| `cg:v1:rollover:lease:{dayKey}` | String | Short advisory lease (`set(..., { nx: true, expiration })`, 25s) to reduce duplicate work (NOT relied upon for correctness!) | `25s` |
| `cg:v1:daily:{dayKey}` | String (JSON) | Authoritative `DailyChallengeRecord` (`puzzle`, `councilOptions`, `postId`, `transitionId`) | Persistent |
| `cg:v1:daily:index` | Sorted Set | Score = `YYYYMMDD`, Member = `dayKey` | Persistent |
| `cg:v1:lb:ind:{dayKey}` | Sorted Set | Member = `userId`, Score = `totalScore * 1_000_000 + (999_999 - clamp(secondsSinceDayStart, 0, 999_999))` (higher score wins; earlier UTC submission breaks ties deterministically; lexicographical `userId` final tie-break in Redis ZSet) | Persistent |
| `cg:v1:lb:rmx:{dayKey}` | Sorted Set | Member = `solutionId`, Score = `totalScore * 1_000_000 + (999_999 - clamp(secondsSinceDayStart, 0, 999_999))` | Persistent |
| `cg:v1:sol:data:{solutionId}` | String (JSON) | `StoredSolution` (`actions`, `scoreBreakdown`, `finalResultHash`, `authorId`, `authorName`, `parentSolutionId`, `rootSolutionId`, `depth`, `mode`, `dnaCode`, `childCount`) | Persistent |
| `cg:v1:sol:day:{dayKey}` | Sorted Set | Ranked index of public solutions (bounded to top 200 + pinned ancestor solutions referenced by any Remix so ancestry trees never dangle) | Persistent |
| `cg:v1:sol:user:{dayKey}:{userId}` | Hash | `indSolutionId`, `rmxSolutionId`, `galleryUnlocked`, `bestIndScore`, `bestRmxScore` | Persistent |
| `cg:v1:user:index:{userId}` | Sorted Set | **Complete Player Data Index:** every `dayKey` (`YYYYMMDD`) and `solutionId` / `forgeId` touched by `userId` so `DELETE /api/v1/user/me` can deterministically scrub 100% of user records without `KEYS`! | Persistent |
| `cg:v1:user:profile:{userId}` | Hash | `username`, `streak`, `bestStreak`, `lastSolvedDay`, `xp`, `mentorSparks`, `discoveriesJson`, `companionsJson` | Persistent |
| `cg:v1:council:votes:{dayKey}` | Hash | `userId` → `optionId` (authoritative source of truth for votes) | Persistent |
| `cg:v1:council:tally:{dayKey}` | Hash | `optionId` → integer count (cached aggregate; reconstructible from `council:votes:{dayKey}` if interrupted) | Persistent |
| `cg:v1:council:resolved:{dayKey}` | String (JSON) | Immutable winning directive once resolved | Persistent |
| `cg:v1:rl:{userId}:{bucket}` | String (Int) | Rate-limit counter | `60s` |
| `cg:v1:idem:{userId}:{reqId}` | String (JSON) | Cached idempotent response | `300s` |

---

## 4. Durable Rollover, Concurrency & Failure Recovery

### Why Advisory Leases Are NOT Enough
A temporary `SET ... NX` lease with TTL **cannot** guarantee exactly-once processing if a serverless worker stalls past the lease TTL or crashes mid-step. Therefore, Chronogrove uses a **durable checkpointed state machine** (`cg:v1:rollover:checkpoint:{dayKey}`) keyed by a deterministic `transitionId = "rollover:" + dayKey`:

1. **Advisory Lease:** Acquire `cg:v1:rollover:lease:{dayKey}` (25s) solely to avoid redundant concurrent work.
2. **Step 1 — Resolve Council (`council_resolved`):** Read `cg:v1:council:resolved:{yesterday}`. If absent, compute tally from `cg:v1:council:votes:{yesterday}` (deterministic tie-break: lowest `optionIndex`), write `council:resolved:{yesterday}` via `set(..., { nx: true })`, and update checkpoint.
3. **Step 2 — Update WorldState (`world_updated`):** Use `redis.watch('cg:v1:world:state')` optimistic transaction: if `worldState.lastTransitionId === transitionId`, skip (already applied!); otherwise apply winning directive, append `ChronicleEntry` to `cg:v1:world:chronicle` (`zAdd` + trim to 365), and commit via `multi/exec` (retry up to 3 times on watch conflict).
4. **Step 3 — Create Daily Record (`daily_created`):** Write `cg:v1:daily:{dayKey}` via `set(..., { nx: true })` and `zAdd` to `cg:v1:daily:index`.
5. **Step 4 — Post-Creation Reconciliation (`post_created` → `complete`):** Check `checkpoint.postId`. Only if empty, call `reddit.submitCustomPost(...)`, immediately persist `postId` into `checkpoint` and `daily:{dayKey}`, and mark `status = complete`. If a crash occurred after `submitCustomPost` but before persisting `postId`, a moderator recovery action or deduplication check against recent subreddit posts reconciles the post ID without creating unbounded duplicates.

### Atomic / Recoverable Vote & Tally Persistence
- `castVote(dayKey, userId, optionId)` executes `const inserted = await redis.hSetNX(votesKey, userId, optionId)`.
- Only if `inserted === 1` does it increment `hIncrBy(tallyKey, optionId, 1)`.
- Because `cg:v1:council:votes:{dayKey}` is the authoritative source of truth, `resolveCouncil` can verify or recompute exact tallies directly from `hGetAll(votesKey)` if a partial failure ever occurs between `hSetNX` and `hIncrBy`.
- If `watch/multi/exec` is unavailable or returns conflict in a mocked environment, services fall back cleanly to idempotent `SET NX` / `HSETNX` convergence.

---

## 5. Realistic Storage Capacity & Retention

- **Per-Day Estimate:** Daily record (`8 KB`) + up to 200 solutions (`160 KB` @ ~800 B each) + leaderboards (`25 KB`) + votes (`15 KB`) + chronicle (`1 KB`) ≈ **`210 KB/day`** (`~76 MB/year`).
- **Retention & Pruning:**
  - Solutions per day pruned to top 200 by score + any ancestor solution referenced by a Remix (`childCount > 0`) so Remix genealogy never breaks.
  - Chronicle ZSet capped at 365 days via `zRemRangeByRank`.
  - Ephemeral rate-limit (`60s`), idempotency (`300s`), and lease (`25s`) keys auto-expire.
- **Complete Player Data Deletion (`DELETE /api/v1/user/me`):**
  - Reads `cg:v1:user:index:{userId}` to enumerate every `dayKey` and `solutionId` ever created by `userId`.
  - Removes `userId` from `cg:v1:lb:ind:{dayKey}`, deletes `cg:v1:sol:user:{dayKey}:{userId}`, anonymizes `authorName` to `"[deleted]"` and `authorId` to `""` on any retained solutions (preserving Remix genealogy integrity), deletes `cg:v1:user:profile:{userId}`, and deletes `cg:v1:user:index:{userId}`.
