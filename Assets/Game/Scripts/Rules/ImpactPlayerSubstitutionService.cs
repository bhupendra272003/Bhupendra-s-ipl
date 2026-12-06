using System;
using System.Collections.Generic;
using IPLLegends.Players;

namespace IPLLegends.Rules
{
    public enum ImpactSubstitutionWindow { StartOfInnings, EndOfOver, FallOfWicket, BatterRetired }

    [Serializable]
    public sealed class ImpactPlayerRuleset
    {
        public string rulesetId = "ipl-impact-2025-27";
        public bool enabled = true;
        public int nominatedSubstituteLimit = 5;
        public int impactPlayersPerTeamPerMatch = 1;
        public int latestEntryOver = 14;
        public int minimumOversPerSide = 10;
        public int overseasOnFieldLimit = 4;
        public int maximumBattersPerInnings = 11;
        public bool requiresFewerThanFourOverseasInStartingXIForOverseasImpact = true;
        public bool replacedPlayerCannotReturn = true;
    }

    [Serializable]
    public sealed class ImpactPlayerTeamState
    {
        public string teamId;
        public List<string> playingXIPlayerIds = new List<string>();
        public List<string> nominatedSubstituteIds = new List<string>();
        public List<string> usedSubstituteIds = new List<string>();
        public List<string> replacedPlayerIds = new List<string>();
        public List<string> battersWhoHaveBatted = new List<string>();
        public int overseasPlayersInStartingXI;
        public int overseasPlayersCurrentlyOnField;
        public int impactPlayersUsed;
        public bool isBattingTeam;
    }

    public sealed class ImpactPlayerRequest
    {
        public PlayerRecord incomingPlayer;
        public string replacedPlayerId;
        public ImpactSubstitutionWindow window;
        public int inningsNumber = 1;
        // StartOfInnings: 0; wicket/retirement: 1-based over in progress; EndOfOver: over just completed.\n        public int currentOverNumber;
        public int oversPerSide;
        public bool replacedPlayerIsOverseas;
    }

    public sealed class ImpactPlayerDecision
    {
        public bool isAllowed;
        public bool canBatInCurrentInnings;
        public bool canBatWhenTeamBats;
        public bool canBowlInCurrentInnings;
        public string reason;
    }

    /// <summary>
    /// Validates the IPL-style Impact Player substitution. All season-specific values are data-driven.
    /// The match coordinator must apply an approved decision at the appropriate dead-ball boundary.
    /// </summary>
    public static class ImpactPlayerSubstitutionService
    {
        public static ImpactPlayerDecision Validate(ImpactPlayerRuleset rules, ImpactPlayerTeamState state,
            ImpactPlayerRequest request)
        {
            if (rules == null || state == null || request == null) return Reject("Rules, team state and request are required.");
            if (!rules.enabled) return Reject("Impact Player is disabled in this season ruleset.");
            if (request.oversPerSide < rules.minimumOversPerSide) return Reject("Impact Player is unavailable in this reduced-overs match.");
            if (request.inningsNumber < 1 || request.inningsNumber > 2 || request.currentOverNumber < 0 || request.oversPerSide < 1)
                return Reject("The innings or over state is invalid.");
            if (rules.nominatedSubstituteLimit < 1 || rules.impactPlayersPerTeamPerMatch < 1 ||
                rules.overseasOnFieldLimit < 0 || rules.maximumBattersPerInnings < 1)
                return Reject("The Impact Player ruleset contains invalid limits.");
            if (state.impactPlayersUsed >= rules.impactPlayersPerTeamPerMatch) return Reject("This team has already used its Impact Player.");
            if (state.playingXIPlayerIds == null || state.nominatedSubstituteIds == null ||
                state.usedSubstituteIds == null || state.replacedPlayerIds == null || state.battersWhoHaveBatted == null)
                return Reject("The team match state is incomplete.");
            if (state.nominatedSubstituteIds.Count > rules.nominatedSubstituteLimit)
                return Reject("The nominated substitute list exceeds the season limit.");
            if (request.incomingPlayer == null || string.IsNullOrWhiteSpace(request.incomingPlayer.playerId))
                return Reject("Select a valid nominated substitute.");
            if (!PlayerEligibilityPolicy.IsEligible(request.incomingPlayer.countryCode))
                return Reject("This player is not eligible under the IPL LEGENDS player policy.");
            string incomingId = request.incomingPlayer.playerId;
            if (!state.nominatedSubstituteIds.Contains(incomingId)) return Reject("The Impact Player must come from the nominated substitute list.");
            if (state.usedSubstituteIds.Contains(incomingId) || state.playingXIPlayerIds.Contains(incomingId))
                return Reject("This player has already participated in the match.");
            if (string.IsNullOrWhiteSpace(request.replacedPlayerId) ||
                !state.playingXIPlayerIds.Contains(request.replacedPlayerId))
                return Reject("Choose a current playing-XI member to replace.");
            if (rules.replacedPlayerCannotReturn && state.replacedPlayerIds.Contains(request.replacedPlayerId))
                return Reject("The selected player has already been replaced.");
            if (!IsAllowedWindow(request.window, request.currentOverNumber, rules.latestEntryOver))
                return Reject("Impact Player can only enter at an allowed match stoppage.");
            if (request.currentOverNumber > Math.Min(rules.latestEntryOver, request.oversPerSide))
                return Reject("The Impact Player entry deadline has passed.");

            bool incomingOverseas = PlayerEligibilityPolicy.CountsAsOverseas(request.incomingPlayer.countryCode);
            if (incomingOverseas && rules.requiresFewerThanFourOverseasInStartingXIForOverseasImpact &&
                state.overseasPlayersInStartingXI >= rules.overseasOnFieldLimit)
                return Reject("An overseas Impact Player cannot be used when the starting XI already has the maximum overseas players.");
            if (state.overseasPlayersCurrentlyOnField < 0 || state.overseasPlayersInStartingXI < 0)
                return Reject("The overseas player counts are invalid.");
            int projectedOverseasOnField = state.overseasPlayersCurrentlyOnField -
                (request.replacedPlayerIsOverseas ? 1 : 0) + (incomingOverseas ? 1 : 0);
            if (projectedOverseasOnField > rules.overseasOnFieldLimit)
                return Reject("This substitution would exceed the overseas players on-field limit.");

            bool replacedHasBatted = state.battersWhoHaveBatted.Contains(request.replacedPlayerId);
            bool canBatWhenTeamBats = !replacedHasBatted &&
                state.battersWhoHaveBatted.Count < rules.maximumBattersPerInnings;
            bool canBat = state.isBattingTeam && canBatWhenTeamBats;
            return new ImpactPlayerDecision
            {
                isAllowed = true,
                canBatInCurrentInnings = canBat,
                canBatWhenTeamBats = canBatWhenTeamBats,
                canBowlInCurrentInnings = !state.isBattingTeam,
                reason = canBat ? "Valid Impact Player substitution. Incoming player may bat." :
                    state.isBattingTeam ? "Valid substitution. The incoming player cannot bat because the replaced player has already batted or the innings batting limit is reached." :
                    "Valid substitution. Incoming player may bowl their full season-ruleset quota."
            };
        }

        public static bool Apply(ImpactPlayerRuleset rules, ImpactPlayerTeamState state,
            ImpactPlayerRequest request, out ImpactPlayerDecision decision)
        {
            decision = Validate(rules, state, request);
            if (!decision.isAllowed) return false;
            state.playingXIPlayerIds.Remove(request.replacedPlayerId);
            state.playingXIPlayerIds.Add(request.incomingPlayer.playerId);
            state.replacedPlayerIds.Add(request.replacedPlayerId);
            state.usedSubstituteIds.Add(request.incomingPlayer.playerId);
            state.impactPlayersUsed++;
            state.overseasPlayersCurrentlyOnField -= request.replacedPlayerIsOverseas ? 1 : 0;
            state.overseasPlayersCurrentlyOnField += PlayerEligibilityPolicy.CountsAsOverseas(request.incomingPlayer.countryCode) ? 1 : 0;
            return true;
        }

        private static bool IsAllowedWindow(ImpactSubstitutionWindow window, int currentOver, int latestEntryOver)
        {
            if (window == ImpactSubstitutionWindow.StartOfInnings) return currentOver == 0;
            if (window == ImpactSubstitutionWindow.EndOfOver) return currentOver >= 1 && currentOver < latestEntryOver;
            if (window == ImpactSubstitutionWindow.FallOfWicket || window == ImpactSubstitutionWindow.BatterRetired)
                return currentOver >= 0;
            return false;
        }
        private static ImpactPlayerDecision Reject(string reason) =>
            new ImpactPlayerDecision { isAllowed = false, canBatInCurrentInnings = false,
                canBatWhenTeamBats = false, canBowlInCurrentInnings = false, reason = reason };
    }
}
