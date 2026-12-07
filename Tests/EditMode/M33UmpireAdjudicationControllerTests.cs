using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using IPLLegends.Rules;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class M33UmpireAdjudicationControllerTests
    {
        private GameObject matchObject;
        private GameObject adapterObject;
        private GameObject controllerObject;
        private MatchFlowCoordinator match;
        private FieldingEvidenceSceneAdapter adapter;
        private M33UmpireAdjudicationController controller;

        [SetUp]
        public void SetUp()
        {
            matchObject = new GameObject("M33_UmpireMatch");
            adapterObject = new GameObject("M33_UmpireEvidence");
            controllerObject = new GameObject("M33_UmpireController");
            match = matchObject.AddComponent<MatchFlowCoordinator>();
            adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
            controller = controllerObject.AddComponent<M33UmpireAdjudicationController>();
            SetField(adapter, "matchFlow", match);
            SetField(controller, "matchFlow", match);
            SetField(controller, "evidenceAdapter", adapter);

            MatchFlowStateMachine flow = (MatchFlowStateMachine)GetField(match, "flow");
            Assert.IsTrue(flow.TryStartDelivery());
            adapter.enabled = false;
            adapter.enabled = true;
            Assert.IsTrue(adapter.HasActiveDelivery);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(controllerObject);
            Object.DestroyImmediate(adapterObject);
            Object.DestroyImmediate(matchObject);
        }

        [Test]
        public void ManualRunsCommitThroughTheAuthoritativeMatchFlow()
        {
            SettleBall();
            Assert.IsTrue(controller.SubmitRuns(2), controller.LastMessage);
            Assert.AreEqual(2, match.Score.runs);
            Assert.AreEqual(1, match.Score.legalBalls);
            Assert.AreEqual(MatchFlowState.ReadyForDelivery, match.State);
            Assert.IsFalse(adapter.HasActiveDelivery);
        }

        [Test]
        public void CleanCatchEvidenceOverridesTheSelectedDotBall()
        {
            Assert.IsTrue(adapter.ReportCatchControl("batter_01", "fielder_01", true));
            SettleBall();
            Assert.IsTrue(controller.SubmitRuns(2), controller.LastMessage);
            Assert.AreEqual(0, match.Score.runs, "A clean catch must not be combined with manually selected batter runs.");
            Assert.AreEqual(1, match.Score.wickets);
            Assert.AreEqual(MatchFlowState.AwaitingBatterChange, match.State);
        }

        [Test]
        public void PhysicalBoundaryClassificationOverridesManualRunSelection()
        {
            Assert.IsTrue(adapter.ReportBoundaryCrossing(new BoundaryCrossing(false)));
            SettleBall();
            Assert.IsTrue(controller.SubmitRuns(1), controller.LastMessage);
            Assert.AreEqual(6, match.Score.runs);
            Assert.AreEqual(1, match.Score.legalBalls);
        }

        [Test]
        public void ControllerRejectsSubmissionBeforeBallSettles()
        {
            Assert.IsFalse(controller.SubmitDot());
            Assert.AreEqual(0, match.Score.runs);
            Assert.IsTrue(controller.LastMessage.StartsWith("Not recorded:"));
        }

        [Test]
        public void ControllerRejectsAnUnresolvedRunningAttempt()
        {
            Assert.IsTrue(adapter.ReportRunStarted());
            SettleBall();
            Assert.IsFalse(controller.SubmitDot());
            Assert.AreEqual(0, match.Score.runs);
            Assert.AreEqual(0, match.Score.legalBalls);
            StringAssert.Contains("Resolve or cancel", controller.LastMessage);
        }

        [Test]
        public void ConfirmedRunOutCanTerminateAnActiveRunWithoutAddingManualRuns()
        {
            Assert.IsTrue(adapter.ReportRunStarted());
            Assert.IsTrue(adapter.ReportCreaseGrounding("batter_01", BattingEnd.Striker, false));
            Assert.IsTrue(adapter.ReportWicketActuallyBroken("fielder_01", BattingEnd.Striker, true));
            WicketBreakEvidence wicket = (WicketBreakEvidence)GetField(adapter, "wicketBreak");
            wicket.timestamp += 1.0;

            SettleBall();
            Assert.IsTrue(controller.SubmitRuns(1), controller.LastMessage);
            Assert.AreEqual(0, match.Score.runs, "A run-out decision must not be combined with a manually selected batter run.");
            Assert.AreEqual(1, match.Score.wickets);
            Assert.AreEqual(MatchFlowState.AwaitingBatterChange, match.State);
        }

        [Test]
        public void NonFieldingDismissalControlsOnlyEnableForEligibleSettledDelivery()
        {
            Assert.IsFalse(controller.CanSubmitNonFieldingDismissal,
                "Dismissal controls must stay disabled while the ball is in flight.");

            Assert.IsTrue(adapter.ReportRunStarted());
            SettleBall();
            Assert.IsFalse(controller.CanSubmitNonFieldingDismissal,
                "An unresolved running attempt must disable manual non-fielding dismissals.");
        }

        [Test]
        public void NonFieldingDismissalCannotOverrideCatchEvidence()
        {
            Assert.IsTrue(adapter.ReportCatchControl("batter_01", "fielder_01", true));
            SettleBall();

            Assert.IsFalse(controller.CanSubmitNonFieldingDismissal);
            Assert.IsFalse(controller.SubmitBowled());
            Assert.AreEqual(0, match.Score.wickets,
                "A manual dismissal must not replace or bypass a physical catch decision.");
        }

        private void SettleBall()
        {
            MethodInfo method = typeof(MatchFlowCoordinator).GetMethod(
                "HandleBallSettled", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method);
            method.Invoke(match, new object[] { Vector3.zero });
            Assert.AreEqual(MatchFlowState.AwaitingAdjudication, match.State);
        }

        private static object GetField(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            return field.GetValue(target);
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            field.SetValue(target, value);
        }
    }
}