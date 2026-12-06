using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Rules;
using IPLLegends.Tournament;

namespace IPLLegends.Tests
{
    public sealed class SuperOverSeriesServiceTests
    {
        private static readonly List<string> TeamA = new List<string> { "a1", "a2", "a3", "a4", "aBowler", "aBowler2" };
        private static readonly List<string> TeamB = new List<string> { "b1", "b2", "b3", "b4", "bBowler", "bBowler2" };

        private static SuperOverSeriesService Create()
        {
            return new SuperOverSeriesService("tie-match", "A", "B", "B", TeamA, TeamB);
        }

        private static void NominateInitial(SuperOverSeriesService series)
        {
            series.NominateTeam("A", new[] { "a1", "a2", "a3" }, "aBowler", "ball-A", "north");
            series.NominateTeam("B", new[] { "b1", "b2", "b3" }, "bBowler", "ball-B", "south");
            series.StartRound();
        }

        private static DeliveryOutcome Dot(string striker, string bowler)
        {
            return new DeliveryOutcome { strikerId = striker, bowlerId = bowler };
        }

        private static DeliveryOutcome Single(string striker, string bowler)
        {
            return new DeliveryOutcome { strikerId = striker, bowlerId = bowler, batterRuns = 1 };
        }

        [Test]
        public void RegulationSecondBattingTeamBatsFirstAndEachInningsIsOneOver()
        {
            var series = Create();
            NominateInitial(series);
            Assert.AreEqual("B", series.BattingTeamId);
            Assert.AreEqual("A", series.BowlingTeamId);
            for (int i = 0; i < 6; i++) series.RegisterDelivery(Single("b1", "aBowler"));
            Assert.AreEqual(SuperOverSeriesStatus.SecondInnings, series.Status);
            Assert.AreEqual("A", series.BattingTeamId);
            Assert.AreEqual("B", series.BowlingTeamId);
            for (int i = 0; i < 6; i++) series.RegisterDelivery(Dot("a1", "bBowler"));
            Assert.AreEqual(SuperOverSeriesStatus.Completed, series.Status);
            Assert.AreEqual("B", series.WinnerTeamId);
            Assert.AreEqual(1, series.ExportSnapshot().rounds.Count);
        }

        [Test]
        public void TwoWicketsEndSuperOverInningsBeforeSixLegalBalls()
        {
            var series = Create();
            NominateInitial(series);
            series.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "b1", bowlerId = "aBowler", isWicket = true,
                wicketKind = WicketKind.Bowled, dismissedPlayerId = "b1"
            });
            series.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "b2", bowlerId = "aBowler", isWicket = true,
                wicketKind = WicketKind.Caught, dismissedPlayerId = "b2", fielderId = "a1"
            });
            Assert.AreEqual(SuperOverSeriesStatus.SecondInnings, series.Status);
            Assert.AreEqual(2, series.FirstInningsWickets);
            Assert.AreEqual(0, series.CurrentLegalBalls);
        }

        [Test]
        public void WidesAndNoBallsDoNotConsumeTheSixLegalBallQuota()
        {
            var series = Create();
            NominateInitial(series);
            series.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "b1", bowlerId = "aBowler", extraType = ExtraType.Wide, extraRuns = 1
            });
            Assert.AreEqual(0, series.CurrentLegalBalls);
            series.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "b1", bowlerId = "aBowler", extraType = ExtraType.NoBall, extraRuns = 1
            });
            Assert.AreEqual(0, series.CurrentLegalBalls);
            for (int i = 0; i < 6; i++) series.RegisterDelivery(Dot("b1", "aBowler"));
            Assert.AreEqual(SuperOverSeriesStatus.SecondInnings, series.Status);
        }

        [Test]
        public void TiedSuperOverRepeatsWithSwappedBattingOrderAndPlayerRestrictions()
        {
            var series = Create();
            NominateInitial(series);
            series.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "b1", bowlerId = "aBowler", isWicket = true,
                wicketKind = WicketKind.Bowled, dismissedPlayerId = "b1"
            });
            for (int i = 0; i < 5; i++) series.RegisterDelivery(Single("b2", "aBowler"));
            for (int i = 0; i < 5; i++) series.RegisterDelivery(Single("a1", "bBowler"));
            series.RegisterDelivery(Dot("a1", "bBowler"));

            Assert.AreEqual(SuperOverSeriesStatus.TieRequiresNextRound, series.Status);
            Assert.IsNull(series.WinnerTeamId);
            var snapshot = series.ExportSnapshot();
            Assert.AreEqual("A", snapshot.nextRoundFirstBattingTeamId);
            CollectionAssert.Contains(snapshot.teamTwoDismissedInSuperOvers, "b1");

            Assert.Throws<System.InvalidOperationException>(() =>
                series.NominateTeam("A", new[] { "a1", "a2", "a3" }, "aBowler", "ball-A", "south"));
            Assert.Throws<System.InvalidOperationException>(() =>
                series.NominateTeam("B", new[] { "b1", "b2", "b3" }, "bBowler2", "ball-B", "north"));
            Assert.Throws<System.InvalidOperationException>(() =>
                series.NominateTeam("A", new[] { "a1", "a2", "a3" }, "aBowler2", "ball-A2", "south"));
            Assert.Throws<System.InvalidOperationException>(() =>
                series.NominateTeam("A", new[] { "a1", "a2", "a3" }, "aBowler2", "ball-A", "north"));

            series.NominateTeam("A", new[] { "a1", "a2", "a3" }, "aBowler2", "ball-A", "south");
            series.NominateTeam("B", new[] { "b2", "b3", "b4" }, "bBowler2", "ball-B", "north");
            series.StartRound();
            Assert.AreEqual("A", series.BattingTeamId);
        }

        [Test]
        public void AbandoningMidInningsPreservesPartialRoundFigures()
        {
            var series = Create();
            NominateInitial(series);
            series.RegisterDelivery(Single("b1", "aBowler"));
            series.Abandon();
            var snapshot = series.ExportSnapshot();
            Assert.AreEqual(1, snapshot.rounds.Count);
            Assert.IsFalse(snapshot.rounds[0].firstInnings.isComplete);
            Assert.AreEqual(1, snapshot.rounds[0].firstInnings.runs);
            Assert.AreEqual(1, snapshot.rounds[0].firstInnings.legalBalls);
            Assert.IsNull(snapshot.rounds[0].secondInnings);
        }

        [Test]
        public void OneUnsuccessfulReviewIsAllowedPerSuperOverInnings()
        {
            var series = Create();
            NominateInitial(series);
            Assert.IsTrue(series.RegisterUnsuccessfulReview());
            Assert.IsFalse(series.RegisterUnsuccessfulReview());
            for (int i = 0; i < 6; i++) series.RegisterDelivery(Dot("b1", "aBowler"));
            Assert.AreEqual(SuperOverSeriesStatus.SecondInnings, series.Status);
            Assert.AreEqual(0, series.CurrentUnsuccessfulReviewsUsed);
            Assert.IsTrue(series.RegisterUnsuccessfulReview());
        }

        [Test]
        public void AbandonedSuperOverSnapshotPreservesUnsuccessfulReviewCount()
        {
            var series = Create();
            NominateInitial(series);
            Assert.IsTrue(series.RegisterUnsuccessfulReview());
            series.RegisterDelivery(Dot("b1", "aBowler"));
            series.Abandon();
            var snapshot = series.ExportSnapshot();
            Assert.AreEqual(1, snapshot.rounds[0].firstInnings.unsuccessfulReviewsUsed);
            var cloned = SuperOverSeriesService.CloneSnapshot(snapshot);
            Assert.AreEqual(1, cloned.rounds[0].firstInnings.unsuccessfulReviewsUsed);
        }

        [Test]
        public void AbandonedSuperOverCanBeRecordedForLeagueTieOrPlayoffFallback()
        {
            var series = Create();
            series.Abandon();
            Assert.AreEqual(SuperOverSeriesStatus.Abandoned, series.Status);
            Assert.IsNull(series.WinnerTeamId);
            Assert.AreEqual(SuperOverSeriesStatus.Abandoned, series.ExportSnapshot().status);
        }

        [Test]
        public void MatchRostersCannotShareAPlayerId()
        {
            Assert.Throws<System.ArgumentException>(() =>
                new SuperOverSeriesService("duplicate", "A", "B", "B",
                    new[] { "shared", "a2", "a3" }, new[] { "shared", "b2", "b3" }));
        }

        [Test]
        public void CannotUseMoreThanThreeBattersOrPlayersOutsideMatchRoster()
        {
            var series = Create();
            Assert.Throws<System.ArgumentException>(() =>
                series.NominateTeam("A", new[] { "a1", "a2" }, "aBowler", "ball-A", "north"));
            Assert.Throws<System.ArgumentException>(() =>
                series.NominateTeam("A", new[] { "a1", "a2", "outsider" }, "aBowler", "ball-A", "north"));
        }
    }
}