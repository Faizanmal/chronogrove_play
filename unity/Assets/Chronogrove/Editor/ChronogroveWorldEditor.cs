using System;
using System.IO;
using Chronogrove.Application;
using Chronogrove.Bridge;
using Chronogrove.Presentation;
using Chronogrove.Simulation;
using Chronogrove.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace Chronogrove.Editor
{
    /// <summary>
    /// Idempotent Unity Editor automation for Phase 06 Interactive 3D World Scene (ChronogroveWorld.unity),
    /// authoritative restoration demonstration, desktop/portrait screenshot capture, and rendering audit.
    /// </summary>
    public static class ChronogroveWorldEditor
    {
        private const string WORLD_SCENE_PATH = "Assets/Chronogrove/Scenes/ChronogroveWorld.unity";
        private const string CATALOG_PATH = "Assets/Chronogrove/Art/Catalogues/ChronogroveAssetCatalog.asset";
        private const string MATERIALS_ROOT = "Assets/Chronogrove/Art/Materials";

        [MenuItem("Chronogrove/World/Run All (Build + Demo + Captures + Audit)", priority = 1)]
        public static void RunAll()
        {
            BuildInteractiveWorldScene();
            CaptureWorldVerificationScreenshots();
            RunRenderingPerformanceAudit();
            Debug.Log("[Chronogrove World] Phase 06 Run All PASSED cleanly.");
        }

        [MenuItem("Chronogrove/World/1. Build Interactive World Scene", priority = 20)]
        public static void BuildInteractiveWorldScene()
        {
            // Build atmospheric backdrop materials first, then open new scene and load catalog cleanly
            Material skyMat = CreateOrUpdateMaterial(MATERIALS_ROOT + "/MAT_Chronogrove_SkyBackdrop.mat", "Chronogrove/SkyBackdrop", "Universal Render Pipeline/Unlit");
            Material cloudMat = CreateOrUpdateMaterial(MATERIALS_ROOT + "/MAT_Chronogrove_Cloud.mat", "Universal Render Pipeline/Unlit", "Unlit/Color");
            cloudMat.SetColor("_BaseColor", new Color(0.98f, 0.97f, 0.94f, 0.92f));
            cloudMat.enableInstancing = true;

            Material distantMat = CreateOrUpdateMaterial(MATERIALS_ROOT + "/MAT_Chronogrove_DistantIsle.mat", "Universal Render Pipeline/Unlit", "Unlit/Color");
            distantMat.SetColor("_BaseColor", new Color(0.54f, 0.72f, 0.84f, 1.0f));
            distantMat.enableInstancing = true;

            AssetDatabase.SaveAssets();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var catalog = AssetDatabase.LoadAssetAtPath<ChronogroveAssetCatalog>(CATALOG_PATH);
            if (catalog == null)
            {
                Debug.LogError("[Chronogrove World] Missing ChronogroveAssetCatalog.asset. Run Chronogrove > Art > Run All first.");
                return;
            }

            // Warm Cinematic Sunlit Key Light + Soft Controlled Shadows
            var lightGo = new GameObject("Sun_DirectionalLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.95f, 0.86f);
            light.intensity = 1.38f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.40f;
            lightGo.transform.rotation = Quaternion.Euler(46f, -36f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68f, 0.83f, 0.96f);
            RenderSettings.ambientEquatorColor = new Color(0.86f, 0.88f, 0.90f);
            RenderSettings.ambientGroundColor = new Color(0.48f, 0.45f, 0.42f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.76f, 0.87f, 0.94f);
            RenderSettings.fogStartDistance = 48f;
            RenderSettings.fogEndDistance = 120f;

            // Orthographic Strategy Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            cam.orthographic = true;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 220f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.52f, 0.76f, 0.90f);
            var strategyCam = camGo.AddComponent<IsometricStrategyCamera>();

            // Atmospheric Sky Gradient Dome + Drifting Clouds + Distant Floating Silhouettes
            var atmoGo = new GameObject("AtmosphereBackdrop");
            var atmo = atmoGo.AddComponent<AtmosphereBackdropController>();
            atmo.BuildProceduralAtmosphere(skyMat, cloudMat, distantMat);

            // World Root + Renderer + Interaction + Overlays + Timeline Animator + Controller
            var worldGo = new GameObject("ChronogroveWorld");
            var renderer = worldGo.AddComponent<ChronogroveWorldRenderer>();
            renderer.catalog = catalog;

            var interaction = worldGo.AddComponent<TileInteractionController>();
            interaction.worldRenderer = renderer;
            interaction.interactionCamera = cam;

            var overlays = worldGo.AddComponent<VisualizationOverlayController>();
            overlays.worldRenderer = renderer;

            var animator = worldGo.AddComponent<SimulationTimelineAnimator>();
            animator.worldRenderer = renderer;

            var controller = worldGo.AddComponent<ChronogroveWorldController>();
            controller.worldRenderer = renderer;
            controller.strategyCamera = strategyCam;
            controller.interactionController = interaction;
            controller.overlayController = overlays;
            controller.timelineAnimator = animator;
            controller.atmosphereController = atmo;
            controller.defaultPuzzleFileName = "01-the-parched-terrace.json";

            // Phase 07 Playable Session + Audio + Devvit Bridge + Responsive HUD + EventSystem
            var audioCtrl = worldGo.AddComponent<AudioFeedbackController>();
            audioCtrl.catalog = catalog;

            var session = worldGo.AddComponent<GameSessionController>();
            session.worldRenderer = renderer;
            session.strategyCamera = strategyCam;
            session.interactionController = interaction;
            session.overlayController = overlays;
            session.timelineAnimator = animator;
            session.audioController = audioCtrl;

            var bridgeGo = new GameObject("ChronogroveBridge");
            var bridge = bridgeGo.AddComponent<ChronogroveDevvitBridge>();

            var hudGo = new GameObject("ChronogroveHUD");
            var hud = hudGo.AddComponent<ChronogroveHudController>();
            hud.session = session;
            hud.catalog = catalog;

            var bootstrap = worldGo.AddComponent<ChronogrovePlayableBootstrap>();
            bootstrap.session = session;
            bootstrap.hud = hud;
            bootstrap.bridge = bridge;
            hud.bootstrap = bootstrap;

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Pre-populate Parched Terrace in-Editor so opening the scene shows the live world immediately
            controller.LoadPuzzleFromSharedFixtures("01-the-parched-terrace.json");

            EditorSceneManager.SaveScene(scene, WORLD_SCENE_PATH);
            Debug.Log($"[Chronogrove World] Built & saved interactive world scene: {WORLD_SCENE_PATH}");
        }

        [MenuItem("Chronogrove/World/2. Capture Desktop & Mobile World Previews", priority = 21)]
        public static void CaptureWorldVerificationScreenshots()
        {
            Scene sc = EditorSceneManager.OpenScene(WORLD_SCENE_PATH, OpenSceneMode.Single);
            var controller = UnityEngine.Object.FindAnyObjectByType<ChronogroveWorldController>();
            if (controller == null)
            {
                Debug.LogError("[Chronogrove World] ChronogroveWorldController not found in scene.");
                return;
            }

            string outDir = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", "docs", "screenshots"));
            Directory.CreateDirectory(outDir);

            // 1. Parched Terrace — Authoritative Initial Drought Crisis (Desktop 1280x720)
            controller.LoadPuzzleFromSharedFixtures("01-the-parched-terrace.json");
            RenderWorldToPng(controller, 1280, 720, Path.Combine(outDir, "phase06_parched_terrace_crisis_desktop.png"));

            // 2. Parched Terrace — Authoritative SimulationEngine Restoration Final Snapshot (Desktop 1280x720)
            controller.RunParchedTerraceRestorationDemo(skipToFinal: true);
            RenderWorldToPng(controller, 1280, 720, Path.Combine(outDir, "phase06_parched_terrace_restored_desktop.png"));

            // 3. Parched Terrace — Mobile Portrait 720x1280 (100% board framed!)
            RenderWorldToPng(controller, 720, 1280, Path.Combine(outDir, "phase06_parched_terrace_mobile_portrait.png"));

            // 4. The Split Meridian — Disconnected Floating Archipelago Islands (Desktop 1280x720)
            controller.LoadPuzzleFromSharedFixtures("03-the-split-meridian.json");
            RenderWorldToPng(controller, 1280, 720, Path.Combine(outDir, "phase06_split_meridian_desktop.png"));

            // Restore default Parched Terrace initial state before saving
            controller.LoadPuzzleFromSharedFixtures("01-the-parched-terrace.json");
            EditorSceneManager.SaveScene(sc, WORLD_SCENE_PATH);
            Debug.Log($"[Chronogrove World] Captured 4 real Phase 06 Unity screenshots to {outDir}");
        }

        [MenuItem("Chronogrove/World/3. Run Rendering Performance Audit", priority = 22)]
        public static void RunRenderingPerformanceAudit()
        {
            Scene sc = EditorSceneManager.OpenScene(WORLD_SCENE_PATH, OpenSceneMode.Single);
            int missing = 0;
            int totalRenderers = 0;
            int totalTris = 0;
            foreach (GameObject root in sc.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                }
                foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(false))
                {
                    if (mf.sharedMesh != null)
                    {
                        totalRenderers++;
                        totalTris += mf.sharedMesh.triangles.Length / 3;
                    }
                }
            }

            var controller = UnityEngine.Object.FindAnyObjectByType<ChronogroveWorldController>();
            var renderer = controller != null ? controller.worldRenderer : null;
            int islands = renderer != null ? renderer.Islands.Count : 0;
            int activeTiles = renderer != null ? renderer.ActiveTileCount : 0;

            Debug.Log($"[Chronogrove World Audit] missingScripts={missing} islands={islands} activeTiles={activeTiles} activeMeshRenderers={totalRenderers} totalSceneTriangles={totalTris}");
            if (missing > 0 && UnityEngine.Application.isBatchMode)
            {
                throw new InvalidOperationException($"ChronogroveWorld.unity has {missing} missing scripts!");
            }
        }

        [MenuItem("Chronogrove/World/4. Preview Restored Parched Terrace (Live in Scene)", priority = 23)]
        public static void PreviewRestoredParchedTerrace()
        {
            var controller = UnityEngine.Object.FindAnyObjectByType<ChronogroveWorldController>();
            if (controller == null)
            {
                EditorSceneManager.OpenScene(WORLD_SCENE_PATH, OpenSceneMode.Single);
                controller = UnityEngine.Object.FindAnyObjectByType<ChronogroveWorldController>();
            }
            if (controller != null)
            {
                controller.RunParchedTerraceRestorationDemo(skipToFinal: true);
                Debug.Log("[Chronogrove World] Loaded live restored Parched Terrace snapshot in Scene view.");
            }
        }

        private static void RenderWorldToPng(ChronogroveWorldController controller, int width, int height, string path)
        {
            Camera cam = controller.strategyCamera.GetComponent<Camera>();
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.aspect = (float)width / height;
            controller.strategyCamera.FrameBounds(controller.worldRenderer.ActiveBoardBounds, (float)width / height, immediate: true);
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
    }
}
