using System;
using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class InningsScoringEngineTests
    {
        private static DeliveryOutcome Ball(string striker = "bat1", string bowler = "bowl1") =>
            new DeliveryOutcome { strikerId = striker, bowlerId = bowler };

        [Test]
        public void NormalDeliveryAddsRunsAndLegalBall()
        {
            var engine = new InningsScoringEngine(5);
            DeliveryOutcome ball = Ball();
            ball.batterRuns = 4;
            InningsSnapshot score = engine.RegisterDelivery(ball);
            Assert.AreEqual(4, score.runs);
            Assert.AreEqual(1, score.legalBalls);
            Assert.AreEqual(4, engine.GetBatterRuns("bat1"));
            Assert.AreEqual(1, engine.GetBatterBalls("bat1"));
            Assert.AreEqual(4, engine.GetBowlerConcededRuns("bowl1"));
        }

        [Test]
        public void WideAddsPenaltyAndDoesNotCountAsLegalBallOrBallFaced()
        {
            var engine = new InningsScoringEngine(5);
            DeliveryOutcome ball = Ball();
            ball.extraType = ExtraType.Wide;
            ball.extraRuns = 2;
            InningsSnapshot score = engine.RegisterDelivery(ball);
            Assert.AreEqual(3, score.runs);
            Assert.AreEqual(0, score.legalBalls);
            Assert.AreEqual(0, engine.GetBatterBalls("bat1"));
            Assert.AreEqual(3, engine.GetBowlerConcededRuns("bowl1"));
        }

        [Test]
        public void NoBallAddsPenaltyAndDoesNotCountAsLegalBall()
        {
            var engine = new InningsScoringEngine(5);
            DeliveryOutcome ball = Ball();
            ball.extraType = ExtraType.NoBall;
            ball.batterRuns = 2;
            engine.RegisterDelivery(ball);
            Assert.AreEqual(3, engine.Snapshot.runs);
            Assert.AreEqual(0, engine.Snapshot.legalBalls);
            Assert.AreEqual(1, engine.GetBatterBalls("bat1"));
            Assert.AreEqual(3, engine.GetBowlerConcededRuns("bowl1"));
        }

        [Test]
        public void ByesCountAsLegalBallButAreNotChargedToBowler()
        {
            var engine = new InningsScoringEngine(5);
            DeliveryOutcome ball = Ball();
            ball.extraType = ExtraType.Bye;
            ball.extraRuns = 2;
            engine.RegisterDelivery(ball);
            Assert.AreEqual(1, engine.Snapshot.legalBalls);
            Assert.AreEqual(0, engine.GetBowlerConcededRuns("bowl1"));
        }

        [Test]
        public void RunOutAddsWicketButNotBowlerWicket()
        {
            var engine = new InningsScoringEngine(5);
            DeliveryOutcome ball = Ball();
            ball.isWicket = true;
            ball.wicketKind = WicketKind.RunOut;
            ball.dismissedPlayerId = "bat1";
            engine.RegisterDelivery(ball);
            Assert.AreEqual(1, engine.Snapshot.wickets);
            Assert.AreEqual(0, engine.GetBowlerWickets("bowl1"));
        }

        [Test]
        public void InningsCompletesAtConfiguredOvers()
        {
            var engine = new InningsScoringEngine(5);
            for (int i = 0; i < 30; i++) engine.RegisterDelivery(Ball("bat" + i, "bowl" + (i % 5)));
            Assert.IsTrue(engine.Snapshot.isComplete);
            Assert.AreEqual("Overs completed", engine.Snapshot.completionReason);
        }

        [Test]
        public void InningsCompletesWhenTargetReached()
        {
            var engine = new InningsScoringEngine(5, 10, 3);
            DeliveryOutcome ball = Ball();
            ball.batterRuns = 3;
            engine.RegisterDelivery(ball);
            Assert.IsTrue(engine.Snapshot.isComplete);
            Assert.AreEqual("Target reached", engine.Snapshot.completionReason);
        }

        [Test]
        public void FiveOverBowlerCannotDeliverSeventhLegalBall()
        {
            var engine = new InningsScoringEngine(5);
            for (int i = 0; i < 6; i++) engine.RegisterDelivery(Ball("bat" + i));
            Assert.Throws<InvalidOperationException>(() => engine.RegisterDelivery(Ball("bat7")));
        }

        [Test]
        public void WideBeforeSixthLegalBallDoesNotUseBowlerQuota()
        {
            var engine = new InningsScoringEngine(5);
            for (int i = 0; i < 5; i++) engine.RegisterDelivery(Ball("bat" + i));
            DeliveryOutcome wide = Ball("bat5");
            wide.extraType = ExtraType.Wide;
            engine.RegisterDelivery(wide);
            Assert.AreEqual(5, engine.GetBowlerLegalBalls("bowl1"));
            engine.RegisterDelivery(Ball("bat6"));
            Assert.AreEqual(6, engine.GetBowlerLegalBalls("bowl1"));
            Assert.Throws<InvalidOperationException>(() => engine.RegisterDelivery(wide));
        }

        [Test]
        public void InvalidWideWithBatterRunsIsRejected()
        {
            DeliveryOutcome ball = Ball();
            ball.extraType = ExtraType.Wide;
            ball.batterRuns = 1;
            Assert.Throws<InvalidOperationException>(() => ball.Validate());
        }
    }
}