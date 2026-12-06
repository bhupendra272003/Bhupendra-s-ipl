using System.Reflection;
using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Presentation;
using IPLLegends.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Tests
{
    public sealed class PlayerAwardsPanelTests
    {
        [Test]
        public void SeasonAwardsRenderOrangePurpleMvpTournamentAndEmergingPlayer()
        {
            var root = new GameObject("PlayerAwardsPanelTest");
            try
            {
                var potm = root.AddComponent<Text>();
                var pot = root.AddComponent<Text>();
                var mvp = root.AddComponent<Text>();
                var orange = root.AddComponent<Text>();
                var purple = root.AddComponent<Text>();
                var emerging = root.AddComponent<Text>();
                var panel = root.AddComponent<PlayerAwardsPanel>();
                SetField(panel, "playerOfTheMatchText", potm);
                SetField(panel, "playerOfTheTournamentText", pot);
                SetField(panel, "mvpText", mvp);
                SetField(panel, "orangeCapText", orange);
                SetField(panel, "purpleCapText", purple);
                SetField(panel, "emergingPlayerText", emerging);

                var ledger = new PlayerPerformanceLedger();
                ledger.BeginMatch("award-match-01");
                ledger.RegisterPlayerDisplayName("orange", "CSK", "Orange batter");
                ledger.RegisterPlayerDisplayName("bowler", "DC", "Pace bowler");
                ledger.RegisterDelivery(new DeliveryOutcome
                {
                    strikerId = "orange", bowlerId = "bowler", batterRuns = 4
                }, "CSK", "DC");
                ledger.RegisterDelivery(new DeliveryOutcome
                {
                    strikerId = "orange", bowlerId = "bowler", batterRuns = 6
                }, "CSK", "DC");
                ledger.RegisterDelivery(new DeliveryOutcome
                {
                    strikerId = "orange", bowlerId = "bowler", batterRuns = 1
                }, "CSK", "DC");
                ledger.RegisterDelivery(new DeliveryOutcome
                {
                    strikerId = "orange", bowlerId = "bowler", isWicket = true,
                    wicketKind = WicketKind.Bowled, dismissedPlayerId = "dismissed"
                }, "CSK", "DC");
                ledger.EndInnings("orange", "non-striker");

                panel.PresentPlayerOfTheMatch(ledger, "award-match-01");
                panel.PresentSeasonAwards(ledger, id => id == "orange");

                StringAssert.Contains("Orange batter", orange.text);
                StringAssert.Contains("Pace bowler", purple.text);
                StringAssert.Contains("Player of the Tournament", pot.text);
                StringAssert.Contains("Orange batter", emerging.text);
                Assert.IsNotEmpty(mvp.text);
                StringAssert.Contains("Player of the Match", potm.text);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void EmergingPlayerPanelRequiresSeasonEligibilityRule()
        {
            var root = new GameObject("PlayerAwardsPanelTest");
            try
            {
                var emerging = root.AddComponent<Text>();
                var panel = root.AddComponent<PlayerAwardsPanel>();
                SetField(panel, "emergingPlayerText", emerging);
                panel.PresentEmergingPlayer(new PlayerPerformanceLedger(), null);
                StringAssert.Contains("eligibility rule not configured", emerging.text);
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