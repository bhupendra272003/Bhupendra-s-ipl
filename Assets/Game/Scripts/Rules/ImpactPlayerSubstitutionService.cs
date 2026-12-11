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

    /// <summary>Owns both teams' Impact Player match state across an innings transition.</summary>
    [Serializable]
    public sealed class ImpactPlayerMatchTeamStates
    {
        public ImpactPlayerTeamState firstBattingTeam;
        public ImpactPlayerTeamState secondBattingTeam;
        public int activeInningsNumber;
        public bool IsConfigured => firstBattingTeam != null && secondBattingTeam != null;

        public bool Configure(ImpactPlayerTeamState first, ImpactPlayerTeamState second,
            string firstTeamId, string secondTeamId, IList<string> firstXI, IList<string> secondXI)
        {
            if (first == null || second == null || first == second ||
                string.IsNullOrWhiteSpace(firstTeamId) || string.IsNullOrWhiteSpace(secondTeamId) ||
                firstTeamId == secondTeamId || first.teamId != firstTeamId || second.teamId != secondTeamId ||
                !MatchesRoster(first, firstXI) || !MatchesRoster(second, secondXI)) return false;
            firstBattingTeam = first; secondBattingTeam = second; activeInningsNumber = 1;
            first.isBattingTeam = true; second.isBattingTeam = false;
            return true;
        }

        public bool BeginSecondInnings()
        {
            if (!IsConfigured || activeInningsNumber != 1) return false;
            if (secondBattingTeam.battersWhoHaveBatted == null) return false;
            activeInningsNumber = 2;
            firstBattingTeam.isBattingTeam = false; secondBattingTeam.isBattingTeam = true;
            secondBattingTeam.battersWhoHaveBatted.Clear();
            return true;
        }

        public bool ResetBattersForCurrentInnings(string teamId, IList<string> batterIds)
        {
            ImpactPlayerTeamState state;
            if (!TryGetTeamState(teamId, out state) || !state.isBattingTeam ||
                state.battersWhoHaveBatted == null || batterIds == null) return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in batterIds)
                if (string.IsNullOrWhiteSpace(id) || !state.playingXIPlayerIds.Contains(id) || !ids.Add(id)) return false;
            state.battersWhoHaveBatted.Clear();
            foreach (string id in batterIds) state.battersWhoHaveBatted.Add(id);
            return true;
        }

        public bool RecordBatterParticipation(string teamId, string playerId)
        {
            ImpactPlayerTeamState state;
            if (!TryGetTeamState(teamId, out state) || !state.isBattingTeam ||
                state.battersWhoHaveBatted == null || state.playingXIPlayerIds == null ||
                string.IsNullOrWhiteSpace(playerId) || !state.playingXIPlayerIds.Contains(playerId)) return false;
            if (!state.battersWhoHaveBatted.Contains(playerId)) state.battersWhoHaveBatted.Add(playerId);
            return true;
        }

        public bool TryGetTeamState(string teamId, out ImpactPlayerTeamState state)
        {
            state = null;
            if (!IsConfigured || string.IsNullOrWhiteSpace(teamId)) return false;
            if (firstBattingTeam.teamId == teamId) state = firstBattingTeam;
            else if (secondBattingTeam.teamId == teamId) state = secondBattingTeam;
            return state != null;
        }

        private static bool MatchesRoster(ImpactPlayerTeamState state, IList<string> expected)
        {
            if (state == null || state.playingXIPlayerIds == null || expected == null ||
                state.playingXIPlayerIds.Count != expected.Count) return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in expected)
                if (string.IsNullOrWhiteSpace(id) || !ids.Add(id)) return false;
            foreach (string id in state.playingXIPlayerIds)
                if (string.IsNullOrWhiteSpace(id) || !ids.Remove(id)) return false;
            return ids.Count == 0;
        }
    }

    public sealed class ImpactPlayerRequest
    {
        public PlayerRecord incomingPlayer;
        public PlayerRecord replacedPlayer;
        public string replacedPlayerId;
        public ImpactSubstitutionWindow window;
        public int inningsNumber = 1;
        // StartOfInnings: 0; wicket/retirement: 1-based over in progress; EndOfOver: over just completed.
        public int currentOverNumber;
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
            if (rules.minimumOversPerSide < 1 || rules.latestEntryOver < 1 ||
                rules.nominatedSubstituteLimit < 1 || rules.impactPlayersPerTeamPerMatch < 1 ||
                rules.overseasOnFieldLimit < 0 || rules.maximumBattersPerInnings < 1)
                return Reject("The Impact Player ruleset contains invalid limits.");
            if (request.oversPerSide < rules.minimumOversPerSide) return Reject("Impact Player is unavailable in this reduced-overs match.");
            if (request.inningsNumber < 1 || request.inningsNumber > 2 || request.currentOverNumber < 0 ||
                request.oversPerSide < 1 || request.currentOverNumber > request.oversPerSide)
                return Reject("The innings or over state is invalid.");
            if (state.impactPlayersUsed < 0 || state.impactPlayersUsed >= rules.impactPlayersPerTeamPerMatch)
                return Reject("This team has already used its Impact Player or the match state is invalid.");
            if (state.playingXIPlayerIds == null || state.nominatedSubstituteIds == null ||
                state.usedSubstituteIds == null || state.replacedPlayerIds == null || state.battersWhoHaveBatted == null)
                return Reject("The team match state is incomplete.");
            if (!HasUniqueNonEmptyIds(state.playingXIPlayerIds) ||
                !HasUniqueNonEmptyIds(state.nominatedSubstituteIds) ||
                !HasUniqueNonEmptyIds(state.usedSubstituteIds) ||
                !HasUniqueNonEmptyIds(state.replacedPlayerIds) ||
                !HasUniqueNonEmptyIds(state.battersWhoHaveBatted))
                return Reject("The team match state contains blank or duplicate player IDs.");
            if (state.nominatedSubstituteIds.Count > rules.nominatedSubstituteLimit)
                return Reject("The nominated substitute list exceeds the season limit.");
            if (state.overseasPlayersCurrentlyOnField < 0 || state.overseasPlayersInStartingXI < 0)
                return Reject("The overseas player counts are invalid.");
            if (request.incomingPlayer == null || string.IsNullOrWhiteSpace(request.incomingPlayer.playerId))
                return Reject("Select a valid nominated substitute.");
            if (!PlayerEligibilityPolicy.IsEligible(request.incomingPlayer.countryCode))
                return Reject("This player is not eligible under the IPL LEGENDS player policy.");
            string incomingId = request.incomingPlayer.playerId;
            if (!state.nominatedSubstituteIds.Contains(incomingId)) return Reject("The Impact Player must come from the nominated substitute list.");
            if (state.usedSubstituteIds.Contains(incomingId) || state.playingXIPlayerIds.Contains(incomingId))
                return Reject("This player has already participated in the match.");
            if (string.IsNullOrWhiteSpace(request.replacedPlayerId) ||
                !state.playingXIPlayerIds.Contains(request.replacedPlayerId) || request.replacedPlayerId == incomingId)
                return Reject("Choose a different current playing-XI member to replace.");
            if (request.replacedPlayer != null)
            {
                if (request.replacedPlayer.playerId != request.replacedPlayerId)
                    return Reject("The selected outgoing player record does not match the XI player ID.");
                bool actualOutgoingOverseas = PlayerEligibilityPolicy.CountsAsOverseas(request.replacedPlayer.countryCode);
                if (actualOutgoingOverseas != request.replacedPlayerIsOverseas)
                    return Reject("The outgoing player's overseas status does not match the roster record.");
            }
            if (rules.replacedPlayerCannotReturn && state.replacedPlayerIds.Contains(request.replacedPlayerId))
                return Reject("The selected player has already been replaced.");
            if (!IsAllowedWindow(request.window, request.currentOverNumber, rules.latestEntryOver))
                return Reject("Impact Player can only enter at an allowed match stoppage.");
            if (request.currentOverNumber > Math.Min(rules.latestEntryOver, request.oversPerSide))
                return Reject("The Impact Player entry deadline has passed.");
            if ((request.window == ImpactSubstitutionWindow.FallOfWicket ||
                 request.window == ImpactSubstitutionWindow.BatterRetired) && request.currentOverNumber < 1)
                return Reject("A wicket or retirement substitution must identify the over in progress.");
            if (request.window == ImpactSubstitutionWindow.EndOfOver &&
                request.currentOverNumber >= Math.Min(rules.latestEntryOver, request.oversPerSide))
                return Reject("The end-of-over substitution window has closed.");

            bool incomingOverseas = PlayerEligibilityPolicy.CountsAsOverseas(request.incomingPlayer.countryCode);
            if (incomingOverseas && rules.requiresFewerThanFourOverseasInStartingXIForOverseasImpact &&
                state.overseasPlayersInStartingXI >= rules.overseasOnFieldLimit)
                return Reject("An overseas Impact Player cannot be used when the starting XI already has the maximum overseas players.");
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

        private static bool HasUniqueNonEmptyIds(IList<string> ids)
        {
            if (ids == null) return false;
            var unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                if (string.IsNullOrWhiteSpace(id) || !unique.Add(id)) return false;
            return true;
        }

        private static bool IsAllowedWindow(ImpactSubstitutionWindow window, int currentOver, int latestEntryOver)
        {
            if (window == ImpactSubstitutionWindow.StartOfInnings) return currentOver == 0;
            if (window == ImpactSubstitutionWindow.EndOfOver) return currentOver >= 1 && currentOver < latestEntryOver;
            if (window == ImpactSubstitutionWindow.FallOfWicket || window == ImpactSubstitutionWindow.BatterRetired)
                return currentOver >= 1 && currentOver <= latestEntryOver;
            return false;
        }
        private static ImpactPlayerDecision Reject(string reason) =>
            new ImpactPlayerDecision { isAllowed = false, canBatInCurrentInnings = false,
                canBatWhenTeamBats = false, canBowlInCurrentInnings = false, reason = reason };
    }
}
