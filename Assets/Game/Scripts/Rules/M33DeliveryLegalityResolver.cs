using System;

namespace IPLLegends.Rules
{
    /// <summary>
    /// Delivery-scoped, calibrated legality observations. This deliberately stores observations
    /// rather than guessing legality from raw ball coordinates inside the scorer.
    /// </summary>
    [Serializable]
    public sealed class M33DeliveryLegalityEvidence
    {
        public string deliveryId;
        public bool hasDeliveryIdentity;
        public bool crossedFrontFootNoBallLine;
        public bool illegalDeliveryActionConfirmed;
        public bool waistHighFullTossConfirmed;
        public bool aboveHeadFullTossConfirmed;
        public bool bouncerLimitExceeded;
        public bool fieldingRestrictionBreachConfirmed;
        public bool crossedWideGuidelineAtBatterPlane;
        public bool batterCouldReachBallWithNormalStroke;
        public bool contactedBatOrBatter;
        public bool evidenceComplete;
    }

    public enum M33LegalityResolutionStatus
    {
        Incomplete,
        Fair,
        Wide,
        NoBall
    }

    public sealed class M33LegalityResolution
    {
        public M33LegalityResolutionStatus status { get; private set; }
        public DeliveryCall call { get; private set; }
        public string reason { get; private set; }
        public string deliveryId { get; private set; }

        internal M33LegalityResolution(M33LegalityResolutionStatus status, DeliveryCall call,
            string reason, string deliveryId)
        {
            this.status = status;
            this.call = call;
            this.reason = reason;
            this.deliveryId = deliveryId;
        }
    }

    /// <summary>
    /// Resolves only explicit, delivery-scoped rule observations. No-ball has precedence over wide.
    /// A missing or partial sensor record never silently becomes a fair delivery.
    /// </summary>
    public static class M33DeliveryLegalityResolver
    {
        public static M33LegalityResolution Resolve(M33DeliveryLegalityEvidence evidence)
        {
            if (evidence == null || !evidence.hasDeliveryIdentity ||
                string.IsNullOrWhiteSpace(evidence.deliveryId) || !evidence.evidenceComplete)
                return Incomplete(evidence, "Delivery identity or required legality evidence is incomplete.");

            // No-ball takes precedence when more than one illegal-delivery condition is observed.
            if (evidence.crossedFrontFootNoBallLine)
                return NoBall(evidence, "Front-foot overstep confirmed.");
            if (evidence.illegalDeliveryActionConfirmed)
                return NoBall(evidence, "Illegal delivery action confirmed.");
            if (evidence.waistHighFullTossConfirmed)
                return NoBall(evidence, "Prohibited waist-high full toss confirmed.");
            if (evidence.aboveHeadFullTossConfirmed)
                return NoBall(evidence, "Prohibited above-head full toss confirmed.");
            if (evidence.bouncerLimitExceeded)
                return NoBall(evidence, "Configured bouncer limit exceeded.");
            if (evidence.fieldingRestrictionBreachConfirmed)
                return NoBall(evidence, "Configured fielding restriction breach confirmed.");

            bool isWide = evidence.crossedWideGuidelineAtBatterPlane &&
                          !evidence.batterCouldReachBallWithNormalStroke &&
                          !evidence.contactedBatOrBatter;
            if (isWide)
                return new M33LegalityResolution(M33LegalityResolutionStatus.Wide,
                    DeliveryCall.Wide, "Ball passed outside the configured wide guideline and was not playable or contacted.", evidence.deliveryId);

            return new M33LegalityResolution(M33LegalityResolutionStatus.Fair,
                DeliveryCall.Fair, "Complete delivery evidence contains no configured no-ball or wide condition.", evidence.deliveryId);
        }

        private static M33LegalityResolution NoBall(M33DeliveryLegalityEvidence evidence, string reason)
        {
            return new M33LegalityResolution(M33LegalityResolutionStatus.NoBall,
                DeliveryCall.NoBall, reason, evidence.deliveryId);
        }

        private static M33LegalityResolution Incomplete(M33DeliveryLegalityEvidence evidence, string reason)
        {
            return new M33LegalityResolution(M33LegalityResolutionStatus.Incomplete,
                DeliveryCall.Fair, reason, evidence == null ? null : evidence.deliveryId);
        }
    }
}
