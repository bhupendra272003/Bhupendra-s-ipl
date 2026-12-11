using NUnit.Framework;
using IPLLegends.Franchise;
using IPLLegends.Tournament;

namespace IPLLegends.Tests
{
    public sealed class TournamentRewardLedgerTests
    {
        [Test]
        public void FranchisePrizeIsCreditedOnlyOnceAndSurvivesRestore()
        {
            var franchise = FranchiseRecord.Create(new FranchiseBranding(), FranchiseFinance.Create(1000, 200, 100), FranchiseAcquisitionType.Created);
            var ledger = new TournamentRewardLedger();

            Assert.IsTrue(ledger.TryCreditFranchise(franchise, "CSK", "season-2026:champion:CSK", "season-2026",
                "2026", TournamentRewardType.ChampionPrize, 500));
            Assert.IsFalse(ledger.TryCreditFranchise(franchise, "CSK", "season-2026:champion:CSK", "season-2026",
                "2026", TournamentRewardType.ChampionPrize, 500));
            Assert.AreEqual(500, franchise.finance.tournamentPrizeEarnings);
            Assert.AreEqual(1, ledger.Transactions.Count);

            var restored = TournamentRewardLedger.FromSnapshot(ledger.ExportSnapshot());
            Assert.IsFalse(restored.TryCreditFranchise(franchise, "CSK", "season-2026:champion:CSK", "season-2026",
                "2026", TournamentRewardType.ChampionPrize, 500));
            Assert.AreEqual(500, franchise.finance.tournamentPrizeEarnings);
        }

        [Test]
        public void PlayerAwardCreatesOneStableTrophyRecordAcrossRestore()
        {
            var ledger = new TournamentRewardLedger();
            Assert.IsTrue(ledger.TryRecordPlayerAward("season-2026:orange-cap:player-7", "season-2026",
                "2026", "player-7", "franchise-1", TournamentRewardType.OrangeCap, 50));
            Assert.IsFalse(ledger.TryRecordPlayerAward("season-2026:orange-cap:player-7", "season-2026",
                "2026", "player-7", "franchise-1", TournamentRewardType.OrangeCap, 50));

            var restored = TournamentRewardLedger.FromSnapshot(ledger.ExportSnapshot());
            Assert.AreEqual(1, restored.PlayerTrophies.Count);
            Assert.AreEqual("player-7", restored.PlayerTrophies[0].playerId);
            Assert.AreEqual("franchise-1", restored.PlayerTrophies[0].franchiseIdAtAward);
            Assert.IsFalse(restored.TryRecordPlayerAward("season-2026:orange-cap:player-7", "season-2026",
                "2026", "player-7", "franchise-1", TournamentRewardType.OrangeCap, 50));
        }

        [Test]
        public void RewardProfileRejectsNegativeOrUnsupportedValues()
        {
            var profile = new TournamentRewardProfile { championPrize = -1 };
            Assert.Throws<System.ArgumentOutOfRangeException>(() => profile.Validate());
            profile.championPrize = 100;
            profile.schemaVersion = 99;
            Assert.Throws<System.ArgumentException>(() => profile.Validate());
        }
    }
}