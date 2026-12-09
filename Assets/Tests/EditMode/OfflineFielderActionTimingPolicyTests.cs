using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class OfflineFielderActionTimingPolicyTests
    {
        [Test]
        public void SchedulesDecisionAfterConfiguredDelay()
        {
            Assert.IsTrue(OfflineFielderActionTimingPolicy.TryScheduleDecision(
                10f, 0.18f, out float readyAt));
            Assert.AreEqual(10.18f, readyAt, 0.0001f);
            Assert.IsFalse(OfflineFielderActionTimingPolicy.IsDecisionReady(10.17f, readyAt));
            Assert.IsTrue(OfflineFielderActionTimingPolicy.IsDecisionReady(10.18f, readyAt));
        }

        [Test]
        public void AllowsImmediateDecisionWhenDelayIsZero()
        {
            Assert.IsTrue(OfflineFielderActionTimingPolicy.TryScheduleDecision(
                5f, 0f, out float readyAt));
            Assert.IsTrue(OfflineFielderActionTimingPolicy.IsDecisionReady(5f, readyAt));
        }

        [Test]
        public void RejectsInvalidClockOrDelayEvidence()
        {
            Assert.IsFalse(OfflineFielderActionTimingPolicy.TryScheduleDecision(
                float.NaN, 0.2f, out _));
            Assert.IsFalse(OfflineFielderActionTimingPolicy.TryScheduleDecision(
                1f, float.PositiveInfinity, out _));
            Assert.IsFalse(OfflineFielderActionTimingPolicy.TryScheduleDecision(
                1f, -0.1f, out _));
            Assert.IsFalse(OfflineFielderActionTimingPolicy.IsDecisionReady(
                float.PositiveInfinity, 1f));
        }
    }
}
