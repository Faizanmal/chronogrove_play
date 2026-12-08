# CHRONOGROVE — Camera & Tile Interaction Verification

**Implementations:**
- [`IsometricStrategyCamera.cs`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Presentation/World/IsometricStrategyCamera.cs)
- [`TileInteractionController.cs`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Presentation/World/TileInteractionController.cs)
- [`VisualizationOverlayController.cs`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Presentation/World/VisualizationOverlayController.cs)

---

## 1. Production Orthographic Strategy Camera Framing

`IsometricStrategyCamera.FrameBounds` projects all 8 corners of `ActiveBoardBounds` (excluding hidden Void tiles) onto camera `right` and `up` basis vectors and computes:
$$\text{orthoSize} = \max\left(\text{halfHeight},\ \frac{\text{halfWidth}}{\text{aspect}}\right) \times 1.18$$

### Verified Viewport Coverage (`IsometricStrategyCamera_FramesCompleteBoardAcrossDesktopAndPortraitViewports`)
- **`1280×720` (`16:9` Desktop):** **PASS** — all 8 active-board corners inside `[0, 1]` viewport.
- **`1920×1080` (`16:9` Full HD):** **PASS** — all 8 active-board corners inside `[0, 1]` viewport.
- **`720×1280` (`9:16` Mobile Portrait):** **PASS** — full active island cleanly centered with zero cropping (confirmed visually in [`phase06_parched_terrace_mobile_portrait.png`](file:///j:/Hackathons/Devpost/play-chronogrove/docs/screenshots/phase06_parched_terrace_mobile_portrait.png)).
- **`1080×1920` (`9:16` High-DPI Portrait):** **PASS** — all 8 active-board corners inside `[0, 1]` viewport.

---

## 2. Authoritative Tile Interaction & Contextual Void Visibility

- **Raycast Selection:** Hits dedicated per-tile `BoxCollider` (`TileViewHandle`), guarded by `EventSystem.current.IsPointerOverGameObject()`.
- **Contextual Void Visibility:** Verified by EditMode test `ContextualVoidVisibility_HiddenByDefault_ShownOnlyForSkyBridge` — Void anchor rings are hidden (`activeSelf == false`) by default, revealed ONLY when `StructureType.SkyBridge` (or `ConstructionValidity` overlay) is active, and hidden again when switching to any ground tool.
- **Authoritative Placement Validation:** Calls `ActionValidator.ValidateAction(_planningState, PlayerAction.Place(tileIndex, selectedTool, selectedRotation), 0)` directly, coloring the rotated placement ghost with `MAT_Chronogrove_PreviewValid` or `MAT_Chronogrove_PreviewInvalid`.
- **10 Independent Overlays:** `Water`, `Energy` (distinguishing conductive-unpowered from powered), `Temperature`, `Fire`, `Blight`, `Biodiversity`, `SettlementStability`, `Elevation`, `ConstructionValidity`, and `Objectives`.
