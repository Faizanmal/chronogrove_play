using Chronogrove.Presentation;
using Chronogrove.Shared;
using Chronogrove.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Chronogrove.Tests.EditMode
{
    public sealed class WorldRenderingTests
    {
        private const string WORLD_SCENE_PATH = "Assets/Chronogrove/Scenes/ChronogroveWorld.unity";

        [Test]
        public void ChronogroveWorldScene_LoadsWithZeroMissingScripts()
        {
            Scene sc = EditorSceneManager.OpenScene(WORLD_SCENE_PATH, OpenSceneMode.Single);
            int missing = 0;
            foreach (GameObject root in sc.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                }
            }
            Assert.AreEqual(0, missing, $"ChronogroveWorld.unity has {missing} missing scripts.");
        }

        [Test]
        public void ConnectedIslands_SingleIslandForParchedTerrace_AndMultipleForSplitMeridian()
        {
            EditorSceneManager.OpenScene(WORLD_SCENE_PATH, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindAnyObjectByType<ChronogroveWorldController>();
            Assert.IsNotNull(ctrl);

            Assert.IsTrue(ctrl.LoadPuzzleFromSharedFixtures("01-the-parched-terrace.json"));
            Assert.AreEqual(1, ctrl.worldRenderer.Islands.Count, "Parched Terrace should merge into 1 continuous floating island.");
            Assert.Greater(ctrl.worldRenderer.ActiveTileCount, 0);

            Assert.IsTrue(ctrl.LoadPuzzleFromSharedFixtures("03-the-split-meridian.json"));
            Assert.GreaterOrEqual(ctrl.worldRenderer.Islands.Count, 2, "Split Meridian must generate >= 2 disconnected floating islands.");
        }

        [Test]
        public void ContextualVoidVisibility_HiddenByDefault_ShownOnlyForSkyBridge()
        {
            EditorSceneManager.OpenScene(WORLD_SCENE_PATH, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindAnyObjectByType<ChronogroveWorldController>();
            ctrl.LoadPuzzleFromSharedFixtures("03-the-split-meridian.json");

            // Default: Void tiles hidden
            bool anyVoidActive = false;
            foreach (TileViewHandle h in ctrl.worldRenderer.Tiles)
            {
                if (h.isVoid && h.voidVisualRoot != null && h.voidVisualRoot.activeSelf) anyVoidActive = true;
            }
            Assert.IsFalse(anyVoidActive, "Void tiles must be hidden by default.");

            // Selecting SkyBridge reveals Void tiles
            ctrl.interactionController.SelectTool(StructureType.SkyBridge);
            bool anyVoidShown = false;
            foreach (TileViewHandle h in ctrl.worldRenderer.Tiles)
            {
                if (h.isVoid && h.voidVisualRoot != null && h.voidVisualRoot.activeSelf) anyVoidShown = true;
            }
            Assert.IsTrue(anyVoidShown, "Void tiles must appear when SkyBridge tool is selected.");

            // Selecting Aqueduct hides Void tiles again
            ctrl.interactionController.SelectTool(StructureType.Aqueduct);
            anyVoidActive = false;
            foreach (TileViewHandle h in ctrl.worldRenderer.Tiles)
            {
                if (h.isVoid && h.voidVisualRoot != null && h.voidVisualRoot.activeSelf) anyVoidActive = true;
            }
            Assert.IsFalse(anyVoidActive, "Void tiles must hide when non-SkyBridge tool is selected.");
        }

        [Test]
        public void IsometricStrategyCamera_FramesCompleteBoardAcrossDesktopAndPortraitViewports()
        {
            EditorSceneManager.OpenScene(WORLD_SCENE_PATH, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindAnyObjectByType<ChronogroveWorldController>();
            ctrl.LoadPuzzleFromSharedFixtures("01-the-parched-terrace.json");

            Camera cam = ctrl.strategyCamera.GetComponent<Camera>();
            float[] aspects = { 1280f / 720f, 1920f / 1080f, 720f / 1280f, 1080f / 1920f };
            foreach (float aspect in aspects)
            {
                cam.aspect = aspect;
                ctrl.strategyCamera.FrameBounds(ctrl.worldRenderer.ActiveBoardBounds, aspect, immediate: true);
                Assert.IsTrue(
                    ctrl.strategyCamera.IsBoundsFullyInsideViewport(ctrl.worldRenderer.ActiveBoardBounds),
                    $"Active board clipped at aspect {aspect:F3}!"
                );
            }
        }

        [Test]
        public void AuthoritativeParchedTerraceDemo_ExecutesRealSimulationAndUpdatesWorld()
        {
            EditorSceneManager.OpenScene(WORLD_SCENE_PATH, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindAnyObjectByType<ChronogroveWorldController>();
            SimulationResult result = ctrl.RunParchedTerraceRestorationDemo(skipToFinal: true);

            Assert.IsNotNull(result);
            Assert.IsTrue(result.Victory, "Authoritative Parched Terrace strategy must achieve Victory.");
            Assert.Greater(result.TotalScore, 5000);
            Assert.AreEqual(6, result.Snapshots.Length);
            Assert.AreEqual(0, ctrl.worldRenderer.UnknownAssetFallbackCount);
        }

        [Test]
        public void TileInteraction_AuthoritativeValidationAndSixDirectionRotation()
        {
            EditorSceneManager.OpenScene(WORLD_SCENE_PATH, OpenSceneMode.Single);
            var ctrl = UnityEngine.Object.FindAnyObjectByType<ChronogroveWorldController>();
            ctrl.LoadPuzzleFromSharedFixtures("01-the-parched-terrace.json");

            ctrl.interactionController.SelectTool(StructureType.Aqueduct, 0);
            for (int r = 0; r < 6; r++)
            {
                Assert.AreEqual(r, ctrl.interactionController.selectedRotation);
                ctrl.interactionController.RotateToolClockwise();
            }
            Assert.AreEqual(0, ctrl.interactionController.selectedRotation);

            // Tile 0 on Parched Terrace is immutable AncientSpring -> placement must be rejected authoritatively
            int springIdx = -1;
            foreach (TileViewHandle h in ctrl.worldRenderer.Tiles)
            {
                if (h.currentStructure == StructureType.AncientSpring) { springIdx = h.tileIndex; break; }
            }
            Assert.GreaterOrEqual(springIdx, 0);
            var invalid = ctrl.interactionController.EvaluatePlacementAt(springIdx);
            Assert.IsFalse(invalid.Valid, "Placing on immutable AncientSpring must be rejected.");
        }
    }
}
