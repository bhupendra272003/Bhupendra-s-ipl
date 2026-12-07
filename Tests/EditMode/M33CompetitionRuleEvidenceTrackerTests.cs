using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class M33CompetitionRuleEvidenceTrackerTests
    {
        private static M33CompetitionRuleEvidenceTracker Create(int maxBouncers = 2)
        {
            return new M33CompetitionRuleEvidenceTracker(new M33CompetitionRuleProfile
            {
                maxShortPitchedDeliveriesPerOver = maxBouncers,
                enforceBouncerLimit = true,
                enforceIllegalDeliveryAction = true,
                enforceFieldingRestrictions = true
            });
        }

        private static void Start(M33CompetitionRuleEvidenceTracker tracker, string delivery)
        {
            Assert.IsTrue(tracker.BeginOver("over-1"));
            Assert.IsTrue(tracker.BeginDelivery(delivery));
        }

        [Test]
        public void ThirdShortPitchedDeliveryExceedsConfiguredTwoPerOverLimit()
        {
            var tracker = Create(2);
            Assert.IsTrue(tracker.BeginOver("over-1"));
            for (int i = 1; i <= 3; i++)
            {
                string id = "delivery-" + i;
                Assert.IsTrue(tracker.BeginDelivery(id));
                Assert.IsTrue(tracker.ReportDeliveryFacts(id, false, true, false));
                M33AdditionalRuleEvidence evidence;
                Assert.IsTrue(tracker.TryCompleteDelivery(id, out evidence));
                Assert.AreEqual(i, evidence.shortPitchedDeliveriesInOver);
                Assert.AreEqual(i == 3, evidence.bouncerLimitExceeded);
                Assert.IsTrue(evidence.checksComplete);
            }
        }

        [Test]
        public void BouncerCounterResetsOnlyWhenNextOverBegins()
        {
            var tracker = Create(1);
            Assert.IsTrue(tracker.BeginOver("over-1"));
            Assert.IsTrue(tracker.BeginDelivery("d1"));
            Assert.IsTrue(tracker.ReportDeliveryFacts("d1", false, true, false));
            M33AdditionalRuleEvidence first;
            Assert.IsTrue(tracker.TryCompleteDelivery("d1", out first));
            Assert.IsFalse(first.bouncerLimitExceeded);
            Assert.IsTrue(tracker.EndOver("over-1"));
            Assert.IsTrue(tracker.BeginOver("over-2"));
            Assert.AreEqual(0, tracker.ShortPitchedDeliveriesInOver);
            Assert.IsTrue(tracker.BeginDelivery("d2"));
            Assert.IsTrue(tracker.ReportDeliveryFacts("d2", false, true, false));
            M33AdditionalRuleEvidence second;
            Assert.IsTrue(tracker.TryCompleteDelivery("d2", out second));
            Assert.IsFalse(second.bouncerLimitExceeded);
        }

        [Test]
        public void MissingFactsCannotCompleteEnabledRuleChecks()
        {
            var tracker = Create();
            Start(tracker, "d1");
            M33AdditionalRuleEvidence evidence;
            Assert.IsFalse(tracker.TryCompleteDelivery("d1", out evidence));
            Assert.IsNull(evidence);
        }

        [Test]
        public void StaleAndDuplicateFactsAreRejected()
        {
            var tracker = Create();
            Start(tracker, "d1");
            Assert.IsFalse(tracker.ReportDeliveryFacts("old", false, false, false));
            Assert.IsTrue(tracker.ReportDeliveryFacts("d1", false, false, false));
            Assert.IsFalse(tracker.ReportDeliveryFacts("d1", true, false, false));
        }

        [Test]
        public void IllegalActionAndFieldingRestrictionAreReportedIndependently()
        {
            var tracker = Create();
            Start(tracker, "d1");
            Assert.IsTrue(tracker.ReportDeliveryFacts("d1", true, false, true));
            M33AdditionalRuleEvidence evidence;
            Assert.IsTrue(tracker.TryCompleteDelivery("d1", out evidence));
            Assert.IsTrue(evidence.illegalDeliveryActionConfirmed);
            Assert.IsTrue(evidence.fieldingRestrictionBreachConfirmed);
            Assert.IsFalse(evidence.bouncerLimitExceeded);
        }

        [Test]
        public void IndependentRuleProvidersMustAllReportBeforeCompletion()
        {
            var tracker = Create();
            Start(tracker, "d-independent");
            Assert.IsTrue(tracker.ReportIllegalDeliveryAction("d-independent", false));
            Assert.IsTrue(tracker.ReportShortPitchedDelivery("d-independent", true));

            M33AdditionalRuleEvidence evidence;
            Assert.IsFalse(tracker.TryCompleteDelivery("d-independent", out evidence),
                "Fielding restriction provider has not reported for this delivery.");

            Assert.IsTrue(tracker.ReportFieldingRestriction("d-independent", false));
            Assert.IsTrue(tracker.TryCompleteDelivery("d-independent", out evidence));
            Assert.IsTrue(evidence.checksComplete);
            Assert.AreEqual(1, evidence.shortPitchedDeliveriesInOver);
            Assert.IsFalse(evidence.bouncerLimitExceeded);
        }

        [Test]
        public void IndependentRuleProviderReportsRejectDuplicateAndStaleDeliveryIds()
        {
            var tracker = Create();
            Start(tracker, "d-current");
            Assert.IsFalse(tracker.ReportIllegalDeliveryAction("d-stale", true));
            Assert.IsTrue(tracker.ReportIllegalDeliveryAction("d-current", false));
            Assert.IsFalse(tracker.ReportIllegalDeliveryAction("d-current", true));
            Assert.IsTrue(tracker.ReportShortPitchedDelivery("d-current", false));
            Assert.IsFalse(tracker.ReportShortPitchedDelivery("d-current", true));
            Assert.IsTrue(tracker.ReportFieldingRestriction("d-current", false));
            M33AdditionalRuleEvidence evidence;
            Assert.IsTrue(tracker.TryCompleteDelivery("d-current", out evidence));
        }

        [Test]
        public void CancelledPartialObservationDoesNotLeakIntoNextDelivery()
        {
            var tracker = Create();
            Assert.IsTrue(tracker.BeginOver("over-1"));
            Assert.IsTrue(tracker.BeginDelivery("d1"));
            Assert.IsTrue(tracker.ReportIllegalDeliveryAction("d1", true));
            Assert.IsTrue(tracker.CancelDelivery("d1"));

            Assert.IsTrue(tracker.BeginDelivery("d2"));
            M33AdditionalRuleEvidence evidence;
            Assert.IsFalse(tracker.TryCompleteDelivery("d2", out evidence),
                "The next delivery must not inherit any provider result from a cancelled delivery.");

            Assert.IsTrue(tracker.ReportIllegalDeliveryAction("d2", false));
            Assert.IsTrue(tracker.ReportShortPitchedDelivery("d2", false));
            Assert.IsTrue(tracker.ReportFieldingRestriction("d2", false));
            Assert.IsTrue(tracker.TryCompleteDelivery("d2", out evidence));
        }

        [Test]
        public void DisabledRuleChecksDoNotFabricateBreaches()
        {
            var tracker = new M33CompetitionRuleEvidenceTracker(new M33CompetitionRuleProfile
            {
                maxShortPitchedDeliveriesPerOver = 0,
                enforceBouncerLimit = false,
                enforceIllegalDeliveryAction = false,
                enforceFieldingRestrictions = false
            });
            Start(tracker, "d1");
            M33AdditionalRuleEvidence evidence;
            Assert.IsTrue(tracker.TryCompleteDelivery("d1", out evidence));
            Assert.IsTrue(evidence.checksComplete);
            Assert.IsFalse(evidence.illegalDeliveryActionConfirmed);
            Assert.IsFalse(evidence.bouncerLimitExceeded);
            Assert.IsFalse(evidence.fieldingRestrictionBreachConfirmed);
            Assert.AreEqual(0, evidence.shortPitchedDeliveriesInOver,
                "Disabled bouncer tracking must not accumulate hidden counts.");
        }

        [Test]
        public void OverCannotChangeWhileDeliveryIsActive()
        {
            var tracker = Create();
            Start(tracker, "d1");
            Assert.IsFalse(tracker.BeginOver("over-2"));
            Assert.IsFalse(tracker.EndOver("over-1"));
            Assert.IsTrue(tracker.ReportDeliveryFacts("d1", false, false, false));
            M33AdditionalRuleEvidence evidence;
            Assert.IsTrue(tracker.TryCompleteDelivery("d1", out evidence));
            Assert.IsTrue(tracker.EndOver("over-1"));
        }

        [Test]
        public void CancellingUnresolvedDeliveryDoesNotIncrementBouncerCount()
        {
            var tracker = Create(1);
            Assert.IsTrue(tracker.BeginOver("over-1"));
            Assert.IsTrue(tracker.BeginDelivery("d1"));
            Assert.IsTrue(tracker.ReportDeliveryFacts("d1", false, true, false));
            Assert.IsTrue(tracker.CancelDelivery("d1"));
            Assert.AreEqual(0, tracker.ShortPitchedDeliveriesInOver);
            Assert.IsFalse(tracker.CancelDelivery("d1"));
            Assert.IsTrue(tracker.BeginDelivery("d2"));
            Assert.IsTrue(tracker.ReportDeliveryFacts("d2", false, true, false));
            M33AdditionalRuleEvidence evidence;
            Assert.IsTrue(tracker.TryCompleteDelivery("d2", out evidence));
            Assert.IsFalse(evidence.bouncerLimitExceeded);
            Assert.AreEqual(1, evidence.shortPitchedDeliveriesInOver);
        }

        [Test]
        public void UnknownDeliveryCannotBeCompletedTwice()
        {
            var tracker = Create();
            Start(tracker, "d1");
            Assert.IsTrue(tracker.ReportDeliveryFacts("d1", false, false, false));
            M33AdditionalRuleEvidence evidence;
            Assert.IsTrue(tracker.TryCompleteDelivery("d1", out evidence));
            Assert.IsFalse(tracker.TryCompleteDelivery("d1", out evidence));
        }
    }
}
