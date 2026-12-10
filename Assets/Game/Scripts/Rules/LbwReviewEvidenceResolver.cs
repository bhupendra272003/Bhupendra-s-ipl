using System;

namespace IPLLegends.Rules
{
    /// <summary>Ball-tracking facts used to resolve a review of an LBW decision.</summary>
    [Serializable]
    public sealed class LbwReviewEvidence
    {
        public string deliveryId;
        public string strikerId;
        public bool deliveryLegalityKnown;
        public bool isNoBall;
        public bool isWide;
        public bool trackingAvailable;
        public double trackingConfidence;
        public bool ballPitchedOutsideLeg;
        public bool impactOutsideLeg;
        public bool impactOutsideOff;
        public bool batterOfferedShot;
        public bool batterHitBallBeforeImpact;
        public bool projectedPathHitsWickets;
    }

    /// <summary>
    /// Applies deterministic LBW review checks to validated, delivery-scoped tracking facts.
    /// This policy does not collect tracking data or adjudicate other dismissal types.
    /// </summary>
    public static class LbwReviewEvidenceResolver
    {
        public const double MinimumTrackingConfidence = 0.80d;

        public static bool TryResolve(string activeDeliveryId, string activeStrikerId,
            WicketKind reviewedWicketKind, ReviewableDecision originalDecision,
            LbwReviewEvidence evidence, out ReviewEvidenceResolution resolution,
            out string error)
        {
            resolution = ReviewEvidenceResolution.Inconclusive;
            error = null;

            if (reviewedWicketKind != WicketKind.LBW)
                return Reject("LBW tracking evidence can only resolve an LBW decision.", out error);
            if (!Enum.IsDefined(typeof(ReviewableDecision), originalDecision))
                return Reject("The original review decision is invalid.", out error);
            if (evidence == null)
                return Reject("No LBW tracking evidence was supplied.", out error);
            if (string.IsNullOrWhiteSpace(activeDeliveryId) ||
                !string.Equals(evidence.deliveryId, activeDeliveryId, StringComparison.Ordinal))
                return Reject("LBW evidence does not match the active delivery.", out error);
            if (string.IsNullOrWhiteSpace(activeStrikerId) ||
                !string.Equals(evidence.strikerId, activeStrikerId, StringComparison.Ordinal))
                return Reject("LBW evidence does not identify the active striker.", out error);
            if (!evidence.deliveryLegalityKnown)
                return Reject("Delivery legality must be known before an LBW review can be resolved.", out error);

            // No-balls and wides cannot produce an LBW dismissal, regardless of tracking.
            if (evidence.isNoBall || evidence.isWide)
            {
                resolution = originalDecision == ReviewableDecision.NotOut
                    ? ReviewEvidenceResolution.ConfirmsDecision
                    : ReviewEvidenceResolution.OverturnsDecision;
                return true;
            }

            if (!evidence.trackingAvailable ||
                double.IsNaN(evidence.trackingConfidence) ||
                double.IsInfinity(evidence.trackingConfidence) ||
                evidence.trackingConfidence < MinimumTrackingConfidence)
            {
                resolution = ReviewEvidenceResolution.Inconclusive;
                return true;
            }

            bool factualOut = !evidence.batterHitBallBeforeImpact &&
                !evidence.ballPitchedOutsideLeg &&
                !evidence.impactOutsideLeg &&
                !(evidence.impactOutsideOff && evidence.batterOfferedShot) &&
                evidence.projectedPathHitsWickets;
            bool confirms = (originalDecision == ReviewableDecision.Out) == factualOut;
            resolution = confirms
                ? ReviewEvidenceResolution.ConfirmsDecision
                : ReviewEvidenceResolution.OverturnsDecision;
            return true;
        }

        private static bool Reject(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
