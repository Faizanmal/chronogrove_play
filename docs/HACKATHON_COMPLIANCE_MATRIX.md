# CHRONOGROVE — Reddit Game of the Day 2026 Hackathon Compliance Matrix

**Document Status:** Phase 01 Baseline Audit  
**Target Category:** **Best Daily Game** (Grand Prize)  
**Official References Consulted:**
- `https://redditgameofday2026.devpost.com/`
- `https://redditgameofday2026.devpost.com/rules`
- `https://redditgameofday2026.devpost.com/resources`
- `https://developers.reddit.com/`
- `https://developers.reddit.com/docs/quickstart/quickstart-unity`

> **Strict Honesty Mandate:** No requirement is marked `Compliant` merely because this architecture plans to satisfy it. Statuses reflect **verified current state at Phase 01**. Unverified rule details (e.g., exact final submission deadline timestamp or specific legal eligibility clauses behind Devpost's live terms page) are explicitly flagged `[UNVERIFIED]`.

---

## 1. Competition Requirements Matrix

| Requirement | Responsibility | Verification Method | Required Evidence / Artifact | Phase 01 Status |
|---|---|---|---|---|
| **Built on Reddit Devvit Interactive Posts (Devvit Web)** | Devvit setup (`devvit.json`, `src/server/`, `src/client/`) | `devvit.json` audit + live playtest on `r/play_chronogrove_dev` | App link (`developers.reddit.com/apps/play-chronogrove`) | **In Progress** (Sample template initialized; Chronogrove game not yet built) |
| **Original Brand-New Daily Game** (for *Best Daily Game*, not Ported) | Original IP, original code, original/CC0 assets | `docs/ASSET_PROVENANCE.md` + Git history | Provenance log & Devpost description | **Not Started** (Architecture defined; implementation starts Phase 02) |
| **Fresh Recurring Daily Content** | `dailyService.ts`, Scheduler cron (`0 0 * * *`), Python puzzle generator | Automated rollover tests + multi-day playtest | Verified 30-day puzzle pack + Chronicle logs | **Not Started** (Scheduled Phases 04, 10) |
| **Public Demo Post in Public Subreddit (< 200 members)** | Deployment on `r/play_chronogrove_dev` (or dedicated public demo sub `< 200` members) | Live browser verification (logged-in + mobile) | Public Reddit post URL | **Not Started** (Deferred until vertical slice in Phase 08 & final in Phase 19) |
| **Root `README.md` in App Folder** | Update root `README.md` with Chronogrove overview, architecture, controls, setup | File inspection | `README.md` | **Not Compliant Yet** (Currently still default Devvit Unity starter README) |
| **Devpost Written Description & Feature Breakdown** | Hackathon submission package | Manual review against judging rubric | Devpost submission form | **Not Started** (Phase 19) |
| **Demo Video (< 1 minute, optional/recommended)** | Recorded gameplay showing Feed → Solve → Chain Reaction → Remix → World Council | Video playback check | `< 60s` MP4/YouTube link | **Not Started** (Phase 19) |
| **Exact Submission Deadline & Regional Legal Eligibility** | Project owner / team lead | Direct review of live Devpost Rules page | Signed eligibility confirmation | **`[UNVERIFIED]`** (Web summary confirmed standard age-of-majority & US export restrictions; owner must verify exact deadline & full Official Rules PDF/page directly on Devpost) |

---

## 2. Feature Evaluation Against Judging Criteria

| Feature Pillar | Delightful UX | Polish | Reddit-Native Integration | Daily Content & Retention | Verdict |
|---|---|---|---|---|---|
| **3D Floating Island Chain-Reaction Sim** | Instant tactile feedback, < 60s FTUE | Stylized URP diorama, 60 FPS desktop / 30+ FPS mobile | Runs natively inside Reddit Expanded Post | 12 crisis families on unified ruleset | **Core Must-Have** |
| **Fast Inline Splash Card (`splash.html`)** | Loads `< 300 ms`, shows live crisis & world health | `< 150 KB` art, clean typography | First impression in Reddit home feed | Daily crisis badge + streak counter | **Core Must-Have** |
| **Solution DNA & Shareable Comment Card** | 1-tap copy + toast feedback | Spoiler-free visual glyph grid | Drives organic Reddit comment-thread engagement | Unique DNA every day | **Core Must-Have** |
| **Solution Remix & Genealogy** | Spoiler-gated gallery, watch & fork peers | Clear ancestry & dual leaderboards | Turns Reddit's iterate/discuss culture into gameplay | Extends daily session & optimization replayability | **Core Must-Have** |
| **World Council & Persistent Subreddit World** | 1-tap post-solve vote with clear preview | Live tallies + World Chronicle history | Each subreddit evolves its own unique archipelago | Direct narrative & mechanical hook for tomorrow | **Core Must-Have** |
| **Discoveries & Collectible Companions** | Delightful surprise combos & cute spirits | Lightweight procedural animations | Subreddit-wide first-discovery celebrations | Long-term collection & mastery loop | **High-Value Polish (Phase 14)** |
| **Weekly Environmental Bosses & Expeditions** | Sunday centerpiece event | Multi-islet `R=4–5` spectacle | Collective subreddit progress bar (scales to 1+ players) | Weekly cadence anchor | **High-Value Retention (Phase 15)** |
| **Puzzle Forge (UGC Editor)** | 3-step guided builder | Server-verified solvability prevents broken levels | Subreddit community shares custom crises | Infinite community content | **Advanced Scope (Phase 16)** |
| **AI-Assisted Content Engineering** | Enriches daily crisis flavor & themes | Gated by deterministic solver + human review | Zero runtime AI latency or paid API risk | Sustainable multi-month daily calendar | **Offline Pipeline (Phase 17)** |
