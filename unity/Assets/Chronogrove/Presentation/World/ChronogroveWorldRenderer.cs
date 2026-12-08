using System;
using System.Collections.Generic;
using Chronogrove.Shared;
using Chronogrove.Simulation;
using UnityEngine;

namespace Chronogrove.Presentation
{
    /// <summary>
    /// Authoritative simulation-driven 3D world renderer.
    /// Consumes PuzzleDefinition, PlanningState, SimulationState, and TickSnapshot without duplicating rules.
    /// Renders continuous connected floating islands, flush biome top plates, contextual Void tiles,
    /// directional structures, animated water, clustered vegetation, and hazard/stability visual states.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ChronogroveWorldRenderer : MonoBehaviour
    {
        public ChronogroveAssetCatalog catalog;
        public Transform islandsRoot;
        public Transform tilesRoot;
        public bool reducedMotion;

        private readonly List<TileViewHandle> _tiles = new List<TileViewHandle>();
        private readonly List<GeneratedIslandComponent> _islands = new List<GeneratedIslandComponent>();
        private readonly Dictionary<BiomeType, Mesh> _topPlateMeshCache = new Dictionary<BiomeType, Mesh>();
        private readonly List<Mesh> _ownedMeshes = new List<Mesh>();

        private HexGrid _grid;
        private PuzzleDefinition _puzzle;
        private bool _voidVisible;

        public IReadOnlyList<TileViewHandle> Tiles => _tiles;
        public IReadOnlyList<GeneratedIslandComponent> Islands => _islands;
        public HexGrid Grid => _grid;
        public PuzzleDefinition CurrentPuzzle => _puzzle;
        public Bounds ActiveBoardBounds { get; private set; }
        public int ActiveTileCount { get; private set; }
        public int VoidTileCount { get; private set; }
        public int UnknownAssetFallbackCount { get; private set; }

        public void RenderPuzzle(PuzzleDefinition puzzle)
        {
            if (puzzle == null) throw new ArgumentNullException(nameof(puzzle));
            if (catalog == null) throw new InvalidOperationException("ChronogroveAssetCatalog is not assigned on ChronogroveWorldRenderer.");

            ClearBoard();
            _puzzle = puzzle;
            _grid = new HexGrid(puzzle.radius);

            EnsureRoots();

            int count = _grid.CellCount;
            var biomes = new BiomeType[count];
            var elevations = new int[count];
            for (int i = 0; i < count; i++)
            {
                InitialTileDto dto = puzzle.tiles[i];
                biomes[i] = (BiomeType)dto.biome;
                elevations[i] = dto.elevation;
            }

            // 1. Build continuous connected floating island cliff & underside meshes
            List<GeneratedIslandComponent> comps = ConnectedIslandMeshGenerator.GenerateConnectedIslands(_grid, biomes, elevations, (int)(puzzle.seed & 0x7FFFFFFF));
            _islands.AddRange(comps);

            var activeBounds = new Bounds();
            bool hasBounds = false;

            for (int i = 0; i < comps.Count; i++)
            {
                GeneratedIslandComponent comp = comps[i];
                _ownedMeshes.Add(comp.CliffAndUndersideMesh);

                var islandGo = new GameObject($"Island_Component_{comp.ComponentIndex}");
                islandGo.transform.SetParent(islandsRoot, false);
                var mf = islandGo.AddComponent<MeshFilter>();
                mf.sharedMesh = comp.CliffAndUndersideMesh;
                var mr = islandGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = catalog.masterLitMaterial;

                if (!hasBounds) { activeBounds = comp.WorldBounds; hasBounds = true; }
                else activeBounds.Encapsulate(comp.WorldBounds);
            }

            // 2. Build individual tile top plates, selection colliders, structures, water & vegetation
            ActiveTileCount = 0;
            VoidTileCount = 0;

            for (int i = 0; i < count; i++)
            {
                InitialTileDto dto = puzzle.tiles[i];
                BiomeType biome = (BiomeType)dto.biome;
                bool isVoid = biome == BiomeType.Void;
                Vector3 wp = ChronogroveHexCoordUtility.AxialToWorld(dto.q, dto.r, dto.elevation);

                var tileGo = new GameObject($"Tile_{i:00}_{dto.q}_{dto.r}");
                tileGo.transform.SetParent(tilesRoot, false);
                tileGo.transform.position = wp;

                var handle = tileGo.AddComponent<TileViewHandle>();
                handle.tileIndex = i;
                handle.q = dto.q;
                handle.r = dto.r;
                handle.elevation = dto.elevation;
                handle.currentBiome = biome;
                handle.isVoid = isVoid;

                // Dedicated clean selection collider (independent of connected cliff geometry)
                var col = tileGo.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, -0.05f, 0f);
                col.size = new Vector3(1.62f, 0.28f, 1.62f);

                if (isVoid)
                {
                    VoidTileCount++;
                    GameObject voidPf = catalog.ResolveBiomePrefab(BiomeType.Void, out _);
                    if (voidPf != null)
                    {
                        GameObject vInst = InstantiateChild(voidPf, tileGo.transform);
                        vInst.name = "VoidAnchorVisual";
                        StripColliders(vInst);
                        handle.voidVisualRoot = vInst;
                        vInst.SetActive(_voidVisible);
                    }
                }
                else
                {
                    ActiveTileCount++;
                    var topGo = new GameObject("TopPlate");
                    topGo.transform.SetParent(tileGo.transform, false);
                    var mf = topGo.AddComponent<MeshFilter>();
                    mf.sharedMesh = GetOrBuildTopPlateMesh(biome);
                    var mr = topGo.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = catalog.masterLitMaterial;
                    handle.topPlateFilter = mf;
                    handle.visualDriver = topGo.AddComponent<TileVisualStateDriver>();

                    // Water sheet (hidden when water == 0)
                    var waterGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    waterGo.name = "WaterSheet";
                    waterGo.transform.SetParent(tileGo.transform, false);
                    waterGo.transform.localPosition = new Vector3(0f, 0.03f, 0f);
                    waterGo.transform.localScale = new Vector3(1.52f, 0.02f, 1.52f);
                    StripColliders(waterGo);
                    var wr = waterGo.GetComponent<Renderer>();
                    wr.sharedMaterial = catalog.waterMaterial;
                    wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    waterGo.SetActive(dto.water > 50);
                    handle.waterSurfaceObject = waterGo;
                }

                var structSlot = new GameObject("StructureSlot").transform;
                structSlot.SetParent(tileGo.transform, false);
                handle.structureSlot = structSlot;

                var vegSlot = new GameObject("VegetationSlot").transform;
                vegSlot.SetParent(tileGo.transform, false);
                handle.vegetationSlot = vegSlot;

                // Overlay marker ring (hidden unless overlay active)
                var ovGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ovGo.name = "OverlayMarker";
                ovGo.transform.SetParent(tileGo.transform, false);
                ovGo.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                ovGo.transform.localScale = new Vector3(1.18f, 0.015f, 1.18f);
                StripColliders(ovGo);
                handle.overlayRenderer = ovGo.GetComponent<Renderer>();
                handle.overlayRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ovGo.SetActive(false);
                handle.overlayMarker = ovGo;

                _tiles.Add(handle);

                // Initial structure & vegetation population
                StructureType st = (StructureType)dto.structureType;
                SyncTileStructure(handle, st, dto.structureRotation, isActive: true, isDamaged: dto.stability > 0 && dto.stability < 500, isRestored: false);
                SyncTileVegetation(handle, biome, st, dto.water, dto.temperature, dto.biodiversity, dto.blight, dto.fire > 0, (int)(puzzle.seed & 0x7FFFFFFF));
            }

            ActiveBoardBounds = hasBounds ? activeBounds : new Bounds(Vector3.zero, new Vector3(6f, 3f, 6f));
        }

        public void ApplyPlanningState(PlanningState planning)
        {
            if (planning == null || _tiles.Count != planning.Tiles.Length) return;
            for (int i = 0; i < _tiles.Count; i++)
            {
                TileState t = planning.Tiles[i];
                ApplyTileState(_tiles[i], t, isVictoryRestored: false);
            }
        }

        public void ApplySnapshot(TickSnapshot snapshot, bool isVictoryRestored = false)
        {
            if (snapshot == null || _tiles.Count != snapshot.Tiles.Length) return;
            for (int i = 0; i < _tiles.Count; i++)
            {
                ApplyTileState(_tiles[i], snapshot.Tiles[i], isVictoryRestored);
            }
        }

        public void SetVoidTilesVisible(bool visible)
        {
            _voidVisible = visible;
            for (int i = 0; i < _tiles.Count; i++)
            {
                if (_tiles[i].isVoid && _tiles[i].voidVisualRoot != null)
                {
                    _tiles[i].voidVisualRoot.SetActive(visible);
                }
            }
        }

        private void ApplyTileState(TileViewHandle handle, TileState state, bool isVictoryRestored)
        {
            bool intact = state.StructureIntact != 0;
            if (handle.isVoid)
            {
                SyncTileStructure(handle, state.StructureType, state.StructureRotation, intact, false, false);
                return;
            }

            if (handle.currentBiome != state.Biome && handle.topPlateFilter != null)
            {
                handle.currentBiome = state.Biome;
                handle.topPlateFilter.sharedMesh = GetOrBuildTopPlateMesh(state.Biome);
            }

            if (handle.waterSurfaceObject != null)
            {
                bool hasWater = state.Water > 50 || state.Biome == BiomeType.Wetland;
                handle.waterSurfaceObject.SetActive(hasWater);
                if (hasWater)
                {
                    float fill = Mathf.Clamp01(state.Water / 1000f);
                    handle.waterSurfaceObject.transform.localPosition = new Vector3(0f, 0.015f + fill * 0.045f, 0f);
                }
            }

            bool isBurning = state.Fire > 0;
            bool isFrozen = state.Temperature < 0 || state.Biome == BiomeType.Permafrost;
            if (handle.visualDriver != null)
            {
                float wetness = Mathf.Clamp01(state.Moisture / 1000f);
                float frost = isFrozen ? 1.0f : 0f;
                float scorch = isBurning ? 0.9f : (state.Biome == BiomeType.Scorched ? 0.7f : 0f);
                float blight = Mathf.Clamp01(state.Blight / 1000f);
                handle.visualDriver.ApplyVisualState(wetness, frost, scorch, blight, 0f);
            }

            bool collapsed = state.StructureType == StructureType.Settlement && state.Stability <= 0;
            bool isDamaged = state.StructureType == StructureType.Settlement && (collapsed || state.Stability < 550);
            bool isRestored = state.StructureType == StructureType.Settlement && !collapsed && (isVictoryRestored || state.Stability >= 820);
            SyncTileStructure(handle, state.StructureType, state.StructureRotation, intact, isDamaged, isRestored);
            SyncTileVegetation(handle, state.Biome, state.StructureType, state.Water, state.Temperature, state.Biodiversity, state.Blight, isBurning, _puzzle != null ? (int)(_puzzle.seed & 0x7FFFFFFF) : 1);
        }

        private void SyncTileStructure(TileViewHandle handle, StructureType st, int rotation, bool isActive, bool isDamaged, bool isRestored)
        {
            ClearChildren(handle.structureSlot);
            handle.currentStructure = st;
            handle.currentRotation = rotation;
            if (st == StructureType.None) return;

            StructureAssetEntry entry = catalog.ResolveStructureEntry(st, out bool usedFallback);
            if (usedFallback || entry == null || entry.prefab == null)
            {
                UnknownAssetFallbackCount++;
                Debug.LogWarning($"[ChronogroveWorldRenderer] Unknown or missing StructureType.{st} on tile {handle.tileIndex}; using explicit fallback.");
                if (catalog.explicitFallbackStructurePrefab != null)
                {
                    GameObject fb = InstantiateChild(catalog.explicitFallbackStructurePrefab, handle.structureSlot);
                    StripColliders(fb);
                }
                return;
            }

            GameObject prefab = entry.prefab;
            if (st == StructureType.Settlement)
            {
                if (isDamaged && entry.damagedVariantPrefab != null) prefab = entry.damagedVariantPrefab;
                else if (isRestored && entry.restoredVariantPrefab != null) prefab = entry.restoredVariantPrefab;
            }

            GameObject inst = InstantiateChild(prefab, handle.structureSlot);
            StripColliders(inst);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = ChronogroveHexCoordUtility.RotationForDirection((HexDirection)(rotation % 6));

            var driver = inst.GetComponent<TileVisualStateDriver>();
            if (driver != null)
            {
                driver.ApplyVisualState(0f, 0f, isDamaged ? 0.55f : 0f, 0f, isActive ? 0f : 0.85f);
            }

            var rotor = inst.GetComponent<StructureRotorAnimator>();
            if (rotor != null)
            {
                rotor.isActive = isActive;
                rotor.reducedMotion = reducedMotion;
            }
        }

        private void SyncTileVegetation(TileViewHandle handle, BiomeType biome, StructureType st, int water, int temp, int vegetation, int blight, bool burning, int seed)
        {
            ClearChildren(handle.vegetationSlot);
            if (handle.isVoid || st != StructureType.None) return;

            int h = Mathf.Abs(seed * 31 + handle.tileIndex * 97);

            if (blight > 200)
            {
                SpawnVeg(handle.vegetationSlot, "BlightFungi", new Vector3(0.18f, 0f, -0.12f), h % 360, 0.9f);
                return;
            }

            if (burning || biome == BiomeType.Scorched)
            {
                if (h % 2 == 0) SpawnVeg(handle.vegetationSlot, "BurnedSnag", new Vector3(-0.18f, 0f, 0.16f), h % 360, 0.85f);
                return;
            }

            if (biome == BiomeType.Forest || vegetation >= 700)
            {
                // Rich clustered miniature grove (2-3 varied props per tile)
                string primary = temp < 50 ? "PineSnow" : (h % 2 == 0 ? "TreeBroadleaf" : "Pine");
                SpawnVeg(handle.vegetationSlot, primary, new Vector3(-0.22f, 0f, 0.14f), (h * 17) % 360, 0.92f);
                SpawnVeg(handle.vegetationSlot, temp < 50 ? "PineSnow" : "Pine", new Vector3(0.26f, 0f, -0.18f), (h * 43) % 360, 0.72f);
                SpawnVeg(handle.vegetationSlot, "Bush", new Vector3(0.12f, 0f, 0.30f), (h * 71) % 360, 0.78f);
            }
            else if (biome == BiomeType.LushMeadow || vegetation >= 350)
            {
                SpawnVeg(handle.vegetationSlot, h % 3 == 0 ? "Sapling" : "Wildflowers", new Vector3(-0.20f, 0f, -0.15f), (h * 29) % 360, 0.95f);
                SpawnVeg(handle.vegetationSlot, "GrassTuft", new Vector3(0.24f, 0f, 0.18f), (h * 61) % 360, 1.05f);
            }
            else if (biome == BiomeType.Wetland)
            {
                SpawnVeg(handle.vegetationSlot, "WetlandReeds", new Vector3(-0.34f, 0f, 0.22f), (h * 13) % 360, 0.95f);
                SpawnVeg(handle.vegetationSlot, "WetlandReeds", new Vector3(0.32f, 0f, -0.24f), (h * 37) % 360, 0.85f);
            }
            else if (biome == BiomeType.AridSoil && h % 4 == 0)
            {
                SpawnVeg(handle.vegetationSlot, "BurnedSnag", new Vector3(0.24f, 0f, -0.18f), h % 360, 0.65f);
            }
        }

        private void SpawnVeg(Transform parent, string id, Vector3 localPos, float yaw, float scale)
        {
            GameObject pf = catalog.ResolveVegetation(id);
            if (pf == null) return;
            GameObject inst = InstantiateChild(pf, parent);
            StripColliders(inst);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = Vector3.one * scale;
        }

        private Mesh GetOrBuildTopPlateMesh(BiomeType biome)
        {
            if (!_topPlateMeshCache.TryGetValue(biome, out Mesh mesh) || mesh == null)
            {
                mesh = ConnectedIslandMeshGenerator.BuildTileTopPlateMesh(biome);
                _topPlateMeshCache[biome] = mesh;
                _ownedMeshes.Add(mesh);
            }
            return mesh;
        }

        private void EnsureRoots()
        {
            if (islandsRoot == null)
            {
                var go = new GameObject("ConnectedIslands");
                go.transform.SetParent(transform, false);
                islandsRoot = go.transform;
            }
            if (tilesRoot == null)
            {
                var go = new GameObject("Tiles");
                go.transform.SetParent(transform, false);
                tilesRoot = go.transform;
            }
        }

        public void ClearBoard()
        {
            _tiles.Clear();
            _islands.Clear();
            UnknownAssetFallbackCount = 0;
            if (islandsRoot != null) ClearChildren(islandsRoot);
            if (tilesRoot != null) ClearChildren(tilesRoot);
            for (int i = 0; i < _ownedMeshes.Count; i++)
            {
                if (_ownedMeshes[i] != null)
                {
                    if (Application.isPlaying) Destroy(_ownedMeshes[i]);
                    else DestroyImmediate(_ownedMeshes[i]);
                }
            }
            _ownedMeshes.Clear();
            _topPlateMeshCache.Clear();
        }

        private void OnDestroy() => ClearBoard();

        private static GameObject InstantiateChild(GameObject prefab, Transform parent)
        {
            return Instantiate(prefab, parent, false);
        }

        private static void StripColliders(GameObject go)
        {
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
        }

        private static void ClearChildren(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Destroy(t.GetChild(i).gameObject);
                else DestroyImmediate(t.GetChild(i).gameObject);
            }
        }
    }
}
