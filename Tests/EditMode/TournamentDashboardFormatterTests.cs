using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Rules;
using IPLLegends.Tournament;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class TournamentDashboardFormatterTests
    {
        private static List<string> Teams() => new List<string> { "CSK", "DC", "GT", "KKR", "LSG", "MI", "PBKS", "RR", "RCB", "SRH" };

        private static MatchResult Result(string first, string second, string winner, int firstRuns, int secondRuns)
        {
            return new MatchResult
            {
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
        public void PointsTableShowsOrderedTeamsPointsAndNetRunRate()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var fixture = tournament.Fixtures[0];
            tournament.RecordLeagueResult(fixture.fixtureId,
                Result(fixture.homeTeamId, fixture.awayTeamId, fixture.homeTeamId, 180, 160));

            string text = TournamentTextFormatter.FormatPointsTable(tournament);
            StringAssert.Contains("TEAM", text);
            StringAssert.Contains("PTS", text);
            StringAssert.Contains("W/FB", text);
            StringAssert.Contains(fixture.homeTeamId, text);
            StringAssert.Contains("+", text);
        }

        [Test]
        public void FixtureListShowsMatchupsAndScheduledStatus()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            string text = TournamentTextFormatter.FormatFixtures(tournament);
            StringAssert.Contains("LEAGUE", text);
            StringAssert.Contains("vs", text);
            StringAssert.Contains("Scheduled", text);
        }

        [Test]
        public void NoResultFixtureIsClearlyMarked()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            tournament.RecordNoResult(tournament.Fixtures[0].fixtureId);
            StringAssert.Contains("No result", TournamentTextFormatter.FormatFixtures(tournament));
        }

        [Test]
        public void PlayoffDashboardShowsWaitingMessageUntilLeagueCompletes()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            StringAssert.Contains("after all league fixtures", TournamentTextFormatter.FormatPlayoffBracket(tournament));
        }

        [Test]
        public void PlayoffDashboardShowsBracketAndChampionAfterFinal()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            foreach (var fixture in tournament.Fixtures)
                tournament.RecordLeagueResult(fixture.fixtureId,
                    Result(fixture.homeTeamId, fixture.awayTeamId, fixture.homeTeamId, 170, 150));
            tournament.GeneratePlayoffs();
            var q1 = tournament.GetFixture("Q1");
            var eliminator = tournament.GetFixture("ELIM");
            tournament.RecordPlayoffResult("Q1", Result(q1.homeTeamId, q1.awayTeamId, q1.homeTeamId, 180, 170));
            tournament.RecordPlayoffResult("ELIM", Result(eliminator.homeTeamId, eliminator.awayTeamId, eliminator.awayTeamId, 160, 161));
            var q2 = tournament.GetFixture("Q2");
            tournament.RecordPlayoffResult("Q2", Result(q2.homeTeamId, q2.awayTeamId, q2.homeTeamId, 170, 160));
            var final = tournament.GetFixture("FINAL");
            tournament.RecordPlayoffResult("FINAL", Result(final.homeTeamId, final.awayTeamId, final.awayTeamId, 150, 151));

            string bracket = TournamentTextFormatter.FormatPlayoffBracket(tournament);
            StringAssert.Contains("Qualifier 1", bracket);
            StringAssert.Contains("Eliminator", bracket);
            StringAssert.Contains("Qualifier 2", bracket);
            StringAssert.Contains("Final", bracket);
            Assert.AreEqual("Champion: " + final.awayTeamId, TournamentTextFormatter.FormatChampion(tournament));
        }
    }
}