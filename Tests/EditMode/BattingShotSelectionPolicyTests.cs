using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class BattingShotSelectionPolicyTests
    {
        [Test]
        public void HighRiskLowWicketSituationRecommendsDefence()
        {
            Assert.IsTrue(BattingShotSelectionPolicy.TryRecommend(
                7f, 1, 8f, 0.2f, 0.5f, 0.4f, out var result));
            Assert.AreEqual(BattingShotType.Defensive, result.ShotType);
        }

        [Test]
        public void StrongChaseAndGoodOpportunityCanRecommendLoft()
        {
            Assert.IsTrue(BattingShotSelectionPolicy.TryRecommend(
                16f, 7, 3f, 0.9f, 0.9f, 0.85f, out var result));
            Assert.AreEqual(BattingShotType.Loft, result.ShotType);
        }

        [Test]
        public void BalancedSituationPrefersGroundShot()
        {
            Assert.IsTrue(BattingShotSelectionPolicy.TryRecommend(
                8f, 6, 10f, 0.5f, 0.6f, 0.7f, out var result));
            Assert.AreEqual(BattingShotType.Ground, result.ShotType);
        }

        [Test]
        public void RejectsInvalidAndNonFiniteInputs()
        {
            Assert.IsFalse(BattingShotSelectionPolicy.TryRecommend(
                -1f, 6, 10f, 0.5f, 0.6f, 0.7f, out _));
            Assert.IsFalse(BattingShotSelectionPolicy.TryRecommend(
                8f, 11, 10f, 0.5f, 0.6f, 0.7f, out _));
            Assert.IsFalse(BattingShotSelectionPolicy.TryRecommend(
                8f, 6, float.NaN, 0.5f, 0.6f, 0.7f, out _));
            Assert.IsFalse(BattingShotSelectionPolicy.TryRecommend(
                8f, 6, 10f, 1.5f, 0.6f, 0.7f, out _));
        }
    }
}