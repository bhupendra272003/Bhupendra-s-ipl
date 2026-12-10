using System;
using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Collects delivery-scoped bounce, bat, and pad-contact telemetry for an LBW review.
    /// Tracking confidence is configured separately and defaults to zero until calibrated.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CricketBallPhysics))]
    public sealed class LbwReviewEvidenceSceneSensor : MonoBehaviour
    {
        [SerializeField] private MatchFlowCoordinator matchFlow;
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;
        [SerializeField] private M33DeliveryLegalitySceneSensor legalitySensor;
        [SerializeField] private MatchInputRouter inputRouter;
        [SerializeField] private Transform strikerWicket;
        [SerializeField] private Collider pitchSurfaceCollider;
        [SerializeField] private Collider batCollider;
        [SerializeField] private Collider strikerPadCollider;
        [SerializeField] private LayerMask groundLayers;
        [SerializeField, Range(-1, 1)] private int offSideSign = 1;
        [SerializeField, Min(0.01f)] private float impactLineHalfWidth = 0.18f;
        [SerializeField, Min(0.01f)] private float projectedStumpHalfWidth = 0.12f;
        [SerializeField, Min(0.01f)] private float projectedStumpHeight = 0.72f;
        [SerializeField, Range(0f, 1f)] private double calibratedTrackingConfidence;

        private CricketBallPhysics cricketBall;
        private string observationDeliveryId;
        private Vector3 firstBouncePoint;
        private double firstBounceAt = double.PositiveInfinity;
        private bool hasBounce;
        private Vector3 padImpactPoint;
        private Vector3 padImpactVelocity;
        private double padImpactAt = double.PositiveInfinity;
        private bool hasPadImpact;
        private double batContactAt = double.PositiveInfinity;
        private double shotRequestedAt = double.PositiveInfinity;

        public bool HasPitchObservation => hasBounce;
        public bool HasPadImpactObservation => hasPadImpact;
        public bool HasBatContactObservation => !double.IsPositiveInfinity(batContactAt);

        private void Awake()
        {
            cricketBall = GetComponent<CricketBallPhysics>();
        }

        private void OnEnable()
        {
            if (inputRouter != null) inputRouter.ShotRequested += HandleShotRequested;
        }

        private void OnDisable()
        {
            if (inputRouter != null) inputRouter.ShotRequested -= HandleShotRequested;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision == null || collision.collider == null || collision.contactCount == 0) return;
            ContactPoint contact = collision.GetContact(0);
            string deliveryId = evidenceAdapter != null ? evidenceAdapter.ActiveDeliveryId : null;
            double timestamp = Time.realtimeSinceStartupAsDouble;

            if (pitchSurfaceCollider != null && collision.collider == pitchSurfaceCollider &&
                (groundLayers.value & (1 << collision.collider.gameObject.layer)) != 0)
                ReportGroundContact(deliveryId, contact.point, timestamp);
            if (batCollider != null && collision.collider == batCollider)
                ReportBatContact(deliveryId, timestamp);
            if (strikerPadCollider != null && collision.collider == strikerPadCollider)
                ReportPadImpact(deliveryId, contact.point, collision.relativeVelocity, timestamp);
        }

        private void HandleShotRequested(BattingShotCommand command)
        {
            if (command == null || evidenceAdapter == null || !evidenceAdapter.HasActiveDelivery) return;
            string deliveryId = evidenceAdapter.ActiveDeliveryId;
            EnsureDelivery(deliveryId);
            shotRequestedAt = Time.realtimeSinceStartupAsDouble;
        }

        public bool ReportGroundContact(string deliveryId, Vector3 contactPoint, double timestamp)
        {
            if (!IsValidObservation(deliveryId, timestamp) || hasBounce || !IsFinite(contactPoint))
                return false;
            EnsureDelivery(deliveryId);
            hasBounce = true;
            firstBouncePoint = contactPoint;
            firstBounceAt = timestamp;
            return true;
        }

        public bool ReportBatContact(string deliveryId, double timestamp)
        {
            if (!IsValidObservation(deliveryId, timestamp)) return false;
            EnsureDelivery(deliveryId);
            if (double.IsPositiveInfinity(batContactAt) || timestamp < batContactAt)
                batContactAt = timestamp;
            return true;
        }

        public bool ReportPadImpact(string deliveryId, Vector3 contactPoint,
            Vector3 incomingVelocity, double timestamp)
        {
            if (!IsValidObservation(deliveryId, timestamp) ||
                !IsFinite(contactPoint) || !IsFinite(incomingVelocity) ||
                incomingVelocity.sqrMagnitude < 0.0001f || hasPadImpact)
                return false;
            EnsureDelivery(deliveryId);
            padImpactPoint = contactPoint;
            padImpactVelocity = incomingVelocity;
            padImpactAt = timestamp;
            hasPadImpact = true;
            return true;
        }

        public bool TryBuildEvidence(out LbwReviewEvidence evidence, out string error)
        {
            evidence = null;
            error = null;
            if (matchFlow == null || evidenceAdapter == null || legalitySensor == null ||
                strikerWicket == null || !evidenceAdapter.HasActiveDelivery ||
                matchFlow.State != MatchFlowState.AwaitingAdjudication)
                return Reject("LBW evidence is available only for a settled active delivery.", out error);
            if (!string.Equals(matchFlow.ActiveDeliveryId, evidenceAdapter.ActiveDeliveryId,
                    StringComparison.Ordinal))
                return Reject("Match flow and LBW sensor refer to different deliveries.", out error);
            string activeId = matchFlow.ActiveDeliveryId;
            EnsureDelivery(activeId);

            M33DeliveryLegalityEvidence legalityEvidence;
            if (!legalitySensor.TryBuildEvidence(out legalityEvidence))
                return Reject("Complete delivery legality evidence is required for an LBW review.", out error);
            M33LegalityResolution legality = M33DeliveryLegalityResolver.Resolve(legalityEvidence);
            if (legality.status == M33LegalityResolutionStatus.Incomplete ||
                !string.Equals(legality.deliveryId, activeId, StringComparison.Ordinal))
                return Reject("Delivery legality is incomplete or stale.", out error);

            bool pathHitsWickets = false;
            bool trackingAvailable = hasBounce && hasPadImpact &&
                TryProjectToWicketPlane(out pathHitsWickets);
            bool ballPitchedOutsideLeg = false;
            bool impactOutsideLeg = false;
            bool impactOutsideOff = false;
            if (hasBounce)
            {
                float lateral = strikerWicket.InverseTransformPoint(firstBouncePoint).x * offSideSign;
                ballPitchedOutsideLeg = lateral < -impactLineHalfWidth;
            }
            if (hasPadImpact)
            {
                float lateral = strikerWicket.InverseTransformPoint(padImpactPoint).x * offSideSign;
                impactOutsideLeg = lateral < -impactLineHalfWidth;
                impactOutsideOff = lateral > impactLineHalfWidth;
            }

            evidence = new LbwReviewEvidence
            {
                deliveryId = activeId,
                strikerId = matchFlow.ActiveStrikerId,
                deliveryLegalityKnown = true,
                isNoBall = legality.status == M33LegalityResolutionStatus.NoBall,
                trackingAvailable = trackingAvailable,
                trackingConfidence = trackingAvailable ? calibratedTrackingConfidence : 0d,
                ballPitchedOutsideLeg = ballPitchedOutsideLeg,
                impactOutsideLeg = impactOutsideLeg,
                impactOutsideOff = impactOutsideOff,
                batterOfferedShot = shotRequestedAt <= padImpactAt,
                batterHitBallBeforeImpact = batContactAt < padImpactAt,
                projectedPathHitsWickets = trackingAvailable && pathHitsWickets
            };
            return true;
        }

        private bool TryProjectToWicketPlane(out bool pathHitsWickets)
        {
            pathHitsWickets = false;
            if (!hasPadImpact || strikerWicket == null || cricketBall == null) return false;
            Vector3 localPoint = strikerWicket.InverseTransformPoint(padImpactPoint);
            Vector3 localVelocity = strikerWicket.InverseTransformDirection(padImpactVelocity);
            if (Mathf.Abs(localVelocity.z) < 0.001f) return false;
            double secondsToPlane = -localPoint.z / localVelocity.z;
            if (double.IsNaN(secondsToPlane) || double.IsInfinity(secondsToPlane) || secondsToPlane < 0d)
                return false;

            Vector3 localGravity = strikerWicket.InverseTransformDirection(Physics.gravity);
            double projectedX = localPoint.x + localVelocity.x * secondsToPlane;
            double projectedY = localPoint.y + localVelocity.y * secondsToPlane +
                0.5d * localGravity.y * secondsToPlane * secondsToPlane;
            pathHitsWickets = Math.Abs(projectedX) <= projectedStumpHalfWidth &&
                projectedY >= 0d && projectedY <= projectedStumpHeight;
            return true;
        }

        private bool IsValidObservation(string deliveryId, double timestamp)
        {
            return !string.IsNullOrWhiteSpace(deliveryId) &&
                !double.IsNaN(timestamp) && !double.IsInfinity(timestamp) && timestamp >= 0d &&
                evidenceAdapter != null && evidenceAdapter.HasActiveDelivery &&
                string.Equals(deliveryId, evidenceAdapter.ActiveDeliveryId, StringComparison.Ordinal);
        }

        private void EnsureDelivery(string deliveryId)
        {
            if (string.Equals(observationDeliveryId, deliveryId, StringComparison.Ordinal)) return;
            observationDeliveryId = deliveryId;
            firstBouncePoint = Vector3.zero;
            firstBounceAt = double.PositiveInfinity;
            hasBounce = false;
            padImpactPoint = Vector3.zero;
            padImpactVelocity = Vector3.zero;
            padImpactAt = double.PositiveInfinity;
            hasPadImpact = false;
            batContactAt = double.PositiveInfinity;
            shotRequestedAt = double.PositiveInfinity;
        }

        private static bool IsFinite(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool Reject(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
