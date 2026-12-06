using System;
using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Rules;
using IPLLegends.Tournament;

namespace IPLLegends.Tests
{
    public sealed class TournamentMatchResultCoordinatorTests
    {
        private static TournamentService NewTournament()
        {
            return TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20,
                new List<string> { "CSK", "DC", "GT", "KKR", "LSG", "MI", "PBKS", "RR", "RCB", "SRH" });
        }

        private static MatchResult Result(string matchId, string first, string second, string winner,
            int firstRuns, int secondRuns)
        {
            return new MatchResult
            {
                matchId = matchId,
                firstBattingTeamId = first,
                secondBattingTeamId = second,
                winnerTeamId = winner,
                oversPerSide = 20,
                firstInningsRuns = firstRuns,
                secondInningsRuns = secondRuns,
                firstInningsLegalBalls = 120,
                secondInningsLegalBalls = 110,
                resultType = winner == second ? MatchResultType.SecondBattingTeamWonByWickets : MatchResultType.FirstBattingTeamWonByRuns
            };
        }

        [Test]
        public void CompletedMatchResultUpdatesSelectedLeagueFixtureAndClearsSession()
        {
            var tournament = NewTournament();
            var coordinator = new TournamentMatchResultCoordinator(tournament);
            var fixture = tournament.Fixtures[0];
            var selected = coordinator.BeginMatch(fixture.fixtureId, "match-001");
            Assert.AreEqual(fixture.fixtureId, selected.fixtureId);
            Assert.AreEqual("match-001", coordinator.ActiveMatchId);

            TournamentFixture recorded = null;
            coordinator.FixtureResultRecorded += value => recorded = value;
            var result = Result("match-001", fixture.homeTeamId, fixture.awayTeamId,
                fixture.homeTeamId, 180, 160);
            coordinator.RecordResult(result);

            Assert.IsNotNull(recorded);
            Assert.AreEqual(TournamentFixtureStatus.Completed, recorded.status);
            Assert.AreEqual(fixture.homeTeamId, recorded.winnerTeamId);
            Assert.IsFalse(coordinator.HasActiveFixture);
            Assert.AreEqual(2, tournament.GetPointsTable().Find(x => x.teamId == fixture.homeTeamId).points);
        }

        [Test]
        public void StaleOrMismatchedMatchResultCannotBeAppliedToSelectedFixture()
        {
            var tournament = NewTournament();
            var coordinator = new TournamentMatchResultCoordinator(tournament);
            var fixture = tournament.Fixtures[0];
            coordinator.BeginMatch(fixture.fixtureId, "match-current");
            var wrong = Result("match-stale", fixture.homeTeamId, fixture.awayTeamId,
                fixture.homeTeamId, 180, 160);
            Assert.Throws<ArgumentException>(() => coordinator.RecordResult(wrong));
            Assert.AreEqual(TournamentFixtureStatus.Scheduled, tournament.GetFixture(fixture.fixtureId).status);
            Assert.IsTrue(coordinator.HasActiveFixture);
        }

        [Test]
        public void LeagueNoResultAwardsOnePointToEachTeam()
        {
            var tournament = NewTournament();
            var coordinator = new TournamentMatchResultCoordinator(tournament);
            var fixture = tournament.Fixtures[0];
            coordinator.SelectFixture(fixture.fixtureId);
            coordinator.RecordNoResult();
            Assert.AreEqual(TournamentFixtureStatus.NoResult, tournament.GetFixture(fixture.fixtureId).status);
            Assert.AreEqual(1, tournament.GetPointsTable().Find(x => x.teamId == fixture.homeTeamId).points);
            Assert.AreEqual(1, tournament.GetPointsTable().Find(x => x.teamId == fixture.awayTeamId).points);
        }

        [Test]
        public void ResultCannotBeRecordedWithoutSelectingAndBindingMatch()
        {
            var tournament = NewTournament();
            var coordinator = new TournamentMatchResultCoordinator(tournament);
            var fixture = tournament.Fixtures[0];
            var result = Result("match-001", fixture.homeTeamId, fixture.awayTeamId,
                fixture.homeTeamId, 180, 160);
            Assert.Throws<InvalidOperationException>(() => coordinator.RecordResult(result));
            coordinator.SelectFixture(fixture.fixtureId);
            Assert.Throws<InvalidOperationException>(() => coordinator.RecordResult(result));
        }

        [Test]
        public void ActiveMatchBindingCannotBeSilentlyReplacedOrCancelled()
        {
            var tournament = NewTournament();
            var coordinator = new TournamentMatchResultCoordinator(tournament);
            var fixtures = tournament.Fixtures;
            coordinator.BeginMatch(fixtures[0].fixtureId, "match-active");
            Assert.Throws<InvalidOperationException>(() => coordinator.SelectFixture(fixtures[1].fixtureId));
            Assert.Throws<InvalidOperationException>(() => coordinator.CancelSelection());
            Assert.AreEqual(fixtures[0].fixtureId, coordinator.ActiveFixtureId);
            Assert.AreEqual("match-active", coordinator.ActiveMatchId);
        }

        [Test]
        public void CompletedFixtureCannotBeSelectedAgain()
        {
            var tournament = NewTournament();
            var coordinator = new TournamentMatchResultCoordinator(tournament);
            var fixture = tournament.Fixtures[0];
            coordinator.BeginMatch(fixture.fixtureId, "match-001");
            coordinator.RecordResult(Result("match-001", fixture.homeTeamId, fixture.awayTeamId,
                fixture.homeTeamId, 180, 160));
            Assert.Throws<InvalidOperationException>(() => coordinator.SelectFixture(fixture.fixtureId));
        }

        [Test]
        public void AbandonedPlayoffSuperOverUsesHigherLeaguePositionAndEmitsSavedFixture()
        {
            var tournament = NewTournament();
            foreach (var fixture in tournament.Fixtures)
                tournament.RecordLeagueResult(fixture.fixtureId,
                    Result("league-" + fixture.fixtureId, fixture.homeTeamId, fixture.awayTeamId,
                        fixture.homeTeamId, 170, 150));
            tournament.GeneratePlayoffs();
            var q1 = tournament.GetFixture("Q1");
            var coordinator = new TournamentMatchResultCoordinator(tournament);
            coordinator.BeginMatch("Q1", "q1-match");
            var series = new SuperOverSeriesService("q1-match", q1.homeTeamId, q1.awayTeamId,
                q1.awayTeamId,
                new[] { "home-1", "home-2", "home-3" },
                new[] { "away-1", "away-2", "away-3" });
            series.Abandon();
            var tied = new MatchResult
            {
                matchId = "q1-match",
                firstBattingTeamId = q1.homeTeamId,
                secondBattingTeamId = q1.awayTeamId,
                firstInningsRuns = 150,
                secondInningsRuns = 150,
                firstInningsLegalBalls = 120,
                secondInningsLegalBalls = 120,
                oversPerSide = 20,
                resultType = MatchResultType.Tie,
                superOverSeries = series.ExportSnapshot()
            };

            TournamentFixture emitted = null;
            coordinator.FixtureResultRecorded += fixture => emitted = fixture;
            TournamentFixture resolved = coordinator.ResolvePlayoffByLeaguePosition(tied, series);

            Assert.IsTrue(resolved.decidedByLeaguePosition);
            Assert.AreEqual(q1.homeTeamId, resolved.winnerTeamId);
            Assert.AreEqual(150, resolved.homeRuns);
            Assert.AreEqual(150, resolved.awayRuns);
            Assert.IsNotNull(resolved.superOverSeries);
            Assert.AreEqual(resolved.fixtureId, emitted.fixtureId);
            Assert.IsFalse(coordinator.HasActiveFixture);
            Assert.AreEqual(q1.homeTeamId, tournament.GetFixture("FINAL").homeTeamId);
            Assert.AreEqual(q1.awayTeamId, tournament.GetFixture("Q2").homeTeamId);
        }

        [Test]
        public void AbandonedPlayoffSuperOverMustMatchActiveMatchId()
        {
            var tournament = NewTournament();
            foreach (var fixture in tournament.Fixtures)
                tournament.RecordLeagueResult(fixture.fixtureId,
                    Result("league-" + fixture.fixtureId, fixture.homeTeamId, fixture.awayTeamId,
                        fixture.homeTeamId, 170, 150));
            tournament.GeneratePlayoffs();
            var q1 = tournament.GetFixture("Q1");
            var coordinator = new TournamentMatchResultCoordinator(tournament);
            coordinator.BeginMatch("Q1", "active-q1");
            var series = new SuperOverSeriesService("stale-q1", q1.homeTeamId, q1.awayTeamId,
                q1.awayTeamId, new[] { "h1", "h2", "h3" }, new[] { "a1", "a2", "a3" });
            series.Abandon();
            var tied = new MatchResult
            {
                matchId = "active-q1", firstBattingTeamId = q1.homeTeamId,
                secondBattingTeamId = q1.awayTeamId, firstInningsRuns = 100,
                secondInningsRuns = 100, oversPerSide = 20, resultType = MatchResultType.Tie,
                superOverSeries = series.ExportSnapshot()
            };
            Assert.Throws<InvalidOperationException>(() => coordinator.ResolvePlayoffByLeaguePosition(tied, series));
            Assert.AreEqual(TournamentFixtureStatus.Scheduled, tournament.GetFixture("Q1").status);
            Assert.IsTrue(coordinator.HasActiveFixture);
        }

        [Test]
        public void PlayoffTieIsNotRecordedUntilMatchLayerResolvesIt()
        {
            var tournament = NewTournament();
            foreach (var fixture in tournament.Fixtures)
            {
                tournament.RecordLeagueResult(fixture.fixtureId,
                    Result("league-" + fixture.fixtureId, fixture.homeTeamId, fixture.awayTeamId,
                        fixture.homeTeamId, 170, 150));
            }
            tournament.GeneratePlayoffs();
            var q1 = tournament.GetFixture("Q1");
            var coordinator = new TournamentMatchResultCoordinator(tournament);
            coordinator.BeginMatch("Q1", "q1-match");
            var tied = Result("q1-match", q1.homeTeamId, q1.awayTeamId, null, 170, 170);
            tied.resultType = MatchResultType.Tie;
            Assert.Throws<InvalidOperationException>(() => coordinator.RecordResult(tied));
            Assert.AreEqual(TournamentFixtureStatus.Scheduled, tournament.GetFixture("Q1").status);
            Assert.IsTrue(coordinator.HasActiveFixture);
        }
    }
}