using System;
using UnityEngine;
using IPLLegends.Players;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Simple fielding-chase prototype. Attach to a fielder root with a Rigidbody
    /// or leave it kinematic and move its transform; match logic owns catches/run-outs.
    /// </summary>
    public sealed class FielderChaseController : MonoBehaviour
    {
        [SerializeField] private Transform ballTarget;
        [SerializeField] private Rigidbody body;
        [SerializeField] private FielderAnimationBridge animationBridge;
        [SerializeField, Min(0.1f)] private float moveSpeed = 5.5f;
        [SerializeField, Min(0.1f)] private float turnSpeed = 8f;
        [SerializeField, Min(0.1f)] private float stoppingDistance = 0.75f;
        [SerializeField] private bool useRigidbodyMovement = true;
        [SerializeField] private string fielderPlayerId;
        [Header("Dive / Slide Approach")]
        [SerializeField] private bool automaticDiveBurstEnabled = true;
        [SerializeField, Min(0.5f)] private float diveTriggerDistance = 3.2f;
        [SerializeField, Min(1f)] private float diveBurstSpeedMultiplier = 1.8f;
        [SerializeField, Min(0.05f)] private float diveBurstDuration = 0.42f;
        [SerializeField, Min(0.25f)] private float diveRecoveryCooldown = 2.2f;
        [SerializeField, Min(0.05f)] private float physicalDiveDuration = 0.48f;
        [SerializeField, Min(0.05f)] private float physicalDiveRecoveryDuration = 0.85f;
        [SerializeField, Min(0.05f)] private float groundProbeDistance = 1.2f;
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField, Min(1f)] private float physicalDiveSpeedMultiplier = 2.15f;
        [SerializeField, Min(0.1f)] private float maximumDiveBallHeight = 1.25f;
        [SerializeField, Min(0.5f)] private float maximumDiveBallDistance = 4.5f;
        [SerializeField, Min(0.1f)] private float maximumDiveBallSpeed = 24f;
        private double physicalDiveEndsAt;
        private double physicalDiveRecoveryEndsAt;
        private Vector3 physicalDiveDirection;
        private bool physicalDiveActive;
        private bool recoveryAnimationPlayed;
        private Vector3 trackedBallPosition;
        private Vector3 trackedBallVelocity;
        private float trackedBallGroundY;
        private bool hasBallInterceptionContext;
        private double diveBurstEndsAt;
        private double nextDiveAllowedAt;
        private float fieldingMovementMultiplier = 1f;
        private float catchingControlMultiplier = 1f;
        private Vector3 positionTarget;
        private bool hasPositionTarget;

        public string FielderPlayerId => fielderPlayerId;
        public float FieldingMovementMultiplier => fieldingMovementMultiplier;
        public float CatchingControlMultiplier => catchingControlMultiplier;
        public bool HasPositionTarget => hasPositionTarget;
        public Vector3 CurrentTargetPosition => ballTarget != null ? ballTarget.position : positionTarget;
        public bool IsDiveBurstActive => Time.timeAsDouble < diveBurstEndsAt;
        public bool IsPhysicalDiveActive => physicalDiveActive;
        public bool IsDiveRecovering => Time.timeAsDouble < physicalDiveRecoveryEndsAt;
        public bool AutomaticDiveBurstEnabled
        {
            get => automaticDiveBurstEnabled;
            set => automaticDiveBurstEnabled = value;
        }

        public void SetFielderIdentity(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId))
                throw new ArgumentException("A fielder player ID is required.", nameof(playerId));
            fielderPlayerId = playerId;
        }

        public void ConfigurePlayer(PlayerRecord player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (string.IsNullOrWhiteSpace(player.playerId))
                throw new ArgumentException("A fielder player ID is required.", nameof(player));
            fielderPlayerId = player.playerId;
            fieldingMovementMultiplier = PlayerGameplayTuning.FieldingMovementMultiplier(player.attributes);
            catchingControlMultiplier = PlayerGameplayTuning.CatchingControlMultiplier(player.attributes);
        }

        public event Action<Vector3> ReachedBallArea;
        private bool chasing;
        private bool arrivalRaised;

        private void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (animationBridge == null) animationBridge = GetComponent<FielderAnimationBridge>();
        }

        public void SetBallInterceptionContext(Vector3 ballPosition, Vector3 ballVelocity, float groundY)
        {
            trackedBallPosition = ballPosition;
            trackedBallVelocity = ballVelocity;
            trackedBallGroundY = groundY;
            hasBallInterceptionContext = true;
        }

        public void ClearBallInterceptionContext()
        {
            hasBallInterceptionContext = false;
        }

        public void SetTarget(Transform target)
        {
            ballTarget = target;
            hasPositionTarget = target != null;
            if (target != null) positionTarget = target.position;
            chasing = hasPositionTarget;
            arrivalRaised = false;
        }

        public void SetChasing(bool value)
        {
            chasing = value && (ballTarget != null || hasPositionTarget);
            if (!chasing) arrivalRaised = false;
            if (animationBridge != null) animationBridge.SetMovement(0f, chasing);
        }

        public void SetTargetPosition(Vector3 targetPosition)
        {
            if (!hasPositionTarget || (positionTarget - targetPosition).sqrMagnitude > 0.0225f)
                arrivalRaised = false;
            ballTarget = null;
            positionTarget = targetPosition;
            hasPositionTarget = true;
            chasing = true;
        }

        private bool IsGrounded()
        {
            Vector3 origin = transform.position + Vector3.up * 0.9f;
            return Physics.Raycast(origin, Vector3.down, groundProbeDistance,
                groundLayers, QueryTriggerInteraction.Ignore);
        }

        private void FixedUpdate()
        {
            double now = Time.timeAsDouble;
            if (physicalDiveActive)
            {
                if (now >= physicalDiveEndsAt)
                {
                    physicalDiveActive = false;
                    physicalDiveRecoveryEndsAt = now + Mathf.Max(0.05f, physicalDiveRecoveryDuration);
                    if (animationBridge != null) animationBridge.SetMovement(0f, false);
                    return;
                }

                if (body != null && !body.isKinematic)
                {
                    Vector3 liveTarget = ballTarget != null ? ballTarget.position : positionTarget;
                    Vector3 toTarget = liveTarget - body.position;
                    toTarget.y = 0f;
                    float remaining = toTarget.magnitude;
                    if (remaining <= stoppingDistance)
                    {
                        physicalDiveActive = false;
                        physicalDiveRecoveryEndsAt = now + Mathf.Max(0.05f, physicalDiveRecoveryDuration);
                        return;
                    }

                    physicalDiveDirection = toTarget / remaining;
                    float stepDistance = Mathf.Min(remaining,
                        Mathf.Max(moveSpeed, 0.1f) * Mathf.Max(1f, physicalDiveSpeedMultiplier) *
                        Time.fixedDeltaTime);
                    body.MovePosition(body.position + physicalDiveDirection * stepDistance);
                }
                return;
            }
            if (FieldingBallControlPolicy.ShouldPlayRecoveryAnimation(physicalDiveRecoveryEndsAt > 0d, recoveryAnimationPlayed, now, physicalDiveRecoveryEndsAt))
            {
                recoveryAnimationPlayed = true;
                if (animationBridge != null) animationBridge.PlayRecover();
            }
            if (now < physicalDiveRecoveryEndsAt) return;
            if (!chasing || (ballTarget == null && !hasPositionTarget)) return;
            Vector3 targetPosition = ballTarget != null ? ballTarget.position : positionTarget;
            Vector3 offset = targetPosition - transform.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance <= stoppingDistance)
            {
                if (animationBridge != null) animationBridge.SetMovement(0f, false);
                if (!arrivalRaised)
                {
                    arrivalRaised = true;
                    ReachedBallArea?.Invoke(targetPosition);
                }
                return;
            }

            float ballHeight = hasBallInterceptionContext
                ? trackedBallPosition.y - trackedBallGroundY : float.PositiveInfinity;
            float ballDistance = hasBallInterceptionContext
                ? Vector3.Distance(transform.position, trackedBallPosition) : float.PositiveInfinity;
            bool lowBallOpportunity = FieldingBallControlPolicy.CanAttemptLowBallDive(
                hasBallInterceptionContext, ballHeight, maximumDiveBallHeight,
                ballDistance, maximumDiveBallDistance,
                trackedBallVelocity.magnitude, maximumDiveBallSpeed);
            if (automaticDiveBurstEnabled && body != null && !body.isKinematic &&
                IsGrounded() && lowBallOpportunity && FieldingBallControlPolicy.CanStartPhysicalDive(
                    true, true, true, true, distance, diveTriggerDistance, now, nextDiveAllowedAt))
            {
                physicalDiveDirection = offset / distance;
                physicalDiveActive = true;
                recoveryAnimationPlayed = false;
                physicalDiveEndsAt = now + Mathf.Max(0.05f, physicalDiveDuration);
                nextDiveAllowedAt = now + Mathf.Max(diveRecoveryCooldown,
                    physicalDiveDuration + physicalDiveRecoveryDuration);
                if (animationBridge != null) animationBridge.PlayDive();
                return;
            }

            float burstMultiplier = now < diveBurstEndsAt
                ? Mathf.Max(1f, diveBurstSpeedMultiplier) : 1f;
            if (animationBridge != null)
                animationBridge.SetMovement(moveSpeed * fieldingMovementMultiplier * burstMultiplier, true);

            Vector3 direction = offset / distance;
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            if (useRigidbodyMovement && body != null && !body.isKinematic)
            {
                body.MoveRotation(Quaternion.Slerp(body.rotation, targetRotation, turnSpeed * fieldingMovementMultiplier * Time.fixedDeltaTime));
                body.MovePosition(body.position + direction * moveSpeed * fieldingMovementMultiplier * burstMultiplier * Time.fixedDeltaTime);
            }
            else
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * fieldingMovementMultiplier * Time.fixedDeltaTime);
                transform.position += direction * moveSpeed * fieldingMovementMultiplier * burstMultiplier * Time.fixedDeltaTime;
            }
        }
    }
}
