using System;
using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class MatchFormatRegressionTests
    {
        [TestCase(5, 1, 30)]
        [TestCase(10, 2, 60)]
        [TestCase(20, 4, 120)]
        public void FullInningsCompletesAtFormatLimitWithCorrectBowlerRotation(
            int inningsOvers, int maxOversPerBowler, int expectedLegalBalls)
        {
            var engine = new InningsScoringEngine(inningsOvers);
            int ballsPerBowler = maxOversPerBowler * 6;

            for (int ball = 0; ball < expectedLegalBalls; ball++)
            {
                string bowlerId = "bowler_" + (ball / ballsPerBowler);
                InningsSnapshot snapshot = engine.RegisterDelivery(new DeliveryOutcome
                {
                    strikerId = "batter_" + ball,
                    bowlerId = bowlerId
                });

                Assert.AreEqual(ball + 1, snapshot.legalBalls,
                    "Every fair delivery must advance the legal-ball count exactly once.");
            }

            InningsSnapshot completed = engine.Snapshot;
            Assert.IsTrue(completed.isComplete);
            Assert.AreEqual("Overs completed", completed.completionReason);
            Assert.AreEqual(inningsOvers * 6, completed.legalBalls);
            Assert.AreEqual(ballsPerBowler, engine.GetBowlerLegalBalls("bowler_0"));
            Assert.Throws<InvalidOperationException>(() => engine.RegisterDelivery(
                new DeliveryOutcome { strikerId = "batter_after", bowlerId = "bowler_5" }));
        }

        [TestCase(5, 1)]
        [TestCase(10, 2)]
        [TestCase(20, 4)]
        public void IndividualBowlerCannotExceedFormatQuota(int inningsOvers, int maxOversPerBowler)
        {
            var engine = new InningsScoringEngine(inningsOvers);
            int quotaBalls = maxOversPerBowler * 6;

            for (int ball = 0; ball < quotaBalls; ball++)
            {
                engine.RegisterDelivery(new DeliveryOutcome
                {
                    strikerId = "batter_" + ball,
                    bowlerId = "same_bowler"
                });
            }

            Assert.AreEqual(quotaBalls, engine.GetBowlerLegalBalls("same_bowler"));
            Assert.Throws<InvalidOperationException>(() => engine.RegisterDelivery(
                new DeliveryOutcome { strikerId = "next_batter", bowlerId = "same_bowler" }));
        }

        [TestCase(5, 1)]
        [TestCase(10, 2)]
        [TestCase(20, 4)]
        public void WidesAndNoBallsDoNotConsumeBowlerLegalBallQuota(
            int inningsOvers, int maxOversPerBowler)
        {
            var engine = new InningsScoringEngine(inningsOvers);
            int quotaBalls = maxOversPerBowler * 6;

            for (int ball = 0; ball < quotaBalls - 1; ball++)
            {
                engine.RegisterDelivery(new DeliveryOutcome
                {
                    strikerId = "batter_" + ball,
                    bowlerId = "same_bowler"
                });
            }

            engine.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "batter_wide",
                bowlerId = "same_bowler",
                extraType = ExtraType.Wide,
                extraRuns = 1
            });
            engine.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "batter_noball",
                bowlerId = "same_bowler",
                extraType = ExtraType.NoBall,
                extraRuns = 1
            });

            Assert.AreEqual(quotaBalls - 1, engine.GetBowlerLegalBalls("same_bowler"));

            engine.RegisterDelivery(new DeliveryOutcome
            {
                strikerId = "batter_final_legal",
                bowlerId = "same_bowler"
            });

            Assert.AreEqual(quotaBalls, engine.GetBowlerLegalBalls("same_bowler"));
            Assert.Throws<InvalidOperationException>(() => engine.RegisterDelivery(
                new DeliveryOutcome { strikerId = "batter_over_quota", bowlerId = "same_bowler" }));
        }
    }
}
