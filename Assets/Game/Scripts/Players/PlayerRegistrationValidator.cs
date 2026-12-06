using System;
using System.Collections.Generic;
using System.Linq;

namespace IPLLegends.Players
{
    public sealed class PlayerRegistrationResult
    {
        public bool IsValid => Errors.Count == 0;
        public int SquadSize { get; internal set; }
        public int OverseasCount { get; internal set; }
        public List<string> Errors { get; } = new List<string>();
    }

    /// <summary>Validates a franchise squad against configurable selected-season limits.</summary>
    public static class PlayerRegistrationValidator
    {
        public static PlayerRegistrationResult Validate(IEnumerable<PlayerRecord> players,
            int maximumSquadSize, int maximumOverseasPlayers, string domesticCountryCode = "IND")
        {
            var result = new PlayerRegistrationResult();
            if (players == null) { result.Errors.Add("Player list is missing."); return result; }
            if (maximumSquadSize < 1) result.Errors.Add("Maximum squad size must be positive.");
            if (maximumOverseasPlayers < 0) result.Errors.Add("Maximum overseas count cannot be negative.");

            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (PlayerRecord player in players)
            {
                if (player == null) { result.Errors.Add("Squad contains an empty player record."); continue; }
                result.SquadSize++;
                if (string.IsNullOrWhiteSpace(player.playerId))
                    result.Errors.Add("A player is missing a unique player ID.");
                else if (!seenIds.Add(player.playerId.Trim()))
                    result.Errors.Add("Duplicate player ID: " + player.playerId.Trim());
                if (string.IsNullOrWhiteSpace(player.displayName))
                    result.Errors.Add("A player is missing a display name.");
                if (!PlayerEligibilityPolicy.IsEligible(player.countryCode))
                    result.Errors.Add("Player " + player.displayName + " has a blocked or missing country code.");
                else if (PlayerEligibilityPolicy.CountsAsOverseas(player.countryCode, domesticCountryCode))
                    result.OverseasCount++;
                if (player.age < 16 || player.age > 50)
                    result.Errors.Add("Player " + player.displayName + " has an invalid age.");
                if (player.contract != null && player.contract.status == PlayerContractStatus.Active &&
                    player.contract.salary < 0)
                    result.Errors.Add("Player " + player.displayName + " has a negative contract salary.");
            }
            if (result.SquadSize > maximumSquadSize)
                result.Errors.Add("Squad exceeds the maximum size of " + maximumSquadSize + ".");
            if (result.OverseasCount > maximumOverseasPlayers)
                result.Errors.Add("Squad exceeds the overseas-player limit of " + maximumOverseasPlayers + ".");
            return result;
        }
    }
}