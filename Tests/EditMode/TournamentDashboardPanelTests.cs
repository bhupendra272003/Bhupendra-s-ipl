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
        public void BindRendersNinetyFixturesAndPointsTable()
        {
            var root = new GameObject("TournamentDashboardTest");
            try
            {
                var title = root.AddComponent<Text>();
                var table = root.AddComponent<Text>();
                var fixtureList = root.AddComponent<Text>();
                var playoffs = root.AddComponent<Text>();
                var champion = root.AddComponent<Text>();
                var status = root.AddComponent<Text>();
                var selected = root.AddComponent<Text>();
                var dropdown = root.AddComponent<Dropdown>();
                var button = root.AddComponent<Button>();
                var panel = root.AddComponent<TournamentDashboardPanel>();
                SetField(panel, "seasonTitleText", title);
                SetField(panel, "pointsTableText", table);
                SetField(panel, "fixtureListText", fixtureList);
                SetField(panel, "playoffBracketText", playoffs);
                SetField(panel, "championText", champion);
                SetField(panel, "statusText", status);
                SetField(panel, "selectedFixtureText", selected);
                SetField(panel, "fixtureDropdown", dropdown);
                SetField(panel, "generatePlayoffsButton", button);

                panel.Bind(CreateTournament());

                StringAssert.Contains("2026", title.text);
                StringAssert.Contains("TEAM", table.text);
                StringAssert.Contains("L1-R1", fixtureList.text);
                StringAssert.Contains("Champion: to be decided", champion.text);
                Assert.AreEqual(91, dropdown.options.Count);
                Assert.IsTrue(dropdown.interactable);
                Assert.IsFalse(button.interactable);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void FixtureSelectionEmitsDefensiveFixtureSnapshot()
        {
            var root = new GameObject("TournamentDashboardTest");
            try
            {
                var selected = root.AddComponent<Text>();
                var dropdown = root.AddComponent<Dropdown>();
                var panel = root.AddComponent<TournamentDashboardPanel>();
                SetField(panel, "selectedFixtureText", selected);
                SetField(panel, "fixtureDropdown", dropdown);
                var tournament = CreateTournament();
                panel.Bind(tournament);

                string selectedId = null;
                panel.FixtureSelected += fixture => selectedId = fixture.fixtureId;
                dropdown.value = 1;

                Assert.AreEqual(tournament.Fixtures[0].fixtureId, selectedId);
                StringAssert.Contains("Stage:", selected.text);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void EmptyTournamentDoesNotEnablePlayoffGeneration()
        {
            var root = new GameObject("TournamentDashboardTest");
            try
            {
                var button = root.AddComponent<Button>();
                var panel = root.AddComponent<TournamentDashboardPanel>();
                SetField(panel, "generatePlayoffsButton", button);
                panel.Bind(TournamentService.FromSnapshot(new TournamentSnapshot()));
                Assert.IsFalse(button.interactable);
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