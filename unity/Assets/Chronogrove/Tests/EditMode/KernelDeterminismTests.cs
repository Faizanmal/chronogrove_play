using System;
using System.IO;
using System.Linq;
using Chronogrove.Shared;
using Chronogrove.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Chronogrove.Tests.EditMode
{
    public sealed class KernelDeterminismTests
    {
        [Serializable]
        private class ExpectedCanonicalSamplesDto
        {
            public string puzzle;
            public string planning;
            public string finalResult;
        }

        [Serializable]
        private class GoldenExpectedDto
        {
            public string puzzleDigest;
            public int remainingAP;
            public int nextEntityId;
            public string planningStateHash;
            public string[] tickHashes;
            public string finalStateHash;
            public string finalResultHash;
            public bool isCompleteEngine;
            public bool victory;
            public int crowns;
            public int totalScore;
            public ExpectedCanonicalSamplesDto canonicalSamples;
        }

        [Serializable]
        private class GoldenFixtureDto
        {
            public string name;
            public string description;
            public PuzzleDefinition puzzle;
            public ActionSequence actionSequence;
            public GoldenExpectedDto expected;
        }

        [Serializable]
        private class InvalidFixtureDto
        {
            public string name;
            public string description;
            public PuzzleDefinition puzzle;
            public ActionSequence actionSequence;
            public string expectedErrorCode;
            public int expectedFailedActionIndex;
        }

        private static string GetFixturesRoot()
        {
            // UnityEngine.Application.dataPath is <repo>/unity/Assets
            string repoRoot = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", ".."));
            return Path.Combine(repoRoot, "shared-fixtures");
        }

        [Test]
        public void SimulationAssembly_HasNoUnityEngineReference()
        {
            var referenced = typeof(SimulationEngine).Assembly.GetReferencedAssemblies();
            foreach (var asm in referenced)
            {
                Assert.IsFalse(
                    asm.Name.StartsWith("UnityEngine", StringComparison.OrdinalIgnoreCase),
                    $"Chronogrove.Simulation must not reference {asm.Name}");
            }
        }

        [Test]
        public void FixedPointMath_CheckedArithmeticAndTruncation()
        {
            Assert.AreEqual(3500, FixedPointMath.AddChecked(1000, 2500));
            Assert.AreEqual(-700, FixedPointMath.SubChecked(500, 1200));
            Assert.AreEqual(2000000, FixedPointMath.MulChecked(2000, 1000));
            Assert.AreEqual(-3, FixedPointMath.DivTrunc(-7, 2));
            Assert.AreEqual(-3, FixedPointMath.DivTrunc(7, -2));
            Assert.AreEqual(1000000, FixedPointMath.MulDiv(1000000, 1000000, 1000000));
            Assert.AreEqual(-750000, FixedPointMath.MulDiv(-1000000, 750, 1000));
            Assert.AreEqual(1000, FixedPointMath.Clamp(1500, 0, 1000));
            Assert.AreEqual(42, FixedPointMath.Abs(-42));

            Assert.Throws<OverflowException>(() => FixedPointMath.AddChecked(int.MaxValue, 1));
            Assert.Throws<OverflowException>(() => FixedPointMath.SubChecked(int.MinValue, 1));
            Assert.Throws<OverflowException>(() => FixedPointMath.MulChecked(int.MaxValue, 2));
            Assert.Throws<DivideByZeroException>(() => FixedPointMath.DivTrunc(10, 0));
            Assert.Throws<DivideByZeroException>(() => FixedPointMath.MulDiv(10, 20, 0));
            Assert.Throws<OverflowException>(() => FixedPointMath.Abs(int.MinValue));
        }

        [Test]
        public void DeterministicRng_Mulberry32ConformanceVectors()
        {
            var rng = new DeterministicRng(123456789u);
            uint[] expected123 = { 1107202814u, 4169434471u, 3372958138u, 885470128u, 1301683845u };
            for (int i = 0; i < expected123.Length; i++)
            {
                Assert.AreEqual(expected123[i], rng.NextUInt32());
            }

            var rngZero = new DeterministicRng(0u);
            uint[] expectedZero = { 1144304738u, 1416247u, 958946056u, 627933444u, 2007157716u };
            for (int i = 0; i < expectedZero.Length; i++)
            {
                Assert.AreEqual(expectedZero[i], rngZero.NextUInt32());
            }

            var rngMax = new DeterministicRng(uint.MaxValue);
            uint[] expectedMax = { 3850105811u, 813802916u, 3073704848u, 4054706436u, 3630262831u };
            for (int i = 0; i < expectedMax.Length; i++)
            {
                Assert.AreEqual(expectedMax[i], rngMax.NextUInt32());
            }

            var single = new DeterministicRng(99u);
            uint before = single.State;
            Assert.AreEqual(0, single.NextInt(1));
            Assert.AreNotEqual(before, single.State);
            Assert.Throws<ArgumentOutOfRangeException>(() => single.NextInt(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => single.NextInt(-3));
        }

        [Test]
        public void HexGrid_RadiiCanonicalOrderAndComponents()
        {
            Assert.AreEqual(7, HexGrid.CellCountForRadius(1));
            Assert.AreEqual(19, HexGrid.CellCountForRadius(2));
            Assert.AreEqual(37, HexGrid.CellCountForRadius(3));
            Assert.AreEqual(61, HexGrid.CellCountForRadius(4));
            Assert.AreEqual(91, HexGrid.CellCountForRadius(5));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HexGrid(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HexGrid(6));

            var grid = new HexGrid(3);
            for (int i = 1; i < grid.CellCount; i++)
            {
                HexCoord prev = grid.GetCoord(i - 1);
                HexCoord curr = grid.GetCoord(i);
                Assert.IsTrue(prev.R < curr.R || (prev.R == curr.R && prev.Q < curr.Q));
            }

            int center = grid.GetIndex(new HexCoord(0, 0));
            Assert.AreEqual(18, center);
            Assert.AreEqual(6, grid.GetNeighbors(center).Length);
            Assert.AreEqual(6, grid.GetRingIndices(center, 1).Length);
            Assert.AreEqual(12, grid.GetRingIndices(center, 2).Length);
            Assert.AreEqual(19, grid.GetWithinRadiusIndices(center, 2).Length);
            Assert.AreEqual(3, HexCoord.Distance(new HexCoord(0, -2), new HexCoord(0, 1)));

            for (int d = 0; d < 6; d++)
            {
                var dir = (HexDirection)d;
                int n = grid.GetNeighborIndex(center, dir);
                Assert.AreEqual(center, grid.GetNeighborIndex(n, HexGrid.OppositeDirection(dir)));
            }

            var comps = grid.GetConnectedComponents(idx => idx == 0 || idx == 1 || idx == 36);
            Assert.AreEqual(2, comps.Count);
            CollectionAssert.AreEqual(new[] { 0, 1 }, comps[0]);
            CollectionAssert.AreEqual(new[] { 36 }, comps[1]);
        }

        [Test]
        public void SharedGoldenFixtures_AllPassWithBitIdenticalHashes()
        {
            string goldenDir = Path.Combine(GetFixturesRoot(), "golden");
            string[] files = Directory.GetFiles(goldenDir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            Assert.GreaterOrEqual(files.Length, 5, "Expected at least 5 shared golden fixtures");

            var engine = new SimulationEngine(SimulationEngine.CreatePhase02PlaceholderPipeline());

            foreach (string file in files)
            {
                string json = File.ReadAllText(file);
                var fixture = JsonUtility.FromJson<GoldenFixtureDto>(json);
                Assert.IsNotNull(fixture, $"Failed to parse {file}");

                string puzzleCanon = CanonicalSerializer.SerializePuzzleDefinition(fixture.puzzle);
                Assert.AreEqual(fixture.expected.canonicalSamples.puzzle, puzzleCanon, $"Puzzle canonical mismatch in {fixture.name}");

                SimulationRunOutcome outcome = engine.Run(fixture.puzzle, fixture.actionSequence.actions);
                Assert.IsTrue(outcome.Ok, $"Expected valid run in {fixture.name}, got {outcome.Validation.ErrorCode}");

                SimulationResult res = outcome.Result;
                Assert.AreEqual(fixture.expected.puzzleDigest, res.PuzzleDigest, $"PuzzleDigest mismatch in {fixture.name}");
                Assert.AreEqual(fixture.expected.planningStateHash, res.PlanningStateHash, $"PlanningStateHash mismatch in {fixture.name}");
                CollectionAssert.AreEqual(fixture.expected.tickHashes, res.TickHashes, $"TickHashes mismatch in {fixture.name}");
                Assert.AreEqual(fixture.expected.finalStateHash, res.FinalStateHash, $"FinalStateHash mismatch in {fixture.name}");
                Assert.AreEqual(fixture.expected.finalResultHash, res.FinalResultHash, $"FinalResultHash mismatch in {fixture.name}");
                Assert.AreEqual(fixture.expected.remainingAP, res.FinalState.RemainingAP, $"RemainingAP mismatch in {fixture.name}");
                Assert.AreEqual(fixture.expected.nextEntityId, res.FinalState.NextEntityId, $"NextEntityId mismatch in {fixture.name}");
                Assert.IsFalse(res.IsCompleteEngine);
                Assert.IsFalse(res.Victory);
                Assert.AreEqual(0, res.Crowns);
                Assert.AreEqual(0, res.TotalScore);
                Assert.AreEqual(fixture.puzzle.totalTicks, res.Snapshots.Length);

                // Verify snapshot isolation: mutating FinalState must not mutate captured snapshot
                int origElev = res.Snapshots[0].Tiles[0].Elevation;
                res.FinalState.Tiles[0].Elevation = 99;
                Assert.AreEqual(origElev, res.Snapshots[0].Tiles[0].Elevation);
            }
        }

        [Test]
        public void SharedInvalidFixtures_AllRejectAtomicallyWithMatchingErrorCodes()
        {
            string invalidDir = Path.Combine(GetFixturesRoot(), "invalid");
            string[] files = Directory.GetFiles(invalidDir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            Assert.GreaterOrEqual(files.Length, 10, "Expected at least 10 shared invalid fixtures");

            var engine = new SimulationEngine(SimulationEngine.CreatePhase02PlaceholderPipeline());

            foreach (string file in files)
            {
                string json = File.ReadAllText(file);
                var fixture = JsonUtility.FromJson<InvalidFixtureDto>(json);
                Assert.IsNotNull(fixture, $"Failed to parse {file}");

                PlanningState initial = ActionApplier.CreatePlanningState(fixture.puzzle);
                string beforeHash = StateHasher.HashPlanningState(initial);

                ApplySequenceResult applied = ActionApplier.ApplyActionSequence(initial, fixture.actionSequence.actions);
                Assert.IsFalse(applied.Validation.Valid, $"Expected rejection in {fixture.name}");
                Assert.AreEqual(fixture.expectedErrorCode, applied.Validation.ErrorCode.ToString(), $"ErrorCode mismatch in {fixture.name}");
                Assert.AreEqual(fixture.expectedFailedActionIndex, applied.Validation.FailedActionIndex, $"FailedActionIndex mismatch in {fixture.name}");
                Assert.AreEqual(beforeHash, StateHasher.HashPlanningState(applied.State), $"State mutated on failed sequence in {fixture.name}");

                SimulationRunOutcome simOutcome = engine.Run(fixture.puzzle, fixture.actionSequence.actions);
                Assert.IsFalse(simOutcome.Ok);
                Assert.AreEqual(fixture.expectedErrorCode, simOutcome.Validation.ErrorCode.ToString());
            }
        }

        [Test]
        public void ReplayEngine_UndoRedoPrefixProducesIdenticalState()
        {
            string file = Path.Combine(GetFixturesRoot(), "golden", "03-remove-and-rotate-accounting.json");
            var fixture = JsonUtility.FromJson<GoldenFixtureDto>(File.ReadAllText(file));
            var full = ReplayEngine.ReconstructPlanningState(fixture.puzzle, fixture.actionSequence.actions);
            var prefix = ReplayEngine.ReconstructPlanningState(fixture.puzzle, fixture.actionSequence.actions.Take(2).ToArray());
            var reapplied = ActionApplier.ApplyActionSequence(prefix.State, fixture.actionSequence.actions.Skip(2).ToArray());

            Assert.IsTrue(full.Validation.Valid);
            Assert.IsTrue(reapplied.Validation.Valid);
            Assert.AreEqual(
                CanonicalSerializer.SerializePlanningState(full.State),
                CanonicalSerializer.SerializePlanningState(reapplied.State));
        }

        [Serializable]
        private class Phase03ExpectedDto
        {
            public string puzzleDigest;
            public string planningStateHash;
            public string[] tickHashes;
            public string finalStateHash;
            public string finalResultHash;
            public bool isCompleteEngine;
            public bool victory;
            public int crowns;
            public int totalScore;
            public ScoreBreakdown scoreBreakdown;
            public string[] synergies;
            public int causalEventCount;
            public string causalEventsHash;
        }

        [Serializable]
        private class Phase03GoldenFixtureDto
        {
            public string name;
            public string description;
            public PuzzleDefinition puzzle;
            public ActionSequence actionSequence;
            public Phase03ExpectedDto expected;
        }

        [Test]
        public void Phase03GoldenFixtures_All22PassWithBitIdenticalHashes()
        {
            string dir = Path.Combine(GetFixturesRoot(), "golden-phase03");
            string[] files = Directory.GetFiles(dir, "*.json").OrderBy(p => p, StringComparer.Ordinal).ToArray();
            Assert.GreaterOrEqual(files.Length, 20, "Expected at least 20 Phase 03 golden fixtures");

            var engine = new SimulationEngine();
            var opts = new SimulationRunOptions { CaptureTelemetry = true };

            foreach (string file in files)
            {
                var fixture = JsonUtility.FromJson<Phase03GoldenFixtureDto>(File.ReadAllText(file));
                Assert.IsNotNull(fixture, $"Failed to parse {file}");

                SimulationRunOutcome outcome = engine.Run(fixture.puzzle, fixture.actionSequence.actions, opts);
                Assert.IsTrue(outcome.Ok, $"Expected Ok in {fixture.name}, got {outcome.Validation.ErrorCode}");

                SimulationResult res = outcome.Result;
                Assert.IsTrue(res.IsCompleteEngine);
                Assert.AreEqual(fixture.expected.puzzleDigest, res.PuzzleDigest, $"PuzzleDigest mismatch in {fixture.name}");
                Assert.AreEqual(fixture.expected.planningStateHash, res.PlanningStateHash, $"PlanningHash mismatch in {fixture.name}");
                CollectionAssert.AreEqual(fixture.expected.tickHashes, res.TickHashes, $"TickHashes mismatch in {fixture.name}");
                Assert.AreEqual(fixture.expected.finalStateHash, res.FinalStateHash, $"FinalStateHash mismatch in {fixture.name}");
                Assert.AreEqual(fixture.expected.finalResultHash, res.FinalResultHash, $"FinalResultHash mismatch in {fixture.name}");
                Assert.AreEqual(fixture.expected.victory, res.Victory, $"Victory mismatch in {fixture.name}");
                Assert.AreEqual(fixture.expected.crowns, res.Crowns, $"Crowns mismatch in {fixture.name}");
                Assert.AreEqual(fixture.expected.totalScore, res.TotalScore, $"TotalScore mismatch in {fixture.name}");
                CollectionAssert.AreEqual(fixture.expected.synergies, res.FinalState.Synergies, $"Synergies mismatch in {fixture.name}");
                Assert.AreEqual(fixture.expected.causalEventCount, res.CausalEvents.Length, $"CausalEvents mismatch in {fixture.name}");
                Assert.AreEqual(
                    fixture.expected.causalEventsHash,
                    StateHasher.Sha256Utf8Hex(CanonicalSerializer.SerializeCausalEvents(res.CausalEvents)),
                    $"CausalEventsHash content mismatch in {fixture.name}");
            }
        }
    }
}
