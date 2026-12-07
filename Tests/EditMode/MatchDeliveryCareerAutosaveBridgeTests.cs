using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class MatchDeliveryCareerAutosaveBridgeTests
    {
        private string directory;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "IPL_LEGENDS_MATCH_AUTOSAVE_" + Guid.NewGuid().ToString("N"));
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
            return saves.CreateCareer("Match Autosave Test", GameMode.FranchiseAuction, "IPL-2026", franchise);
        }

        [Test]
        public void AcceptedDeliveriesAndCompletedMatchAreAutosavedIntoCareer()
        {
            var saves = new CareerSaveService(directory);
            CareerSave career = CreateCareer(saves);
            var session = new MatchSessionCoordinator("match-autosave-01", "CSK", "DC", "CSK", 5, 1);
            session.Start();

            using (var autosave = new MatchDeliveryCareerAutosaveBridge(saves, career, session))
            {
                session.RegisterDelivery(new DeliveryOutcome
                {
                    strikerId = "batter-1", bowlerId = "bowler-1",
                    isWicket = true, wicketKind = WicketKind.Bowled, dismissedPlayerId = "batter-1"
                }, "batter-2", "delivery-first-innings");

                Assert.IsTrue(autosave.LastSaveSucceeded, autosave.LastSaveError);
                CareerSave afterWicket = saves.LoadCareer(career.careerId);
                Assert.AreEqual("delivery-first-innings", afterWicket.latestMatchDelivery.deliveryId);
                Assert.AreEqual(1, afterWicket.latestMatchDelivery.score.wickets);
                Assert.AreEqual("match-autosave-01", afterWicket.latestMatchDelivery.matchId);

                session.CloseInnings("batter-1", "batter-2");
                session.StartSecondInnings();
                session.RegisterDelivery(new DeliveryOutcome
                {
                    strikerId = "batter-3", bowlerId = "bowler-2", batterRuns = 1
                }, "batter-4", "delivery-second-innings");
                session.CloseInnings("batter-3", "batter-4");

                Assert.IsTrue(autosave.LastSaveSucceeded, autosave.LastSaveError);
                Assert.IsNotNull(session.Result);
            }

            CareerSave completed = saves.LoadCareer(career.careerId);
            Assert.AreEqual("delivery-second-innings", completed.latestMatchDelivery.deliveryId);
            Assert.IsNotNull(completed.latestMatchResult);
            Assert.AreEqual("match-autosave-01", completed.latestMatchResult.matchId);
            Assert.AreEqual(MatchResultType.SecondBattingTeamWonByWickets, completed.latestMatchResult.resultType);
            var restoredLedger = IPLLegends.Players.PlayerPerformanceLedger.FromSnapshot(completed.seasonPerformance);
            Assert.AreEqual(1, restoredLedger.GetPlayerMatchHistory("batter-3").Count);
        }

        [Test]
        public void DisposedBridgeDoesNotAutosaveLaterDeliveries()
        {
            var saves = new CareerSaveService(directory);
            CareerSave career = CreateCareer(saves);
            var session = new MatchSessionCoordinator("match-autosave-02", "CSK", "DC", "CSK", 5);
            session.Start();
            var autosave = new MatchDeliveryCareerAutosaveBridge(saves, career, session);
            autosave.Dispose();

            session.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "batter-1", bowlerId = "bowler-1"
            }, "batter-2", "delivery-after-dispose");

            CareerSave loaded = saves.LoadCareer(career.careerId);
            Assert.IsNull(loaded.latestMatchDelivery);
        }
    }
}
