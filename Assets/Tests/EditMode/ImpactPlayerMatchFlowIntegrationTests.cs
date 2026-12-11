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
        public void ApplyRejectsDuplicatePlayingXIIdsWithoutMutatingAnyTeamState()
        {
            var rules = new ImpactPlayerRuleset();
            var incoming = new PlayerRecord
            {
                playerId = "home-impact-duplicate-xi",
                displayName = "Impact Batter",
                countryCode = "IND",
                role = PlayerRole.Batter
            };
            var state = new ImpactPlayerTeamState
            {
                teamId = "HOME",
                isBattingTeam = true,
                overseasPlayersInStartingXI = 0,
                overseasPlayersCurrentlyOnField = 0
            };
            state.playingXIPlayerIds.Add("home-0");
            state.playingXIPlayerIds.Add("home-0");
            state.nominatedSubstituteIds.Add(incoming.playerId);
            var request = new ImpactPlayerRequest
            {
                incomingPlayer = incoming,
                replacedPlayerId = "home-0",
                window = ImpactSubstitutionWindow.StartOfInnings,
                inningsNumber = 1,
                currentOverNumber = 0,
                oversPerSide = 20
            };

            ImpactPlayerDecision decision;
            Assert.IsFalse(ImpactPlayerSubstitutionService.Apply(rules, state, request, out decision));
            StringAssert.Contains("duplicate player IDs", decision.reason);
            Assert.AreEqual(0, state.impactPlayersUsed);
            CollectionAssert.AreEqual(new[] { "home-0", "home-0" }, state.playingXIPlayerIds);
            CollectionAssert.IsEmpty(state.usedSubstituteIds);
            CollectionAssert.IsEmpty(state.replacedPlayerIds);
        }

        [Test]
        public void ValidateRejectsDuplicateSubstituteHistoryBeforeASecondCommit()
        {
            var rules = new ImpactPlayerRuleset();
            var state = new ImpactPlayerTeamState
            {
                teamId = "HOME",
                isBattingTeam = true,
                overseasPlayersInStartingXI = 0,
                overseasPlayersCurrentlyOnField = 0
            };
            state.playingXIPlayerIds.Add("home-0");
            state.nominatedSubstituteIds.Add("home-impact");
            state.usedSubstituteIds.Add("previous-impact");
            state.usedSubstituteIds.Add("previous-impact");
            var request = new ImpactPlayerRequest
            {
                incomingPlayer = new PlayerRecord
                {
                    playerId = "home-impact",
                    displayName = "Impact Batter",
                    countryCode = "IND",
                    role = PlayerRole.Batter
                },
                replacedPlayerId = "home-0",
                window = ImpactSubstitutionWindow.StartOfInnings,
                inningsNumber = 1,
                currentOverNumber = 0,
                oversPerSide = 20
            };

            ImpactPlayerDecision decision = ImpactPlayerSubstitutionService.Validate(rules, state, request);
            Assert.IsFalse(decision.isAllowed);
            StringAssert.Contains("duplicate player IDs", decision.reason);
        }

        [Test]
        public void ImpactBowlerCanReplaceOpeningBowlerBeforeTheFirstDelivery()
        {
            var root = new GameObject("OpeningImpactBowlerMatchFlowTest");
            try
            {
                var coordinator = root.AddComponent<MatchFlowCoordinator>();
                List<PlayerRecord> battingXI = CreateXI("home", PlayerRole.Batter);
                List<PlayerRecord> bowlingXI = CreateXI("away", PlayerRole.Bowler);
                Assert.IsTrue(coordinator.ConfigureMatchBootstrap(CreateBootstrap(battingXI, bowlingXI)));

                PlayerRecord outgoing = bowlingXI[0];
                var incoming = new PlayerRecord
                {
                    playerId = "away-opening-impact",
                    displayName = "Opening Impact Bowler",
                    countryCode = "IND",
                    role = PlayerRole.Bowler
                };
                var state = CreateTeamState("AWAY", false, bowlingXI, incoming.playerId);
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
                Assert.IsTrue(decision.canBowlInCurrentInnings);
                Assert.AreEqual(incoming.playerId, coordinator.ActiveBowlerId);
                Assert.AreEqual(MatchFlowState.ReadyForDelivery, coordinator.State);
                Assert.AreEqual(0, coordinator.GetBowlerLegalBalls(incoming.playerId));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ImpactBowlerCanReplaceCurrentBowlerAtOverBreakAndStartFreshQuota()
        {
            var root = new GameObject("ImpactBowlerMatchFlowTest");
            try
            {
                var coordinator = root.AddComponent<MatchFlowCoordinator>();
                List<PlayerRecord> battingXI = CreateXI("home", PlayerRole.Batter);
                List<PlayerRecord> bowlingXI = CreateXI("away", PlayerRole.Bowler);
                Assert.IsTrue(coordinator.ConfigureMatchBootstrap(CreateBootstrap(battingXI, bowlingXI)));

                for (int ball = 0; ball < 6; ball++)
                    coordinator.Session.RegisterDelivery(new DeliveryOutcome
                    {
                        strikerId = battingXI[0].playerId,
                        bowlerId = bowlingXI[0].playerId
                    }, battingXI[1].playerId);

                var flowField = typeof(MatchFlowCoordinator).GetField("flow",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var flow = (MatchFlowStateMachine)flowField.GetValue(coordinator);
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(flow.MarkBallSettled());
                flow.MarkDeliveryScored(false, true, false);
                SetField(coordinator, "pendingBowlerChange", true);

                PlayerRecord outgoing = bowlingXI[0];
                var incoming = new PlayerRecord
                {
                    playerId = "away-impact",
                    displayName = "Impact Bowler",
                    countryCode = "IND",
                    role = PlayerRole.Bowler
                };
                var state = CreateTeamState("AWAY", false, bowlingXI, incoming.playerId);
                var request = new ImpactPlayerRequest
                {
                    incomingPlayer = incoming,
                    replacedPlayer = outgoing,
                    replacedPlayerId = outgoing.playerId,
                    window = ImpactSubstitutionWindow.EndOfOver,
                    inningsNumber = 1,
                    currentOverNumber = 1,
                    oversPerSide = 20
                };

                ImpactPlayerDecision decision;
                Assert.IsTrue(coordinator.TryApplyImpactPlayerSubstitution(
                    new ImpactPlayerRuleset(), state, request, out decision), decision.reason);
                Assert.IsTrue(decision.canBowlInCurrentInnings);
                Assert.AreEqual(incoming.playerId, coordinator.ActiveBowlerId);
                Assert.AreEqual(0, coordinator.GetBowlerLegalBalls(incoming.playerId));
                Assert.AreEqual(MatchFlowState.ReadyForDelivery, coordinator.State);
                Assert.IsFalse((bool)typeof(MatchFlowCoordinator).GetField("pendingBowlerChange",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .GetValue(coordinator));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ImpactBowlerReplacementAtCombinedWicketAndOverBreakPreservesPendingBatterChange()
        {
            var root = new GameObject("CombinedImpactBowlerAndBatterChangeTest");
            try
            {
                var coordinator = root.AddComponent<MatchFlowCoordinator>();
                List<PlayerRecord> battingXI = CreateXI("home", PlayerRole.Batter);
                List<PlayerRecord> bowlingXI = CreateXI("away", PlayerRole.Bowler);
                Assert.IsTrue(coordinator.ConfigureMatchBootstrap(CreateBootstrap(battingXI, bowlingXI)));

                for (int ball = 0; ball < 6; ball++)
                    coordinator.Session.RegisterDelivery(new DeliveryOutcome
                    {
                        strikerId = battingXI[0].playerId,
                        bowlerId = bowlingXI[0].playerId
                    }, battingXI[1].playerId);

                var flowField = typeof(MatchFlowCoordinator).GetField("flow",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var flow = (MatchFlowStateMachine)flowField.GetValue(coordinator);
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(flow.MarkBallSettled());
                flow.MarkDeliveryScored(false, true, true);
                SetField(coordinator, "pendingBatterChange", true);
                SetField(coordinator, "pendingBowlerChange", true);
                Assert.AreEqual(MatchFlowState.AwaitingBatterAndBowlerChange, coordinator.State);

                PlayerRecord outgoing = bowlingXI[0];
                var incoming = new PlayerRecord
                {
                    playerId = "away-combined-impact",
                    displayName = "Combined Impact Bowler",
                    countryCode = "IND",
                    role = PlayerRole.Bowler
                };
                var state = CreateTeamState("AWAY", false, bowlingXI, incoming.playerId);
                var request = new ImpactPlayerRequest
                {
                    incomingPlayer = incoming,
                    replacedPlayer = outgoing,
                    replacedPlayerId = outgoing.playerId,
                    window = ImpactSubstitutionWindow.EndOfOver,
                    inningsNumber = 1,
                    currentOverNumber = 1,
                    oversPerSide = 20
                };

                ImpactPlayerDecision decision;
                Assert.IsTrue(coordinator.TryApplyImpactPlayerSubstitution(
                    new ImpactPlayerRuleset(), state, request, out decision), decision.reason);
                Assert.IsTrue(decision.canBowlInCurrentInnings);
                Assert.AreEqual(incoming.playerId, coordinator.ActiveBowlerId);
                Assert.AreEqual(0, coordinator.GetBowlerLegalBalls(incoming.playerId));
                Assert.AreEqual(MatchFlowState.AwaitingBatterChange, coordinator.State);
                Assert.IsTrue((bool)typeof(MatchFlowCoordinator).GetField("pendingBatterChange",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .GetValue(coordinator));
                Assert.IsFalse((bool)typeof(MatchFlowCoordinator).GetField("pendingBowlerChange",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .GetValue(coordinator));

                Assert.IsTrue(coordinator.SetNextBatter("home-2", "home player 2"));
                Assert.AreEqual(MatchFlowState.ReadyForDelivery, coordinator.State);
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
                CollectionAssert.Contains(state.playingXIPlayerIds, "stale-roster-player");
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

                var incomingDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "IncomingDropdown");
                var replacedDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "ReplacedDropdown");
                var applyButton = CreateUiControl<UnityEngine.UI.Button>(root, "ApplyButton");
                var eligibilityText = CreateUiControl<UnityEngine.UI.Text>(root, "EligibilityText");
                var statusText = CreateUiControl<UnityEngine.UI.Text>(root, "StatusText");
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
                StringAssert.Contains("Impact Batter", statusText.text);
                StringAssert.Contains("Match lineup updated.", statusText.text);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ImpactPlayerMatchStatesRetainUsageAndSwapBattingTeamForTheChase()
        {
            var firstXI = CreateXI("home", PlayerRole.Batter);
            var secondXI = CreateXI("away", PlayerRole.Bowler);
            var incoming = new PlayerRecord { playerId = "home-impact-persisted", displayName = "Home Impact",
                countryCode = "IND", role = PlayerRole.Batter };
            var first = CreateTeamState("HOME", true, firstXI, incoming.playerId);
            var second = CreateTeamState("AWAY", false, secondXI, "away-impact");
            var states = new ImpactPlayerMatchTeamStates();
            Assert.IsTrue(states.Configure(first, second, "HOME", "AWAY", first.playingXIPlayerIds, second.playingXIPlayerIds));
            var request = new ImpactPlayerRequest { incomingPlayer = incoming, replacedPlayerId = "home-2",
                window = ImpactSubstitutionWindow.StartOfInnings, inningsNumber = 1, currentOverNumber = 0, oversPerSide = 20 };
            ImpactPlayerDecision decision;
            Assert.IsTrue(ImpactPlayerSubstitutionService.Apply(new ImpactPlayerRuleset(), first, request, out decision), decision.reason);
            Assert.IsTrue(states.BeginSecondInnings());
            Assert.IsFalse(first.isBattingTeam); Assert.IsTrue(second.isBattingTeam);
            Assert.AreEqual(1, first.impactPlayersUsed);
            CollectionAssert.Contains(first.usedSubstituteIds, incoming.playerId);
            CollectionAssert.Contains(first.replacedPlayerIds, "home-2");
            Assert.IsFalse(states.BeginSecondInnings());
        }

        [Test]
        public void MatchFlowOwnsBothImpactPlayerStatesAndRejectsUnmanagedState()
        {
            var root = new GameObject("ImpactPlayerTwoInningsStateTest");
            try
            {
                var coordinator = root.AddComponent<MatchFlowCoordinator>();
                var battingXI = CreateXI("home", PlayerRole.Batter);
                var bowlingXI = CreateXI("away", PlayerRole.Bowler);
                Assert.IsTrue(coordinator.ConfigureMatchBootstrap(CreateBootstrap(battingXI, bowlingXI)));
                var first = CreateTeamState("HOME", false, battingXI, "home-impact");
                var second = CreateTeamState("AWAY", true, bowlingXI, "away-impact");
                Assert.IsTrue(coordinator.ConfigureImpactPlayerTeamStates(first, second));
                ImpactPlayerTeamState managed;
                Assert.IsTrue(coordinator.TryGetImpactPlayerTeamState("HOME", out managed));
                Assert.AreSame(first, managed); Assert.IsTrue(first.isBattingTeam); Assert.IsFalse(second.isBattingTeam);
                var unmanaged = CreateTeamState("HOME", true, battingXI, "home-other-impact");
                Assert.IsFalse(coordinator.TryApplyImpactPlayerSubstitution(new ImpactPlayerRuleset(), unmanaged,
                    new ImpactPlayerRequest(), out _));
                Assert.AreEqual(0, unmanaged.impactPlayersUsed);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void SceneBridgeConfiguresPickerAndRoutesCommitsThroughMatchFlow()
        {
            var root = new GameObject("ImpactPlayerSceneBridgeConfigurationTest");
            try
            {
                var coordinator = root.AddComponent<MatchFlowCoordinator>();
                List<PlayerRecord> battingXI = CreateXI("home", PlayerRole.Batter);
                List<PlayerRecord> bowlingXI = CreateXI("away", PlayerRole.Bowler);
                Assert.IsTrue(coordinator.ConfigureMatchBootstrap(CreateBootstrap(battingXI, bowlingXI)));

                var panel = root.AddComponent<ImpactPlayerSelectionPanel>();
                var bridge = root.AddComponent<ImpactPlayerMatchBridge>();
                bridge.SetSelectionPanel(panel);
                bridge.SetMatchFlowCoordinator(coordinator);

                PlayerRecord nominated = new PlayerRecord
                {
                    playerId = "home-impact",
                    displayName = "Impact Batter",
                    countryCode = "IND",
                    role = PlayerRole.Batter
                };
                var roster = new List<PlayerRecord>(battingXI) { nominated };
                ImpactPlayerTeamState state = CreateTeamState("HOME", true, battingXI, nominated.playerId);
                ImpactPlayerTeamState awayState = CreateTeamState("AWAY", false, bowlingXI, "away-impact");
                Assert.IsTrue(coordinator.ConfigureImpactPlayerTeamStates(state, awayState));
                ImpactPlayerTeamState registeredState;
                Assert.IsTrue(coordinator.TryGetImpactPlayerTeamState("HOME", out registeredState));
                Assert.AreSame(state, registeredState);

                bridge.ConfigureSelection(new ImpactPlayerRuleset(), state, roster,
                    ImpactSubstitutionWindow.StartOfInnings, 1, 0, 20);

                var configuredField = typeof(ImpactPlayerSelectionPanel).GetField("configured",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var stateField = typeof(ImpactPlayerSelectionPanel).GetField("teamState",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(configuredField);
                Assert.IsNotNull(stateField);
                Assert.IsTrue((bool)configuredField.GetValue(panel));
                Assert.AreSame(state, stateField.GetValue(panel));
                Assert.IsNotNull(panel.MatchFlowCommitter,
                    "The scene bridge must route selection commits through the live match coordinator.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SceneBridgeFailsClosedForUnmanagedImpactPlayerStateAndCanRecover()
        {
            var root = new GameObject("ImpactPlayerSceneBridgeFailClosedTest");
            try
            {
                var coordinator = root.AddComponent<MatchFlowCoordinator>();
                List<PlayerRecord> battingXI = CreateXI("home", PlayerRole.Batter);
                List<PlayerRecord> bowlingXI = CreateXI("away", PlayerRole.Bowler);
                Assert.IsTrue(coordinator.ConfigureMatchBootstrap(CreateBootstrap(battingXI, bowlingXI)));

                PlayerRecord nominated = new PlayerRecord
                {
                    playerId = "home-impact-guard",
                    displayName = "Impact Guard",
                    countryCode = "IND",
                    role = PlayerRole.Batter
                };
                var roster = new List<PlayerRecord>(battingXI) { nominated };
                ImpactPlayerTeamState managed = CreateTeamState("HOME", true, battingXI, nominated.playerId);
                ImpactPlayerTeamState away = CreateTeamState("AWAY", false, bowlingXI, "away-impact-guard");
                Assert.IsTrue(coordinator.ConfigureImpactPlayerTeamStates(managed, away));

                var incomingDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "GuardIncomingDropdown");
                var replacedDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "GuardReplacedDropdown");
                var applyButton = CreateUiControl<UnityEngine.UI.Button>(root, "GuardApplyButton");
                var eligibilityText = CreateUiControl<UnityEngine.UI.Text>(root, "GuardEligibilityText");
                var statusText = CreateUiControl<UnityEngine.UI.Text>(root, "GuardStatusText");
                var panel = root.AddComponent<ImpactPlayerSelectionPanel>();
                SetField(panel, "incomingPlayerDropdown", incomingDropdown);
                SetField(panel, "replacedPlayerDropdown", replacedDropdown);
                SetField(panel, "applyButton", applyButton);
                SetField(panel, "eligibilityText", eligibilityText);
                SetField(panel, "statusText", statusText);
                var bridge = root.AddComponent<ImpactPlayerMatchBridge>();
                bridge.SetSelectionPanel(panel);
                bridge.SetMatchFlowCoordinator(coordinator);

                ImpactPlayerTeamState unmanaged = CreateTeamState("HOME", true, battingXI, nominated.playerId);
                bridge.ConfigureSelection(new ImpactPlayerRuleset(), unmanaged, roster,
                    ImpactSubstitutionWindow.StartOfInnings, 1, 0, 20);

                var configuredField = typeof(ImpactPlayerSelectionPanel).GetField("configured",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.IsNotNull(configuredField);
                Assert.IsFalse((bool)configuredField.GetValue(panel),
                    "A detached team-state object must never enable the scene picker.");
                Assert.IsFalse(applyButton.interactable);
                StringAssert.Contains("requires rules and team state", statusText.text);
                Assert.AreEqual(0, managed.impactPlayersUsed);
                CollectionAssert.Contains(managed.playingXIPlayerIds, battingXI[2].playerId);
                CollectionAssert.DoesNotContain(managed.playingXIPlayerIds, nominated.playerId);

                bridge.ConfigureSelection(new ImpactPlayerRuleset(), managed, roster,
                    ImpactSubstitutionWindow.StartOfInnings, 1, 0, 20);
                Assert.IsTrue((bool)configuredField.GetValue(panel),
                    "The picker should recover when configured with the coordinator-owned state.");
                Assert.AreEqual(0, managed.impactPlayersUsed);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void MatchFlowTracksOpeningAndIncomingBattersForImpactEligibility()
        {
            var root = new GameObject("ImpactPlayerBatterEligibilityTest");
            try
            {
                var coordinator = root.AddComponent<MatchFlowCoordinator>();
                var battingXI = CreateXI("home", PlayerRole.Batter);
                var bowlingXI = CreateXI("away", PlayerRole.Bowler);
                Assert.IsTrue(coordinator.ConfigureMatchBootstrap(CreateBootstrap(battingXI, bowlingXI)));
                var first = CreateTeamState("HOME", false, battingXI, "home-impact");
                var second = CreateTeamState("AWAY", true, bowlingXI, "away-impact");
                Assert.IsTrue(coordinator.ConfigureImpactPlayerTeamStates(first, second));
                CollectionAssert.AreEquivalent(new[] { "home-0", "home-1" }, first.battersWhoHaveBatted);

                var flowField = typeof(MatchFlowCoordinator).GetField("flow",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var flow = (MatchFlowStateMachine)flowField.GetValue(coordinator);
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(flow.MarkBallSettled());
                flow.MarkDeliveryScored(false, false, true);
                SetField(coordinator, "pendingBatterChange", true);
                Assert.IsTrue(coordinator.SetNextBatter("home-2", "home player 2"));
                CollectionAssert.Contains(first.battersWhoHaveBatted, "home-2");

                var request = new ImpactPlayerRequest {
                    incomingPlayer = new PlayerRecord { playerId = "home-impact", countryCode = "IND", role = PlayerRole.Batter },
                    replacedPlayerId = "home-2", window = ImpactSubstitutionWindow.FallOfWicket,
                    inningsNumber = 1, currentOverNumber = 1, oversPerSide = 20 };
                ImpactPlayerDecision decision = ImpactPlayerSubstitutionService.Validate(new ImpactPlayerRuleset(), first, request);
                Assert.IsTrue(decision.isAllowed, decision.reason);
                Assert.IsFalse(decision.canBatWhenTeamBats);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void StartingTheChaseClearsOnlyTheNewBattingTeamsBatterHistory()
        {
            var firstXI = CreateXI("home", PlayerRole.Batter);
            var secondXI = CreateXI("away", PlayerRole.Bowler);
            var first = CreateTeamState("HOME", true, firstXI, "home-impact");
            var second = CreateTeamState("AWAY", false, secondXI, "away-impact");
            first.battersWhoHaveBatted.Add("home-0");
            second.battersWhoHaveBatted.Add("away-3");
            var states = new ImpactPlayerMatchTeamStates();
            Assert.IsTrue(states.Configure(first, second, "HOME", "AWAY", first.playingXIPlayerIds, second.playingXIPlayerIds));
            Assert.IsTrue(states.BeginSecondInnings());
            Assert.IsFalse(second.battersWhoHaveBatted.Contains("away-3"));
            Assert.IsTrue(states.RecordBatterParticipation("AWAY", "away-0"));
            Assert.IsTrue(states.RecordBatterParticipation("AWAY", "away-1"));
            CollectionAssert.AreEquivalent(new[] { "away-0", "away-1" }, second.battersWhoHaveBatted);
            CollectionAssert.Contains(first.battersWhoHaveBatted, "home-0");
            Assert.IsFalse(states.RecordBatterParticipation("HOME", "home-4"));
        }


        [Test]
        public void SelectionPanelExplainsWhenIncomingImpactPlayerCannotBat()
        {
            var root = new GameObject("ImpactPlayerPickerBatterEligibilityTest");
            try
            {
                List<PlayerRecord> battingXI = CreateXI("home", PlayerRole.Batter);
                PlayerRecord incoming = new PlayerRecord
                {
                    playerId = "home-impact-ui",
                    displayName = "Impact UI Batter",
                    countryCode = "IND",
                    role = PlayerRole.Batter
                };
                var roster = new List<PlayerRecord>(battingXI) { incoming };
                ImpactPlayerTeamState state = CreateTeamState("HOME", true, battingXI, incoming.playerId);
                state.battersWhoHaveBatted.Add(battingXI[0].playerId);

                var incomingDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "EligibilityIncomingDropdown");
                var replacedDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "EligibilityReplacedDropdown");
                var applyButton = CreateUiControl<UnityEngine.UI.Button>(root, "EligibilityApplyButton");
                var eligibilityText = CreateUiControl<UnityEngine.UI.Text>(root, "EligibilityText");
                var statusText = CreateUiControl<UnityEngine.UI.Text>(root, "EligibilityStatusText");
                var panel = root.AddComponent<ImpactPlayerSelectionPanel>();
                SetField(panel, "incomingPlayerDropdown", incomingDropdown);
                SetField(panel, "replacedPlayerDropdown", replacedDropdown);
                SetField(panel, "applyButton", applyButton);
                SetField(panel, "eligibilityText", eligibilityText);
                SetField(panel, "statusText", statusText);

                panel.Configure(new ImpactPlayerRuleset(), state, roster,
                    ImpactSubstitutionWindow.StartOfInnings, 1, 0, 20);
                incomingDropdown.value = 1;
                replacedDropdown.value = 1;
                panel.RefreshEligibility();

                Assert.IsFalse(applyButton.interactable,
                    "A valid preview must not enable a commit without the match coordinator.");
                StringAssert.Contains("cannot bat", eligibilityText.text);
                StringAssert.Contains("Eligibility preview only", eligibilityText.text);
                Assert.AreEqual(0, state.impactPlayersUsed,
                    "Previewing eligibility must not commit a substitution.");
                CollectionAssert.Contains(state.playingXIPlayerIds, battingXI[0].playerId);
                CollectionAssert.DoesNotContain(state.playingXIPlayerIds, incoming.playerId);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }


        [Test]
        public void SelectionPanelFailsClosedWhenMatchCoordinatorIsNotConnected()
        {
            var root = new GameObject("ImpactPlayerCoordinatorRequiredTest");
            try
            {
                List<PlayerRecord> xi = CreateXI("home", PlayerRole.Batter);
                PlayerRecord incoming = new PlayerRecord
                {
                    playerId = "home-impact-unmanaged",
                    displayName = "Unmanaged Impact Batter",
                    countryCode = "IND",
                    role = PlayerRole.Batter
                };
                var roster = new List<PlayerRecord>(xi) { incoming };
                ImpactPlayerTeamState state = CreateTeamState("HOME", true, xi, incoming.playerId);

                var incomingDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "CoordinatorRequiredIncoming");
                var replacedDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "CoordinatorRequiredOutgoing");
                var applyButton = CreateUiControl<UnityEngine.UI.Button>(root, "CoordinatorRequiredApply");
                var eligibilityText = CreateUiControl<UnityEngine.UI.Text>(root, "CoordinatorRequiredEligibility");
                var statusText = CreateUiControl<UnityEngine.UI.Text>(root, "CoordinatorRequiredStatus");
                var panel = root.AddComponent<ImpactPlayerSelectionPanel>();
                SetField(panel, "incomingPlayerDropdown", incomingDropdown);
                SetField(panel, "replacedPlayerDropdown", replacedDropdown);
                SetField(panel, "applyButton", applyButton);
                SetField(panel, "eligibilityText", eligibilityText);
                SetField(panel, "statusText", statusText);

                panel.Configure(new ImpactPlayerRuleset(), state, roster,
                    ImpactSubstitutionWindow.StartOfInnings, 1, 0, 20);
                incomingDropdown.value = 1;
                replacedDropdown.value = 1;
                panel.RefreshEligibility();
                Assert.IsFalse(applyButton.interactable, "A valid preview must not enable a commit without the coordinator.");
                StringAssert.Contains("Eligibility preview only", eligibilityText.text);

                panel.ApplySelection();

                Assert.AreEqual(0, state.impactPlayersUsed);
                CollectionAssert.Contains(state.playingXIPlayerIds, xi[0].playerId);
                CollectionAssert.DoesNotContain(state.playingXIPlayerIds, incoming.playerId);
                Assert.IsTrue(eligibilityText.text.Contains("coordinator is not connected"));
                Assert.IsFalse(applyButton.interactable);
                Assert.IsTrue(statusText.text.Contains("match coordinator is connected"));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }


        [Test]
        public void SelectionPanelShowsCoordinatorRejectionWithoutMutatingLineup()
        {
            var root = new GameObject("ImpactPlayerCoordinatorRejectionTest");
            try
            {
                List<PlayerRecord> xi = CreateXI("home", PlayerRole.Batter);
                PlayerRecord incoming = new PlayerRecord
                {
                    playerId = "home-impact-rejected",
                    displayName = "Rejected Impact Batter",
                    countryCode = "IND",
                    role = PlayerRole.Batter
                };
                var roster = new List<PlayerRecord>(xi) { incoming };
                ImpactPlayerTeamState state = CreateTeamState("HOME", true, xi, incoming.playerId);

                var incomingDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "RejectedIncoming");
                var replacedDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "RejectedOutgoing");
                var applyButton = CreateUiControl<UnityEngine.UI.Button>(root, "RejectedApply");
                var eligibilityText = CreateUiControl<UnityEngine.UI.Text>(root, "RejectedEligibility");
                var statusText = CreateUiControl<UnityEngine.UI.Text>(root, "RejectedStatus");
                var panel = root.AddComponent<ImpactPlayerSelectionPanel>();
                SetField(panel, "incomingPlayerDropdown", incomingDropdown);
                SetField(panel, "replacedPlayerDropdown", replacedDropdown);
                SetField(panel, "applyButton", applyButton);
                SetField(panel, "eligibilityText", eligibilityText);
                SetField(panel, "statusText", statusText);
                panel.MatchFlowCommitter = (ImpactPlayerRuleset activeRules, ImpactPlayerTeamState activeState,
                    ImpactPlayerRequest request, out ImpactPlayerDecision decision) =>
                {
                    decision = new ImpactPlayerDecision
                    {
                        isAllowed = false,
                        reason = "Coordinator rejected stale match state."
                    };
                    return false;
                };

                panel.Configure(new ImpactPlayerRuleset(), state, roster,
                    ImpactSubstitutionWindow.StartOfInnings, 1, 0, 20);
                incomingDropdown.value = 1;
                replacedDropdown.value = 1;
                panel.RefreshEligibility();
                Assert.IsTrue(applyButton.interactable);

                panel.ApplySelection();

                Assert.AreEqual(0, state.impactPlayersUsed);
                CollectionAssert.Contains(state.playingXIPlayerIds, xi[0].playerId);
                CollectionAssert.DoesNotContain(state.playingXIPlayerIds, incoming.playerId);
                StringAssert.Contains("Coordinator rejected stale match state", eligibilityText.text);
                StringAssert.Contains("selection was rejected", statusText.text);
                StringAssert.Contains("Coordinator rejected stale match state", statusText.text);
                Assert.IsFalse(applyButton.interactable);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SelectionPanelUsesFallbackWhenCoordinatorRejectionReasonIsEmpty()
        {
            var root = new GameObject("ImpactPlayerEmptyCoordinatorRejectionTest");
            try
            {
                List<PlayerRecord> xi = CreateXI("home", PlayerRole.Batter);
                PlayerRecord incoming = new PlayerRecord
                {
                    playerId = "home-impact-empty-reason",
                    displayName = "Empty Reason Impact Batter",
                    countryCode = "IND",
                    role = PlayerRole.Batter
                };
                var roster = new List<PlayerRecord>(xi) { incoming };
                ImpactPlayerTeamState state = CreateTeamState("HOME", true, xi, incoming.playerId);

                var incomingDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "EmptyReasonIncoming");
                var replacedDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "EmptyReasonOutgoing");
                var applyButton = CreateUiControl<UnityEngine.UI.Button>(root, "EmptyReasonApply");
                var eligibilityText = CreateUiControl<UnityEngine.UI.Text>(root, "EmptyReasonEligibility");
                var statusText = CreateUiControl<UnityEngine.UI.Text>(root, "EmptyReasonStatus");
                var panel = root.AddComponent<ImpactPlayerSelectionPanel>();
                SetField(panel, "incomingPlayerDropdown", incomingDropdown);
                SetField(panel, "replacedPlayerDropdown", replacedDropdown);
                SetField(panel, "applyButton", applyButton);
                SetField(panel, "eligibilityText", eligibilityText);
                SetField(panel, "statusText", statusText);
                panel.MatchFlowCommitter = (ImpactPlayerRuleset activeRules, ImpactPlayerTeamState activeState,
                    ImpactPlayerRequest request, out ImpactPlayerDecision decision) =>
                {
                    decision = new ImpactPlayerDecision { isAllowed = false, reason = "  " };
                    return false;
                };

                panel.Configure(new ImpactPlayerRuleset(), state, roster,
                    ImpactSubstitutionWindow.StartOfInnings, 1, 0, 20);
                incomingDropdown.value = 1;
                replacedDropdown.value = 1;
                panel.RefreshEligibility();
                Assert.IsTrue(applyButton.interactable);

                panel.ApplySelection();

                const string fallback = "Substitution was rejected by the match coordinator.";
                StringAssert.Contains(fallback, eligibilityText.text);
                StringAssert.Contains(fallback, statusText.text);
                Assert.IsFalse(applyButton.interactable);
                Assert.AreEqual(0, state.impactPlayersUsed);
                CollectionAssert.Contains(state.playingXIPlayerIds, xi[0].playerId);
                CollectionAssert.DoesNotContain(state.playingXIPlayerIds, incoming.playerId);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void SelectionPanelHandlesCoordinatorExceptionWithoutReportingSubstitutionSuccess()
        {
            var root = new GameObject("ImpactPlayerCoordinatorExceptionTest");
            try
            {
                List<PlayerRecord> xi = CreateXI("home", PlayerRole.Batter);
                PlayerRecord incoming = new PlayerRecord
                {
                    playerId = "home-impact-exception",
                    displayName = "Exception Impact Batter",
                    countryCode = "IND",
                    role = PlayerRole.Batter
                };
                var roster = new List<PlayerRecord>(xi) { incoming };
                ImpactPlayerTeamState state = CreateTeamState("HOME", true, xi, incoming.playerId);

                var incomingDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "ExceptionIncoming");
                var replacedDropdown = CreateUiControl<UnityEngine.UI.Dropdown>(root, "ExceptionOutgoing");
                var applyButton = CreateUiControl<UnityEngine.UI.Button>(root, "ExceptionApply");
                var eligibilityText = CreateUiControl<UnityEngine.UI.Text>(root, "ExceptionEligibility");
                var statusText = CreateUiControl<UnityEngine.UI.Text>(root, "ExceptionStatus");
                var panel = root.AddComponent<ImpactPlayerSelectionPanel>();
                SetField(panel, "incomingPlayerDropdown", incomingDropdown);
                SetField(panel, "replacedPlayerDropdown", replacedDropdown);
                SetField(panel, "applyButton", applyButton);
                SetField(panel, "eligibilityText", eligibilityText);
                SetField(panel, "statusText", statusText);
                panel.MatchFlowCommitter = (ImpactPlayerRuleset activeRules, ImpactPlayerTeamState activeState,
                    ImpactPlayerRequest request, out ImpactPlayerDecision decision) =>
                {
                    decision = null;
                    throw new System.InvalidOperationException("Simulated coordinator failure.");
                };

                int appliedEvents = 0;
                panel.SubstitutionApplied += (player, replacedId, decision) => appliedEvents++;
                panel.Configure(new ImpactPlayerRuleset(), state, roster,
                    ImpactSubstitutionWindow.StartOfInnings, 1, 0, 20);
                incomingDropdown.value = 1;
                replacedDropdown.value = 1;
                panel.RefreshEligibility();
                Assert.IsTrue(applyButton.interactable);

                panel.ApplySelection();

                StringAssert.Contains("unexpected error", eligibilityText.text);
                StringAssert.Contains("could not be completed", statusText.text);
                Assert.IsFalse(applyButton.interactable);
                Assert.AreEqual(0, appliedEvents, "An exception must not raise the successful-substitution event.");
                Assert.AreEqual(0, state.impactPlayersUsed);
                CollectionAssert.Contains(state.playingXIPlayerIds, xi[0].playerId);
                CollectionAssert.DoesNotContain(state.playingXIPlayerIds, incoming.playerId);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static T CreateUiControl<T>(GameObject parent, string name) where T : Component
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent.transform, false);
            return child.AddComponent<T>();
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