using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Rules;
using IPLLegends.Tournament;

namespace IPLLegends.Tests
{
    public sealed class TournamentSuperOverIntegrationTests
    {
        private static List<string> Teams() => new List<string> { "CSK", "DC", "GT", "KKR", "LSG", "MI", "PBKS", "RR", "RCB", "SRH" };

        private static SuperOverSeriesService AbandonedSeries(string teamOne, string teamTwo)
        {
            var series = new SuperOverSeriesService("tie-match", teamOne, teamTwo, teamTwo,
                new[] { teamOne + "-1", teamOne + "-2", teamOne + "-3" },
                new[] { teamTwo + "-1", teamTwo + "-2", teamTwo + "-3" });
            series.Abandon();
            return series;
        }

        private static MatchResult RegulationTie(string first, string second, SuperOverSeriesSnapshot series = null)
        {
            return new MatchResult
            {
                firstBattingTeamId = first,
                secondBattingTeamId = second,
                firstInningsRuns = 150,
                secondInningsRuns = 150,
                firstInningsLegalBalls = 120,
                secondInningsLegalBalls = 120,
                oversPerSide = 20,
                resultType = MatchResultType.Tie,
                superOverSeries = series
            };
        }

        private static MatchResult RegulationWin(string first, string second, string winner)
        {
            return new MatchResult
            {
                firstBattingTeamId = first, secondBattingTeamId = second,
                firstInningsRuns = 170, secondInningsRuns = 150,
                firstInningsLegalBalls = 120, secondInningsLegalBalls = 120,
                oversPerSide = 20, winnerTeamId = winner,
                resultType = winner == first ? MatchResultType.FirstBattingTeamWonByRuns : MatchResultType.SecondBattingTeamWonByWickets
            };
        }

        [Test]
        public void LeagueTieRequiresAbandonedSuperOverBeforeOnePointEachIsRecorded()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var fixture = tournament.Fixtures[0];
            Assert.Throws<System.ArgumentException>(() =>
                tournament.RecordLeagueResult(fixture.fixtureId, RegulationTie(fixture.homeTeamId, fixture.awayTeamId)));

            var abandoned = AbandonedSeries(fixture.homeTeamId, fixture.awayTeamId);
            tournament.RecordLeagueResult(fixture.fixtureId,
                RegulationTie(fixture.homeTeamId, fixture.awayTeamId, abandoned.ExportSnapshot()));
            var home = tournament.GetPointsTable().Find(x => x.teamId == fixture.homeTeamId);
            var away = tournament.GetPointsTable().Find(x => x.teamId == fixture.awayTeamId);
            Assert.AreEqual(1, home.points);
            Assert.AreEqual(1, away.points);
            Assert.AreEqual(1, home.tied);
            Assert.AreEqual(1, away.tied);
            var restored = TournamentService.FromSnapshot(tournament.ExportSnapshot());
            Assert.AreEqual(SuperOverSeriesStatus.Abandoned,
                restored.GetFixture(fixture.fixtureId).superOverSeries.status);
        }

        [Test]
        public void CompletedSuperOverWinnerReceivesTwoLeaguePoints()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var fixture = tournament.Fixtures[0];
            var series = new SuperOverSeriesSnapshot
            {
                matchId = "tie-match", teamOneId = fixture.homeTeamId, teamTwoId = fixture.awayTeamId,
                status = SuperOverSeriesStatus.Completed, winnerTeamId = fixture.homeTeamId,
                rounds = new List<SuperOverRoundSnapshot>
                {
                    new SuperOverRoundSnapshot { roundNumber = 1, winnerTeamId = fixture.homeTeamId, isTied = false }
                }
            };
            var result = RegulationTie(fixture.homeTeamId, fixture.awayTeamId, series);
            result.resultType = MatchResultType.SuperOverWinner;
            result.winnerTeamId = fixture.homeTeamId;
            tournament.RecordLeagueResult(fixture.fixtureId, result);
            var home = tournament.GetPointsTable().Find(x => x.teamId == fixture.homeTeamId);
            Assert.AreEqual(2, home.points);
            Assert.AreEqual(1, home.won);
        }

        [Test]
        public void CompletedPlayoffSuperOverWinnerAdvancesToFinal()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            foreach (var fixture in tournament.Fixtures)
                tournament.RecordLeagueResult(fixture.fixtureId,
                    RegulationWin(fixture.homeTeamId, fixture.awayTeamId, fixture.homeTeamId));
            tournament.GeneratePlayoffs();
            var q1 = tournament.GetFixture("Q1");
            var series = new SuperOverSeriesSnapshot
            {
                matchId = "playoff-tie", teamOneId = q1.homeTeamId, teamTwoId = q1.awayTeamId,
                status = SuperOverSeriesStatus.Completed, winnerTeamId = q1.awayTeamId,
                rounds = new List<SuperOverRoundSnapshot>
                {
                    new SuperOverRoundSnapshot { roundNumber = 1, winnerTeamId = q1.awayTeamId, isTied = false }
                }
            };
            var result = RegulationTie(q1.homeTeamId, q1.awayTeamId, series);
            result.resultType = MatchResultType.SuperOverWinner;
            result.winnerTeamId = q1.awayTeamId;
            tournament.RecordPlayoffResult("Q1", result);
            Assert.AreEqual(q1.awayTeamId, tournament.GetFixture("FINAL").homeTeamId);
            Assert.AreEqual(q1.homeTeamId, tournament.GetFixture("Q2").homeTeamId);
        }

        [Test]
        public void AbandonedPlayoffSuperOverUsesHigherLeaguePositionFallback()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            foreach (var fixture in tournament.Fixtures)
                tournament.RecordLeagueResult(fixture.fixtureId,
                    RegulationWin(fixture.homeTeamId, fixture.awayTeamId, fixture.homeTeamId));
            tournament.GeneratePlayoffs();
            var q1 = tournament.GetFixture("Q1");
            var abandoned = AbandonedSeries(q1.homeTeamId, q1.awayTeamId);
            tournament.ResolvePlayoffByLeaguePosition("Q1", abandoned);

            var resolved = tournament.GetFixture("Q1");
            Assert.IsTrue(resolved.decidedByLeaguePosition);
            Assert.AreEqual(q1.homeTeamId, resolved.winnerTeamId);
            Assert.AreEqual(q1.homeTeamId, tournament.GetFixture("FINAL").homeTeamId);
            Assert.AreEqual(q1.awayTeamId, tournament.GetFixture("Q2").homeTeamId);
        }

        [Test]
        public void LeaguePositionFallbackRejectsAnActiveOrCompletedSuperOverSeries()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            foreach (var fixture in tournament.Fixtures)
                tournament.RecordLeagueResult(fixture.fixtureId,
                    RegulationWin(fixture.homeTeamId, fixture.awayTeamId, fixture.homeTeamId));
            tournament.GeneratePlayoffs();
            var q1 = tournament.GetFixture("Q1");
            var active = new SuperOverSeriesService("m", q1.homeTeamId, q1.awayTeamId,
                q1.awayTeamId, new[] { "h1", "h2", "h3" }, new[] { "a1", "a2", "a3" });
            Assert.Throws<System.InvalidOperationException>(() =>
                tournament.ResolvePlayoffByLeaguePosition("Q1", active));
        }
    }
}