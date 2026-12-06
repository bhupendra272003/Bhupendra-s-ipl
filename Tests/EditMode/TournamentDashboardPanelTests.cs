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
            return TournamentService.CreateDoubleRoundRobin("panel-test", 2026, 20,
                new List<string> { "CSK", "DC", "GT", "KKR", "LSG", "MI", "PBKS", "RR", "RCB", "SRH" });
        }

        [Test]
        public void PlayoffButtonUnlocksOnlyAfterAllLeagueFixturesAreResolved()
        {
            var root = new GameObject("TournamentDashboardPanelTest");
            try
            {
                var button = root.AddComponent<Button>();
                var panel = root.AddComponent<TournamentDashboardPanel>();
                SetField(panel, "generatePlayoffsButton", button);
                var tournament = CreateTournament();
                panel.Bind(tournament);
                Assert.IsFalse(button.interactable);

                foreach (TournamentFixture fixture in tournament.Fixtures)
                    panel.RecordNoResult(fixture.fixtureId);

                Assert.IsTrue(button.interactable);
                bool snapshotRaised = false;
                panel.TournamentChanged += snapshot => snapshotRaised = snapshot.playoffsGenerated;
                panel.GeneratePlayoffs();

                Assert.IsTrue(snapshotRaised);
                Assert.IsTrue(tournament.ExportSnapshot().playoffsGenerated);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void RecordingLeagueResultEmitsUpdatedSnapshot()
        {
            var root = new GameObject("TournamentDashboardPanelTest");
            try
            {
                var panel = root.AddComponent<TournamentDashboardPanel>();
                var tournament = CreateTournament();
                panel.Bind(tournament);
                TournamentSnapshot received = null;
                panel.TournamentChanged += snapshot => received = snapshot;
                TournamentFixture fixture = tournament.Fixtures[0];
                panel.RecordNoResult(fixture.fixtureId);
                Assert.IsNotNull(received);
                Assert.AreEqual(TournamentFixtureStatus.NoResult, received.fixtures[0].status);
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