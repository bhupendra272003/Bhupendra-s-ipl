using System.Reflection;
using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Presentation;
using IPLLegends.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Tests
{
    public sealed class ImpactPlayerSelectionPanelTests
    {
        [Test]
        public void ApplySelectionUpdatesTeamStateAndEmitsLineupEvent()
        {
            var root = new GameObject("ImpactPlayerSelectionPanelTest");
            try
            {
                var incomingDropdown = root.AddComponent<Dropdown>();
                var replacedDropdown = root.AddComponent<Dropdown>();
                var applyButton = root.AddComponent<Button>();
                var eligibilityText = root.AddComponent<Text>();
                var statusText = root.AddComponent<Text>();
                var panel = root.AddComponent<ImpactPlayerSelectionPanel>();

                SetField(panel, "incomingPlayerDropdown", incomingDropdown);
                SetField(panel, "replacedPlayerDropdown", replacedDropdown);
                SetField(panel, "applyButton", applyButton);
                SetField(panel, "eligibilityText", eligibilityText);
                SetField(panel, "statusText", statusText);

                var incoming = new PlayerRecord { playerId = "impact-01", displayName = "Impact Player", countryCode = "IND" };
                var outgoing = new PlayerRecord { playerId = "starter-01", displayName = "Starter", countryCode = "IND" };
                var state = new ImpactPlayerTeamState { teamId = "CSK", isBattingTeam = false };
                state.playingXIPlayerIds.Add(outgoing.playerId);
                state.nominatedSubstituteIds.Add(incoming.playerId);

                panel.Configure(new ImpactPlayerRuleset(), state, new[] { incoming, outgoing },
                    ImpactSubstitutionWindow.StartOfInnings, 1, 0, 20);
                incomingDropdown.value = 1;
                replacedDropdown.value = 1;
                panel.RefreshEligibility();

                bool eventRaised = false;
                string eventReplacedId = null;
                panel.SubstitutionApplied += (player, replacedId, decision) =>
                {
                    eventRaised = player.playerId == incoming.playerId && decision.isAllowed;
                    eventReplacedId = replacedId;
                };

                Assert.IsTrue(applyButton.interactable);
                applyButton.onClick.Invoke();

                Assert.IsTrue(eventRaised);
                Assert.AreEqual(outgoing.playerId, eventReplacedId);
                CollectionAssert.Contains(state.playingXIPlayerIds, incoming.playerId);
                CollectionAssert.DoesNotContain(state.playingXIPlayerIds, outgoing.playerId);
                CollectionAssert.Contains(state.replacedPlayerIds, outgoing.playerId);
                Assert.IsFalse(applyButton.interactable);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void UnconfiguredPanelDoesNotEnableApplyButton()
        {
            var root = new GameObject("ImpactPlayerSelectionPanelTest");
            try
            {
                var button = root.AddComponent<Button>();
                var panel = root.AddComponent<ImpactPlayerSelectionPanel>();
                SetField(panel, "applyButton", button);
                panel.RefreshEligibility();
                Assert.IsFalse(button.interactable);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void WicketSubstitutionIsRejectedBeforeAnOverHasStarted()
        {
            var rules = new ImpactPlayerRuleset();
            var state = new ImpactPlayerTeamState { teamId = "CSK", isBattingTeam = false };
            state.playingXIPlayerIds.Add("starter");
            state.nominatedSubstituteIds.Add("impact");
            var request = new ImpactPlayerRequest
            {
                incomingPlayer = new PlayerRecord { playerId = "impact", displayName = "Impact", countryCode = "IND" },
                replacedPlayerId = "starter", window = ImpactSubstitutionWindow.FallOfWicket,
                inningsNumber = 1, currentOverNumber = 0, oversPerSide = 20
            };
            var decision = ImpactPlayerSubstitutionService.Validate(rules, state, request);
            Assert.IsFalse(decision.isAllowed);
            StringAssert.Contains("over in progress", decision.reason);
        }

        [Test]
        public void WicketSubstitutionIsAllowedWithinFourteenthOverButNotAfterDeadline()
        {
            var rules = new ImpactPlayerRuleset();
            var state = new ImpactPlayerTeamState { teamId = "CSK", isBattingTeam = false };
            state.playingXIPlayerIds.Add("starter");
            state.nominatedSubstituteIds.Add("impact");
            var request = new ImpactPlayerRequest
            {
                incomingPlayer = new PlayerRecord { playerId = "impact", displayName = "Impact", countryCode = "IND" },
                replacedPlayerId = "starter", window = ImpactSubstitutionWindow.FallOfWicket,
                inningsNumber = 1, currentOverNumber = 14, oversPerSide = 20
            };
            Assert.IsTrue(ImpactPlayerSubstitutionService.Validate(rules, state, request).isAllowed);
            request.currentOverNumber = 15;
            Assert.IsFalse(ImpactPlayerSubstitutionService.Validate(rules, state, request).isAllowed);
        }

        [Test]
        public void EndOfOverSubstitutionClosesAtTheEntryDeadline()
        {
            var rules = new ImpactPlayerRuleset();
            var state = new ImpactPlayerTeamState { teamId = "CSK", isBattingTeam = false };
            state.playingXIPlayerIds.Add("starter");
            state.nominatedSubstituteIds.Add("impact");
            var request = new ImpactPlayerRequest
            {
                incomingPlayer = new PlayerRecord { playerId = "impact", displayName = "Impact", countryCode = "IND" },
                replacedPlayerId = "starter", window = ImpactSubstitutionWindow.EndOfOver,
                inningsNumber = 1, currentOverNumber = 14, oversPerSide = 20
            };
            Assert.IsFalse(ImpactPlayerSubstitutionService.Validate(rules, state, request).isAllowed);
        }

        [Test]
        public void MatchBridgeForwardsApprovedSubstitutionToUnityAndTypedEvents()
        {
            var root = new GameObject("ImpactPlayerBridgeTest");
            try
            {
                var incomingDropdown = root.AddComponent<Dropdown>();
                var replacedDropdown = root.AddComponent<Dropdown>();
                var applyButton = root.AddComponent<Button>();
                var eligibilityText = root.AddComponent<Text>();
                var statusText = root.AddComponent<Text>();
                var panel = root.AddComponent<ImpactPlayerSelectionPanel>();
                SetField(panel, "incomingPlayerDropdown", incomingDropdown);
                SetField(panel, "replacedPlayerDropdown", replacedDropdown);
                SetField(panel, "applyButton", applyButton);
                SetField(panel, "eligibilityText", eligibilityText);
                SetField(panel, "statusText", statusText);

                var incoming = new PlayerRecord { playerId = "impact-bridge", displayName = "Impact", countryCode = "IND" };
                var outgoing = new PlayerRecord { playerId = "starter-bridge", displayName = "Starter", countryCode = "IND" };
                var state = new ImpactPlayerTeamState { teamId = "CSK", isBattingTeam = false };
                state.playingXIPlayerIds.Add(outgoing.playerId);
                state.nominatedSubstituteIds.Add(incoming.playerId);
                panel.Configure(new ImpactPlayerRuleset(), state, new[] { incoming, outgoing },
                    ImpactSubstitutionWindow.StartOfInnings, 1, 0, 20);

                var bridge = root.AddComponent<ImpactPlayerMatchBridge>();
                var unityEvent = new ImpactPlayerLineupUnityEvent();
                string unityIncoming = null, unityOutgoing = null;
                unityEvent.AddListener((incomingId, outgoingId) => { unityIncoming = incomingId; unityOutgoing = outgoingId; });
                SetField(bridge, "onLineupReplacementRequested", unityEvent);
                bridge.SetSelectionPanel(panel);
                bool typedRaised = false;
                bridge.LineupReplacementRequested += (player, outgoingId, decision) =>
                    typedRaised = player.playerId == incoming.playerId && outgoingId == outgoing.playerId && decision.isAllowed;

                incomingDropdown.value = 1;
                replacedDropdown.value = 1;
                applyButton.onClick.Invoke();

                Assert.IsTrue(typedRaised);
                Assert.AreEqual(incoming.playerId, unityIncoming);
                Assert.AreEqual(outgoing.playerId, unityOutgoing);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Expected serialized field: " + fieldName);
            field.SetValue(target, value);
        }
    }
}