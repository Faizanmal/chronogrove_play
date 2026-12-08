# CHRONOGROVE — Original Companion Art Specification

**Document Status:** Phase 05 Production Concept & Procedural Prototype Specification  
**Current Asset Stage:** `ProceduralPrototype` (original procedural 3D meshes in `unity/Assets/Chronogrove/Art/Models/Companions/`; no local AI 3D weights/TRELLIS.2/Hunyuan3D installed on workstation)

---

## 1. Companion Roster

| Companion | Archetype | Silhouette & Proportions | Palette Swatches | Personality & Idle Animation | Game-Scale Visibility (`0.45m–0.65m`) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Mossback** (`SM_Companion_Mossback_v01`, `294` tris) | Forest Guardian Turtle | Wide domed mossy stone carapace (`0.48m` wide), 4 sturdy earth legs, friendly rounded head, miniature tree sprout atop shell (`0.49m` tall) | `shell_stone`, `moss_guardian`, `meadow_sunlit`, `ember_eye` | Calm, steadfast; gentle breathing bob + sprout sway | High-contrast green sprout & warm eyes stand out on soil/meadow tiles |
| **Ripple** (`SM_Companion_Ripple_v01`, `192` tris) | Aquatic Water Spirit | Hovering teardrop water body (`0.56m` tall) crowned with white foam crest & 6-droplet orbital halo | `ripple_spirit`, `water_turquoise`, `water_foam`, `highlight_white` | Playful, curious; floating sine bob + slow orbiting droplet ring | Bright turquoise sheen & white crest pop against stone/ochre/forest |
| **Ember** (`SM_Companion_Ember_v01`, `194` tris) | Ancient Lantern Guardian | Compact hexagonal weathered stone-and-brass chassis (`0.67m` tall), floating brass side-wings, luminous golden visor & crown orb | `stone_ruins`, `brass_ancient`, `bronze_aged`, `ember_eye`, `energy_core` | Diligent, watchful; gentle hover + warm pulsing lantern core | Emissive golden visor & crown orb readable even in volcanic/winter lighting |

---

## 2. Optional Future Sculpt / AI-Assisted Upgrade Path

If Blender 4.x sculpting or local TRELLIS.2 / Hunyuan3D workflows are added in Phase 14, replacement meshes MUST pass the same retopology (`<= 800` tris), shared palette atlas UV mapping, ground-contact pivot (`y=0`), and provenance logging gates before replacing `PF_Companion_*`.
