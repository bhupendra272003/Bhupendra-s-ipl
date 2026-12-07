using UnityEngine;

namespace IPLLegends.Presentation
{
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
        /// signedError is a deterministic per-fielder value in [-1, 1], avoiding frame-dependent
        /// randomness and keeping offline match replays reproducible.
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