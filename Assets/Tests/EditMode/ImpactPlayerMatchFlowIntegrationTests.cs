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
                CollectionAssert.Contains(state.playingXIPlayerIds, outgoing.playerId);
                CollectionAssert.DoesNotContain(state.playingXIPlayerIds, incoming.playerId);
                Assert.AreEqual(0, state.replacedPlayerIds.Count);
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
        public void SelectionPanelCommitsThroughBridgeIntoTheLiveMatchCoordinator()
        {
            var root = new GameObject("ImpactPlayerSelectionIntegrationTest");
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

                var incomingDropdown = root.AddComponent<UnityEngine.UI.Dropdown>();
                var replacedDropdown = root.AddComponent<UnityEngine.UI.Dropdown>();
                var applyButton = root.AddComponent<UnityEngine.UI.Button>();
                var eligibilityText = root.AddComponent<UnityEngine.UI.Text>();
                var statusText = root.AddComponent<UnityEngine.UI.Text>();
                var panel = root.AddComponent<ImpactPlayerSelectionPanel>();
                SetField(panel, "incomingPlayerDropdown", incomingDropdown);
                SetField(panel, "replacedPlayerDropdown", replacedDropdown);
                SetField(panel, "applyButton", applyButton);
                SetField(panel, "eligibilityText", eligibilityText);
                SetField(panel, "statusText", statusText);
                var roster = new List<PlayerRecord>(battingXI) { incoming };
                panel.Configure(new ImpactPlayerRuleset(), state, roster,
                    ImpactSubstitutionWindow.StartOfInnings, 1, 0, 20);

                var bridge = root.AddComponent<ImpactPlayerMatchBridge>();
                bridge.SetMatchFlowCoordinator(coordinator);
                bridge.SetSelectionPanel(panel);
                incomingDropdown.value = 1;
                replacedDropdown.value = 3; // Placeholder, then XI indices 0, 1, 2.
                panel.RefreshEligibility();

                Assert.IsTrue(applyButton.interactable);
                applyButton.onClick.Invoke();

                Assert.AreEqual(1, state.impactPlayersUsed);
                PlayerRecord nextBatter;
                Assert.IsTrue(coordinator.TryGetNextCpuBatter(out nextBatter));
                Assert.AreEqual(incoming.playerId, nextBatter.playerId);
                Assert.AreEqual("Impact Player registered: Impact Batter. Match lineup updated.", statusText.text);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            field.SetValue(target, value);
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