namespace IPLLegends.Presentation
{
    /// <summary>
    /// Conservative continuation policy for an offline CPU batting side.
    /// It only authorizes another run intent; crease and run-out adjudication remain authoritative.
    /// </summary>
    public static class OfflineAdditionalRunDecisionPolicy
    {
        public const float MinimumFielderClearance = 8f;
        public const float MaximumLooseBallSpeed = 14f;
        public const int MaximumRunsPerShot = 3;

        public static bool ShouldAttemptAdditionalRun(int completedRuns, int maximumRunsPerShot,
            bool deliveryLive, bool boundaryReached, bool fielderHasPossession,
            float nearestFielderDistance, float ballSpeed)
        {
            if (maximumRunsPerShot < 1 || maximumRunsPerShot > MaximumRunsPerShot ||
                completedRuns < 1 || completedRuns >= maximumRunsPerShot ||
                !deliveryLive || boundaryReached || fielderHasPossession)
                return false;

            if (!IsFinite(nearestFielderDistance) ||
                nearestFielderDistance < MinimumFielderClearance)
                return false;

            if (!IsFinite(ballSpeed) || ballSpeed < 0f ||
                ballSpeed > MaximumLooseBallSpeed)
                return false;

            return true;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
