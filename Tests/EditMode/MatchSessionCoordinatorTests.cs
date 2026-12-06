using System;
using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Rules;
using IPLLegends.Tournament;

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
        public void RegulationTieCanBeResolvedByCompletedRepeatedSuperOverService()
        {
            var match = new MatchSessionCoordinator("superover-match", "A", "B", "A", 5, 1);
            match.Start();
            match.RegisterDelivery(Wicket("a1", "b1", 0), "a2");
            match.CloseInnings(null, null);
            match.StartSecondInnings();
            match.RegisterDelivery(Wicket("b1", "a1", 0), "b2");
            match.CloseInnings(null, null);
            Assert.AreEqual(MatchResultType.Tie, match.Result.resultType);

            var series = new SuperOverSeriesService("superover-match", "A", "B", "B",
                new[] { "a1", "a2", "a3", "aBowler" },
                new[] { "b1", "b2", "b3", "bBowler" });
            series.NominateTeam("A", new[] { "a1", "a2", "a3" }, "aBowler", "ball-A", "north");
            series.NominateTeam("B", new[] { "b1", "b2", "b3" }, "bBowler", "ball-B", "south");
            series.StartRound();
            for (int i = 0; i < 6; i++)
                series.RegisterDelivery(new DeliveryOutcome { strikerId = "b1", bowlerId = "aBowler" });
            for (int i = 0; i < 6; i++)
                series.RegisterDelivery(new DeliveryOutcome { strikerId = "a1", bowlerId = "bBowler", batterRuns = 1 });

            match.ResolveTieWithSuperOver(series);
            Assert.AreEqual(MatchResultType.SuperOverWinner, match.Result.resultType);
            Assert.AreEqual("A", match.Result.winnerTeamId);
            Assert.AreEqual(SuperOverSeriesStatus.Completed, match.Result.superOverSeries.status);
        }

        [Test]
        public void AbandonedSuperOverLeavesRegulationMatchTied()
        {
            var match = new MatchSessionCoordinator("abandoned-superover", "A", "B", "A", 5, 1);
            match.Start();
            match.RegisterDelivery(Wicket("a1", "b1", 0), "a2");
            match.CloseInnings(null, null);
            match.StartSecondInnings();
            match.RegisterDelivery(Wicket("b1", "a1", 0), "b2");
            match.CloseInnings(null, null);

            var series = new SuperOverSeriesService("abandoned-superover", "A", "B", "B",
                new[] { "a1", "a2", "a3" }, new[] { "b1", "b2", "b3" });
            series.Abandon();
            match.ResolveTieWithSuperOver(series);
            Assert.AreEqual(MatchResultType.Tie, match.Result.resultType);
            Assert.IsNull(match.Result.winnerTeamId);
            Assert.AreEqual(SuperOverSeriesStatus.Abandoned, match.Result.superOverSeries.status);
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