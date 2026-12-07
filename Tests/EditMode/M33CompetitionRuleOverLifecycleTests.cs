using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class M33CompetitionRuleOverLifecycleTests
    {
        [Test]
        public void CannotStartAnotherOverWithoutEndingCurrentOver()
        {
            var tracker = new M33CompetitionRuleEvidenceTracker(new M33CompetitionRuleProfile());
            Assert.IsTrue(tracker.BeginOver("over-1"));
            Assert.IsFalse(tracker.BeginOver("over-2"));
            Assert.AreEqual("over-1", tracker.ActiveOverId);
            Assert.AreEqual(0, tracker.ShortPitchedDeliveriesInOver);
        }

        [Test]
        public void BouncerCountPersistsUntilExplicitOverEnd()
        {
            var tracker = new M33CompetitionRuleEvidenceTracker(new M33CompetitionRuleProfile
            {
                maxShortPitchedDeliveriesPerOver = 1
            });
            Assert.IsTrue(tracker.BeginOver("over-1"));
            Assert.IsTrue(tracker.BeginDelivery("d1"));
            Assert.IsTrue(tracker.ReportDeliveryFacts("d1", false, true, false));
            M33AdditionalRuleEvidence result;
            Assert.IsTrue(tracker.TryCompleteDelivery("d1", out result));
            Assert.AreEqual(1, tracker.ShortPitchedDeliveriesInOver);
            Assert.IsFalse(tracker.BeginOver("over-2"));
            Assert.IsTrue(tracker.EndOver("over-1"));
            Assert.IsTrue(tracker.BeginOver("over-2"));
            Assert.AreEqual(0, tracker.ShortPitchedDeliveriesInOver);
        }
    }
}
