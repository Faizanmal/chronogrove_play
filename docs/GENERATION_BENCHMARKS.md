# Chronogrove — Offline Generation & Verification Benchmarks

**Version:** `1.0.0` (Phase 04)  
**Environment:** Windows 11, Node.js `v26.13.1`, Python `3.13.11` (`tools/puzzle_gen/.venv`), Unity `.NET SDK 8.0.318` (Release JIT)

---

## 1. Persistent Simulation Gateway (`tools/sim-gateway.ts`) Throughput

Measured during the primary 260-candidate offline catalogue build (`cli.py build-catalogue --target 100 --max-attempts 260 --no-resume`):

| Metric | Measured Value |
| :--- | :---: |
| **Batched IPC Requests (`evaluateBatch`)** | `19,850` |
| **Total Authoritative TS Evaluations** | `174,281` |
| **Total Wall Time (Gateway IPC + Sim)** | `396.1 s` |
| **Pure TypeScript Simulation Time** | `344.5 s` |
| **JSONL IPC Serialization/Pipe Overhead** | `51.7 s` (`13.0%`) |
| **Mean Wall Time per Authoritative Eval** | **`2.273 ms / eval`** |
| **Throughput** | **`~440 authoritative evals / sec`** (single-process Node.js) |

---

## 2. Full Catalogue Generation Run Summary (103 Verified Puzzles)

| Run Stage | Candidates Evaluated | Accepted | Rejected | Authoritative Evals | Wall Time |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Stage 1: Primary Balanced Sweep** | `260` | `89` | `171` | `174,281` | `415.1 s` |
| **Stage 2: Targeted Coverage Top-Up** (`freezing`, `monolith_activation`, `Discovery`, `drought`) | `118` | `14` | `104` | `125,054` | `123.5 s` |
| **Combined Offline Pipeline Total** | **`378`** | **`103`** | **`275`** | **`299,335`** | **`538.6 s` (`8.98 min`)** |

### Accepted-Puzzle Solver Distribution (`103` Puzzles)
- **Solver Time (`solveMs`):** min `562.7 ms`, median **`1,741.7 ms`**, max `10,425.0 ms`
- **Primary Sweep Solver Latency (all 260 candidates):** median `1,397.9 ms`, P95 `2,370.3 ms`
- **Evaluations per Accepted Puzzle:** min `187`, median **`892`**, max `2,129`

### Rejection Reason Breakdown (Multi-Reason Gate; `275` Rejected Candidates)

| Quality Gate Rejection Code | Stage 1 (`171` rej) | Stage 2 (`104` rej) | Combined Occurrences |
| :--- | :---: | :---: | :---: |
| `QG_INSUFFICIENT_STRATEGIC_DIVERSITY` | `139` | `47` | **`186`** |
| `QG_UNATTAINABLE_CROWN_TIER` | `131` | `47` | **`178`** |
| `QG_NO_VERIFIED_SOLUTION_EXHAUSTED` | `128` | `47` | **`175`** |
| `QG_DUPLICATE_TOPOLOGY` | `41` | `57` | **`98`** |
| `QG_NO_VERIFIED_SOLUTION_TIMEOUT` | `3` | `0` | **`3`** |

---

## 3. Cross-Language Replay & Fuzzer Benchmarks

| Workload | Runtime | Volume | Measured Wall Time |
| :--- | :--- | :--- | :---: |
| **Extended Property Fuzzer** (`6/8/10/12` ticks) | TypeScript (`Node.js`) | `5,000` scenarios (`45,000` ticks) | **`8,249.5 ms`** (`0.183 ms/tick`) |
| **Published Catalogue Authoritative Replay** | TypeScript (`Node.js`) | `103` puzzles + leakage scan | **`1,173.3 ms`** (`10.4 ms/puzzle`) |
| **Published Catalogue + All Golden Conformance** | C# (`.NET 8.0.318` Release) | `140` tests (`103` catalogue + `37` golden/invalid) | **`2,056.8 ms`** (`19.9 ms/puzzle` incl. JSON parse) |
| **Python Generator Test Suite (`pytest`)** | Python `3.13.11` + TS Gateway | `8` tests (incl. CP-SAT & exhaustive proof) | **`12.54 s`** |
