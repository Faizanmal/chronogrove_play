using System;
using System.Collections.Generic;
using Chronogrove.Shared;
using UnityEngine;

namespace Chronogrove.Presentation
{
    public enum AssetProductionStage
    {
        ProductionProcedural = 0,
        ProceduralPrototype = 1,
        ExplicitFallback = 2
    }

    public enum EnergyVisualState
    {
        Disconnected = 0,
        ConnectedUnpowered = 1,
        Brownout = 2,
        FullyPowered = 3
    }

    public enum SettlementVisualState
    {
        Healthy = 0,
        WaterShortage = 1,
        EnergyShortage = 2,
        Damaged = 3,
        Critical = 4,
        Collapsed = 5,
        Restored = 6
    }

    public enum MonolithVisualState
    {
        Dormant = 0,
        Charging = 1,
        Activated = 2
    }

    [Serializable]
    public sealed class BiomeAssetEntry
    {
        public BiomeType biomeType;
        public string assetId;
        public GameObject prefab;
        public Color semanticColor = Color.white;
        public AssetProductionStage stage = AssetProductionStage.ProductionProcedural;
    }

    [Serializable]
    public sealed class StructureAssetEntry
    {
        public StructureType structureType;
        public string assetId;
        public GameObject prefab;
        public GameObject damagedVariantPrefab;
        public GameObject restoredVariantPrefab;
        public Sprite icon;
        public int[] directionalPorts = Array.Empty<int>();
        public string animatableSubmeshName = string.Empty;
        public AssetProductionStage stage = AssetProductionStage.ProductionProcedural;
    }

    [Serializable]
    public sealed class NamedPrefabEntry
    {
        public string id;
        public GameObject prefab;
        public AssetProductionStage stage = AssetProductionStage.ProductionProcedural;
    }

    [Serializable]
    public sealed class NamedIconEntry
    {
        public string id;
        public Sprite sprite;
    }

    [Serializable]
    public sealed class NamedAudioEntry
    {
        public string id;
        public AudioClip clip;
    }

    [Serializable]
    public sealed class QualityTierPreset
    {
        public string tierName = "Desktop";
        public int maxTextureSize = 1024;
        public float maxDevicePixelRatio = 2.0f;
        public float particleEmissionScale = 1.0f;
        public bool enableSoftShadows = true;
        public bool enableBloom = true;
    }

    [CreateAssetMenu(fileName = "ChronogroveAssetCatalog", menuName = "Chronogrove/Art/Asset Catalog")]
    public sealed class ChronogroveAssetCatalog : ScriptableObject
    {
        [Header("Master Materials")]
        public Material masterLitMaterial;
        public Material waterMaterial;
        public Material energyMaterial;
        public Material foliageMaterial;
        public Material validPreviewMaterial;
        public Material invalidPreviewMaterial;

        [Header("Explicit Safety Fallbacks")]
        public GameObject explicitFallbackBiomePrefab;
        public GameObject explicitFallbackStructurePrefab;

        [Header("Simulation-Driven Mappings")]
        public List<BiomeAssetEntry> biomes = new List<BiomeAssetEntry>();
        public List<StructureAssetEntry> structures = new List<StructureAssetEntry>();
        public List<NamedPrefabEntry> vegetation = new List<NamedPrefabEntry>();
        public List<NamedPrefabEntry> companions = new List<NamedPrefabEntry>();
        public List<NamedPrefabEntry> effects = new List<NamedPrefabEntry>();
        public List<NamedIconEntry> icons = new List<NamedIconEntry>();
        public List<NamedAudioEntry> audioClips = new List<NamedAudioEntry>();

        [Header("Rendering Quality Presets")]
        public QualityTierPreset desktopPreset = new QualityTierPreset
        {
            tierName = "Desktop",
            maxTextureSize = 1024,
            maxDevicePixelRatio = 2.0f,
            particleEmissionScale = 1.0f,
            enableSoftShadows = true,
            enableBloom = true
        };

        public QualityTierPreset mobilePreset = new QualityTierPreset
        {
            tierName = "Mobile",
            maxTextureSize = 512,
            maxDevicePixelRatio = 1.5f,
            particleEmissionScale = 0.5f,
            enableSoftShadows = false,
            enableBloom = false
        };

        public GameObject ResolveBiomePrefab(BiomeType biome, out bool usedFallback)
        {
            for (int i = 0; i < biomes.Count; i++)
            {
                if (biomes[i].biomeType == biome && biomes[i].prefab != null)
                {
                    usedFallback = false;
                    return biomes[i].prefab;
                }
            }
            usedFallback = true;
            return explicitFallbackBiomePrefab;
        }

        public StructureAssetEntry ResolveStructureEntry(StructureType structureType, out bool usedFallback)
        {
            for (int i = 0; i < structures.Count; i++)
            {
                if (structures[i].structureType == structureType && structures[i].prefab != null)
                {
                    usedFallback = false;
                    return structures[i];
                }
            }
            usedFallback = true;
            return null;
        }

        public GameObject ResolveVegetation(string id)
        {
            for (int i = 0; i < vegetation.Count; i++)
            {
                if (string.Equals(vegetation[i].id, id, StringComparison.Ordinal))
                {
                    return vegetation[i].prefab;
                }
            }
            return null;
        }

        public GameObject ResolveCompanion(string id)
        {
            for (int i = 0; i < companions.Count; i++)
            {
                if (string.Equals(companions[i].id, id, StringComparison.Ordinal))
                {
                    return companions[i].prefab;
                }
            }
            return null;
        }
    }
}
