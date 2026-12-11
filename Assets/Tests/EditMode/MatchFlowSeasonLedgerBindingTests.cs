using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Rules;
using IPLLegends.Presentation;
using UnityEngine;

namespace IPLLegends.Tests
{
    public sealed class MatchFlowSeasonLedgerBindingTests
    {
        private static List<PlayerRecord> Team(string teamId)
        {
            var players = new List<PlayerRecord>();
            for (int i = 0; i < 11; i++)
            {
                PlayerRole role = i == 10 ? PlayerRole.Bowler : (i == 0 ? PlayerRole.WicketKeeperBatter : PlayerRole.Batter);
                PlayerRecord player = PlayerRecord.Create(teamId + " Player " + i, "IND", "India", 25, role);
                player.playerId = teamId + "-player-" + i;
                player.contract = PlayerContract.Create(teamId, 100, 1);
                players.Add(player);
            }
            return players;
        }

        [Test]
        public void MatchBootstrapKeepsRestoredSeasonLedgerAndPriorMatchTotals()
        {
            var root = new GameObject("SeasonLedgerBindingTest");
            try
            {
                var coordinator = root.AddComponent<MatchFlowCoordinator>();
                var shared = new PlayerPerformanceLedger();
                shared.BeginMatch("previous-match");
                for (int i = 0; i < 5; i++)
                    shared.RegisterDelivery(new DeliveryOutcome
                    {
                        strikerId = "CSK-player-1", bowlerId = "DC-player-10", batterRuns = 4
                    }, "CSK", "DC");
                shared.EndInnings("CSK-player-1", "CSK-player-2");

                Assert.IsTrue(coordinator.ConfigureSeasonPerformanceLedger(shared));
                var batting = Team("CSK");
                var bowling = Team("DC");
                var data = new MatchBootstrapData
                {
                    matchId = "next-match",
                    oversPerInnings = 5,
                    firstBattingTeamId = "CSK",
                    secondBattingTeamId = "DC",
                    firstBattingTeamName = "Chennai",
                    secondBattingTeamName = "Delhi",
                    firstBattingXI = batting,
                    secondBattingXI = bowling,
                    openingStrikerId = batting[1].playerId,
                    openingNonStrikerId = batting[2].playerId,
                    openingBowlerId = bowling[10].playerId
                };

                Assert.IsTrue(coordinator.ConfigureMatchBootstrap(data));
                Assert.AreSame(shared, coordinator.Performance);
                Assert.AreEqual(20, coordinator.Performance.GetLeaderboard(PerformanceCategory.OrangeCap)[0].performance.runs);
                Assert.AreEqual(2, coordinator.Performance.GetPlayerMatchHistory("CSK-player-1").Count);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
