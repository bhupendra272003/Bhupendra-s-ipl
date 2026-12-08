using System;
using System.Collections.Generic;

namespace IPLLegends.Tournament
{
    public enum SuperOverSeriesStatus
    {
        AwaitingNominations,
        FirstInnings,
        SecondInnings,
        TieRequiresNextRound,
        Completed,
        Abandoned
    }

    [Serializable]
    public sealed class SuperOverTeamNomination
    {
        public string teamId;
        public List<string> batterIds = new List<string>();
        public string bowlerId;
        // The bowling side selects a ball and end. The same ball is reused and the end reverses in later rounds.
        public string selectedBallId;
        public string bowlingEndId;
    }

    [Serializable]
    public sealed class SuperOverInningsResult
    {
        public string battingTeamId;
        public string bowlingTeamId;
        public string bowlerId;
        public int runs;
        public int wickets;
        public int legalBalls;
        public int unsuccessfulReviewsUsed;
        public bool isComplete;
        public string completionReason;
        public List<string> dismissedBatterIds = new List<string>();
    }

    [Serializable]
    public sealed class SuperOverRoundSnapshot
    {
        public int roundNumber;
        public string firstBattingTeamId;
        public string secondBattingTeamId;
        public SuperOverTeamNomination firstTeamNomination;
        public SuperOverTeamNomination secondTeamNomination;
        public SuperOverInningsResult firstInnings;
        public SuperOverInningsResult secondInnings;
        public string winnerTeamId;
        public bool isTied;
        public bool isAbandoned;
    }

    [Serializable]
    public sealed class SuperOverSeriesSnapshot
    {
        public int schemaVersion = 1;
        public string matchId;
        public string teamOneId;
        public string teamTwoId;
        public string regulationSecondBattingTeamId;
        public string winnerTeamId;
        public SuperOverSeriesStatus status = SuperOverSeriesStatus.AwaitingNominations;
        public int currentRoundNumber = 1;
        public string nextRoundFirstBattingTeamId;
        public List<string> teamOneDismissedInSuperOvers = new List<string>();
        public List<string> teamTwoDismissedInSuperOvers = new List<string>();
        public string teamOnePreviousBowlerId;
        public string teamTwoPreviousBowlerId;
        public string teamOneSelectedBallId;
        public string teamTwoSelectedBallId;
        public string teamOnePreviousBowlingEndId;
        public string teamTwoPreviousBowlingEndId;
        public List<SuperOverRoundSnapshot> rounds = new List<SuperOverRoundSnapshot>();
    }
}