using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class DecisionReviewWindowServiceTests
    {
        [Test]
        public void AcceptsRequestAtTheInclusiveDeadlineAndResolvesForThatDelivery()
        {
            var credits = new DecisionReviewService("home", "away", 1, 2);
            var window = new DecisionReviewWindowService(credits, 15);
            string error;

            Assert.IsTrue(window.TryOpen("delivery-1", ReviewableDecision.Out, 10d, out error));
            Assert.IsTrue(window.TryRequest("delivery-1", "home", 25d, out error));
            Assert.IsTrue(window.TryResolve("delivery-1", ReviewEvidenceResolution.OverturnsDecision,
                28d, out DecisionReviewWindowResolution resolution, out error));

            Assert.AreEqual(DecisionReviewWindowState.Resolved, window.State);
            Assert.AreEqual("delivery-1", resolution.deliveryId);
            Assert.AreEqual(ReviewableDecision.NotOut, resolution.review.finalDecision);
            Assert.AreEqual(2, credits.ReviewsRemaining("home"));
        }

        [Test]
        public void BowlingTeamCanReviewNotOutAndOverturnToLbwOut()
        {
            var credits = new DecisionReviewService("home", "away", 1, 2);
            var window = new DecisionReviewWindowService(credits, 15);
            string error;

            Assert.IsTrue(window.TryOpen("delivery-1", ReviewableDecision.NotOut, 10d, out error));
            Assert.AreEqual(ReviewableDecision.NotOut, window.OriginalDecision);
            Assert.IsTrue(window.TryRequest("delivery-1", "away", 12d, out error));
            Assert.IsTrue(window.TryResolve("delivery-1", ReviewEvidenceResolution.OverturnsDecision,
                13d, out DecisionReviewWindowResolution resolution, out error));

            Assert.AreEqual("away", resolution.requestingTeamId);
            Assert.AreEqual(ReviewableDecision.Out, resolution.review.finalDecision);
            Assert.AreEqual(ReviewResolution.Overturned, resolution.review.resolution);
            Assert.AreEqual(2, credits.ReviewsRemaining("away"));
        }

        [Test]
        public void RejectsLateRequestAndExpiresWindowWithoutSpendingCredit()
        {
            var credits = new DecisionReviewService("home", "away", 1, 1);
            var window = new DecisionReviewWindowService(credits, 15);
            string error;

            Assert.IsTrue(window.TryOpen("delivery-1", ReviewableDecision.Out, 10d, out error));
            Assert.IsFalse(window.TryRequest("delivery-1", "home", 25.001d, out error));

            Assert.AreEqual(DecisionReviewWindowState.Expired, window.State);
            Assert.AreEqual(1, credits.ReviewsRemaining("home"));
        }

        [Test]
        public void RejectsStaleDeliveryAndNonParticipantRequests()
        {
            var window = new DecisionReviewWindowService(
                new DecisionReviewService("home", "away", 1, 1), 15);
            string error;

            Assert.IsTrue(window.TryOpen("delivery-2", ReviewableDecision.NotOut, 0d, out error));
            Assert.IsFalse(window.TryRequest("delivery-1", "home", 1d, out error));
            Assert.IsFalse(window.TryRequest("delivery-2", "spectator", 1d, out error));

            Assert.AreEqual(DecisionReviewWindowState.AwaitingRequest, window.State);
        }

        [Test]
        public void AllowsOnlyOneReviewRequestForADelivery()
        {
            var window = new DecisionReviewWindowService(
                new DecisionReviewService("home", "away", 1, 1), 15);
            string error;

            Assert.IsTrue(window.TryOpen("delivery-1", ReviewableDecision.Out, 0d, out error));
            Assert.IsTrue(window.TryRequest("delivery-1", "home", 2d, out error));
            Assert.IsFalse(window.TryRequest("delivery-1", "away", 3d, out error));

            Assert.AreEqual(DecisionReviewWindowState.AwaitingEvidence, window.State);
        }

        [Test]
        public void DoesNotResolveEvidenceForAnotherDeliveryOrBeforeRequestTime()
        {
            var window = new DecisionReviewWindowService(
                new DecisionReviewService("home", "away", 1, 1), 15);
            string error;
            Assert.IsTrue(window.TryOpen("delivery-1", ReviewableDecision.NotOut, 5d, out error));
            Assert.IsTrue(window.TryRequest("delivery-1", "away", 8d, out error));

            Assert.IsFalse(window.TryResolve("delivery-0", ReviewEvidenceResolution.OverturnsDecision,
                9d, out DecisionReviewWindowResolution ignored, out error));
            Assert.IsFalse(window.TryResolve("delivery-1", ReviewEvidenceResolution.OverturnsDecision,
                7d, out ignored, out error));
            Assert.AreEqual(DecisionReviewWindowState.AwaitingEvidence, window.State);
            Assert.IsTrue(window.TryResolve("delivery-1",
                ReviewEvidenceResolution.ConfirmsDecision, 9d, out ignored, out error));
            Assert.AreEqual(ReviewResolution.Upheld, ignored.review.resolution);
            Assert.AreEqual(0, ignored.review.reviewsRemaining);
        }

        [Test]
        public void PreventsOpeningNextDeliveryUntilWindowExpiresOrResolves()
        {
            var window = new DecisionReviewWindowService(
                new DecisionReviewService("home", "away", 1, 1), 15);
            string error;

            Assert.IsTrue(window.TryOpen("delivery-1", ReviewableDecision.Out, 0d, out error));
            Assert.IsFalse(window.TryOpen("delivery-2", ReviewableDecision.NotOut, 1d, out error));
            Assert.IsTrue(window.TryExpire(16d));
            Assert.IsTrue(window.TryOpen("delivery-2", ReviewableDecision.NotOut, 17d, out error));
        }
    }
}
