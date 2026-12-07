using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FielderThrowAccuracyPolicyTests
    {
        [Test]
        public void PerfectAccuracyKeepsThrowOnTarget()
        {
            Assert.IsTrue(FieldingBallControlPolicy.TryCalculateThrowVelocity(
                Vector3.zero, Vector3.forward * 20f, 22f, 0.1f, 100f, 1f, out Vector3 velocity));
            Assert.AreEqual(0f, velocity.x, 0.0001f);
            Assert.Greater(velocity.z, 0f);
        }

        [Test]
        public void LowerAccuracyProducesBoundedLateralDeviation()
        {
            Assert.IsTrue(FieldingBallControlPolicy.TryCalculateThrowVelocity(
                Vector3.zero, Vector3.forward * 20f, 22f, 0f, 0f, 1f, out Vector3 velocity));
            Assert.Greater(Mathf.Abs(velocity.x), 0.1f);
            Assert.AreEqual(22f, velocity.magnitude, 0.001f);
        }

        [Test]
        public void AccuracyAndErrorAreClampedByValidationRatherThanSilentlyAccepted()
        {
            Assert.IsFalse(FieldingBallControlPolicy.TryCalculateThrowVelocity(
                Vector3.zero, Vector3.forward, 22f, 0.1f, 101f, 0f, out _));
            Assert.IsFalse(FieldingBallControlPolicy.TryCalculateThrowVelocity(
                Vector3.zero, Vector3.forward, 22f, 0.1f, 80f, 1.1f, out _));
        }

        [Test]
        public void StableFielderErrorIsRepeatableAndBounded()
        {
            float first = FieldingBallControlPolicy.StableFielderError("fielder-07");
            float second = FieldingBallControlPolicy.StableFielderError("fielder-07");
            Assert.AreEqual(first, second);
            Assert.That(first, Is.InRange(-1f, 1f));
        }

        [Test]
        public void LegacyThrowPolicyRemainsAnAccurateThrow()
        {
            Assert.IsTrue(FieldingBallControlPolicy.TryCalculateThrowVelocity(
                Vector3.zero, Vector3.forward, 20f, 0.1f, out Vector3 velocity));
            Assert.AreEqual(0f, velocity.x, 0.0001f);
        }
    }
}