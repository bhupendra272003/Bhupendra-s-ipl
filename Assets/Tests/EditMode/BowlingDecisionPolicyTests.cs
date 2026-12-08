using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class BowlingDecisionPolicyTests
    {
        [Test]
        public void SpinWeaknessAndGripSelectSpinPlan()
        {
            Assert.IsTrue(BowlingDecisionPolicy.TryRecommend(
                0.45f, 0.35f, 0.9f, 0.2f, 0.85f, 8f, 48, 7, 2, 4, out var result));
            Assert.AreEqual(BowlingPlanType.LegSpin, result.Delivery);
        }

        [Test]
        public void HighPressureAndFewWicketsSelectYorker()
        {
            Assert.IsTrue(BowlingDecisionPolicy.TryRecommend(
                0.5f, 0.6f, 0.2f, 0.75f, 0.3f, 13f, 10, 2, 1, 4, out var result));
            Assert.AreEqual(BowlingLengthPlan.Yorker, result.Length);
        }

        [Test]
        public void AggressiveBatterWithWeakFootworkGetsShortBodyPlan()
        {
            Assert.IsTrue(BowlingDecisionPolicy.TryRecommend(
                0.9f, 0.2f, 0.3f, 0.5f, 0.2f, 9f, 30, 6, 1, 4, out var result));
            Assert.AreEqual(BowlingLengthPlan.Short, result.Length);
            Assert.AreEqual(BowlingLinePlan.Body, result.Line);
        }

        [Test]
        public void RejectsInvalidInputsAndBowlerQuotaExhaustion()
        {
            Assert.IsFalse(BowlingDecisionPolicy.TryRecommend(
                0.5f, 0.5f, 0.5f, 0.5f, 0.5f, -1f, 30, 6, 1, 4, out _));
            Assert.IsFalse(BowlingDecisionPolicy.TryRecommend(
                0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 8f, 30, 6, 4, 4, out _));
            Assert.IsFalse(BowlingDecisionPolicy.TryRecommend(
                float.NaN, 0.5f, 0.5f, 0.5f, 0.5f, 8f, 30, 6, 1, 4, out _));
        }
    }
}