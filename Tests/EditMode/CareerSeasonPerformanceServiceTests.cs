using System;
using System.IO;
using NUnit.Framework;
using IPLLegends.Application;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class CareerSeasonPerformanceServiceTests
    {
        private string directory;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "IPL_LEGENDS_SEASON_SERVICE_" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [Test]
        public void CareerServiceRestoresAndPersistsSeasonLedger()
        {
            var saves = new CareerSaveService(directory);
            var branding = new FranchiseBranding
            {
                franchiseName = "Udaipur Royals", shortName = "UDR", city = "Udaipur",
                primaryColor = "#142B52", secondaryColor = "#F5B83D",
                homeGroundId = "sawai-mansingh", homeGroundName = "Sawai Mansingh"
            };
            var franchise = FranchiseService.CreateFranchise(branding, 1000000, 700000, 100000);
            var career = saves.CreateCareer("Season Ledger", GameMode.FranchiseAuction, "IPL-2026", franchise);

            var ledger = CareerSeasonPerformanceService.Restore(career);
            ledger.BeginMatch("match-season-01");
            ledger.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "player-01", bowlerId = "bowler-01", batterRuns = 4
            }, "UDR", "RIV");
            ledger.EndInnings("player-01", null);

            CareerSeasonPerformanceService.Persist(career, ledger, saves);
            var loaded = saves.LoadCareer(career.careerId);
            var restored = CareerSeasonPerformanceService.Restore(loaded);
            Assert.AreEqual(4, restored.GetTournamentPlayerTotals().Find(p => p.playerId == "player-01").runs);
            Assert.Throws<InvalidOperationException>(() => restored.BeginMatch("match-season-01"));
        }
    }
}