using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class LbwReviewRequestPolicyTests
    {
        [Test]
        public void BattingTeamMayReviewAnOutDecision()
        {
            Assert.IsTrue(LbwReviewRequestPolicy.CanRequest("home", "home", "away",
                ReviewableDecision.Out, out string error));
            Assert.IsNull(error);
        }

        [Test]
        public void BowlingTeamCannotReviewAnOutDecision()
        {
            Assert.IsFalse(LbwReviewRequestPolicy.CanRequest("away", "home", "away",
                ReviewableDecision.Out, out _));
        }

        [Test]
        public void BowlingTeamMayReviewANotOutDecision()
        {
            Assert.IsTrue(LbwReviewRequestPolicy.CanRequest("away", "home", "away",
                ReviewableDecision.NotOut, out _));
        }

        [Test]
        public void BattingTeamCannotReviewANotOutDecision()
        {
            Assert.IsFalse(LbwReviewRequestPolicy.CanRequest("home", "home", "away",
                ReviewableDecision.NotOut, out _));
        }

        [Test]
        public void RejectsUnknownTeam()
        {
            Assert.IsFalse(LbwReviewRequestPolicy.CanRequest("spectator", "home", "away",
                ReviewableDecision.Out, out _));
        }

        [Test]
        public void RejectsInvalidTeamSetupOrDecision()
        {
            Assert.IsFalse(LbwReviewRequestPolicy.CanRequest("home", "home", "home",
                ReviewableDecision.Out, out _));
            Assert.IsFalse(LbwReviewRequestPolicy.CanRequest("home", "home", "",
                ReviewableDecision.Out, out _));
            Assert.IsFalse(LbwReviewRequestPolicy.CanRequest("home", "home", "away",
                (ReviewableDecision)99, out _));
        }
    }
}
