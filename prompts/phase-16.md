# CHRONOGROVE — Phase 16 Prompt: Puzzle Forge (Community Challenge Editor)

## Role
Act as a UGC tools engineer, Unity UI developer, and backend trust-and-safety engineer.

## Objective
Implement **Puzzle Forge**, allowing players to design custom floating-island crises inside Unity, prove mathematical solvability by beating their own creation, publish safely to their subreddit with rate-limiting and text moderation, and play/rate community-authored islands.

## Required Prior Documentation
- `AGENTS.md`
- `docs/UX_DESIGN_SPEC.md` (Section 2.8)
- `docs/DEVVIT_ARCHITECTURE.md`
- `docs/SECURITY_AND_RELIABILITY.md`
- `docs/PHASE_12_COMPLETION_REPORT.md`

## Scope
- `src/server/services/forgeService.ts` + `/api/v1/forge/list`, `/api/v1/forge/create`, `/api/v1/forge/:forgeId` + moderator Hide/Remove controls.
- Unity 3-step `PuzzleForgePanel` (Paint Terrain/Hazards → Set Budget/Goals → Beat to Prove Solvability) and `ForgeBrowserPanel`.

## Implementation Steps
1. Implement `src/server/services/forgeService.ts`:
   - Validates submitted `PuzzleDefinition` against schema bounds (`R <= 4`, `ticks <= 10`, valid biomes/features, `maxAP <= 14`).
   - Sanitizes `title` (`<= 80` chars) and `dispatch` (`<= 240` chars): strips HTML/control characters and checks profanity/blocklist.
   - Enforces rate limit (`3` Forge puzzles per user per UTC day).
   - **Authoritative Solvability Gate:** Replays `actions = []` (MUST fail) AND replays author's `proofActions[]` (MUST win) via `src/shared/simulation/`. Rejects broken/trivial/unsolvable puzzles with `400 VALIDATION_FAILED`.
   - Stores in `cg:v1:forge:puzzle:{forgeId}` and indexes in `cg:v1:forge:index` (bounded to latest 200 active puzzles).
2. Add moderator menu/form action in `devvit.json` + `src/server/routes/menu.ts` / `forms.ts` allowing subreddit moderators to hide flagged Forge puzzles by ID.
3. Build Unity 3-step `PuzzleForgePanel` reusing `IslandBoardRenderer` for live 3D hex painting, budget/goal configuration, and "Playtest & Verify" proof run.
4. Build Unity `ForgeBrowserPanel` to browse, launch, and play community-created puzzles.

## Architectural Constraints
- Zero unverified UGC puzzles may ever enter `cg:v1:forge:index`.
- All new moderator menu/form endpoints MUST be registered in `devvit.json`.

## Testing Requirements
- Backend tests (`src/server/__tests__/forge.test.ts`): reject trivially pre-solved puzzle, reject unsolvable puzzle, reject oversized/HTML-injected title, enforce 3/day rate limit, verify moderator hide removes from `/forge/list`.
- Unity PlayMode smoke test creating and verifying a custom Forge island.
- `npm run test:types`, `npx eslint "src/**/*.{ts,tsx}"`, `npm run test:unit`.

## Acceptance Criteria
- Players can author, verify, publish, browse, and play custom puzzles with full server-side solvability and moderation safety.

## Expected Deliverables
- `src/server/services/forgeService.ts`, forge routes, updated `devvit.json` & `menu.ts`/`forms.ts`
- Unity `PuzzleForgePanel` & `ForgeBrowserPanel`
- Tests + `docs/PHASE_16_COMPLETION_REPORT.md`

## Completion Report
Report security/moderation test outputs, PlayMode results, and Phase 18 readiness verdict.
