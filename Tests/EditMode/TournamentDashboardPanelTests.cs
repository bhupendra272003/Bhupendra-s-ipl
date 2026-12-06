using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using IPLLegends.Presentation;
using IPLLegends.Tournament;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Tests
{
    public sealed class TournamentDashboardPanelTests
    {
        private static TournamentService CreateTournament()
        {
            return TournamentService.CreateDoubleRoundRobin("dashboard-test", 2026, 20,
                new List<string> { "CSK", "DC", "GT", "KKR", "LSG", "MI", "PBKS", "RR", "RCB", "SRH" });
        }

        [Test]
        public void ConfigureRendersPointsTableFixturesAndPendingChampion()
        {
            var root = new GameObject("TournamentDashboardTest");
            try
            {
                var table = root.AddComponent<Text>();
                var fixtureList = root.AddComponent<Text>();
                var selected = root.AddComponent<Text>();
                var playoffs = root.AddComponent<Text>();
                var champion = root.AddComponent<Text>();
                var filter = root.AddComponent<Dropdown>();
                var fixture = root.AddComponent<Dropdown>();
                var refresh = root.AddComponent<Button>();
                var panel = root.AddComponent<TournamentDashboardPanel>();
                SetField(panel, "pointsTableText", table);
                SetField(panel, "fixtureListText", fixtureList);
                SetField(panel, "selectedFixtureText", selected);
                SetField(panel, "playoffBracketText", playoffs);
                SetField(panel, "championText", champion);
                SetField(panel, "fixtureFilterDropdown", filter);
                SetField(panel, "fixtureDropdown", fixture);
                SetField(panel, "refreshButton", refresh);

                panel.Configure(CreateTournament());

                StringAssert.Contains("POS  TEAM", table.text);
                StringAssert.Contains("CSK", table.text);
                StringAssert.Contains("L1-R1", fixtureList.text);
                StringAssert.Contains("Champion: To be decided", champion.text);
                StringAssert.Contains("Playoffs unlock", playoffs.text);
                Assert.AreEqual(91, fixture.options.Count);
                Assert.IsTrue(fixture.interactable);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void SelectingFixtureEmitsDefensiveFixtureSnapshot()
        {
            var root = new GameObject("TournamentDashboardTest");
            try
            {
                var fixtureDropdown = root.AddComponent<Dropdown>();
                var panel = root.AddComponent<TournamentDashboardPanel>();
                SetField(panel, "fixtureDropdown", fixtureDropdown);
                var tournament = CreateTournament();
                panel.Configure(tournament);

                string selectedId = null;
                panel.FixtureSelected += selected => selectedId = selected.fixtureId;
                fixtureDropdown.value = 1;

                Assert.AreEqual(tournament.Fixtures[1].fixtureId, selectedId);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void CompletedFilterShowsEmptyStateBeforeAnyResults()
        {
            var root = new GameObject("TournamentDashboardTest");
            try
            {
                var fixtureList = root.AddComponent<Text>();
                var selected = root.AddComponent<Text>();
                var filter = root.AddComponent<Dropdown>();
                var fixture = root.AddComponent<Dropdown>();
                var panel = root.AddComponent<TournamentDashboardPanel>();
                SetField(panel, "fixtureListText", fixtureList);
                SetField(panel, "selectedFixtureText", selected);
                SetField(panel, "fixtureFilterDropdown", filter);
                SetField(panel, "fixtureDropdown", fixture);
                panel.Configure(CreateTournament());

                panel.SetFilter(2);

                Assert.AreEqual(0, fixtureList.text.Length);
                StringAssert.Contains("No fixtures match", selected.text);
                Assert.IsFalse(fixture.interactable);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Expected serialized field: " + name);
            field.SetValue(target, value);
        }
    }
}