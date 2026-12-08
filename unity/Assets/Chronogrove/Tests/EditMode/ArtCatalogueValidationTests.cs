using System;
using System.IO;
using Chronogrove.Editor;
using Chronogrove.Presentation;
using Chronogrove.Shared;
using Chronogrove.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Chronogrove.Tests.EditMode
{
    public sealed class ArtCatalogueValidationTests
    {
        private const string CATALOG_PATH = "Assets/Chronogrove/Art/Catalogues/ChronogroveAssetCatalog.asset";

        [Test]
        public void ArtManifest_ExistsAndCoversAllBiomesAndStructures()
        {
            string manifestPath = Path.Combine(UnityEngine.Application.dataPath, "Chronogrove", "Art", "asset_manifest.json");
            Assert.IsTrue(File.Exists(manifestPath), $"Missing asset_manifest.json at {manifestPath}");
            string json = File.ReadAllText(manifestPath);

            foreach (BiomeType biome in Enum.GetValues(typeof(BiomeType)))
            {
                Assert.IsTrue(json.Contains($"\"SM_Terrain_{biome}_v01\""), $"Missing terrain asset for BiomeType.{biome}");
            }

            foreach (StructureType st in Enum.GetValues(typeof(StructureType)))
            {
                if (st == StructureType.None) continue;
                bool hasStruct = json.Contains($"\"SM_Struct_{st}_v01\"");
                bool hasLandmark = json.Contains($"\"SM_Landmark_{st}_v01\"");
                Assert.IsTrue(hasStruct || hasLandmark, $"Missing 3D model asset for StructureType.{st}");
            }
        }

        [Test]
        public void SimulationAssemblies_RemainFreeOfUnityEngineDependencies()
        {
            string simAsmdef = File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "Chronogrove", "Simulation", "Chronogrove.Simulation.asmdef"));
            string sharedAsmdef = File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "Chronogrove", "Shared", "Chronogrove.Shared.asmdef"));
            Assert.IsTrue(simAsmdef.Contains("\"noEngineReferences\": true"));
            Assert.IsTrue(sharedAsmdef.Contains("\"noEngineReferences\": true"));
        }

        [Test]
        public void GeneratedPrefabsAndGalleryScene_HaveZeroMissingScripts()
        {
            int missing = ChronogroveArtPipelineEditor.CountMissingScriptsAcrossProject(logEach: true);
            Assert.AreEqual(0, missing, $"Expected 0 missing MonoBehaviour scripts across prefabs and gallery scene, found {missing}.");
        }

        [Test]
        public void AssetCatalog_CoversAllEnumsWithValidMaterialsAndOutwardTerrainTopCaps()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ChronogroveAssetCatalog>(CATALOG_PATH);
            Assert.IsNotNull(catalog, $"Missing {CATALOG_PATH}");
            Assert.IsNotNull(catalog.masterLitMaterial);
            Assert.IsTrue(catalog.masterLitMaterial.enableInstancing, "Master material must enable GPU instancing.");

            foreach (BiomeType biome in Enum.GetValues(typeof(BiomeType)))
            {
                GameObject pf = catalog.ResolveBiomePrefab(biome, out bool fb);
                Assert.IsFalse(fb, $"Biome {biome} fell back to explicit fallback.");
                Assert.IsNotNull(pf);
                Assert.IsNotNull(pf.GetComponent<TileVisualStateDriver>(), $"Missing TileVisualStateDriver on {pf.name}");

                if (biome != BiomeType.Void)
                {
                    int upwardTris = 0;
                    foreach (MeshFilter mf in pf.GetComponentsInChildren<MeshFilter>(true))
                    {
                        Mesh m = mf.sharedMesh;
                        Assert.IsNotNull(m, $"Null mesh on {pf.name}/{mf.name}");
                        Vector3[] norms = m.normals;
                        int[] tris = m.triangles;
                        for (int i = 0; i + 2 < tris.Length; i += 3)
                        {
                            Vector3 n = (norms[tris[i]] + norms[tris[i + 1]] + norms[tris[i + 2]]).normalized;
                            if (n.y > 0.85f) upwardTris++;
                        }
                    }
                    Assert.GreaterOrEqual(upwardTris, 6, $"Terrain {biome} lacks >= 6 upward-facing (+Y) top-cap triangles (found {upwardTris}).");
                }
            }

            foreach (StructureType st in Enum.GetValues(typeof(StructureType)))
            {
                if (st == StructureType.None) continue;
                var entry = catalog.ResolveStructureEntry(st, out bool fb);
                Assert.IsFalse(fb, $"Structure {st} fell back to explicit fallback.");
                Assert.IsNotNull(entry?.prefab);
                Assert.IsNotNull(entry.prefab.GetComponent<TileVisualStateDriver>(), $"Missing TileVisualStateDriver on {entry.prefab.name}");

                if (st == StructureType.Waterwheel || st == StructureType.WindTurbine)
                {
                    var rotor = entry.prefab.GetComponent<StructureRotorAnimator>();
                    Assert.IsNotNull(rotor, $"Missing StructureRotorAnimator on {st}");
                    Assert.IsNotNull(rotor.rotorTransform, $"Unassigned rotorTransform on {st}");
                }
            }
        }
    }
}
