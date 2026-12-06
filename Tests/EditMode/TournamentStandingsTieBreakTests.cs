using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Rules;
using IPLLegends.Tournament;

namespace IPLLegends.Tests
{
    public sealed class TournamentStandingsTieBreakTests
    {
        private static List<string> Teams() => new List<string> { "CSK", "DC", "GT", "KKR", "LSG", "MI", "PBKS", "RR", "RCB", "SRH" };

        private static MatchResult Result(string first, string second, string winner, int firstRuns, int secondRuns)
        {
            return new MatchResult
            {
                firstBattingTeamId = first, secondBattingTeamId = second, winnerTeamId = winner,
                firstInningsRuns = firstRuns, secondInningsRuns = secondRuns,
                firstInningsLegalBalls = 120, secondInningsLegalBalls = 120,
                oversPerSide = 20, firstInningsWickets = 4, secondInningsWickets = 6,
                resultType = winner == first ? MatchResultType.FirstBattingTeamWonByRuns : MatchResultType.SecondBattingTeamWonByWickets
            };
        }

        [Test]
        public void WinsAreComparedBeforeNetRunRateWhenPointsAreEqual()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("tie-break", 2026, 20, Teams());
            TournamentFixture cskHomeWin = null;
            TournamentFixture cskAwayLoss = null;
            var dcNoResults = new List<TournamentFixture>();
            foreach (var fixture in tournament.Fixtures)
            {
                if (cskHomeWin == null && fixture.homeTeamId == "CSK" && fixture.awayTeamId != "DC")
                    cskHomeWin = fixture;
                if (cskAwayLoss == null && fixture.awayTeamId == "CSK" && fixture.homeTeamId != "DC")
                    cskAwayLoss = fixture;
                if (fixture.homeTeamId != "CSK" && fixture.awayTeamId != "CSK" &&
                    (fixture.homeTeamId == "DC" || fixture.awayTeamId == "DC") && dcNoResults.Count < 2)
                    dcNoResults.Add(fixture);
            }

            Assert.IsNotNull(cskHomeWin);
            Assert.IsNotNull(cskAwayLoss);
            Assert.AreEqual(2, dcNoResults.Count);
            tournament.RecordLeagueResult(cskHomeWin.fixtureId,
                Result("CSK", cskHomeWin.awayTeamId, "CSK", 120, 110));
            tournament.RecordLeagueResult(cskAwayLoss.fixtureId,
                Result(cskAwayLoss.homeTeamId, "CSK", cskAwayLoss.homeTeamId, 250, 50));
            foreach (var fixture in dcNoResults) tournament.RecordNoResult(fixture.fixtureId);

            var table = tournament.GetPointsTable();
            int cskRank = table.FindIndex(x => x.teamId == "CSK");
            int dcRank = table.FindIndex(x => x.teamId == "DC");
            Assert.AreEqual(2, table[cskRank].points);
            Assert.AreEqual(2, table[dcRank].points);
            Assert.AreEqual(1, table[cskRank].won);
            Assert.AreEqual(0, table[dcRank].won);
            Assert.Less(table[cskRank].NetRunRate, table[dcRank].NetRunRate);
            Assert.Less(cskRank, dcRank);
        }

        [Test]
        public void WicketsPerFairBallBreaksTieAfterPointsWinsAndNetRunRate()
        {
            var snapshot = new TournamentSnapshot
            {
                tournamentId = "tie-break-rate",
                seasonYear = 2026,
                oversPerSide = 20,
                teamIds = Teams()
            };
            foreach (string team in snapshot.teamIds)
            {
                snapshot.standings.Add(new TournamentStanding
                {
                    teamId = team,
                    played = 0,
                    points = 0
                });
            }
            var csk = snapshot.standings.Find(x => x.teamId == "CSK");
            csk.played = 2; csk.won = 2; csk.points = 4;
            csk.runsFor = 100; csk.ballsFaced = 60; csk.runsAgainst = 100; csk.ballsBowled = 60;
            csk.wicketsTaken = 10; csk.fairBallsBowled = 60;

            var dc = snapshot.standings.Find(x => x.teamId == "DC");
            dc.played = 2; dc.won = 2; dc.points = 4;
            dc.runsFor = 100; dc.ballsFaced = 60; dc.runsAgainst = 100; dc.ballsBowled = 60;
            dc.wicketsTaken = 12; dc.fairBallsBowled = 60;

            var tournament = TournamentService.FromSnapshot(snapshot);
            var table = tournament.GetPointsTable();
            Assert.AreEqual("DC", table[0].teamId);
            Assert.AreEqual("CSK", table[1].teamId);
        }
    }
}