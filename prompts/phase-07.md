# CHRONOGROVE — Phase 07 Prompt: Gameplay Interaction & UX

## Role
Act as a senior Unity UI/UX engineer and interaction designer specializing in touch-first mobile WebViews and responsive UGUI/TMP interfaces.

## Objective
Build the complete playable local gameplay loop (`Chronogrove.Application`, `Chronogrove.UI`, `Chronogrove.Bridge` with `LocalMockDevvitTransport`, Input System bindings, `< 60s` contextual FTUE) and redesign the fast inline Reddit feed card (`src/client/splash.html` / `splash.ts`).

## Required Prior Documentation
- `AGENTS.md`
- `docs/UX_DESIGN_SPEC.md`
- `docs/GAME_DESIGN_DOCUMENT.md`
- `docs/UNITY_ARCHITECTURE.md`
- `docs/BRIDGE_PROTOCOL.md`
- `docs/PHASE_06_COMPLETION_REPORT.md`

## Scope
- End-to-end local playability in Unity Editor (using `LocalMockDevvitTransport`) from Mission Intro → Planning → Live Preview → Simulate → Failure Diagnostic / Rewind → Victory & Solution DNA → Settings/Accessibility.
- Lightweight `< 150 KB` Chronogrove inline splash card (`src/client/splash.html`, `splash.ts`, `splash.css`).

## Implementation Steps
1. Create `Chronogrove.Bridge.asmdef`, `Chronogrove.Application.asmdef`, and `Chronogrove.UI.asmdef`.
2. Implement `IDevvitTransport` and `LocalMockDevvitTransport` in `Chronogrove.Bridge` (using the real C# `SimulationEngine` to verify mock submissions and serve the 3 GDD puzzles).
3. Implement `GameSessionController`, `CommandHistoryService` (Undo/Redo + action compaction), `PreviewService` (`< 3 ms` hover sim), and `DraftPersistenceService` (`PlayerPrefs` resume) in `Chronogrove.Application`.
4. Configure `ChronogroveInput.inputactions` (unified touch + mouse + keyboard `1–6`, `R`, `X`, `Space`, `Ctrl+Z/Y`, `WASD`/`QE`).
5. Build responsive UGUI/TMP HUD panels in `Chronogrove.UI` (wired via `ChronogroveSceneBuilder.cs`):
   - Top Bar (Crisis Title, Goals Checklist, Timeline Scrubber with hazard markers, AP Counter)
   - Bottom Tool Dock (horizontal cards with icons, AP cost, stock badges, Rotate/Remove/Undo/Reset, Simulate FAB)
   - Tile Inspector Popover (exact numeric inflows/outflows)
   - Contextual FTUE Highlight Overlay (`< 60s` guided first connection on *The Parched Terrace*)
   - Playback Bar (`Pause`, `1x/2x`, `Step`, `Rewind to Plan`, failure tick callout)
   - Victory Results Sheet (Crowns, 4-bar Score, Synergies, spoiler-free Solution DNA copy button)
   - Settings & Accessibility Modal (Colorblind High-Contrast Icons, Reduced Motion, Audio Volume/Mute, Quality Tier).
6. Redesign `src/client/splash.html`, `splash.css`, and `splash.ts` into the Chronogrove feed card (`< 150 KB` assets, zero Unity WASM, preserving `requestExpandedMode(e, 'game')` and `navigateTo`).

## Architectural Constraints
- All touch targets `>= 44×44 px` equivalent; bottom 30% thumb-zone layout on mobile portrait (`375×667`).
- Never use `window.alert` or `window.location` in `src/client/`.
- Preserve `public/Build/SampleGame.*` until Phase 08.

## Testing Requirements
- Unity PlayMode tests covering: FTUE completion, Place/Rotate/Remove/Undo/Redo, Simulate win & failure rewind, Solution DNA generation.
- `npm run test:types`, `npx eslint "src/**/*.{ts,tsx}"`, `npm run build` verifying splash card compiles cleanly.

## Acceptance Criteria
- A first-time player can launch `ChronogroveMain.unity`, complete *The Parched Terrace* in `< 60s` without external instructions, and inspect clean results at both `375×667` and `1280×720`.

## Expected Deliverables
- `Chronogrove.Application`, `Chronogrove.UI`, `Chronogrove.Bridge` (mock)
- Redesigned `src/client/splash.*`
- PlayMode tests + `docs/PHASE_07_COMPLETION_REPORT.md`

## Completion Report
Report PlayMode results, responsive layout verification screenshots/notes, splash asset size, and Phase 08 readiness verdict.
