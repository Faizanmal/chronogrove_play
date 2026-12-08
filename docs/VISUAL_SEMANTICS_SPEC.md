# CHRONOGROVE — Visual Semantics & Accessibility Specification

**Document Status:** Phase 05 Production Specification

---

## 1. Non-Color-Only Readability Matrix

Every gameplay state communicates through **at least two independent visual channels** (silhouette/geometry + color/pattern + motion/icon) so color-vision-deficient players and reduced-motion players never lose strategic information:

| Gameplay Signal | Primary Color | Silhouette / Geometry / Pattern Cue | Motion / Accessibility Alternative |
| :--- | :--- | :--- | :--- |
| **Water / Flow** | Turquoise `#2EC4D6` + Foam `#E8FBFF` | Channel trough + brass directional chevrons on Aqueduct | Animated UV ripple; static foam chevrons in Reduced Motion |
| **Energy: Fully Powered** | Luminous Gold `#FCC234` | Glowing crystal orb / spire crown + solid conduit line | Scrolling bright gold pulse; steady bright glow in Reduced Motion |
| **Energy: Connected Unpowered** | Cool Slate `#6B7585` | Thin unlit conduit wire connecting pylons | No pulse (clearly distinct from powered!) |
| **Energy: Brownout** | Warning Amber `#F56B2E` | Pulsing segmented warning indicator | Rhythmic flicker; high-contrast static amber icon in Reduced Motion |
| **Healthy Vegetation** | Emerald / Sage `#4C9A52` | Multi-tier rounded canopies & wildflower clusters | Gentle wind sway; static lush canopy in Reduced Motion |
| **Drought / Arid** | Sun-baked Ochre `#CA9C6A` | Recessed surface crack lines & dry pebbles | Static dry texture |
| **Wildfire** | Vermilion `#FF5C24` / Yellow | Flame core + charred ridges + directional wind arrow | Ember particles; high-contrast flame icon + static perimeter ring |
| **Blight** | Magenta-Violet `#922AAC` | Distinct bulbous fungal caps (`SM_Foliage_BlightFungi_v01`) | Drifting spore dots; distinct violet mushroom silhouette |
| **Frozen / Permafrost** | Pale Ice `#ACD8EE` | Sharp crystalline facets (`SM_Terrain_Permafrost_v01`) | Static crystalline frost sheen (`_Frost = 1.0`) |
| **Valid / Invalid Placement** | Teal `#3ED6A8` / Crimson `#E2444C` | Crisp translucent ghost silhouette vs. crossed outline | Distinct check/cross badge icon |
| **Disabled Structure** | Desaturated Gray (`_DisabledAmount=1`) | Halted rotors (`Waterwheel`/`WindTurbine`) + dimmed core | Static inactive silhouette |
