using System.Security.Cryptography;
using System.Text;
using Chronogrove.Shared;

namespace Chronogrove.Simulation
{
    public static class StateHasher
    {
        public static string Sha256Utf8Hex(string input)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(input);
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                var sb = new StringBuilder(64);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        public static string HashPuzzleDefinition(PuzzleDefinition puzzle) =>
            Sha256Utf8Hex(CanonicalSerializer.SerializePuzzleDefinition(puzzle));

        public static string HashPlanningState(PlanningState state) =>
            Sha256Utf8Hex(CanonicalSerializer.SerializePlanningState(state));

        public static string HashSimulationState(SimulationState state) =>
            Sha256Utf8Hex(CanonicalSerializer.SerializeSimulationState(state));

        public static string HashFinalResult(
            string rulesVersion,
            string puzzleId,
            string puzzleDigest,
            bool isCompleteEngine,
            bool victory,
            int crowns,
            int totalScore,
            ScoreBreakdown score,
            string finalStateHash) =>
            Sha256Utf8Hex(CanonicalSerializer.SerializeFinalResult(
                rulesVersion, puzzleId, puzzleDigest, isCompleteEngine,
                victory, crowns, totalScore, score, finalStateHash));
    }
}
