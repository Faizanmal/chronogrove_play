using System.IO;
using Chronogrove.Application;
using Chronogrove.Bridge;
using Chronogrove.Shared;
using Chronogrove.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Chronogrove.Tests.EditMode
{
    public sealed class GameSessionTests
    {
        private static PuzzleDefinition LoadParchedTerrace()
        {
            string fullPath = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", "shared-fixtures", "puzzles", "01-the-parched-terrace.json"));
            return JsonUtility.FromJson<PuzzleDefinition>(File.ReadAllText(fullPath));
        }

        [Test]
        public void GameSession_PlaceUndoRedoRestart_PreservesExactDeterministicState()
        {
            var go = new GameObject("TestSession");
            try
            {
                var session = go.AddComponent<GameSessionController>();
                PuzzleDefinition puzzle = LoadParchedTerrace();
                session.StartMission(puzzle, new CrownThresholdsConfig { crown1 = 4500, crown2 = 5858, crown3 = 6607 }, true, false);

                Assert.AreEqual(GameSessionPhase.Planning, session.CurrentPhase);
                string hashBefore = StateHasher.HashPlanningState(session.CurrentPlanning);

                // Find first buildable non-void empty tile
                int buildableIdx = -1;
                for (int i = 0; i < session.CurrentPlanning.Tiles.Length; i++)
                {
                    TileState t = session.CurrentPlanning.Tiles[i];
                    if (t.Biome != BiomeType.Void && t.StructureType == StructureType.None)
                    {
                        buildableIdx = i;
                        break;
                    }
                }
                Assert.GreaterOrEqual(buildableIdx, 0);

                Assert.IsTrue(session.TryPlaceStructure(buildableIdx, StructureType.Aqueduct, 0, out var val));
                Assert.IsTrue(val.Valid);
                Assert.AreEqual(puzzle.maxAP - 1, session.RemainingAP);
                string hashAfterPlace = StateHasher.HashPlanningState(session.CurrentPlanning);

                Assert.IsTrue(session.Undo());
                Assert.AreEqual(hashBefore, StateHasher.HashPlanningState(session.CurrentPlanning));
                Assert.AreEqual(puzzle.maxAP, session.RemainingAP);

                Assert.IsTrue(session.Redo());
                Assert.AreEqual(hashAfterPlace, StateHasher.HashPlanningState(session.CurrentPlanning));

                session.RestartPlanning();
                Assert.AreEqual(hashBefore, StateHasher.HashPlanningState(session.CurrentPlanning));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CalibratedCrownsAndSolutionDna_MatchAuthoritativeContract()
        {
            var cfg = new CrownThresholdsConfig { mode = "calibrated_v1", crown1 = 4500, crown2 = 5858, crown3 = 6607 };
            Assert.AreEqual(0, cfg.ComputeCrowns(false, 9999));
            Assert.AreEqual(1, cfg.ComputeCrowns(true, 4600));
            Assert.AreEqual(2, cfg.ComputeCrowns(true, 5999));
            Assert.AreEqual(3, cfg.ComputeCrowns(true, 6657));
        }

        [Test]
        public void DevvitBridge_OfflineEditorMockCorrelatesRequestId()
        {
            var go = new GameObject("ChronogroveBridge");
            try
            {
                var bridge = go.AddComponent<ChronogroveDevvitBridge>();
                Assert.IsFalse(bridge.IsWebGlProduction);
                string receivedId = null;
                string sentId = bridge.SendRequest("getDaily", "{}", resp => { receivedId = resp.requestId; });
                Assert.AreEqual(sentId, receivedId);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
