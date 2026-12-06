using System.Reflection;
using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Presentation;
using IPLLegends.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Tests
{
    public sealed class PlayerLeaderboardPanelTests
    {
        [Test]
        public void ConfigureUsesSharedSeasonLedgerWithoutRequiringSceneLocalMatchFlow()
        {
            var root = new GameObject("PlayerLeaderboardPanelTest");
            try
            {
                var category = root.AddComponent<Dropdown>();
                var team = root.AddComponent<Dropdown>();
                var output = root.AddComponent<Text>();
                var panel = root.AddComponent<PlayerLeaderboardPanel>();
                SetField(panel, "categoryDropdown", category);
                SetField(panel, "teamDropdown", team);
                SetField(panel, "leaderboardText", output);

                var ledger = new PlayerPerformanceLedger();
                ledger.BeginMatch("season-match-01");
                ledger.RegisterPlayerDisplayName("top-batter", "CSK", "Season Top Batter");
                ledger.RegisterDelivery(new DeliveryOutcome
                {
                    strikerId = "top-batter", bowlerId = "opposition-bowler", batterRuns = 4
                }, "CSK", "DC");
                ledger.EndInnings("top-batter", "non-striker");

                panel.Configure(ledger, new List<string> { "CSK", "DC", "CSK", "" });
                panel.Refresh();

                StringAssert.Contains("Season leaderboard", output.text);
                StringAssert.Contains("Season Top Batter", output.text);
                StringAssert.Contains("4 runs", output.text);
                Assert.AreEqual(3, team.options.Count);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void MissingLedgerShowsClearSetupMessage()
        {
            var root = new GameObject("PlayerLeaderboardPanelTest");
            try
            {
                var output = root.AddComponent<Text>();
                var panel = root.AddComponent<PlayerLeaderboardPanel>();
                SetField(panel, "leaderboardText", output);
                panel.Refresh();
                StringAssert.Contains("ledger is not assigned", output.text);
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