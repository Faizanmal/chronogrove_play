# CHRONOGROVE — Unity–Devvit Bridge Protocol Specification

**Document Status:** Phase 01 Baseline Specification  
**Protocol Version:** `v1` (`/api/v1/*`)  
**Existing Sample Compatibility:** Preserves `/api/init` and `/api/level-completed` in `src/server/routes/api.ts` and `unity/Assets/Scripts/DevvitBridge.cs` until vertical slice cutover.

---

## 1. Transport Architecture

Audit of `src/client/script.ts` and `unity/Assets/Scripts/DevvitBridge.cs` confirms that Unity WebGL inside a Devvit Web custom post communicates with the Devvit Hono backend via **same-origin HTTP (`UnityWebRequest`)** to `/api/*`, automatically carrying Reddit's authenticated session context to the serverless backend.

Chronogrove retains this battle-tested HTTP transport as its **primary request/response channel**, and adds a thin **JS Host Bridge** (`src/client/bridgeHost.ts`) ONLY for browser-native / `@devvit/web/client` capabilities that Unity WebGL cannot invoke directly:
1. `showToast(message)` (replaces `window.alert`)
2. `navigateTo(url)` (replaces `window.location`)
3. Clipboard copy (`navigator.clipboard.writeText`) for **Solution DNA** sharing + toast confirmation
4. Optional Devvit Realtime channel subscription (`connectRealtime`) forwarding push events to Unity via `unityInstance.SendMessage(...)`.

```
┌─────────────────────────────────┐      UnityWebRequest (JSON HTTP)      ┌──────────────────────────────┐
│  Unity WebGL (C#)               │ ◄───────────────────────────────────► │  Devvit Hono Server (TS)     │
│  Chronogrove.Bridge             │         /api/v1/* (same-origin)       │  src/server/routes/v1/*      │
└───────────────┬─────────────────┘                                       └──────────────┬───────────────┘
                │ jslib / SendMessage (UI helpers & Realtime push)                       │
┌───────────────▼─────────────────┐                                       ┌──────────────▼───────────────┐
│  src/client/script.ts           │ ◄────── @devvit/web/client ──────────►│  Devvit Redis + Reddit API   │
│  (splash.ts / bridgeHost.ts)    │         showToast, navigateTo, RT     │  (Subreddit-siloed state)    │
└─────────────────────────────────┘                                       └──────────────────────────────┘
```

---

## 2. Standard Request Envelope, Headers & Error Contract

### Request Headers (Sent by `HttpDevvitTransport.cs`)
- `Content-Type: application/json`
- `X-CG-Protocol: 1`
- `X-CG-Request-Id: <uuid-v4>` (used for log correlation and server-side idempotency on `POST` mutations)
- `X-CG-Client-Version: <Application.version>`

### Standard Response Envelope (`ApiEnvelope<T>`)

Every `/api/v1/*` endpoint returns:

```ts
type ApiSuccess<T> = {
  ok: true;
  protocolVersion: 1;
  requestId: string;
  serverTimeUtc: string; // ISO-8601
  data: T;
};

type ApiError = {
  ok: false;
  protocolVersion: 1;
  requestId: string;
  error: {
    code:
      | 'UNAUTHORIZED'
      | 'FORBIDDEN'
      | 'BAD_REQUEST'
      | 'VALIDATION_FAILED'
      | 'RULES_VERSION_MISMATCH'
      | 'SIMULATION_NOT_VICTORY'
      | 'SPOILER_LOCKED'
      | 'ALREADY_VOTED'
      | 'RATE_LIMITED'
      | 'NOT_FOUND'
      | 'CONFLICT'
      | 'INTERNAL_ERROR';
    message: string;
    retryable: boolean;
    details?: Record<string, unknown>;
  };
};
```

> **Unity `JsonUtility` Compatibility Rule:** Unity's built-in `JsonUtility` does not support polymorphic unions or arbitrary `Dictionary<string, T>` directly. All `/api/v1/*` DTOs MUST use flat, strongly typed objects and explicit arrays (`KeyValueEntry[]` instead of dynamic maps) so both `JsonUtility` and TypeScript serialize cleanly with zero external C# JSON library bloat.

---

## 3. Versioned API Endpoints (`/api/v1/*`)

| Method & Path | Purpose | Idempotent | Auth |
|---|---|---|---|
| `GET /api/v1/bootstrap` | Initialize game: user context (`username`, `snoovatarUrl`, `isMod`), `WorldState`, player profile/streak, today's `DailyChallengeSummary`, and whether player already solved/unlocked gallery. | Yes | Optional (guest read-only allowed) |
| `GET /api/v1/daily/today` | Fetch full `PuzzleDefinition`, crisis schedule, `councilOptions`, and player's saved progress for today (`dayKey`). | Yes | Optional |
| `GET /api/v1/daily/:dayKey` | Fetch archived daily puzzle for replay/practice from World Chronicle. | Yes | Optional |
| `POST /api/v1/solutions/submit` | Submit `{ dayKey, puzzleId, rulesVersion, actions[], mode: "independent"\|"remixed", parentSolutionId?, clientStateHash? }`. Server replays, verifies victory, scores, stores solution, updates leaderboards/streak/discoveries, and returns authoritative `SubmissionResult` + `dnaShareText`. | Yes (`X-CG-Request-Id`) | Required |
| `GET /api/v1/results/:dayKey` | Fetch player's verified results, Independent & Remixed top leaderboards, personal rank, and community stats. | Yes | Optional |
| `POST /api/v1/gallery/unlock` | Explicitly unlock the Solution Gallery before solving (switches player's eligible mode for `dayKey` to `remixed` to protect Independent leaderboard integrity). | Yes | Required |
| `GET /api/v1/solutions/:dayKey` | Fetch paginated community solutions (`sort=score\|recent\|remixes`). Returns `403 SPOILER_LOCKED` unless player solved `dayKey` or called `/gallery/unlock`. | Yes | Required |
| `GET /api/v1/solutions/detail/:solutionId` | Fetch full `actions[]` and genealogy tree (`parent`, `root`, `childCount`) for Replay or Remix. | Yes | Required (spoiler-checked) |
| `POST /api/v1/council/vote` | Cast 1 World Council vote `{ dayKey, optionId }`. Requires player to have solved `dayKey`. Returns updated tallies. | Yes | Required |
| `GET /api/v1/world/history` | Fetch subreddit `WorldState`, active modifiers, and paginated `ChronicleEntry[]`. | Yes | Optional |
| `POST /api/v1/share/comment` | *(Optional, user-triggered)* Formats spoiler-free Solution DNA text (returned for clipboard copy; optional server-assisted comment posting if user opts in and permissions allow). | Yes | Required |
| `GET /api/v1/forge/list` | List verified community-authored Puzzle Forge challenges. | Yes | Optional |
| `POST /api/v1/forge/create` | Submit custom puzzle + author's winning `actions[]`; server verifies solvability deterministically before publishing. | Yes | Required |
| `DELETE /api/v1/user/me` | Delete user profile and anonymize personal data. | Yes | Required |

---

## 4. Timeouts, Retries & Resilience

- **Client Timeouts (`HttpDevvitTransport`):**
  - `GET` requests: `10s` timeout, up to `2` retries with exponential backoff (`500 ms`, `1500 ms`) on network error or HTTP `502/503/504/429`.
  - `POST` mutations: `15s` timeout, up to `2` retries **preserving the exact same `X-CG-Request-Id`** so the server's idempotency cache returns the original result without double-writing.
- **Offline / Degraded Behavior:**
  - If `/api/v1/bootstrap` fails (e.g., transient Reddit outage), Unity displays a clean retry banner and offers an offline **"Practice Island"** using the bundled FTUE puzzle so the canvas never hangs on a blank screen.
- **Splash Screen Fast Path (`src/client/splash.ts`):**
  - Inline view fetches lightweight `GET /api/v1/splash-summary` (`< 1 KB` JSON: today's crisis title, solve count, world health %, player streak) so the Reddit feed card loads in `< 300 ms` without loading Unity WASM until the user clicks **Enter the Grove** (`requestExpandedMode(e, 'game')`).

---

## 5. JS Host Bridge Contract (`UnityWebGLBridge.jslib` + `src/client/bridgeHost.ts`)

### Unity → JS Calls (via `.jslib`)
- `CG_CopyToClipboard(textPtr)` → uses `navigator.clipboard.writeText(text)` and calls `showToast("Solution DNA copied!")` via `@devvit/web/client`.
- `CG_ShowToast(msgPtr)` → calls `showToast(msg)`.
- `CG_NavigateTo(urlPtr)` → calls `navigateTo(url)` (strictly honoring `AGENTS.md` rule against `window.location`).
- `CG_NotifyUnityReady()` → signals `src/client/script.ts` that Unity is mounted and ready to receive Realtime events or viewport resize notifications.

### JS → Unity Calls (via `unityInstance.SendMessage`)
- Target GameObject: `ChronogroveBridgeHost`
- `OnRealtimePayload(jsonString)` — delivers `{ type: "solve_count" | "council_tally", payload: ... }`.
- `OnViewportChanged(jsonString)` — delivers `{ width, height, isMobile, safeAreaBottom }`.

---

## 6. Local Mock Transport (`LocalMockDevvitTransport.cs`)

To guarantee full productivity in Unity Editor without `devvit playtest`:
- Implements the exact `IDevvitTransport` interface with configurable simulated latency (`0–150 ms`) and fault injection flags (`SimulateNetworkError`, `SimulateRateLimit`).
- Uses the **real C# `SimulationEngine`** locally to mimic server verification and compute real scores, DNA codes, and SHA-256 hashes.
- Seeds 3 complete example daily puzzles (from `docs/GAME_DESIGN_DOCUMENT.md`), 5 sample community solutions with Remix ancestry, and a mock World Council so every UI flow (including Spoiler Gate, Replay, Remix, Council Vote, and World Chronicle) is 100% testable in Unity PlayMode.
