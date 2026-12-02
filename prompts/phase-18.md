# CHRONOGROVE — Phase 18 Prompt: Optimization, Security & Production QA

## Role
Act as a principal performance engineer, application security auditor, and QA release lead.

## Objective
Harden Chronogrove for production Reddit launch: optimize Unity WebGL bundle size (`<= 25 MB`) and mobile frame rate (`>= 30 FPS`), fix cross-platform tooling hygiene (including Windows `npm run lint`), execute a full security & reliability audit, verify accessibility, and pass end-to-end live testing on `r/play_chronogrove_dev`.

## Required Prior Documentation
- `AGENTS.md`
- `docs/SECURITY_AND_RELIABILITY.md`
- `docs/TESTING_STRATEGY.md`
- `docs/ASSET_PIPELINE.md`
- `docs/UX_DESIGN_SPEC.md`
- `docs/HACKATHON_COMPLIANCE_MATRIX.md`

## Scope
- Performance profiling & bundle optimization (Unity WebGL + Vite client/server).
- Security penetration checklist & automated regression sweep across C#, TS, and Python.
- Accessibility audit & live desktop + mobile Reddit playtesting on `r/play_chronogrove_dev`.

## Implementation Steps
1. **Tooling Hygiene:** Verify `npm run test:types`, `npm run lint`, `npm run test:unit`, and `npm run build` all pass cleanly on Windows, macOS, and Linux.
2. **WebGL Size & Memory Optimization:**
   - Audit `public/Build/Chronogrove.*` via `ChronogroveBuildPipeline.cs`: verify `stripEngineCode=1`, ASTC/Crunch textures, mesh compression, `< 2 MB` Vorbis audio, remove unused packages/sample bloat (`Snoo_Yes.png` 3 MB removed if unused).
   - Confirm total `public/Build/` `<= 25 MB`, `splash.html` total payload `< 200 KB`, peak mobile WASM heap `< 256 MB`, mobile `>= 30 FPS`, desktop `>= 60 FPS`.
3. **Security & Reliability Penetration Audit:**
   - Run automated tests verifying: forged scores ignored, spoofed usernames rejected, invalid actions rejected, `403 SPOILER_LOCKED` enforced, duplicate `X-CG-Request-Id` idempotent, duplicate council votes rejected, rate limits enforced, `DELETE /api/v1/user/me` purges data, scheduler rollover idempotent, WebGL 2.0 unsupported fallback renders cleanly.
4. **Accessibility & Human UX Verification:**
   - Verify colorblind icon clarity, Reduced Motion toggle, `>= 44×44 px` touch targets on `375×667`, keyboard-only desktop flow, and `< 60s` unassisted FTUE completion.
5. **Full Live Playtest (`r/play_chronogrove_dev`):**
   - Run `npm run dev` / `devvit upload` to `r/play_chronogrove_dev` and verify every core loop (Feed Splash → Play → Solve → DNA Copy → Council Vote → Solution Gallery Replay/Remix → World Chronicle → Weekly Boss → Forge) on both desktop and mobile Reddit.

## Architectural Constraints
- Do NOT introduce hacks or bypasses for failing tests; fix root causes.
- Preserve strict cross-language determinism (0 golden fixture mismatches).

## Testing Requirements
- 100% pass rate across: C# EditMode, C# PlayMode, TypeScript `test:unit`, `test:types`, `lint`, `build`, Python `pytest`, and live `r/play_chronogrove_dev` checklist.

## Acceptance Criteria
- Zero P0/P1 defects; all performance, bundle size, security, and accessibility budgets met and documented with real measurements.

## Expected Deliverables
- Optimized `public/Build/` & `dist/`
- Updated `package.json` lint fix
- `docs/PHASE_18_COMPLETION_REPORT.md` (Production QA & Sign-off Report)

## Completion Report
Provide measured WebGL sizes, FPS/memory metrics, security checklist results, accessibility results, and Phase 19 submission readiness verdict.
