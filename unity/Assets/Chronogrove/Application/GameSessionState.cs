using System;
using Chronogrove.Simulation;

namespace Chronogrove.Application
{
    public enum GameSessionPhase
    {
        Loading = 0,
        MissionIntroduction = 1,
        Planning = 2,
        PlacementPreview = 3,
        Simulating = 4,
        Playback = 5,
        Results = 6,
        Community = 7,
        ErrorRecovery = 8
    }

    [Serializable]
    public sealed class CrownThresholdsConfig
    {
        public string mode = "calibrated_v1";
        public int crown1 = 4500;
        public int crown2 = 6800;
        public int crown3 = 8500;

        public int ComputeCrowns(bool victory, int totalScore)
        {
            if (!victory) return 0;
            if (totalScore >= crown3) return 3;
            if (totalScore >= crown2) return 2;
            if (totalScore >= crown1) return 1;
            return 1; // Any verified victory earns at least 1 crown
        }
    }

    /// <summary>
    /// Six-axis strategy fingerprint derived strictly from authoritative SimulationResult metrics.
    /// </summary>
    [Serializable]
    public sealed class SolutionDnaProfile
    {
        public float waterSecurity;
        public float energyResilience;
        public float biodiversity;
        public float constructionEfficiency;
        public float infrastructurePreservation;
        public float synergyMastery;
        public string strategyLabel;

        public static SolutionDnaProfile FromResult(SimulationResult result, int maxAP, int usedAP)
        {
            if (result == null || result.ScoreBreakdown == null) return new SolutionDnaProfile { strategyLabel = "Unverified" };
            var sb = result.ScoreBreakdown;

            float waterSum = 0f;
            float energySum = 0f;
            int activeTiles = 0;
            if (result.FinalState?.Tiles != null)
            {
                for (int i = 0; i < result.FinalState.Tiles.Length; i++)
                {
                    var t = result.FinalState.Tiles[i];
                    if (t.Biome == Chronogrove.Shared.BiomeType.Void) continue;
                    activeTiles++;
                    waterSum += Clamp01((t.Water + t.Moisture) / 1000f);
                    energySum += Clamp01((t.AllocatedEnergy + t.GeneratedEnergy) / 500f);
                }
            }

            float water = activeTiles > 0 ? Clamp01(waterSum / activeTiles * 1.4f) : 0f;
            float energy = activeTiles > 0 ? Clamp01(energySum / activeTiles * 2.5f) : 0f;
            float bio = Clamp01((sb.biodiversity + sb.vegetation) / 1750f);
            float eff = sb.efficiency > 0 ? Clamp01(sb.efficiency / 2000f) : (maxAP > 0 ? Clamp01(1f - (usedAP / (float)maxAP) * 0.65f) : 0.5f);
            float infra = Clamp01((sb.baseVictory + sb.infrastructure) / 4000f);
            float syn = Clamp01(sb.synergy / 1000f);

            string label = "Balanced Worldkeeper";
            if (water >= 0.75f && bio >= 0.65f) label = "Hydro-Ecological Restorer";
            else if (energy >= 0.75f && eff >= 0.70f) label = "Precision Grid Architect";
            else if (eff >= 0.80f) label = "Minimalist Strategist";
            else if (syn >= 0.60f) label = "Chain-Reaction Master";
            else if (infra >= 0.85f) label = "Sanctuary Guardian";

            return new SolutionDnaProfile
            {
                waterSecurity = water,
                energyResilience = energy,
                biodiversity = bio,
                constructionEfficiency = eff,
                infrastructurePreservation = infra,
                synergyMastery = syn,
                strategyLabel = label
            };
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
