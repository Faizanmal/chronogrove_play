using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Chronogrove.Shared;

namespace Chronogrove.Simulation
{
    public static class CanonicalSerializer
    {
        private static readonly Regex SAFE_IDENTIFIER_REGEX = new Regex("^[A-Za-z0-9._-]{1,64}$", RegexOptions.Compiled);

        public static bool IsValidIdentifier(string value) =>
            !string.IsNullOrEmpty(value) && SAFE_IDENTIFIER_REGEX.IsMatch(value);

        public static string AssertValidIdentifier(string value, string label)
        {
            if (!IsValidIdentifier(value))
            {
                throw new ArgumentException($"Invalid canonical identifier for {label}: \"{value}\"");
            }
            return value;
        }

        private static string Fmt(int v) => v.ToString(CultureInfo.InvariantCulture);
        private static string FmtU(uint v) => v.ToString(CultureInfo.InvariantCulture);

        private static void AppendTileState(StringBuilder sb, TileState t)
        {
            sb.Append(Fmt(t.Index)).Append(',')
              .Append(Fmt(t.Q)).Append(',')
              .Append(Fmt(t.R)).Append(',')
              .Append(Fmt(t.Elevation)).Append(',')
              .Append(Fmt((int)t.Biome)).Append(',')
              .Append(Fmt(t.StructureId)).Append(',')
              .Append(Fmt((int)t.StructureType)).Append(',')
              .Append(Fmt((int)t.StructureOwnership)).Append(',')
              .Append(Fmt(t.StructureRotation)).Append(',')
              .Append(Fmt(t.StructureIntact)).Append(',')
              .Append(Fmt(t.PaidApCost)).Append(',')
              .Append(Fmt(t.Water)).Append(',')
              .Append(Fmt(t.Moisture)).Append(',')
              .Append(Fmt(t.GeneratedEnergy)).Append(',')
              .Append(Fmt(t.AllocatedEnergy)).Append(',')
              .Append(Fmt(t.PreviousTickEnergy)).Append(',')
              .Append(Fmt(t.Fertility)).Append(',')
              .Append(Fmt(t.Temperature)).Append(',')
              .Append(Fmt(t.Fire)).Append(',')
              .Append(Fmt(t.Blight)).Append(',')
              .Append(Fmt(t.Biodiversity)).Append(',')
              .Append(Fmt(t.StoredWater)).Append(',')
              .Append(Fmt(t.Stability)).Append(',')
              .Append(Fmt(t.MonolithStreak));
        }

        private static void AppendInventoryMap(StringBuilder sb, SortedDictionary<int, int> inv)
        {
            bool first = true;
            foreach (var kv in inv)
            {
                if (!first) sb.Append(';');
                first = false;
                sb.Append(Fmt(kv.Key)).Append(':').Append(Fmt(kv.Value));
            }
        }

        public static string SerializePuzzleDefinition(PuzzleDefinition puzzle)
        {
            AssertValidIdentifier(puzzle.rulesVersion, nameof(puzzle.rulesVersion));
            AssertValidIdentifier(puzzle.puzzleId, nameof(puzzle.puzzleId));

            var sb = new StringBuilder(1024);
            var e = puzzle.initialEnvironment;
            sb.Append("CG_PUZZLE_V1|")
              .Append(puzzle.rulesVersion).Append('|')
              .Append(puzzle.puzzleId).Append('|')
              .Append(Fmt(puzzle.radius)).Append('|')
              .Append(Fmt(puzzle.totalTicks)).Append('|')
              .Append(Fmt(puzzle.maxAP)).Append('|')
              .Append(FmtU((uint)puzzle.seed)).Append('|')
              .Append(Fmt(e.baseTemperature)).Append(',')
              .Append(Fmt(e.windDirection)).Append(',')
              .Append(Fmt(e.windSpeed)).Append(',')
              .Append(Fmt(e.sunlight)).Append(',')
              .Append(Fmt(e.precipitation)).Append(',')
              .Append(Fmt(e.evaporationRate)).Append(',')
              .Append(Fmt(e.ashDensity)).Append('|');

            var invList = new List<InventoryEntryDto>(puzzle.inventory ?? Array.Empty<InventoryEntryDto>());
            invList.Sort((a, b) => a.structureType.CompareTo(b.structureType));
            for (int i = 0; i < invList.Count; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append(Fmt(invList[i].structureType)).Append(':').Append(Fmt(invList[i].count));
            }
            sb.Append('|');

            var tilesList = new List<InitialTileDto>(puzzle.tiles ?? Array.Empty<InitialTileDto>());
            tilesList.Sort((a, b) =>
            {
                int rCmp = a.r.CompareTo(b.r);
                return rCmp != 0 ? rCmp : a.q.CompareTo(b.q);
            });
            for (int i = 0; i < tilesList.Count; i++)
            {
                if (i > 0) sb.Append(';');
                var t = tilesList[i];
                sb.Append(Fmt(t.q)).Append(',')
                  .Append(Fmt(t.r)).Append(',')
                  .Append(Fmt(t.elevation)).Append(',')
                  .Append(Fmt(t.biome)).Append(',')
                  .Append(Fmt(t.structureType)).Append(',')
                  .Append(Fmt(t.structureOwnership)).Append(',')
                  .Append(Fmt(t.structureRotation)).Append(',')
                  .Append(Fmt(t.water)).Append(',')
                  .Append(Fmt(t.moisture)).Append(',')
                  .Append(Fmt(t.fertility)).Append(',')
                  .Append(Fmt(t.temperature)).Append(',')
                  .Append(Fmt(t.fire)).Append(',')
                  .Append(Fmt(t.blight)).Append(',')
                  .Append(Fmt(t.biodiversity)).Append(',')
                  .Append(Fmt(t.storedWater)).Append(',')
                  .Append(Fmt(t.stability));
            }
            sb.Append('|');

            var eventsList = new List<ScheduledEventDto>(puzzle.events ?? Array.Empty<ScheduledEventDto>());
            eventsList.Sort((a, b) =>
            {
                int tCmp = a.tick.CompareTo(b.tick);
                return tCmp != 0 ? tCmp : string.CompareOrdinal(a.id, b.id);
            });
            for (int i = 0; i < eventsList.Count; i++)
            {
                if (i > 0) sb.Append(';');
                var ev = eventsList[i];
                AssertValidIdentifier(ev.id, "event.id");
                int effDur = ev.duration > 0 ? ev.duration : 2;
                sb.Append(ev.id).Append(',')
                  .Append(Fmt(ev.tick)).Append(',')
                  .Append(Fmt(ev.eventType)).Append(',')
                  .Append(Fmt(ev.tileIndex)).Append(',')
                  .Append(Fmt(ev.paramA)).Append(',')
                  .Append(Fmt(ev.paramB));
                if (effDur != 2) sb.Append(',').Append(Fmt(effDur));
            }
            sb.Append('|');

            var objList = new List<VictoryObjectiveDto>(puzzle.objectives ?? Array.Empty<VictoryObjectiveDto>());
            objList.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            for (int i = 0; i < objList.Count; i++)
            {
                if (i > 0) sb.Append(';');
                var o = objList[i];
                AssertValidIdentifier(o.id, "objective.id");
                sb.Append(o.id).Append(',')
                  .Append(Fmt(o.objectiveType)).Append(',')
                  .Append(Fmt(o.targetTileIndex)).Append(',')
                  .Append(Fmt(o.threshold));
            }

            return sb.ToString();
        }

        public static string SerializePlanningState(PlanningState state)
        {
            var sb = new StringBuilder(1024);
            sb.Append("CG_PLAN_V1|")
              .Append(state.RulesVersion).Append('|')
              .Append(state.PuzzleId).Append('|')
              .Append(state.PuzzleDigest).Append('|')
              .Append(Fmt(state.RemainingAP)).Append('|')
              .Append(Fmt(state.NextEntityId)).Append('|');
            AppendInventoryMap(sb, state.Inventory);
            sb.Append('|').Append(Fmt(state.AppliedActionCount)).Append('|');
            for (int i = 0; i < state.Tiles.Length; i++)
            {
                if (i > 0) sb.Append(';');
                AppendTileState(sb, state.Tiles[i]);
            }
            return sb.ToString();
        }

        public static string SerializeSimulationState(SimulationState state)
        {
            var sb = new StringBuilder(1024);
            var env = state.Environment;
            sb.Append("CG_SIM_V1|")
              .Append(state.RulesVersion).Append('|')
              .Append(state.PuzzleId).Append('|')
              .Append(state.PuzzleDigest).Append('|')
              .Append(Fmt(state.Tick)).Append('|')
              .Append(Fmt(state.RemainingAP)).Append('|')
              .Append(Fmt(state.NextEntityId)).Append('|');
            AppendInventoryMap(sb, state.Inventory);
            sb.Append('|')
              .Append(Fmt(env.BaseTemperature)).Append(',')
              .Append(Fmt(env.WindDirection)).Append(',')
              .Append(Fmt(env.WindSpeed)).Append(',')
              .Append(Fmt(env.Sunlight)).Append(',')
              .Append(Fmt(env.Precipitation)).Append(',')
              .Append(Fmt(env.EvaporationRate)).Append(',')
              .Append(Fmt(env.AshDensity)).Append(',')
              .Append(FmtU(env.RngState)).Append('|')
              .Append(state.AnySettlementCollapsed ? '1' : '0').Append(',')
              .Append(state.AnyHazardBreach ? '1' : '0').Append(',')
              .Append(state.IsCompleteEngine ? '1' : '0').Append('|');

            var syn = new List<string>(state.Synergies);
            syn.Sort(StringComparer.Ordinal);
            for (int i = 0; i < syn.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(AssertValidIdentifier(syn[i], "synergy"));
            }
            sb.Append('|');

            for (int i = 0; i < state.Tiles.Length; i++)
            {
                if (i > 0) sb.Append(';');
                AppendTileState(sb, state.Tiles[i]);
            }
            return sb.ToString();
        }

        public static string SerializeFinalResult(
            string rulesVersion,
            string puzzleId,
            string puzzleDigest,
            bool isCompleteEngine,
            bool victory,
            int crowns,
            int totalScore,
            ScoreBreakdown score,
            string finalStateHash)
        {
            var sb = new StringBuilder(256);
            sb.Append("CG_RESULT_V1|")
              .Append(rulesVersion).Append('|')
              .Append(puzzleId).Append('|')
              .Append(puzzleDigest).Append('|')
              .Append(isCompleteEngine ? '1' : '0').Append('|')
              .Append(victory ? '1' : '0').Append('|')
              .Append(Fmt(crowns)).Append('|')
              .Append(Fmt(totalScore)).Append('|')
              .Append(Fmt(score.baseVictory)).Append(',')
              .Append(Fmt(score.efficiency)).Append(',')
              .Append(Fmt(score.biodiversity)).Append(',')
              .Append(Fmt(score.vegetation)).Append(',')
              .Append(Fmt(score.infrastructure)).Append(',')
              .Append(Fmt(score.synergy)).Append('|')
              .Append(finalStateHash);
            return sb.ToString();
        }

        public static string SerializeCausalEvents(IReadOnlyList<CausalEvent> events)
        {
            var sb = new StringBuilder(512);
            sb.Append("CG_CAUSAL_V1|");
            if (events != null)
            {
                for (int i = 0; i < events.Count; i++)
                {
                    if (i > 0) sb.Append(';');
                    CausalEvent e = events[i];
                    sb.Append(Fmt(e.Tick)).Append(',')
                      .Append(e.Phase.ToString()).Append(',')
                      .Append(Fmt(e.EventId)).Append(',')
                      .Append(e.EventType).Append(',')
                      .Append(Fmt(e.SourceTileIndex)).Append(',')
                      .Append(Fmt(e.TargetTileIndex)).Append(',')
                      .Append(Fmt(e.SourceStructureId)).Append(',')
                      .Append(Fmt(e.BeforeValue)).Append(',')
                      .Append(Fmt(e.AfterValue)).Append(',')
                      .Append(e.ReasonCode);
                }
            }
            return sb.ToString();
        }
    }
}
