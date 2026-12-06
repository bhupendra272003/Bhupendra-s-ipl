using System.Reflection;
using NUnit.Framework;
using IPLLegends.Presentation;
using IPLLegends.Rules;
using IPLLegends.Tournament;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Tests
{
    public sealed class TournamentHubPanelTests
    {
        [Test]
        public void ConfigureRendersPointsTableAndFixtureSelectionRaisesEvent()
        {
            var root = new GameObject("TournamentHubPanelTest");
            try
            {
                var dropdown = root.AddComponent<Dropdown>();
                var pointsRow = root.AddComponent<Text>();
                var details = root.AddComponent<Text>();
                var status = root.AddComponent<Text>();
                var champion = root.AddComponent<Text>();
                var playoffsButton = root.AddComponent<Button>();
                var panel = root.AddComponent<TournamentHubPanel>();
                SetField(panel, "fixturesDropdown", dropdown);
                SetField(panel, "pointsTableRows", new[] { pointsRow });
                SetField(panel, "fixtureDetailsText", details);
                SetField(panel, "tournamentStatusText", status);
                SetField(panel, "championText", champion);
                SetField(panel, "generatePlayoffsButton", playoffsButton);

                var teams = new System.Collections.Generic.List<string>
                    { "CSK", "DC", "GT", "KKR", "LSG", "MI", "PBKS", "RR", "RCB", "SRH" };
                var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, teams);
                panel.Configure(tournament);

                StringAssert.Contains("CSK", pointsRow.text);
                Assert.AreEqual(91, dropdown.options.Count);
                Assert.IsFalse(playoffsButton.interactable);

                string selectedFixture = null;
                panel.FixtureSelected += id => selectedFixture = id;
                dropdown.onValueChanged.Invoke(1);
                Assert.IsNotNull(selectedFixture);
                Assert.IsNotEmpty(selectedFixture);
                StringAssert.Contains("vs", details.text);
                Assert.AreEqual("Champion: To be decided", champion.text);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void UnconfiguredTournamentHubKeepsPlayoffActionDisabled()
        {
            var root = new GameObject("TournamentHubPanelTest");
            try
            {
                var button = root.AddComponent<Button>();
                var panel = root.AddComponent<TournamentHubPanel>();
                SetField(panel, "generatePlayoffsButton", button);
                panel.Refresh();
                Assert.IsFalse(button.interactable);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void EmptyTournamentSnapshotCannotExposePlayoffGeneration()
        {
            var root = new GameObject("TournamentHubPanelTest");
            try
            {
                var button = root.AddComponent<Button>();
                var panel = root.AddComponent<TournamentHubPanel>();
                SetField(panel, "generatePlayoffsButton", button);
                panel.Configure(TournamentService.FromSnapshot(null));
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