# CHRONOGROVE — Art Direction & Visual Engineering Guide

**Document Status:** Phase 01 Baseline Specification  
**Target Aesthetic:** *Premium Tactile Miniature Fantasy Diorama* (think *Monument Valley* × *Dorfromantik* × *Captain Toad*, crafted for instant visual clarity on mobile Reddit screens).

---

## 1. Visual Identity & Core Design Principles

1. **Toy-Like Tactility:** Every floating island should look like a handcrafted ceramic, timber, and sunlit-stone miniature hovering in a warm atmospheric sky.
2. **Silhouette-First Readability:** On a 390px-wide mobile screen, players must distinguish an `Aqueduct` from a `Waterwheel`, a `SunSpire` from a `WindTurbine`, and `Dry Soil` from `Lush Meadow` in `< 0.5 seconds` without reading labels.
3. **Transformation as Reward:** Restoring a parched or scorched tile must feel visibly joyous—cracked ochre earth softens into mossy emerald, stylized water ripples shimmer with white foam edges, and miniature trees pop upward with springy overshoot curves.

---

## 2. Color Palettes & Lighting

### Sky & Atmosphere Palettes (Crisis-Adaptive)
- **Sunlit Restoration (Default / Drought Clear):** Warm sunlit sky zenith `#4FA8D5` → horizon `#F7E4C4`, warm directional sun `#FFF1D6` (intensity `1.25`), cool sky fill `#87B8E8`.
- **Monsoon / Flood:** Slate-teal overcast `#3B5E73` → `#9DB7C2`, cool silver directional light `#D9ECFF`, subtle rain streaks.
- **Wildfire / Volcanic:** Smoked amber horizon `#D97A4A` → ash zenith `#4A3A44`, warm rim light `#FF9C54`, drifting ember particles.
- **Extreme Winter:** Crisp alpine twilight `#3A5A8C` → `#DCE9F5`, pale cyan key `#E6F4FF`, soft snow motes.

### Material & Surface Palette (Colorblind-Conscious)
- **Bedrock / Cliff Underside:** Warm limestone `#8E8477` with recessed shadow tint `#5B534B`.
- **Arid Soil:** Sun-baked terracotta `#C79A6B` with subtle crack decals.
- **Fertile Soil:** Rich loam `#7A5B43`.
- **Lush Meadow:** Vibrant sage-emerald `#6AB04C`.
- **Forest Canopy:** Deep botanical green `#387D44` + sunlit lime highlights `#95D66B`.
- **Water:** Translucent turquoise `#2EC4D6` with bright shoreline foam `#E8FBFF`.
- **Energy / Ancient Gold:** Luminous amber-gold `#F7B731` with soft emissive bloom (`HDR 1.6`).
- **Wildfire:** High-contrast vermilion `#FF5722` → core yellow `#FFD54F`.
- **Invasive Blight:** Deep magenta-violet `#8E24AA` with pulsing spore specks (distinct from green/blue/orange for deuteranopia & protanopia).

---

## 3. World Scale, Tile Dimensions & Floating Island Geometry

- **Hex Outer Radius (`hexSize`):** `1.0` Unity unit (flat-to-flat width `= sqrt(3) ≈ 1.732` units).
- **Elevation Step Height:** `0.35` units per discrete elevation level (`Elevation 1..5` spans `0.35..1.75` units).
- **Floating Island Underside:** Each non-Void hex sits atop a tapered hexagonal rock spire extending downward (`-1.4` to `-2.8` units seeded by `(q, r)`) with subtle suspended roots and crystal shards, creating a cohesive floating-island silhouette when viewed from any orbit angle.
- **Tile Bevel:** Soft `0.04`-unit top bevel on every hex prism so adjacent equal-elevation tiles read clearly as a tactile board without harsh black grid lines.

---

## 4. Material Language & Shaders (URP 17.6.0)

All shaders target **URP Forward+ / Forward (WebGL 2.0 / OpenGL ES 3.0)**—no compute shaders, no geometry shaders, no heavy SSR:
- **Master Stylized Lit Shader (`SG_ChronogroveLit.shadergraph`):** Vertex-color + packed palette atlas lookup, subtle triplanar cliff bevel, soft Fresnel rim light, and customizable wetness/frost/scorch blend parameters (`_Wetness`, `_Frost`, `_Scorch`) driven via `MaterialPropertyBlock` (preserving GPU instancing!).
- **Stylized Water Shader (`SG_ChronogroveWater.shadergraph`):** Unlit/simple-lit animated flow UV aligned with downstream direction, depth-independent foam ring, specular sun glint.
- **Energy Conduit Shader (`SG_EnergyPulse.shadergraph`):** Additive scrolling pulse band showing real-time power direction along Relay/Bridge arcs.

---

## 5. Visual Feedback & Restoration Animations

- **Placement Juice:** `0.18s` scale pop (`0.0 → 1.12 → 1.0` ease-out-back) + dust puff + soft wood/stone click.
- **Water Cascade:** Water planes smoothly rise (`0.25s`) and cascade down elevation steps via stylized waterfall ribbons.
- **Biome Bloom:** When a tile upgrades to `LushMeadow` or `Forest`, miniature low-poly trees/grass tufts spring up with staggered `0.04s` delays.
- **Companion Characters:** Original stylized spirit miniatures (`Dewling`, `Sparkmoth`, `Mossback`, `Emberfin`) built with simple bobbing/hopping procedural transforms (no heavy skeletal skinning required for WebGL perf) that appear on restored tiles and celebrate on victory.

---

## 6. Camera Framing & Mobile Rendering Quality Tiers

- **Camera:** Perspective (`FOV 34°` — near-orthographic miniature diorama feel without losing 3D parallax), pitch clamped `28°–62°`, auto-framed to keep 100% of the island inside the safe viewport above the bottom HUD dock.
- **Quality Tiers (`QualityTierConfig.asset`):**
  - **Desktop (`PC_RPAsset`):** 2x MSAA, soft shadows (`2048` atlas), subtle URP Bloom + Vignette, `devicePixelRatio` capped at `2.0`.
  - **Mobile (`Mobile_RPAsset`):** No MSAA (or 2x on high-end), hard/low-res shadows (`1024` atlas), lightweight Bloom only, `devicePixelRatio` capped at `1.5`, particle emission capped at `50%`.
