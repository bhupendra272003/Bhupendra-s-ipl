using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class BatterRunningAttemptSequenceTests
    {
        [Test]
        public void AttemptSequenceChangesEvenWhenTwoRunsStartAtSameTimestamp()
        {
            var state = new BatterRunningState("striker-a", "non-striker-b");

            Assert.IsTrue(state.StartRun(10.0));
            int firstSequence = state.AttemptSequence;
            Assert.AreEqual(10.0, state.AttemptStartedAt);

            Assert.IsTrue(state.RecordGrounding("striker-a", BattingEnd.NonStriker, 10.1));
            Assert.IsTrue(state.RecordGrounding("non-striker-b", BattingEnd.Striker, 10.1));
            Assert.AreEqual(RunningAttemptState.Completed, state.AttemptState);

            Assert.IsTrue(state.BeginNextRun(10.0));
            Assert.AreEqual(10.0, state.AttemptStartedAt);
            Assert.AreNotEqual(firstSequence, state.AttemptSequence);
            Assert.Greater(state.AttemptSequence, firstSequence);
        }

        [Test]
        public void AttemptSequenceDoesNotChangeWhenOverlappingStartIsRejected()
        {
            var state = new BatterRunningState("striker-a", "non-striker-b");
            Assert.IsTrue(state.StartRun(1.0));
            int sequence = state.AttemptSequence;

            Assert.IsFalse(state.BeginNextRun(1.1));
            Assert.AreEqual(sequence, state.AttemptSequence);
        }
    }
}
