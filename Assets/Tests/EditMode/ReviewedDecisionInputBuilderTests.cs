using System;
using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class ReviewedDecisionInputBuilderTests
    {
        private static DecisionReviewWindowResolution Create(string deliveryId,
            ReviewableDecision original, ReviewableDecision final, ReviewResolution result)
        {
            return new DecisionReviewWindowResolution
            {
                deliveryId = deliveryId,
                requestingTeamId = "home",
                originalDecision = original,
                review = new DecisionReviewResult
                {
                    requestingTeamId = "home",
                    originalDecision = original,
                    finalDecision = final,
                    resolution = result,
                    reviewsRemaining = 1
                }
            };
        }

        [Test]
        public void BuildsAnOverturnedOutAsNotOutAndPreservesCompletedRuns()
        {
            var resolution = Create("delivery-1", ReviewableDecision.Out,
                ReviewableDecision.NotOut, ReviewResolution.Overturned);
            DeliveryAdjudicationInput input = ReviewedDecisionInputBuilder.Build(
                resolution, "delivery-1", "striker", "bowler", 2, WicketKind.None);
            Assert.IsFalse(input.isWicket);
            Assert.AreEqual(WicketKind.None, input.wicketKind);
            Assert.AreEqual(2, input.completedRuns);
        }

        [Test]
        public void BuildsAnOverturnedNotOutAsTheSpecifiedNonFieldingWicket()
        {
            var resolution = Create("delivery-1", ReviewableDecision.NotOut,
                ReviewableDecision.Out, ReviewResolution.Overturned);
            DeliveryAdjudicationInput input = ReviewedDecisionInputBuilder.Build(
                resolution, "delivery-1", "striker", "bowler", 0, WicketKind.LBW);
            Assert.IsTrue(input.isWicket);
            Assert.AreEqual(WicketKind.LBW, input.wicketKind);
            Assert.AreEqual("striker", input.dismissedPlayerId);
        }

        [Test]
        public void PreservesNoBallCallWhenReviewedDismissalBecomesNotOut()
        {
            var resolution = Create("delivery-1", ReviewableDecision.Out,
                ReviewableDecision.NotOut, ReviewResolution.Overturned);
            DeliveryAdjudicationInput input = ReviewedDecisionInputBuilder.Build(
                resolution, "delivery-1", "striker", "bowler", DeliveryCall.NoBall,
                0, WicketKind.None);
            Assert.AreEqual(DeliveryCall.NoBall, input.call);
            Assert.IsFalse(input.isWicket);
        }

        [Test]
        public void PreservesWideCallWhenReviewedDismissalBecomesNotOut()
        {
            var resolution = Create("delivery-1", ReviewableDecision.Out,
                ReviewableDecision.NotOut, ReviewResolution.Overturned);
            DeliveryAdjudicationInput input = ReviewedDecisionInputBuilder.Build(
                resolution, "delivery-1", "striker", "bowler", DeliveryCall.Wide,
                0, WicketKind.None);
            Assert.AreEqual(DeliveryCall.Wide, input.call);
            Assert.IsFalse(input.isWicket);
        }

        [Test]
        public void RejectsOutOnAnIllegalDeliveryCall()
        {
            var resolution = Create("delivery-1", ReviewableDecision.NotOut,
                ReviewableDecision.Out, ReviewResolution.Overturned);
            Assert.Throws<ArgumentException>(() => ReviewedDecisionInputBuilder.Build(
                resolution, "delivery-1", "striker", "bowler", DeliveryCall.NoBall,
                0, WicketKind.LBW));
        }

        [Test]
        public void RejectsResolutionForStaleDelivery()
        {
            var resolution = Create("delivery-1", ReviewableDecision.Out,
                ReviewableDecision.NotOut, ReviewResolution.Overturned);
            Assert.Throws<InvalidOperationException>(() => ReviewedDecisionInputBuilder.Build(
                resolution, "delivery-2", "striker", "bowler", 0, WicketKind.None));
        }

        [Test]
        public void RejectsInconsistentResolutionAndFinalDecision()
        {
            var resolution = Create("delivery-1", ReviewableDecision.Out,
                ReviewableDecision.NotOut, ReviewResolution.Upheld);
            Assert.Throws<InvalidOperationException>(() => ReviewedDecisionInputBuilder.Build(
                resolution, "delivery-1", "striker", "bowler", 0, WicketKind.None));
        }

        [Test]
        public void RejectsFieldingDismissalKinds()
        {
            var resolution = Create("delivery-1", ReviewableDecision.NotOut,
                ReviewableDecision.Out, ReviewResolution.Overturned);
            Assert.Throws<ArgumentException>(() => ReviewedDecisionInputBuilder.Build(
                resolution, "delivery-1", "striker", "bowler", 0, WicketKind.Caught));
        }

        [Test]
        public void RejectsWicketKindForNotOutReview()
        {
            var resolution = Create("delivery-1", ReviewableDecision.Out,
                ReviewableDecision.NotOut, ReviewResolution.Overturned);
            Assert.Throws<ArgumentException>(() => ReviewedDecisionInputBuilder.Build(
                resolution, "delivery-1", "striker", "bowler", 0, WicketKind.Bowled));
        }
    }
}
