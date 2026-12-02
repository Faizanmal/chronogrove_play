# CHRONOGROVE — Coding Agent Governance (`AGENTS.md`)

You are engineering **CHRONOGROVE — The World We Make** (`play-chronogrove`), a Devvit Web + Unity Web daily collaborative strategy puzzle game built for Reddit's Game of the Day 2026 Hackathon (*Best Daily Game*).

---

## 1. Project Vision & Non-Negotiable Pillars

- **Tagline:** *Solve today. Shape tomorrow. Build forever.*
- **Pillars:**
  1. **Chain Reaction Simulation:** Tactile, readable, interconnected transformations across Water, Energy, Ecology, Terrain, and Settlements.
  2. **One Day, Many Futures:** Every puzzle supports >= 2 distinct valid strategies; World Council votes reshape tomorrow's subreddit world.
  3. **Solution Remix:** Spoiler-gated gallery with full replay, forking, creator ancestry, and dual Independent/Remixed leaderboards.
  4. **Persistent Community World:** Each subreddit evolves its own archipelago; fully enjoyable with 1 active player.
  5. **Daily Crisis Engine:** 12 crisis families powered by ONE unified deterministic simulation kernel.

---

## 2. Verified Tech Stack & Repository Layout

- **Devvit Web Backend (`src/server/`):** Node.js `>= 24.0.0` (`.nvmrc` `24.18.0`; verified locally on `v26.13.1`), **Hono** (`4.13.x`), `@devvit/web/server` (`redis`, `reddit`, `context`). Entrypoint: `src/server/index.ts` → `dist/server/index.cjs`.
- **Devvit Web Client (`src/client/`):** Vite (`8.x`), `@devvit/web/client`.
  - `src/client/splash.html` (`splash.ts`): Fast inline feed view (`default` entrypoint in `devvit.json`). Keep ultra-lightweight (`< 150 KB` art, zero Unity WASM).
  - `src/client/index.html` (`script.ts`): Expanded view (`game` entrypoint in `devvit.json`) hosting the Unity WebGL canvas and thin JS host bridge.
- **Shared TypeScript (`src/shared/`):** API DTOs (`src/shared/api.ts`), authoritative TypeScript simulation mirror (`src/shared/simulation/`), and verified puzzle packs (`src/shared/puzzles/`).
- **Unity Client (`unity/`):** Unity **`6000.6.10f1`** (tracked directly in the single root monorepo), **URP `17.6.0`**, Input System `1.20.1`, UGUI/TMP, Unity Test Framework `1.8.0`.
  - All Chronogrove code lives under `unity/Assets/Chronogrove/` (`Shared/`, `Simulation/`, `Bridge/`, `Application/`, `Presentation/`, `UI/`, `Editor/`, `Tests/EditMode/`, `Tests/PlayMode/`) with strict `.asmdef` boundaries.
  - Precompiled Unity Web artifacts live in `public/Build/` (two-build workflow: Gzip `.data.unityweb` + `.wasm.unityweb` + `.loader.js`, Uncompressed `.framework.js`).
- **Offline Tooling (`tools/puzzle_gen/`):** Python `3.13` + OR-Tools CP-SAT.
- **Architecture Docs (`docs/`) & Phase Prompts (`prompts/`):** Always consult relevant specs in `docs/` before modifying a subsystem.

---

## 3. Devvit Web Platform Rules (Mandatory)

- **Do NOT use `@devvit/public-api` or legacy Blocks.** This project uses **Devvit Web** (`@devvit/web/*`) exclusively.
- **Navigation:** Never use `window.location` or `window.assign`; use `navigateTo` from `@devvit/web/client`.
- **Alerts & Downloads:** Never use `window.alert` (use `showToast` / `showForm` from `@devvit/web/client`). For sharing/exports, use Clipboard API + `showToast`.
- **No Inline `<script>` Tags in HTML:** Always reference external `.ts`/`.js` modules.
- **No Unsupported Web APIs:** Do not rely on Geolocation, Camera, Microphone, Notifications, WebSockets, or `SharedArrayBuffer` (`webGLThreadsSupport` MUST stay `0`).
- **`devvit.json` Sync:** Whenever adding a menu item, form, trigger, or scheduler cron task (`/internal/*`), register the exact mapping in `devvit.json`.
- **Redis Discipline:** Devvit Redis is siloed per subreddit and **does NOT support `KEYS` or global scans**. Maintain explicit index keys (`cg:v1:*`), bound collection sizes, and stay conservatively under `100 MB`.
- **Zero External Paid APIs:** Essential gameplay, puzzle serving, and verification MUST NOT depend on external paid APIs.

---

## 4. Simulation Determinism & Security Rules (Zero-Tolerance)

- **Never Trust Client Scores or Identity:**
  - Server ALWAYS reads `context.userId` and `reddit.getCurrentUsername()` (never trust client-sent `username`).
  - Server NEVER accepts a client-supplied score or victory boolean; it ALWAYS replays `actions[]` through `src/shared/simulation/` and computes authoritative results.
- **Zero Floating-Point Math in Simulation:**
  - `Chronogrove.Simulation` (C#) and `src/shared/simulation/` (TS) use **only `int32` fixed-point arithmetic (`SCALE = 1000`)**, truncation-toward-zero division (`a / b` in C#, `Math.trunc(a / b) | 0` in TS), canonical `(r, q)` tile iteration, and Mulberry32 `uint32` PRNG.
  - `Chronogrove.Simulation.asmdef` MUST have **zero `UnityEngine` references**.
- **Golden Conformance Gate:** Any change to simulation rules MUST pass all `shared-fixtures/golden/*.json` fixtures in **both** C# (Unity EditMode) and TypeScript (`npm run test:unit`) with identical SHA-256 `stateHash`.

---

## 5. Coding Standards & Naming Conventions

### TypeScript (`src/`)
- Prefer `type` aliases over `interface`.
- Prefer named exports over default exports.
- **Never cast TypeScript types** (`as Foo` / `<Foo>`) — use runtime validation / type guards instead.
- Respect strict `tools/tsconfig.base.json` (`strict: true`, `noUncheckedIndexedAccess: true`, `@typescript-eslint/no-floating-promises: error`).

### C# (`unity/Assets/Chronogrove/`)
- Namespace matches folder: `Chronogrove.Simulation`, `Chronogrove.Shared`, `Chronogrove.Bridge`, `Chronogrove.Application`, `Chronogrove.Presentation`, `Chronogrove.UI`, `Chronogrove.Editor`.
- PascalCase for types/methods/properties; `_camelCase` for private fields; `UPPER_SNAKE_CASE` for constants.
- All bridge DTOs MUST remain `UnityEngine.JsonUtility`-compatible (flat serializable classes/arrays, no dynamic `Dictionary`).

### Unity Assets & Metadata
- **Always commit `.meta` files** alongside every Unity asset/script/folder. Never delete or rename assets outside Unity without updating/moving their `.meta` file.
- Follow `docs/ASSET_PIPELINE.md` naming (`SM_`, `MAT_`, `SG_`, `T_`, `PF_`, `VFX_`, `SFX_`) and log all assets in `docs/ASSET_PROVENANCE.md`.
- Do NOT silently upgrade the Unity Editor version (`6000.6.10f1`).

---

## 6. Commands & Testing Expectations

- `npm run test:types` — TypeScript project build check (`tsc --build`).
- `npm run lint` — Portable ESLint check (`eslint "src/**/*.{ts,tsx}"`, works on Windows/macOS/Linux).
- `npm run test:unit` — Node.js native test runner (`src/**/*.test.ts`).
- `npm run build` — Vite production build for client & server (`dist/`).
- `npm run dev` — Live Devvit playtest (`r/play_chronogrove_dev`) — only when explicitly authorized for a phase.
- **Never fabricate test results.** Report exact command output and any skipped/unrun checks honestly.

---

## 7. Change Management, Git Practices & Phase Reporting

- **Monorepo Hygiene:** Unity source (`unity/Assets/`, `unity/Packages/`, `unity/ProjectSettings/`) is tracked directly in the root monorepo. Never commit `unity/Library/`, `unity/Temp/`, `unity/Logs/`, `unity/Gzip/`, `unity/UserSettings/`, `dist/`, `node_modules/`, `.venv/`, secrets, or `.env` files.
- **Preserve Working Baselines:** Do not overwrite `public/Build/SampleGame.*` or working sample endpoints until the planned vertical-slice cutover (Phase 08/09).
- **Phase Completion Reports:** Every phase MUST conclude with a concise `docs/PHASE_XX_COMPLETION_REPORT.md` documenting: files created/modified, exact verification commands run and their results, architectural deviations (if any), remaining risks, and next-phase readiness verdict.

Docs: https://developers.reddit.com/docs/llms.txt
