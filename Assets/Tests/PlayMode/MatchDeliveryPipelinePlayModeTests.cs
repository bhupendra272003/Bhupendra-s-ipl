using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using IPLLegends.Rules;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class MatchDeliveryPipelinePlayModeTests
    {
        [Test]
        public void WideThenFourRunsThroughAdjudicatorScorerAndFlow()
        {
            var flow = new MatchFlowStateMachine();
            var scoring = new InningsScoringEngine(5);

            Assert.IsTrue(flow.TryStartDelivery());
            Assert.IsTrue(flow.MarkBallSettled());
            DeliveryOutcome wide = DeliveryAdjudicator.Adjudicate(new DeliveryAdjudicationInput
            {
                strikerId = "striker", bowlerId = "bowler", call = DeliveryCall.Wide
            });
            InningsSnapshot afterWide = scoring.RegisterDelivery(wide);
            flow.MarkDeliveryScored(afterWide.isComplete, false, false);
            Assert.AreEqual(1, afterWide.runs);
            Assert.AreEqual(0, afterWide.legalBalls);
            Assert.AreEqual(MatchFlowState.ReadyForDelivery, flow.State);

            Assert.IsTrue(flow.TryStartDelivery());
            Assert.IsTrue(flow.MarkBallSettled());
            DeliveryOutcome four = DeliveryAdjudicator.Adjudicate(new DeliveryAdjudicationInput
            {
                strikerId = "striker", bowlerId = "bowler",
                call = DeliveryCall.Fair, boundary = BoundaryResult.Four
            });
            InningsSnapshot afterFour = scoring.RegisterDelivery(four);
            flow.MarkDeliveryScored(afterFour.isComplete, false, false);
            Assert.AreEqual(5, afterFour.runs);
            Assert.AreEqual(1, afterFour.legalBalls);
            Assert.AreEqual(4, scoring.GetBatterRuns("striker"));
            Assert.AreEqual(5, scoring.GetBowlerConcededRuns("bowler"));
            Assert.AreEqual(MatchFlowState.ReadyForDelivery, flow.State);
        }

        [Test]
        public void SixLegalDeliveriesRequireBowlerChangeAndRespectFiveOverQuota()
        {
            var flow = new MatchFlowStateMachine();
            var scoring = new InningsScoringEngine(5);
            for (int i = 0; i < 6; i++)
            {
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(flow.MarkBallSettled());
                DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(new DeliveryAdjudicationInput
                {
                    strikerId = "striker", bowlerId = "bowler1", call = DeliveryCall.Fair
                });
                InningsSnapshot snapshot = scoring.RegisterDelivery(outcome);
                flow.MarkDeliveryScored(snapshot.isComplete, snapshot.legalBalls == 6, false);
            }

            Assert.AreEqual(6, scoring.GetBowlerLegalBalls("bowler1"));
            Assert.IsFalse(BowlingRules.CanStartOver(5, scoring.GetBowlerLegalBalls("bowler1") / 6));
            Assert.AreEqual(MatchFlowState.AwaitingBowlerChange, flow.State);
            Assert.IsFalse(flow.TryStartDelivery());
            Assert.IsTrue(flow.CompleteBowlerChange());
            Assert.IsTrue(BowlingRules.CanStartOver(5, scoring.GetBowlerLegalBalls("bowler2") / 6));
            Assert.IsTrue(flow.TryStartDelivery());
        }

        [Test]
        public void ReachingTargetCompletesInningsAndBlocksNextDelivery()
        {
            var flow = new MatchFlowStateMachine();
            var scoring = new InningsScoringEngine(5, 10, 4);
            Assert.IsTrue(flow.TryStartDelivery());
            Assert.IsTrue(flow.MarkBallSettled());
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(new DeliveryAdjudicationInput
            {
                strikerId = "striker", bowlerId = "bowler",
                call = DeliveryCall.Fair, boundary = BoundaryResult.Four
            });
            InningsSnapshot snapshot = scoring.RegisterDelivery(outcome);
            flow.MarkDeliveryScored(snapshot.isComplete, false, false);
            Assert.IsTrue(snapshot.isComplete);
            Assert.AreEqual("Target reached", snapshot.completionReason);
            Assert.AreEqual(MatchFlowState.InningsComplete, flow.State);
            Assert.IsFalse(flow.TryStartDelivery());
        }

        [UnityTest]
        public IEnumerator PhysicsBallSettlesAndRaisesStoppedEvent()
        {
            GameObject ground = new GameObject("PlayModeTest_Ground");
            ground.transform.position = new Vector3(0f, -0.1f, 0f);
            BoxCollider groundCollider = ground.AddComponent<BoxCollider>();
            groundCollider.size = new Vector3(5f, 0.2f, 5f);

            GameObject ballObject = new GameObject("PlayModeTest_Ball");
            ballObject.transform.position = new Vector3(0f, 0.8f, 0f);
            Rigidbody body = ballObject.AddComponent<Rigidbody>();
            SphereCollider sphere = ballObject.AddComponent<SphereCollider>();
            sphere.radius = 0.036f;
            CricketBallPhysics ball = ballObject.AddComponent<CricketBallPhysics>();
            body.drag = 2f;

            bool stopped = false;
            ball.Stopped += _ => stopped = true;
            ball.Launch(Vector3.zero, Vector3.zero);

            float elapsed = 0f;
            while (!stopped && elapsed < 8f)
            {
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
            }

            Assert.IsTrue(stopped, "Ball did not settle within the eight-second PlayMode test window.");
            Assert.IsFalse(ball.IsLaunched);
            Object.Destroy(ballObject);
            Object.Destroy(ground);
            yield return null;
        }
    }
}