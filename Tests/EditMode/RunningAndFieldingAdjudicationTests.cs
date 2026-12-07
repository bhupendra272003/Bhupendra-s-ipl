using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class RunningAndFieldingAdjudicationTests
    {
        [Test]
        public void RunCountsOnlyAfterBothBattersGroundAtOppositeEnds()
        {
            var state = new BatterRunningState("striker", "non");
            Assert.IsTrue(state.StartRun(1));
            Assert.IsTrue(state.RecordGrounding("striker", BattingEnd.NonStriker, 2));
            Assert.AreEqual(0, state.CompletedRuns);
            Assert.IsTrue(state.RecordGrounding("non", BattingEnd.Striker, 2.2));
            Assert.AreEqual(1, state.CompletedRuns);
            Assert.AreEqual("non", state.StrikerId);
            Assert.AreEqual("striker", state.NonStrikerId);
        }

        [Test]
        public void CancelledAttemptDoesNotCountARun()
        {
            var state = new BatterRunningState("striker", "non");
            state.StartRun(1);
            Assert.IsTrue(state.CancelRun());
            Assert.AreEqual(0, state.CompletedRuns);
            Assert.IsFalse(state.RecordGrounding("striker", BattingEnd.NonStriker, 2));
        }

        [Test]
        public void DuplicateGroundingCannotCompleteSameRunTwice()
        {
            var state = new BatterRunningState("striker", "non");
            state.StartRun(1);
            state.RecordGrounding("striker", BattingEnd.NonStriker, 2);
            state.RecordGrounding("non", BattingEnd.Striker, 2.1);
            Assert.AreEqual(1, state.CompletedRuns);
            Assert.IsFalse(state.RecordGrounding("striker", BattingEnd.NonStriker, 2.2));
            Assert.AreEqual(1, state.CompletedRuns);
        }

        [Test]
        public void GroundingBeforeRunStartsIsRejected()
        {
            var state = new BatterRunningState("striker", "non");
            state.StartRun(3);
            Assert.IsFalse(state.RecordGrounding("striker", BattingEnd.NonStriker, 2));
            Assert.AreEqual(0, state.CompletedRuns);
        }

        [Test]
        public void BatterGroundedAtAttackedEndBeforeBreakIsSafe()
        {
            var state = new BatterRunningState("striker", "non");
            var service = new RunOutAdjudicationService();
            var decision = service.Resolve("d1", state,
                new WicketBreakEvidence { deliveryId = "d1", fielderId = "keeper", attackedEnd = BattingEnd.Striker, timestamp = 4, wicketActuallyBroken = true },
                new List<CreaseGroundingEvidence> {
                    new CreaseGroundingEvidence { deliveryId = "d1", batterId = "striker", end = BattingEnd.Striker, timestamp = 3.9, groundedBehindCrease = true }
                });
            Assert.IsFalse(decision.IsOut);
        }

        [Test]
        public void BatterShortAtAttackedEndIsRunOut()
        {
            var state = new BatterRunningState("striker", "non");
            var service = new RunOutAdjudicationService();
            var decision = service.Resolve("d1", state,
                new WicketBreakEvidence { deliveryId = "d1", fielderId = "keeper", attackedEnd = BattingEnd.Striker, timestamp = 4, wicketActuallyBroken = true },
                new List<CreaseGroundingEvidence> {
                    new CreaseGroundingEvidence { deliveryId = "d1", batterId = "striker", end = BattingEnd.Striker, timestamp = 3.9, groundedBehindCrease = false }
                });
            Assert.IsTrue(decision.IsOut);
            Assert.AreEqual("striker", decision.DismissedBatterId);
            Assert.AreEqual("keeper", decision.FielderId);
        }

        [Test]
        public void WrongEndEvidenceCannotMakeOtherBatterOut()
        {
            var state = new BatterRunningState("striker", "non");
            var service = new RunOutAdjudicationService();
            var decision = service.Resolve("d1", state,
                new WicketBreakEvidence { deliveryId = "d1", fielderId = "keeper", attackedEnd = BattingEnd.Striker, timestamp = 4, wicketActuallyBroken = true },
                new List<CreaseGroundingEvidence> {
                    new CreaseGroundingEvidence { deliveryId = "d1", batterId = "non", end = BattingEnd.NonStriker, timestamp = 2, groundedBehindCrease = true },
                    new CreaseGroundingEvidence { deliveryId = "d1", batterId = "striker", end = BattingEnd.Striker, timestamp = 3, groundedBehindCrease = false }
                });
            Assert.IsTrue(decision.IsOut);
            Assert.AreEqual("striker", decision.DismissedBatterId);
        }

        [Test]
        public void SimultaneousCreaseAndWicketBreakEvidenceDoesNotProveRunOut()
        {
            var state = new BatterRunningState("striker", "non");
            var service = new RunOutAdjudicationService();
            var decision = service.Resolve("d-simultaneous", state,
                new WicketBreakEvidence { deliveryId = "d-simultaneous", fielderId = "keeper", attackedEnd = BattingEnd.Striker, timestamp = 4, wicketActuallyBroken = true },
                new List<CreaseGroundingEvidence> {
                    new CreaseGroundingEvidence { deliveryId = "d-simultaneous", batterId = "striker", end = BattingEnd.Striker, timestamp = 4, groundedBehindCrease = false }
                });
            Assert.IsFalse(decision.IsOut);
        }

        [Test]
        public void LatestPreBreakCreaseStateOverridesEarlierGrounding()
        {
            var state = new BatterRunningState("striker", "non");
            var service = new RunOutAdjudicationService();
            var decision = service.Resolve("d1", state,
                new WicketBreakEvidence { deliveryId = "d1", fielderId = "keeper", attackedEnd = BattingEnd.Striker, timestamp = 5, wicketActuallyBroken = true },
                new List<CreaseGroundingEvidence> {
                    new CreaseGroundingEvidence { deliveryId = "d1", batterId = "striker", end = BattingEnd.Striker, timestamp = 2, groundedBehindCrease = true },
                    new CreaseGroundingEvidence { deliveryId = "d1", batterId = "striker", end = BattingEnd.Striker, timestamp = 4.5, groundedBehindCrease = false }
                });
            Assert.IsTrue(decision.IsOut);
            Assert.AreEqual("striker", decision.DismissedBatterId);
        }

        [Test]
        public void StaleEvidenceFromPreviousDeliveryIsIgnored()
        {
            var state = new BatterRunningState("striker", "non");
            var service = new RunOutAdjudicationService();
            var decision = service.Resolve("d2", state,
                new WicketBreakEvidence { deliveryId = "d2", fielderId = "keeper", attackedEnd = BattingEnd.Striker, timestamp = 4, wicketActuallyBroken = true },
                new List<CreaseGroundingEvidence> {
                    new CreaseGroundingEvidence { deliveryId = "d1", batterId = "non", end = BattingEnd.Striker, timestamp = 2, groundedBehindCrease = true }
                });
            Assert.IsFalse(decision.IsOut);
        }

        [Test]
        public void MissingWicketBreakDoesNotLockDeliveryAgainstLaterValidEvidence()
        {
            var state = new BatterRunningState("striker", "non");
            var service = new RunOutAdjudicationService();
            var pending = service.Resolve("d1", state, null, null);
            Assert.IsFalse(pending.IsOut);
            var resolved = service.Resolve("d1", state,
                new WicketBreakEvidence { deliveryId = "d1", fielderId = "keeper", attackedEnd = BattingEnd.Striker, timestamp = 4, wicketActuallyBroken = true },
                new List<CreaseGroundingEvidence> {
                    new CreaseGroundingEvidence { deliveryId = "d1", batterId = "striker", end = BattingEnd.Striker, timestamp = 3, groundedBehindCrease = false }
                });
            Assert.IsTrue(resolved.IsOut);
        }

        [Test]
        public void DuplicateRunOutResolutionReturnsOriginalDecision()
        {
            var state = new BatterRunningState("striker", "non");
            var service = new RunOutAdjudicationService();
            var first = service.Resolve("d1", state,
                new WicketBreakEvidence { deliveryId = "d1", fielderId = "keeper", attackedEnd = BattingEnd.Striker, timestamp = 4, wicketActuallyBroken = true },
                new List<CreaseGroundingEvidence> {
                    new CreaseGroundingEvidence { deliveryId = "d1", batterId = "striker", end = BattingEnd.Striker, timestamp = 3, groundedBehindCrease = false }
                });
            var second = service.Resolve("d1", state, null, null);
            Assert.AreSame(first, second);
            Assert.IsTrue(first.IsOut);
        }

        [Test]
        public void CatchBeforeGroundContactIsValid()
        {
            var decision = CatchAdjudicationService.Resolve("d1",
                new CatchEvidence { deliveryId = "d1", batterId = "batter", fielderId = "f1", controlled = true, controlTimestamp = 2, groundContactTimestamp = 3 },
                DeliveryCall.Fair);
            Assert.IsTrue(decision.IsOut);
            Assert.AreEqual("f1", decision.FielderId);
        }

        [Test]
        public void CatchAfterGroundContactIsInvalid()
        {
            var decision = CatchAdjudicationService.Resolve("d1",
                new CatchEvidence { deliveryId = "d1", batterId = "batter", fielderId = "f1", controlled = true, controlTimestamp = 3, groundContactTimestamp = 2 },
                DeliveryCall.Fair);
            Assert.IsFalse(decision.IsOut);
        }

        [Test]
        public void CatchWithoutIdentifiedFielderIsInvalid()
        {
            var decision = CatchAdjudicationService.Resolve("d1",
                new CatchEvidence { deliveryId = "d1", batterId = "batter", controlled = true, controlTimestamp = 1, groundContactTimestamp = 2 },
                DeliveryCall.Fair);
            Assert.IsFalse(decision.IsOut);
        }

        [Test]
        public void CatchAfterBoundaryAndCatchOnNoBallAreInvalid()
        {
            var evidence = new CatchEvidence { deliveryId = "d1", batterId = "batter", fielderId = "f1", controlled = true, controlTimestamp = 1, groundContactTimestamp = 2, boundaryAlreadyReached = true };
            Assert.IsFalse(CatchAdjudicationService.Resolve("d1", evidence, DeliveryCall.Fair).IsOut);
            evidence.boundaryAlreadyReached = false;
            Assert.IsFalse(CatchAdjudicationService.Resolve("d1", evidence, DeliveryCall.NoBall).IsOut);
        }

        [Test]
        public void FieldingPipelineRegistersCatchThroughAuthoritativeScoringEngine()
        {
            var engine = new InningsScoringEngine(5);
            var pipeline = new FieldingDeliveryPipeline();
            var result = pipeline.ResolveAndRegister("d-catch",
                new DeliveryAdjudicationInput { strikerId = "batter", bowlerId = "bowler", call = DeliveryCall.Fair },
                new CatchEvidence { deliveryId = "d-catch", batterId = "batter", fielderId = "f1", controlled = true, controlTimestamp = 1, groundContactTimestamp = 2 },
                null, null, null, engine);
            Assert.IsTrue(result.Outcome.isWicket);
            Assert.AreEqual(WicketKind.Caught, result.Outcome.wicketKind);
            Assert.AreEqual("batter", result.Outcome.dismissedPlayerId);
            Assert.AreEqual(1, result.Snapshot.wickets);
            Assert.AreEqual(0, result.Snapshot.runs);
        }

        [Test]
        public void FieldingPipelineRegistersRunOutAndRejectsDuplicateDelivery()
        {
            var engine = new InningsScoringEngine(5);
            var pipeline = new FieldingDeliveryPipeline();
            var batters = new BatterRunningState("striker", "non");
            var input = new DeliveryAdjudicationInput { strikerId = "striker", bowlerId = "bowler", call = DeliveryCall.Fair };
            var wicketBreak = new WicketBreakEvidence { deliveryId = "d-runout", fielderId = "keeper", attackedEnd = BattingEnd.Striker, timestamp = 3, wicketActuallyBroken = true };
            var result = pipeline.ResolveAndRegister("d-runout", input, null, batters, wicketBreak,
                new List<CreaseGroundingEvidence> {
                    new CreaseGroundingEvidence { deliveryId = "d-runout", batterId = "striker", end = BattingEnd.Striker, timestamp = 2.9, groundedBehindCrease = false }
                }, engine);
            Assert.IsTrue(result.Outcome.isWicket);
            Assert.AreEqual(WicketKind.RunOut, result.Outcome.wicketKind);
            Assert.AreEqual("striker", result.Outcome.dismissedPlayerId);
            Assert.AreEqual(1, result.Snapshot.wickets);
            Assert.Throws<System.InvalidOperationException>(() =>
                pipeline.ResolveAndRegister("d-runout",
                    new DeliveryAdjudicationInput { strikerId = "striker", bowlerId = "bowler", call = DeliveryCall.Fair },
                    null, batters, wicketBreak, null, engine));
            Assert.AreEqual(1, engine.Snapshot.wickets);
        }

        [Test]
        public void MatchFlowBridgeRegistersCatchInMatchLedgerAndPublishesDeliveryEvent()
        {
            var session = new MatchSessionCoordinator("match-fielding", "team-a", "team-b", "team-a", 5);
            session.Start();
            MatchDeliveryEvent observed = null;
            session.DeliveryRegistered += delivery => observed = delivery;

            var flow = new MatchFlowStateMachine();
            var bridge = new MatchFlowSessionBridge(flow, session);
            Assert.IsTrue(bridge.TryStartDelivery());
            Assert.IsTrue(bridge.MarkBallSettled());

            var result = bridge.RegisterSettledDelivery("match-fielding|I1|D1",
                new DeliveryAdjudicationInput { strikerId = "batter", bowlerId = "bowler", call = DeliveryCall.Fair },
                new CatchEvidence { deliveryId = "match-fielding|I1|D1", batterId = "batter", fielderId = "fielder", controlled = true, controlTimestamp = 1, groundContactTimestamp = 2 },
                null, null, null, "non-striker");

            Assert.AreEqual(1, result.Snapshot.wickets);
            Assert.AreEqual("batter", result.Outcome.dismissedPlayerId);
            Assert.IsNotNull(observed);
            Assert.AreEqual("match-fielding", observed.matchId);
            Assert.AreEqual("match-fielding|I1|D1", observed.deliveryId);
            Assert.AreEqual(1, observed.inningsNumber);
            Assert.AreEqual("team-a", observed.battingTeamId);
            Assert.AreEqual(WicketKind.Caught, observed.outcome.wicketKind);
            int recordedCatches = 0;
            for (int i = 0; i < session.Performance.Players.Count; i++)
                if (session.Performance.Players[i].playerId == "fielder")
                    recordedCatches = session.Performance.Players[i].catches;
            Assert.AreEqual(1, recordedCatches);
            Assert.AreEqual(MatchFlowState.AwaitingBatterChange, flow.State);
            Assert.IsTrue(bridge.CompleteBatterChange());
            Assert.AreEqual(MatchFlowState.ReadyForDelivery, flow.State);
        }

        [Test]
        public void CompletedBoundaryCannotBeOverwrittenByCatchOrRunOutEvidence()
        {
            var engine = new InningsScoringEngine(5);
            var pipeline = new FieldingDeliveryPipeline();
            var batters = new BatterRunningState("striker", "non-striker");
            var result = pipeline.ResolveAndRegister("boundary-terminal",
                new DeliveryAdjudicationInput { strikerId = "striker", bowlerId = "bowler", call = DeliveryCall.Fair, boundary = BoundaryResult.Four },
                new CatchEvidence { deliveryId = "boundary-terminal", batterId = "striker", fielderId = "fielder", controlled = true, controlTimestamp = 1, groundContactTimestamp = 2 },
                batters,
                new WicketBreakEvidence { deliveryId = "boundary-terminal", fielderId = "keeper", attackedEnd = BattingEnd.Striker, timestamp = 3, wicketActuallyBroken = true },
                null, engine);
            Assert.IsFalse(result.Outcome.isWicket);
            Assert.AreEqual(4, result.Snapshot.runs);
            Assert.AreEqual(0, result.Snapshot.wickets);
        }

        [Test]
        public void FieldingPipelineRejectsCatchEvidenceForNonStriker()
        {
            var engine = new InningsScoringEngine(5);
            var pipeline = new FieldingDeliveryPipeline();
            var batters = new BatterRunningState("striker", "non-striker");
            var result = pipeline.ResolveAndRegister("non-striker-catch",
                new DeliveryAdjudicationInput { strikerId = "striker", bowlerId = "bowler", call = DeliveryCall.Fair },
                new CatchEvidence { deliveryId = "non-striker-catch", batterId = "non-striker", fielderId = "fielder", controlled = true, controlTimestamp = 1, groundContactTimestamp = 2 },
                batters, null, null, engine);
            Assert.IsFalse(result.Outcome.isWicket);
            Assert.AreEqual(0, result.Snapshot.wickets);
        }

        [Test]
        public void MatchFlowBridgeUsesCompletedRunsAndRotatedStrikeFromRunningState()
        {
            var session = new MatchSessionCoordinator("match-running", "team-a", "team-b", "team-a", 5);
            session.Start();
            var running = new BatterRunningState("striker", "non-striker");
            Assert.IsTrue(running.StartRun(1));
            Assert.IsTrue(running.RecordGrounding("striker", BattingEnd.NonStriker, 2));
            Assert.IsTrue(running.RecordGrounding("non-striker", BattingEnd.Striker, 2.5));

            var bridge = new MatchFlowSessionBridge(new MatchFlowStateMachine(), session);
            bridge.TryStartDelivery();
            bridge.MarkBallSettled();
            var result = bridge.RegisterSettledDelivery("match-running|I1|D1",
                new DeliveryAdjudicationInput { strikerId = "striker", bowlerId = "bowler", call = DeliveryCall.Fair },
                null, running, null, null, "stale-non-striker");

            Assert.AreEqual("striker", result.Outcome.strikerId);
            Assert.AreEqual(1, result.Outcome.batterRuns);
            Assert.AreEqual(1, result.Snapshot.runs);
            Assert.AreEqual(3, session.Performance.Players.Count);
        }

        [Test]
        public void OverEndWicketReplacesBatterThenRotatesStrikeBeforeNextOver()
        {
            var session = new MatchSessionCoordinator("match-over-end", "team-a", "team-b", "team-a", 5);
            session.Start();
            var batters = new BatterRunningState("striker", "non-striker");
            var flow = new MatchFlowStateMachine();
            var bridge = new MatchFlowSessionBridge(flow, session);

            for (int ball = 1; ball <= 6; ball++)
            {
                Assert.IsTrue(bridge.TryStartDelivery());
                Assert.IsTrue(bridge.MarkBallSettled());
                string deliveryId = "match-over-end|I1|D" + ball;
                bool finalBall = ball == 6;
                bridge.RegisterSettledDelivery(deliveryId,
                    new DeliveryAdjudicationInput { strikerId = batters.StrikerId, bowlerId = "bowler", call = DeliveryCall.Fair },
                    finalBall ? new CatchEvidence { deliveryId = deliveryId, batterId = batters.StrikerId, fielderId = "fielder", controlled = true, controlTimestamp = 1, groundContactTimestamp = 2 } : null,
                    batters, null, null, batters.NonStrikerId);
                if (!finalBall) Assert.AreEqual(MatchFlowState.ReadyForDelivery, flow.State);
            }

            Assert.AreEqual(MatchFlowState.AwaitingBatterAndBowlerChange, flow.State);
            Assert.IsTrue(bridge.CompleteBatterChange("replacement"));
            Assert.AreEqual("non-striker", batters.StrikerId);
            Assert.AreEqual("replacement", batters.NonStrikerId);
            Assert.IsTrue(bridge.CompleteBowlerChange());
            Assert.AreEqual(MatchFlowState.ReadyForDelivery, flow.State);
        }

        [Test]
        public void MatchFlowBridgeDoesNotCommitTheSameDeliveryTwice()
        {
            var session = new MatchSessionCoordinator("match-once", "team-a", "team-b", "team-a", 5);
            session.Start();
            var flow = new MatchFlowStateMachine();
            var bridge = new MatchFlowSessionBridge(flow, session);
            bridge.TryStartDelivery();
            bridge.MarkBallSettled();

            bridge.RegisterSettledDelivery("match-once|I1|D1",
                new DeliveryAdjudicationInput { strikerId = "batter", bowlerId = "bowler", call = DeliveryCall.Fair },
                null, null, null, null, "non-striker");
            Assert.IsTrue(bridge.TryStartDelivery());
            Assert.IsTrue(bridge.MarkBallSettled());
            Assert.Throws<System.InvalidOperationException>(() =>
                bridge.RegisterSettledDelivery("match-once|I1|D1",
                    new DeliveryAdjudicationInput { strikerId = "batter", bowlerId = "bowler", call = DeliveryCall.Fair },
                    null, null, null, null, "non-striker"));
            Assert.AreEqual(1, session.CurrentScore.legalBalls);
        }

        [Test]
        public void OneDeliveryCanOnlyCommitOneTerminalResult()
        {
            var guard = new DeliveryTerminalGuard();
            Assert.IsTrue(guard.TryCommit("d1"));
            Assert.IsFalse(guard.TryCommit("d1"));
            Assert.IsTrue(guard.IsCommitted("d1"));
            Assert.IsTrue(guard.TryCommit("d2"));
        }
    }
}