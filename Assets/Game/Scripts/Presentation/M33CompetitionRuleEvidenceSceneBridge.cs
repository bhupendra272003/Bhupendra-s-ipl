using System;
using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Connects the authoritative competition-rule tracker to the active delivery sensor.
    /// The match/over controller must call BeginOver and BeginDelivery; this component never
    /// infers a new over or invents rule observations from ball coordinates.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M33CompetitionRuleEvidenceSceneBridge : MonoBehaviour
    {
        [SerializeField] private M33DeliveryLegalitySceneSensor legalitySensor;
        [SerializeField] private M33CompetitionRuleProfile rules = new M33CompetitionRuleProfile();

        private M33CompetitionRuleEvidenceTracker tracker;

        public string ActiveOverId => tracker == null ? null : tracker.ActiveOverId;
        public string ActiveDeliveryId => tracker == null ? null : tracker.ActiveDeliveryId;
        public int ShortPitchedDeliveriesInOver => tracker == null ? 0 : tracker.ShortPitchedDeliveriesInOver;

        private void Awake() => EnsureTracker();

        public bool BeginOver(string overId)
        {
            EnsureTracker();
            return tracker != null && tracker.BeginOver(overId);
        }

        public bool EndOver(string overId)
        {
            EnsureTracker();
            return tracker != null && tracker.EndOver(overId);
        }

        public bool BeginDelivery(string deliveryId)
        {
            EnsureTracker();
            if (tracker == null || legalitySensor == null ||
                !string.Equals(legalitySensor.ActiveDeliveryId, deliveryId, StringComparison.Ordinal))
                return false;
            return tracker.BeginDelivery(deliveryId);
        }

        public bool CancelDelivery(string deliveryId)
        {
            EnsureTracker();
            return tracker != null && tracker.CancelDelivery(deliveryId);
        }

        public bool ReportIllegalDeliveryAction(string deliveryId, bool confirmed)
        {
            EnsureTracker();
            return tracker != null && tracker.ReportIllegalDeliveryAction(deliveryId, confirmed);
        }

        public bool ReportShortPitchedDelivery(string deliveryId, bool confirmed)
        {
            EnsureTracker();
            return tracker != null && tracker.ReportShortPitchedDelivery(deliveryId, confirmed);
        }

        public bool ReportFieldingRestriction(string deliveryId, bool breached)
        {
            EnsureTracker();
            return tracker != null && tracker.ReportFieldingRestriction(deliveryId, breached);
        }

        public bool ReportDeliveryFacts(string deliveryId, bool illegalDeliveryAction,
            bool wasShortPitchedDelivery, bool fieldingRestrictionWasBreached)
        {
            EnsureTracker();
            return tracker != null && tracker.ReportDeliveryFacts(deliveryId,
                illegalDeliveryAction, wasShortPitchedDelivery, fieldingRestrictionWasBreached);
        }

        public bool CompleteDeliveryChecks(string deliveryId)
        {
            EnsureTracker();
            if (tracker == null || legalitySensor == null ||
                !string.Equals(legalitySensor.ActiveDeliveryId, deliveryId, StringComparison.Ordinal))
                return false;

            M33AdditionalRuleEvidence evidence;
            if (!tracker.TryCompleteDelivery(deliveryId, out evidence) || evidence == null)
                return false;

            return legalitySensor.ReportAdditionalRuleEvidence(deliveryId,
                evidence.illegalDeliveryActionConfirmed,
                evidence.bouncerLimitExceeded,
                evidence.fieldingRestrictionBreachConfirmed,
                evidence.checksComplete);
        }

        private void EnsureTracker()
        {
            if (tracker != null) return;
            if (rules == null) rules = new M33CompetitionRuleProfile();
            try
            {
                rules.Validate();
                tracker = new M33CompetitionRuleEvidenceTracker(rules);
            }
            catch (Exception exception)
            {
                Debug.LogError("M33 competition rule profile is invalid: " + exception.Message, this);
            }
        }
    }
}
