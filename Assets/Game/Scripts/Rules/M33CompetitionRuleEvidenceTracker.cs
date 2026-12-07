using System;

namespace IPLLegends.Rules
{
    [Serializable]
    public sealed class M33CompetitionRuleProfile
    {
        public int maxShortPitchedDeliveriesPerOver = 2;
        public bool enforceBouncerLimit = true;
        public bool enforceIllegalDeliveryAction = true;
        public bool enforceFieldingRestrictions = true;
        public void Validate()
        {
            if (maxShortPitchedDeliveriesPerOver < 0)
                throw new ArgumentOutOfRangeException(nameof(maxShortPitchedDeliveriesPerOver));
        }
    }

    public sealed class M33AdditionalRuleEvidence
    {
        public string deliveryId { get; internal set; }
        public bool illegalDeliveryActionConfirmed { get; internal set; }
        public bool bouncerLimitExceeded { get; internal set; }
        public bool fieldingRestrictionBreachConfirmed { get; internal set; }
        public bool checksComplete { get; internal set; }
        public int shortPitchedDeliveriesInOver { get; internal set; }
    }

    /// <summary>Authoritative, delivery-scoped competition rule observations.</summary>
    public sealed class M33CompetitionRuleEvidenceTracker
    {
        private readonly M33CompetitionRuleProfile profile;
        private string activeOverId;
        private string activeDeliveryId;
        private int shortPitchedDeliveriesInOver;
        private bool illegalActionReported;
        private bool shortPitchedReported;
        private bool fieldingRestrictionReported;
        private bool illegalAction;
        private bool shortPitched;
        private bool fieldingRestrictionBreach;

        public string ActiveOverId => activeOverId;
        public string ActiveDeliveryId => activeDeliveryId;
        public int ShortPitchedDeliveriesInOver => shortPitchedDeliveriesInOver;

        public M33CompetitionRuleEvidenceTracker(M33CompetitionRuleProfile profile)
        {
            this.profile = profile ?? throw new ArgumentNullException(nameof(profile));
            this.profile.Validate();
        }

        public bool BeginOver(string overId)
        {
            if (string.IsNullOrWhiteSpace(overId) || activeOverId != null || activeDeliveryId != null)
                return false;
            activeOverId = overId;
            shortPitchedDeliveriesInOver = 0;
            return true;
        }

        public bool EndOver(string overId)
        {
            if (activeDeliveryId != null || string.IsNullOrWhiteSpace(activeOverId) ||
                !string.Equals(activeOverId, overId, StringComparison.Ordinal))
                return false;
            activeOverId = null;
            shortPitchedDeliveriesInOver = 0;
            return true;
        }

        public bool BeginDelivery(string deliveryId)
        {
            if (string.IsNullOrWhiteSpace(activeOverId) || activeDeliveryId != null ||
                string.IsNullOrWhiteSpace(deliveryId))
                return false;
            activeDeliveryId = deliveryId;
            illegalActionReported = false;
            shortPitchedReported = false;
            fieldingRestrictionReported = false;
            illegalAction = false;
            shortPitched = false;
            fieldingRestrictionBreach = false;
            return true;
        }

        /// <summary>False values mean the enabled check completed with no breach.</summary>
        public bool CancelDelivery(string deliveryId)
        {
            if (!IsCurrentDelivery(deliveryId)) return false;
            activeDeliveryId = null;
            illegalActionReported = false;
            shortPitchedReported = false;
            fieldingRestrictionReported = false;
            illegalAction = false;
            shortPitched = false;
            fieldingRestrictionBreach = false;
            return true;
        }

        public bool ReportIllegalDeliveryAction(string deliveryId, bool confirmed)
        {
            if (!IsCurrentDelivery(deliveryId) || illegalActionReported) return false;
            illegalAction = confirmed;
            illegalActionReported = true;
            return true;
        }

        public bool ReportShortPitchedDelivery(string deliveryId, bool confirmed)
        {
            if (!IsCurrentDelivery(deliveryId) || shortPitchedReported) return false;
            shortPitched = confirmed;
            shortPitchedReported = true;
            return true;
        }

        public bool ReportFieldingRestriction(string deliveryId, bool breached)
        {
            if (!IsCurrentDelivery(deliveryId) || fieldingRestrictionReported) return false;
            fieldingRestrictionBreach = breached;
            fieldingRestrictionReported = true;
            return true;
        }

        /// <summary>Compatibility helper for providers that authoritatively evaluate all checks together.</summary>
        public bool ReportDeliveryFacts(string deliveryId, bool illegalDeliveryAction,
            bool wasShortPitchedDelivery, bool fieldingRestrictionWasBreached)
        {
            if (!IsCurrentDelivery(deliveryId) || illegalActionReported ||
                shortPitchedReported || fieldingRestrictionReported)
                return false;
            illegalAction = illegalDeliveryAction;
            shortPitched = wasShortPitchedDelivery;
            fieldingRestrictionBreach = fieldingRestrictionWasBreached;
            illegalActionReported = true;
            shortPitchedReported = true;
            fieldingRestrictionReported = true;
            return true;
        }

        public bool TryCompleteDelivery(string deliveryId, out M33AdditionalRuleEvidence evidence)
        {
            evidence = null;
            if (!IsCurrentDelivery(deliveryId))
                return false;

            if ((profile.enforceIllegalDeliveryAction && !illegalActionReported) ||
                (profile.enforceBouncerLimit && !shortPitchedReported) ||
                (profile.enforceFieldingRestrictions && !fieldingRestrictionReported))
                return false;

            bool bouncerExceeded = profile.enforceBouncerLimit && shortPitched &&
                shortPitchedDeliveriesInOver >= profile.maxShortPitchedDeliveriesPerOver;
            if (profile.enforceBouncerLimit && shortPitched)
                shortPitchedDeliveriesInOver++;

            evidence = new M33AdditionalRuleEvidence
            {
                deliveryId = activeDeliveryId,
                illegalDeliveryActionConfirmed = profile.enforceIllegalDeliveryAction && illegalAction,
                bouncerLimitExceeded = bouncerExceeded,
                fieldingRestrictionBreachConfirmed = profile.enforceFieldingRestrictions && fieldingRestrictionBreach,
                checksComplete = true,
                shortPitchedDeliveriesInOver = shortPitchedDeliveriesInOver
            };

            activeDeliveryId = null;
            illegalActionReported = false;
            shortPitchedReported = false;
            fieldingRestrictionReported = false;
            illegalAction = false;
            shortPitched = false;
            fieldingRestrictionBreach = false;
            return true;
        }

        private bool IsCurrentDelivery(string deliveryId) =>
            !string.IsNullOrWhiteSpace(activeDeliveryId) &&
            string.Equals(activeDeliveryId, deliveryId, StringComparison.Ordinal);
    }
}
