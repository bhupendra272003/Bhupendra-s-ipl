using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using IPLLegends.Players;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class OfflineCpuOpponentTurnDirectorTests
    {
        [Test]
        public void MatchFlowOffersUnusedBatterAndQuotaEligibleBowlerForCpuChanges()
        {
            GameObject host = new GameObject("CPU substitution test");
            try
            {
                MatchFlowCoordinator flow = host.AddComponent<MatchFlowCoordinator>();
                List<PlayerRecord> batting = CreateXI("HOME", false);
                List<PlayerRecord> bowling = CreateXI("AWAY", true);

                var data = new MatchBootstrapData
                {
                    matchId = "cpu-substitution-test",
                    oversPerInnings = 5,
                    firstBattingTeamId = "HOME",
                    secondBattingTeamId = "AWAY",
                    firstBattingTeamName = "Home",
                    secondBattingTeamName = "Away",
                    firstBattingXI = batting,
                    secondBattingXI = bowling,
                    openingStrikerId = batting[1].playerId,
                    openingNonStrikerId = batting[2].playerId,
                    openingBowlerId = bowling[1].playerId,
                    cpuTeamId = "AWAY"
                };

                Assert.IsTrue(flow.ConfigureMatchBootstrap(data));
                Assert.IsTrue(flow.TryGetNextCpuBatter(out PlayerRecord nextBatter));
                Assert.AreEqual(batting[0].playerId, nextBatter.playerId);
                Assert.IsTrue(flow.TryGetNextCpuBowler(out PlayerRecord nextBowler));
                Assert.AreEqual(bowling[2].playerId, nextBowler.playerId);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        private static List<PlayerRecord> CreateXI(string prefix, bool bowlingSide)
        {
            var players = new List<PlayerRecord>();
            for (int i = 0; i < 11; i++)
            {
                PlayerRole role = i == 0 ? PlayerRole.WicketKeeperBatter :
                    (bowlingSide && i >= 1 ? PlayerRole.Bowler :
                    (!bowlingSide && i >= 8 ? PlayerRole.Bowler : PlayerRole.Batter));
                PlayerRecord player = PlayerRecord.Create(prefix + " Player " + i, "IND", "India", 25, role);
                if (bowlingSide && i >= 1 && player.attributes != null) player.attributes.bowling = 85;
                players.Add(player);
            }
            return players;
        }
    }
}
