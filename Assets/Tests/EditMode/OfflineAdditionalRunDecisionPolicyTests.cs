using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class OfflineAdditionalRunDecisionPolicyTests
    {
        [Test]
        public void AllowsAdditionalRunWhenBallIsLooseAndFieldersHaveClearance()
        {
            Assert.IsTrue(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                1, 3, true, false, false, 9f, 6f));
        }

        [Test]
        public void AllowsThirdRunOnlyWhenConfiguredLimitPermitsIt()
        {
            Assert.IsTrue(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                2, 3, true, false, false, 10f, 4f));
            Assert.IsFalse(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                2, 2, true, false, false, 10f, 4f));
        }

        [Test]
        public void RejectsAttemptBeforeFirstRunCompletesOrWhenLimitIsReached()
        {
            Assert.IsFalse(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                0, 3, true, false, false, 10f, 4f));
            Assert.IsFalse(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                3, 3, true, false, false, 10f, 4f));
        }

        [Test]
        public void RejectsDeadBoundaryOrControlledBall()
        {
            Assert.IsFalse(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                1, 3, false, false, false, 10f, 4f));
            Assert.IsFalse(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                1, 3, true, true, false, 10f, 4f));
            Assert.IsFalse(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                1, 3, true, false, true, 10f, 4f));
        }

        [Test]
        public void RejectsInsufficientClearanceOrBallMovingTooFast()
        {
            Assert.IsFalse(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                1, 3, true, false, false, 7.99f, 4f));
            Assert.IsFalse(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                1, 3, true, false, false, 10f, 14.01f));
        }

        [Test]
        public void RejectsMalformedDistanceSpeedAndRunLimitEvidence()
        {
            Assert.IsFalse(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                1, 4, true, false, false, 10f, 4f));
            Assert.IsFalse(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                1, 3, true, false, false, float.NaN, 4f));
            Assert.IsFalse(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                1, 3, true, false, false, 10f, float.PositiveInfinity));
            Assert.IsFalse(OfflineAdditionalRunDecisionPolicy.ShouldAttemptAdditionalRun(
                1, 3, true, false, false, 10f, -1f));
        }
    }
}
