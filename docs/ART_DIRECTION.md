# CHRONOGROVE — Master Art Direction (*Enchanted Miniature Engineering*)

**Document Status:** Phase 05 Production Specification  
**Visual Identity:** **Enchanted Miniature Engineering** — handcrafted floating-archipelago dioramas blending sunlit ceramic/stone miniatures, warm timber and ancient brass renewable-energy machinery, emerald botanical restoration, and soft cinematic daylight optimized for Reddit WebGL (desktop & mobile).

---

## 1. Visual Pillars

1. **Handcrafted Tabletop Tactility:** Soft `0.045m` hex top bevels, tapered craggy floating cliff undersides (`-1.55m` to `-1.95m`), warm plaster-and-terracotta miniature villages, and brushed brass fittings.
2. **Instant Silhouette Readability:** Every structure and landmark reads unmistakably at `390px` mobile width in `< 0.5s` via distinct silhouette profiles (horizontal aqueduct trough, octagonal cistern basin, vertical rotating waterwheel, tripod relay orb, domed seed shrine, split-pillar monolith).
3. **Transformation as Emotional Payoff:** Parched terracotta cracks and charred basalt visibly transform into mossy emerald meadows, flowing turquoise canals, spinning rotors, and warmly lit settlements.
4. **Disciplined WebGL Elegance:** Shared `512×512` 64-swatch stylized palette atlas (`T_Chronogrove_Palette_D.png` + `T_Chronogrove_Palette_M.png`), GPU instancing (`MaterialPropertyBlock`), and lightweight URP Forward shaders without expensive SSR or compute shaders.

---

## 2. Master Color Palette (64-Swatch Stylized Atlas)

- **Stone & Floating Cliffs:** Warm limestone `#948A7C`, sunlit stone `#BAAC96`, shadow cliff `#6C6056`, dark volcanic basalt `#38343A`.
- **Soils & Drought:** Sun-baked ochre `#CA9C6A`, cracked earth `#926844`, fertile loam `#7C5C42`, charred scorch `#362E2C`.
- **Ecology & Restoration:** Sage meadow `#6CB24E`, sunlit foliage `#98D468`, deep forest `#367C44`, wetland moss `#4A9070`.
- **Water & Ice:** Turquoise flow `#2EC4D6`, deep teal `#1C84A8`, foam `#E8FAFF`, crystalline permafrost `#ACD8EE`.
- **Ancient Machinery & Energy:** Ancient brass `#CEA452`, aged bronze `#8E7248`, copper patina `#5CA894`, luminous energy gold `#FCC234`, thermal core `#FF762E`.
- **Hazards (Colorblind-Safe):** Wildfire vermilion `#FF5C24` + yellow core `#FFD64E`; Invasive Blight deep magenta-violet `#922AAC` + spore `#CE62E8` (high contrast against green/blue/orange for deuteranopia & protanopia).

---

## 3. Lighting & Camera Framing

- **Key Light:** Warm sunlit directional (`#FFF1D6`, intensity `1.3`, angle `46° / -35°`), soft shadows on desktop, hard/low-res shadows on mobile.
- **Trilight Ambient Fill:** Sky `#87B8E8`, Equator `#BFCCD6`, Ground `#5C544D`.
- **Camera:** Isometric-feel perspective (`FOV 34°`), pitch clamped `28°–62°`, framing the complete floating archipelago cleanly above the HUD dock.
