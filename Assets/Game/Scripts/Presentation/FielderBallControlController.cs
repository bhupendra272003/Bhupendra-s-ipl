using UnityEngine;
using IPLLegends.Players;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Handles physical possession and release for one fielder. It reports scene evidence
    /// to FieldingEvidenceSceneAdapter; it never adjudicates or changes match scoring.
    /// </summary>
    public sealed class FielderBallControlController : MonoBehaviour
    {
        [SerializeField] private CricketBallPhysics ball;
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;
        [SerializeField] private FielderChaseController fielder;
        [SerializeField] private FielderAnimationBridge animationBridge;
        [SerializeField] private Transform handAnchor;
        [SerializeField, Min(0.1f)] private float collectionRadius = 1.15f;
        [SerializeField, Min(0f)] private float maximumCollectionSpeed = 8f;
        [SerializeField, Min(1f)] private float throwReleaseSpeed = 22f;
        [SerializeField, Range(0f, 1f)] private float throwLoft = 0.12f;
        [SerializeField, Range(0f, 100f)] private float throwAccuracy = 82f;
        [SerializeField, Range(0f, 100f)] private float maximumPressureAccuracyPenalty = 18f;
        [SerializeField] private bool automaticCollectionEnabled = true;
        [SerializeField, Min(0.05f)] private float automaticCollectionRetryInterval = 0.12f;
        private double nextAutomaticCollectionTime;
        private bool isWicketkeeper;

        public bool HasPossession { get; private set; }
        public Transform HandAnchor => handAnchor;
        public bool CanReceiveRelay => !HasPossession && ball != null && ball.Body != null &&
            evidenceAdapter != null && evidenceAdapter.HasActiveDelivery && fielder != null &&
            handAnchor != null && !string.IsNullOrWhiteSpace(fielder.FielderPlayerId);
        public float ThrowAccuracy => throwAccuracy;
        public bool IsWicketkeeper => isWicketkeeper;
        public bool AutomaticCollectionEnabled
        {
            get => automaticCollectionEnabled;
            set => automaticCollectionEnabled = value;
        }

        private void FixedUpdate()
        {
            if (!automaticCollectionEnabled) return;
            double now = Time.timeAsDouble;
            bool ready = FieldingBallControlPolicy.ShouldAttemptAutomaticCollection(
                HasPossession, evidenceAdapter != null && evidenceAdapter.HasActiveDelivery,
                ball != null && ball.Body != null, fielder != null, handAnchor != null,
                now, nextAutomaticCollectionTime);
            if (!ready) return;

            nextAutomaticCollectionTime = now + Mathf.Max(0.05f, automaticCollectionRetryInterval);
            // A failed attempt is retried on the next interval as the fielder closes in
            // or the ball slows. TryCollectBall remains the single evidence/possession gate.
            TryCollectBall();
        }

        public void Configure(CricketBallPhysics matchBall, FieldingEvidenceSceneAdapter adapter,
            FielderChaseController owner, Transform hand)
        {
            ball = matchBall;
            evidenceAdapter = adapter;
            fielder = owner;
            handAnchor = hand;
            if (animationBridge == null) animationBridge = GetComponent<FielderAnimationBridge>();
        }

        public void SetThrowAccuracy(float accuracy)
        {
            throwAccuracy = Mathf.Clamp(accuracy, 0f, 100f);
        }

        /// <summary>Bind saved squad attributes to this fielder's collection and throwing profile.</summary>
        public void ConfigurePlayer(PlayerRecord player)
        {
            if (player == null) throw new System.ArgumentNullException(nameof(player));
            if (fielder == null) fielder = GetComponent<FielderChaseController>();
            if (fielder == null) throw new System.InvalidOperationException("A fielder chase controller is required.");
            fielder.ConfigurePlayer(player);
            throwAccuracy = PlayerGameplayTuning.ThrowAccuracyRating(player.attributes);
            isWicketkeeper = player.role == PlayerRole.WicketKeeperBatter;
            if (isWicketkeeper)
            {
                collectionRadius = 1.15f * PlayerGameplayTuning.WicketkeepingCollectionRadiusMultiplier(player.attributes);
                maximumCollectionSpeed = 8f * PlayerGameplayTuning.WicketkeepingCollectionSpeedMultiplier(player.attributes);
                throwReleaseSpeed = 22f * PlayerGameplayTuning.WicketkeepingThrowSpeedMultiplier(player.attributes);
            }
        }

        /// <summary>Keeper-only release toward the striker's wicket; final dismissal remains adjudicated.</summary>
        public bool TryStumpAt(Transform strikerWicket)
        {
            return isWicketkeeper && HasPossession && strikerWicket != null && TryThrowAt(strikerWicket);
        }

        public bool TryCollectBall()
        {
            if (HasPossession || ball == null || evidenceAdapter == null ||
                fielder == null || handAnchor == null || !evidenceAdapter.HasActiveDelivery ||
                string.IsNullOrWhiteSpace(fielder.FielderPlayerId))
                return false;

            Rigidbody body = ball.Body;
            if (body == null || !FieldingBallControlPolicy.CanCollect(
                transform.position, body.position, body.linearVelocity,
                collectionRadius, maximumCollectionSpeed))
                return false;

            if (!evidenceAdapter.ReportFielderCollection(
                fielder.FielderPlayerId, body.position, true))
                return false;

            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            ball.transform.SetParent(handAnchor, false);
            ball.transform.localPosition = Vector3.zero;
            ball.transform.localRotation = Quaternion.identity;
            HasPossession = true;
            if (animationBridge != null)
            {
                animationBridge.SetPossession(true);
                animationBridge.PlayCollection();
            }
            return true;
        }

        public bool TryThrowAt(Transform target) => TryThrowAt(target, 0f);

        /// <summary>Pressure is normalized 0..1; higher pressure applies a bounded accuracy penalty.</summary>
        public bool TryThrowAt(Transform target, float pressure)
        {
            if (!HasPossession || target == null || ball == null ||
                evidenceAdapter == null || fielder == null ||
                !evidenceAdapter.HasActiveDelivery)
                return false;

            if (!FieldingBallControlPolicy.TryCalculatePressureAdjustedAccuracy(
                throwAccuracy, pressure, maximumPressureAccuracyPenalty, out float effectiveAccuracy))
                return false;

            Vector3 releasePosition = ball.transform.position;
            float error = FieldingBallControlPolicy.StableFielderError(fielder.FielderPlayerId);
            if (!FieldingBallControlPolicy.TryCalculateThrowVelocity(
                releasePosition, target.position, throwReleaseSpeed, throwLoft,
                effectiveAccuracy, error, out Vector3 releaseVelocity))
                return false;

            if (!evidenceAdapter.ReportFielderThrow(
                fielder.FielderPlayerId, releasePosition, true))
                return false;

            ball.transform.SetParent(null, true);
            Rigidbody body = ball.Body;
            body.isKinematic = false;
            ball.Launch(releaseVelocity, Vector3.zero);
            HasPossession = false;
            if (animationBridge != null)
            {
                animationBridge.SetPossession(false);
                animationBridge.PlayThrow();
            }
            return true;
        }

        public void CancelPossession()
        {
            if (!HasPossession || ball == null) return;
            ball.transform.SetParent(null, true);
            Rigidbody body = ball.Body;
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = false;
            }
            HasPossession = false;
            if (animationBridge != null) animationBridge.SetPossession(false);
        }

        private void OnDisable()
        {
            CancelPossession();
        }
    }
}