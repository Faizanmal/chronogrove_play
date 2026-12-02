# CHRONOGROVE — The World We Make
## Master Game Design Document (GDD)

**Document Status:** Phase 01 Baseline Specification  
**Target Platform:** Reddit Devvit Web (`play-chronogrove`) + Unity Web (`6000.6.10f1`, URP)  
**Target Competition:** Reddit's Game of the Day 2026 Hackathon — *Best Daily Game*  
**Tagline:** *Solve today. Shape tomorrow. Build forever.*

---

## 1. Executive Game Concept

**Chronogrove** is a daily collaborative world-building strategy puzzle played natively inside Reddit posts.

Long ago, a cataclysm known as **The Fracture** shattered a lush, unified world into an archipelago of floating sky-islands held aloft by ancient resonant stone. Every day, a new environmental or civilization crisis strikes a sector of the subreddit's shared archipelago—droughts parch terraced farms, monsoon surges threaten cliffside settlements, wildfires race across dry canopies, or ancient energy conduits fail.

Players step into the role of **Worldkeepers**. Given a compact floating-island diorama, a curated set of structural and terraforming tools, and a deterministic timeline, players must engineer a self-sustaining **chain reaction** that stabilizes the island before the crisis peaks.

Once solved, a player's solution becomes part of the subreddit's living ecosystem:
- Players can share spoiler-free **Solution DNA** cards into Reddit comments.
- Players can inspect, replay, fork, and optimize each other's blueprints through **Solution Remix** with full creator ancestry.
- Players vote in the **World Council** on how today's victory reshapes the archipelago—directly altering the terrain, climate, and crises their subreddit faces tomorrow.

---

## 2. Unique Selling Proposition (USP)

Most daily games are solitary, ephemeral word/number grids whose state vanishes at midnight. Chronogrove fuses three proven engagement engines into a single Reddit-native experience:

1. **Tactile 3D Chain-Reaction Toybox:** Placing a single aqueduct or wind turbine triggers cascading, visually readable transformations—dry cracks flood with turquoise water, dormant seeds bloom into emerald groves, waterwheels spin up ancient beacons, and wildlife migrates across restored habitats.
2. **One Day, Many Futures (Branching Subreddit Persistence):** Every subreddit running `play-chronogrove` evolves its own distinct floating archipelago. Solving today's crisis unlocks a community vote that permanently mutates future puzzles and world chronicle history.
3. **Collaborative Solution Remixing:** Rather than hiding strategies or flattening everyone to a single binary pass/fail, Chronogrove turns Reddit's comment-and-iterate culture into a core game mechanic—players can fork a peer's valid solution, shave off two structures or trigger a rare ecological synergy, and earn attribution in a visible genealogy tree.

---

## 3. Target Audience & Player Motivations

### Primary Audience
- **Daily Puzzle Enthusiasts (Wordle, Mini Metro, Dorfromantik, Into the Breach fans):** Seek a 3–8 minute daily mental ritual with crisp rules, zero paywalls, and a high skill ceiling.
- **Reddit Community Regulars:** Enjoy shared daily threads, comparing spoiler-free result grids, debating optimal strategies, and contributing to collective subreddit lore.
- **Cozy Strategy & Systems Tinkerers:** Love watching miniature worlds come alive through interlocking ecological and mechanical systems.

### Core Player Motivations (Bartle / Quantic Foundry Alignment)
- **Mastery & Optimization:** Finding not just *a* valid solution, but an elegant 3-Crown solution with minimal resources and maximum ecological synergy.
- **Creativity & Self-Expression:** Multiple valid strategies per day (e.g., hydro-centric vs. solar-ecological builds) allow personal playstyles.
- **Community Belonging:** Seeing one's subreddit's archipelago visibly heal over weeks, earning attribution when others remix your blueprint, and voting in the World Council.
- **Discovery:** Uncovering hidden environmental chain reactions (e.g., *Mist-Fed Moss*, *Steam-Powered Relay*) and attracting rare collectible **Grove Companions**.

---

## 4. Complete Core Gameplay Loop

### Micro-Loop (30 seconds – 2 minutes per attempt)
1. **Observe:** Inspect the floating island's crisis state (e.g., parched settlement, incoming wildfire front, dry spring) and the Timeline bar showing upcoming crisis pulses (Ticks 1–8).
2. **Plan & Place:** Select a structure or terrain tool from the bottom dock, hover over valid hex tiles (seeing live range/flow previews), rotate if directional, and place.
3. **Simulate:** Press **Simulate Timeline** to watch the island execute `T` deterministic ticks. Observe water flow, power propagation, vegetation bloom, and settlement resilience in real time (with `1x / 2x / Step` playback).
4. **Iterate:** If a settlement collapses or a wildfire breaches, press **Rewind to Plan** (preserving placements) or **Undo**, adjust structures, and re-simulate.

### Daily Loop (3 – 8 minutes per day)
1. **Feed Launch:** Tap the inline Reddit post card (`splash.html`), showing today's Crisis Title, World Health, and Streak.
2. **Solve:** Achieve all mandatory Victory Conditions and submit the verified action sequence to the Devvit backend.
3. **Celebrate & Inspect DNA:** Watch the island lock into its Restored State, receive a deterministic 4-pillar score, 1–3 Crowns, and a spoiler-free **Solution DNA** badge.
4. **Shape Tomorrow (World Council):** Cast a vote among 2–3 branching ecological/civilization directives for the next day.
5. **Explore & Remix:** Unlock the **Solution Gallery**, replay top or creative community blueprints, optionally fork one to beat its score on the **Remixed Leaderboard**, and share your Solution DNA in the Reddit thread.

### Meta-Loop (Weeks – Months)
- Subreddit archipelago expands and heals across **World Eras** (e.g., *Age of Embers → Age of Springs → Age of Canopies*).
- Daily streaks, **Rare Discoveries**, **Collectible Companions**, **Community Expeditions**, **Weekly Boss Crises**, and **Puzzle Forge** community-authored challenges.

---

## 5. First-Time Player Experience (FTUE)

**Design Mandate:** *The first meaningful action must require zero walls of text.*

1. **Zero-Friction Onboarding (First 15 Seconds):**
   - Day 1 / First-visit players open directly onto a compact, sun-lit floating island (`R = 3`, 19 tiles) with an active turquoise Mountain Spring at the top ridge and a thirsty Village 3 tiles below, separated by cracked dry soil.
   - A gentle pulsing highlight appears on the **Aqueduct** tool and the single connecting tile between the spring and village, with a 5-word prompt: *"Connect the spring to the village."*
2. **Immediate Payoff:**
   - Placing the first Aqueduct immediately previews a shimmering blue flow path.
   - A second pulsing prompt highlights **Simulate** (*"Run timeline"*).
   - Water rushes down the channel, cracked earth turns lush green, wildflowers pop up, and the village lantern lights up.
3. **Guided Escalation (Turns 2–3 of FTUE):**
   - A dry heatwave hits at Tick 5, drying out the shallow channel unless a **Waterwheel** or **Grove Shrine** stabilizes the flow. The player places 1–2 more pieces to achieve a full 3-Crown clear.
   - Total onboarding time: **under 60 seconds**, fully integrated into the live playable island. No multi-page modal tutorials.

---

## 6. Controls & Interaction Model

Designed touch-first for Reddit mobile WebViews while remaining crisp on desktop mouse/keyboard:

| Action | Mobile Touch | Desktop Mouse / Keyboard |
|---|---|---|
| Orbit Camera | 1-finger drag on void / 2-finger twist | Right-drag or `Q` / `E` |
| Pan Camera | 2-finger drag | Middle-drag or `WASD` / Arrow keys |
| Zoom | Pinch | Scroll wheel or `+` / `-` |
| Select Tool | Tap dock card | Click dock card or keys `1`–`6` |
| Place Structure | Tap tile (tap again to confirm on small screens if previewing) | Left-click tile |
| Rotate Structure | Tap Rotate button or tap placed tile | `R` key or right-click while placing |
| Remove Structure | Tap placed tile → Remove icon | Right-click placed tile or `X` |
| Inspect Tile | Long-press tile (300 ms) or Info mode | Hover tile (live inspector card) |
| Run / Pause Sim | Tap **Simulate** FAB | `Space` |
| Undo / Redo | Tap Undo/Redo icons | `Ctrl+Z` / `Ctrl+Y` |

---

## 7. Daily Session Structure

- **Rollover Time:** `00:00 UTC` daily (scheduled via Devvit Scheduler with idempotent fallback on first request).
- **Daily Post Cadence:** One official Daily Crisis post per subreddit per UTC day (plus optional pinned Weekly Boss post on Sundays).
- **Single-Player Viability:** Every daily crisis, World Council vote, Discovery, and World Chronicle milestone functions cleanly with **1 active player** (if only 1 player votes, their choice shapes tomorrow's world; community expedition bars scale dynamically to active subreddit population with a floor of `1`).
- **Session Resume:** Draft placements are cached locally in client memory/storage and can be resumed within the same day without losing progress.

---

## 8. Puzzle Mechanics, Resources & Construction Tools

### Core Island Properties (Per Hex Tile)
- **Elevation (`0..5`):** Governs gravity water flow, wind exposure, and wildfire uphill acceleration.
- **Biome / Surface:** `Void`, `Bedrock`, `AridSoil`, `FertileSoil`, `LushMeadow`, `Forest`, `Wetland`, `Scorched`, `Permafrost`, `VolcanicBasalt`, `AncientRuins`.
- **Dynamic Metrics (Fixed-point `0..1000`):** `Water`, `Moisture`, `Energy`, `Fertility`, `Hazard` (Fire/Frost/Lava/Blight intensity), `Biodiversity`.

### Action Economy
Each daily puzzle provides:
- **Action Points (AP):** Integer budget (typically `5..12 AP`) spent on placing structures or terraforming.
- **Tool Inventory Caps:** Optional per-tool stock limits (e.g., max 2 Wind Turbines) to prevent spam and encourage multi-system thinking.

### Construction Tools (Core Set)

| Tool | AP Cost | Primary Function | Key Chain Reactions |
|---|---|---|---|
| **Aqueduct** | 1 | Channels water across 1 hex (directional or 3-way junction), prevents evaporation loss | Enables downhill irrigation & hydro power |
| **Cistern** | 2 | Stores up to `1500` water; releases steadily during drought ticks | Buffers monsoon floods & survives heatwaves |
| **Waterwheel** | 2 | Converts flowing water (`>= 300`) into `400` Energy without consuming water | Hydro-to-Energy bridge; powers nearby relays |
| **Sun Spire** | 2 | Generates `350` Energy on sunny ticks (`+150` at Elevation `>= 3`); fails in storms/ash | Pairs with Cisterns/Batteries for night/storm ticks |
| **Wind Turbine** | 2 | Generates `300..500` Energy proportional to wind speed & elevation | Thrives in storms & winter blizzards |
| **Relay Pylon** | 1 | Extends Energy network radius by 2 hexes | Connects isolated power sources to settlements/pumps |
| **Seed Shrine** | 2 | Converts wet/moist soil (`Moisture >= 400`) into `Forest` within radius 1; boosts Biodiversity | Forests cool local temperature (`-2.0°C`), hold moisture, and attract wildlife |
| **Mist Condenser** | 2 | Requires `200` Energy; extracts `300` Water from humid/cool air | Energy-to-Water bridge on dry high-elevation islands |
| **Thermal Spire** | 3 | Uses `250` Energy or Volcanic heat to melt `Permafrost` and warm radius 1 (`+5.0°C`) | Counteracts Extreme Winter; creates steam mist near water |
| **Stone Barrier** | 1 | Blocks Wildfire spread, Lava flow, and Flood surges along hex edges | Cheap defensive routing & channel shaping |
| **Sky Bridge** | 2 | Spans 1 `Void` hex to connect separated floating islets for Water, Energy, and Wildlife | Solves Habitat Fragmentation & Inter-Island Connectivity |
| **Channel Carve** | 1 | Terraforming action: lowers tile elevation by 1 (min `1`) to redirect gravity water | Permanent terrain edit; unlocks natural river routing |

---

## 9. Environmental Systems & Daily Crisis Families

All 12 Daily Crisis Families run on the **exact same 10-phase deterministic simulation kernel**, differing only in initial board state, timeline event schedule, and available toolkits:

1. **Drought:** Zero rainfall, high evaporation (`-150` moisture/tick), heatwave pulse on Ticks 4–6.
2. **Flooding:** Monsoon surge (`+600` water from springs/rain); overflowing tiles erode structures unless diverted or stored in Cisterns.
3. **Energy Failures:** Ancient grid blackout; settlements require continuous Energy every tick despite fluctuating wind/sun.
4. **Wildfires:** Ignition sparks at Tick 2; fire spreads downwind and uphill across dry vegetation (`Moisture < 300`); quenched by water, mist, or Stone Barriers.
5. **Volcanic Instability:** Magma fissures emit heat and ash (reducing solar output) and slow lava flows; Thermal Spires can harvest volcanic heat for power.
6. **Habitat Fragmentation:** Disconnected islets house isolated wildlife species; Sky Bridges and Forest corridors must reach a contiguous habitat threshold.
7. **Resource Shortages:** Tight AP budget (`4–6 AP`) requiring clever multi-purpose chain reactions (e.g., 1 Waterwheel powering a Mist Condenser).
8. **Extreme Winter:** Temperature drops below `0°C`, freezing unheated water into ice (`Flow = 0`); Thermal Spires and Wind Turbines keep lifelines liquid.
9. **Invasive Species:** Blight vines spread across fertile tiles each tick, choking biodiversity; purified by energized Seed Shrines or isolated via Stone Barriers.
10. **Ancient Machinery Failures:** Dormant monoliths require simultaneous Water + Energy inputs to reactivate island stabilizers.
11. **Inter-Island Connectivity:** Multi-islet archipelago where resources (water on Islet A, wind on Islet B, settlement on Islet C) must be linked across Void gaps.
12. **Combined Civilization & Ecosystem Challenges (Weekly Bosses):** Multi-phase crises (e.g., *Volcanic Ash + Drought + Blackout*) over 10–12 ticks.

---

## 10. Scoring, Victory Conditions, Failure & Recovery

### Victory Conditions (Per Puzzle)
Every daily puzzle defines 2–4 explicit deterministic goals evaluated at the final tick `T` (or maintained across all ticks `1..T`):
- **Mandatory Settlement Goal:** e.g., *All Settlements maintain `Stability >= 800` at Tick `T` and never drop to `0`.*
- **Mandatory Ecological Goal:** e.g., *Restore `>= 6` Lush/Forest tiles* or *Zero active Wildfire tiles at Tick `T`.*
- **Optional Bonus Objective:** e.g., *Connect both Wildlife Habitats* or *Trigger 1 Ecological Synergy.*

### Deterministic Scoring Formula (`0..10000` Integer Points)
Only verified winning solutions from a complete simulation engine receive a ranked score (unsuccessful runs receive `0` points and `0` crowns; balance coefficients are versioned under `RuleSetVersion`):
- **Base Victory:** `4,000` pts
- **Efficiency Bonus (max `2,500` pts):** `clamp((remainingAP * 2500) / maxAP, 0, 2500)` (`2500` if `maxAP == 0`).
- **Biodiversity (max `1,000` pts):** `clamp((sumBiodiversityActiveTiles * 1000) / (activeTileCount * 1000), 0, 1000)`.
- **Vegetation Restoration (max `750` pts):** `clamp((lushForestWetlandCount * 750) / activeTileCount, 0, 750)`.
- **Infrastructure Preservation (max `750` pts):** `clamp((intactStructures * 750) / totalStructures, 0, 750)`.
- **Unique Environmental Synergies (max `1,000` pts):** `clamp(uniqueSynergyCount * 250, 0, 1000)`.

### Crown Rating
- **1 Crown:** Valid Victory (`>= 4,000` pts)
- **2 Crowns:** Strong Solution (`>= 6,800` pts)
- **3 Crowns:** Master Worldkeeper (`>= 8,500` pts)

### Explainability, Causal History & Before/After Replay
- **Tile-Level Causal History:** Every tile records per-tick inflows, outflows, and state-transition causes so players can tap any tile after a simulation and see *why* it thrived, dried out, or caught fire.
- **Before-and-After Restoration Replay:** Victory screens include a one-tap toggle comparing the Tick-0 Crisis State against the Tick-T Restored State so players can savor their chain reaction's transformation.
- **Transparent Demo / Mock Labeling:** Whenever running offline or with local mock data (Editor / fallback practice), the HUD displays a clear, unmistakable **`LOCAL DEMO`** badge so demonstration data is never confused with live subreddit state.
- **Early Actual-Game Web Compatibility Verification:** A real Chronogrove vertical-slice WebGL build is verified on `r/play_chronogrove_dev` at Phase 08 before late-stage feature expansion.

### Failure & Recovery Mechanics
- **Zero Punitive Lockout:** Failing a simulation never ends the player's daily attempt. Players can rewind to planning mode, inspect the exact tick where failure began (via a red marker on the Timeline Scrubber), and adjust freely.
- **Adaptive Hint System (Spoiler-Safe):** After 3 failed simulations, an optional **Worldkeeper Whisper** button offers a non-spoiler conceptual nudge (e.g., *"Water evaporates on arid soil—try shading it with a Forest or routing via Aqueduct"*). Using hints does not disqualify completion, though it is noted on the player's private stats.

---

## 11. Difficulty Progression & Long-Term Sustainability

- **Weekly Rhythm:**
  - **Monday:** Accessible single-system crisis (`R = 3`, 6 ticks) — ideal entry point for new players.
  - **Tuesday–Wednesday:** Two-system synergy crises (e.g., Hydrology + Energy).
  - **Thursday–Friday:** Multi-hazard spatial crises (e.g., Wildfire + Wind, Winter + Elevation).
  - **Saturday:** Open-ended optimization sandbox (generous AP, high skill ceiling for Remix wars).
  - **Sunday:** **Weekly Environmental Boss** (`R = 4–5`, 10–12 ticks, multi-islet).
- **Procedural + Validated Pipeline:** Python offline generator + OR-Tools CP-SAT solver produces verified 30-day rolling schedules with guaranteed solvability, >= 2 distinct strategy archetypes per puzzle, and curated fallback packs.

---

## 12. Community Participation, Solution Remix & Branching World

### Solution Remix Mechanics
1. **Spoiler Protection:** The **Solution Gallery** is locked behind a spoiler veil until the player either:
   - Submits their own **Independent** winning solution, OR
   - Explicitly taps **"Unlock Gallery (Remix Mode)"**, which marks subsequent submissions for that day as **Remixed** rather than Independent.
2. **Inspect & Replay:** Any public solution can be loaded into the 3D island and played back tick-by-tick.
3. **Fork & Improve:** Tapping **Remix** copies the solution's placements into the player's planning board with `parentSolutionId` recorded.
4. **Genealogy & Attribution:** Submitting a modified winning solution records `{ parentSolutionId, rootSolutionId, rootAuthor, generationDepth, scoreDelta }`. Original creators earn **Mentor Sparks** when others fork their blueprint.
5. **Dual Leaderboards:**
   - **Independent Board:** Pure self-solved runs.
   - **Remix Innovation Board:** Ranked by score and improvement delta over parent, always crediting `remixed from u/<parent>`.

### Branching World Evolution (World Council)
- Every solved daily crisis presents **2–3 World Council Directives** tied to the day's outcome.
- Example after a Flood crisis:
  - **Option A — Build Sky Cisterns:** Next 3 days gain `+200` starting Water Reserve, but higher Energy demand.
  - **Option B — Open the Floodplains:** Next 3 days gain `+2` Fertile Soil tiles and higher Biodiversity potential, but increased Invasive Blight risk.
- At `00:00 UTC` rollover, the winning option commits permanently to the subreddit's `WorldState` and writes an entry to the **World Chronicle**.

---

## 13. Narrative Structure, Discoveries & Progression

- **Environmental Storytelling:** No long dialogue walls. Each day features a 1-sentence **Crisis Dispatch** (e.g., *"The Ember Winds have reached the Sunken Orchard."*) and a 1-sentence **Chronicle Epilogue** reflecting the community's winning vote.
- **Rare Discoveries (Hidden Synergies):** 18+ deterministic cross-system combos (e.g., placing a `ThermalSpire` adjacent to `Water >= 500` creates *Geothermal Mist*, hydrating all 6 neighbors without Aqueducts). First discovery unlocks a Codex card and a subreddit-wide badge.
- **Original Collectible Companions:** Stylized miniature spirit creatures (e.g., *Dewling*, *Sparkmoth*, *Mossback*, *Emberfin*) that physically inhabit the player's island diorama once unlocked via ecological milestones and react happily during restoration animations.
- **Progression:** Worldkeeper Rank (XP from daily solves, streaks, discoveries, and remixes), cosmetic island skybox/lantern themes, and subreddit flair hooks (where permitted).

---

## 14. Accessibility Requirements

- **Colorblind-Safe Indicators:** Every resource and hazard uses distinct **iconography + shape + pattern** in addition to color (e.g., Water = blue + droplet + animated ripples; Energy = gold + lightning + pulsing rings; Fire = orange + flame icon + rising embers).
- **Legible Typography:** Minimum `14px` equivalent on mobile viewports, high-contrast (`>= 4.5:1` WCAG AA) HUD cards.
- **Reduced Motion Mode:** Toggles camera sway, particle intensity, and instant-snap tile transitions.
- **One-Handed Mobile Ergonomics:** All primary actions (Tool Dock, Rotate, Undo, Simulate) sit in the bottom 30% thumb zone.
- **Audio Independence:** All state changes have clear visual cues; audio defaults to respectful volume with one-tap mute.

---

## 15. Explicit Gameplay Anti-Patterns (What Chronogrove Must NEVER Do)

1. **No Unreadable Simulation Chaos:** If a player cannot tell *why* a tile dried out or burned, the UI has failed. Every tile inspector must show exact numeric inflows/outflows.
2. **No Single-Solution Pixel Hunting:** Daily puzzles must NEVER have only one rigid tile permutation. The puzzle generator must verify at least 2 distinct strategic approaches.
3. **No Pay-to-Win or Energy Timers:** Zero microtransactions, zero "wait 4 hours to retry" gates, zero external paid API dependencies for core play.
4. **No Spoiler Leakage:** Community solutions and remix codes must never auto-expand before the player solves or opts into Remix Mode.
5. **No Multiplayer Deadlock:** Never require `N > 1` players to progress the world, unlock the council, or complete a daily post.
6. **No Disconnected Minigames:** Every crisis family must obey the same core rules of Water, Energy, Ecology, and Terrain.

---

## 16. Three Fully Specified Example Daily Puzzles

> **Verification Status Note (Phase 02A):** All strategies listed below are **Candidate Solutions** pending mathematical verification against the complete 10-phase environmental simulation kernel in Phase 03. All biome predicates use explicit biome membership sets (`LushBiomes = { LushMeadow, Forest, Wetland }`) rather than numeric enum comparisons.

### Example Puzzle 1 (FTUE / Monday): *"The Parched Terrace"* — Drought Crisis

- **Board Topology:** `R = 3` canonical hex grid (`37` total cells: `19` active terrain cells for `dist <= 2` + `18` outer-ring `Void` cells at `dist == 3`).
- **Initial Environment:** `baseTemperature = 280` (`28.0°C`), `windDirection = 0`, `windSpeed = 150`, `sunlight = 900`, `precipitation = 0`, `evaporationRate = 80`, `ashDensity = 0`, `seed = 1001`.
- **Initial Key Tiles (all remaining active tiles: Elev `1`, `AridSoil`, `moisture = 100`, `fertility = 200`):**
  - `(0, -2)` Elev `3`, `Bedrock`, immutable `AncientSpring` (`springOutput = 600` Water/tick), `moisture = 400`, `fertility = 200`.
  - `(0, -1)` Elev `2`, `AridSoil`, `moisture = 150`, `fertility = 300`.
  - `(-1, 0)` Elev `2`, `AridSoil`, `moisture = 100`, `fertility = 250`.
  - `(1, -1)` Elev `3`, `FertileSoil`, `moisture = 200`, `fertility = 450` (high sunlit ridge, satisfies Sun Spire `elevation >= 3` bonus).
  - `(0, 0)` Elev `1`, `AridSoil`, `moisture = 100`, `fertility = 350`.
  - `(0, 1)` Elev `1`, `FertileSoil`, immutable `Settlement: Sunspire Hamlet` (`reqWater = 300`, `reqEnergy = 200`, initial `stability = 600`).
  - `(1, 0)` Elev `1`, `FertileSoil`, `moisture = 250`, `fertility = 500`.
  - `(-1, 1)` Elev `1`, `AridSoil`, `moisture = 100`, `fertility = 300`.
- **Crisis Schedule (`totalTicks = 6`):**
  - Tick 4 (`evt_heat_01`): `Heatwave { tempDelta = +100, evapDelta = +120 }` (38°C, evap 200).
  - Tick 6 (`evt_heat_end`): `Heatwave { tempDelta = -100, evapDelta = -120 }` (stabilization check).
- **Available Budget & Explicit Inventory:** `maxAP = 6`. Stock: `Aqueduct: 3`, `Waterwheel: 1`, `Cistern: 2`, `SeedShrine: 2`, `SunSpire: 2`.
- **Victory Conditions:**
  1. `Sunspire Hamlet` has `stability >= 800` at Tick 6 and `anySettlementCollapsed == false`.
  2. At least `3` active tiles have `biome ∈ { LushMeadow, Forest, Wetland }` at Tick 6.
- **Candidate Solutions (to be verified in Phase 03):**
  - *Candidate A (Hydro-Electric):* `Aqueduct` at `(0,-1)` (1 AP) + `Waterwheel` at `(0,0)` (2 AP, directly adjacent to Hamlet) + `SeedShrine` at `(1,0)` (2 AP). Total `5 AP`.
  - *Candidate B (Solar-Cistern):* `Aqueduct` at `(0,-1)` (1 AP) + `Cistern` at `(0,0)` (2 AP) + `SunSpire` at `(1,-1)` (Elev 3, 2 AP) + `RelayPylon` (if needed) / direct adjacency adjustment during Phase 03 tuning. Total `5–6 AP`.
- **World Council Consequences:**
  - *Vote A — Expand the Terraces:* Tomorrow's island starts with `+2` `FertileSoil` tiles.
  - *Vote B — Deepen the Cisterns:* Tomorrow's island starts with a pre-placed removable `Cistern` holding `600` Water.

---

### Example Puzzle 2 (Mid-Week / Wednesday): *"Emberwind Ridge"* — Wildfire & Wind Crisis

- **Board Topology:** `R = 3` canonical hex grid (`37` total cells: `27` active terrain cells + `10` `Void` cells, sloped west-to-east Elev `4 → 1`).
- **Initial Environment:** `baseTemperature = 300` (`30.0°C`), `windDirection = 0` (East), `windSpeed = 400`, `sunlight = 850`, `precipitation = 0`, `evaporationRate = 100`, `ashDensity = 100`, `seed = 2002`.
- **Initial Key Tiles (remaining active tiles: Elev `2`, `AridSoil`, `moisture = 150`, `fertility = 300`):**
  - `(-2, 0)` Elev `4`, `VolcanicBasalt` (Ignition origin).
  - `(-1, 0)`, `(-1, 1)`, `(0, 0)`, `(0, -1)` Elev `3–2`, dry `Forest` (`moisture = 180`, `fertility = 600` — flammable!).
  - `(1, -1)` Elev `3`, `Bedrock`, immutable `AncientSpring` (`springOutput = 500`).
  - `(2, 0)` Elev `1`, `FertileSoil`, immutable `Settlement: Canopy Watch` (`reqWater = 200`, `reqEnergy = 300`, `stability = 650`).
  - `(1, 1)` Elev `2`, `Forest`, immutable `WildlifeHabitat: Sparkmoth Glade` (`moisture = 350`, `fertility = 700`).
- **Crisis Schedule (`totalTicks = 8`):**
  - Tick 2 (`evt_ign_01`): `Ignition { tile: (-2, 0), fireIntensity = 500 }`.
  - Tick 3 (`evt_gust_01`): `WindShift { direction = 0, speed = 600 }`.
  - Tick 6 (`evt_calm_01`): `WindShift { direction = 0, speed = 250 }`.
- **Available Budget & Explicit Inventory:** `maxAP = 8`. Stock: `StoneBarrier: 3`, `Aqueduct: 3`, `Waterwheel: 1`, `WindTurbine: 2`, `MistCondenser: 1`, `RelayPylon: 2`. (Includes `Waterwheel` and `Channel Carve` terraforming.)
- **Victory Conditions:**
  1. `Canopy Watch` `stability >= 800` at Tick 8 and `anySettlementCollapsed == false`.
  2. `Sparkmoth Glade` never has `fire > 0`.
  3. Zero tiles have `fire > 0` at Tick 8.
  4. At least `4` active tiles have `biome ∈ { Forest }` at Tick 8.
- **Candidate Solutions (to be verified in Phase 03):**
  - *Candidate A (Firebreak & Wind Power):* `StoneBarrier` at `(0,0)` & `(-1,1)` (2 AP) + `WindTurbine` at `(0,-2)` (2 AP) + `RelayPylon` (1 AP) + `MistCondenser` (2 AP). Total `7 AP`.
  - *Candidate B (Deluge Quench):* `TerraformCarve` at `(0,-1)` (1 AP) + `Aqueduct` ×2 (2 AP) + `Waterwheel` (2 AP) + `RelayPylon` (1 AP). Total `6 AP`.
- **World Council Consequences:**
  - *Vote A — Ash-Enriched Groves:* Next 2 days grant `+200` starting `fertility` on scorched/arid tiles.
  - *Vote B — Windward Bastions:* Next 2 days grant `+1` `StoneBarrier` stock.

---

### Example Puzzle 3 (Weekend / Sunday Boss): *"The Split Meridian"* — Inter-Island Winter & Machinery Crisis

- **Board Topology:** `R = 4` canonical hex grid (`61` total cells: `38` active terrain cells split into 3 floating islets separated by 1-tile `Void` chasms + `23` `Void` cells).
- **Initial Environment:** `baseTemperature = -80` (`-8.0°C`), `windDirection = 1`, `windSpeed = 450`, `sunlight = 400`, `precipitation = 100`, `evaporationRate = 30`, `ashDensity = 0`, `seed = 3003`.
- **Islets & Key Tiles:**
  - **West Islet (Elev 3–4, `Permafrost`, `moisture = 200`, `fertility = 300`):** Immutable `AncientSpring` at `(-2, 0)` (frozen at `-8.0°C` until warmed `>= 0.0°C`), separated from Center Islet by a single `Void` chasm at `(-1, 0)`.
  - **Center Islet (Elev 2, `AncientRuins`/`Bedrock`):** Immutable `AncientMonolith` at `(0, 0)` (`reqWater = 400`, `reqEnergy = 400`, `requiredStreak = 3`) and immutable `VolcanicVent` at `(0, -1)` (`+12.0°C` self / `+6.0°C` radius-1 heat), separated from East Islet by a single `Void` chasm at `(1, 0)`.
  - **East Islet (Elev 1–2, `Permafrost`/`FertileSoil`):** Immutable `Settlement: Meridian Outpost` at `(2, 0)` (`reqWater = 250`, `reqEnergy = 250`, `stability = 650`) and immutable `WildlifeHabitat` at `(2, -1)`.
- **Crisis Schedule (`totalTicks = 10`):**
  - Tick 5 (`evt_bliz_01`): `FrostFront { tempDelta = -60 }` + `WindShift { direction = 1, speed = 700 }` (`-14.0°C`).
  - Tick 8 (`evt_thaw_01`): `FrostFront { tempDelta = +120 }` (`-2.0°C` thaw window).
- **Available Budget & Explicit Inventory:** `maxAP = 11`. Stock: `SkyBridge: 2`, `ThermalSpire: 2`, `WindTurbine: 2`, `Aqueduct: 3`, `RelayPylon: 2`, `SeedShrine: 1`, `Cistern: 1`.
- **Victory Conditions:**
  1. `AncientMonolith` reaches `monolithStreak >= 3` by Tick 10.
  2. `Meridian Outpost` `stability >= 850` at Tick 10 and `anySettlementCollapsed == false`.
  3. All 3 islets form a single connected component via intact `SkyBridge` tiles at Tick 10.
- **Candidate Solutions (to be verified in Phase 03):**
  - *Candidate A (Geothermal Conduit):* `ThermalSpire` adjacent to West Spring + `SkyBridge` at `(-1, 0)` (rotation `0` connecting `(-2, 0) ↔ (0, 0)`) + `SkyBridge` at `(1, 0)` (rotation `0` connecting `(0, 0) ↔ (2, 0)`) + `WindTurbine` + `Aqueduct` + `RelayPylon`. Exact tile placement tuned and verified in Phase 03 against radius-1 thermal propagation (`+10.0°C` self / `+6.0°C` adjacent).
  - *Candidate B (Dual-Wind Heated Steam Network):* Two West-ridge `WindTurbines` powering a `ThermalSpire` adjacent to the Spring (triggering *Geothermal Mist*), routed across both `SkyBridges`.
- **World Council Consequences:**
  - *Vote A — Awaken the Meridian Beacon:* Unlocks `+100` passive Energy aura on central tiles in the next Era.
  - *Vote B — Thaw the Sky-Roots:* Permanently adds a pre-placed `SkyBridge` root-arch between islets in future archipelago generations.
