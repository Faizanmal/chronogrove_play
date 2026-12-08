using System;
using System.IO;
using Chronogrove.Shared;
using Chronogrove.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Chronogrove.Tests.EditMode
{
    public sealed class ArtCatalogueValidationTests
    {
        [Test]
        public void ArtManifest_ExistsAndCoversAllBiomesAndStructures()
        {
            string manifestPath = Path.Combine(Application.dataPath, "Chronogrove", "Art", "asset_manifest.json");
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
            string simAsmdef = File.ReadAllText(Path.Combine(Application.dataPath, "Chronogrove", "Simulation", "Chronogrove.Simulation.asmdef"));
            string sharedAsmdef = File.ReadAllText(Path.Combine(Application.dataPath, "Chronogrove", "Shared", "Chronogrove.Shared.asmdef"));
            Assert.IsTrue(simAsmdef.Contains("\"noEngineReferences\": true"));
            Assert.IsTrue(sharedAsmdef.Contains("\"noEngineReferences\": true"));
        }
    }
}
