using System;

namespace IPLLegends.Rules
{
    /// <summary>Only the side against the current umpire call may request a review.</summary>
    public static class LbwReviewRequestPolicy
    {
        public static bool CanRequest(string requestingTeamId, string battingTeamId,
            string bowlingTeamId, ReviewableDecision originalDecision, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(battingTeamId) ||
                string.IsNullOrWhiteSpace(bowlingTeamId) ||
                string.Equals(battingTeamId, bowlingTeamId, StringComparison.Ordinal))
                return Reject("Distinct batting and bowling team IDs are required.", out error);
            if (!Enum.IsDefined(typeof(ReviewableDecision), originalDecision))
                return Reject("The original decision is invalid.", out error);

            string eligibleTeam = originalDecision == ReviewableDecision.Out
                ? battingTeamId : bowlingTeamId;
            if (!string.Equals(requestingTeamId, eligibleTeam, StringComparison.Ordinal))
                return Reject("This team is not eligible to review the current decision.", out error);
            return true;
        }

        private static bool Reject(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
