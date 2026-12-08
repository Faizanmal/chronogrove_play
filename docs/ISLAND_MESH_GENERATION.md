# CHRONOGROVE — Continuous Connected-Island Procedural Mesh Generation

**Implementation:** [`unity/Assets/Chronogrove/Presentation/World/ConnectedIslandMeshGenerator.cs`](file:///j:/Hackathons/Devpost/play-chronogrove/unity/Assets/Chronogrove/Presentation/World/ConnectedIslandMeshGenerator.cs)

---

## 1. Separating Logical Hex Topology from Visual Island Geometry

- **Authoritative Grid Preserved:** Every tile retains its exact axial `(q, r)` coordinate, `HexGrid` canonical index, and independent `BoxCollider` for raycast selection.
- **Connected-Component BFS:** `GenerateConnectedIslands` partitions all active (non-`Void`) tiles into connected islands (`1` unified island on *The Parched Terrace*, `>= 2` disconnected landmasses on *The Split Meridian*).
- **Exterior-Only Cliff & Keel Synthesis:**
  - Pointy-top hex corners start at `+30°` (`30°, -30°, -90°, -150°, 150°, 90°`) so edge `d` (`corner[d] → corner[(d+1)%6]`) faces **exact `HexDirection d`** (`0=E, 1=SE, 2=SW, 3=W, 4=NW, 5=NE`).
  - **Exterior boundary edges** (neighbor out-of-bounds or `BiomeType.Void`) generate a 4-band outward-wound geological cliff wall (soil/turf strata lip → warm limestone cliff → shaded bedrock taper → convergence into a single unified floating-island underside keel).
  - **Interior elevation drops** (`neighbor.elevation < tile.elevation`) generate a clean 2-band stepped terrace riser down to the neighbor's surface.
  - **Same-level or lower interior edges** emit **zero** cliff triangles, eliminating internal seams and individual pointed-rock fragmentation.
- **Flush Top Plates:** Each active tile renders a cached biome top plate (`BuildTileTopPlateMesh`) with a soft `0.032m` top bevel and exact palette atlas UVs (`T_Chronogrove_Palette_D.png`).
