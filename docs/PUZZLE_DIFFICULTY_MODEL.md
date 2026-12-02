# Chronogrove — Multidimensional Puzzle Difficulty Proxy Model

**Version:** `1.0.0` (Phase 04)  
**Implementation:** [`tools/puzzle_gen/puzzle_gen/intelligence.py`](file:///j:/Hackathons/Devpost/play-chronogrove/tools/puzzle_gen/puzzle_gen/intelligence.py)

---

## 1. Epistemic Honesty: Proxy vs Human Telemetry

Until real players playtest Chronogrove inside `r/play_chronogrove_dev`, **no offline model can claim calibrated human difficulty**. This model computes a transparent, reproducible **multidimensional difficulty proxy** (`proxyScore` in `[1.0, 10.0]`) derived strictly from authoritative simulation features, solver search statistics, and adversarial bot win rates.

Once live telemetry is collected in Phase 08+, each tier's boundaries and feature weights can be recalibrated against empirical solve rates and median attempt counts without changing the deterministic simulation rules.

---

## 2. Feature Vector & Weights

| Feature | Definition | Range | Contribution |
| :--- | :--- | :--- | :--- |
| **AP Tightness** | `minApUsed / maxAP` (from best/shortest verified solution) | `[0.0, 1.0]` | Higher ratio → tighter resource budget |
| **Action Depth** | Minimum number of actions among verified winning solutions | `1..6` | Deeper mandatory chain → higher cognitive load |
| **Board Scale** | Hex grid radius `R` (`19..91` tiles) and horizon `totalTicks` (`4..12`) | `R=2..4`, `T=4..12` | Larger spatial & temporal horizon |
| **System Coupling** | Distinct environmental subsystems triggered (`Water`, `Energy`, `Climate`, `Terrain`, `Ecology`, `Settlement`) | `1..6` | Cross-domain cascades increase planning depth |
| **Zero-Action Collapse Margin** | Number of failed objectives + collapsed settlements under 0 actions | `1+` | Measures baseline crisis severity |
| **Adversarial Bot Resistance** | `1.0 - greedyWinRate` and `1.0 - randomWinRate` | `[0.0, 1.0]` | Puzzles trivial to greedy heuristics score lower |

---

## 3. Tier Mapping & Empirical Catalogue Distribution (103 Verified Puzzles)

| Difficulty Tier | Proxy Range | Verified Count | Observed Min | Observed Median | Observed Max | Typical Role |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **Discovery** | `< 2.5` | **1** | `2.3` | `2.3` | `2.3` | Onboarding / Day 1 gentle introduction |
| **Explorer** | `2.5 – 4.3` | **17** | `2.7` | `3.8` | `4.3` | Early-week / accessible daily challenges |
| **Architect** | `4.4 – 6.1` | **21** | `4.4` | `5.7` | `6.1` | Core mid-week strategic puzzles |
| **Master** | `6.2 – 7.9` | **38** | `6.2` | `6.8` | `7.9` | High-coupling multi-system challenges |
| **Legendary** | `>= 8.0` | **26** | `8.0` | `9.2` | `10.0` | Weekly finales & flagship crisis boards |
| **Total** | `1.0 – 10.0` | **103** | `2.3` | `6.6` | `10.0` | All 5 tiers represented |

---

## 4. Known Limitations & Phase 08 Calibration Plan

- Only **1** `Discovery`-tier puzzle passed the strict non-triviality + strategic diversity gate (`>= 2` distinct strategies with `0` random-bot wins), because very small `R=2, T=4` boards tend to either be trivially solved or collapse before two distinct strategies diverge. Adding curated tutorial/Discovery templates with explicit 2-path symmetry is a straightforward Phase 08 polish item.
- All `103` puzzles had `randomWinRate = 0.000`, confirming zero accidental random-click solves across every tier.
