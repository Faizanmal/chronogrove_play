# CHRONOGROVE — Simulation Mathematical Invariants

**Document Status:** Phase 03 Verified (`1,000` seeded property scenarios + `22` Phase 03 golden fixtures, `0` violations)

---

## 1. Conservation Equations (Enforced Every Tick by `SimulationInvariantValidator`)

### 1.1 Global Liquid & Stored Water Conservation (`WaterLedger`)
For every tick $t \in \{1, \dots, T\}$:

$$W_{\text{liquid}}^{\text{final}} + W_{\text{stored}}^{\text{final}} = W_{\text{liquid}}^{\text{init}} + W_{\text{stored}}^{\text{init}} + W_{\text{extGen}} + W_{\text{rain}} - W_{\text{evap}} - W_{\text{overflow}}$$

- **Internal Transfers:** Double-buffered `deltaWater[]` guarantees $\sum_i \Delta W_i = 0$ on every sub-iteration.
- **Cistern Transfers:** Release and absorption shift equal integer quantities between `water` and `storedWater`, keeping $W_{\text{liquid}} + W_{\text{stored}}$ strictly invariant.
- **Soil Moisture:** `moisture` (`0..1000`) is a normalized soil-saturation metric, intentionally excluded from liquid volume accounting.

### 1.2 Global Energy Conservation (`EnergyLedger`)
For every tick $t \in \{1, \dots, T\}$:

$$E_{\text{allocated}} + E_{\text{surplus}} = E_{\text{generated}}, \quad 0 \le E_{\text{allocated}} \le E_{\text{generated}}$$

- **Proportional Brownout:** For any connected component with $G < D$, consumer $k$ with demand $d_k$ receives $\lfloor \frac{d_k \cdot G}{D} \rfloor$ via widened 64-bit integer `MulDiv`, and the exact remainder $R = G - \sum_k a_k$ is distributed `+1` in ascending canonical `tileIndex` order.

---

## 2. Bounded Domain Invariants

- `remainingAP`: `[0, maxAP]`; all `inventory[structureType] >= 0`.
- `water`: `[0, 2000]`; `storedWater`: `[0, 1500]`; `moisture`, `fertility`, `fire`, `blight`, `biodiversity`, `stability`: `[0, 1000]`.
- `generatedEnergy`, `allocatedEnergy`, `previousTickEnergy`: `[0, 2000]`.
- `temperature`: `[-300, 600]` (tenths of °C).
- `Void` Isolation: Any `Void` tile without an intact `SkyBridge` has `water == moisture == fire == blight == biodiversity == 0`.
- `Score`: Failed runs (`victory == false`) ALWAYS produce `totalScore == 0, crowns == 0`. Winning runs produce `totalScore ∈ [4000, 10000]` with component caps `4000 + 2500 + 1000 + 750 + 750 + 1000 = 10000`.
