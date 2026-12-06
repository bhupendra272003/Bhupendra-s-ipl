using System.Reflection;
using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Presentation;
using IPLLegends.Rules;
using UnityEngine;

namespace IPLLegends.Tests
{
    public sealed class ImpactPlayerMatchBridgeTests
    {
        [Test]
        public void ActiveUnusedBatterReplacementUpdatesIdentityAndRemovesOldNotOutCredit()
        {
            var root = new GameObject("MatchFlowCoordinatorTest");
            try
            {
                var coordinator = root.AddComponent<MatchFlowCoordinator>();
                var incoming = new PlayerRecord { playerId = "impact-batter", displayName = "Impact Batter", countryCode = "IND" };
                var decision = new ImpactPlayerDecision { isAllowed = true, canBatInCurrentInnings = true };
                bool identityEvent = false;
                coordinator.PlayerIdentityReplaced += (player, outgoing) =>
                    identityEvent = player.playerId == incoming.playerId && outgoing == "batter_01";

                Assert.IsTrue(coordinator.CanApplyImpactPlayerReplacement(incoming, "batter_01", decision));
                Assert.IsTrue(coordinator.ApplyImpactPlayerReplacement(incoming, "batter_01", decision));
                Assert.IsTrue(identityEvent);

                coordinator.Performance.EndInnings("impact-batter", "batter_02");
                var oldHistory = coordinator.Performance.GetPlayerMatchHistory("batter_01");
                var newHistory = coordinator.Performance.GetPlayerMatchHistory("impact-batter");
                Assert.AreEqual(1, oldHistory.Count);
                Assert.AreEqual(0, oldHistory[0].battingInnings);
                Assert.AreEqual(0, oldHistory[0].notOuts);
                Assert.AreEqual(1, newHistory[0].battingInnings);
                Assert.AreEqual(1, newHistory[0].notOuts);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ActiveBowlerCannotBeReplacedMidOver()
        {
            var root = new GameObject("MatchFlowCoordinatorTest");
            try
            {
                var coordinator = root.AddComponent<MatchFlowCoordinator>();
                var incoming = new PlayerRecord { playerId = "impact-bowler", displayName = "Impact Bowler", countryCode = "IND" };
                var decision = new ImpactPlayerDecision { isAllowed = true, canBowlInCurrentInnings = true };
                var scoringField = typeof(MatchFlowCoordinator).GetField("scoring", BindingFlags.Instance | BindingFlags.NonPublic);
                var scoring = (InningsScoringEngine)scoringField.GetValue(coordinator);
                scoring.RegisterDelivery(new DeliveryOutcome { strikerId = "batter_01", bowlerId = "bowler_01" });
                Assert.IsFalse(coordinator.CanApplyImpactPlayerReplacement(incoming, "bowler_01", decision));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ActiveBowlerCanBeReplacedAtOverBoundary()
        {
            var root = new GameObject("MatchFlowCoordinatorTest");
            try
            {
                var coordinator = root.AddComponent<MatchFlowCoordinator>();
                var incoming = new PlayerRecord { playerId = "impact-bowler", displayName = "Impact Bowler", countryCode = "IND" };
                var decision = new ImpactPlayerDecision { isAllowed = true, canBowlInCurrentInnings = true };
                var scoringField = typeof(MatchFlowCoordinator).GetField("scoring", BindingFlags.Instance | BindingFlags.NonPublic);
                var scoring = (InningsScoringEngine)scoringField.GetValue(coordinator);
                for (int i = 0; i < 6; i++)
                    scoring.RegisterDelivery(new DeliveryOutcome { strikerId = "batter_01", bowlerId = "bowler_01" });
                Assert.IsTrue(coordinator.CanApplyImpactPlayerReplacement(incoming, "bowler_01", decision));
                Assert.IsTrue(coordinator.ApplyImpactPlayerReplacement(incoming, "bowler_01", decision));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}