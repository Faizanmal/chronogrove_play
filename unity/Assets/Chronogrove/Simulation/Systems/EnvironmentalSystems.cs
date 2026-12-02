using System;
using System.Collections.Generic;
using Chronogrove.Shared;

namespace Chronogrove.Simulation.Systems
{
    public static class EnvironmentalSystems
    {
        private static bool IsLushBiome(BiomeType b) =>
            b == BiomeType.LushMeadow || b == BiomeType.Forest || b == BiomeType.Wetland;

        private static bool IsFlammableBiome(BiomeType b) =>
            b == BiomeType.FertileSoil || b == BiomeType.LushMeadow || b == BiomeType.Forest;

        private static bool IsValidEventType(int t) => t >= 1 && t <= 12;

        private static void RecordCausal(
            SimulationState state,
            SimulationPhaseId phase,
            string eventType,
            int sourceTileIndex,
            int targetTileIndex,
            int sourceStructureId,
            int beforeValue,
            int afterValue,
            string reasonCode)
        {
            if (!state.CaptureTelemetry || state.CausalEvents.Count >= state.MaxTelemetryEvents)
            {
                return;
            }
            state.CausalEvents.Add(new CausalEvent
            {
                Tick = state.Tick,
                Phase = phase,
                EventId = state.NextCausalEventId++,
                EventType = eventType,
                SourceTileIndex = sourceTileIndex,
                TargetTileIndex = targetTileIndex,
                SourceStructureId = sourceStructureId,
                BeforeValue = beforeValue,
                AfterValue = afterValue,
                ReasonCode = reasonCode
            });
        }

        private static void AddUniqueSynergy(SimulationState state, string synergyId)
        {
            if (!state.Synergies.Contains(synergyId))
            {
                state.Synergies.Add(synergyId);
                state.Synergies.Sort(StringComparer.Ordinal);
            }
        }

        private static bool HasAdjacentStructure(
            HexGrid grid,
            TileState[] tiles,
            int tileIndex,
            StructureType targetType,
            bool requireIntact)
        {
            for (int d = 0; d < 6; d++)
            {
                int nIdx = grid.GetNeighborIndex(tileIndex, (HexDirection)d);
                if (nIdx < 0) continue;
                TileState nt = tiles[nIdx];
                if (nt.StructureType == targetType && (!requireIntact || nt.StructureIntact == 1))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsThermalSpireActive(HexGrid grid, TileState[] tiles, int tileIndex)
        {
            TileState t = tiles[tileIndex];
            if (t.StructureType != StructureType.ThermalSpire || t.StructureIntact != 1) return false;
            return t.PreviousTickEnergy >= 250 ||
                   HasAdjacentStructure(grid, tiles, tileIndex, StructureType.VolcanicVent, true);
        }

        // Phase 1: EnvironmentalEventSystem
        public static void ExecuteEnvironmentalEvents(SimulationState state, PuzzleDefinition puzzle)
        {
            ActiveTickModifiers m = state.ActiveModifiers;
            m.TempDelta = 0;
            m.EvapDelta = 0;
            m.PrecipDelta = 0;
            m.SpringBoost = 0;
            m.SunDelta = 0;
            m.AshDelta = 0;
            m.WindDirectionOverride = -1;
            m.WindSpeedOverride = -1;
            m.EnergyPenaltyPermille = 0;
            m.SpringReductionPermille = 0;

            var sorted = new List<ScheduledEventDto>(puzzle.events ?? Array.Empty<ScheduledEventDto>());
            sorted.Sort((a, b) =>
            {
                int tCmp = a.tick.CompareTo(b.tick);
                return tCmp != 0 ? tCmp : string.CompareOrdinal(a.id, b.id);
            });

            for (int eIdx = 0; eIdx < sorted.Count; eIdx++)
            {
                ScheduledEventDto ev = sorted[eIdx];
                if (!IsValidEventType(ev.eventType))
                {
                    throw new ArgumentException($"Unknown ScheduledEvent eventType {ev.eventType} on event \"{ev.id}\"");
                }
                int duration = ev.duration > 0 ? ev.duration : 2;
                bool isActive = state.Tick >= ev.tick && state.Tick < ev.tick + duration;
                bool isTrigger = state.Tick == ev.tick;

                switch (ev.eventType)
                {
                    case 1: // Heatwave
                        if (isActive) { m.TempDelta += ev.paramA; m.EvapDelta += ev.paramB; }
                        break;
                    case 2: // HeavyRainfall
                        if (isActive) { m.PrecipDelta += ev.paramA; m.SpringBoost += ev.paramB; }
                        break;
                    case 3: // WindShift
                        if (isActive)
                        {
                            if (HexGrid.IsValidDirection(ev.paramA)) m.WindDirectionOverride = ev.paramA;
                            m.WindSpeedOverride = FixedPointMath.Clamp(ev.paramB, 0, 1000);
                        }
                        break;
                    case 4: // WildfireIgnition
                        if (isTrigger && ev.tileIndex >= 0 && ev.tileIndex < state.Tiles.Length)
                        {
                            TileState t = state.Tiles[ev.tileIndex];
                            if (t.Biome != BiomeType.Void)
                            {
                                int before = t.Fire;
                                t.Fire = FixedPointMath.Clamp(Math.Max(t.Fire, ev.paramA), 0, 1000);
                                if (t.Fire > 0)
                                {
                                    state.TileEverBurned[ev.tileIndex] = true;
                                    state.AnyHazardBreach = true;
                                }
                                RecordCausal(state, SimulationPhaseId.EnvironmentalEvents, "WILDFIRE_IGNITED",
                                    ev.tileIndex, ev.tileIndex, 0, before, t.Fire, ev.id);
                            }
                        }
                        break;
                    case 5: // ColdWave
                        if (isActive) { m.TempDelta += ev.paramA; m.SunDelta += ev.paramB; }
                        break;
                    case 6: // VolcanicAsh
                        if (isActive) { m.AshDelta += ev.paramA; m.TempDelta += ev.paramB; }
                        break;
                    case 7: // BlightOutbreak
                        if (isTrigger && ev.tileIndex >= 0 && ev.tileIndex < state.Tiles.Length)
                        {
                            TileState t = state.Tiles[ev.tileIndex];
                            if (t.Biome != BiomeType.Void)
                            {
                                int before = t.Blight;
                                t.Blight = FixedPointMath.Clamp(Math.Max(t.Blight, ev.paramA), 0, 1000);
                                if (t.Blight > 0)
                                {
                                    state.TileEverBlighted[ev.tileIndex] = true;
                                    state.AnyHazardBreach = true;
                                }
                                RecordCausal(state, SimulationPhaseId.EnvironmentalEvents, "BLIGHT_OUTBREAK",
                                    ev.tileIndex, ev.tileIndex, 0, before, t.Blight, ev.id);
                            }
                        }
                        break;
                    case 8: // Drought
                        if (isActive) { m.EvapDelta += ev.paramA; m.PrecipDelta -= ev.paramB; }
                        break;
                    case 9: // FloodSurge
                        if (isTrigger)
                        {
                            if (ev.tileIndex < 0 || (ev.tileIndex < state.Tiles.Length && state.Tiles[ev.tileIndex].Biome != BiomeType.Void))
                            {
                                m.SpringBoost += ev.paramA;
                            }
                        }
                        break;
                    case 10: // EnergyDisruption
                        if (isActive) m.EnergyPenaltyPermille = FixedPointMath.Clamp(m.EnergyPenaltyPermille + ev.paramA, 0, 1000);
                        break;
                    case 11: // ResourceDisruption
                        if (isActive) m.SpringReductionPermille = FixedPointMath.Clamp(m.SpringReductionPermille + ev.paramA, 0, 1000);
                        break;
                    case 12: // RecoveryEvent
                        if (isActive) { m.TempDelta += ev.paramA; m.AshDelta -= ev.paramB; }
                        break;
                }
            }
        }

        // Phase 2: ClimateSystem
        public static void ExecuteClimate(SimulationState state, PuzzleDefinition puzzle)
        {
            InitialEnvironmentDto b = puzzle.initialEnvironment;
            ActiveTickModifiers m = state.ActiveModifiers;
            EnvironmentState env = state.Environment;

            env.BaseTemperature = FixedPointMath.Clamp(b.baseTemperature + m.TempDelta, -300, 600);
            env.WindDirection = m.WindDirectionOverride >= 0 && HexGrid.IsValidDirection(m.WindDirectionOverride)
                ? m.WindDirectionOverride
                : b.windDirection;
            env.WindSpeed = FixedPointMath.Clamp(m.WindSpeedOverride >= 0 ? m.WindSpeedOverride : b.windSpeed, 0, 1000);
            env.Sunlight = FixedPointMath.Clamp(b.sunlight + m.SunDelta, 0, 1000);
            env.Precipitation = FixedPointMath.Clamp(b.precipitation + m.PrecipDelta, 0, 1000);
            env.EvaporationRate = FixedPointMath.Clamp(b.evaporationRate + m.EvapDelta, 0, 500);
            env.AshDensity = FixedPointMath.Clamp(b.ashDensity + m.AshDelta, 0, 1000);

            var grid = new HexGrid(state.Radius);
            TileState[] tiles = state.Tiles;

            for (int i = 0; i < tiles.Length; i++)
            {
                TileState t = tiles[i];
                if (t.Biome == BiomeType.Void) continue;

                int targetTemp = env.BaseTemperature - (t.Elevation - 1) * 15;
                if (t.Biome == BiomeType.Forest) targetTemp -= 20;

                int adjForest = 0;
                bool adjVent = false;
                bool adjActiveThermal = false;
                for (int d = 0; d < 6; d++)
                {
                    int nIdx = grid.GetNeighborIndex(i, (HexDirection)d);
                    if (nIdx < 0) continue;
                    TileState nt = tiles[nIdx];
                    if (nt.Biome == BiomeType.Forest) adjForest++;
                    if (nt.StructureType == StructureType.VolcanicVent && nt.StructureIntact == 1) adjVent = true;
                    if (IsThermalSpireActive(grid, tiles, nIdx)) adjActiveThermal = true;
                }

                targetTemp -= Math.Min(3, adjForest) * 5;
                if (t.StructureType == StructureType.VolcanicVent && t.StructureIntact == 1) targetTemp += 120;
                else if (adjVent) targetTemp += 60;

                if (IsThermalSpireActive(grid, tiles, i)) targetTemp += 160;
                else if (adjActiveThermal) targetTemp += 120;

                targetTemp = FixedPointMath.Clamp(targetTemp, -300, 600);
                int diff = targetTemp - t.Temperature;
                int step = Math.Abs(diff) <= 1 ? diff : FixedPointMath.DivTrunc(diff, 2);
                t.Temperature = FixedPointMath.Clamp(t.Temperature + step, -300, 600);
            }
        }

        // Phase 3: HydrologySystem
        public static void ExecuteHydrology(SimulationState state, PuzzleDefinition puzzle)
        {
            var grid = new HexGrid(state.Radius);
            TileState[] tiles = state.Tiles;
            int n = tiles.Length;
            ActiveTickModifiers m = state.ActiveModifiers;

            int initialLiquid = 0;
            int initialStored = 0;
            for (int i = 0; i < n; i++)
            {
                initialLiquid += tiles[i].Water;
                initialStored += tiles[i].StoredWater;
            }

            int externalGen = 0;
            int rainfallInput = 0;
            int internalTransfers = 0;
            int evapLoss = 0;
            int overflowLoss = 0;

            int springFactor = FixedPointMath.Clamp(1000 - m.SpringReductionPermille, 0, 1000);
            int rainPerTile = FixedPointMath.DivTrunc(state.Environment.Precipitation, 2);

            for (int i = 0; i < n; i++)
            {
                TileState t = tiles[i];
                if (t.Biome == BiomeType.Void && t.StructureType != StructureType.SkyBridge) continue;
                if (t.Temperature < 0) continue;

                if (t.StructureType == StructureType.AncientSpring && t.StructureIntact == 1)
                {
                    int add = FixedPointMath.Clamp(FixedPointMath.MulDiv(600, springFactor, 1000) + m.SpringBoost, 0, 1200);
                    t.Water += add;
                    externalGen += add;
                    RecordCausal(state, SimulationPhaseId.Hydrology, "SPRING_OUTPUT", i, i, t.StructureId, t.Water - add, t.Water, "ANCIENT_SPRING");
                }
                if (t.Biome != BiomeType.Void && rainPerTile > 0)
                {
                    t.Water += rainPerTile;
                    rainfallInput += rainPerTile;
                }
                if (t.StructureType == StructureType.MistCondenser && t.StructureIntact == 1 && t.PreviousTickEnergy >= 200)
                {
                    t.Water += 300;
                    externalGen += 300;
                    RecordCausal(state, SimulationPhaseId.Hydrology, "MIST_CONDENSED", i, i, t.StructureId, t.Water - 300, t.Water, "MIST_CONDENSER");
                }
            }

            for (int i = 0; i < n; i++)
            {
                TileState t = tiles[i];
                if (t.StructureType == StructureType.Cistern && t.StructureIntact == 1 &&
                    t.Temperature >= 0 && t.Water < 400 && t.StoredWater > 0)
                {
                    int rel = Math.Min(300, t.StoredWater);
                    t.StoredWater -= rel;
                    t.Water += rel;
                }
            }

            var deltaWater = new int[n];
            var targets = new List<int>(6);
            for (int sub = 0; sub < 2; sub++)
            {
                Array.Clear(deltaWater, 0, n);
                for (int i = 0; i < n; i++)
                {
                    TileState t = tiles[i];
                    if (t.Temperature < 0 || t.Water <= 100) continue;
                    if (t.Biome == BiomeType.Void && t.StructureType != StructureType.SkyBridge) continue;

                    targets.Clear();
                    int budget = 0;

                    if (t.StructureType == StructureType.Aqueduct && t.StructureIntact == 1)
                    {
                        if (HexGrid.IsValidDirection(t.StructureRotation))
                        {
                            int nIdx = grid.GetNeighborIndex(i, (HexDirection)t.StructureRotation);
                            if (nIdx >= 0)
                            {
                                TileState nt = tiles[nIdx];
                                if (nt.StructureType != StructureType.StoneBarrier &&
                                    (nt.Biome != BiomeType.Void || (nt.StructureType == StructureType.SkyBridge && nt.StructureIntact == 1)) &&
                                    (nt.Biome == BiomeType.Void || nt.Elevation <= t.Elevation))
                                {
                                    targets.Add(nIdx);
                                    budget = FixedPointMath.MulDiv(t.Water, 800, 1000);
                                }
                            }
                        }
                    }
                    else if (t.StructureType == StructureType.SkyBridge && t.StructureIntact == 1)
                    {
                        if (HexGrid.IsValidDirection(t.StructureRotation))
                        {
                            HexDirection d1 = (HexDirection)t.StructureRotation;
                            HexDirection d2 = HexGrid.OppositeDirection(d1);
                            HexDirection[] dirs = { d1, d2 };
                            for (int di = 0; di < 2; di++)
                            {
                                int nIdx = grid.GetNeighborIndex(i, dirs[di]);
                                if (nIdx < 0) continue;
                                TileState nt = tiles[nIdx];
                                if (nt.Biome == BiomeType.Void || nt.StructureType == StructureType.StoneBarrier) continue;
                                if (nt.Water < t.Water) targets.Add(nIdx);
                            }
                            if (targets.Count > 0)
                            {
                                budget = FixedPointMath.MulDiv(t.Water, 800, 1000);
                                state.SkyBridgeCarriedFlow = true;
                            }
                        }
                    }
                    else
                    {
                        for (int d = 0; d < 6; d++)
                        {
                            int nIdx = grid.GetNeighborIndex(i, (HexDirection)d);
                            if (nIdx < 0) continue;
                            TileState nt = tiles[nIdx];
                            if (nt.StructureType == StructureType.StoneBarrier) continue;
                            bool isBridge = nt.StructureType == StructureType.SkyBridge && nt.StructureIntact == 1;
                            if (nt.Biome == BiomeType.Void && !isBridge) continue;
                            if (isBridge || nt.Elevation < t.Elevation) targets.Add(nIdx);
                        }
                        if (targets.Count > 0 && t.Water > 150)
                        {
                            budget = t.Water - 150;
                        }
                        else if (targets.Count == 0 && t.Water > 500)
                        {
                            for (int d = 0; d < 6; d++)
                            {
                                int nIdx = grid.GetNeighborIndex(i, (HexDirection)d);
                                if (nIdx < 0) continue;
                                TileState nt = tiles[nIdx];
                                if (nt.Biome == BiomeType.Void || nt.StructureType == StructureType.StoneBarrier) continue;
                                if (nt.Elevation == t.Elevation) targets.Add(nIdx);
                            }
                            if (targets.Count > 0) budget = FixedPointMath.DivTrunc(t.Water - 500, 2);
                        }
                    }

                    if (targets.Count > 0 && budget > 0)
                    {
                        int baseShare = FixedPointMath.DivTrunc(budget, targets.Count);
                        int rem = budget % targets.Count;
                        deltaWater[i] -= budget;
                        internalTransfers += budget;
                        for (int k = 0; k < targets.Count; k++)
                        {
                            deltaWater[targets[k]] += baseShare + (k < rem ? 1 : 0);
                        }
                    }
                }

                for (int i = 0; i < n; i++)
                {
                    if (deltaWater[i] != 0) tiles[i].Water += deltaWater[i];
                }
            }

            for (int i = 0; i < n; i++)
            {
                TileState t = tiles[i];
                if (t.StructureType == StructureType.Cistern && t.StructureIntact == 1 &&
                    t.Temperature >= 0 && t.Water > 300 && t.StoredWater < 1500)
                {
                    int abs = Math.Min(t.Water - 300, 1500 - t.StoredWater);
                    t.Water -= abs;
                    t.StoredWater += abs;
                }
            }

            int finalLiquid = 0;
            int finalStored = 0;
            for (int i = 0; i < n; i++)
            {
                TileState t = tiles[i];
                if (t.Biome == BiomeType.Void && t.StructureType != StructureType.SkyBridge)
                {
                    if (t.Water > 0) { overflowLoss += t.Water; t.Water = 0; }
                    t.Moisture = 0;
                    finalStored += t.StoredWater;
                    continue;
                }

                int evapRate = state.Environment.EvaporationRate;
                if (t.StructureType == StructureType.Aqueduct ||
                    t.StructureType == StructureType.Cistern ||
                    t.StructureType == StructureType.SkyBridge)
                {
                    evapRate = FixedPointMath.DivTrunc(evapRate, 4);
                }
                else if (t.Biome == BiomeType.Forest)
                {
                    evapRate = FixedPointMath.DivTrunc(evapRate, 2);
                }

                int evap = Math.Min(t.Water, evapRate);
                t.Water -= evap;
                evapLoss += evap;

                if (t.Water > 2000)
                {
                    overflowLoss += t.Water - 2000;
                    t.Water = 2000;
                }

                if (t.Water > 1400 &&
                    t.StructureOwnership == StructureOwnership.PlayerOwned &&
                    t.StructureType != StructureType.Cistern &&
                    t.StructureType != StructureType.Aqueduct &&
                    t.StructureType != StructureType.StoneBarrier)
                {
                    t.StructureIntact = 0;
                    RecordCausal(state, SimulationPhaseId.Hydrology, "FLOOD_DESTROYED_STRUCTURE", i, i, t.StructureId, 1, 0, "FLOOD_SURGE");
                }

                if (t.Biome != BiomeType.Void)
                {
                    int beforeM = t.Moisture;
                    int mGain = Math.Min(FixedPointMath.DivTrunc(t.Water, 2), 350);
                    int mLoss = t.Biome == BiomeType.Forest
                        ? FixedPointMath.DivTrunc(state.Environment.EvaporationRate, 2)
                        : state.Environment.EvaporationRate;
                    t.Moisture = FixedPointMath.Clamp(t.Moisture + mGain - mLoss, 0, 1000);
                    if (t.Moisture > beforeM + 50)
                    {
                        RecordCausal(state, SimulationPhaseId.Hydrology, "MOISTURE_INCREASED", i, i, t.StructureId, beforeM, t.Moisture, "WATER_HYDRATION");
                    }
                }

                finalLiquid += t.Water;
                finalStored += t.StoredWater;
            }

            state.WaterLedgers.Add(new WaterLedger
            {
                Tick = state.Tick,
                InitialLiquidWater = initialLiquid,
                InitialStoredWater = initialStored,
                ExternalGeneration = externalGen,
                RainfallInput = rainfallInput,
                InternalTransfers = internalTransfers,
                StorageDelta = finalStored - initialStored,
                EvaporationLoss = evapLoss,
                OverflowLoss = overflowLoss,
                FinalLiquidWater = finalLiquid,
                FinalStoredWater = finalStored
            });
        }

        // Phase 4: EnergySystem
        private static int GetConsumerDemand(HexGrid grid, TileState[] tiles, int idx)
        {
            TileState t = tiles[idx];
            if (t.StructureIntact != 1) return 0;
            switch (t.StructureType)
            {
                case StructureType.Settlement: return 200;
                case StructureType.MistCondenser: return 200;
                case StructureType.ThermalSpire:
                    return HasAdjacentStructure(grid, tiles, idx, StructureType.VolcanicVent, true) ? 0 : 250;
                case StructureType.AncientMonolith: return 400;
                case StructureType.SeedShrine: return 150;
                default: return 0;
            }
        }

        private static bool IsEnergyGenerator(HexGrid grid, TileState[] tiles, int idx)
        {
            TileState t = tiles[idx];
            if (t.StructureIntact != 1) return false;
            if (t.StructureType == StructureType.Waterwheel ||
                t.StructureType == StructureType.SunSpire ||
                t.StructureType == StructureType.WindTurbine)
            {
                return true;
            }
            if (t.StructureType == StructureType.ThermalSpire &&
                HasAdjacentStructure(grid, tiles, idx, StructureType.VolcanicVent, true))
            {
                return true;
            }
            return false;
        }

        private static bool IsEnergyNode(HexGrid grid, TileState[] tiles, int idx)
        {
            TileState t = tiles[idx];
            if (t.StructureIntact != 1) return false;
            return IsEnergyGenerator(grid, tiles, idx) ||
                   t.StructureType == StructureType.RelayPylon ||
                   t.StructureType == StructureType.SkyBridge ||
                   GetConsumerDemand(grid, tiles, idx) > 0;
        }

        public static void ExecuteEnergy(SimulationState state, PuzzleDefinition puzzle)
        {
            var grid = new HexGrid(state.Radius);
            TileState[] tiles = state.Tiles;
            int n = tiles.Length;
            EnvironmentState env = state.Environment;
            int penaltyFactor = FixedPointMath.Clamp(1000 - state.ActiveModifiers.EnergyPenaltyPermille, 0, 1000);
            int effectiveSun = FixedPointMath.Clamp(env.Sunlight - FixedPointMath.MulDiv(env.AshDensity, 800, 1000), 0, 1000);

            int totalGenGlobal = 0;
            int totalDemandGlobal = 0;
            int totalAllocGlobal = 0;
            int unallocatedGlobal = 0;

            for (int i = 0; i < n; i++)
            {
                TileState t = tiles[i];
                t.PreviousTickEnergy = t.AllocatedEnergy;
                t.GeneratedEnergy = 0;
                t.AllocatedEnergy = 0;
                if (t.StructureIntact != 1) continue;

                int rawGen = 0;
                if (t.StructureType == StructureType.Waterwheel)
                {
                    if (t.Water >= 250 && t.Temperature >= 0) rawGen = 400;
                }
                else if (t.StructureType == StructureType.SunSpire)
                {
                    rawGen = FixedPointMath.MulDiv(350, effectiveSun, 1000) + (t.Elevation >= 3 ? 150 : 0);
                }
                else if (t.StructureType == StructureType.WindTurbine)
                {
                    rawGen = FixedPointMath.Clamp(150 + FixedPointMath.MulDiv(env.WindSpeed, 350, 1000) + t.Elevation * 40, 0, 600);
                }
                else if (t.StructureType == StructureType.ThermalSpire &&
                         HasAdjacentStructure(grid, tiles, i, StructureType.VolcanicVent, true))
                {
                    rawGen = 250;
                }

                if (rawGen > 0)
                {
                    t.GeneratedEnergy = FixedPointMath.Clamp(FixedPointMath.MulDiv(rawGen, penaltyFactor, 1000), 0, 2000);
                    totalGenGlobal += t.GeneratedEnergy;
                }
            }

            var adj = new List<int>[n];
            for (int i = 0; i < n; i++) adj[i] = new List<int>();

            void AddEdge(int u, int v)
            {
                if (!adj[u].Contains(v))
                {
                    adj[u].Add(v);
                    adj[v].Add(u);
                }
            }

            for (int i = 0; i < n; i++)
            {
                if (!IsEnergyNode(grid, tiles, i)) continue;
                TileState t = tiles[i];

                if (t.StructureType == StructureType.RelayPylon)
                {
                    int[] within2 = grid.GetWithinRadiusIndices(i, 2);
                    for (int wi = 0; wi < within2.Length; wi++)
                    {
                        int j = within2[wi];
                        if (j == i || !IsEnergyNode(grid, tiles, j)) continue;
                        TileState nt = tiles[j];
                        if (nt.Biome == BiomeType.Void && nt.StructureType != StructureType.SkyBridge) continue;
                        AddEdge(i, j);
                    }
                }
                else if (t.StructureType == StructureType.SkyBridge)
                {
                    if (HexGrid.IsValidDirection(t.StructureRotation))
                    {
                        HexDirection d1 = (HexDirection)t.StructureRotation;
                        HexDirection d2 = HexGrid.OppositeDirection(d1);
                        int j1 = grid.GetNeighborIndex(i, d1);
                        if (j1 >= 0 && IsEnergyNode(grid, tiles, j1)) AddEdge(i, j1);
                        int j2 = grid.GetNeighborIndex(i, d2);
                        if (j2 >= 0 && IsEnergyNode(grid, tiles, j2)) AddEdge(i, j2);
                    }
                }
                else if (IsEnergyGenerator(grid, tiles, i))
                {
                    for (int d = 0; d < 6; d++)
                    {
                        int j = grid.GetNeighborIndex(i, (HexDirection)d);
                        if (j < 0 || !IsEnergyNode(grid, tiles, j)) continue;
                        TileState nt = tiles[j];
                        if (nt.Biome == BiomeType.Void && nt.StructureType != StructureType.SkyBridge) continue;
                        AddEdge(i, j);
                    }
                }
            }

            var visited = new bool[n];
            var queue = new Queue<int>();
            var comp = new List<int>();
            var consumers = new List<(int idx, int demand)>();

            for (int start = 0; start < n; start++)
            {
                if (visited[start] || !IsEnergyNode(grid, tiles, start)) continue;
                comp.Clear();
                consumers.Clear();
                visited[start] = true;
                queue.Enqueue(start);

                while (queue.Count > 0)
                {
                    int u = queue.Dequeue();
                    comp.Add(u);
                    adj[u].Sort();
                    for (int k = 0; k < adj[u].Count; k++)
                    {
                        int v = adj[u][k];
                        if (!visited[v])
                        {
                            visited[v] = true;
                            queue.Enqueue(v);
                        }
                    }
                }
                comp.Sort();

                int compGen = 0;
                int compDemand = 0;
                bool hasWwGen = false;
                bool hasBridge = false;

                for (int ci = 0; ci < comp.Count; ci++)
                {
                    int idx = comp[ci];
                    TileState t = tiles[idx];
                    compGen += t.GeneratedEnergy;
                    if (t.StructureType == StructureType.Waterwheel && t.GeneratedEnergy >= 400) hasWwGen = true;
                    if (t.StructureType == StructureType.SkyBridge) hasBridge = true;
                    int dem = GetConsumerDemand(grid, tiles, idx);
                    if (dem > 0)
                    {
                        compDemand += dem;
                        consumers.Add((idx, dem));
                    }
                }

                totalDemandGlobal += compDemand;
                if (compDemand == 0)
                {
                    unallocatedGlobal += compGen;
                    continue;
                }
                if (hasBridge && compGen > 0) state.SkyBridgeCarriedFlow = true;

                if (compGen >= compDemand)
                {
                    for (int ci = 0; ci < consumers.Count; ci++)
                    {
                        var c = consumers[ci];
                        TileState t = tiles[c.idx];
                        t.AllocatedEnergy = c.demand;
                        totalAllocGlobal += c.demand;
                        if (hasWwGen && (t.StructureType == StructureType.Settlement || t.StructureType == StructureType.AncientMonolith))
                        {
                            state.WaterwheelPoweredSettlementOrMonolith = true;
                        }
                    }
                    unallocatedGlobal += compGen - compDemand;
                }
                else
                {
                    int distributed = 0;
                    for (int ci = 0; ci < consumers.Count; ci++)
                    {
                        var c = consumers[ci];
                        int share = FixedPointMath.MulDiv(c.demand, compGen, compDemand);
                        tiles[c.idx].AllocatedEnergy = share;
                        distributed += share;
                    }
                    int rem = compGen - distributed;
                    for (int ci = 0; ci < consumers.Count && rem > 0; ci++)
                    {
                        var c = consumers[ci];
                        if (tiles[c.idx].AllocatedEnergy < c.demand)
                        {
                            tiles[c.idx].AllocatedEnergy += 1;
                            distributed += 1;
                            rem -= 1;
                        }
                    }
                    totalAllocGlobal += distributed;
                    unallocatedGlobal += compGen - distributed;
                }
            }

            state.EnergyLedgers.Add(new EnergyLedger
            {
                Tick = state.Tick,
                TotalGenerated = totalGenGlobal,
                TotalDemand = totalDemandGlobal,
                TotalAllocated = totalAllocGlobal,
                UnallocatedSurplus = unallocatedGlobal
            });
        }

        // Phase 5: TerrainSystem
        public static void ExecuteTerrain(SimulationState state, PuzzleDefinition puzzle)
        {
            var grid = new HexGrid(state.Radius);
            TileState[] tiles = state.Tiles;
            int n = tiles.Length;

            for (int i = 0; i < n; i++)
            {
                TileState t = tiles[i];
                if (t.Biome == BiomeType.Void) continue;

                if (t.Biome == BiomeType.Permafrost && t.Temperature >= 10)
                {
                    BiomeType before = t.Biome;
                    t.Biome = BiomeType.AridSoil;
                    RecordCausal(state, SimulationPhaseId.Terrain, "PERMAFROST_THAWED", i, i, 0, (int)before, (int)t.Biome, "TEMPERATURE_ABOVE_FREEZING");
                }

                if (t.Moisture >= 350 && t.Fire == 0 && t.Blight == 0)
                {
                    t.Fertility = FixedPointMath.Clamp(t.Fertility + 60, 0, 1000);
                }
                else if (t.Moisture < 100 && t.Temperature >= 320)
                {
                    t.Fertility = FixedPointMath.Clamp(t.Fertility - 20, 0, 1000);
                }

                if (t.Biome == BiomeType.AridSoil && t.Moisture >= 400 && t.Fertility >= 300 && t.Fire == 0 && t.Blight == 0)
                {
                    t.Biome = BiomeType.FertileSoil;
                    RecordCausal(state, SimulationPhaseId.Terrain, "BIOME_UPGRADED", i, i, 0, (int)BiomeType.AridSoil, (int)BiomeType.FertileSoil, "MOIST_FERTILE");
                }
                else if (t.Biome == BiomeType.FertileSoil && t.Moisture >= 450 && t.Fertility >= 450 && t.Fire == 0 && t.Blight == 0)
                {
                    t.Biome = BiomeType.LushMeadow;
                    RecordCausal(state, SimulationPhaseId.Terrain, "BIOME_UPGRADED", i, i, 0, (int)BiomeType.FertileSoil, (int)BiomeType.LushMeadow, "VEGETATION_RECOVERED");
                }
                else if (t.Biome == BiomeType.LushMeadow && t.Moisture < 80 && t.Temperature >= 320)
                {
                    t.Biome = BiomeType.AridSoil;
                    RecordCausal(state, SimulationPhaseId.Terrain, "BIOME_DEGRADED", i, i, 0, (int)BiomeType.LushMeadow, (int)BiomeType.AridSoil, "EXTREME_ARIDITY");
                }
                else if (t.Biome == BiomeType.Scorched && t.Moisture >= 450 && t.Fire == 0)
                {
                    t.Biome = BiomeType.AridSoil;
                    RecordCausal(state, SimulationPhaseId.Terrain, "SCORCHED_RECOVERED", i, i, 0, (int)BiomeType.Scorched, (int)BiomeType.AridSoil, "MOISTURE_RECOVERY");
                }

                if (IsThermalSpireActive(grid, tiles, i))
                {
                    bool adjWater = false;
                    for (int d = 0; d < 6; d++)
                    {
                        int nIdx = grid.GetNeighborIndex(i, (HexDirection)d);
                        if (nIdx >= 0 && tiles[nIdx].Water >= 350) { adjWater = true; break; }
                    }
                    if (adjWater)
                    {
                        AddUniqueSynergy(state, "GEOTHERMAL_MIST");
                        for (int d = 0; d < 6; d++)
                        {
                            int nIdx = grid.GetNeighborIndex(i, (HexDirection)d);
                            if (nIdx >= 0 && tiles[nIdx].Biome != BiomeType.Void)
                            {
                                tiles[nIdx].Moisture = FixedPointMath.Clamp(tiles[nIdx].Moisture + 200, 0, 1000);
                            }
                        }
                    }
                }
            }
        }

        // Phase 6: EcologySystem
        public static void ExecuteEcology(SimulationState state, PuzzleDefinition puzzle)
        {
            var grid = new HexGrid(state.Radius);
            TileState[] tiles = state.Tiles;
            int n = tiles.Length;

            for (int i = 0; i < n; i++)
            {
                TileState t = tiles[i];
                if (t.StructureType != StructureType.SeedShrine || t.StructureIntact != 1 || t.Moisture < 350) continue;

                int[] neighbors = grid.GetNeighbors(i);
                var affected = new int[neighbors.Length + 1];
                affected[0] = i;
                Array.Copy(neighbors, 0, affected, 1, neighbors.Length);

                for (int ai = 0; ai < affected.Length; ai++)
                {
                    int idx = affected[ai];
                    TileState target = tiles[idx];
                    if (target.Biome == BiomeType.Void || target.Fire > 0) continue;
                    if (t.AllocatedEnergy >= 150 && target.Blight > 0)
                    {
                        target.Blight = FixedPointMath.Clamp(target.Blight - 400, 0, 1000);
                    }
                    if (target.Blight == 0)
                    {
                        if (target.Biome == BiomeType.AridSoil) target.Biome = BiomeType.FertileSoil;
                        else if (target.Biome == BiomeType.FertileSoil) target.Biome = BiomeType.LushMeadow;
                        else if (target.Biome == BiomeType.LushMeadow)
                        {
                            target.Biome = BiomeType.Forest;
                            RecordCausal(state, SimulationPhaseId.Ecology, "FOREST_DEVELOPED", i, idx, t.StructureId, (int)BiomeType.LushMeadow, (int)BiomeType.Forest, "SEED_SHRINE");
                        }
                    }
                }
            }

            for (int i = 0; i < n; i++)
            {
                TileState t = tiles[i];
                if (t.Fire <= 0) continue;
                if (t.Water >= 250 || t.Moisture >= 550)
                {
                    int before = t.Fire;
                    t.Fire = FixedPointMath.Clamp(t.Fire - 500, 0, 1000);
                    if (before > 0 && t.Fire == 0)
                    {
                        state.FireQuenchedByWater = true;
                        RecordCausal(state, SimulationPhaseId.Ecology, "FIRE_QUENCHED", i, i, 0, before, 0, "WATER_SUPPRESSION");
                    }
                }
            }

            var prevFire = new int[n];
            var deltaFire = new int[n];
            for (int i = 0; i < n; i++) prevFire[i] = tiles[i].Fire;

            for (int i = 0; i < n; i++)
            {
                if (prevFire[i] < 200) continue;
                TileState t = tiles[i];
                for (int d = 0; d < 6; d++)
                {
                    int nIdx = grid.GetNeighborIndex(i, (HexDirection)d);
                    if (nIdx < 0) continue;
                    TileState nt = tiles[nIdx];
                    if (nt.Biome == BiomeType.Void) continue;
                    if (nt.StructureType == StructureType.StoneBarrier && nt.StructureIntact == 1) continue;
                    if (!IsFlammableBiome(nt.Biome) || nt.Moisture >= 350) continue;

                    int spread = 250;
                    if (d == state.Environment.WindDirection) spread += FixedPointMath.DivTrunc(state.Environment.WindSpeed, 4);
                    if (nt.Elevation > t.Elevation) spread += 150;
                    deltaFire[nIdx] += spread;
                }
            }

            for (int i = 0; i < n; i++)
            {
                TileState t = tiles[i];
                if (t.Biome == BiomeType.Void) continue;
                if (deltaFire[i] > 0)
                {
                    t.Fire = FixedPointMath.Clamp(t.Fire + deltaFire[i], 0, 1000);
                    state.TileEverBurned[i] = true;
                    state.AnyHazardBreach = true;
                }
                if (t.Fire >= 600)
                {
                    t.Biome = BiomeType.Scorched;
                    if (t.StructureOwnership == StructureOwnership.PlayerOwned) t.StructureIntact = 0;
                    t.Fire = FixedPointMath.Clamp(t.Fire - 250, 0, 1000);
                }
            }

            var prevBlight = new int[n];
            var deltaBlight = new int[n];
            for (int i = 0; i < n; i++) prevBlight[i] = tiles[i].Blight;

            for (int i = 0; i < n; i++)
            {
                if (prevBlight[i] < 300) continue;
                for (int d = 0; d < 6; d++)
                {
                    int nIdx = grid.GetNeighborIndex(i, (HexDirection)d);
                    if (nIdx < 0) continue;
                    TileState nt = tiles[nIdx];
                    if (nt.Biome == BiomeType.Void) continue;
                    if (nt.StructureType == StructureType.StoneBarrier && nt.StructureIntact == 1) continue;
                    if (!IsFlammableBiome(nt.Biome)) continue;
                    deltaBlight[nIdx] += 200;
                }
            }

            for (int i = 0; i < n; i++)
            {
                TileState t = tiles[i];
                if (t.Biome == BiomeType.Void) continue;
                if (deltaBlight[i] > 0)
                {
                    t.Blight = FixedPointMath.Clamp(t.Blight + deltaBlight[i], 0, 1000);
                    state.TileEverBlighted[i] = true;
                    state.AnyHazardBreach = true;
                }
            }
        }

        // Phase 7: BiodiversitySystem
        public static void ExecuteBiodiversity(SimulationState state, PuzzleDefinition puzzle)
        {
            var grid = new HexGrid(state.Radius);
            TileState[] tiles = state.Tiles;
            int n = tiles.Length;

            for (int i = 0; i < n; i++)
            {
                TileState t = tiles[i];
                if (t.Biome == BiomeType.Void || t.Fire > 0 || t.Blight > 300 || t.Temperature < -50)
                {
                    t.Biodiversity = 0;
                    continue;
                }
                int b = 0;
                if (t.Biome == BiomeType.LushMeadow) b = 400;
                else if (t.Biome == BiomeType.Forest) b = 700;
                else if (t.Biome == BiomeType.Wetland) b = 600;
                if (t.StructureType == StructureType.WildlifeHabitat && t.StructureIntact == 1)
                {
                    b = Math.Max(b, 500);
                }
                t.Biodiversity = b;
            }

            List<int[]> comps = grid.GetConnectedComponents(idx =>
            {
                TileState t = tiles[idx];
                if (t.Fire > 0 || t.Blight > 300) return false;
                return IsLushBiome(t.Biome) ||
                       (t.StructureType == StructureType.WildlifeHabitat && t.StructureIntact == 1) ||
                       (t.StructureType == StructureType.SkyBridge && t.StructureIntact == 1);
            });

            for (int ci = 0; ci < comps.Count; ci++)
            {
                int[] comp = comps[ci];
                int greenCount = 0;
                int habitatCount = 0;
                for (int k = 0; k < comp.Length; k++)
                {
                    TileState t = tiles[comp[k]];
                    if (t.Biome == BiomeType.Void) continue;
                    greenCount++;
                    if (t.StructureType == StructureType.WildlifeHabitat && t.StructureIntact == 1) habitatCount++;
                }

                int bonus = (greenCount >= 4 ? 150 : 0) + (habitatCount >= 2 ? 200 : 0);
                if (habitatCount >= 2) AddUniqueSynergy(state, "WILDLIFE_CORRIDOR");
                if (bonus > 0)
                {
                    for (int k = 0; k < comp.Length; k++)
                    {
                        TileState t = tiles[comp[k]];
                        if (t.Biome == BiomeType.Void) continue;
                        t.Biodiversity = FixedPointMath.Clamp(t.Biodiversity + bonus, 0, 1000);
                    }
                }
            }
        }

        // Phase 8: ResourceSystem
        public static void ExecuteResources(SimulationState state, PuzzleDefinition puzzle)
        {
            var grid = new HexGrid(state.Radius);
            TileState[] tiles = state.Tiles;

            List<int[]> comps = grid.GetConnectedComponents(
                idx => tiles[idx].Biome != BiomeType.Void ||
                       (tiles[idx].StructureType == StructureType.SkyBridge && tiles[idx].StructureIntact == 1),
                (fromIdx, toIdx, dir) =>
                {
                    TileState fromT = tiles[fromIdx];
                    TileState toT = tiles[toIdx];
                    if (fromT.StructureType == StructureType.SkyBridge && HexGrid.IsValidDirection(fromT.StructureRotation))
                    {
                        var rDir = (HexDirection)fromT.StructureRotation;
                        if (dir != rDir && dir != HexGrid.OppositeDirection(rDir)) return false;
                    }
                    if (toT.StructureType == StructureType.SkyBridge && HexGrid.IsValidDirection(toT.StructureRotation))
                    {
                        HexDirection opp = HexGrid.OppositeDirection(dir);
                        var rDir = (HexDirection)toT.StructureRotation;
                        if (opp != rDir && opp != HexGrid.OppositeDirection(rDir)) return false;
                    }
                    return true;
                });

            int activeIslets = 0;
            for (int ci = 0; ci < comps.Count; ci++)
            {
                int[] comp = comps[ci];
                for (int k = 0; k < comp.Length; k++)
                {
                    if (tiles[comp[k]].Biome != BiomeType.Void) { activeIslets++; break; }
                }
            }
            state.ConnectedIsletCount = activeIslets;
            state.AllActiveIsletsConnected = activeIslets <= 1;
        }

        // Phase 9: SettlementSystem
        public static void ExecuteSettlements(SimulationState state, PuzzleDefinition puzzle)
        {
            TileState[] tiles = state.Tiles;
            for (int i = 0; i < tiles.Length; i++)
            {
                TileState t = tiles[i];
                if (t.StructureType == StructureType.Settlement)
                {
                    if (state.TileEverCollapsed[i]) { t.Stability = 0; continue; }
                    bool waterOk = t.Water >= 200 || t.Moisture >= 300;
                    bool energyOk = t.AllocatedEnergy >= 200;
                    bool hazardFree = t.Fire == 0 && t.Blight < 300 && t.Water <= 1400;
                    int before = t.Stability;

                    if (waterOk && energyOk && hazardFree)
                    {
                        t.Stability = FixedPointMath.Clamp(t.Stability + 120, 0, 1000);
                    }
                    else
                    {
                        int penalty = 0;
                        if (!waterOk) penalty += 120;
                        if (!energyOk) penalty += 120;
                        if (t.Fire > 0) penalty += 250;
                        if (t.Water > 1400 || t.Blight >= 300) penalty += 150;
                        t.Stability = FixedPointMath.Clamp(t.Stability - penalty, 0, 1000);
                    }

                    if (t.Stability == 0)
                    {
                        state.TileEverCollapsed[i] = true;
                        state.AnySettlementCollapsed = true;
                        RecordCausal(state, SimulationPhaseId.Settlements, "SETTLEMENT_COLLAPSED", i, i, t.StructureId, before, 0, "STABILITY_ZERO");
                    }
                }
                else if (t.StructureType == StructureType.AncientMonolith)
                {
                    if (t.Water >= 300 && t.AllocatedEnergy >= 400 && t.StructureIntact == 1 && t.Fire == 0)
                    {
                        t.MonolithStreak += 1;
                        if (t.MonolithStreak > state.MaxMonolithStreak[i]) state.MaxMonolithStreak[i] = t.MonolithStreak;
                        RecordCausal(state, SimulationPhaseId.Settlements, "MONOLITH_CHARGED", i, i, t.StructureId, t.MonolithStreak - 1, t.MonolithStreak, "WATER_AND_ENERGY_MET");
                    }
                    else
                    {
                        t.MonolithStreak = 0;
                    }
                }
            }
        }

        // Phase 10: SynergyScoringSystem
        public static void ExecuteSynergyDetection(SimulationState state, PuzzleDefinition puzzle)
        {
            var grid = new HexGrid(state.Radius);
            TileState[] tiles = state.Tiles;

            if (state.WaterwheelPoweredSettlementOrMonolith) AddUniqueSynergy(state, "HYDRO_ELECTRIC_CASCADE");
            if (state.FireQuenchedByWater) AddUniqueSynergy(state, "LIVING_FIREBREAK");
            if (state.SkyBridgeCarriedFlow && state.AllActiveIsletsConnected) AddUniqueSynergy(state, "SKYLINE_CONDUIT");

            if (state.Environment.BaseTemperature >= 300)
            {
                for (int i = 0; i < tiles.Length; i++)
                {
                    if (tiles[i].Biome != BiomeType.Forest) continue;
                    if (HasAdjacentStructure(grid, tiles, i, StructureType.Settlement, true) ||
                        HasAdjacentStructure(grid, tiles, i, StructureType.Aqueduct, true))
                    {
                        AddUniqueSynergy(state, "COOLING_CANOPY");
                        break;
                    }
                }
            }
        }

        public static ObjectiveEvaluationResult[] EvaluateObjectives(SimulationState state, PuzzleDefinition puzzle)
        {
            VictoryObjectiveDto[] objs = puzzle.objectives ?? Array.Empty<VictoryObjectiveDto>();
            var results = new ObjectiveEvaluationResult[objs.Length];
            TileState[] tiles = state.Tiles;

            for (int oi = 0; oi < objs.Length; oi++)
            {
                VictoryObjectiveDto obj = objs[oi];
                switch (obj.objectiveType)
                {
                    case 1: // SettlementStability
                    {
                        bool collapsed = obj.targetTileIndex >= 0 && obj.targetTileIndex < state.TileEverCollapsed.Length && state.TileEverCollapsed[obj.targetTileIndex];
                        int cur = obj.targetTileIndex >= 0 && obj.targetTileIndex < tiles.Length ? tiles[obj.targetTileIndex].Stability : 0;
                        bool passed = !collapsed && cur >= obj.threshold;
                        results[oi] = new ObjectiveEvaluationResult
                        {
                            Id = obj.id, ObjectiveType = obj.objectiveType, TargetTileIndex = obj.targetTileIndex,
                            CurrentValue = cur, TargetValue = obj.threshold, Passed = passed,
                            FailureReason = passed ? "" : (collapsed ? "SETTLEMENT_COLLAPSED_PERMANENTLY" : "SETTLEMENT_STABILITY_BELOW_THRESHOLD")
                        };
                        break;
                    }
                    case 2: // LushTileCount
                    {
                        int count = 0;
                        for (int i = 0; i < tiles.Length; i++) if (IsLushBiome(tiles[i].Biome)) count++;
                        bool passed = count >= obj.threshold;
                        results[oi] = new ObjectiveEvaluationResult
                        {
                            Id = obj.id, ObjectiveType = obj.objectiveType, TargetTileIndex = obj.targetTileIndex,
                            CurrentValue = count, TargetValue = obj.threshold, Passed = passed,
                            FailureReason = passed ? "" : "INSUFFICIENT_LUSH_TILES"
                        };
                        break;
                    }
                    case 3: // ZeroActiveFire
                    {
                        int burning = 0;
                        for (int i = 0; i < tiles.Length; i++) if (tiles[i].Fire > 0) burning++;
                        bool passed = burning <= obj.threshold;
                        results[oi] = new ObjectiveEvaluationResult
                        {
                            Id = obj.id, ObjectiveType = obj.objectiveType, TargetTileIndex = obj.targetTileIndex,
                            CurrentValue = burning, TargetValue = obj.threshold, Passed = passed,
                            FailureReason = passed ? "" : "ACTIVE_WILDFIRE_REMAINING"
                        };
                        break;
                    }
                    case 4: // TileNeverBurned
                    {
                        bool burned = obj.targetTileIndex >= 0 && obj.targetTileIndex < state.TileEverBurned.Length && state.TileEverBurned[obj.targetTileIndex];
                        bool passed = !burned;
                        results[oi] = new ObjectiveEvaluationResult
                        {
                            Id = obj.id, ObjectiveType = obj.objectiveType, TargetTileIndex = obj.targetTileIndex,
                            CurrentValue = burned ? 1 : 0, TargetValue = 0, Passed = passed,
                            FailureReason = passed ? "" : "PROTECTED_TILE_BURNED"
                        };
                        break;
                    }
                    case 5: // MonolithStreak
                    {
                        int streak = obj.targetTileIndex >= 0 && obj.targetTileIndex < state.MaxMonolithStreak.Length ? state.MaxMonolithStreak[obj.targetTileIndex] : 0;
                        bool passed = streak >= obj.threshold;
                        results[oi] = new ObjectiveEvaluationResult
                        {
                            Id = obj.id, ObjectiveType = obj.objectiveType, TargetTileIndex = obj.targetTileIndex,
                            CurrentValue = streak, TargetValue = obj.threshold, Passed = passed,
                            FailureReason = passed ? "" : "MONOLITH_STREAK_NOT_MET"
                        };
                        break;
                    }
                    case 6: // AllIsletsConnected
                    {
                        bool passed = state.AllActiveIsletsConnected;
                        results[oi] = new ObjectiveEvaluationResult
                        {
                            Id = obj.id, ObjectiveType = obj.objectiveType, TargetTileIndex = obj.targetTileIndex,
                            CurrentValue = state.ConnectedIsletCount, TargetValue = 1, Passed = passed,
                            FailureReason = passed ? "" : "ISLETS_DISCONNECTED"
                        };
                        break;
                    }
                    default:
                        results[oi] = new ObjectiveEvaluationResult
                        {
                            Id = obj.id, ObjectiveType = obj.objectiveType, TargetTileIndex = obj.targetTileIndex,
                            CurrentValue = 0, TargetValue = obj.threshold, Passed = false,
                            FailureReason = "UNSUPPORTED_OBJECTIVE_TYPE"
                        };
                        break;
                }
            }

            return results;
        }

        public static (ScoreBreakdown breakdown, int totalScore, int crowns) ComputeBoundedScore(SimulationState state, bool victory)
        {
            if (!victory || !state.IsCompleteEngine)
            {
                return (new ScoreBreakdown(), 0, 0);
            }

            int baseVictory = 4000;
            int efficiency = state.MaxAP == 0
                ? 2500
                : FixedPointMath.Clamp(FixedPointMath.MulDiv(state.RemainingAP, 2500, state.MaxAP), 0, 2500);

            int activeTiles = 0;
            int sumBio = 0;
            int lushCount = 0;
            int totalStructs = 0;
            int intactStructs = 0;

            for (int i = 0; i < state.Tiles.Length; i++)
            {
                TileState t = state.Tiles[i];
                if (t.Biome != BiomeType.Void)
                {
                    activeTiles++;
                    sumBio += t.Biodiversity;
                    if (IsLushBiome(t.Biome)) lushCount++;
                }
                if (t.StructureId != 0)
                {
                    totalStructs++;
                    if (t.StructureIntact == 1) intactStructs++;
                }
            }

            int bio = activeTiles == 0 ? 0 : FixedPointMath.Clamp(FixedPointMath.MulDiv(sumBio, 1000, activeTiles * 1000), 0, 1000);
            int veg = activeTiles == 0 ? 0 : FixedPointMath.Clamp(FixedPointMath.MulDiv(lushCount, 750, activeTiles), 0, 750);
            int infra = totalStructs == 0 ? 750 : FixedPointMath.Clamp(FixedPointMath.MulDiv(intactStructs, 750, totalStructs), 0, 750);
            int syn = FixedPointMath.Clamp(state.Synergies.Count * 250, 0, 1000);

            int total = FixedPointMath.Clamp(baseVictory + efficiency + bio + veg + infra + syn, 0, 10000);
            int crowns = total >= 8500 ? 3 : total >= 6800 ? 2 : total >= 4000 ? 1 : 0;

            return (new ScoreBreakdown
            {
                baseVictory = baseVictory,
                efficiency = efficiency,
                biodiversity = bio,
                vegetation = veg,
                infrastructure = infra,
                synergy = syn
            }, total, crowns);
        }

        private sealed class DelegatePhase : ISimulationPhase
        {
            public SimulationPhaseId Id { get; }
            public bool IsImplemented => true;
            private readonly Action<SimulationState, PuzzleDefinition> _action;

            public DelegatePhase(SimulationPhaseId id, Action<SimulationState, PuzzleDefinition> action)
            {
                Id = id;
                _action = action;
            }

            public void Execute(SimulationState state, PuzzleDefinition puzzle) => _action(state, puzzle);
        }

        public static ISimulationPhase[] CreateCompletePhase03Pipeline() => new ISimulationPhase[]
        {
            new DelegatePhase(SimulationPhaseId.EnvironmentalEvents, ExecuteEnvironmentalEvents),
            new DelegatePhase(SimulationPhaseId.Climate, ExecuteClimate),
            new DelegatePhase(SimulationPhaseId.Hydrology, ExecuteHydrology),
            new DelegatePhase(SimulationPhaseId.Energy, ExecuteEnergy),
            new DelegatePhase(SimulationPhaseId.Terrain, ExecuteTerrain),
            new DelegatePhase(SimulationPhaseId.Ecology, ExecuteEcology),
            new DelegatePhase(SimulationPhaseId.Biodiversity, ExecuteBiodiversity),
            new DelegatePhase(SimulationPhaseId.Resources, ExecuteResources),
            new DelegatePhase(SimulationPhaseId.Settlements, ExecuteSettlements),
            new DelegatePhase(SimulationPhaseId.DiscoveryAndScoring, ExecuteSynergyDetection)
        };
    }
}
