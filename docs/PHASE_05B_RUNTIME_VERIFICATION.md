# CHRONOGROVE — Phase 05B Actual Runtime Verification Report

**Date:** 2026-12-08  
**Unity Editor:** `6000.6.10f1` (URP `17.6.0`)  
**Blender:** `5.3.0` (`C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`)

---

## 1. Executed Commands & Verified Results

| Runtime / Tool | Exact Execution | Result |
| :--- | :--- | :--- |
| **Python Art Pipeline Build** | `tools\puzzle_gen\.venv\Scripts\python.exe tools\art_pipeline\exporters\build_all.py` | **PASS** (`valid: true`, `0` errors, `42` meshes, `10,764` tris) |
| **Blender 5.3.0 Batch Export** | `blender.exe --background --python tools/art_pipeline/blender/export_blender_assets.py` | **PASS** (`42` `.blend` + `42` `.fbx` exported cleanly in `18s`) |
| **Unity `6000.6.10f1` `RunAll` + Audit** | `Unity.exe -batchmode -executeMethod ChronogroveArtPipelineEditor.RunAll` | **PASS** (`exit 0`, **0 missing scripts**, 100% enum coverage, outward top-caps verified) |
| **Unity `6000.6.10f1` Screenshot Capture** | `Unity.exe -batchmode -executeMethod ChronogroveArtPipelineEditor.CaptureVerificationScreenshots` | **PASS** (`exit 0`, `4` PNGs rendered & visually inspected) |
| **Unity `6000.6.10f1` EditMode Tests** | `Unity.exe -batchmode -nographics -runTests -testPlatform EditMode` | **PASS** (**`12 passed, 0 failed, 0 skipped`** in `1.156s`) |
| **Python `pytest` Suite** | `pytest tools/art_pipeline/tests tools/puzzle_gen/tests -v` | **PASS** (**`12 passed, 0 failed`** in `27.05s`) |
| **TypeScript Full Suite** | `npm run test:types; npm run lint; npm run test:unit; npm run build` | **PASS** (`0` errors, **`59 passed, 0 failed`**, Vite build `1.14s`) |
| **C# Standalone Conformance** | `dotnet run .../ChronogroveCsHarness.csproj -c Release` | **PASS** (**`140 passed, 0 failed`** in `1.51s`, `103/103` catalogue replay) |

---

## 2. Unity EditMode Test Breakdown (`12 / 12` Passed)

1. `ArtManifest_ExistsAndCoversAllBiomesAndStructures` — PASSED
2. `AssetCatalog_CoversAllEnumsWithValidMaterialsAndOutwardTerrainTopCaps` — PASSED
3. `GeneratedPrefabsAndGalleryScene_HaveZeroMissingScripts` — PASSED
4. `SimulationAssemblies_RemainFreeOfUnityEngineDependencies` — PASSED
5. `DeterministicRng_Mulberry32ConformanceVectors` — PASSED
6. `FixedPointMath_CheckedArithmeticAndTruncation` — PASSED
7. `HexGrid_RadiiCanonicalOrderAndComponents` — PASSED
8. `Phase03GoldenFixtures_All22PassWithBitIdenticalHashes` (incl. `causalEventsHash`) — PASSED
9. `ReplayEngine_UndoRedoPrefixProducesIdenticalState` — PASSED
10. `SharedGoldenFixtures_AllPassWithBitIdenticalHashes` — PASSED
11. `SharedInvalidFixtures_AllRejectAtomicallyWithMatchingErrorCodes` — PASSED
12. `SimulationAssembly_HasNoUnityEngineReference` — PASSED
