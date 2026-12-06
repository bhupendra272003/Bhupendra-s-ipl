using System;
using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Rules;
using IPLLegends.Tournament;

namespace IPLLegends.Tests
{
    public sealed class TournamentServiceTests
    {
        [Test]
        public void SuperOverWinnerReceivesTwoLeaguePoints()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var fixture = tournament.Fixtures[0];
            var result = Result(fixture.homeTeamId, fixture.awayTeamId, fixture.homeTeamId, 150, 150);
            result.resultType = MatchResultType.SuperOverWinner;
            result.superOversPlayed = 2;
            tournament.RecordLeagueResult(fixture.fixtureId, result);
            var table = tournament.GetPointsTable();
            Assert.AreEqual(fixture.homeTeamId, table[0].teamId);
            Assert.AreEqual(2, table[0].points);
            Assert.AreEqual(0, table[1].points);
        }

        [Test]
        public void UnresolvedTieAwardsOnePointEachAndDoesNotAffectNetRunRate()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var fixture = tournament.Fixtures[0];
            var result = Result(fixture.homeTeamId, fixture.awayTeamId, null, 150, 150);
            result.resultType = MatchResultType.Tie;
            result.superOversPlayed = 1;
            result.superOverAbandoned = true;
            tournament.RecordLeagueResult(fixture.fixtureId, result);
            var home = tournament.GetPointsTable().Find(x => x.teamId == fixture.homeTeamId);
            var away = tournament.GetPointsTable().Find(x => x.teamId == fixture.awayTeamId);
            Assert.AreEqual(1, home.points);
            Assert.AreEqual(1, away.points);
            Assert.AreEqual(0f, home.NetRunRate);
            Assert.AreEqual(0f, away.NetRunRate);
        }

        [Test]
        public void PlayoffTieWithAbandonedSuperOverAwardsWinToHigherLeagueTeam()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            foreach (var fixture in tournament.Fixtures) tournament.RecordNoResult(fixture.fixtureId);
            tournament.GeneratePlayoffs();
            var q1 = tournament.GetFixture("Q1");
            var result = Result(q1.homeTeamId, q1.awayTeamId, null, 140, 140);
            result.resultType = MatchResultType.Tie;
            result.superOverAbandoned = true;
            tournament.RecordPlayoffResult("Q1", result);
            var recorded = tournament.GetFixture("Q1");
            Assert.AreEqual(q1.homeTeamId, recorded.winnerTeamId);
            Assert.AreEqual(q1.homeTeamId, tournament.ExportSnapshot().qualifierOneWinner);
        }

        [Test]
        public void LeagueTableUsesWinsBeforeNetRunRateWhenPointsAreEqual()
        {
            var snapshot = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams()).ExportSnapshot();
            var csk = snapshot.standings.Find(x => x.teamId == "CSK");
            var dc = snapshot.standings.Find(x => x.teamId == "DC");
            csk.played = 1; csk.points = 2; csk.won = 1; csk.runsFor = 0; csk.ballsFaced = 1; csk.runsAgainst = 100; csk.ballsBowled = 1;
            dc.played = 2; dc.noResults = 2; dc.points = 2; dc.won = 0; dc.runsFor = 100; dc.ballsFaced = 1; dc.runsAgainst = 0; dc.ballsBowled = 1;
            var restored = TournamentService.FromSnapshot(snapshot);
            Assert.AreEqual("CSK", restored.GetPointsTable()[0].teamId);
        }

        [Test]
        public void LeagueTableUsesWicketsPerFairBallAfterNetRunRate()
        {
            var snapshot = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams()).ExportSnapshot();
            var csk = snapshot.standings.Find(x => x.teamId == "CSK");
            var dc = snapshot.standings.Find(x => x.teamId == "DC");
            csk.played = 1; csk.points = 2; csk.won = 1; csk.runsFor = 100; csk.ballsFaced = 60; csk.runsAgainst = 100; csk.ballsBowled = 60;
            dc.played = 1; dc.points = 2; dc.won = 1; dc.runsFor = 100; dc.ballsFaced = 60; dc.runsAgainst = 100; dc.ballsBowled = 60;
            csk.wicketsTaken = 1; csk.fairBallsBowled = 10;
            dc.wicketsTaken = 2; dc.fairBallsBowled = 10;
            var restored = TournamentService.FromSnapshot(snapshot);
            Assert.AreEqual("DC", restored.GetPointsTable()[0].teamId);
        }

        private static List<string> Teams() => new List<string> { "CSK", "DC", "GT", "KKR", "LSG", "MI", "PBKS", "RR", "RCB", "SRH" };
        private static MatchResult Result(string first, string second, string winner, int firstRuns, int secondRuns, int firstBalls = 120, int secondBalls = 110)
        {
            return new MatchResult
            {
                firstBattingTeamId = first, secondBattingTeamId = second, winnerTeamId = winner,
                oversPerSide = 20, firstInningsRuns = firstRuns, secondInningsRuns = secondRuns,
                firstInningsLegalBalls = firstBalls, secondInningsLegalBalls = secondBalls,
                resultType = winner == null ? MatchResultType.Tie :
                    winner == second ? MatchResultType.SecondBattingTeamWonByWickets : MatchResultType.FirstBattingTeamWonByRuns
            };
        }

        [Test]
        public void TenTeamDoubleRoundRobinCreatesNinetyFixturesWithHomeAndAwayPairings()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            Assert.AreEqual(90, tournament.Fixtures.Count);
            var pairs = new Dictionary<string, int>();
            foreach (var f in tournament.Fixtures)
            {
                string key = string.CompareOrdinal(f.homeTeamId, f.awayTeamId) < 0 ? f.homeTeamId + "|" + f.awayTeamId : f.awayTeamId + "|" + f.homeTeamId;
                pairs[key] = pairs.ContainsKey(key) ? pairs[key] + 1 : 1;
            }
            Assert.AreEqual(45, pairs.Count);
            foreach (var count in pairs.Values) Assert.AreEqual(2, count);
        }

        [Test]
        public void LeagueResultsUpdatePointsAndNetRunRate()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var f = tournament.Fixtures[0];
            tournament.RecordLeagueResult(f.fixtureId, Result(f.homeTeamId, f.awayTeamId, f.homeTeamId, 180, 160));
            var table = tournament.GetPointsTable();
            Assert.AreEqual(f.homeTeamId, table[0].teamId);
            Assert.AreEqual(2, table[0].points);
            Assert.AreEqual(1, table[0].won);
            Assert.AreEqual(1, table[1].lost);
            Assert.Greater(table[0].NetRunRate, 0f);
            Assert.Throws<InvalidOperationException>(() => tournament.RecordLeagueResult(f.fixtureId, Result(f.homeTeamId, f.awayTeamId, f.homeTeamId, 180, 160)));
        }

        [Test]
        public void AllOutInningsUseFullQuotaForNetRunRate()
        {
            var tournament = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var f = tournament.Fixtures[0];
            var result = Result(f.homeTeamId, f.awayTeamId, f.homeTeamId, 100, 80, 55, 60);
            result.firstInningsAllOut = true; result.secondInningsAllOut = true;
            tournament.RecordLeagueResult(f.fixtureId, result);
            var home = tournament.GetPointsTable().Find(x => x.teamId == f.homeTeamId);
            Assert.AreEqual(120, home.ballsFaced);
            Assert.AreEqual(120, home.ballsBowled);
        }

        [Test]
        public void PlayoffsCannotStartUntilEveryLeagueFixtureIsRecorded()
        {
            var t = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            Assert.Throws<InvalidOperationException>(() => t.GeneratePlayoffs());
        }

        [Test]
        public void PlayoffBracketAdvancesQualifierAndEliminatorWinnersToFinal()
        {
            var t = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            foreach (var f in t.Fixtures) t.RecordLeagueResult(f.fixtureId, Result(f.homeTeamId, f.awayTeamId, f.homeTeamId, 170, 150));
            t.GeneratePlayoffs();
            var q1 = t.GetFixture("Q1");
            var elim = t.GetFixture("ELIM");
            t.RecordPlayoffResult("Q1", Result(q1.homeTeamId, q1.awayTeamId, q1.homeTeamId, 180, 170));
            t.RecordPlayoffResult("ELIM", Result(elim.homeTeamId, elim.awayTeamId, elim.awayTeamId, 160, 161));
            var q2 = t.GetFixture("Q2");
            Assert.IsNotEmpty(q2.homeTeamId); Assert.IsNotEmpty(q2.awayTeamId);
            t.RecordPlayoffResult("Q2", Result(q2.homeTeamId, q2.awayTeamId, q2.homeTeamId, 170, 160));
            var final = t.GetFixture("FINAL");
            Assert.AreEqual(q1.homeTeamId, final.homeTeamId); Assert.AreEqual(q2.homeTeamId, final.awayTeamId);
            t.RecordPlayoffResult("FINAL", Result(final.homeTeamId, final.awayTeamId, final.awayTeamId, 150, 151));
            Assert.AreEqual(final.awayTeamId, t.ChampionTeamId);
        }

        [Test]
        public void SnapshotRoundTripPreservesFixturesAndPoints()
        {
            var t = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var f = t.Fixtures[0];
            t.RecordLeagueResult(f.fixtureId, Result(f.homeTeamId, f.awayTeamId, f.awayTeamId, 140, 141));
            var restored = TournamentService.FromSnapshot(t.ExportSnapshot());
            Assert.AreEqual(90, restored.Fixtures.Count);
            Assert.AreEqual(2, restored.GetPointsTable()[0].points);
            Assert.AreEqual(t.GetPointsTable()[0].teamId, restored.GetPointsTable()[0].teamId);
        }

        [Test]
        public void SnapshotRejectsDuplicateFixtureIds()
        {
            var s = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams()).ExportSnapshot();
            s.fixtures[1].fixtureId = s.fixtures[0].fixtureId;
            Assert.Throws<ArgumentException>(() => TournamentService.FromSnapshot(s));
        }

        [Test]
        public void FixtureResultRejectsWinnerContradictingScore()
        {
            var t = TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20, Teams());
            var f = t.Fixtures[0];
            Assert.Throws<ArgumentException>(() => t.RecordLeagueResult(f.fixtureId, Result(f.homeTeamId, f.awayTeamId, f.homeTeamId, 100, 120)));
        }
    }
}