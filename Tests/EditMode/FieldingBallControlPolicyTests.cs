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
        public void RecoveryAnimationTriggersExactlyOnceAfterRecoveryWindow()
        {
            Assert.IsFalse(FieldingBallControlPolicy.ShouldPlayRecoveryAnimation(true, false, 4.9, 5.0));
            Assert.IsTrue(FieldingBallControlPolicy.ShouldPlayRecoveryAnimation(true, false, 5.0, 5.0));
            Assert.IsFalse(FieldingBallControlPolicy.ShouldPlayRecoveryAnimation(true, true, 5.1, 5.0));
            Assert.IsFalse(FieldingBallControlPolicy.ShouldPlayRecoveryAnimation(false, false, 5.1, 5.0));
            Assert.IsFalse(FieldingBallControlPolicy.ShouldPlayRecoveryAnimation(true, false, double.NaN, 5.0));
        }

        [Test]
        public void PossessionLockPreventsDuplicateAutomaticCollectionAttempts()
        {
            Assert.IsTrue(FieldingBallControlPolicy.ShouldAttemptAutomaticCollection(
                false, true, true, true, true, 3.0, 2.0));
            Assert.IsFalse(FieldingBallControlPolicy.ShouldAttemptAutomaticCollection(
                true, true, true, true, true, 3.1, 2.0));
            Assert.IsFalse(FieldingBallControlPolicy.ShouldAttemptAutomaticCollection(
                true, true, true, true, true, 3.2, 2.0));
        }

        [Test]
        public void PressureReducesThrowAccuracyWithinConfiguredBound()
        {
            Assert.IsTrue(FieldingBallControlPolicy.TryCalculatePressureAdjustedAccuracy(
                90f, 0f, 18f, out float calm));
            Assert.AreEqual(90f, calm, 0.001f);
            Assert.IsTrue(FieldingBallControlPolicy.TryCalculatePressureAdjustedAccuracy(
                90f, 0.5f, 18f, out float pressured));
            Assert.AreEqual(81f, pressured, 0.001f);
            Assert.IsTrue(FieldingBallControlPolicy.TryCalculatePressureAdjustedAccuracy(
                10f, 1f, 18f, out float minimum));
            Assert.AreEqual(0f, minimum, 0.001f);
        }

        [Test]
        public void PressureAccuracyRejectsOutOfRangeAndNonFiniteInputs()
        {
            Assert.IsFalse(FieldingBallControlPolicy.TryCalculatePressureAdjustedAccuracy(
                90f, 1.1f, 18f, out _));
            Assert.IsFalse(FieldingBallControlPolicy.TryCalculatePressureAdjustedAccuracy(
                float.NaN, 0.5f, 18f, out _));
            Assert.IsFalse(FieldingBallControlPolicy.TryCalculatePressureAdjustedAccuracy(
                90f, 0.5f, -1f, out _));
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
        public void PhysicalDiveRequiresDynamicBodyGroundContactAndEligibleChase()
        {
            Assert.IsTrue(FieldingBallControlPolicy.CanStartPhysicalDive(
                true, true, true, true, 2.0f, 3.2f, 5.0, 4.0));
            Assert.IsFalse(FieldingBallControlPolicy.CanStartPhysicalDive(
                false, true, true, true, 2.0f, 3.2f, 5.0, 4.0));
            Assert.IsFalse(FieldingBallControlPolicy.CanStartPhysicalDive(
                true, false, true, true, 2.0f, 3.2f, 5.0, 4.0));
            Assert.IsFalse(FieldingBallControlPolicy.CanStartPhysicalDive(
                true, true, false, true, 2.0f, 3.2f, 5.0, 4.0));
            Assert.IsFalse(FieldingBallControlPolicy.CanStartPhysicalDive(
                true, true, true, false, 2.0f, 3.2f, 5.0, 4.0));
        }

        [Test]
        public void PhysicalDiveRespectsDistanceCooldownAndInvalidValues()
        {
            Assert.IsFalse(FieldingBallControlPolicy.CanStartPhysicalDive(
                true, true, true, true, 4.0f, 3.2f, 5.0, 4.0));
            Assert.IsFalse(FieldingBallControlPolicy.CanStartPhysicalDive(
                true, true, true, true, 2.0f, 3.2f, 3.0, 4.0));
            Assert.IsFalse(FieldingBallControlPolicy.CanStartPhysicalDive(
                true, true, true, true, float.NaN, 3.2f, 5.0, 4.0));
        }

        [Test]
        public void LowBallDiveRequiresGroundedOpportunityWithinHeightDistanceAndSpeedLimits()
        {
            Assert.IsTrue(FieldingBallControlPolicy.CanAttemptLowBallDive(
                true, 0.6f, 1.25f, 2.0f, 4.5f, 8f, 24f));
            Assert.IsFalse(FieldingBallControlPolicy.CanAttemptLowBallDive(
                false, 0.6f, 1.25f, 2.0f, 4.5f, 8f, 24f));
            Assert.IsFalse(FieldingBallControlPolicy.CanAttemptLowBallDive(
                true, 1.8f, 1.25f, 2.0f, 4.5f, 8f, 24f));
            Assert.IsFalse(FieldingBallControlPolicy.CanAttemptLowBallDive(
                true, 0.6f, 1.25f, 5.0f, 4.5f, 8f, 24f));
            Assert.IsFalse(FieldingBallControlPolicy.CanAttemptLowBallDive(
                true, 0.6f, 1.25f, 2.0f, 4.5f, 28f, 24f));
        }

        [Test]
        public void LowBallDiveRejectsNonFiniteAndNegativeMeasurements()
        {
            Assert.IsFalse(FieldingBallControlPolicy.CanAttemptLowBallDive(
                true, float.NaN, 1.25f, 2.0f, 4.5f, 8f, 24f));
            Assert.IsFalse(FieldingBallControlPolicy.CanAttemptLowBallDive(
                true, 0.6f, 1.25f, -1f, 4.5f, 8f, 24f));
        }

        [Test]
        public void RelaySelectionChoosesForwardCandidateClosestToThrowCorridor()
        {
            Vector3[] positions =
            {
                new Vector3(5f, 0f, 3f),
                new Vector3(8f, 0f, 0.5f),
                new Vector3(12f, 0f, 0f)
            };
            bool[] eligible = { true, true, true };

            bool selected = FieldingBallControlPolicy.TrySelectRelayTarget(
                Vector3.zero, new Vector3(20f, 0f, 0f), positions, eligible,
                18f, 4f, out int index);

            Assert.IsTrue(selected);
            Assert.AreEqual(1, index);
        }

        [Test]
        public void RelaySelectionRejectsIneligibleBehindOrOutOfCorridorCandidates()
        {
            Vector3[] positions =
            {
                new Vector3(-2f, 0f, 0f),
                new Vector3(5f, 0f, 8f),
                new Vector3(19f, 0f, 0f)
            };
            bool[] eligible = { true, true, false };

            Assert.IsFalse(FieldingBallControlPolicy.TrySelectRelayTarget(
                Vector3.zero, new Vector3(20f, 0f, 0f), positions, eligible,
                18f, 4f, out int index));
            Assert.AreEqual(-1, index);
        }

        [Test]
        public void RelaySelectionUsesStableArrayOrderForExactTies()
        {
            Vector3[] positions =
            {
                new Vector3(6f, 0f, 1f),
                new Vector3(6f, 0f, -1f)
            };
            bool[] eligible = { true, true };

            Assert.IsTrue(FieldingBallControlPolicy.TrySelectRelayTarget(
                Vector3.zero, new Vector3(20f, 0f, 0f), positions, eligible,
                18f, 2f, out int index));
            Assert.AreEqual(0, index);
        }

        [Test]
        public void RelaySelectionRejectsMismatchedOrInvalidInputs()
        {
            Assert.IsFalse(FieldingBallControlPolicy.TrySelectRelayTarget(
                Vector3.zero, Vector3.right * 10f, new[] { Vector3.right },
                new bool[0], 18f, 4f, out _));
            Assert.IsFalse(FieldingBallControlPolicy.TrySelectRelayTarget(
                Vector3.zero, Vector3.zero, new[] { Vector3.right },
                new[] { true }, 18f, 4f, out _));
            Assert.IsFalse(FieldingBallControlPolicy.TrySelectRelayTarget(
                Vector3.zero, Vector3.right * 10f, new[] { Vector3.right },
                new[] { true }, 0f, 4f, out _));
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