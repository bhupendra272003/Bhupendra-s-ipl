using System;
using UnityEngine;
namespace IPLLegends.Presentation
{
    [Serializable]
    public struct MatchHudState
    {
        public string battingTeam;
        public string bowlingTeam;
        public int runs, wickets, legalBalls, target, totalOvers;
        public string strikerName, nonStrikerName, bowlerName, statusMessage;
        public int strikerRuns, strikerBalls, nonStrikerRuns, nonStrikerBalls;
        public int bowlerRuns, bowlerWickets, bowlerLegalBalls;
        public int LegalBallsPerInnings => Mathf.Max(1, totalOvers) * 6;
        public int BallsRemaining => Mathf.Max(0, LegalBallsPerInnings - Mathf.Max(0, legalBalls));
        public float RequiredRunRate => target <= runs || BallsRemaining <= 0 ? 0f : (target - runs) * 6f / BallsRemaining;
        public string OversText => (Mathf.Max(0, legalBalls) / 6) + "." + (Mathf.Max(0, legalBalls) % 6);
        public string ScoreText => $"{Mathf.Max(0, runs)}/{Mathf.Clamp(wickets, 0, 10)}";
        public string RequiredRunRateText => target <= 0 ? "--" : RequiredRunRate.ToString("0.00");
    }
}
