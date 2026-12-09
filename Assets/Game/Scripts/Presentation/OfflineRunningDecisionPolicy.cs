namespace IPLLegends.Presentation
{
    /// <summary>Conservative CPU single-run policy. It never awards runs; it only decides intent.</summary>
    public static class OfflineRunningDecisionPolicy
    {
        public static bool ShouldAttemptSingleRun(ShotContactResult contact,
            float nearestFielderDistance, int wicketsLost, bool boundaryLikely)
        {
            // Reject malformed observations before evaluating gameplay thresholds.
            // The innings rules cap wickets at ten and a distance cannot be negative.
            if (boundaryLikely || wicketsLost < 0 || wicketsLost >= 10 ||
                !IsFinite(nearestFielderDistance) || nearestFielderDistance < 0f)
                return false;

            float timingQuality = contact.TimingQuality01;
            UnityEngine.Vector3 velocity = contact.OutgoingVelocity;
            if (!IsFinite(timingQuality) || timingQuality < 0.42f || timingQuality > 1f ||
                !IsFinite(velocity.x) || !IsFinite(velocity.y) || !IsFinite(velocity.z))
                return false;

            float speedSquared = velocity.sqrMagnitude;
            if (!IsFinite(speedSquared) || speedSquared < 36f)
                return false;

            float speed = UnityEngine.Mathf.Sqrt(speedSquared);
            float minimumClearance = speed > 22f ? 4.5f : 6.5f;
            return nearestFielderDistance >= minimumClearance;
        }

        private static bool IsFinite(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
