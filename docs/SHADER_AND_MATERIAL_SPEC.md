# CHRONOGROVE — URP Shader & Material Architecture Specification

**Document Status:** Phase 05 Production Specification  
**Target Pipeline:** Unity `6000.6.10f1` — URP `17.6.0` (WebGL 2.0 / OpenGL ES 3.0 Forward)

---

## 1. Shared Material Strategy (Minimizing Draw Calls)

All 42 3D meshes share **4 core GPU-instanced URP materials** + **2 preview materials** (`unity/Assets/Chronogrove/Art/Materials/`):

| Material | Shader | Textures | GPU Instancing | Fallback Shader |
| :--- | :--- | :--- | :---: | :--- |
| `MAT_Chronogrove_Master.mat` | `Chronogrove/StylizedLit` | `T_Chronogrove_Palette_D` + `_M` (`512×512`) | Enabled | `URP/Simple Lit` |
| `MAT_Chronogrove_Water.mat` | `Chronogrove/StylizedWater` | Procedural ripples (0 textures!) | Enabled | `URP/Unlit` |
| `MAT_Chronogrove_Energy.mat` | `Chronogrove/EnergyPulse` | Procedural pulses (0 textures!) | Enabled | `URP/Unlit` |
| `MAT_Chronogrove_Foliage.mat` | `Chronogrove/StylizedFoliage` | `T_Chronogrove_Palette_D` (`512×512`) | Enabled | `URP/Simple Lit` |
| `MAT_Chronogrove_PreviewValid.mat` | `URP/Unlit` | None (Teal `#3ED6A8`) | Enabled | `Unlit/Color` |
| `MAT_Chronogrove_PreviewInvalid.mat` | `URP/Unlit` | None (Crimson `#E2444C`) | Enabled | `Unlit/Color` |

---

## 2. Per-Instance `MaterialPropertyBlock` State Parameters

- **`ChronogroveStylizedLit.shader`:** `_Wetness`, `_Frost`, `_Scorch`, `_Blight`, `_DisabledAmount`, `_EmissionBoost`, stylized Fresnel rim, `ShadowCaster` pass.
- **`ChronogroveWater.shader`:** `_FlowDir`, `_FlowSpeed`, `_RippleScale`, `_FrozenAmount`, `_ReducedMotion`.
- **`ChronogroveEnergyPulse.shader`:** `_PowerRatio`, `_IsBrownout`, `_PulseSpeed`, `_EmissionIntensity`, `_ReducedMotion` (explicitly separates `ConnectedUnpowered` vs `Brownout` vs `FullyPowered`).
- **`ChronogroveFoliage.shader`:** `_WindStrength`, `_WindSpeed`, `_Frost`, `_Scorch`, `_ReducedMotion`.

**WebGL Safety:** Zero compute shaders, zero geometry shaders, zero tessellation, zero SSR/SSAO dependencies.
