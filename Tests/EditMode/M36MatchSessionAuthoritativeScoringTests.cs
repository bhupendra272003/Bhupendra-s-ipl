using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class M36MatchSessionAuthoritativeScoringTests
    {
        [Test]
        public void SessionExposesTheSameCommittedBatterAndBowlerFiguresAsItsScoringEngine()
        {
            var session = new MatchSessionCoordinator("m36-figures", "HOME", "AWAY", "HOME", 5, 10);
            session.Start();

            InningsSnapshot snapshot = session.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "batter-1",
                bowlerId = "bowler-1",
                batterRuns = 3
            }, "batter-2", "delivery-001");

            Assert.AreEqual(3, snapshot.runs);
            Assert.AreEqual(1, snapshot.legalBalls);
            Assert.AreEqual(3, session.GetBatterRuns("batter-1"));
            Assert.AreEqual(1, session.GetBatterBalls("batter-1"));
            Assert.AreEqual(1, session.GetBowlerLegalBalls("bowler-1"));
            Assert.AreEqual(3, session.GetBowlerConcededRuns("bowler-1"));
            Assert.AreEqual(0, session.GetBowlerWickets("bowler-1"));
            Assert.AreEqual(3, session.Performance.Players[0].runs);
        }

        [Test]
        public void SecondInningsReplacesCurrentFiguresButPreservesMatchPerformanceHistory()
        {
            var session = new MatchSessionCoordinator("m36-two-innings", "HOME", "AWAY", "HOME", 5, 1);
            session.Start();
            session.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "home-batter",
                bowlerId = "away-bowler",
                batterRuns = 2,
                isWicket = true,
                wicketKind = WicketKind.Bowled,
                dismissedPlayerId = "home-batter"
            }, "home-non-striker");
            session.CloseInnings(null, null);
            session.StartSecondInnings();

            Assert.AreEqual(0, session.CurrentScore.runs);
            Assert.AreEqual(3, session.CurrentScore.target);
            Assert.AreEqual(0, session.GetBatterRuns("away-batter"));
            Assert.AreEqual(2, session.Performance.Players.Find(p => p.playerId == "home-batter").runs);
        }
    }
}
