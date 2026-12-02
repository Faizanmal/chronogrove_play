# Chronogrove — Puzzle Balance & Crown Threshold Calibration Analysis

**Version:** `1.0.0` (Phase 04)  
**Audit Scope:** Original 3 Phase 03 daily puzzles + all 103 Phase 04 generated catalogue puzzles

---

## 1. The Empirical Discovery on the Original 3 Daily Puzzles

Running `cli.py analyze` (authoritative TypeScript simulation gateway + hybrid solver) on the three hand-authored Phase 03 puzzles surfaced a critical game-balance finding:

| Puzzle ID | Grid / Horizon | AP Budget | Min AP Used | Distinct Strategies Found | Best Verified Score | Global 3-Crown (`8500`) Attainable? |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| `daily-01-parched-terrace` | `R=2`, `6` ticks | `6` | `2` | `154` | **`6657`** | **No** (`-1843` gap) |
| `daily-02-emberwind-ridge` | `R=2`, `8` ticks | `8` | `3` | `125` | **`7468`** | **No** (`-1032` gap) |
| `daily-03-split-meridian` | `R=3`, `8` ticks | `10` | `6` (verified ref) | `2` (verified ref) | **`5326`** | **No** (`-3174` gap) |

### Root Cause
In `ScoringSystem` (`0..10000` fixed-point scale):
- **Vegetation (`750` max)** and **Biodiversity (`1000` max)** are normalized across **all active tiles** on the board.
- On arid, volcanic, freezing, or short-horizon (`4..8` tick) crisis maps, tiles cannot physically convert from `Rock`/`Permafrost`/`Ash` into mature `Forest` + `Wildlife` within `6..8` ticks.
- Consequently, even optimal play on compact crisis maps mathematically caps below `8500`.

---

## 2. Catalogue-Wide Confirmation (103 Verified Puzzles)

Across all **103** verified puzzles in `content/manifests/catalogue.manifest.json`:
- **Best verified raw score:** min `4943`, median **`6536`**, max `8231`.
- **Calibrated crown mode (`calibrated_v1`):** **`103 / 103` (100%)** required per-puzzle crown calibration to keep 3-Crown rewards honestly attainable without distorting the underlying simulation scoring math.

---

## 3. Architectural Solution: Versioned Per-Puzzle Crown Calibration (`calibrated_v1`)

Instead of inflating simulation scores or breaking Phase 03 golden fixtures:
1. **Raw Authoritative Score Preserved:** `SimulationEngine` continues to compute the exact deterministic `0..10000` `totalScore` across C# and TypeScript.
2. **Per-Puzzle `crownThresholds` Metadata:** Every published puzzle in `content/puzzles/<id>.json` and `content/manifests/catalogue.manifest.json` includes explicit, server-verified `crownThresholds`:
   - `mode`: `"calibrated_v1"` (or `"global"` when `bestKnownScore >= 8500`)
   - `crown1`: `min(4500, round(bestKnownScore * 0.72))`
   - `crown2`: `min(6800, round(bestKnownScore * 0.88))`
   - `crown3`: `min(8500, max(crown2 + 250, bestKnownScore - 50))`
3. **Quality Gate Enforcement (`QG_UNATTAINABLE_CROWN_TIER`):** No puzzle can pass publication unless at least one verified winning solution actually achieves `>= crown3`, and `crown1 < crown2 < crown3` strictly holds.

### Calibrated Thresholds for the Original 3 Daily Puzzles
- `daily-01-parched-terrace`: `1C=4500`, `2C=5858`, `3C=6607` (best verified `6657`)
- `daily-02-emberwind-ridge`: `1C=4500`, `2C=6572`, `3C=7418` (best verified `7468`)
- `daily-03-split-meridian`: `1C=3835`, `2C=4687`, `3C=5276` (verified ref `5326`)

---

## 4. AP Slack & Anti-Triviality Guard

- `daily-01-parched-terrace` (`minApUsed=2/6`) and `daily-02-emberwind-ridge` (`minApUsed=3/8`) show generous AP slack for introductory play, while high-tier generated puzzles (`Master`/`Legendary`) enforce tighter AP budgets and multi-system coupling.
- Adversarial playtester results across all `103` published puzzles confirm `max(randomWinRate) = 0.000` and `median(greedyWinRate) = 0.000`.
