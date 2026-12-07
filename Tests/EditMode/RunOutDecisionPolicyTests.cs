using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class RunOutDecisionPolicyTests
    {
        [Test]
        public void DirectThrowWinsWhenItBeatsRunnerWithSafetyMargin()
        {
            Assert.IsTrue(FieldingBallControlPolicy.TryChooseRunOutDecision(true,
                2.4f, 1.2f, 0.9f, true, 0.2f, out RunOutFieldingDecision decision));
            Assert.AreEqual(RunOutFieldingDecision.DirectThrow, decision);
        }

        [Test]
        public void RelaySelectedWhenDirectIsTooSlowButRelayIsSafe()
        {
            Assert.IsTrue(FieldingBallControlPolicy.TryChooseRunOutDecision(true,
                2.0f, 1.9f, 1.1f, true, 0.2f, out RunOutFieldingDecision decision));
            Assert.AreEqual(RunOutFieldingDecision.RelayThrow, decision);
        }

        [Test]
        public void HoldWhenNeitherRouteHasRequiredMargin()
        {
            Assert.IsTrue(FieldingBallControlPolicy.TryChooseRunOutDecision(true,
                1.5f, 1.4f, 1.6f, true, 0.2f, out RunOutFieldingDecision decision));
            Assert.AreEqual(RunOutFieldingDecision.HoldBall, decision);
        }

        [Test]
        public void NonCommittingRunnerDoesNotTriggerThrow()
        {
            Assert.IsTrue(FieldingBallControlPolicy.TryChooseRunOutDecision(false,
                2f, 0.5f, 0.4f, true, 0.1f, out RunOutFieldingDecision decision));
            Assert.AreEqual(RunOutFieldingDecision.HoldBall, decision);
        }

        [Test]
        public void RelayIsNotSelectedWhenUnavailable()
        {
            Assert.IsTrue(FieldingBallControlPolicy.TryChooseRunOutDecision(true,
                2f, 1.9f, 0.5f, false, 0.2f, out RunOutFieldingDecision decision));
            Assert.AreEqual(RunOutFieldingDecision.HoldBall, decision);
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(-0.1f)]
        public void InvalidRunnerTimingIsRejected(float runnerTime)
        {
            Assert.IsFalse(FieldingBallControlPolicy.TryChooseRunOutDecision(true,
                runnerTime, 1f, 1f, true, 0.1f, out _));
        }
    }
}
