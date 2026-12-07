using System;
using System.Collections.Generic;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Players;
using IPLLegends.Rules;
using IPLLegends.Tournament;

namespace IPLLegends.Persistence
{
    [Serializable]
    public sealed class CareerSave
    {
        public int schemaVersion = 3;
        public string careerId;
        public string careerName;
        public GameMode gameMode;
        public string seasonId;
        public long createdUtcTicks;
        public long modifiedUtcTicks;
        public int currentSeasonNumber = 1;
        public FranchiseRecord franchise;
        public PlayerPerformanceLedgerSnapshot seasonPerformance = new PlayerPerformanceLedgerSnapshot();
        public TournamentSnapshot tournament = new TournamentSnapshot();
        // Audit/checkpoint metadata for the latest accepted delivery; this is not a resumable innings state.
        public MatchDeliveryEvent latestMatchDelivery;
        public MatchResult latestMatchResult;
        public List<string> completedMilestones = new List<string>();

        public static CareerSave Create(string careerName, GameMode gameMode, string seasonId, FranchiseRecord franchise)
        {
            var now = DateTime.UtcNow.Ticks;
            return new CareerSave
            {
                careerId = Guid.NewGuid().ToString("N"),
                careerName = careerName.Trim(),
                gameMode = gameMode,
                seasonId = seasonId == null ? string.Empty : seasonId.Trim(),
                createdUtcTicks = now,
                modifiedUtcTicks = now,
                franchise = franchise,
                completedMilestones = new List<string>(),
                seasonPerformance = new PlayerPerformanceLedgerSnapshot(),
                tournament = new TournamentSnapshot()
            };
        }
    }
}