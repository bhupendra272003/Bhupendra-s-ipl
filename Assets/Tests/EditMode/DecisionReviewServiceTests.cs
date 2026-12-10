using System;
using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class DecisionReviewServiceTests
    {
        [Test]
        public void ConclusiveOverturnChangesDecisionAndRetainsReviewCredit()
        {
            var reviews = new DecisionReviewService("batting", "bowling", 1, 2);

            DecisionReviewResult result = reviews.RequestReview("batting",
                ReviewableDecision.Out, ReviewEvidenceResolution.OverturnsDecision);

            Assert.AreEqual(ReviewResolution.Overturned, result.resolution);
            Assert.AreEqual(ReviewableDecision.NotOut, result.finalDecision);
            Assert.AreEqual(2, result.reviewsRemaining);
            Assert.AreEqual(2, reviews.ReviewsRemaining("batting"));
        }

        [Test]
        public void ConfirmedDecisionConsumesOnlyRequestingTeamsCredit()
        {
            var reviews = new DecisionReviewService("batting", "bowling", 2, 2);

            DecisionReviewResult result = reviews.RequestReview("bowling",
                ReviewableDecision.NotOut, ReviewEvidenceResolution.ConfirmsDecision);

            Assert.AreEqual(ReviewResolution.Upheld, result.resolution);
            Assert.AreEqual(ReviewableDecision.NotOut, result.finalDecision);
            Assert.AreEqual(1, result.reviewsRemaining);
            Assert.AreEqual(1, reviews.ReviewsRemaining("bowling"));
            Assert.AreEqual(2, reviews.ReviewsRemaining("batting"));
        }

        [Test]
        public void InconclusiveEvidenceKeepsCallAndCredit()
        {
            var reviews = new DecisionReviewService("batting", "bowling", 1, 1);

            DecisionReviewResult result = reviews.RequestReview("batting",
                ReviewableDecision.Out, ReviewEvidenceResolution.Inconclusive);

            Assert.AreEqual(ReviewResolution.Inconclusive, result.resolution);
            Assert.AreEqual(ReviewableDecision.Out, result.finalDecision);
            Assert.AreEqual(1, result.reviewsRemaining);
        }

        [Test]
        public void RejectsExhaustedOrNonParticipantReviewRequests()
        {
            var reviews = new DecisionReviewService("batting", "bowling", 1, 1);
            reviews.RequestReview("batting", ReviewableDecision.Out,
                ReviewEvidenceResolution.ConfirmsDecision);

            Assert.Throws<InvalidOperationException>(() => reviews.RequestReview("batting",
                ReviewableDecision.Out, ReviewEvidenceResolution.OverturnsDecision));
            Assert.Throws<ArgumentException>(() => reviews.RequestReview("spectator",
                ReviewableDecision.Out, ReviewEvidenceResolution.OverturnsDecision));
        }
    }
}
