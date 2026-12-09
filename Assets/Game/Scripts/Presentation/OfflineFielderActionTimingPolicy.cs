using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>Deterministic timing guards for delayed offline fielder decisions.</summary>
    public static class OfflineFielderActionTimingPolicy
    {
        public static bool TryScheduleDecision(float now, float delay, out float readyAt)
        {
            readyAt = 0f;
            if (!IsFinite(now) || !IsFinite(delay) || delay < 0f) return false;
            readyAt = now + delay;
            return IsFinite(readyAt);
        }

        public static bool IsDecisionReady(float now, float readyAt)
        {
            return IsFinite(now) && IsFinite(readyAt) && now >= readyAt;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
