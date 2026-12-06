using System;

namespace IPLLegends.Rules
{
    [Serializable]
    public struct InningsSnapshot
    {
        public int runs;
        public int wickets;
        public int legalBalls;
        public int totalOvers;
        public int target;
        public bool isComplete;
        public string completionReason;
        public int BallsRemaining => Math.Max(0, totalOvers * 6 - legalBalls);
        public string OversText => Math.Max(0, legalBalls) / 6 + "." + Math.Max(0, legalBalls) % 6;
        public string ScoreText => Math.Max(0, runs) + "/" + Math.Max(0, wickets);
        public float RequiredRunRate => target <= runs || BallsRemaining == 0 ? 0f : (target - runs) * 6f / BallsRemaining;
    }
}