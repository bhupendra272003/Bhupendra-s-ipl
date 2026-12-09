using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class RunOutAdjudicationRunningDirectionTests
    {
        [Test]
        public void WicketAtStrikerEndChecksNonStrikerRunningTowardIt()
        {
            var batters = new BatterRunningState("batter-striker", "batter-non-striker");
            Assert.IsTrue(batters.StartRun(1.0));

            RunOutDecision decision = new RunOutAdjudicationService().Resolve(
                "delivery-striker-end", batters,
                Break("delivery-striker-end", BattingEnd.Striker, 3.0),
                new List<CreaseGroundingEvidence>
                {
                    Grounding("delivery-striker-end", "batter-non-striker",
                        BattingEnd.Striker, 2.5, false)
                });

            Assert.IsTrue(decision.IsOut);
            Assert.AreEqual("batter-non-striker", decision.DismissedBatterId);
            Assert.AreEqual(BattingEnd.Striker, decision.AttackedEnd);
        }

        [Test]
        public void WicketAtNonStrikerEndChecksStrikerRunningTowardIt()
        {
            var batters = new BatterRunningState("batter-striker", "batter-non-striker");
            Assert.IsTrue(batters.StartRun(1.0));

            RunOutDecision decision = new RunOutAdjudicationService().Resolve(
                "delivery-non-striker-end", batters,
                Break("delivery-non-striker-end", BattingEnd.NonStriker, 3.0),
                new List<CreaseGroundingEvidence>
                {
                    Grounding("delivery-non-striker-end", "batter-striker",
                        BattingEnd.NonStriker, 2.5, false)
                });

            Assert.IsTrue(decision.IsOut);
            Assert.AreEqual("batter-striker", decision.DismissedBatterId);
            Assert.AreEqual(BattingEnd.NonStriker, decision.AttackedEnd);
        }

        [Test]
        public void UsesUpdatedRunningSlotsForSecondRunAfterStrikeRotation()
        {
            var batters = new BatterRunningState("batter-striker", "batter-non-striker");
            Assert.IsTrue(batters.StartRun(1.0));
            Assert.IsTrue(batters.RecordGrounding("batter-striker", BattingEnd.NonStriker, 2.0));
            Assert.IsTrue(batters.RecordGrounding("batter-non-striker", BattingEnd.Striker, 2.1));
            Assert.AreEqual(1, batters.CompletedRuns);
            Assert.IsTrue(batters.BeginNextRun(2.2));

            RunOutDecision decision = new RunOutAdjudicationService().Resolve(
                "delivery-second-run", batters,
                Break("delivery-second-run", BattingEnd.Striker, 4.0),
                new List<CreaseGroundingEvidence>
                {
                    Grounding("delivery-second-run", "batter-striker",
                        BattingEnd.Striker, 3.5, false)
                });

            Assert.IsTrue(decision.IsOut);
            Assert.AreEqual("batter-striker", decision.DismissedBatterId);
        }

        [Test]
        public void DoesNotDismissBatterWhoAlreadyGroundedAtAttackedEnd()
        {
            var batters = new BatterRunningState("batter-striker", "batter-non-striker");
            Assert.IsTrue(batters.StartRun(1.0));
            Assert.IsTrue(batters.RecordGrounding("batter-non-striker", BattingEnd.Striker, 2.0));

            RunOutDecision decision = new RunOutAdjudicationService().Resolve(
                "delivery-safe-end", batters,
                Break("delivery-safe-end", BattingEnd.Striker, 3.0),
                new List<CreaseGroundingEvidence>
                {
                    Grounding("delivery-safe-end", "batter-non-striker",
                        BattingEnd.Striker, 2.0, true)
                });

            Assert.IsFalse(decision.IsOut);
            StringAssert.Contains("grounded at the attacked end", decision.Reason);
        }


        [Test]
        public void LatestUngroundedEvidenceCanSupersedeEarlierSafeGrounding()
        {
            var batters = new BatterRunningState("batter-striker", "batter-non-striker");
            Assert.IsTrue(batters.StartRun(1.0));
            Assert.IsTrue(batters.RecordGrounding("batter-non-striker", BattingEnd.Striker, 2.0));

            RunOutDecision decision = new RunOutAdjudicationService().Resolve(
                "delivery-left-crease", batters,
                Break("delivery-left-crease", BattingEnd.Striker, 3.0),
                new List<CreaseGroundingEvidence>
                {
                    Grounding("delivery-left-crease", "batter-non-striker",
                        BattingEnd.Striker, 2.0, true),
                    Grounding("delivery-left-crease", "batter-non-striker",
                        BattingEnd.Striker, 2.5, false)
                });

            Assert.IsTrue(decision.IsOut);
            Assert.AreEqual("batter-non-striker", decision.DismissedBatterId);
        }

        private static WicketBreakEvidence Break(string deliveryId, BattingEnd end, double timestamp)
        {
            return new WicketBreakEvidence
            {
                deliveryId = deliveryId,
                fielderId = "fielder-01",
                attackedEnd = end,
                timestamp = timestamp,
                wicketActuallyBroken = true
            };
        }

        private static CreaseGroundingEvidence Grounding(string deliveryId, string batterId,
            BattingEnd end, double timestamp, bool grounded)
        {
            return new CreaseGroundingEvidence
            {
                deliveryId = deliveryId,
                batterId = batterId,
                end = end,
                timestamp = timestamp,
                groundedBehindCrease = grounded
            };
        }
    }
}
