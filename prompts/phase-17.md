# CHRONOGROVE — Phase 17 Prompt: AI-Assisted Offline Content Engineering

## Role
Act as a technical content architect and automated QA pipeline engineer specializing in deterministic validation of AI-assisted game content.

## Objective
Build an offline, human-gated content engineering pipeline (`tools/content_pipeline/`) that uses structured templates and optional offline LLM proposals to author themed daily crisis dispatches, World Council directives, and candidate islands—strictly validated by Phase 04's deterministic solver before human approval and bundling.

## Required Prior Documentation
- `AGENTS.md`
- `docs/PUZZLE_GENERATION_SPEC.md` (Section 6)
- `docs/GAME_DESIGN_DOCUMENT.md`
- `docs/PHASE_04_COMPLETION_REPORT.md`

## Scope
- Offline Python tooling only (`tools/content_pipeline/`). Zero runtime external AI API calls.
- Schema validation, deterministic solver verification, exploit detection, narrative tone/length linting, and human approval manifest (`content/approved/season02.manifest.json`).

## Implementation Steps
1. Create `tools/content_pipeline/`:
   - `proposal_schema.py`: validates candidate crisis packs (title, 1-sentence dispatch `<= 140` chars, 2–3 council options with valid modifier IDs, puzzle JSON).
   - `gatekeeper.py`: pipes every candidate puzzle through Phase 04's `cpsat_filter`, exact-kernel `solver`, `auditor` (0-action fail, >= 2 distinct strategies, `bestScore >= 8500`, exploit check, 30-day duplicate filter), and produces a detailed pass/fail Markdown QA report.
   - `approve.py`: CLI tool for human reviewer to promote verified candidates from `content/staging/` to `content/approved/` and export a clean TypeScript bundle (`src/shared/puzzles/season02Pack.ts`).
2. Generate, validate, and approve a 60-day seasonal content pack demonstrating full narrative + mechanical variety across all 12 crisis families and World Council branches.
3. Add `src/shared/puzzles/__tests__/season02.test.ts` verifying every approved puzzle in `season02Pack.ts` passes the authoritative TypeScript simulation kernel.

## Architectural Constraints
- **Zero external API keys or runtime network calls** in `src/server/` or `unity/`.
- No AI-proposed puzzle may bypass `gatekeeper.py` or human approval.
- Never commit `.env` files or API keys.

## Testing Requirements
- `pytest` in `tools/content_pipeline/tests/` (including negative tests where broken/trivial/malformed AI proposals are deterministically rejected).
- `npm run test:types`, `npx eslint "src/**/*.{ts,tsx}"`, `npm run test:unit`.

## Acceptance Criteria
- Pipeline rejects 100% of invalid/unsolvable/exploitable proposals and outputs a verified, human-approved 60-day pack passing `npm run test:unit`.

## Expected Deliverables
- `tools/content_pipeline/`, `content/approved/season02.manifest.json`, `src/shared/puzzles/season02Pack.ts`
- Tests + `docs/PHASE_17_COMPLETION_REPORT.md`

## Completion Report
Report pass/reject metrics, QA summary, test outputs, and Phase 18 readiness verdict.
