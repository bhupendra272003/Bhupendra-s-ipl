using NUnit.Framework;
using IPLLegends.Application;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Tests
{
    public sealed class CareerEconomyProgressionTests
    {
        [Test]
        public void AuctionSigningConsumesPurseAndCreatesActiveContract()
        {
            FranchiseRecord franchise = CreateFranchise();
            PlayerRecord player = PlayerRecord.Create("Auction Player", "IND", "India", 24, PlayerRole.AllRounder);
            Assert.IsTrue(PlayerAuctionService.TrySignPlayer(franchise, player, 250, 2, out string error), error);
            Assert.AreEqual(750, franchise.finance.playerPurse);
            Assert.AreEqual(PlayerContractStatus.Active, player.contract.status);
            Assert.AreEqual(franchise.franchiseId, player.contract.franchiseId);
        }

        [Test]
        public void AuctionRejectsBidAboveRemainingPurseWithoutMutation()
        {
            FranchiseRecord franchise = CreateFranchise();
            PlayerRecord player = PlayerRecord.Create("Auction Player", "IND", "India", 24, PlayerRole.Batter);
            Assert.IsFalse(PlayerAuctionService.TrySignPlayer(franchise, player, 1500, 2, out _));
            Assert.AreEqual(1000, franchise.finance.playerPurse);
            Assert.AreEqual(PlayerContractStatus.Unsigned, player.contract.status);
        }

        [Test]
        public void SeasonAdvanceExpiresContractsAndRestoresCondition()
        {
            FranchiseRecord franchise = CreateFranchise();
            CareerSave career = CareerSave.Create("Test Career", GameMode.FranchiseAuction, "S1", franchise);
            PlayerRecord player = PlayerRecord.Create("Season Player", "IND", "India", 24, PlayerRole.Batter);
            player.contract = PlayerContract.Create(franchise.franchiseId, 200, 1);
            player.condition.fitness = 60;
            player.condition.fatigue = 70;
            career.squad.Add(player);
            SeasonAdvanceResult result = CareerSeasonProgressionService.AdvanceSeason(career, career.currentSeasonNumber);
            Assert.AreEqual(2, career.currentSeasonNumber);
            Assert.AreEqual(25, player.age);
            Assert.AreEqual(80, player.condition.fitness);
            Assert.AreEqual(40, player.condition.fatigue);
            Assert.AreEqual(PlayerContractStatus.Expired, player.contract.status);
            Assert.Contains(player.playerId, result.ExpiredPlayerContracts);
        }

        [Test]
        public void SeasonAdvanceCannotBeAppliedTwiceToTheSameSeason()
        {
            FranchiseRecord franchise = CreateFranchise();
            CareerSave career = CareerSave.Create("Test Career", GameMode.FranchiseAuction, "S1", franchise);
            PlayerRecord player = PlayerRecord.Create("Season Player", "IND", "India", 24, PlayerRole.Batter);
            player.contract = PlayerContract.Create(franchise.franchiseId, 200, 3);
            career.squad.Add(player);

            CareerSeasonProgressionService.AdvanceSeason(career, career.currentSeasonNumber);
            Assert.AreEqual(25, player.age);
            Assert.AreEqual(2, player.contract.seasonsRemaining);

            Assert.Throws<System.InvalidOperationException>(
                () => CareerSeasonProgressionService.AdvanceSeason(career, 1));
            Assert.AreEqual(2, career.currentSeasonNumber);
            Assert.AreEqual(25, player.age);
            Assert.AreEqual(2, player.contract.seasonsRemaining);

            CareerSeasonProgressionService.AdvanceSeason(career, 2);
            Assert.AreEqual(3, career.currentSeasonNumber);
            Assert.AreEqual(26, player.age);
            Assert.AreEqual(1, player.contract.seasonsRemaining);
        }

        private static FranchiseRecord CreateFranchise()
        {
            var branding = new FranchiseBranding
            {
                franchiseName = "Test Franchise", shortName = "TST", city = "Udaipur",
                homeGroundId = "test-ground", homeGroundName = "Test Ground",
                primaryColor = "#112233", secondaryColor = "#DDAA44"
            };
            return FranchiseService.CreateFranchise(branding, 10000, 1000, 1000);
        }
    }
}
