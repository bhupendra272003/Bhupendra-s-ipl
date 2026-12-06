using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Rules;
using IPLLegends.Tournament;

namespace IPLLegends.Tests
{
    public sealed class MatchSessionSuperOverIntegrationTests
    {
        private static readonly List<string> Csk = new List<string> { "c1", "c2", "c3", "c4", "c5" };
        private static readonly List<string> Mi = new List<string> { "m1", "m2", "m3", "m4", "m5" };

        private static MatchSessionCoordinator CreateTiedMatch()
        {
            var match = new MatchSessionCoordinator("superover-match", "CSK", "MI", "CSK", 5);
            match.Start();
            CompleteInnings(match, "c1", "c2", "m");
            match.StartSecondInnings();
            CompleteInnings(match, "m1", "m2", "c");
            Assert.AreEqual(MatchResultType.Tie, match.Result.resultType);
            return match;
        }

        private static void CompleteInnings(MatchSessionCoordinator match, string striker,
            string nonStriker, string bowlingPrefix)
        {
            for (int ball = 0; ball < 30; ball++)
                match.RegisterDelivery(new DeliveryOutcome
                {
                    strikerId = striker,
                    bowlerId = bowlingPrefix + (ball / 6 + 1)
                }, nonStriker);
            match.CloseInnings(striker, nonStriker);
        }

        [Test]
        public void AbandonedSuperOverSnapshotIsAttachedToTheTiedMatchResult()
        {
            var match = CreateTiedMatch();
            var series = new SuperOverSeriesService("superover-match", "CSK", "MI", "MI", Csk, Mi);
            series.Abandon();

            match.ResolveTieWithSuperOver(series);

            Assert.AreEqual(MatchResultType.Tie, match.Result.resultType);
            Assert.IsNotNull(match.Result.superOverSeries);
            Assert.AreEqual(SuperOverSeriesStatus.Abandoned, match.Result.superOverSeries.status);
            StringAssert.Contains("abandoned", match.Result.summary);
        }

        [Test]
        public void CompletedSuperOverWinnerIsAttachedToTheRegulationResult()
        {
            var match = CreateTiedMatch();
            var series = new SuperOverSeriesService("superover-match", "CSK", "MI", "MI", Csk, Mi);
            series.NominateTeam("CSK", new[] { "c1", "c2", "c3" }, "c4", "csk-ball", "north");
            series.NominateTeam("MI", new[] { "m1", "m2", "m3" }, "m4", "mi-ball", "south");
            series.StartRound();
            for (int i = 0; i < 6; i++)
                series.RegisterDelivery(new DeliveryOutcome { strikerId = "m1", bowlerId = "c4" });
            for (int i = 0; i < 1; i++)
                series.RegisterDelivery(new DeliveryOutcome { strikerId = "c1", bowlerId = "m4", batterRuns = 1 });

            match.ResolveTieWithSuperOver(series);

            Assert.AreEqual(MatchResultType.SuperOverWinner, match.Result.resultType);
            Assert.AreEqual("CSK", match.Result.winnerTeamId);
            Assert.AreEqual(SuperOverSeriesStatus.Completed, match.Result.superOverSeries.status);
        }

        [Test]
        public void SuperOverMustUseRegulationSecondBattingTeamFirst()
        {
            var match = CreateTiedMatch();
            var wrongOrder = new SuperOverSeriesService("superover-match", "CSK", "MI", "CSK", Csk, Mi);
            wrongOrder.Abandon();
            Assert.Throws<System.InvalidOperationException>(() => match.ResolveTieWithSuperOver(wrongOrder));
            Assert.AreEqual(MatchResultType.Tie, match.Result.resultType);
        }
    }
}