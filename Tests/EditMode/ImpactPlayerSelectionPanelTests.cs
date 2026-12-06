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
                panel.ApplySelection();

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
        public void MatchPreflightCanRejectWithoutMutatingTeamState()
        {
            var root = new GameObject("ImpactPlayerSelectionPanelPreflightTest");
            try
            {
                var incomingDropdown = root.AddComponent<Dropdown>();
                var replacedDropdown = root.AddComponent<Dropdown>();
                var applyButton = root.AddComponent<Button>();
                var panel = root.AddComponent<ImpactPlayerSelectionPanel>();
                SetField(panel, "incomingPlayerDropdown", incomingDropdown);
                SetField(panel, "replacedPlayerDropdown", replacedDropdown);
                SetField(panel, "applyButton", applyButton);

                var incoming = new PlayerRecord { playerId = "impact-02", displayName = "Impact Player", countryCode = "IND" };
                var outgoing = new PlayerRecord { playerId = "starter-02", displayName = "Starter", countryCode = "IND" };
                var state = new ImpactPlayerTeamState { teamId = "MI", isBattingTeam = false };
                state.playingXIPlayerIds.Add(outgoing.playerId);
                state.nominatedSubstituteIds.Add(incoming.playerId);
                panel.Configure(new ImpactPlayerRuleset(), state, new[] { incoming, outgoing },
                    ImpactSubstitutionWindow.StartOfInnings, 1, 0, 20);
                incomingDropdown.value = 1;
                replacedDropdown.value = 1;
                panel.SubstitutionPreflight += (player, replacedId, decision) => false;

                panel.ApplySelection();

                CollectionAssert.Contains(state.playingXIPlayerIds, outgoing.playerId);
                CollectionAssert.DoesNotContain(state.playingXIPlayerIds, incoming.playerId);
                Assert.AreEqual(0, state.impactPlayersUsed);
            }
            finally { Object.DestroyImmediate(root); }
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

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Expected serialized field: " + fieldName);
            field.SetValue(target, value);
        }
    }
}