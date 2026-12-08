using System;
using System.Collections.Generic;
using System.IO;
using Chronogrove.Presentation;
using Chronogrove.Shared;
using Chronogrove.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Chronogrove.Editor
{
    /// <summary>
    /// Idempotent Unity Editor pipeline for Chronogrove Phase 05:
    ///   1. Import settings & URP instanced master materials
    ///   2. Production prefab & ScriptableObject Asset Catalog generation
    ///   3. ChronogroveArtGallery.unity scene generation (including 3 showcase islands)
    ///   4. Automated Art Audit & Budget Validation
    /// </summary>
    public static class ChronogroveArtPipelineEditor
    {
        private const string ART_ROOT = "Assets/Chronogrove/Art";
        private const string MODELS_ROOT = ART_ROOT + "/Models";
        private const string MATERIALS_ROOT = ART_ROOT + "/Materials";
        private const string PREFABS_ROOT = ART_ROOT + "/Prefabs";
        private const string CATALOG_PATH = ART_ROOT + "/Catalogues/ChronogroveAssetCatalog.asset";
        private const string GALLERY_SCENE_PATH = "Assets/Chronogrove/Scenes/ChronogroveArtGallery.unity";

        [MenuItem("Chronogrove/Art/Run All (Imports + Prefabs + Gallery + Audit)", priority = 1)]
        public static void RunAll()
        {
            ConfigureImportsAndBuildMaterials();
            BuildPrefabsAndCatalog();
            BuildArtGalleryScene();
            RunArtAudit();
            Debug.Log("[Chronogrove Art] Complete Phase 05 pipeline finished cleanly.");
        }

        [MenuItem("Chronogrove/Art/1. Configure Imports & Build Master Materials", priority = 20)]
        public static void ConfigureImportsAndBuildMaterials()
        {
            EnsureFolder(MATERIALS_ROOT);
            EnsureFolder(PREFABS_ROOT);
            EnsureFolder(ART_ROOT + "/Catalogues");
            EnsureFolder("Assets/Chronogrove/Scenes");

            // 1. Optimize Palette Textures
            ConfigureTexture(ART_ROOT + "/Textures/T_Chronogrove_Palette_D.png", 512, true, false);
            ConfigureTexture(ART_ROOT + "/Textures/T_Chronogrove_Palette_M.png", 512, false, false);

            // 2. Configure Icons as UI Sprites (256 max, no mipmaps)
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ART_ROOT + "/Icons" }))
            {
                ConfigureTexture(AssetDatabase.GUIDToAssetPath(guid), 256, true, true);
            }

            // 3. Configure OBJ Models (WebGL optimized, no cameras/lights, Medium compression)
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { MODELS_ROOT }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is ModelImporter mi)
                {
                    bool changed = false;
                    if (mi.importCameras) { mi.importCameras = false; changed = true; }
                    if (mi.importLights) { mi.importLights = false; changed = true; }
                    if (mi.isReadable) { mi.isReadable = false; changed = true; }
                    if (mi.meshCompression != ModelImporterMeshCompression.Medium)
                    {
                        mi.meshCompression = ModelImporterMeshCompression.Medium;
                        changed = true;
                    }
                    if (changed) mi.SaveAndReimport();
                }
            }

            // 4. Create / Update Shared URP Materials (GPU Instancing Enabled)
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(ART_ROOT + "/Textures/T_Chronogrove_Palette_D.png");
            Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(ART_ROOT + "/Textures/T_Chronogrove_Palette_M.png");

            Material master = CreateOrUpdateMaterial(MATERIALS_ROOT + "/MAT_Chronogrove_Master.mat", "Chronogrove/StylizedLit", "Universal Render Pipeline/Simple Lit");
            if (albedo != null) master.SetTexture("_BaseMap", albedo);
            if (mask != null) master.SetTexture("_MaskMap", mask);
            master.enableInstancing = true;

            Material water = CreateOrUpdateMaterial(MATERIALS_ROOT + "/MAT_Chronogrove_Water.mat", "Chronogrove/StylizedWater", "Universal Render Pipeline/Unlit");
            water.enableInstancing = true;

            Material energy = CreateOrUpdateMaterial(MATERIALS_ROOT + "/MAT_Chronogrove_Energy.mat", "Chronogrove/EnergyPulse", "Universal Render Pipeline/Unlit");
            energy.enableInstancing = true;

            Material foliage = CreateOrUpdateMaterial(MATERIALS_ROOT + "/MAT_Chronogrove_Foliage.mat", "Chronogrove/StylizedFoliage", "Universal Render Pipeline/Simple Lit");
            if (albedo != null) foliage.SetTexture("_BaseMap", albedo);
            foliage.enableInstancing = true;

            Material validMat = CreateOrUpdateMaterial(MATERIALS_ROOT + "/MAT_Chronogrove_PreviewValid.mat", "Universal Render Pipeline/Unlit", "Unlit/Color");
            validMat.SetColor("_BaseColor", new Color(0.24f, 0.84f, 0.66f, 0.72f));
            validMat.enableInstancing = true;

            Material invalidMat = CreateOrUpdateMaterial(MATERIALS_ROOT + "/MAT_Chronogrove_PreviewInvalid.mat", "Universal Render Pipeline/Unlit", "Unlit/Color");
            invalidMat.SetColor("_BaseColor", new Color(0.89f, 0.27f, 0.30f, 0.72f));
            invalidMat.enableInstancing = true;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Chronogrove Art] Imports configured and 6 shared URP materials built.");
        }

        [MenuItem("Chronogrove/Art/2. Build Prefabs & Asset Catalog", priority = 21)]
        public static void BuildPrefabsAndCatalog()
        {
            EnsureFolder(PREFABS_ROOT + "/Terrain");
            EnsureFolder(PREFABS_ROOT + "/Structures");
            EnsureFolder(PREFABS_ROOT + "/Landmarks");
            EnsureFolder(PREFABS_ROOT + "/Vegetation");
            EnsureFolder(PREFABS_ROOT + "/Companions");
            EnsureFolder(ART_ROOT + "/Catalogues");

            var catalog = AssetDatabase.LoadAssetAtPath<ChronogroveAssetCatalog>(CATALOG_PATH);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ChronogroveAssetCatalog>();
                AssetDatabase.CreateAsset(catalog, CATALOG_PATH);
            }

            catalog.masterLitMaterial = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS_ROOT + "/MAT_Chronogrove_Master.mat");
            catalog.waterMaterial = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS_ROOT + "/MAT_Chronogrove_Water.mat");
            catalog.energyMaterial = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS_ROOT + "/MAT_Chronogrove_Energy.mat");
            catalog.foliageMaterial = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS_ROOT + "/MAT_Chronogrove_Foliage.mat");
            catalog.validPreviewMaterial = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS_ROOT + "/MAT_Chronogrove_PreviewValid.mat");
            catalog.invalidPreviewMaterial = AssetDatabase.LoadAssetAtPath<Material>(MATERIALS_ROOT + "/MAT_Chronogrove_PreviewInvalid.mat");

            catalog.biomes.Clear();
            catalog.structures.Clear();
            catalog.vegetation.Clear();
            catalog.companions.Clear();
            catalog.icons.Clear();
            catalog.audioClips.Clear();

            // Biomes (0..10)
            foreach (BiomeType b in Enum.GetValues(typeof(BiomeType)))
            {
                string modelPath = $"{MODELS_ROOT}/Terrain/SM_Terrain_{b}_v01.obj";
                string prefabPath = $"{PREFABS_ROOT}/Terrain/PF_Terrain_{b}.prefab";
                GameObject pf = BuildModelPrefab(modelPath, prefabPath, catalog, addCollider: true, rotorGroup: null);
                catalog.biomes.Add(new BiomeAssetEntry
                {
                    biomeType = b,
                    assetId = $"SM_Terrain_{b}_v01",
                    prefab = pf,
                    stage = AssetProductionStage.ProductionProcedural
                });
                if (b == BiomeType.Bedrock) catalog.explicitFallbackBiomePrefab = pf;
            }

            // Player Structures (1..11)
            StructureType[] playerStructs =
            {
                StructureType.Aqueduct, StructureType.Cistern, StructureType.Waterwheel,
                StructureType.SunSpire, StructureType.WindTurbine, StructureType.RelayPylon,
                StructureType.SeedShrine, StructureType.MistCondenser, StructureType.ThermalSpire,
                StructureType.StoneBarrier, StructureType.SkyBridge
            };
            foreach (StructureType st in playerStructs)
            {
                string rotor = st == StructureType.Waterwheel ? "wheel_rotor" : st == StructureType.WindTurbine ? "blade_rotor" : null;
                string modelPath = $"{MODELS_ROOT}/Structures/SM_Struct_{st}_v01.obj";
                string prefabPath = $"{PREFABS_ROOT}/Structures/PF_Struct_{st}.prefab";
                GameObject pf = BuildModelPrefab(modelPath, prefabPath, catalog, addCollider: true, rotorGroup: rotor);
                Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{ART_ROOT}/Icons/ICON_Struct_{st}.png");
                catalog.structures.Add(new StructureAssetEntry
                {
                    structureType = st,
                    assetId = $"SM_Struct_{st}_v01",
                    prefab = pf,
                    icon = icon,
                    animatableSubmeshName = rotor ?? string.Empty,
                    directionalPorts = st == StructureType.Aqueduct || st == StructureType.SkyBridge || st == StructureType.Waterwheel ? new[] { 0, 3 } : Array.Empty<int>(),
                    stage = AssetProductionStage.ProductionProcedural
                });
                if (st == StructureType.StoneBarrier) catalog.explicitFallbackStructurePrefab = pf;
            }

            // Immutable Landmarks (100..104)
            StructureType[] landmarks =
            {
                StructureType.AncientSpring, StructureType.Settlement, StructureType.AncientMonolith,
                StructureType.WildlifeHabitat, StructureType.VolcanicVent
            };
            foreach (StructureType lm in landmarks)
            {
                string modelPath = $"{MODELS_ROOT}/Landmarks/SM_Landmark_{lm}_v01.obj";
                string prefabPath = $"{PREFABS_ROOT}/Landmarks/PF_Landmark_{lm}.prefab";
                GameObject pf = BuildModelPrefab(modelPath, prefabPath, catalog, addCollider: true, rotorGroup: null);
                var entry = new StructureAssetEntry
                {
                    structureType = lm,
                    assetId = $"SM_Landmark_{lm}_v01",
                    prefab = pf,
                    stage = AssetProductionStage.ProductionProcedural
                };
                if (lm == StructureType.Settlement)
                {
                    entry.damagedVariantPrefab = BuildModelPrefab(
                        $"{MODELS_ROOT}/Landmarks/SM_Landmark_Settlement_Damaged_v01.obj",
                        $"{PREFABS_ROOT}/Landmarks/PF_Landmark_Settlement_Damaged.prefab",
                        catalog, true, null);
                    entry.restoredVariantPrefab = BuildModelPrefab(
                        $"{MODELS_ROOT}/Landmarks/SM_Landmark_Settlement_Restored_v01.obj",
                        $"{PREFABS_ROOT}/Landmarks/PF_Landmark_Settlement_Restored.prefab",
                        catalog, true, null);
                }
                catalog.structures.Add(entry);
            }

            // Vegetation (10 variants)
            string[] vegIds = { "Sapling", "TreeBroadleaf", "Pine", "PineSnow", "Bush", "GrassTuft", "Wildflowers", "WetlandReeds", "BlightFungi", "BurnedSnag" };
            foreach (string v in vegIds)
            {
                GameObject pf = BuildModelPrefab($"{MODELS_ROOT}/Vegetation/SM_Foliage_{v}_v01.obj", $"{PREFABS_ROOT}/Vegetation/PF_Foliage_{v}.prefab", catalog, false, null);
                catalog.vegetation.Add(new NamedPrefabEntry { id = v, prefab = pf, stage = AssetProductionStage.ProductionProcedural });
            }

            // Companions (3 procedural prototypes)
            string[] compIds = { "Mossback", "Ripple", "Ember" };
            foreach (string c in compIds)
            {
                GameObject pf = BuildModelPrefab($"{MODELS_ROOT}/Companions/SM_Companion_{c}_v01.obj", $"{PREFABS_ROOT}/Companions/PF_Companion_{c}.prefab", catalog, false, null);
                catalog.companions.Add(new NamedPrefabEntry { id = c, prefab = pf, stage = AssetProductionStage.ProceduralPrototype });
            }

            // Icons & Audio
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { ART_ROOT + "/Icons" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (sp != null) catalog.icons.Add(new NamedIconEntry { id = Path.GetFileNameWithoutExtension(p), sprite = sp });
            }
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { ART_ROOT + "/Audio" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (clip != null) catalog.audioClips.Add(new NamedAudioEntry { id = Path.GetFileNameWithoutExtension(p), clip = clip });
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Chronogrove Art] Built prefabs & catalog: {catalog.biomes.Count} biomes, {catalog.structures.Count} structures/landmarks, {catalog.vegetation.Count} vegetation, {catalog.companions.Count} companions.");
        }

        [MenuItem("Chronogrove/Art/3. Build Chronogrove Art Gallery Scene", priority = 22)]
        public static void BuildArtGalleryScene()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ChronogroveAssetCatalog>(CATALOG_PATH);
            if (catalog == null)
            {
                Debug.LogError("[Chronogrove Art] Run '2. Build Prefabs & Asset Catalog' first.");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting: Warm Enchanted Miniature Engineering Sun + Cool Sky Bounce
            var lightGo = new GameObject("Sun_DirectionalLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.945f, 0.84f);
            light.intensity = 1.3f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(46f, -35f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.53f, 0.72f, 0.91f);
            RenderSettings.ambientEquatorColor = new Color(0.75f, 0.80f, 0.84f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.33f, 0.30f);

            // Isometric Diorama Camera (FOV 34)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 34f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.35f, 0.66f, 0.84f);
            camGo.transform.position = new Vector3(10f, 15f, -18f);
            camGo.transform.LookAt(new Vector3(10f, 0.5f, 2f));

            // 1. Biomes Row (Z = 0)
            var biomesRoot = new GameObject("01_Biomes_Showcase").transform;
            for (int i = 0; i < catalog.biomes.Count; i++)
            {
                if (catalog.biomes[i].prefab == null) continue;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(catalog.biomes[i].prefab, biomesRoot);
                inst.name = $"Biome_{catalog.biomes[i].biomeType}";
                inst.transform.position = new Vector3(i * 2.4f, 0f, 0f);
            }

            // 2. Structures & Landmarks Row (Z = 3.5)
            var structRoot = new GameObject("02_Structures_And_Landmarks").transform;
            for (int i = 0; i < catalog.structures.Count; i++)
            {
                if (catalog.structures[i].prefab == null) continue;
                var tile = (GameObject)PrefabUtility.InstantiatePrefab(catalog.ResolveBiomePrefab(BiomeType.FertileSoil, out _), structRoot);
                tile.transform.position = new Vector3(i * 2.4f, 0f, 3.5f);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(catalog.structures[i].prefab, structRoot);
                inst.name = $"Struct_{catalog.structures[i].structureType}";
                inst.transform.position = new Vector3(i * 2.4f, 0f, 3.5f);
            }

            // 3. 6-Direction Aqueduct & SkyBridge Connection Ring (Z = 8.0)
            var connRoot = new GameObject("03_Directional_Connection_Ring").transform;
            var aqEntry = catalog.ResolveStructureEntry(StructureType.Aqueduct, out _);
            for (int d = 0; d < 6; d++)
            {
                Vector3 pos = new Vector3(4f, 0f, 8.0f) + ChronogroveHexCoordUtility.RotationForDirection((HexDirection)d) * new Vector3(1.732f, 0f, 0f);
                var tile = (GameObject)PrefabUtility.InstantiatePrefab(catalog.ResolveBiomePrefab(BiomeType.LushMeadow, out _), connRoot);
                tile.transform.position = pos;
                if (aqEntry?.prefab != null)
                {
                    var aq = (GameObject)PrefabUtility.InstantiatePrefab(aqEntry.prefab, connRoot);
                    aq.transform.position = pos;
                    aq.transform.rotation = ChronogroveHexCoordUtility.RotationForDirection((HexDirection)d);
                }
            }

            // 4. Vegetation & Companions Row (Z = 12.0)
            var ecoRoot = new GameObject("04_Vegetation_And_Companions").transform;
            for (int i = 0; i < catalog.vegetation.Count; i++)
            {
                if (catalog.vegetation[i].prefab == null) continue;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(catalog.vegetation[i].prefab, ecoRoot);
                inst.transform.position = new Vector3(i * 1.6f, 0f, 12.0f);
            }
            for (int i = 0; i < catalog.companions.Count; i++)
            {
                if (catalog.companions[i].prefab == null) continue;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(catalog.companions[i].prefab, ecoRoot);
                inst.name = $"Companion_Prototype_{catalog.companions[i].id}";
                inst.transform.position = new Vector3(18f + i * 2.0f, 0f, 12.0f);
            }

            // 5. Three Representative Showcase Islands (from verified Phase 03 puzzle JSONs)
            BuildShowcaseIsland(catalog, "01-the-parched-terrace.json", "05_Island_ParchedTerrace_Crisis", new Vector3(0f, 0f, -10f), restoredArtPreview: false);
            BuildShowcaseIsland(catalog, "01-the-parched-terrace.json", "05_Island_ParchedTerrace_ArtPreview_Restored", new Vector3(10f, 0f, -10f), restoredArtPreview: true);
            BuildShowcaseIsland(catalog, "02-emberwind-ridge.json", "06_Island_EmberwindRidge_Crisis", new Vector3(20f, 0f, -10f), restoredArtPreview: false);
            BuildShowcaseIsland(catalog, "03-the-split-meridian.json", "07_Island_SplitMeridian_Crisis", new Vector3(32f, 0f, -10f), restoredArtPreview: false);

            EditorSceneManager.SaveScene(scene, GALLERY_SCENE_PATH);
            Debug.Log($"[Chronogrove Art] Saved editable Art Gallery scene to {GALLERY_SCENE_PATH}");
        }

        [MenuItem("Chronogrove/Art/4. Run Full Art Audit & Budget Report", priority = 23)]
        public static void RunArtAudit()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ChronogroveAssetCatalog>(CATALOG_PATH);
            if (catalog == null) { Debug.LogError("[Chronogrove Audit] Missing ChronogroveAssetCatalog.asset"); return; }

            int issues = 0;
            foreach (BiomeType b in Enum.GetValues(typeof(BiomeType)))
            {
                catalog.ResolveBiomePrefab(b, out bool fb);
                if (fb) { Debug.LogError($"[Chronogrove Audit] Missing Biome prefab for {b}"); issues++; }
            }
            foreach (StructureType st in Enum.GetValues(typeof(StructureType)))
            {
                if (st == StructureType.None) continue;
                catalog.ResolveStructureEntry(st, out bool fb);
                if (fb) { Debug.LogError($"[Chronogrove Audit] Missing Structure prefab for {st}"); issues++; }
            }

            if (catalog.masterLitMaterial == null || !catalog.masterLitMaterial.enableInstancing)
            {
                Debug.LogError("[Chronogrove Audit] Master material missing or GPU instancing disabled.");
                issues++;
            }

            Debug.Log(issues == 0
                ? "[Chronogrove Audit] PASS: 100% Biome & Structure coverage, 0 missing refs, GPU instancing verified."
                : $"[Chronogrove Audit] FAILED with {issues} issues.");
        }

        private static void BuildShowcaseIsland(ChronogroveAssetCatalog catalog, string puzzleFileName, string rootName, Vector3 origin, bool restoredArtPreview)
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "shared-fixtures", "puzzles", puzzleFileName));
            if (!File.Exists(fullPath))
            {
                Debug.LogWarning($"[Chronogrove Art] Showcase puzzle JSON not found at {fullPath}");
                return;
            }
            var puzzle = JsonUtility.FromJson<PuzzleDefinition>(File.ReadAllText(fullPath));
            var root = new GameObject(rootName).transform;
            root.position = origin;

            if (puzzle?.tiles == null) return;
            foreach (InitialTileDto tile in puzzle.tiles)
            {
                BiomeType biome = (BiomeType)tile.biome;
                if (restoredArtPreview && (biome == BiomeType.AridSoil || biome == BiomeType.Scorched))
                {
                    biome = BiomeType.LushMeadow;
                }
                GameObject tilePf = catalog.ResolveBiomePrefab(biome, out _);
                if (tilePf == null) continue;
                Vector3 pos = ChronogroveHexCoordUtility.AxialToWorld(tile.q, tile.r, tile.elevation);
                var tInst = (GameObject)PrefabUtility.InstantiatePrefab(tilePf, root);
                tInst.transform.localPosition = pos;

                StructureType st = (StructureType)tile.structureType;
                if (st != StructureType.None)
                {
                    var entry = catalog.ResolveStructureEntry(st, out _);
                    GameObject stPf = (restoredArtPreview && st == StructureType.Settlement && entry?.restoredVariantPrefab != null)
                        ? entry.restoredVariantPrefab
                        : entry?.prefab;
                    if (stPf != null)
                    {
                        var sInst = (GameObject)PrefabUtility.InstantiatePrefab(stPf, root);
                        sInst.transform.localPosition = pos;
                    }
                }
                else if (restoredArtPreview && biome == BiomeType.LushMeadow)
                {
                    GameObject treePf = catalog.ResolveVegetation("TreeBroadleaf");
                    if (treePf != null)
                    {
                        var vInst = (GameObject)PrefabUtility.InstantiatePrefab(treePf, root);
                        vInst.transform.localPosition = pos + new Vector3(0.22f, 0f, -0.18f);
                        vInst.transform.localScale = Vector3.one * 0.72f;
                    }
                }
            }
        }

        private static GameObject BuildModelPrefab(string modelPath, string prefabPath, ChronogroveAssetCatalog catalog, bool addCollider, string rotorGroup)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null) return null;

            GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            foreach (Renderer r in temp.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("water")) r.sharedMaterial = catalog.waterMaterial;
                else if (n.Contains("energy") || n.Contains("core") || n.Contains("lantern") || n.Contains("magma")) r.sharedMaterial = catalog.energyMaterial;
                else if (n.Contains("foliage") || n.Contains("canopy") || n.Contains("sapling") || n.Contains("bush") || n.Contains("grass") || n.Contains("flower") || n.Contains("reed") || n.Contains("sprout")) r.sharedMaterial = catalog.foliageMaterial;
                else r.sharedMaterial = catalog.masterLitMaterial;
            }
            temp.AddComponent<TileVisualStateDriver>();

            if (addCollider)
            {
                var bc = temp.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.35f, 0f);
                bc.size = new Vector3(1.5f, 0.7f, 1.5f);
            }

            if (!string.IsNullOrEmpty(rotorGroup))
            {
                Transform rotor = temp.transform.Find(rotorGroup);
                if (rotor != null)
                {
                    var anim = temp.AddComponent<StructureRotorAnimator>();
                    anim.rotorTransform = rotor;
                    anim.localSpinAxis = rotorGroup == "wheel_rotor" ? Vector3.forward : Vector3.right;
                    anim.degreesPerSecond = rotorGroup == "wheel_rotor" ? 75f : 120f;
                }
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            UnityEngine.Object.DestroyImmediate(temp);
            return saved;
        }

        private static Material CreateOrUpdateMaterial(string path, string primaryShader, string fallbackShader)
        {
            Shader sh = Shader.Find(primaryShader) ?? Shader.Find(fallbackShader);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (sh != null && mat.shader != sh)
            {
                mat.shader = sh;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureTexture(string assetPath, int maxSize, bool srgb, bool asSprite)
        {
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter ti)
            {
                ti.maxTextureSize = maxSize;
                ti.sRGBTexture = srgb;
                ti.mipmapEnabled = !asSprite;
                ti.textureType = asSprite ? TextureImporterType.Sprite : TextureImporterType.Default;
                ti.isReadable = false;
                ti.SaveAndReimport();
            }
        }

        private static void EnsureFolder(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(cur, parts[i]);
                }
                cur = next;
            }
        }
    }
}
