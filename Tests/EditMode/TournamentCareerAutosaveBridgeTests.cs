using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Rules;
using IPLLegends.Tournament;

namespace IPLLegends.Tests
{
    public sealed class TournamentCareerAutosaveBridgeTests
    {
        private string directory;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "IPL_LEGENDS_AUTOSAVE_" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        private CareerSave CreateCareer(CareerSaveService saves)
        {
            var branding = new FranchiseBranding
            {
                franchiseName = "Udaipur Royals", shortName = "UDR", city = "Udaipur",
                primaryColor = "#142B52", secondaryColor = "#F5B83D",
                homeGroundId = "udaipur-arena", homeGroundName = "Udaipur Arena"
            };
            var franchise = FranchiseService.CreateFranchise(branding, 1000000, 700000, 100000);
            return saves.CreateCareer("Autosave Test", GameMode.FranchiseAuction, "IPL-2026", franchise);
        }

        private static TournamentService NewTournament()
        {
            return TournamentService.CreateDoubleRoundRobin("IPL-2026", 2026, 20,
                new List<string> { "CSK", "DC", "GT", "KKR", "LSG", "MI", "PBKS", "RR", "RCB", "SRH" });
        }

        private static MatchResult Result(string matchId, string first, string second, string winner)
        {
            return new MatchResult
            {
                matchId = matchId, firstBattingTeamId = first, secondBattingTeamId = second,
                winnerTeamId = winner, oversPerSide = 20, firstInningsRuns = 180,
                secondInningsRuns = 160, firstInningsLegalBalls = 120, secondInningsLegalBalls = 110,
                resultType = MatchResultType.FirstBattingTeamWonByRuns
            };
        }

        [Test]
        public void RecordedFixtureIsAutomaticallyPersistedIntoCareerSave()
        {
            var saves = new CareerSaveService(directory);
            var career = CreateCareer(saves);
            var tournament = NewTournament();
            var matches = new TournamentMatchResultCoordinator(tournament);
            using (var autosave = new TournamentCareerAutosaveBridge(saves, career, tournament, matches))
            {
                var fixture = tournament.Fixtures[0];
                matches.BeginMatch(fixture.fixtureId, "match-auto-01");
                matches.RecordResult(Result("match-auto-01", fixture.homeTeamId, fixture.awayTeamId, fixture.homeTeamId));
                Assert.IsTrue(autosave.LastSaveSucceeded);
                Assert.IsNull(autosave.LastSaveError);
                Assert.Greater(autosave.LastSavedUtcTicks, 0);
            }

            var loaded = saves.LoadCareer(career.careerId);
            Assert.AreEqual(90, loaded.tournament.fixtures.Count);
            var restored = TournamentService.FromSnapshot(loaded.tournament);
            Assert.AreEqual(TournamentFixtureStatus.Completed, restored.GetFixture("L1-R1-M1").status);
            Assert.AreEqual(2, restored.GetPointsTable().Find(x => x.teamId == "CSK").points);
        }

        [Test]
        public void SharedSeasonPerformanceLedgerIsSavedAlongsideTournamentSnapshot()
        {
            var saves = new CareerSaveService(directory);
            var career = CreateCareer(saves);
            var tournament = NewTournament();
            var matches = new TournamentMatchResultCoordinator(tournament);
            var ledger = new IPLLegends.Players.PlayerPerformanceLedger();
            ledger.BeginMatch("match-performance-01");
            ledger.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "batter-01", bowlerId = "bowler-01", batterRuns = 4
            }, "CSK", "DC");
            ledger.EndInnings("batter-01", "non-striker-01");

            using (var autosave = new TournamentCareerAutosaveBridge(saves, career, tournament, matches, ledger))
            {
                var fixture = tournament.Fixtures[0];
                matches.BeginMatch(fixture.fixtureId, "match-performance-01");
                matches.RecordResult(Result("match-performance-01", fixture.homeTeamId,
                    fixture.awayTeamId, fixture.homeTeamId));
                Assert.IsTrue(autosave.LastSaveSucceeded);
            }

            var loaded = saves.LoadCareer(career.careerId);
            var restoredLedger = IPLLegends.Players.PlayerPerformanceLedger.FromSnapshot(loaded.seasonPerformance);
            var history = restoredLedger.GetPlayerMatchHistory("batter-01");
            Assert.AreEqual(1, history.Count);
            Assert.AreEqual(4, history[0].runs);
            Assert.AreEqual(1, history[0].notOuts);
        }

        [Test]
        public void LeagueNoResultIsAlsoPersistedAutomatically()
        {
            var saves = new CareerSaveService(directory);
            var career = CreateCareer(saves);
            var tournament = NewTournament();
            var matches = new TournamentMatchResultCoordinator(tournament);
            using (var autosave = new TournamentCareerAutosaveBridge(saves, career, tournament, matches))
            {
                var fixture = tournament.Fixtures[0];
                matches.SelectFixture(fixture.fixtureId);
                matches.RecordNoResult();
                Assert.IsTrue(autosave.LastSaveSucceeded);
            }

            var loaded = saves.LoadCareer(career.careerId);
            var restored = TournamentService.FromSnapshot(loaded.tournament);
            Assert.AreEqual(TournamentFixtureStatus.NoResult, restored.GetFixture("L1-R1-M1").status);
            Assert.AreEqual(1, restored.GetPointsTable().Find(x => x.teamId == "CSK").points);
        }

        [Test]
        public void FailedDiskSaveIsReportedAndDoesNotClaimSuccess()
        {
            var saves = new CareerSaveService(directory);
            var career = CreateCareer(saves);
            var tournament = NewTournament();
            var matches = new TournamentMatchResultCoordinator(tournament);
            using (var autosave = new TournamentCareerAutosaveBridge(saves, career, tournament, matches))
            {
                career.franchise.branding = null;
                Assert.IsFalse(autosave.TrySaveNow());
                Assert.IsFalse(autosave.LastSaveSucceeded);
                Assert.IsNotEmpty(autosave.LastSaveError);
            }
            Assert.IsNotNull(saves.LoadCareer(career.careerId));
        }

        [Test]
        public void DisposedAutosaveBridgeStopsListeningToMatchResults()
        {
            var saves = new CareerSaveService(directory);
            var career = CreateCareer(saves);
            var tournament = NewTournament();
            var matches = new TournamentMatchResultCoordinator(tournament);
            var autosave = new TournamentCareerAutosaveBridge(saves, career, tournament, matches);
            autosave.Dispose();

            var fixture = tournament.Fixtures[0];
            matches.BeginMatch(fixture.fixtureId, "match-after-dispose");
            matches.RecordResult(Result("match-after-dispose", fixture.homeTeamId, fixture.awayTeamId, fixture.homeTeamId));

            var loaded = saves.LoadCareer(career.careerId);
            Assert.AreEqual(TournamentFixtureStatus.Scheduled,
                TournamentService.FromSnapshot(loaded.tournament).GetFixture("L1-R1-M1").status);
        }
    }
}