using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class M33DeliveryLegalityResolverTests
    {
        private static M33DeliveryLegalityEvidence Complete()
        {
            return new M33DeliveryLegalityEvidence
            {
                deliveryId = "delivery-001",
                hasDeliveryIdentity = true,
                evidenceComplete = true
            };
        }

        [Test]
        public void MissingEvidenceDoesNotDefaultToFair()
        {
            M33LegalityResolution result = M33DeliveryLegalityResolver.Resolve(null);
            Assert.AreEqual(M33LegalityResolutionStatus.Incomplete, result.status);
        }

        [Test]
        public void StaleOrUnidentifiedDeliveryIsIncomplete()
        {
            M33DeliveryLegalityEvidence evidence = Complete();
            evidence.hasDeliveryIdentity = false;
            Assert.AreEqual(M33LegalityResolutionStatus.Incomplete,
                M33DeliveryLegalityResolver.Resolve(evidence).status);
        }

        [Test]
        public void FrontFootNoBallIsResolved()
        {
            M33DeliveryLegalityEvidence evidence = Complete();
            evidence.crossedFrontFootNoBallLine = true;
            M33LegalityResolution result = M33DeliveryLegalityResolver.Resolve(evidence);
            Assert.AreEqual(M33LegalityResolutionStatus.NoBall, result.status);
            Assert.AreEqual(DeliveryCall.NoBall, result.call);
        }

        [Test]
        public void NoBallTakesPrecedenceOverWide()
        {
            M33DeliveryLegalityEvidence evidence = Complete();
            evidence.crossedFrontFootNoBallLine = true;
            evidence.crossedWideGuidelineAtBatterPlane = true;
            M33LegalityResolution result = M33DeliveryLegalityResolver.Resolve(evidence);
            Assert.AreEqual(DeliveryCall.NoBall, result.call);
        }

        [Test]
        public void WideRequiresAllWideConditions()
        {
            M33DeliveryLegalityEvidence evidence = Complete();
            evidence.crossedWideGuidelineAtBatterPlane = true;
            evidence.batterCouldReachBallWithNormalStroke = false;
            M33LegalityResolution result = M33DeliveryLegalityResolver.Resolve(evidence);
            Assert.AreEqual(M33LegalityResolutionStatus.Wide, result.status);
            Assert.AreEqual(DeliveryCall.Wide, result.call);
        }

        [Test]
        public void ReachableOrContactedBallIsNotAutomaticallyWide()
        {
            M33DeliveryLegalityEvidence evidence = Complete();
            evidence.crossedWideGuidelineAtBatterPlane = true;
            evidence.batterCouldReachBallWithNormalStroke = true;
            Assert.AreEqual(M33LegalityResolutionStatus.Fair,
                M33DeliveryLegalityResolver.Resolve(evidence).status);

            evidence.batterCouldReachBallWithNormalStroke = false;
            evidence.contactedBatOrBatter = true;
            Assert.AreEqual(M33LegalityResolutionStatus.Fair,
                M33DeliveryLegalityResolver.Resolve(evidence).status);
        }

        [Test]
        public void CompleteCleanEvidenceResolvesFair()
        {
            M33LegalityResolution result = M33DeliveryLegalityResolver.Resolve(Complete());
            Assert.AreEqual(M33LegalityResolutionStatus.Fair, result.status);
            Assert.AreEqual(DeliveryCall.Fair, result.call);
        }
    }
}
