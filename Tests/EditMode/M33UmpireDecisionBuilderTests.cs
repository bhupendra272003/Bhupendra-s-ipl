using System;
using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class M33UmpireDecisionBuilderTests
    {
        [Test]
        public void BuildsFairDotBallInput()
        {
            DeliveryAdjudicationInput input = M33UmpireDecisionBuilder.Build(
                "batter_01", "bowler_01", DeliveryCall.Fair, BoundaryResult.None,
                0, 0, ExtraType.None, 0);
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(input);
            Assert.AreEqual(0, outcome.TotalRuns);
            Assert.IsTrue(outcome.IsLegalBall);
            Assert.IsFalse(input.isWicket);
        }

        [Test]
        public void BuildsBatterRunInput()
        {
            DeliveryAdjudicationInput input = M33UmpireDecisionBuilder.Build(
                "batter_01", "bowler_01", DeliveryCall.Fair, BoundaryResult.None,
                3, 0, ExtraType.None, 0);
            Assert.AreEqual(3, DeliveryAdjudicator.Adjudicate(input).batterRuns);
        }

        [Test]
        public void BuildsFourAndSixBoundaryInputs()
        {
            DeliveryAdjudicationInput four = M33UmpireDecisionBuilder.Build(
                "batter_01", "bowler_01", DeliveryCall.Fair, BoundaryResult.Four,
                0, 0, ExtraType.None, 0);
            DeliveryAdjudicationInput six = M33UmpireDecisionBuilder.Build(
                "batter_01", "bowler_01", DeliveryCall.Fair, BoundaryResult.Six,
                0, 0, ExtraType.None, 0);
            Assert.AreEqual(4, DeliveryAdjudicator.Adjudicate(four).TotalRuns);
            Assert.AreEqual(6, DeliveryAdjudicator.Adjudicate(six).TotalRuns);
        }

        [Test]
        public void BuildsWideAndNoBallInputs()
        {
            DeliveryOutcome wide = DeliveryAdjudicator.Adjudicate(M33UmpireDecisionBuilder.Build(
                "batter_01", "bowler_01", DeliveryCall.Wide, BoundaryResult.None,
                0, 0, ExtraType.None, 0));
            DeliveryOutcome noBall = DeliveryAdjudicator.Adjudicate(M33UmpireDecisionBuilder.Build(
                "batter_01", "bowler_01", DeliveryCall.NoBall, BoundaryResult.None,
                0, 0, ExtraType.None, 0));
            Assert.AreEqual(1, wide.TotalRuns);
            Assert.IsFalse(wide.IsLegalBall);
            Assert.AreEqual(1, noBall.TotalRuns);
            Assert.IsTrue(noBall.IsNoBall);
        }

        [Test]
        public void BuildsByeAndLegByeExtras()
        {
            DeliveryOutcome bye = DeliveryAdjudicator.Adjudicate(M33UmpireDecisionBuilder.Build(
                "batter_01", "bowler_01", DeliveryCall.Fair, BoundaryResult.None,
                0, 0, ExtraType.Bye, 1));
            DeliveryOutcome legBye = DeliveryAdjudicator.Adjudicate(M33UmpireDecisionBuilder.Build(
                "batter_01", "bowler_01", DeliveryCall.Fair, BoundaryResult.None,
                0, 0, ExtraType.LegBye, 1));
            Assert.AreEqual(1, bye.TotalRuns);
            Assert.AreEqual(0, bye.BowlerConcededRuns);
            Assert.AreEqual(1, legBye.TotalRuns);
            Assert.AreEqual(0, legBye.BowlerConcededRuns);
        }

        [Test]
        public void RejectsBoundaryCombinedWithCompletedRuns()
        {
            Assert.Throws<InvalidOperationException>(() => M33UmpireDecisionBuilder.Build(
                "batter_01", "bowler_01", DeliveryCall.Fair, BoundaryResult.Four,
                0, 1, ExtraType.None, 0));
        }

        [Test]
        public void RejectsIncompatibleExtraCalls()
        {
            Assert.Throws<InvalidOperationException>(() => M33UmpireDecisionBuilder.Build(
                "batter_01", "bowler_01", DeliveryCall.Wide, BoundaryResult.None,
                0, 0, ExtraType.Bye, 1));
            Assert.Throws<InvalidOperationException>(() => M33UmpireDecisionBuilder.Build(
                "batter_01", "bowler_01", DeliveryCall.Fair, BoundaryResult.None,
                0, 0, ExtraType.Wide, 1));
        }

        [Test]
        public void RejectsMissingPlayersAndOutOfRangeRuns()
        {
            Assert.Throws<ArgumentException>(() => M33UmpireDecisionBuilder.Build(
                "", "bowler_01", DeliveryCall.Fair, BoundaryResult.None, 0, 0, ExtraType.None, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => M33UmpireDecisionBuilder.Build(
                "batter_01", "bowler_01", DeliveryCall.Fair, BoundaryResult.None, 7, 0, ExtraType.None, 0));
        }
    }
}