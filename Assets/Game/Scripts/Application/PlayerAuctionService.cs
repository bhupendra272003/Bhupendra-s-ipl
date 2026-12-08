using System;
using IPLLegends.Franchise;
using IPLLegends.Players;

namespace IPLLegends.Application
{
    /// <summary>Applies offline player-auction signings as validated purse/contract transactions.</summary>
    public static class PlayerAuctionService
    {
        public static bool TrySignPlayer(FranchiseRecord franchise, PlayerRecord player,
            long bidAmount, int contractSeasons, out string error)
        {
            error = null;
            if (franchise == null || franchise.finance == null)
                return Fail("A valid franchise finance record is required.", out error);
            if (player == null || string.IsNullOrWhiteSpace(player.playerId) ||
                string.IsNullOrWhiteSpace(player.displayName))
                return Fail("A valid player record is required.", out error);
            if (bidAmount <= 0) return Fail("Bid amount must be greater than zero.", out error);
            if (contractSeasons < 1 || contractSeasons > 5)
                return Fail("Player contracts must be between one and five seasons.", out error);
            player.contract = player.contract ?? new PlayerContract();
            if (player.contract.status == PlayerContractStatus.Active)
                return Fail("The player already has an active franchise contract.", out error);
            if (bidAmount > franchise.finance.playerPurse)
                return Fail("The bid exceeds the remaining player purse.", out error);

            // Commit both sides only after every validation has passed.
            PlayerContract contract = PlayerContract.Create(franchise.franchiseId, bidAmount, contractSeasons);
            franchise.finance.playerPurse -= bidAmount;
            player.contract = contract;
            return true;
        }

        public static bool TryReleasePlayer(FranchiseRecord franchise, PlayerRecord player, out string error)
        {
            error = null;
            if (franchise == null || franchise.finance == null || player == null || player.contract == null)
                return Fail("Franchise, finance and player contract records are required.", out error);
            if (player.contract.status != PlayerContractStatus.Active ||
                player.contract.franchiseId != franchise.franchiseId)
                return Fail("The player is not contracted to this franchise.", out error);

            player.contract.status = PlayerContractStatus.Released;
            player.contract.franchiseId = string.Empty;
            return true;
        }

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
