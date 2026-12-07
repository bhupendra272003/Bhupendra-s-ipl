namespace IPLLegends.Presentation
{
    /// <summary>Conservative CPU single-run policy. It never awards runs; it only decides intent.</summary>
    public static class OfflineRunningDecisionPolicy
    {
        public static bool ShouldAttemptSingleRun(ShotContactResult contact,
            float nearestFielderDistance, int wicketsLost, bool boundaryLikely)
        {
            if (boundaryLikely || wicketsLost >= 10) return false;
            if (contact.TimingQuality01 < 0.42f || contact.OutgoingVelocity.sqrMagnitude < 36f)
                return false;
            if (float.IsNaN(nearestFielderDistance) || float.IsInfinity(nearestFielderDistance))
                return false;
            float minimumClearance = contact.OutgoingVelocity.magnitude > 22f ? 4.5f : 6.5f;
            return nearestFielderDistance >= minimumClearance;
        }
    }
}
