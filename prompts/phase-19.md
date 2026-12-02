# CHRONOGROVE — Phase 19 Prompt: Hackathon Submission & Launch Readiness

## Role
Act as a launch producer, developer relations specialist, and release engineer preparing an award-caliber submission for Reddit's Game of the Day 2026 Hackathon (*Best Daily Game*).

## Objective
Finalize all public-facing documentation, compliance evidence, live public demo post, demo video script/assets, and Devpost submission package for **CHRONOGROVE — The World We Make**.

## Required Prior Documentation
- `AGENTS.md`
- `docs/HACKATHON_COMPLIANCE_MATRIX.md`
- `docs/ASSET_PROVENANCE.md`
- `docs/GAME_DESIGN_DOCUMENT.md`
- `docs/PHASE_18_COMPLETION_REPORT.md`

## Scope
- Root `README.md` overhaul, final `docs/HACKATHON_COMPLIANCE_MATRIX.md` sign-off, live public deployment verification on `r/play_chronogrove_dev` (confirming `< 200` members & public visibility), `< 60s` demo video storyboard/capture, and Devpost submission text.

## Implementation Steps
1. Rewrite root `README.md` with:
   - Chronogrove pitch, screenshots/GIFs, core gameplay pillars, Reddit-native features, architecture diagram, local development setup, and testing instructions.
2. Verify all hackathon requirements in `docs/HACKATHON_COMPLIANCE_MATRIX.md`:
   - Confirm public demo post URL in a public subreddit with `< 200` members (`r/play_chronogrove_dev`).
   - Confirm Devvit app link (`developers.reddit.com/apps/play-chronogrove`).
   - Confirm `docs/ASSET_PROVENANCE.md` covers 100% of shipped assets.
   - Confirm all `[UNVERIFIED]` legal/deadline items have been manually checked by the project owner.
3. Run final production deployment (`npm run deploy`) and verify the live public demo post from a fresh/incognito Reddit account on desktop and mobile.
4. Prepare `docs/DEVPOST_SUBMISSION.md` containing:
   - Polished Devpost project story (Inspiration, What it does, How we built it, Challenges, Accomplishments, What's next) tailored to the 4 judging pillars (UX, Polish, Reddit Integration, Daily Replayability).
   - Shot-by-shot `< 60s` demo video script highlighting: Feed Splash (`0–8s`) → Tactile Placement & Chain Reaction (`8–25s`) → Victory & Solution DNA (`25–35s`) → Solution Remix (`35–48s`) → World Council & Persistent Archipelago (`48–58s`).
5. Tag release commit cleanly in Git (verifying zero secrets, caches, or untracked build junk).

## Architectural Constraints
- Never fabricate compliance statuses or unverified links.
- Do not commit secrets, `.env`, `unity/Library/`, or `dist/`.

## Testing Requirements
- Final clean run of `npm run test:types`, `npm run lint`, `npm run test:unit`, `npm run build`.
- Final live smoke test on the public demo post URL.

## Acceptance Criteria
- Every compliance item in `docs/HACKATHON_COMPLIANCE_MATRIX.md` is verified `Compliant` with concrete evidence/URLs, and the live public demo post works cleanly on desktop and mobile.

## Expected Deliverables
- Finalized root `README.md`
- Updated `docs/HACKATHON_COMPLIANCE_MATRIX.md`
- `docs/DEVPOST_SUBMISSION.md`
- `docs/PHASE_19_COMPLETION_REPORT.md`

## Completion Report
List final submission links, verified compliance checklist, final test results, and launch confirmation.
