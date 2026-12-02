# Chronogrove — Verified Daily Content Catalogue

**Version:** `1.0.0` (Phase 04)  
**Manifest:** [`content/manifests/catalogue.manifest.json`](file:///j:/Hackathons/Devpost/play-chronogrove/content/manifests/catalogue.manifest.json)  
**Player-Facing Puzzles:** `content/puzzles/*.json` (`103` files — zero private solution leakage)  
**Private Validation Evidence:** `tools/puzzle_gen/private_evidence/*.evidence.json` (`103` files — kept strictly outside `content/`)

---

## 1. Catalogue Summary

- **Total Verified Distinct Puzzles:** **`103`**
- **Crisis Families Covered:** **`12 / 12`** (100% coverage)
- **Difficulty Tiers Covered:** **`5 / 5`** (100% coverage)
- **30-Day Launch Calendar:** **`30`** distinct scheduled days, including **`4`** weekly finale events (`Day 7, 14, 21, 28`), with zero back-to-back family repeats.
- **Emergency Fallback Pool:** **`14`** verified puzzles strictly disjoint from the 30-day launch calendar.
- **Branching WorldModifier Variants:** **`3 / 3`** validated variants (`Wet Monsoon`, `Solar Surge`, `Ashfall Winter`) re-verified through the authoritative simulator.
- **Zero-Leakage Security Audit:** **`108`** files checked across `content/`, **`0`** forbidden solution/solver keys leaked (`clean: true`), enforced continuously by [`src/server/__tests__/catalogueConformance.test.ts`](file:///j:/Hackathons/Devpost/play-chronogrove/src/server/__tests__/catalogueConformance.test.ts).
- **Cross-Language Bit-Identity:** All **`103 / 103`** published puzzles replayed identically in both **TypeScript (`Node.js`)** and **C# (`Chronogrove.Simulation` via `.NET SDK 8.0.318`)** with identical `puzzleDigest`, `victory=true`, `totalScore`, `finalStateHash`, and `finalResultHash`.

---

## 2. Distribution by Crisis Family (12/12 Families)

| Crisis Family | Verified Puzzles | Share |
| :--- | :---: | :---: |
| `storm_resilience` | `20` | `19.4%` |
| `flood` | `18` | `17.5%` |
| `energy_network` | `17` | `16.5%` |
| `wildfire` | `12` | `11.7%` |
| `blight` | `7` | `6.8%` |
| `habitat_fragmentation` | `5` | `4.9%` |
| `inter_island` | `5` | `4.9%` |
| `volcanic_ash` | `5` | `4.9%` |
| `combined_restoration` | `4` | `3.9%` |
| `freezing` | `4` | `3.9%` |
| `monolith_activation` | `4` | `3.9%` |
| `drought` | `2` | `1.9%` |
| **Total** | **`103`** | **`100.0%`** |

---

## 3. Distribution by Difficulty Tier (5/5 Tiers)

| Difficulty Tier | Verified Puzzles | Proxy Range |
| :--- | :---: | :---: |
| `Discovery` | `1` | `2.3` |
| `Explorer` | `17` | `2.7 – 4.3` |
| `Architect` | `21` | `4.4 – 6.1` |
| `Master` | `38` | `6.2 – 7.9` |
| `Legendary` | `26` | `8.0 – 10.0` |
| **Total** | **`103`** | **`2.3 – 10.0`** |

---

## 4. Runtime Content Artifacts & Separation Boundary

| Path | Audience | Contents |
| :--- | :--- | :--- |
| `content/puzzles/<puzzleId>.json` | Player / Devvit Server | `puzzle` definition + public `metadata` (`title`, `crisisFamily`, `dispatch`, `difficultyTier`, `crownThresholds`, `rulesVersion`, `puzzleDigest`) |
| `content/manifests/catalogue.manifest.json` | Devvit Server | Index of all 103 puzzles, digests, families, difficulty tiers, calibrated crowns, tags |
| `content/manifests/launch_calendar_30d.json` | Devvit Server | 30-day launch schedule (`days 1..30`) + 4 weekly finales |
| `content/manifests/emergency_fallbacks.json` | Devvit Server | 14 disjoint emergency fallback puzzles |
| `content/manifests/world_variants.json` | Devvit Server | 3 verified WorldModifier branching variants |
| `tools/puzzle_gen/private_evidence/*.evidence.json` | Offline / CI Only | `verifiedSolutions`, `solverStatus`, `progressiveHints`, `paretoCount`, `playtest`, `fingerprint` |
