using System;
using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Captures calibrated, delivery-scoped ball-plane observations. Attach to the ball object.
    /// It intentionally does not guess front-foot legality: the bowler-foot trigger must report
    /// a grounded foot observation for the same delivery.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M33DeliveryLegalitySceneSensor : MonoBehaviour
    {
        [Header("Ball and batter-plane calibration")]
        [SerializeField] private Transform ball;
        [SerializeField] private Transform batterPlane;
        [SerializeField] private Transform batterWaistReference;
        [SerializeField] private Transform batterHeadReference;
        [SerializeField] private BallGroundContactTracker groundContact;
        [SerializeField, Min(0.01f)] private float wideGuidelineHalfWidth = 0.9f;
        [SerializeField, Min(0.01f)] private float normalStrokeReachHalfWidth = 1.1f;
        [SerializeField] private Collider[] batAndBatterColliders = new Collider[0];


        private string activeDeliveryId;
        private Vector3 previousBallPosition;
        private bool hasPreviousPosition;
        private bool batterPlaneCrossed;
        private bool frontFootObserved;
        private bool frontFootOverstep;
        private bool contactedBatOrBatter;
        private bool waistHighFullToss;
        private bool aboveHeadFullToss;
        private bool wideGuidelineCrossed;
        private bool batterCouldReach;
        private bool illegalDeliveryActionConfirmed;
        private bool bouncerLimitExceeded;
        private bool fieldingRestrictionBreachConfirmed;
        private bool additionalRuleChecksComplete;

        public bool IsConfigured => ball != null && batterPlane != null &&
            batterWaistReference != null && batterHeadReference != null &&
            groundContact != null && wideGuidelineHalfWidth > 0f &&
            normalStrokeReachHalfWidth > 0f;

        public string ActiveDeliveryId => activeDeliveryId;
        public bool HasBatterPlaneObservation => batterPlaneCrossed;
        public bool HasFrontFootObservation => frontFootObserved;

        public bool BeginDelivery(string deliveryId)
        {
            if (!IsConfigured || string.IsNullOrWhiteSpace(deliveryId)) return false;
            activeDeliveryId = deliveryId;
            previousBallPosition = ball.position;
            hasPreviousPosition = true;
            batterPlaneCrossed = false;
            frontFootObserved = false;
            frontFootOverstep = false;
            contactedBatOrBatter = false;
            waistHighFullToss = false;
            aboveHeadFullToss = false;
            wideGuidelineCrossed = false;
            batterCouldReach = true;
            illegalDeliveryActionConfirmed = false;
            bouncerLimitExceeded = false;
            fieldingRestrictionBreachConfirmed = false;
            additionalRuleChecksComplete = false;
            return true;
        }

        /// <summary>
        /// Called by a bowler-foot trigger after it confirms the designated front foot is
        /// grounded. A foot airborne at the line is not treated as a legal/illegal verdict.
        /// </summary>
        public bool ReportFrontFootObservation(string deliveryId, bool footGrounded, bool crossedLine)
        {
            if (!IsCurrent(deliveryId) || !footGrounded) return false;
            frontFootObserved = true;
            frontFootOverstep = crossedLine;
            return true;
        }

        /// <summary>
        /// Receives additional no-ball/rule observations from the authoritative bowling and
        /// competition-rules subsystem. Set checksComplete only after every enabled rule check
        /// for this delivery has completed.
        /// </summary>
        public bool ReportAdditionalRuleEvidence(string deliveryId, bool illegalAction,
            bool bouncerLimitWasExceeded, bool fieldingRestrictionWasBreached, bool checksComplete)
        {
            if (!IsCurrent(deliveryId)) return false;
            illegalDeliveryActionConfirmed = illegalAction;
            bouncerLimitExceeded = bouncerLimitWasExceeded;
            fieldingRestrictionBreachConfirmed = fieldingRestrictionWasBreached;
            additionalRuleChecksComplete = checksComplete;
            return true;
        }

        private void FixedUpdate()
        {
            if (!IsCurrent(activeDeliveryId) || batterPlaneCrossed || ball == null || batterPlane == null)
                return;

            Vector3 current = ball.position;
            if (!hasPreviousPosition)
            {
                previousBallPosition = current;
                hasPreviousPosition = true;
                return;
            }

            Vector3 normal = batterPlane.forward.normalized;
            float before = Vector3.Dot(previousBallPosition - batterPlane.position, normal);
            float after = Vector3.Dot(current - batterPlane.position, normal);
            if (before <= 0f && after > 0f && Mathf.Abs(before - after) > 0.0001f)
            {
                float t = Mathf.Clamp01(before / (before - after));
                Vector3 crossing = Vector3.Lerp(previousBallPosition, current, t);
                Vector3 local = batterPlane.InverseTransformPoint(crossing);
                float lateral = Mathf.Abs(local.x);
                wideGuidelineCrossed = lateral > wideGuidelineHalfWidth;
                batterCouldReach = lateral <= normalStrokeReachHalfWidth;

                bool isFullToss = groundContact != null && !groundContact.HasTouchedGround;
                if (isFullToss)
                {
                    waistHighFullToss = crossing.y >= batterWaistReference.position.y;
                    aboveHeadFullToss = crossing.y >= batterHeadReference.position.y;
                }
                batterPlaneCrossed = true;
            }

            previousBallPosition = current;
        }

        private void OnCollisionEnter(Collision collision) => RecordContact(collision);
        private void OnCollisionStay(Collision collision) => RecordContact(collision);

        private void RecordContact(Collision collision)
        {
            if (!IsCurrent(activeDeliveryId) || collision == null || collision.collider == null ||
                batAndBatterColliders == null) return;
            foreach (Collider configured in batAndBatterColliders)
            {
                if (configured != null && (collision.collider == configured ||
                    collision.collider.transform.IsChildOf(configured.transform) ||
                    configured.transform.IsChildOf(collision.collider.transform)))
                {
                    contactedBatOrBatter = true;
                    return;
                }
            }
        }

        public bool TryBuildEvidence(out M33DeliveryLegalityEvidence evidence)
        {
            evidence = null;
            if (!IsCurrent(activeDeliveryId)) return false;
            evidence = new M33DeliveryLegalityEvidence
            {
                deliveryId = activeDeliveryId,
                hasDeliveryIdentity = true,
                crossedFrontFootNoBallLine = frontFootOverstep,
                illegalDeliveryActionConfirmed = illegalDeliveryActionConfirmed,
                bouncerLimitExceeded = bouncerLimitExceeded,
                fieldingRestrictionBreachConfirmed = fieldingRestrictionBreachConfirmed,
                waistHighFullTossConfirmed = waistHighFullToss,
                aboveHeadFullTossConfirmed = aboveHeadFullToss,
                crossedWideGuidelineAtBatterPlane = wideGuidelineCrossed,
                batterCouldReachBallWithNormalStroke = batterCouldReach,
                contactedBatOrBatter = contactedBatOrBatter,
                // Do not resolve legal/illegal calls from a partial sensor stack.
                evidenceComplete = frontFootObserved && batterPlaneCrossed &&
                    additionalRuleChecksComplete
            };
            return true;
        }

        public void EndDelivery(string deliveryId)
        {
            if (!IsCurrent(deliveryId)) return;
            activeDeliveryId = null;
            hasPreviousPosition = false;
        }

        private bool IsCurrent(string deliveryId) =>
            !string.IsNullOrWhiteSpace(activeDeliveryId) &&
            string.Equals(activeDeliveryId, deliveryId, StringComparison.Ordinal);
    }
}
