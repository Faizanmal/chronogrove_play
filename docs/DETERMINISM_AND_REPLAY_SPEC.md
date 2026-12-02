# CHRONOGROVE — Cross-Language Determinism & Replay Verification Specification

**Document Status:** Phase 02A Corrected Baseline Specification (`HashVersion: 1`, `RulesVersion: 1.0.0`)  
**Runtimes Covered:**
- Client: Unity C# (.NET Standard 2.1) in `unity/Assets/Chronogrove/Shared/` & `unity/Assets/Chronogrove/Simulation/`
- Server: Devvit TypeScript (Node.js 24+) in `src/shared/simulation/`

---

## 1. Core Security & Correctness Principle

**Never trust a client-supplied score, victory boolean, or telemetry summary.**

The client submits only `{ puzzleId, rulesVersion, actions[], mode, parentSolutionId?, clientStateHash? }`. The Devvit TypeScript backend loads the authoritative `PuzzleDefinition`, validates every action strictly, replays the full sequence from tick `0` to `T`, computes the authoritative `SimulationResult` and `FinalResultHash`, and rejects any invalid, non-winning, or incomplete-engine submission.

---

## 2. Fixed-Point & Integer Arithmetic Correctness

- **State Representation:** Signed 32-bit integers (`int` in C#, safe integer verified within `[-2147483648, 2147483647]` in TypeScript). Fixed-point scale `SCALE = 1000`.
- **Checked / Widened Intermediate Arithmetic:**
  - Ordinary gameplay math MUST NEVER silently wrap around `int32`.
  - `FixedPointMath.MulDiv(int a, int b, int divisor)` computes `(long)a * (long)b / (long)divisor` in C# and `BigInt(a) * BigInt(b) / BigInt(divisor)` (or checked safe-integer exact math within `Number.MAX_SAFE_INTEGER = 2^53 - 1`, since `int32 * int32 <= 2^62` — using `BigInt` guarantees zero precision loss for all `int32` pairs!) then checks that the result fits in `int32` (throwing/failing deterministically on overflow).
  - **Division by Zero:** Explicitly guarded—`DivTrunc(a, 0)` and `MulDiv(a, b, 0)` throw a deterministic `DivideByZero` exception (or use explicit documented zero-denominator formulas).
  - **Truncation Toward Zero:** Both C# `long / long` and JS `BigInt / BigInt` truncate strictly toward zero on negative dividends!
  - **Intentional `uint32` Wraparound:** Isolated exclusively inside `DeterministicRng` (Mulberry32).

---

## 3. Seeded PRNG Specification (Mulberry32)

Exact unsigned 32-bit Mulberry32:
- `state = (state + 0x6D2B79F5) mod 2^32`
- `t = state`
- `t = ((t ^ (t >>> 15)) * (t | 1)) mod 2^32`
- `t = (t ^ (t + (((t ^ (t >>> 7)) * (t | 61)) mod 2^32))) mod 2^32`
- `output = (t ^ (t >>> 14)) mod 2^32`

### Independently Verified Conformance Vectors (First 5 `NextUInt32()` Outputs)

| Seed | Output 1 | Output 2 | Output 3 | Output 4 | Output 5 |
|---|---|---|---|---|---|
| `123456789` | `1107202814` | `4169434471` | `3372958138` | `885470128` | `1301683845` |
| `0` | `1144304738` | `1416247` | `958946056` | `627933444` | `2007157716` |
| `4294967295` (`0xFFFFFFFF`) | `3850105811` | `813802916` | `3073704848` | `4054706436` | `3630262831` |

- **Bounded Integer `NextInt(int maxExclusive)`:** If `maxExclusive <= 0`, throw deterministic `ArgumentOutOfRangeException` / `RangeError`. If `maxExclusive == 1`, still advance RNG state once and return `0` (consistent consumption!). Otherwise return `(int)(NextUInt32() % (uint)maxExclusive)`.

---

## 4. Versioned Canonical Serialization & SHA-256 Hashing (`HashVersion = 1`)

### Formatting & Delimiter Safety Rules
1. **Restricted Identifier Grammar:** Every string identifier (`puzzleId`, `rulesVersion`, `eventId`, `objectiveId`, `synergyId`) MUST match `^[A-Za-z0-9._-]{1,64}$`. Because `|`, `,`, `;`, `:`, and whitespace are forbidden in identifiers, pipe/comma delimiters are **100% unambiguous**.
2. **Culture-Independent Integer Formatting:**
   - C# MUST format all integers with `CultureInfo.InvariantCulture` (base-10, `-` prefix for negatives, no thousands separators).
   - Unsigned `uint32` (`rngState`, `seed`) formatted as base-10 unsigned (`0..4294967295`).
   - Booleans formatted strictly as `0` (false) or `1` (true).
3. **Byte Encoding & Digest:** Exact UTF-8 bytes (no BOM, no trailing newline) hashed with **SHA-256** → 64-character lowercase hexadecimal string.
4. **Zero Arbitrary Iteration Order:** Arrays are always sorted canonically (`tiles` by `(r, q)`, `inventory` by `structureType` ascending, `events` by `(tick, id)` ascending, `synergies` sorted lexicographically by ASCII code point).

### Four Canonical Digest Formats

1. **Puzzle Definition Digest (`CG_PUZZLE_V1`):**
   ```
   CG_PUZZLE_V1|<rulesVersion>|<puzzleId>|<radius>|<totalTicks>|<maxAP>|<seed>|<initEnv>|<inventoryEntries>|<initialTiles>|<events>|<objectives>
   ```
2. **Planning State Digest (`CG_PLAN_V1`):**
   ```
   CG_PLAN_V1|<rulesVersion>|<puzzleId>|<puzzleDigest>|<remainingAP>|<nextEntityId>|<inventoryEntries>|<actionCount>|<tiles>
   ```
3. **Simulation State Digest (`CG_SIM_V1`):**
   ```
   CG_SIM_V1|<rulesVersion>|<puzzleId>|<puzzleDigest>|<tick>|<remainingAP>|<nextEntityId>|<inventoryEntries>|<env>|<flags>|<synergies>|<tiles>
   ```
   - `<env>` = `<baseTemp>,<windDir>,<windSpeed>,<sunlight>,<precip>,<evap>,<ash>,<rngState>`
   - `<flags>` = `<anySettlementCollapsed>,<anyHazardBreach>,<isCompleteEngine>`
   - Each `<tile>` = `<index>,<q>,<r>,<elevation>,<biome>,<structureId>,<structureType>,<structureOwnership>,<structureRotation>,<structureIntact>,<paidApCost>,<water>,<moisture>,<generatedEnergy>,<allocatedEnergy>,<previousTickEnergy>,<fertility>,<temperature>,<fire>,<blight>,<biodiversity>,<storedWater>,<stability>,<monolithStreak>`
4. **Final Result Digest (`CG_RESULT_V1`):**
   ```
   CG_RESULT_V1|<rulesVersion>|<puzzleId>|<puzzleDigest>|<isCompleteEngine>|<victory>|<crowns>|<totalScore>|<baseVictory>,<efficiency>,<biodiversity>,<vegetation>,<infrastructure>,<synergy>|<finalStateHash>
   ```

### Hash-Version Migration Behavior
- Every serialized record stores `hashVersion` (starting at `1`) and `rulesVersion` (`"1.0.0"`).
- Any breaking change to canonical field layout increments `hashVersion` (`V1` → `V2`) with a new prefix (`CG_SIM_V2`).
- Archived replays remain verifiable against their recorded `(hashVersion, rulesVersion)` pair; incompatible legacy versions are cleanly flagged rather than silently mismatched.

---

## 5. Replay Serialization & Shared Fixture Infrastructure

- **Action Sequence Preservation:** Replays store the full committed `actions[]` sequence (`0..64` actions) without unsafe compaction. Undo/redo in the client replays from `P_0` over the committed prefix so client planning state and server replay are mathematically identical.
- **Shared Fixtures (`shared-fixtures/`):**
  - `shared-fixtures/schemas/`: Strict JSON Schemas (`puzzle-definition`, `action-sequence`, `planning-state`, `simulation-state`, `simulation-result`).
  - `shared-fixtures/golden/`: Independently reviewed foundational golden fixtures consumed by both C# EditMode tests and TypeScript `npm run test:unit`.
  - `shared-fixtures/invalid/`: Negative fixtures verifying deterministic rejection and exact `ActionErrorCode` parity across both runtimes.
