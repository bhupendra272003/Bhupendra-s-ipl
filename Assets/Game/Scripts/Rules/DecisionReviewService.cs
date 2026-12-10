using System;

namespace IPLLegends.Rules
{
    public enum ReviewableDecision
    {
        NotOut,
        Out
    }

    public enum ReviewEvidenceResolution
    {
        ConfirmsDecision,
        OverturnsDecision,
        Inconclusive
    }

    public enum ReviewResolution
    {
        Upheld,
        Overturned,
        Inconclusive
    }

    [Serializable]
    public sealed class DecisionReviewResult
    {
        public string requestingTeamId;
        public ReviewableDecision originalDecision;
        public ReviewableDecision finalDecision;
        public ReviewResolution resolution;
        public int reviewsRemaining;
    }

    /// <summary>
    /// Deterministic, offline review-credit authority for one innings. Scene sensors and the
    /// umpire controller must supply the review evidence; this service owns only review rules.
    /// </summary>
    public sealed class DecisionReviewService
    {
        private readonly string battingTeamId;
        private readonly string bowlingTeamId;
        private int battingReviewsRemaining;
        private int bowlingReviewsRemaining;

        public int InningsNumber { get; }

        public DecisionReviewService(string battingTeamId, string bowlingTeamId,
            int inningsNumber, int reviewsPerTeam)
        {
            if (string.IsNullOrWhiteSpace(battingTeamId))
                throw new ArgumentException("A batting team ID is required.", nameof(battingTeamId));
            if (string.IsNullOrWhiteSpace(bowlingTeamId))
                throw new ArgumentException("A bowling team ID is required.", nameof(bowlingTeamId));
            if (string.Equals(battingTeamId, bowlingTeamId, StringComparison.Ordinal))
                throw new ArgumentException("Batting and bowling teams must be different.");
            if (inningsNumber < 1 || inningsNumber > 2)
                throw new ArgumentOutOfRangeException(nameof(inningsNumber), "Regulation innings must be 1 or 2.");
            if (reviewsPerTeam < 0)
                throw new ArgumentOutOfRangeException(nameof(reviewsPerTeam), "Review credits cannot be negative.");

            this.battingTeamId = battingTeamId;
            this.bowlingTeamId = bowlingTeamId;
            InningsNumber = inningsNumber;
            battingReviewsRemaining = reviewsPerTeam;
            bowlingReviewsRemaining = reviewsPerTeam;
        }

        public int ReviewsRemaining(string teamId)
        {
            if (teamId == battingTeamId) return battingReviewsRemaining;
            if (teamId == bowlingTeamId) return bowlingReviewsRemaining;
            throw new ArgumentException("The team is not playing in this innings.", nameof(teamId));
        }

        public DecisionReviewResult RequestReview(string teamId, ReviewableDecision originalDecision,
            ReviewEvidenceResolution evidence)
        {
            int remaining = ReviewsRemaining(teamId);
            if (remaining == 0)
                throw new InvalidOperationException("The requesting team has no review credits remaining.");
            if (!Enum.IsDefined(typeof(ReviewableDecision), originalDecision))
                throw new ArgumentOutOfRangeException(nameof(originalDecision));
            if (!Enum.IsDefined(typeof(ReviewEvidenceResolution), evidence))
                throw new ArgumentOutOfRangeException(nameof(evidence));

            ReviewResolution resolution;
            ReviewableDecision finalDecision = originalDecision;
            if (evidence == ReviewEvidenceResolution.OverturnsDecision)
            {
                resolution = ReviewResolution.Overturned;
                finalDecision = originalDecision == ReviewableDecision.Out
                    ? ReviewableDecision.NotOut : ReviewableDecision.Out;
            }
            else if (evidence == ReviewEvidenceResolution.Inconclusive)
            {
                resolution = ReviewResolution.Inconclusive;
            }
            else
            {
                resolution = ReviewResolution.Upheld;
                SetReviewsRemaining(teamId, remaining - 1);
                remaining--;
            }

            return new DecisionReviewResult
            {
                requestingTeamId = teamId,
                originalDecision = originalDecision,
                finalDecision = finalDecision,
                resolution = resolution,
                reviewsRemaining = remaining
            };
        }

        private void SetReviewsRemaining(string teamId, int value)
        {
            if (teamId == battingTeamId) battingReviewsRemaining = value;
            else bowlingReviewsRemaining = value;
        }
    }
}
