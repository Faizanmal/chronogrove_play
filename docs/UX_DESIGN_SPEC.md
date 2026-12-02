# CHRONOGROVE — User Experience (UX) Design Specification

**Document Status:** Phase 01 Baseline Specification  
**Primary Viewport Target:** Mobile Portrait (`375×667` to `430×932` inside Reddit iOS/Android WebView) + Desktop Landscape (`1280×720+` inside Reddit web modal).

---

## 1. UX Design Principles

1. **Zero-Friction Feed-to-Play:** The inline Reddit card (`splash.html`) loads in `< 300 ms`, communicates today's crisis at a glance, and launches the full 3D island in one tap.
2. **Spatial Clarity Over Text Walls:** Show water flows, power ranges, and fire vectors directly on the 3D hexes with crisp icons and animated preview lines.
3. **One-Handed Mobile Ergonomics:** All frequent controls (Tool Dock, Rotate, Undo, Simulate) sit in the bottom thumb zone; passive status (Crisis Title, AP Counter, Goals) sits cleanly at the top.
4. **Spoiler-Respectful Social Design:** Community solutions are always hidden behind an explicit unlock boundary until solved or opted into Remix Mode.

---

## 2. Screen-by-Screen UX Flow

### 2.1 Reddit Feed Launch (`src/client/splash.html`)
- **Visual:** Crisp stylized island illustration (`< 150 KB`), Crisis Day Badge (`Day #14 — Emberwind Ridge`), live Subreddit World Health meter (`78% Restored`), community solve count (`142 Worldkeepers solved today`), and personal streak pill (`🔥 5-day streak`).
- **Primary CTA:** High-contrast **"Enter the Grove"** button triggering `requestExpandedMode(e, 'game')`.
- **Secondary Info:** Compact 1-line subtitle: *"Solve today's crisis • Vote in the World Council • Remix blueprints"*.

### 2.2 Daily Mission Introduction (In-Unity Overlay, Auto-Dismissible)
- Slides in over the live, already-orbiting 3D island (never blocks the canvas with a dark opaque wall):
  - Crisis Name + 1-sentence Dispatch.
  - 2–3 Goal Pills with icons (e.g., `💧 Village Stability ≥ 80%`, `🌲 4+ Lush Tiles`).
  - Single **"Begin"** tap (or tapping any hex dismisses it immediately).

### 2.3 First-Time Tutorial (Contextual, In-World)
- No modal slideshow. Uses a pulsing hex ring + floating 4–6 word pill anchored to the target tile/button:
  1. Highlight `Aqueduct` → *"Tap Aqueduct"*
  2. Highlight bridge tile → *"Connect spring to village"*
  3. Highlight `Simulate` → *"Run timeline"*
- Completes in `< 60s` and never reappears once dismissed or solved.

### 2.4 Main Gameplay HUD
- **Top Bar (Compact, `<= 12%` height):**
  - Left: Crisis Title + Goals Pill (tappable to expand full goal checklist).
  - Center: **Timeline Scrubber Bar** (Ticks `1..T` with crisis pulse icons—🔥 fire, ☀️ heatwave, ❄️ frost—showing exactly *when* hazards hit).
  - Right: **AP Budget Pill** (`6 / 6 AP`), World Map icon, Settings/Help icon.
- **Bottom Control Dock (`<= 24%` height, thumb-friendly):**
  - Horizontal scrollable **Tool Cards**: icon, short name, AP cost badge, remaining stock badge.
  - Contextual **Action Strip** (appears when placing/selecting): `Rotate (R)`, `Remove (X)`, `Undo`, `Reset`, and primary **`▶ SIMULATE`** FAB.
- **Tile Inspector Popover:** Hover (desktop) or tap-hold / info-tap (mobile) opens a compact translucent card showing Elevation, Biome, Water, Moisture, Energy, Temp, and **tile-level causal history** (exact inflows, outflows, and state-transition causes for the current tick).
- **Local Demo / Mock Badge:** When running against local mock transport or offline practice mode, display a subtle, clear **`LOCAL DEMO`** pill in the top bar so demonstration data is never confused with live subreddit state.

### 2.5 Simulation Preview & Playback
- **Static Preview (Planning Mode):** Selecting/hovering a structure renders live translucent hex range rings (gold for Energy, blue for Water, red-shield for Barrier) and projected directional flow arrows.
- **Active Playback (Simulating Mode):** Bottom dock collapses into a slim **Playback Bar** (`Pause`, `1x / 2x`, `Step Back / Forward`, `Rewind to Plan`). Any failed goal highlights the exact tick on the timeline in red with a 1-line diagnostic (e.g., *"Tick 5: Sunspire Hamlet ran dry during Heatwave"*).

### 2.6 Victory Animation, Results & Solution DNA
1. **Victory Fanfare (`2.2s`, skippable):** Island blooms with golden particles, companions hop happily, camera executes a gentle celebratory orbit.
2. **Results Sheet:**
   - Crown Rating (`1–3 Crowns`) + Total Score (`0–10,000`) + 6-component bounded breakdown (Base Victory, Efficiency, Biodiversity, Vegetation, Infrastructure, Synergies).
   - **Before-and-After Restoration Toggle:** 1-tap toggle comparing Tick-0 Crisis State vs. Tick-T Restored State directly on the live 3D island.
   - **Unlocked Synergies / Discoveries** badges.
   - **Solution DNA Card:** Spoiler-free 3×3 or hex-row emoji/glyph summary representing strategy balance (💧⚡🌲🛡️) + Crowns + AP used + Copy-to-Clipboard button (`"Share DNA in Comments"`).
   - Primary Next Actions: **"Vote in World Council"** and **"Explore & Remix Solutions"**.

### 2.7 Solution Gallery, Replay & Remix
- **Locked State (Pre-Solve):** Blurred cards with message: *"Solve independently to unlock the Gallery — or enter Remix Mode (ranked on Remix Board)."*
- **Unlocked State:** Tabs for **Independent Top**, **Remix Innovation**, and **Recent**. Each card shows author `u/name`, Crowns, Score, AP used, Synergy icons, and genealogy tag (`Original` or `Remixed from u/alice • +450 pts`).
- **Actions:** `Watch Replay` (loads into 3D island and plays) or `Remix This` (loads into Planning Mode with `parentSolutionId` attached).

### 2.8 World Council, World Map, Discoveries, Forge & Chronicle
- **World Council Modal:** 2–3 illustrated directive cards with clear mechanical preview (`Tomorrow: +2 Fertile Tiles`), live vote % bars after voting, and countdown to `00:00 UTC`.
- **World Map & Chronicle:** Clean scrollable timeline of past subreddit days showing how each vote shifted the archipelago's Era, plus **"Replay Past Day"** buttons.
- **Discoveries & Companions Codex:** Grid of silhouette/unlocked synergy cards and toggleable active Grove Companions.
- **Puzzle Forge (Phase 16):** Guided 3-step creator: *1. Paint Terrain & Hazards → 2. Set Goals & Budget → 3. Prove Solvability (Beat Your Own Puzzle)* before publishing.
- **Settings & Accessibility:** Colorblind High-Contrast Icons toggle, Reduced Motion toggle, Audio Mute/Volume, Graphics Quality (`Auto / Low / High`), Data Privacy / Delete My Data.
