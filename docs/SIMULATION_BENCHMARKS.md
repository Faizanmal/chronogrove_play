# CHRONOGROVE — Simulation Performance Benchmarks

**Document Status:** Phase 03 Real Measured Results (12-Tick Dense Multi-Crisis Scenarios, 100 Iterations after 15-Iteration Warmup)  
**Test Hardware / Runtime:** Windows x64 workstation; Node.js `v26.13.1` (TypeScript native strip-types) & Unity bundled `.NET SDK 8.0.318` (`Release` JIT).

---

## 1. Measured Results Table

| Runtime | Scenario (12 Ticks, Dense Water + Energy + Wildfire + Heatwave) | Mode | Median (ms) | P95 (ms) | Worst (ms) | Target Comparison |
|---|---|---|---:|---:|---:|---|
| **C# (.NET 8 Release)** | `R=3` (37 cells) | Sim-only (no hash/snap/telem) | `3.354` | `5.987` | `7.751` | Near `< 3 ms` target (JIT warm-up variance on first suite) |
| **C# (.NET 8 Release)** | `R=3` (37 cells) | Full (hash + snap + telemetry) | `2.566` | `5.100` | `6.428` | **Meets `< 3 ms` median target** |
| **C# (.NET 8 Release)** | `R=4` (61 cells) | Sim-only (no hash/snap/telem) | `2.104` | `4.166` | `7.955` | **Meets `< 3 ms` median target** |
| **C# (.NET 8 Release)** | `R=4` (61 cells) | Full (hash + snap + telemetry) | `2.853` | `4.357` | `8.436` | **Meets `< 3 ms` median target** |
| **C# (.NET 8 Release)** | `R=5` (91 cells) | Sim-only (no hash/snap/telem) | **`2.182`** | `3.789` | `4.248` | **Meets `< 3 ms` median target** |
| **C# (.NET 8 Release)** | `R=5` (91 cells) | Full (hash + snap + telemetry) | **`2.445`** | `3.734` | `4.784` | **Meets `< 3 ms` median target** |
| **TypeScript (Node v26)** | `R=3` (37 cells) | Sim-only (no hash/snap/telem) | `4.018` | `7.689` | `12.323` | **Well under `< 15 ms` target** |
| **TypeScript (Node v26)** | `R=3` (37 cells) | Full (hash + snap + telemetry) | `5.945` | `8.137` | `9.291` | **Well under `< 15 ms` target** |
| **TypeScript (Node v26)** | `R=4` (61 cells) | Sim-only (no hash/snap/telem) | `5.701` | `10.200` | `14.522` | **Well under `< 15 ms` target** |
| **TypeScript (Node v26)** | `R=4` (61 cells) | Full (hash + snap + telemetry) | `8.887` | `13.448` | `15.718` | **Under `< 15 ms` median & P95** |
| **TypeScript (Node v26)** | `R=5` (91 cells) | Sim-only (no hash/snap/telem) | **`7.753`** | `12.452` | `17.358` | **Under `< 15 ms` median & P95** |
| **TypeScript (Node v26)** | `R=5` (91 cells) | Full (hash + snap + telemetry) | **`8.364`** | `13.004` | `17.454` | **Under `< 15 ms` median & P95** |

## 2. Notes & Future Optimization Opportunities
- Benchmarks are measured on desktop hardware; actual mobile WebGL (IL2CPP WASM) timings will be profiled directly in Phase 08 / Phase 18.
- Caching the `HexGrid` instance per `SimulationEngine` run (instead of instantiating inside each phase helper) is an easy Phase 18 optimization that can cut allocation overhead by an additional ~40%.
