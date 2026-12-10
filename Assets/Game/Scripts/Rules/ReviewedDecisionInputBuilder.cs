using System;
using IPLLegends.Rules;

namespace IPLLegends.Rules
{
    /// <summary>Builds the score input for a resolved DRS call on a non-fielding decision.</summary>
    public static class ReviewedDecisionInputBuilder
    {
        public static DeliveryAdjudicationInput Build(DecisionReviewWindowResolution resolution,
            string deliveryId, string strikerId, string bowlerId, int completedRuns,
            WicketKind reviewedWicketKind)
        {
            return Build(resolution, deliveryId, strikerId, bowlerId, DeliveryCall.Fair,
                completedRuns, reviewedWicketKind);
        }

        public static DeliveryAdjudicationInput Build(DecisionReviewWindowResolution resolution,
            string deliveryId, string strikerId, string bowlerId, DeliveryCall deliveryCall,
            int completedRuns, WicketKind reviewedWicketKind)
        {
            if (!Enum.IsDefined(typeof(DeliveryCall), deliveryCall))
                throw new ArgumentOutOfRangeException(nameof(deliveryCall));
            if (resolution == null || resolution.review == null)
                throw new ArgumentNullException(nameof(resolution));
            if (string.IsNullOrWhiteSpace(deliveryId) ||
                !string.Equals(resolution.deliveryId, deliveryId, StringComparison.Ordinal))
                throw new InvalidOperationException("The review does not match the active delivery.");
            if (string.IsNullOrWhiteSpace(resolution.requestingTeamId))
                throw new ArgumentException("The review must identify its requesting team.", nameof(resolution));
            if (!Enum.IsDefined(typeof(ReviewableDecision), resolution.originalDecision) ||
                !Enum.IsDefined(typeof(ReviewableDecision), resolution.review.finalDecision) ||
                resolution.review.originalDecision != resolution.originalDecision)
                throw new InvalidOperationException("The review decisions are inconsistent.");
            if (!Enum.IsDefined(typeof(ReviewResolution), resolution.review.resolution))
                throw new InvalidOperationException("The review resolution is invalid.");

            bool expectedOverturn = resolution.review.resolution == ReviewResolution.Overturned;
            bool decisionsDiffer = resolution.review.finalDecision != resolution.originalDecision;
            if (expectedOverturn != decisionsDiffer)
                throw new InvalidOperationException("The final decision does not match the review resolution.");
            if (completedRuns < 0 || completedRuns > 6)
                throw new ArgumentOutOfRangeException(nameof(completedRuns));
            if (resolution.review.finalDecision == ReviewableDecision.Out &&
                reviewedWicketKind != WicketKind.Bowled && reviewedWicketKind != WicketKind.LBW &&
                reviewedWicketKind != WicketKind.Stumped && reviewedWicketKind != WicketKind.HitWicket)
                throw new ArgumentException("This scoring bridge supports non-fielding dismissals only.", nameof(reviewedWicketKind));
            if (resolution.review.finalDecision == ReviewableDecision.Out && deliveryCall != DeliveryCall.Fair)
                throw new ArgumentException("A no-ball or wide cannot produce an LBW-style wicket outcome.", nameof(deliveryCall));
            if (resolution.review.finalDecision == ReviewableDecision.NotOut &&
                reviewedWicketKind != WicketKind.None)
                throw new ArgumentException("A not-out decision cannot carry a wicket kind.", nameof(reviewedWicketKind));

            DeliveryAdjudicationInput input = M33UmpireDecisionBuilder.Build(strikerId, bowlerId,
                deliveryCall, BoundaryResult.None, 0, completedRuns, ExtraType.None, 0);
            input.isWicket = resolution.review.finalDecision == ReviewableDecision.Out;
            input.wicketKind = input.isWicket ? reviewedWicketKind : WicketKind.None;
            input.dismissedPlayerId = input.isWicket ? strikerId : null;
            return input;
        }
    }
}
