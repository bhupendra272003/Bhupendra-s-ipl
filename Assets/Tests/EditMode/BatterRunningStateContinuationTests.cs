using System;
using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class BatterRunningStateContinuationTests
    {
        [Test]
        public void CompletesThreeConsecutiveRunsAndRotatesStrikeEachTime()
        {
            var state = new BatterRunningState("striker-a", "non-striker-b");

            for (int run = 0; run < 3; run++)
            {
                double startedAt = 1.0 + run;
                bool started = run == 0
                    ? state.StartRun(startedAt)
                    : state.BeginNextRun(startedAt);
                Assert.IsTrue(started);

                string currentStriker = state.StrikerId;
                string currentNonStriker = state.NonStrikerId;

                Assert.IsTrue(state.RecordGrounding(
                    currentStriker, BattingEnd.NonStriker, startedAt + 0.2));
                Assert.AreEqual(run, state.CompletedRuns);
                Assert.AreEqual(RunningAttemptState.Running, state.AttemptState);

                Assert.IsTrue(state.RecordGrounding(
                    currentNonStriker, BattingEnd.Striker, startedAt + 0.3));
                Assert.AreEqual(run + 1, state.CompletedRuns);
                Assert.AreEqual(RunningAttemptState.Completed, state.AttemptState);
                Assert.AreEqual(currentNonStriker, state.StrikerId);
                Assert.AreEqual(currentStriker, state.NonStrikerId);
            }

            Assert.AreEqual(3, state.CompletedRuns);
        }

        [Test]
        public void OneBatterGroundingDoesNotCompleteTheRun()
        {
            var state = new BatterRunningState("striker-a", "non-striker-b");
            Assert.IsTrue(state.StartRun(1.0));

            Assert.IsTrue(state.RecordGrounding("striker-a", BattingEnd.NonStriker, 1.5));

            Assert.AreEqual(0, state.CompletedRuns);
            Assert.AreEqual(RunningAttemptState.Running, state.AttemptState);
            Assert.IsTrue(state.StrikerReachedOppositeEnd);
            Assert.IsFalse(state.NonStrikerReachedOppositeEnd);
        }

        [Test]
        public void DoesNotAllowOverlappingRunStarts()
        {
            var state = new BatterRunningState("striker-a", "non-striker-b");
            Assert.IsTrue(state.StartRun(1.0));

            Assert.IsFalse(state.StartRun(1.1));
            Assert.IsFalse(state.BeginNextRun(1.1));
            Assert.AreEqual(0, state.CompletedRuns);
        }

        [Test]
        public void RejectsGroundingFromWrongEndOrUnknownBatter()
        {
            var state = new BatterRunningState("striker-a", "non-striker-b");
            Assert.IsTrue(state.StartRun(1.0));

            Assert.IsFalse(state.RecordGrounding("striker-a", BattingEnd.Striker, 1.5));
            Assert.IsFalse(state.RecordGrounding("unknown-player", BattingEnd.NonStriker, 1.6));
            Assert.AreEqual(0, state.CompletedRuns);
        }

        [Test]
        public void CancelledAttemptDoesNotCountAndCanBeRestarted()
        {
            var state = new BatterRunningState("striker-a", "non-striker-b");
            Assert.IsTrue(state.StartRun(1.0));
            Assert.IsTrue(state.RecordGrounding("striker-a", BattingEnd.NonStriker, 1.5));

            Assert.IsTrue(state.CancelRun());
            Assert.AreEqual(RunningAttemptState.Cancelled, state.AttemptState);
            Assert.AreEqual(0, state.CompletedRuns);
            Assert.IsFalse(state.StrikerReachedOppositeEnd);
            Assert.IsFalse(state.NonStrikerReachedOppositeEnd);
            Assert.IsTrue(state.BeginNextRun(2.0));
        }

        [Test]
        public void ActiveAttemptMustResolveBeforeDeliveryResetOrOverStrikeSwap()
        {
            var state = new BatterRunningState("striker-a", "non-striker-b");
            Assert.IsTrue(state.StartRun(1.0));

            Assert.Throws<InvalidOperationException>(() => state.ResetForNextDelivery());
            Assert.Throws<InvalidOperationException>(() => state.SwapStrikeForOverEnd());

            Assert.IsTrue(state.CancelRun());
            state.ResetForNextDelivery();
            Assert.AreEqual(RunningAttemptState.Idle, state.AttemptState);
            Assert.AreEqual(0, state.CompletedRuns);
        }

        [Test]
        public void RejectsInvalidRunStartTimestamp()
        {
            var state = new BatterRunningState("striker-a", "non-striker-b");
            Assert.Throws<ArgumentOutOfRangeException>(() => state.StartRun(-1.0));
            Assert.Throws<ArgumentOutOfRangeException>(() => state.StartRun(double.NaN));
        }
    }
}
