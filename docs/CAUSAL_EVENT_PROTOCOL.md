# CHRONOGROVE — Explainable Causal Event Telemetry Protocol

**Document Status:** Phase 03 Implemented (C# & TypeScript parity verified across all 22 Phase 03 golden fixtures)

---

## 1. Design Principles

1. **Zero State-Mutation Interference:** Telemetry capture (`captureTelemetry: true`) is strictly observational. Running with `captureTelemetry: false` vs `true` produces bit-identical `SimulationState` and `stateHash`.
2. **Deterministic Ordering:** Events are emitted strictly in canonical phase and `(r, q)` tile iteration order with monotonically increasing `eventId` (`1, 2, 3, ...`).
3. **Bounded Memory:** Controlled by `maxTelemetryEvents` (default `512` per run) to guarantee bounded payload size on mobile WebGL and serverless responses.

---

## 2. `CausalEvent` Schema

| Field | Type | Description |
|---|---|---|
| `tick` | `int32` | Simulation tick `1..T` |
| `phase` | `SimulationPhaseId` | Originating subsystem phase (`Hydrology`, `Terrain`, `Ecology`, `Settlements`, etc.) |
| `eventId` | `int32` | Monotonic per-run event sequence ID |
| `eventType` | `string` | Machine-readable transition type (`SPRING_OUTPUT`, `MIST_CONDENSED`, `MOISTURE_INCREASED`, `BIOME_UPGRADED`, `FOREST_DEVELOPED`, `WILDFIRE_IGNITED`, `FIRE_QUENCHED`, `FLOOD_DESTROYED_STRUCTURE`, `SETTLEMENT_COLLAPSED`, `MONOLITH_CHARGED`, etc.) |
| `sourceTileIndex` | `int32` | Originating canonical tile index |
| `targetTileIndex` | `int32` | Affected canonical tile index |
| `sourceStructureId` | `int32` | Originating structure entity ID (`0` if environmental) |
| `beforeValue` | `int32` | Exact integer metric/enum value prior to transition |
| `afterValue` | `int32` | Exact integer metric/enum value after transition |
| `reasonCode` | `string` | Deterministic causal code (`WATER_HYDRATION`, `SEED_SHRINE`, `WATER_SUPPRESSION`, `STABILITY_ZERO`, `WATER_AND_ENERGY_MET`, etc.) |
