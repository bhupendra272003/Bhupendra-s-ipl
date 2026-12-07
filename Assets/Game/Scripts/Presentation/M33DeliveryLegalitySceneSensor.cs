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
        [SerializeField, Min(0.01f)] private float normalStrokeReachHalfWidth = 0.72f;
        [SerializeField] private Collider[] batAndBatterColliders = new Collider[0];

        [Header("Rule profile")]
        [Tooltip("Enable only after the current match rules and all other configured legality checks are represented by authoritative rule state.")]
        [SerializeField] private bool otherConfiguredRuleChecksConfirmed;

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

        public bool IsConfigured => ball != null && batterPlane != null &&
            batterWaistReference != null && batterHeadReference != null &&
            groundContact != null && wideGuidelineHalfWidth > 0f &&
            normalStrokeReachHalfWidth > 0f &&
            normalStrokeReachHalfWidth <= wideGuidelineHalfWidth;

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


