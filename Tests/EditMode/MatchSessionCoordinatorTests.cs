using System;
using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class MatchSessionCoordinatorTests
    {
        private static DeliveryOutcome Wicket(string striker, string bowler, int runs)
        {
            return new DeliveryOutcome
            {
                strikerId = striker,
                bowlerId = bowler,
                batterRuns = runs,
                isWicket = true,
                wicketKind = WicketKind.Bowled,
                dismissedPlayerId = striker
            };
        }

        [Test]
        public void SixLegalDotBallsAwardOneMaidenToTheBowler()
        {
            var ledger = new PlayerPerformanceLedger();
            var match = new MatchSessionCoordinator("maiden-01", "A", "B", "A", 5, 10, ledger);
            match.Start();
            for (int i = 0; i < 6; i++)
                match.RegisterDelivery(new DeliveryOutcome
                {
                    strikerId = "batter-01", bowlerId = "bowler-01", batterRuns = 0
                }, "batter-02");

            PlayerPerformanceRecord seasonBowler = null;
            foreach (var row in ledger.Players) if (row.playerId == "bowler-01") seasonBowler = row;
            Assert.IsNotNull(seasonBowler);
            Assert.AreEqual(1, seasonBowler.maidens);
            Assert.AreEqual(1, ledger.GetPlayerMatchHistory("bowler-01")[0].maidens);
        }

        [Test]
        public void BowlerCannotChangeBeforeSixLegalBallsCompleteTheOver()
        {
            var match = new MatchSessionCoordinator("over-bowler-01", "A", "B", "A", 5, 10);
            match.Start();
            match.RegisterDelivery(new DeliveryOutcome { strikerId = "a1", bowlerId = "b1" }, "a2");
            Assert.Throws<InvalidOperationException>(() => match.RegisterDelivery(
                new DeliveryOutcome { strikerId = "a1", bowlerId = "b2" }, "a2"));
            Assert.AreEqual(1, match.CurrentScore.legalBalls);
        }

        [Test]
        public void SecondInningsGetsCorrectTargetAndCanWinByWickets()
        {
            var ledger = new PlayerPerformanceLedger();
            var match = new MatchSessionCoordinator("final-01", "TEAM-A", "TEAM-B", "TEAM-A", 5, 10, ledger);
            match.Start();

            for (int i = 0; i < 10; i++)
                match.RegisterDelivery(Wicket("a" + i, "bowler-b", 1), "a-ns-" + i);

            Assert.AreEqual(MatchSessionPhase.FirstInningsAwaitingClose, match.Phase);
            Assert.AreEqual(10, match.CurrentScore.runs);
            match.CloseInnings(null, null);
            match.StartSecondInnings();

            Assert.AreEqual(11, match.Target);
            Assert.AreEqual("TEAM-B", match.BattingTeamId);
            Assert.AreEqual("TEAM-A", match.BowlingTeamId);

            match.RegisterDelivery(new DeliveryOutcome { strikerId = "b1", bowlerId = "a1", batterRuns = 6 }, "b2");
            InningsSnapshot chase = match.RegisterDelivery(new DeliveryOutcome { strikerId = "b2", bowlerId = "a1", batterRuns = 5 }, "b1");
            Assert.IsTrue(chase.isComplete);
            match.CloseInnings("b1", "b2");

            Assert.AreEqual(MatchSessionPhase.Completed, match.Phase);
            Assert.AreEqual(MatchResultType.SecondBattingTeamWonByWickets, match.Result.resultType);
            Assert.AreEqual("TEAM-B", match.Result.winnerTeamId);
            Assert.AreEqual(10, match.Result.winningMargin);

            var a1 = ledger.GetPlayerMatchHistory("a1");
            Assert.AreEqual(1, a1.Count);
            Assert.AreEqual(1, a1[0].runs);
            Assert.AreEqual(2, a1[0].legalBallsBowled);
        }

        [Test]
        public void FirstBattingTeamWinsByRunsWhenChaseFallsShort()
        {
            var match = new MatchSessionCoordinator("final-02", "A", "B", "A", 5, 1);
            match.Start();
            match.RegisterDelivery(Wicket("a1", "b1", 2), "a2");
            match.CloseInnings(null, null);
            match.StartSecondInnings();
            match.RegisterDelivery(Wicket("b1", "a1", 0), "b2");
            match.CloseInnings(null, null);

            Assert.AreEqual(MatchResultType.FirstBattingTeamWonByRuns, match.Result.resultType);
            Assert.AreEqual("A", match.Result.winnerTeamId);
            Assert.AreEqual(2, match.Result.winningMargin);
        }

        [Test]
        public void MatchCanFinishAsTieWhenBothInningsScoreEqually()
        {
            var match = new MatchSessionCoordinator("final-03", "A", "B", "A", 5, 1);
            match.Start();
            match.RegisterDelivery(Wicket("a1", "b1", 0), "a2");
            match.CloseInnings(null, null);
            match.StartSecondInnings();
            match.RegisterDelivery(Wicket("b1", "a1", 0), "b2");
            match.CloseInnings(null, null);

            Assert.AreEqual(MatchResultType.Tie, match.Result.resultType);
            Assert.IsNull(match.Result.winnerTeamId);
        }

        [Test]
        public void DismissalOfPlayerOutsideActivePairIsRejectedBeforeScoring()
        {
            var ledger = new PlayerPerformanceLedger();
            var match = new MatchSessionCoordinator("bad-dismissal", "A", "B", "A", 5, 10, ledger);
            match.Start();
            Assert.Throws<InvalidOperationException>(() => match.RegisterDelivery(
                new DeliveryOutcome
                {
                    strikerId = "a1", bowlerId = "b1", isWicket = true,
                    wicketKind = WicketKind.Bowled, dismissedPlayerId = "other"
                }, "a2"));
            Assert.AreEqual(0, match.CurrentScore.runs);
            Assert.AreEqual(0, ledger.Players.Count);
        }

        [Test]
        public void InvalidDeliveryDoesNotAddNonStrikerParticipation()
        {
            var ledger = new PlayerPerformanceLedger();
            var match = new MatchSessionCoordinator("quota-01", "A", "B", "A", 5, 10, ledger);
            match.Start();
            Assert.Throws<ArgumentException>(() => match.RegisterDelivery(
                new DeliveryOutcome { strikerId = "a1", bowlerId = "b1", batterRuns = 1 }, "a1"));
            Assert.AreEqual(0, ledger.Players.Count);
        }
    }
}