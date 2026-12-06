using System;
using System.Collections.Generic;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Players;

namespace IPLLegends.Persistence
{
    [Serializable]
    public sealed class CareerSave
    {
        public int schemaVersion = 2;
        public string careerId;
        public string careerName;
        public GameMode gameMode;
        public string seasonId;
        public long createdUtcTicks;
        public long modifiedUtcTicks;
        public int currentSeasonNumber = 1;
        public FranchiseRecord franchise;
        public PlayerPerformanceLedgerSnapshot seasonPerformance = new PlayerPerformanceLedgerSnapshot();
        public List<string> completedMilestones = new List<string>(),
                seasonPerformance = new PlayerPerformanceLedgerSnapshot();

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
                completedMilestones = new List<string>()
            };
        }
    }
}
