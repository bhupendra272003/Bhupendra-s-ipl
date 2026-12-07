using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using IPLLegends.Rules;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class MatchFlowFieldingIntegrationTests
    {
        private static MatchFlowCoordinator CreateCoordinator(out GameObject host)
        {
            host = new GameObject("M33_MatchFlowFielding_Test");
            var coordinator = host.AddComponent<MatchFlowCoordinator>();
            FieldInfo field = typeof(MatchFlowCoordinator).GetField("flow",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Match flow state machine field was not found.");
            var flow = (MatchFlowStateMachine)field.GetValue(coordinator);
            Assert.IsTrue(flow.TryStartDelivery());
            Assert.IsTrue(flow.MarkBallSettled());
            return coordinator;
        }

        [Test]
        public void LiveMatchCoordinatorRegistersCatchAndAcceptsReplacementBatter()
        {
            GameObject host;
            MatchFlowCoordinator coordinator = CreateCoordinator(out host);
            try
            {
                var batters = new BatterRunningState("batter_01", "batter_02");
                InningsSnapshot snapshot = coordinator.SubmitFieldingAdjudication("match_01|I1|D1",
                    new DeliveryAdjudicationInput
                    {
                        strikerId = "batter_01", bowlerId = "bowler_01", call = DeliveryCall.Fair
                    },
                    new CatchEvidence
                    {
                        deliveryId = "match_01|I1|D1", batterId = "batter_01",
                        fielderId = "fielder_01", controlled = true,
                        controlTimestamp = 1, groundContactTimestamp = 2
                    },
                    batters, null, null);

                Assert.AreEqual(1, snapshot.wickets);
                Assert.AreEqual(MatchFlowState.AwaitingBatterChange, coordinator.State);
                Assert.IsTrue(coordinator.SetNextBatter("batter_03", "Replacement"));
                Assert.AreEqual(MatchFlowState.ReadyForDelivery, coordinator.State);

                int catches = 0;
                foreach (var player in coordinator.Performance.Players)
                    if (player.playerId == "fielder_01") catches = player.catches;
                Assert.AreEqual(1, catches);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void LiveMatchCoordinatorRequiresFieldingEvidenceForCaughtAndRunOutDismissals()
        {
            GameObject host;
            MatchFlowCoordinator coordinator = CreateCoordinator(out host);
            try
            {
                Assert.Throws<System.InvalidOperationException>(() =>
                    coordinator.SubmitAdjudication(new DeliveryAdjudicationInput
                    {
                        strikerId = "batter_01", bowlerId = "bowler_01",
                        call = DeliveryCall.Fair, isWicket = true,
                        wicketKind = WicketKind.Caught, dismissedPlayerId = "batter_01"
                    }));
                Assert.AreEqual(0, coordinator.Score.wickets);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void LiveMatchCoordinatorCreditsRunToDeliveryStrikerAndRunOutToBatterAtAttackedEnd()
        {
            GameObject host;
            MatchFlowCoordinator coordinator = CreateCoordinator(out host);
            try
            {
                var batters = new BatterRunningState("batter_01", "batter_02");
                Assert.IsTrue(batters.StartRun(0.5));
                Assert.IsTrue(batters.RecordGrounding("batter_01", BattingEnd.NonStriker, 1));
                Assert.IsTrue(batters.RecordGrounding("batter_02", BattingEnd.Striker, 1.2));

                InningsSnapshot snapshot = coordinator.SubmitFieldingAdjudication("match_01|I1|D1",
                    new DeliveryAdjudicationInput
                    {
                        strikerId = "batter_01", bowlerId = "bowler_01", call = DeliveryCall.Fair
                    },
                    null, batters,
                    new WicketBreakEvidence
                    {
                        deliveryId = "match_01|I1|D1", fielderId = "keeper_01",
                        attackedEnd = BattingEnd.Striker, timestamp = 2, wicketActuallyBroken = true
                    },
                    new System.Collections.Generic.List<CreaseGroundingEvidence>
                    {
                        new CreaseGroundingEvidence
                        {
                            deliveryId = "match_01|I1|D1", batterId = "batter_02",
                            end = BattingEnd.Striker, timestamp = 1.9, groundedBehindCrease = false
                        }
                    });

                Assert.AreEqual(1, snapshot.runs);
                Assert.AreEqual(1, snapshot.wickets);
                Assert.AreEqual(1, coordinator.Score.runs);
                Assert.AreEqual(MatchFlowState.AwaitingBatterChange, coordinator.State);

                int strikerRuns = 0;
                int runOuts = 0;
                foreach (var player in coordinator.Performance.Players)
                {
                    if (player.playerId == "batter_01") strikerRuns = player.runs;
                    if (player.playerId == "keeper_01") runOuts = player.runOuts;
                }
                Assert.AreEqual(1, strikerRuns, "Completed run belongs to the batter who faced the delivery.");
                Assert.AreEqual(1, runOuts);
                Assert.IsTrue(coordinator.SetNextBatter("batter_03", "Replacement"));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}