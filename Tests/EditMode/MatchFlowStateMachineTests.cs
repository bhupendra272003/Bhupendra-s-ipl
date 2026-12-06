using System;
using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class MatchFlowStateMachineTests
    {
        [Test]
        public void DeliveryMustSettleBeforeAdjudication()
        {
            var flow = new MatchFlowStateMachine();
            Assert.IsTrue(flow.TryStartDelivery());
            Assert.AreEqual(MatchFlowState.BallInFlight, flow.State);
            Assert.Throws<InvalidOperationException>(() => flow.MarkDeliveryScored(false, false, false));
        }

        [Test]
        public void RejectedLaunchCanReturnToReadyWithoutScoring()
        {
            var flow = new MatchFlowStateMachine();
            Assert.IsTrue(flow.TryStartDelivery());
            Assert.IsTrue(flow.CancelUnlaunchedDelivery());
            Assert.AreEqual(MatchFlowState.ReadyForDelivery, flow.State);
            Assert.IsTrue(flow.TryStartDelivery());
        }

        [Test]
        public void NormalDeliveryReturnsToReadyAfterScoring()
        {
            var flow = new MatchFlowStateMachine();
            flow.TryStartDelivery(); flow.MarkBallSettled();
            flow.MarkDeliveryScored(false, false, false);
            Assert.AreEqual(MatchFlowState.ReadyForDelivery, flow.State);
        }

        [Test]
        public void OverEndRequiresBowlerChangeBeforeNextDelivery()
        {
            var flow = new MatchFlowStateMachine();
            flow.TryStartDelivery(); flow.MarkBallSettled();
            flow.MarkDeliveryScored(false, true, false);
            Assert.AreEqual(MatchFlowState.AwaitingBowlerChange, flow.State);
            Assert.IsFalse(flow.TryStartDelivery());
            Assert.IsTrue(flow.CompleteBowlerChange());
            Assert.IsTrue(flow.TryStartDelivery());
        }

        [Test]
        public void WicketAndOverEndRequireBothChangesInOrder()
        {
            var flow = new MatchFlowStateMachine();
            flow.TryStartDelivery(); flow.MarkBallSettled();
            flow.MarkDeliveryScored(false, true, true);
            Assert.AreEqual(MatchFlowState.AwaitingBatterAndBowlerChange, flow.State);
            Assert.IsTrue(flow.CompleteBatterChange());
            Assert.AreEqual(MatchFlowState.AwaitingBowlerChange, flow.State);
            Assert.IsTrue(flow.CompleteBowlerChange());
            Assert.AreEqual(MatchFlowState.ReadyForDelivery, flow.State);
        }

        [Test]
        public void WicketAndOverEndCanResolveBowlerBeforeBatter()
        {
            var flow = new MatchFlowStateMachine();
            flow.TryStartDelivery(); flow.MarkBallSettled();
            flow.MarkDeliveryScored(false, true, true);
            Assert.IsTrue(flow.CompleteBowlerChange());
            Assert.AreEqual(MatchFlowState.AwaitingBatterChange, flow.State);
            Assert.IsTrue(flow.CompleteBatterChange());
            Assert.AreEqual(MatchFlowState.ReadyForDelivery, flow.State);
        }

        [Test]
        public void CompletedInningsCannotStartAnotherDelivery()
        {
            var flow = new MatchFlowStateMachine();
            flow.TryStartDelivery(); flow.MarkBallSettled();
            flow.MarkDeliveryScored(true, false, false);
            Assert.AreEqual(MatchFlowState.InningsComplete, flow.State);
            Assert.IsFalse(flow.TryStartDelivery());
        }
    }
}