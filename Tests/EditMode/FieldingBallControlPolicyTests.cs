using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FieldingBallControlPolicyTests
    {
        [Test]
        public void AutomaticCollectionRetriesOnlyWhenDeliveryAndReferencesAreReady()
        {
            Assert.IsTrue(FieldingBallControlPolicy.ShouldAttemptAutomaticCollection(
                false, true, true, true, true, 2.0, 1.8));
            Assert.IsFalse(FieldingBallControlPolicy.ShouldAttemptAutomaticCollection(
                false, true, true, true, true, 1.7, 1.8));
            Assert.IsFalse(FieldingBallControlPolicy.ShouldAttemptAutomaticCollection(
                true, true, true, true, true, 2.0, 1.0));
            Assert.IsFalse(FieldingBallControlPolicy.ShouldAttemptAutomaticCollection(
                false, false, true, true, true, 2.0, 1.0));
            Assert.IsFalse(FieldingBallControlPolicy.ShouldAttemptAutomaticCollection(
                false, true, true, true, false, 2.0, 1.0));
        }

        [Test]
        public void AutomaticCollectionRejectsNonFiniteRetryTimes()
        {
            Assert.IsFalse(FieldingBallControlPolicy.ShouldAttemptAutomaticCollection(
                false, true, true, true, true, double.NaN, 0.0));
        }

        [Test]
        public void DiveBurstRequiresActiveChaseCloseRangeAndExpiredCooldown()
        {
            Assert.IsTrue(FieldingBallControlPolicy.CanStartDiveBurst(true, 2.5f, 3.2f, 5.0, 4.0));
            Assert.IsFalse(FieldingBallControlPolicy.CanStartDiveBurst(false, 2.5f, 3.2f, 5.0, 4.0));
            Assert.IsFalse(FieldingBallControlPolicy.CanStartDiveBurst(true, 4.0f, 3.2f, 5.0, 4.0));
            Assert.IsFalse(FieldingBallControlPolicy.CanStartDiveBurst(true, 2.5f, 3.2f, 3.0, 4.0));
            Assert.IsFalse(FieldingBallControlPolicy.CanStartDiveBurst(true, float.NaN, 3.2f, 5.0, 4.0));
        }

        [Test]
        public void AllowsCollectionInsideRadiusAtControlledSpeed()
        {
            Assert.IsTrue(FieldingBallControlPolicy.CanCollect(
                Vector3.zero, Vector3.right, Vector3.forward * 3f, 1.2f, 8f));
        }

        [Test]
        public void RejectsCollectionOutsideRadius()
        {
            Assert.IsFalse(FieldingBallControlPolicy.CanCollect(
                Vector3.zero, Vector3.right * 2f, Vector3.zero, 1f, 8f));
        }

        [Test]
        public void RejectsCollectionWhenBallIsMovingTooFast()
        {
            Assert.IsFalse(FieldingBallControlPolicy.CanCollect(
                Vector3.zero, Vector3.right * 0.2f, Vector3.forward * 12f, 1f, 8f));
        }

        [Test]
        public void CalculatesFiniteThrowVelocityAtRequestedSpeed()
        {
            bool valid = FieldingBallControlPolicy.TryCalculateThrowVelocity(
                Vector3.zero, new Vector3(10f, 0f, 0f), 20f, 0.2f, out Vector3 velocity);

            Assert.IsTrue(valid);
            Assert.AreEqual(20f, velocity.magnitude, 0.001f);
            Assert.Greater(velocity.y, 0f);
            Assert.Greater(velocity.x, 0f);
        }

        [Test]
        public void RejectsThrowWithoutTargetOrValidSpeed()
        {
            Assert.IsFalse(FieldingBallControlPolicy.TryCalculateThrowVelocity(
                Vector3.zero, Vector3.zero, 20f, 0.2f, out _));
            Assert.IsFalse(FieldingBallControlPolicy.TryCalculateThrowVelocity(
                Vector3.zero, Vector3.forward, 0f, 0.2f, out _));
        }

        [Test]
        public void RejectsNonFiniteCollectionEvidence()
        {
            Assert.IsFalse(FieldingBallControlPolicy.CanCollect(
                Vector3.zero, new Vector3(float.NaN, 0f, 0f),
                Vector3.zero, 1f, 8f));
        }
    }
}