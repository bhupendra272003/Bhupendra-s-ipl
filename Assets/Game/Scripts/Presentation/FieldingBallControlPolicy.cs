using UnityEngine;

namespace IPLLegends.Presentation
{

    public enum RunOutFieldingDecision
    {
        HoldBall = 0,
        DirectThrow = 1,
        RelayThrow = 2
    }

    /// <summary>Pure validation and trajectory helpers for controlled fielder ball handling.</summary>
    public static class FieldingBallControlPolicy
    {
        private const float MaximumThrowErrorDegrees = 15f;

        public static bool ShouldAttemptAutomaticCollection(bool hasPossession, bool hasActiveDelivery,
            bool hasBall, bool hasFielder, bool hasHandAnchor, double currentTime, double nextAttemptTime)
        {
            if (double.IsNaN(currentTime) || double.IsInfinity(currentTime) ||
                double.IsNaN(nextAttemptTime) || double.IsInfinity(nextAttemptTime))
                return false;
            return !hasPossession && hasActiveDelivery && hasBall && hasFielder && hasHandAnchor &&
                   currentTime >= nextAttemptTime;
        }

        public static bool ShouldPlayRecoveryAnimation(bool recoveryWindowActive, bool alreadyPlayed, double currentTime, double recoveryEndsAt)
        {
            if (double.IsNaN(currentTime) || double.IsInfinity(currentTime) || double.IsNaN(recoveryEndsAt) || double.IsInfinity(recoveryEndsAt)) return false;
            return recoveryWindowActive && !alreadyPlayed && currentTime >= recoveryEndsAt;
        }

        public static bool TryCalculatePressureAdjustedAccuracy(float baseAccuracy, float pressure,
            float maximumPenalty, out float adjustedAccuracy)
        {
            adjustedAccuracy = 0f;
            if (!IsFinite(baseAccuracy) || !IsFinite(pressure) || !IsFinite(maximumPenalty) ||
                baseAccuracy < 0f || baseAccuracy > 100f || pressure < 0f || pressure > 1f ||
                maximumPenalty < 0f || maximumPenalty > 100f)
                return false;

            adjustedAccuracy = Mathf.Clamp(baseAccuracy - pressure * maximumPenalty, 0f, 100f);
            return true;
        }

        public static bool CanStartDiveBurst(bool hasActiveChase, float distanceToTarget,
            float triggerDistance, double currentTime, double nextAllowedTime)
        {
            if (!IsFinite(distanceToTarget) || !IsFinite(triggerDistance) ||
                double.IsNaN(currentTime) || double.IsInfinity(currentTime) ||
                double.IsNaN(nextAllowedTime) || double.IsInfinity(nextAllowedTime) ||
                distanceToTarget < 0f || triggerDistance <= 0f)
                return false;
            return hasActiveChase && distanceToTarget > 0f &&
                   distanceToTarget <= triggerDistance && currentTime >= nextAllowedTime;
        }

        public static bool CanStartPhysicalDive(bool hasRigidbody, bool isDynamicBody,
            bool isGrounded, bool hasActiveChase, float distanceToTarget,
            float triggerDistance, double currentTime, double nextAllowedTime)
        {
            return hasRigidbody && isDynamicBody && isGrounded &&
                CanStartDiveBurst(hasActiveChase, distanceToTarget, triggerDistance,
                    currentTime, nextAllowedTime);
        }

        public static bool CanAttemptLowBallDive(bool hasBallContext, float ballHeight,
            float maximumHeight, float distanceToBall, float maximumDistance,
            float ballSpeed, float maximumBallSpeed)
        {
            if (!IsFinite(ballHeight) || !IsFinite(maximumHeight) ||
                !IsFinite(distanceToBall) || !IsFinite(maximumDistance) ||
                !IsFinite(ballSpeed) || !IsFinite(maximumBallSpeed) ||
                maximumHeight < 0f || maximumDistance <= 0f || maximumBallSpeed < 0f ||
                distanceToBall < 0f || ballSpeed < 0f)
                return false;
            return hasBallContext && ballHeight >= 0f && ballHeight <= maximumHeight &&
                distanceToBall <= maximumDistance && ballSpeed <= maximumBallSpeed;
        }

        /// <summary>
        /// Selects a forward relay fielder inside the ball-to-wicket corridor. Lowest lateral
        /// deviation wins; array order is the deterministic tie-break.
        /// </summary>
        public static bool TrySelectRelayTarget(Vector3 ballPosition, Vector3 wicketPosition,
            Vector3[] candidatePositions, bool[] eligible, float maximumPassDistance,
            float corridorHalfWidth, out int selectedIndex)
        {
            selectedIndex = -1;
            if (!IsFinite(ballPosition) || !IsFinite(wicketPosition) ||
                !IsFinite(maximumPassDistance) || !IsFinite(corridorHalfWidth) ||
                maximumPassDistance <= 0f || corridorHalfWidth < 0f ||
                candidatePositions == null || eligible == null ||
                candidatePositions.Length != eligible.Length)
                return false;

            Vector3 route = wicketPosition - ballPosition;
            float routeLength = route.magnitude;
            if (!IsFinite(routeLength) || routeLength < 0.01f) return false;
            Vector3 direction = route / routeLength;
            float bestScore = float.PositiveInfinity;
            float maxPassSqr = maximumPassDistance * maximumPassDistance;
            float corridorSqr = corridorHalfWidth * corridorHalfWidth;

            for (int i = 0; i < candidatePositions.Length; i++)
            {
                if (!eligible[i] || !IsFinite(candidatePositions[i])) continue;
                Vector3 offset = candidatePositions[i] - ballPosition;
                float passSqr = offset.sqrMagnitude;
                if (passSqr < 0.01f || passSqr > maxPassSqr) continue;
                float progress = Vector3.Dot(offset, direction);
                if (progress <= 0f || progress >= routeLength) continue;
                float lateralSqr = (offset - direction * progress).sqrMagnitude;
                if (lateralSqr > corridorSqr) continue;

                float score = lateralSqr + passSqr * 0.05f;
                if (score < bestScore)
                {
                    bestScore = score;
                    selectedIndex = i;
                }
            }
            return selectedIndex >= 0;
        }


        /// <summary>
        /// Chooses a safe run-out response from caller-supplied, measured arrival estimates.
        /// Times are seconds from the decision instant; a positive safety margin is required.
        /// Invalid or non-running situations are rejected rather than guessed.
        /// </summary>
        public static bool TryChooseRunOutDecision(bool runnerIsCommitting,
            float runnerTimeToCrease, float directThrowTimeToWicket,
            float relayThrowTimeToWicket, bool relayAvailable,
            float safetyMargin, out RunOutFieldingDecision decision)
        {
            decision = RunOutFieldingDecision.HoldBall;
            if (!IsFinite(runnerTimeToCrease) || !IsFinite(directThrowTimeToWicket) ||
                !IsFinite(relayThrowTimeToWicket) || !IsFinite(safetyMargin) ||
                runnerTimeToCrease < 0f || directThrowTimeToWicket < 0f ||
                relayThrowTimeToWicket < 0f || safetyMargin < 0f)
                return false;

            if (!runnerIsCommitting) return true;
            if (directThrowTimeToWicket + safetyMargin < runnerTimeToCrease)
            {
                decision = RunOutFieldingDecision.DirectThrow;
                return true;
            }

            if (relayAvailable && relayThrowTimeToWicket + safetyMargin < runnerTimeToCrease)
            {
                decision = RunOutFieldingDecision.RelayThrow;
                return true;
            }

            decision = RunOutFieldingDecision.HoldBall;
            return true;
        }

        public static bool CanCollect(Vector3 fielderPosition, Vector3 ballPosition,
            Vector3 ballVelocity, float collectionRadius, float maximumCollectionSpeed)
        {
            if (!IsFinite(fielderPosition) || !IsFinite(ballPosition) || !IsFinite(ballVelocity) ||
                !IsFinite(collectionRadius) || !IsFinite(maximumCollectionSpeed) ||
                collectionRadius <= 0f || maximumCollectionSpeed < 0f)
                return false;

            return (fielderPosition - ballPosition).sqrMagnitude <= collectionRadius * collectionRadius &&
                   ballVelocity.sqrMagnitude <= maximumCollectionSpeed * maximumCollectionSpeed;
        }

        public static bool TryCalculateThrowVelocity(Vector3 origin, Vector3 target,
            float releaseSpeed, float loft, out Vector3 velocity)
        {
            return TryCalculateThrowVelocity(origin, target, releaseSpeed, loft, 100f, 0f, out velocity);
        }

        /// <summary>
        /// Accuracy 100 is a direct throw; lower ratings introduce a bounded lateral error.
        /// signedError is deterministic per fielder for reproducible offline match replays.
        /// </summary>
        public static bool TryCalculateThrowVelocity(Vector3 origin, Vector3 target,
            float releaseSpeed, float loft, float accuracy, float signedError, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (!IsFinite(origin) || !IsFinite(target) || !IsFinite(releaseSpeed) ||
                !IsFinite(loft) || !IsFinite(accuracy) || !IsFinite(signedError) ||
                releaseSpeed <= 0f || loft < 0f || loft > 1f ||
                accuracy < 0f || accuracy > 100f || signedError < -1f || signedError > 1f)
                return false;

            Vector3 direction = target - origin;
            if (direction.sqrMagnitude < 0.0001f) return false;
            direction.Normalize();

            float errorDegrees = (1f - accuracy / 100f) * MaximumThrowErrorDegrees * signedError;
            Vector3 rotationAxis = Vector3.up;
            if (Mathf.Abs(Vector3.Dot(direction.normalized, rotationAxis)) > 0.999f)
                rotationAxis = Vector3.right;
            direction = Quaternion.AngleAxis(errorDegrees, rotationAxis) * direction;

            Vector3 launchDirection = (direction + Vector3.up * loft).normalized;
            velocity = launchDirection * releaseSpeed;
            return IsFinite(velocity);
        }

        public static float StableFielderError(string fielderId)
        {
            if (string.IsNullOrWhiteSpace(fielderId)) return 0f;
            unchecked
            {
                uint hash = 2166136261;
                for (int i = 0; i < fielderId.Length; i++)
                    hash = (hash ^ fielderId[i]) * 16777619;
                return ((hash & 0xFFFF) / 32767.5f) - 1f;
            }
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool IsFinite(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
    }
}