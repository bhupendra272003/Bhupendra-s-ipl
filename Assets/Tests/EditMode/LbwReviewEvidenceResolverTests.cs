using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class LbwReviewEvidenceResolverTests
    {
        private static LbwReviewEvidence Evidence()
        {
            return new LbwReviewEvidence
            {
                deliveryId = "delivery-1",
                strikerId = "striker",
                deliveryLegalityKnown = true,
                trackingAvailable = true,
                trackingConfidence = 0.95d,
                projectedPathHitsWickets = true
            };
        }

        [Test]
        public void ConfirmsOutWhenLegalBallMeetsAllLbwConditions()
        {
            Assert.IsTrue(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.LBW, ReviewableDecision.Out, Evidence(),
                out ReviewEvidenceResolution result, out string error));
            Assert.AreEqual(ReviewEvidenceResolution.ConfirmsDecision, result);
            Assert.IsNull(error);
        }

        [Test]
        public void OverturnsOutWhenBallPitchedOutsideLeg()
        {
            LbwReviewEvidence evidence = Evidence();
            evidence.ballPitchedOutsideLeg = true;
            Assert.IsTrue(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.LBW, ReviewableDecision.Out, evidence,
                out ReviewEvidenceResolution result, out _));
            Assert.AreEqual(ReviewEvidenceResolution.OverturnsDecision, result);
        }

        [Test]
        public void OverturnsOutWhenImpactWasOutsideLeg()
        {
            LbwReviewEvidence evidence = Evidence();
            evidence.impactOutsideLeg = true;
            Assert.IsTrue(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.LBW, ReviewableDecision.Out, evidence,
                out ReviewEvidenceResolution result, out _));
            Assert.AreEqual(ReviewEvidenceResolution.OverturnsDecision, result);
        }

        [Test]
        public void OverturnsOutWhenImpactWasOutsideOffAndBatterOfferedShot()
        {
            LbwReviewEvidence evidence = Evidence();
            evidence.impactOutsideOff = true;
            evidence.batterOfferedShot = true;
            Assert.IsTrue(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.LBW, ReviewableDecision.Out, evidence,
                out ReviewEvidenceResolution result, out _));
            Assert.AreEqual(ReviewEvidenceResolution.OverturnsDecision, result);
        }

        [Test]
        public void AllowsImpactOutsideOffWhenBatterDidNotOfferShot()
        {
            LbwReviewEvidence evidence = Evidence();
            evidence.impactOutsideOff = true;
            evidence.batterOfferedShot = false;
            Assert.IsTrue(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.LBW, ReviewableDecision.Out, evidence,
                out ReviewEvidenceResolution result, out _));
            Assert.AreEqual(ReviewEvidenceResolution.ConfirmsDecision, result);
        }

        [Test]
        public void OverturnsOutWhenBatterHitBallBeforeImpact()
        {
            LbwReviewEvidence evidence = Evidence();
            evidence.batterHitBallBeforeImpact = true;
            Assert.IsTrue(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.LBW, ReviewableDecision.Out, evidence,
                out ReviewEvidenceResolution result, out _));
            Assert.AreEqual(ReviewEvidenceResolution.OverturnsDecision, result);
        }

        [Test]
        public void OverturnsOutWhenProjectionMissesWickets()
        {
            LbwReviewEvidence evidence = Evidence();
            evidence.projectedPathHitsWickets = false;
            Assert.IsTrue(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.LBW, ReviewableDecision.Out, evidence,
                out ReviewEvidenceResolution result, out _));
            Assert.AreEqual(ReviewEvidenceResolution.OverturnsDecision, result);
        }

        [Test]
        public void ReturnsInconclusiveWhenTrackingIsUnavailableOrBelowThreshold()
        {
            LbwReviewEvidence evidence = Evidence();
            evidence.trackingConfidence = 0.79d;
            Assert.IsTrue(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.LBW, ReviewableDecision.Out, evidence,
                out ReviewEvidenceResolution result, out _));
            Assert.AreEqual(ReviewEvidenceResolution.Inconclusive, result);

            evidence.trackingAvailable = false;
            evidence.trackingConfidence = 1d;
            Assert.IsTrue(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.LBW, ReviewableDecision.Out, evidence,
                out result, out _));
            Assert.AreEqual(ReviewEvidenceResolution.Inconclusive, result);
        }

        [Test]
        public void AKnownNoBallOverturnsAnLbwOutWithoutTracking()
        {
            LbwReviewEvidence evidence = Evidence();
            evidence.isNoBall = true;
            evidence.trackingAvailable = false;
            Assert.IsTrue(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.LBW, ReviewableDecision.Out, evidence,
                out ReviewEvidenceResolution result, out _));
            Assert.AreEqual(ReviewEvidenceResolution.OverturnsDecision, result);
        }

        [Test]
        public void AWideCannotProduceAnLbwDismissal()
        {
            LbwReviewEvidence evidence = Evidence();
            evidence.isWide = true;
            evidence.trackingAvailable = false;
            Assert.IsTrue(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.LBW, ReviewableDecision.Out, evidence,
                out ReviewEvidenceResolution result, out _));
            Assert.AreEqual(ReviewEvidenceResolution.OverturnsDecision, result);
        }

        [Test]
        public void RejectsStaleDeliveryWrongStrikerOrUnknownLegality()
        {
            LbwReviewEvidence evidence = Evidence();
            Assert.IsFalse(LbwReviewEvidenceResolver.TryResolve("delivery-2", "striker",
                WicketKind.LBW, ReviewableDecision.Out, evidence, out _, out _));
            Assert.IsFalse(LbwReviewEvidenceResolver.TryResolve("delivery-1", "other",
                WicketKind.LBW, ReviewableDecision.Out, evidence, out _, out _));
            evidence.deliveryLegalityKnown = false;
            Assert.IsFalse(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.LBW, ReviewableDecision.Out, evidence, out _, out _));
        }

        [Test]
        public void RejectsNonLbwDismissals()
        {
            Assert.IsFalse(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.Bowled, ReviewableDecision.Out, Evidence(), out _, out _));
        }

        [Test]
        public void ConfirmsNotOutWhenTrackingShowsNoLbw()
        {
            LbwReviewEvidence evidence = Evidence();
            evidence.impactOutsideLeg = true;
            Assert.IsTrue(LbwReviewEvidenceResolver.TryResolve("delivery-1", "striker",
                WicketKind.LBW, ReviewableDecision.NotOut, evidence,
                out ReviewEvidenceResolution result, out _));
            Assert.AreEqual(ReviewEvidenceResolution.ConfirmsDecision, result);
        }
    }
}
