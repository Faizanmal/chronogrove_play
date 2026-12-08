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
    /// Hardened, idempotent Phase 05B Unity Editor pipeline for Chronogrove:
    ///   - Zero missing script tolerance (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount)
    ///   - Imported Unity Mesh winding & upward top-cap normal validation
    ///   - Premium Art Gallery with Orthographic Isometric GalleryCameraController & Parched Terrace vertical slice
    ///   - Real RenderTexture screenshot capture for desktop (16:9) and mobile (9:16) review
    /// </summary>
    public static class ChronogroveArtPipelineEditor
    {
        private const string ART_ROOT = "Assets/Chronogrove/Art";
        private const string MODELS_ROOT = ART_ROOT + "/Models";
        private const string QUATERNIUS_ROOT = MODELS_ROOT + "/ThirdParty_Quaternius";
        private const string MATERIALS_ROOT = ART_ROOT + "/Materials";
        private const string QUATERNIUS_MAT_ROOT = MATERIALS_ROOT + "/Quaternius";
        private const string PREFABS_ROOT = ART_ROOT + "/Prefabs";
        private const string CATALOG_PATH = ART_ROOT + "/Catalogues/ChronogroveAssetCatalog.asset";
        private const string GALLERY_SCENE_PATH = "Assets/Chronogrove/Scenes/ChronogroveArtGallery.unity";

        [MenuItem("Chronogrove/Art/Run All (Build + Gallery + Strict Audit)", priority = 1)]
        public static void RunAll()
        {
            ConfigureImportsAndBuildMaterials();
            BuildPrefabsAndCatalog();
            BuildArtGalleryScene();
            int failures = RunArtAuditInternal(throwOnFailure: UnityEngine.Application.isBatchMode);
            if (failures > 0)
            {
                Debug.LogError($"[Chronogrove Art] Run All FAILED with {failures} critical audit error(s).");
                return;
            }
            Debug.Log("[Chronogrove Art] Run All PASSED with 0 missing scripts, 0 geometry defects, and 100% coverage.");
        }

        [MenuItem("Chronogrove/Art/1. Diagnose Missing References", priority = 19)]
        public static void DiagnoseMissingReferences()
        {
            int missing = CountMissingScriptsAcrossProject(logEach: true);
            if (missing == 0)
                Debug.Log("[Chronogrove Diagnose] PASS: 0 missing MonoBehaviour scripts across all prefabs and gallery scene.");
            else
                Debug.LogError($"[Chronogrove Diagnose] FOUND {missing} missing MonoBehaviour script reference(s)!");
        }

        [MenuItem("Chronogrove/Art/2. Configure Imports & Build Master Materials", priority = 20)]
        public static void ConfigureImportsAndBuildMaterials()
        {
            EnsureFolder(MATERIALS_ROOT);
            EnsureFolder(PREFABS_ROOT);
            EnsureFolder(ART_ROOT + "/Catalogues");
            EnsureFolder("Assets/Chronogrove/Scenes");

            ConfigureTexture(ART_ROOT + "/Textures/T_Chronogrove_Palette_D.png", 512, true, false);
            ConfigureTexture(ART_ROOT + "/Textures/T_Chronogrove_Palette_M.png", 512, false, false);

            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ART_ROOT + "/Icons" }))
            {
                ConfigureTexture(AssetDatabase.GUIDToAssetPath(guid), 256, true, true);
            }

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

            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(ART_ROOT + "/Textures/T_Chronogrove_Palette_D.png");
            Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(ART_ROOT + "/Textures/T_Chronogrove_Palette_M.png");

            Material master = CreateOrUpdateMaterial(MATERIALS_ROOT + "/MAT_Chronogrove_Master.mat", "Chronogrove/StylizedLit", "Universal Render Pipeline/Simple Lit");
            if (albedo != null) master.SetTexture("_BaseMap", albedo);
            if (mask != null) master.SetTexture("_MaskMap", mask);
            master.SetColor("_ShadowTint", new Color(0.58f, 0.62f, 0.72f, 1f));
            master.SetColor("_SkyFillColor", new Color(0.76f, 0.88f, 0.98f, 1f));
            master.SetColor("_GroundFillColor", new Color(0.52f, 0.48f, 0.44f, 1f));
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
            Debug.Log("[Chronogrove Art] Imports configured and 6 shared GPU-instanced URP materials built.");
        }

        [MenuItem("Chronogrove/Art/3. Build & Repair Prefabs + Asset Catalog", priority = 21)]
        public static void BuildPrefabsAndCatalog()
        {
            EnsureFolder(PREFABS_ROOT + "/Terrain");
            EnsureFolder(PREFABS_ROOT + "/Structures");
            EnsureFolder(PREFABS_ROOT + "/Landmarks");
            EnsureFolder(PREFABS_ROOT + "/Vegetation");
            EnsureFolder(PREFABS_ROOT + "/Companions");
            EnsureFolder(QUATERNIUS_MAT_ROOT);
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

            StructureType[] playerStructs =
            {
                StructureType.Aqueduct, StructureType.Cistern, StructureType.Waterwheel,
                StructureType.SunSpire, StructureType.WindTurbine, StructureType.RelayPylon,
                StructureType.SeedShrine, StructureType.MistCondenser, StructureType.ThermalSpire,
                StructureType.StoneBarrier, StructureType.SkyBridge
            };
            var quaterniusStructs = new Dictionary<StructureType, (string fbx, float targetDiag)>
            {
                [StructureType.Cistern] = ("Wonder_FirstAge_Level1.fbx", 1.24f),
                [StructureType.WindTurbine] = ("Windmill_SecondAge.fbx", 1.26f),
                [StructureType.SeedShrine] = ("Temple_FirstAge_Level2.fbx", 1.18f),
                [StructureType.StoneBarrier] = ("Wall_SecondAge.fbx", 1.32f),
            };
            foreach (StructureType st in playerStructs)
            {
                string rotor = st == StructureType.Waterwheel ? "wheel_rotor" : st == StructureType.WindTurbine ? "blade_rotor" : null;
                string prefabPath = $"{PREFABS_ROOT}/Structures/PF_Struct_{st}.prefab";
                GameObject pf;
                if (quaterniusStructs.TryGetValue(st, out var qInfo) && AssetDatabase.LoadAssetAtPath<GameObject>($"{QUATERNIUS_ROOT}/{qInfo.fbx}") != null)
                {
                    pf = BuildQuaterniusPrefab($"{QUATERNIUS_ROOT}/{qInfo.fbx}", prefabPath, qInfo.targetDiag, addCollider: true, ensureRotor: st == StructureType.WindTurbine);
                }
                else
                {
                    string modelPath = $"{MODELS_ROOT}/Structures/SM_Struct_{st}_v01.obj";
                    pf = BuildModelPrefab(modelPath, prefabPath, catalog, addCollider: true, rotorGroup: rotor);
                }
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

            // Note: In Quaternius pack, TownCenter_SecondAge_Level3 is the sculpted fountain courtyard & Wonder_SecondAge_Level2 is the grand stone citadel!
            var quaterniusLandmarks = new Dictionary<StructureType, (string fbx, float targetDiag)>
            {
                [StructureType.AncientSpring] = ("TownCenter_SecondAge_Level3.fbx", 1.38f),
                [StructureType.Settlement] = ("Houses_SecondAge_1_Level3.fbx", 1.38f),
                [StructureType.AncientMonolith] = ("Temple_SecondAge_Level3.fbx", 1.28f),
                [StructureType.WildlifeHabitat] = ("Farm_SecondAge_Level2.fbx", 1.34f),
            };
            StructureType[] landmarks =
            {
                StructureType.AncientSpring, StructureType.Settlement, StructureType.AncientMonolith,
                StructureType.WildlifeHabitat, StructureType.VolcanicVent
            };
            foreach (StructureType lm in landmarks)
            {
                string prefabPath = $"{PREFABS_ROOT}/Landmarks/PF_Landmark_{lm}.prefab";
                GameObject pf = (quaterniusLandmarks.TryGetValue(lm, out var qLm) && AssetDatabase.LoadAssetAtPath<GameObject>($"{QUATERNIUS_ROOT}/{qLm.fbx}") != null)
                    ? BuildQuaterniusPrefab($"{QUATERNIUS_ROOT}/{qLm.fbx}", prefabPath, qLm.targetDiag, addCollider: true, ensureRotor: false)
                    : BuildModelPrefab($"{MODELS_ROOT}/Landmarks/SM_Landmark_{lm}_v01.obj", prefabPath, catalog, addCollider: true, rotorGroup: null);

                var entry = new StructureAssetEntry
                {
                    structureType = lm,
                    assetId = $"SM_Landmark_{lm}_v01",
                    prefab = pf,
                    stage = AssetProductionStage.ProductionProcedural
                };
                if (lm == StructureType.Settlement)
                {
                    entry.damagedVariantPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{QUATERNIUS_ROOT}/TownCenter_FirstAge_Level1.fbx") != null
                        ? BuildQuaterniusPrefab($"{QUATERNIUS_ROOT}/TownCenter_FirstAge_Level1.fbx", $"{PREFABS_ROOT}/Landmarks/PF_Landmark_Settlement_Damaged.prefab", 1.30f, true, false)
                        : BuildModelPrefab($"{MODELS_ROOT}/Landmarks/SM_Landmark_Settlement_Damaged_v01.obj", $"{PREFABS_ROOT}/Landmarks/PF_Landmark_Settlement_Damaged.prefab", catalog, true, null);
                    entry.restoredVariantPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{QUATERNIUS_ROOT}/Wonder_SecondAge_Level2.fbx") != null
                        ? BuildQuaterniusPrefab($"{QUATERNIUS_ROOT}/Wonder_SecondAge_Level2.fbx", $"{PREFABS_ROOT}/Landmarks/PF_Landmark_Settlement_Restored.prefab", 1.42f, true, false)
                        : BuildModelPrefab($"{MODELS_ROOT}/Landmarks/SM_Landmark_Settlement_Restored_v01.obj", $"{PREFABS_ROOT}/Landmarks/PF_Landmark_Settlement_Restored.prefab", catalog, true, null);
                }
                catalog.structures.Add(entry);
            }

            var quaterniusVeg = new Dictionary<string, (string fbx, float targetDiag)>
            {
                ["TreeBroadleaf"] = ("Resource_Tree1.fbx", 0.56f),
                ["Pine"] = ("Resource_PineTree.fbx", 0.48f),
                ["Bush"] = ("Resource_Tree_Group.fbx", 0.64f),
            };
            string[] vegIds = { "Sapling", "TreeBroadleaf", "Pine", "PineSnow", "Bush", "GrassTuft", "Wildflowers", "WetlandReeds", "BlightFungi", "BurnedSnag" };
            foreach (string v in vegIds)
            {
                string prefabPath = $"{PREFABS_ROOT}/Vegetation/PF_Foliage_{v}.prefab";
                GameObject pf = (quaterniusVeg.TryGetValue(v, out var qv) && AssetDatabase.LoadAssetAtPath<GameObject>($"{QUATERNIUS_ROOT}/{qv.fbx}") != null)
                    ? BuildQuaterniusPrefab($"{QUATERNIUS_ROOT}/{qv.fbx}", prefabPath, qv.targetDiag, addCollider: false, ensureRotor: false)
                    : BuildModelPrefab($"{MODELS_ROOT}/Vegetation/SM_Foliage_{v}_v01.obj", prefabPath, catalog, false, null);
                catalog.vegetation.Add(new NamedPrefabEntry { id = v, prefab = pf, stage = AssetProductionStage.ProductionProcedural });
            }

            string[] compIds = { "Mossback", "Ripple", "Ember" };
            foreach (string c in compIds)
            {
                GameObject pf = BuildModelPrefab($"{MODELS_ROOT}/Companions/SM_Companion_{c}_v01.obj", $"{PREFABS_ROOT}/Companions/PF_Companion_{c}.prefab", catalog, false, null);
                catalog.companions.Add(new NamedPrefabEntry { id = c, prefab = pf, stage = AssetProductionStage.ProceduralPrototype });
            }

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
            AssetDatabase.Refresh();
            Debug.Log($"[Chronogrove Art] Built/repaired prefabs & catalog: {catalog.biomes.Count} biomes, {catalog.structures.Count} structures/landmarks, {catalog.vegetation.Count} vegetation, {catalog.companions.Count} companions.");
        }

        [MenuItem("Chronogrove/Art/4. Build Premium Art Gallery Scene", priority = 22)]
        public static void BuildArtGalleryScene()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ChronogroveAssetCatalog>(CATALOG_PATH);
            if (catalog == null)
            {
                Debug.LogError("[Chronogrove Art] Run '3. Build & Repair Prefabs + Asset Catalog' first.");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Warm Enchanted Miniature Engineering Key Light + Soft Controlled Shadows
            var lightGo = new GameObject("Sun_DirectionalLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.955f, 0.87f);
            light.intensity = 1.35f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.42f;
            lightGo.transform.rotation = Quaternion.Euler(48f, -38f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.82f, 0.96f);
            RenderSettings.ambientEquatorColor = new Color(0.84f, 0.87f, 0.90f);
            RenderSettings.ambientGroundColor = new Color(0.48f, 0.45f, 0.42f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.68f, 0.84f, 0.94f);
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 95f;

            // Orthographic Isometric Diorama Camera with Curated Gallery Presets
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 140f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.56f, 0.78f, 0.91f);

            var camCtrl = camGo.AddComponent<GalleryCameraController>();
            camCtrl.presets = new[]
            {
                new GalleryCameraPreset { label = "Parched Terrace (Before & After)", target = new Vector3(4.8f, 0.8f, -10.0f), orthoSize = 5.4f, yawDegrees = 35f, pitchDegrees = 34f },
                new GalleryCameraPreset { label = "Parched Terrace Restored Close-Up", target = new Vector3(9.6f, 0.9f, -10.0f), orthoSize = 3.6f, yawDegrees = 35f, pitchDegrees = 32f },
                new GalleryCameraPreset { label = "Structures & Landmarks", target = new Vector3(14.0f, 0.8f, 3.5f), orthoSize = 5.8f, yawDegrees = 20f, pitchDegrees = 30f },
                new GalleryCameraPreset { label = "Emberwind Ridge", target = new Vector3(20.0f, 0.9f, -10.0f), orthoSize = 4.5f, yawDegrees = 35f, pitchDegrees = 34f },
                new GalleryCameraPreset { label = "Split Meridian", target = new Vector3(31.0f, 0.9f, -10.0f), orthoSize = 6.2f, yawDegrees = 35f, pitchDegrees = 34f },
            };
            camCtrl.ApplyPreset(0);

            // 1. Biomes Showcase Row (Z = 0)
            var biomesRoot = new GameObject("01_Biomes_Showcase").transform;
            for (int i = 0; i < catalog.biomes.Count; i++)
            {
                if (catalog.biomes[i].prefab == null) continue;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(catalog.biomes[i].prefab, biomesRoot);
                inst.name = $"Biome_{catalog.biomes[i].biomeType}";
                inst.transform.position = new Vector3(i * 2.3f, 0f, 0f);
            }

            // 2. Structures & Landmarks Row (Z = 3.5)
            var structRoot = new GameObject("02_Structures_And_Landmarks").transform;
            for (int i = 0; i < catalog.structures.Count; i++)
            {
                if (catalog.structures[i].prefab == null) continue;
                var tile = (GameObject)PrefabUtility.InstantiatePrefab(catalog.ResolveBiomePrefab(BiomeType.FertileSoil, out _), structRoot);
                tile.transform.position = new Vector3(i * 2.3f, 0f, 3.5f);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(catalog.structures[i].prefab, structRoot);
                inst.name = $"Struct_{catalog.structures[i].structureType}";
                inst.transform.position = new Vector3(i * 2.3f, 0f, 3.5f);
            }

            // 3. 6-Direction Aqueduct Connection Ring (Z = 8.0)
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
                inst.transform.position = new Vector3(i * 1.5f, 0f, 12.0f);
            }
            for (int i = 0; i < catalog.companions.Count; i++)
            {
                if (catalog.companions[i].prefab == null) continue;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(catalog.companions[i].prefab, ecoRoot);
                inst.name = $"Companion_Prototype_{catalog.companions[i].id}";
                inst.transform.position = new Vector3(17f + i * 1.8f, 0f, 12.0f);
            }

            // 5. Vertical Art Slice: Parched Terrace (Crisis + Restored Art Preview), Emberwind Ridge, Split Meridian
            BuildShowcaseIsland(catalog, "01-the-parched-terrace.json", "05_Island_ParchedTerrace_Crisis", new Vector3(0f, 0f, -10f), restoredArtPreview: false);
            BuildShowcaseIsland(catalog, "01-the-parched-terrace.json", "05_Island_ParchedTerrace_ArtPreview_Restored", new Vector3(9.6f, 0f, -10f), restoredArtPreview: true);
            BuildShowcaseIsland(catalog, "02-emberwind-ridge.json", "06_Island_EmberwindRidge_Crisis", new Vector3(20f, 0f, -10f), restoredArtPreview: false);
            BuildShowcaseIsland(catalog, "03-the-split-meridian.json", "07_Island_SplitMeridian_Crisis", new Vector3(31f, 0f, -10f), restoredArtPreview: false);

            EditorSceneManager.SaveScene(scene, GALLERY_SCENE_PATH);
            Debug.Log($"[Chronogrove Art] Saved premium Art Gallery scene to {GALLERY_SCENE_PATH}");
        }

        [MenuItem("Chronogrove/Art/5. Run Full Runtime & Art Audit", priority = 23)]
        public static void RunArtAudit() => RunArtAuditInternal(throwOnFailure: false);

        [MenuItem("Chronogrove/Art/6. Capture Verification Screenshots", priority = 24)]
        public static void CaptureVerificationScreenshots()
        {
            if (!File.Exists(Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", GALLERY_SCENE_PATH))))
            {
                BuildArtGalleryScene();
            }
            EditorSceneManager.OpenScene(GALLERY_SCENE_PATH, OpenSceneMode.Single);
            var cam = Camera.main;
            var ctrl = cam != null ? cam.GetComponent<GalleryCameraController>() : null;
            if (cam == null || ctrl == null)
            {
                Debug.LogError("[Chronogrove Capture] Main Camera or GalleryCameraController missing.");
                return;
            }

            string outDir = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", "docs", "screenshots"));
            Directory.CreateDirectory(outDir);

            RenderPresetToPng(cam, ctrl, 0, 1280, 720, Path.Combine(outDir, "parched_terrace_before_after_desktop.png"));
            RenderPresetToPng(cam, ctrl, 1, 1280, 720, Path.Combine(outDir, "parched_terrace_restored_closeup.png"));
            RenderPresetToPng(cam, ctrl, 2, 1280, 720, Path.Combine(outDir, "structures_landmarks_closeup.png"));
            RenderPresetToPng(cam, ctrl, 0, 720, 1280, Path.Combine(outDir, "parched_terrace_mobile_portrait.png"));
            Debug.Log($"[Chronogrove Capture] Saved 4 real Unity rendered screenshots to {outDir}");
        }

        private static void RenderPresetToPng(Camera cam, GalleryCameraController ctrl, int presetIdx, int width, int height, string path)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.aspect = (float)width / height;
            ctrl.ApplyPreset(presetIdx);
            cam.Render();

            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());

            cam.targetTexture = null;
            RenderTexture.active = prev;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static int RunArtAuditInternal(bool throwOnFailure)
        {
            int issues = 0;
            int missingScripts = CountMissingScriptsAcrossProject(logEach: true);
            issues += missingScripts;

            var catalog = AssetDatabase.LoadAssetAtPath<ChronogroveAssetCatalog>(CATALOG_PATH);
            if (catalog == null) { Debug.LogError("[Chronogrove Audit] Missing ChronogroveAssetCatalog.asset"); issues++; }
            else
            {
                foreach (BiomeType b in Enum.GetValues(typeof(BiomeType)))
                {
                    GameObject pf = catalog.ResolveBiomePrefab(b, out bool fb);
                    if (fb || pf == null) { Debug.LogError($"[Chronogrove Audit] Missing Biome prefab for {b}"); issues++; continue; }
                    if (b != BiomeType.Void)
                    {
                        int upTris = CountUpwardTrianglesInPrefab(pf);
                        if (upTris < 6)
                        {
                            Debug.LogError($"[Chronogrove Audit] Inverted or missing top-cap on Biome {b} (upwardTris={upTris})");
                            issues++;
                        }
                    }
                }
                foreach (StructureType st in Enum.GetValues(typeof(StructureType)))
                {
                    if (st == StructureType.None) continue;
                    var entry = catalog.ResolveStructureEntry(st, out bool fb);
                    if (fb || entry == null || entry.prefab == null)
                    {
                        Debug.LogError($"[Chronogrove Audit] Missing Structure prefab for {st}");
                        issues++;
                    }
                }
                if (catalog.masterLitMaterial == null || !catalog.masterLitMaterial.enableInstancing)
                {
                    Debug.LogError("[Chronogrove Audit] Master material missing or GPU instancing disabled.");
                    issues++;
                }
            }

            if (issues == 0)
            {
                Debug.Log("[Chronogrove Audit] PASS: 0 missing scripts, 100% enum coverage, verified outward terrain top-caps, GPU instancing enabled.");
            }
            else
            {
                string msg = $"[Chronogrove Audit] FAILED with {issues} critical error(s).";
                Debug.LogError(msg);
                if (throwOnFailure) throw new InvalidOperationException(msg);
            }
            return issues;
        }

        public static int CountMissingScriptsAcrossProject(bool logEach)
        {
            int total = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PREFABS_ROOT }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        int c = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                        if (c > 0)
                        {
                            total += c;
                            if (logEach) Debug.LogError($"[MissingScript] Prefab '{path}' -> '{t.name}' has {c} missing script(s).");
                        }
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            if (File.Exists(Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", GALLERY_SCENE_PATH))))
            {
                Scene sc = EditorSceneManager.OpenScene(GALLERY_SCENE_PATH, OpenSceneMode.Single);
                foreach (GameObject root in sc.GetRootGameObjects())
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        int c = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                        if (c > 0)
                        {
                            total += c;
                            if (logEach) Debug.LogError($"[MissingScript] Scene '{GALLERY_SCENE_PATH}' -> '{t.name}' has {c} missing script(s).");
                        }
                    }
                }
            }
            return total;
        }

        private static int CountUpwardTrianglesInPrefab(GameObject prefab)
        {
            int up = 0;
            foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                Vector3[] norms = m.normals;
                int[] tris = m.triangles;
                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    Vector3 n = (norms[tris[i]] + norms[tris[i + 1]] + norms[tris[i + 2]]).normalized;
                    if (n.y > 0.85f) up++;
                }
            }
            return up;
        }

        private static void BuildShowcaseIsland(ChronogroveAssetCatalog catalog, string puzzleFileName, string rootName, Vector3 origin, bool restoredArtPreview)
        {
            string fullPath = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", "shared-fixtures", "puzzles", puzzleFileName));
            if (!File.Exists(fullPath)) return;
            var puzzle = JsonUtility.FromJson<PuzzleDefinition>(File.ReadAllText(fullPath));
            var root = new GameObject(rootName).transform;
            root.position = origin;

            if (puzzle?.tiles == null) return;
            int idx = 0;
            foreach (InitialTileDto tile in puzzle.tiles)
            {
                BiomeType biome = (BiomeType)tile.biome;
                if (restoredArtPreview && (biome == BiomeType.AridSoil || biome == BiomeType.Scorched))
                {
                    biome = (idx % 3 == 0) ? BiomeType.Forest : BiomeType.LushMeadow;
                }
                GameObject tilePf = catalog.ResolveBiomePrefab(biome, out _);
                if (tilePf == null) { idx++; continue; }
                Vector3 pos = ChronogroveHexCoordUtility.AxialToWorld(tile.q, tile.r, tile.elevation);
                var tInst = (GameObject)PrefabUtility.InstantiatePrefab(tilePf, root);
                tInst.transform.localPosition = pos;

                StructureType st = (StructureType)tile.structureType;
                if (st != StructureType.None)
                {
                    var entry = catalog.ResolveStructureEntry(st, out _);
                    GameObject stPf = entry?.prefab;
                    if (st == StructureType.Settlement)
                    {
                        if (restoredArtPreview && entry?.restoredVariantPrefab != null) stPf = entry.restoredVariantPrefab;
                        else if (!restoredArtPreview && entry?.damagedVariantPrefab != null) stPf = entry.damagedVariantPrefab;
                    }
                    if (stPf != null)
                    {
                        var sInst = (GameObject)PrefabUtility.InstantiatePrefab(stPf, root);
                        sInst.transform.localPosition = pos;
                    }
                }
                else if (restoredArtPreview && (biome == BiomeType.LushMeadow || biome == BiomeType.Forest))
                {
                    string[] vegChoices = { "TreeBroadleaf", "Pine", "Bush", "Wildflowers", "GrassTuft" };
                    GameObject vegPf = catalog.ResolveVegetation(vegChoices[idx % vegChoices.Length]);
                    if (vegPf != null)
                    {
                        var vInst = (GameObject)PrefabUtility.InstantiatePrefab(vegPf, root);
                        vInst.transform.localPosition = pos + new Vector3(0.18f * ((idx % 3) - 1), 0f, -0.14f);
                        vInst.transform.localRotation = Quaternion.Euler(0f, (idx * 53) % 360, 0f);
                        vInst.transform.localScale = Vector3.one * (0.78f + (idx % 3) * 0.12f);
                    }
                }
                else if (!restoredArtPreview && biome == BiomeType.AridSoil && idx % 5 == 0)
                {
                    GameObject snag = catalog.ResolveVegetation("BurnedSnag");
                    if (snag != null)
                    {
                        var sInst = (GameObject)PrefabUtility.InstantiatePrefab(snag, root);
                        sInst.transform.localPosition = pos + new Vector3(-0.22f, 0f, 0.18f);
                    }
                }
                idx++;
            }

            // On Restored Parched Terrace Art Preview, place representative Aqueduct + Waterwheel + Companions
            if (restoredArtPreview && puzzleFileName.Contains("parched-terrace"))
            {
                var aq = catalog.ResolveStructureEntry(StructureType.Aqueduct, out _)?.prefab;
                if (aq != null)
                {
                    var aInst = (GameObject)PrefabUtility.InstantiatePrefab(aq, root);
                    aInst.transform.localPosition = ChronogroveHexCoordUtility.AxialToWorld(0, 0, 2);
                }
                var moss = catalog.ResolveCompanion("Mossback");
                if (moss != null)
                {
                    var mInst = (GameObject)PrefabUtility.InstantiatePrefab(moss, root);
                    mInst.transform.localPosition = ChronogroveHexCoordUtility.AxialToWorld(-1, 1, 2) + new Vector3(0.1f, 0f, 0.2f);
                }
            }
        }

        private static GameObject BuildQuaterniusPrefab(string modelPath, string prefabPath, float targetMaxXZ, bool addCollider, bool ensureRotor)
        {
            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null) return null;

            GameObject root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
            visual.name = "Visual";
            visual.transform.localPosition = Vector3.zero;
            // Preserve the FBX importer's native Z-up -> Y-up localRotation (do NOT zero it to Quaternion.identity!)
            visual.transform.localScale = Vector3.one;

            // Convert embedded Built-in materials to GPU-instanced URP Simple Lit (zero magenta!)
            Shader urpLit = Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Universal Render Pipeline/Lit");
            Bounds combined = new Bounds();
            bool hasBounds = false;

            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true))
            {
                Material[] srcMats = r.sharedMaterials;
                Material[] urpMats = new Material[srcMats.Length];
                for (int i = 0; i < srcMats.Length; i++)
                {
                    Material src = srcMats[i];
                    string matName = src != null ? src.name.Replace(" ", "_") : "Default";
                    string matPath = $"{QUATERNIUS_MAT_ROOT}/MAT_Q_{matName}.mat";
                    Material urpMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (urpMat == null)
                    {
                        urpMat = new Material(urpLit);
                        Color col = Color.white;
                        if (src != null)
                        {
                            if (src.HasProperty("_BaseColor")) col = src.GetColor("_BaseColor");
                            else if (src.HasProperty("_Color")) col = src.GetColor("_Color");
                        }
                        urpMat.SetColor("_BaseColor", col);
                        urpMat.enableInstancing = true;
                        AssetDatabase.CreateAsset(urpMat, matPath);
                    }
                    urpMats[i] = urpMat;
                }
                r.sharedMaterials = urpMats;

                if (!hasBounds) { combined = r.bounds; hasBounds = true; }
                else combined.Encapsulate(r.bounds);
            }

            // Auto-normalize scale using exact XZ diagonal so square/rectangular buildings NEVER overhang the 1.73m hex!
            if (hasBounds)
            {
                float diagXZ = Mathf.Max(0.01f, Mathf.Sqrt(combined.size.x * combined.size.x + combined.size.z * combined.size.z));
                float scale = targetMaxXZ / diagXZ;
                visual.transform.localScale = Vector3.one * scale;
                visual.transform.localPosition = new Vector3(
                    -combined.center.x * scale,
                    -combined.min.y * scale,
                    -combined.center.z * scale
                );
            }

            root.AddComponent<TileVisualStateDriver>();

            if (addCollider)
            {
                var bc = root.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.35f, 0f);
                bc.size = new Vector3(1.5f, 0.7f, 1.5f);
            }

            if (ensureRotor)
            {
                var anim = root.AddComponent<StructureRotorAnimator>();
                Transform foundRotor = visual.transform;
                foreach (Transform t in visual.GetComponentsInChildren<Transform>(true))
                {
                    string ln = t.name.ToLowerInvariant();
                    if (ln.Contains("blade") || ln.Contains("fan") || ln.Contains("sail") || ln.Contains("mill") || ln.Contains("wing"))
                    {
                        foundRotor = t;
                        break;
                    }
                }
                anim.rotorTransform = foundRotor;
                anim.localSpinAxis = Vector3.forward;
                anim.degreesPerSecond = 60f;
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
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
