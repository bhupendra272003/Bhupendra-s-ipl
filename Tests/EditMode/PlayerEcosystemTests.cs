using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Players;

namespace IPLLegends.Tests
{
    public sealed class PlayerEcosystemTests
    {
        [Test]
        public void PlayerFactoryNormalizesCountryCodeAndCreatesDefaults()
        {
            PlayerRecord player = PlayerRecord.Create("  Aarav  ", "irl", "Ireland", 23, PlayerRole.Batter);
            Assert.AreEqual("Aarav", player.displayName);
            Assert.AreEqual("IRL", player.countryCode);
            Assert.NotNull(player.attributes);
            Assert.NotNull(player.condition);
            Assert.AreEqual(PlayerContractStatus.Unsigned, player.contract.status);
        }

        [Test]
        public void AttributeAndConditionValuesAreClamped()
        {
            var player = PlayerRecord.Create("Aarav", "IND", "India", 23, PlayerRole.Batter);
            player.attributes.batting = 140;
            player.attributes.power = -10;
            player.condition.fatigue = 150;
            player.condition.form = -5;
            player.Normalize();
            Assert.AreEqual(100, player.attributes.batting);
            Assert.AreEqual(0, player.attributes.power);
            Assert.AreEqual(100, player.condition.fatigue);
            Assert.AreEqual(0, player.condition.form);
        }

        [Test]
        public void AssociateCountryPlayerCountsAsOverseas()
        {
            var players = new List<PlayerRecord>
            {
                PlayerRecord.Create("Aarav", "IND", "India", 23, PlayerRole.Batter),
                PlayerRecord.Create("Noah", "NAM", "Namibia", 25, PlayerRole.Bowler)
            };
            var result = PlayerRegistrationValidator.Validate(players, 25, 8);
            Assert.IsTrue(result.IsValid);
            Assert.AreEqual(1, result.OverseasCount);
        }

        [Test]
        public void PakistanAndBangladeshRemainBlockedByCustomPolicy()
        {
            var players = new List<PlayerRecord>
            {
                PlayerRecord.Create("Player A", "PAK", "Pakistan", 25, PlayerRole.Batter)
            };
            Assert.IsFalse(PlayerRegistrationValidator.Validate(players, 25, 8).IsValid);
            players[0].countryCode = "BAN";
            Assert.IsFalse(PlayerRegistrationValidator.Validate(players, 25, 8).IsValid);
        }

        [Test]
        public void DuplicateIdsAndOverseasLimitAreRejected()
        {
            var first = PlayerRecord.Create("A", "IND", "India", 22, PlayerRole.Batter);
            var second = PlayerRecord.Create("B", "USA", "United States", 24, PlayerRole.Bowler);
            second.playerId = first.playerId;
            var result = PlayerRegistrationValidator.Validate(new[] { first, second }, 25, 0);
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.Errors.Exists(x => x.Contains("Duplicate player ID")));
            Assert.IsTrue(result.Errors.Exists(x => x.Contains("overseas-player limit")));
        }

        [Test]
        public void RoleRatingUsesRoleSpecificAttributes()
        {
            var batter = PlayerRecord.Create("Batter", "IND", "India", 24, PlayerRole.Batter);
            var bowler = PlayerRecord.Create("Bowler", "IND", "India", 24, PlayerRole.Bowler);
            batter.attributes.batting = 95;
            batter.attributes.bowling = 20;
            bowler.attributes.batting = 20;
            bowler.attributes.bowling = 95;
            bowler.attributes.accuracy = 95;
            bowler.attributes.pace = 95;
            bowler.attributes.swing = 95;
            bowler.attributes.spin = 95;
            bowler.attributes.fielding = 95;
            bowler.attributes.temperament = 95;
            Assert.AreEqual(64, PlayerRatingCalculator.Calculate(batter));
            Assert.AreEqual(95, PlayerRatingCalculator.Calculate(bowler));
            Assert.Greater(PlayerRatingCalculator.Calculate(bowler), PlayerRatingCalculator.Calculate(batter));
        }

        [Test]
        public void ContractFactoryCreatesActiveFranchiseContract()
        {
            PlayerContract contract = PlayerContract.Create("franchise-1", 12000000, 2);
            Assert.IsTrue(contract.IsActive);
            Assert.AreEqual(2, contract.seasonsRemaining);
            Assert.AreEqual(12000000, contract.salary);
        }
    }
}