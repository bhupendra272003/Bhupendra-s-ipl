using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Presentation;
using IPLLegends.Rules;
using UnityEngine;

namespace IPLLegends.Tests
{
    public sealed class ImpactPlayerMatchFlowIntegrationTests
    {
        [Test]
        public void MatchFlowAtomicallyReplacesAnUnusedBatterAtInningsStart()
        {
            var root = new GameObject("ImpactPlayerMatchFlowTest");
            try
            {
                var coordinator = root.AddComponent<MatchFlowCoordinator>();
                List<PlayerRecord> battingXI = CreateXI("home", PlayerRole.Batter);
                List<PlayerRecord> bowlingXI = CreateXI("away", PlayerRole.Bowler);
                Assert.IsTrue(coordinator.ConfigureMatchBootstrap(CreateBootstrap(battingXI, bowlingXI)));

                PlayerRecord outgoing = battingXI[2];
                var incoming = new PlayerRecord
                {
                    playerId = "home-impact",
                    displayName = "Impact Batter",
                    countryCode = "IND",
                    role = PlayerRole.Batter
                };
                var state = CreateTeamState("HOME", true, battingXI, incoming.playerId);
                var request = new ImpactPlayerRequest
                {
                    incomingPlayer = incoming,
                    replacedPlayer = outgoing,
                    replacedPlayerId = outgoing.playerId,
                    window = ImpactSubstitutionWindow.StartOfInnings,
                    inningsNumber = 1,
                    currentOverNumber = 0,
                    oversPerSide = 20
                };

                ImpactPlayerDecision decision;
                Assert.IsTrue(coordinator.TryApplyImpactPlayerSubstitution(
                    new ImpactPlayerRuleset(), state, request, out decision), decision.reason);
                Assert.IsTrue(decision.canBatInCurrentInnings);
                Assert.AreEqual(1, state.impactPlayersUsed);
                Assert.IsFalse(state.playingXIPlayerIds.Contains(outgoing.playerId));
                CollectionAssert.Contains(state.playingXIPlayerIds, incoming.playerId);

                PlayerRecord nextBatter;
                Assert.IsTrue(coordinator.TryGetNextCpuBatter(out nextBatter));
                Assert.AreEqual(incoming.playerId, nextBatter.playerId);
                Assert.AreEqual(11, state.playingXIPlayerIds.Count);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void MatchFlowRejectsRosterMismatchBeforeMutatingImpactPlayerState()
        {
            var root = new GameObject("ImpactPlayerMatchFlowMismatchTest");
            try
            {
                var coordinator = root.AddComponent<MatchFlowCoordinator>();
                List<PlayerRecord> battingXI = CreateXI("home", PlayerRole.Batter);
                List<PlayerRecord> bowlingXI = CreateXI("away", PlayerRole.Bowler);
                Assert.IsTrue(coordinator.ConfigureMatchBootstrap(CreateBootstrap(battingXI, bowlingXI)));

                PlayerRecord outgoing = battingXI[2];
                var incoming = new PlayerRecord
                {
                    playerId = "home-impact",
                    displayName = "Impact Batter",
                    countryCode = "IND",
                    role = PlayerRole.Batter
                };
                var state = CreateTeamState("HOME", true, battingXI, incoming.playerId);
                state.playingXIPlayerIds[2] = "stale-roster-player";
                var request = new ImpactPlayerRequest
                {
                    incomingPlayer = incoming,
                    replacedPlayer = outgoing,
                    replacedPlayerId = outgoing.playerId,
                    window = ImpactSubstitutionWindow.StartOfInnings,
                    inningsNumber = 1,
                    currentOverNumber = 0,
                    oversPerSide = 20
                };

                ImpactPlayerDecision decision;
                Assert.IsFalse(coordinator.TryApplyImpactPlayerSubstitution(
                    new ImpactPlayerRuleset(), state, request, out decision));
                Assert.AreEqual(0, state.impactPlayersUsed);
                Assert.AreEqual(outgoing.playerId, state.replacedPlayerIds.Count == 0
                    ? outgoing.playerId : state.replacedPlayerIds[0]);
                PlayerRecord nextBatter;
                Assert.IsTrue(coordinator.TryGetNextCpuBatter(out nextBatter));
                Assert.AreEqual(outgoing.playerId, nextBatter.playerId);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void BowlerCanBeCompletedBeforeBatterAtCombinedEndOfOverStoppage()
        {
            var flow = new MatchFlowStateMachine();
            Assert.IsTrue(flow.TryStartDelivery());
            Assert.IsTrue(flow.MarkBallSettled());
            flow.MarkDeliveryScored(false, true, true);

            Assert.AreEqual(MatchFlowState.AwaitingBatterAndBowlerChange, flow.State);
            Assert.IsTrue(flow.CompleteBowlerChange());
            Assert.AreEqual(MatchFlowState.AwaitingBatterChange, flow.State);
            Assert.IsTrue(flow.CompleteBatterChange());
            Assert.AreEqual(MatchFlowState.ReadyForDelivery, flow.State);
        }

        private static ImpactPlayerTeamState CreateTeamState(string teamId, bool batting,
            IList<PlayerRecord> players, string incomingId)
        {
            var state = new ImpactPlayerTeamState
            {
                teamId = teamId,
                isBattingTeam = batting,
                overseasPlayersInStartingXI = 0,
                overseasPlayersCurrentlyOnField = 0
            };
            foreach (PlayerRecord player in players)
                state.playingXIPlayerIds.Add(player.playerId);
            state.nominatedSubstituteIds.Add(incomingId);
            return state;
        }

        private static MatchBootstrapData CreateBootstrap(List<PlayerRecord> battingXI,
            List<PlayerRecord> bowlingXI)
        {
            return new MatchBootstrapData
            {
                matchId = "impact-test",
                oversPerInnings = 20,
                firstBattingTeamId = "HOME",
                secondBattingTeamId = "AWAY",
                firstBattingTeamName = "Home",
                secondBattingTeamName = "Away",
                firstBattingXI = battingXI,
                secondBattingXI = bowlingXI,
                openingStrikerId = battingXI[0].playerId,
                openingNonStrikerId = battingXI[1].playerId,
                openingBowlerId = bowlingXI[0].playerId
            };
        }

        private static List<PlayerRecord> CreateXI(string prefix, PlayerRole role)
        {
            var players = new List<PlayerRecord>();
            for (int i = 0; i < 11; i++)
            {
                players.Add(new PlayerRecord
                {
                    playerId = prefix + "-" + i,
                    displayName = prefix + " player " + i,
                    countryCode = "IND",
                    role = role
                });
            }
            return players;
        }
    }
}