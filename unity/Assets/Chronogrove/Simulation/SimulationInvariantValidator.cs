using System.Collections.Generic;
using Chronogrove.Shared;

namespace Chronogrove.Simulation
{
    public readonly struct InvariantViolation
    {
        public string Code { get; }
        public int TileIndex { get; }
        public string Message { get; }

        public InvariantViolation(string code, int tileIndex, string message)
        {
            Code = code;
            TileIndex = tileIndex;
            Message = message;
        }
    }

    public static class SimulationInvariantValidator
    {
        public static List<InvariantViolation> Validate(SimulationState state)
        {
            var violations = new List<InvariantViolation>();

            if (state.RemainingAP < 0 || state.RemainingAP > state.MaxAP)
            {
                violations.Add(new InvariantViolation("INV_AP_OUT_OF_BOUNDS", -1, $"RemainingAP={state.RemainingAP}"));
            }

            foreach (var kv in state.Inventory)
            {
                if (kv.Value < 0)
                {
                    violations.Add(new InvariantViolation("INV_NEGATIVE_INVENTORY", -1, $"Struct={kv.Key} Count={kv.Value}"));
                }
            }

            if (state.WaterLedgers != null && state.WaterLedgers.Count > 0)
            {
                WaterLedger wl = state.WaterLedgers[state.WaterLedgers.Count - 1];
                if (wl.Tick == state.Tick)
                {
                    int lhs = wl.FinalLiquidWater + wl.FinalStoredWater;
                    int rhs = wl.InitialLiquidWater + wl.InitialStoredWater + wl.ExternalGeneration + wl.RainfallInput - wl.EvaporationLoss - wl.OverflowLoss;
                    if (lhs != rhs)
                    {
                        violations.Add(new InvariantViolation("INV_WATER_CONSERVATION", -1, $"Tick {state.Tick}: end({lhs}) != expected({rhs})"));
                    }
                }
            }

            if (state.EnergyLedgers != null && state.EnergyLedgers.Count > 0)
            {
                EnergyLedger el = state.EnergyLedgers[state.EnergyLedgers.Count - 1];
                if (el.Tick == state.Tick)
                {
                    if (el.TotalAllocated + el.UnallocatedSurplus != el.TotalGenerated)
                    {
                        violations.Add(new InvariantViolation("INV_ENERGY_CONSERVATION", -1, $"Tick {state.Tick}: alloc({el.TotalAllocated})+surplus({el.UnallocatedSurplus}) != gen({el.TotalGenerated})"));
                    }
                    if (el.TotalAllocated > el.TotalGenerated)
                    {
                        violations.Add(new InvariantViolation("INV_ENERGY_OVERALLOCATED", -1, $"Tick {state.Tick}: alloc({el.TotalAllocated}) > gen({el.TotalGenerated})"));
                    }
                }
            }

            for (int i = 0; i < state.Tiles.Length; i++)
            {
                TileState t = state.Tiles[i];
                if (t.Index != i)
                {
                    violations.Add(new InvariantViolation("INV_TILE_INDEX_MISMATCH", i, $"Index={t.Index}"));
                }
                if (t.Water < 0 || t.Water > 2000)
                {
                    violations.Add(new InvariantViolation("INV_WATER_BOUNDS", i, $"Water={t.Water}"));
                }
                if (t.Moisture < 0 || t.Moisture > 1000)
                {
                    violations.Add(new InvariantViolation("INV_MOISTURE_BOUNDS", i, $"Moisture={t.Moisture}"));
                }
                if (t.GeneratedEnergy < 0 || t.GeneratedEnergy > 2000)
                {
                    violations.Add(new InvariantViolation("INV_GEN_ENERGY_BOUNDS", i, $"Gen={t.GeneratedEnergy}"));
                }
                if (t.AllocatedEnergy < 0 || t.AllocatedEnergy > 2000)
                {
                    violations.Add(new InvariantViolation("INV_ALLOC_ENERGY_BOUNDS", i, $"Alloc={t.AllocatedEnergy}"));
                }
                if (t.Fertility < 0 || t.Fertility > 1000)
                {
                    violations.Add(new InvariantViolation("INV_FERTILITY_BOUNDS", i, $"Fert={t.Fertility}"));
                }
                if (t.Fire < 0 || t.Fire > 1000)
                {
                    violations.Add(new InvariantViolation("INV_FIRE_BOUNDS", i, $"Fire={t.Fire}"));
                }
                if (t.Blight < 0 || t.Blight > 1000)
                {
                    violations.Add(new InvariantViolation("INV_BLIGHT_BOUNDS", i, $"Blight={t.Blight}"));
                }
                if (t.Biodiversity < 0 || t.Biodiversity > 1000)
                {
                    violations.Add(new InvariantViolation("INV_BIODIVERSITY_BOUNDS", i, $"Bio={t.Biodiversity}"));
                }
                if (t.StoredWater < 0 || t.StoredWater > 1500)
                {
                    violations.Add(new InvariantViolation("INV_STORED_WATER_BOUNDS", i, $"Stored={t.StoredWater}"));
                }
                if (t.Stability < 0 || t.Stability > 1000)
                {
                    violations.Add(new InvariantViolation("INV_STABILITY_BOUNDS", i, $"Stab={t.Stability}"));
                }
                if (t.Biome == BiomeType.Void && t.StructureType != StructureType.SkyBridge)
                {
                    if (t.Water != 0 || t.Moisture != 0 || t.Fire != 0 || t.Blight != 0 || t.Biodiversity != 0)
                    {
                        violations.Add(new InvariantViolation("INV_VOID_ISOLATION", i, "Void tile has non-zero state"));
                    }
                }
            }

            return violations;
        }
    }
}
