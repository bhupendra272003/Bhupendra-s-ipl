using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class OfflineRunningDecisionPolicyTests
    {
        [Test]
        public void RejectsRunWhenShotIsBoundaryLikely()
        {
            ShotContactResult contact = new ShotContactResult(
                new BattingShotCommand(BattingShotType.Ground, ShotDirection.Straight, 1f),
                ShotTimingGrade.Perfect, 1f, 20f, new UnityEngine.Vector3(0f, 0f, 20f));
            Assert.IsFalse(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(contact, 20f, 0, true));
        }

        [Test]
        public void RejectsRunWhenFielderIsTooClose()
        {
            ShotContactResult contact = new ShotContactResult(
                new BattingShotCommand(BattingShotType.Ground, ShotDirection.Straight, 1f),
                ShotTimingGrade.Perfect, 1f, 20f, new UnityEngine.Vector3(0f, 0f, 12f));
            Assert.IsFalse(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(contact, 2f, 0, false));
        }

        [Test]
        public void AcceptsConservativeSingleRunWithClearance()
        {
            ShotContactResult contact = new ShotContactResult(
                new BattingShotCommand(BattingShotType.Ground, ShotDirection.Straight, 1f),
                ShotTimingGrade.Good, 0.8f, 20f, new UnityEngine.Vector3(0f, 0f, 14f));
            Assert.IsTrue(OfflineRunningDecisionPolicy.ShouldAttemptSingleRun(contact, 9f, 2, false));
        }
    }
}
