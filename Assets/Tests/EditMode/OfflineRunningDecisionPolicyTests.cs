using NUnit.Framework;
using IPLLegends.Presentation;
using UnityEngine;

namespace IPLLegends.Tests
{
    public sealed class OfflineRunningDecisionPolicyTests
    {
        private static ShotContactResult Contact(float quality = 1f, Vector3? velocity = null)
        {
            return new ShotContactResult(
                new BattingShotCommand(BattingShotType.Ground, ShotDirection.Straight, 1f),
                ShotTimingGrade.Perfect, quality, 20f,
                velocity ?? new Vector3(0f, 0f, 20f));
        }

        [Test]
        public void RejectsRunWhenShotIsBoundaryLikely()
        {
            Assert.IsFalse(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(Contact(), 20f, 0, true));
        }

        [Test]
        public void RejectsRunWhenFielderIsTooClose()
        {
            Assert.IsFalse(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(
                Contact(velocity: new Vector3(0f, 0f, 12f)), 2f, 0, false));
        }

        [Test]
        public void AcceptsConservativeSingleRunWithClearance()
        {
            Assert.IsTrue(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(
                Contact(0.8f, new Vector3(0f, 0f, 14f)), 9f, 2, false));
        }

        [TestCase(-1)]
        [TestCase(10)]
        [TestCase(11)]
        public void RejectsInvalidWicketCounts(int wicketsLost)
        {
            Assert.IsFalse(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(
                Contact(), 9f, wicketsLost, false));
        }

        [Test]
        public void RejectsNegativeOrNonFiniteFielderDistance()
        {
            Assert.IsFalse(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(Contact(), -1f, 0, false));
            Assert.IsFalse(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(Contact(), float.NaN, 0, false));
            Assert.IsFalse(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(Contact(), float.PositiveInfinity, 0, false));
        }

        [Test]
        public void RejectsNonFiniteOrOutOfRangeContactEvidence()
        {
            Assert.IsFalse(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(
                Contact(float.NaN), 9f, 0, false));
            Assert.IsFalse(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(
                Contact(1.1f), 9f, 0, false));
            Assert.IsFalse(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(
                Contact(velocity: new Vector3(float.NaN, 0f, 20f)), 9f, 0, false));
            Assert.IsFalse(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(
                Contact(velocity: new Vector3(float.PositiveInfinity, 0f, 20f)), 9f, 0, false));
        }
    }
}
