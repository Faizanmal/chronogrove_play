# CHRONOGROVE — Phase 08 Prompt: Daily Crisis Gameplay, Chain Reactions & First Web Deployment

## Role
Act as a principal Unity WebGL build engineer, gameplay polish specialist, and Reddit Devvit integration engineer.

## Objective
Integrate all 12 daily crisis families, chain-reaction VFX/audio, adaptive spoiler-safe hints, the JS Host Bridge (`UnityWebGLBridge.jslib` + `src/client/bridgeHost.ts`), automated two-build WebGL export (`ChronogroveBuildPipeline.cs`), and execute the **first live Chronogrove vertical-slice deployment** to `r/play_chronogrove_dev`.

## Required Prior Documentation
- `AGENTS.md`
- `docs/GAME_DESIGN_DOCUMENT.md`
- `docs/UNITY_ARCHITECTURE.md`
- `docs/BRIDGE_PROTOCOL.md`
- `docs/SECURITY_AND_RELIABILITY.md`
- `docs/PHASE_04_COMPLETION_REPORT.md` & `docs/PHASE_07_COMPLETION_REPORT.md`

## Scope
- Full crisis polish across all 12 families + chain-reaction synergy banners & adaptive hints (after 3 failed runs).
- Unity WebGL two-build pipeline (Gzip `.data.unityweb`/`.wasm.unityweb` + Uncompressed `.framework.js`), WebGL 2.0 capability fallback in `src/client/script.ts`, and first live `devvit playtest` verification on `r/play_chronogrove_dev`.

## Implementation Steps
1. Wire the 14-puzzle `fallbackPack` into Unity's local/mock data loader and verify all 12 crisis families render distinct atmosphere palettes, hazard markers, and chain-reaction VFX/audio cues.
2. Implement Synergy Banner toast animations (*Hydro-Electric Cascade*, *Cooling Canopy*, *Geothermal Mist*, *Living Firebreak*, *Wildlife Corridor*) and the spoiler-safe **Worldkeeper Whisper** hint button (unlocks after 3 failed runs).
3. Implement `unity/Assets/Chronogrove/Plugins/WebGL/UnityWebGLBridge.jslib` (`CG_CopyToClipboard`, `CG_ShowToast`, `CG_NavigateTo`, `CG_NotifyUnityReady`) and `src/client/bridgeHost.ts` using `@devvit/web/client` (`showToast`, `navigateTo`).
4. Update `src/client/script.ts` to check WebGL 2.0 support, display a graceful unsupported-device card if missing, load `Chronogrove.*` build artifacts, and forward viewport/resize events to Unity.
5. Implement `ChronogroveBuildPipeline.cs` (`Menu: Chronogrove/Build WebGL for Devvit`) automating Reddit's two-build compression workflow, maintaining `link.xml` for IL2CPP stripping, and enforcing `<= 25 MB` build size.
6. Archive/tag `SampleGame.*` reference state, export the Chronogrove WebGL build to `public/Build/`, run `npm run build`, and verify live on `r/play_chronogrove_dev` via `npm run dev` (`devvit playtest`) on both desktop and mobile viewports.

## Architectural Constraints
- `webGLThreadsSupport` MUST remain `0`.
- Total `public/Build/` compressed size MUST be `<= 25 MB` (hard limit `100 MB`).
- Never use `window.alert` or `window.location`.

## Testing Requirements
- PlayMode test cycling all 12 crisis families.
- `npm run test:types`, `npx eslint "src/**/*.{ts,tsx}"`, `npm run build`.
- Live Reddit playtest verification checklist on `r/play_chronogrove_dev` (inline splash → expanded WebGL load → play → win → copy DNA toast).

## Acceptance Criteria
- Chronogrove vertical slice loads and plays cleanly inside an actual Reddit post on `r/play_chronogrove_dev` with `<= 25 MB` WebGL artifacts and zero JS/WASM runtime errors.

## Expected Deliverables
- `UnityWebGLBridge.jslib`, `src/client/bridgeHost.ts`, updated `src/client/script.ts`
- `ChronogroveBuildPipeline.cs`, `link.xml`, compiled `public/Build/Chronogrove.*`
- `docs/PHASE_08_COMPLETION_REPORT.md` (with exact build sizes & live playtest log)

## Completion Report
Report exact `.data.unityweb`, `.wasm.unityweb`, `.framework.js` byte sizes, desktop/mobile load times, live playtest observations, and Phase 09 readiness verdict.
