using System;
using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Projects a tracked ball contact along its incoming velocity to the wicket plane.</summary>
    public static class LbwReviewPathProjection
    {
        public static bool TryProject(Transform wicket, Vector3 impactPoint,
            Vector3 incomingVelocity, float stumpHalfWidth, float stumpHeight,
            out bool pathHitsWickets)
        {
            pathHitsWickets = false;
            if (wicket == null || !IsFinite(impactPoint) || !IsFinite(incomingVelocity) ||
                !IsFinite(stumpHalfWidth) || !IsFinite(stumpHeight) ||
                stumpHalfWidth <= 0f || stumpHeight <= 0f ||
                Mathf.Abs(incomingVelocity.sqrMagnitude) < 0.0001f)
                return false;

            Vector3 localPoint = wicket.InverseTransformPoint(impactPoint);
            Vector3 localVelocity = wicket.InverseTransformDirection(incomingVelocity);
            if (Mathf.Abs(localVelocity.z) < 0.001f) return false;
            double secondsToPlane = -localPoint.z / localVelocity.z;
            if (double.IsNaN(secondsToPlane) || double.IsInfinity(secondsToPlane) || secondsToPlane < 0d)
                return false;

            Vector3 localGravity = wicket.InverseTransformDirection(Physics.gravity);
            double projectedX = localPoint.x + localVelocity.x * secondsToPlane;
            double projectedY = localPoint.y + localVelocity.y * secondsToPlane +
                0.5d * localGravity.y * secondsToPlane * secondsToPlane;
            pathHitsWickets = Math.Abs(projectedX) <= stumpHalfWidth &&
                projectedY >= 0d && projectedY <= stumpHeight;
            return true;
        }

        private static bool IsFinite(Vector3 value) =>
            IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
