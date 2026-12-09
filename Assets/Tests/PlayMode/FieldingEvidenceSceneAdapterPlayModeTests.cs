using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using IPLLegends.Rules;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class FieldingEvidenceSceneAdapterPlayModeTests
    {
        [Test]
        public void AdapterRejectsDeliveryStartOutsideBallInFlight()
        {
            GameObject matchObject = new GameObject("M33_MatchFlow");
            GameObject adapterObject = new GameObject("M33_FieldingEvidenceAdapter");
            try
            {
                MatchFlowCoordinator match = matchObject.AddComponent<MatchFlowCoordinator>();
                FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
                SetPrivateField(adapter, "matchFlow", match);

                Assert.IsFalse(adapter.BeginDelivery("delivery-1", "batter_01", "batter_02"));
                Assert.IsFalse(adapter.HasActiveDelivery);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(adapterObject);
                UnityEngine.Object.DestroyImmediate(matchObject);
            }
        }

        [Test]
        public void AdapterSubmitsOnlyAfterBallSettlesAndClearsAcceptedEvidence()
        {
            GameObject matchObject = new GameObject("M33_MatchFlow");
            GameObject adapterObject = new GameObject("M33_FieldingEvidenceAdapter");
            try
            {
                MatchFlowCoordinator match = matchObject.AddComponent<MatchFlowCoordinator>();
                FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
                SetPrivateField(adapter, "matchFlow", match);

                MatchFlowStateMachine flow = (MatchFlowStateMachine)GetPrivateField(match, "flow");
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(adapter.BeginDelivery("delivery-accepted", "batter_01", "batter_02"));
                Assert.IsTrue(adapter.ReportRunStarted());
                Assert.IsTrue(adapter.ReportCreaseGrounding("batter_01", BattingEnd.NonStriker, true));
                Assert.IsTrue(adapter.ReportCreaseGrounding("batter_02", BattingEnd.Striker, true));
                Assert.AreEqual(1, adapter.RunningState.CompletedRuns);

                var input = new DeliveryAdjudicationInput
                {
                    strikerId = "batter_01",
                    bowlerId = "bowler_01",
                    call = DeliveryCall.Fair
                };
                Assert.Throws<InvalidOperationException>(() => adapter.SubmitAfterBallSettled(input));

                MethodInfo settled = typeof(MatchFlowCoordinator).GetMethod(
                    "HandleBallSettled", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(settled);
                settled.Invoke(match, new object[] { Vector3.zero });

                InningsSnapshot snapshot = adapter.SubmitAfterBallSettled(input);
                Assert.AreEqual(1, snapshot.legalBalls);
                Assert.AreEqual(1, snapshot.runs);
                Assert.IsFalse(adapter.HasActiveDelivery);
                Assert.AreEqual(0, adapter.GroundingEvidenceCount);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(adapterObject);
                UnityEngine.Object.DestroyImmediate(matchObject);
            }
        }

        [Test]
        public void WicketBreakRequiresConfirmedPhysicalBreakAndFielderIdentity()
        {
            GameObject matchObject = new GameObject("M33_MatchFlow");
            GameObject adapterObject = new GameObject("M33_FieldingEvidenceAdapter");
            try
            {
                MatchFlowCoordinator match = matchObject.AddComponent<MatchFlowCoordinator>();
                FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
                SetPrivateField(adapter, "matchFlow", match);
                MatchFlowStateMachine flow = (MatchFlowStateMachine)GetPrivateField(match, "flow");
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(adapter.BeginDelivery("delivery-wicket", "batter_01", "batter_02"));

                Assert.IsFalse(adapter.ReportWicketActuallyBroken("fielder-1", BattingEnd.Striker, false));
                Assert.IsFalse(adapter.ReportWicketActuallyBroken("", BattingEnd.Striker, true));
                Assert.IsTrue(adapter.ReportWicketActuallyBroken("fielder-1", BattingEnd.Striker, true));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(adapterObject);
                UnityEngine.Object.DestroyImmediate(matchObject);
            }
        }

        [Test]
        public void FielderCollectionAndThrowRequireConfirmedSceneSignals()
        {
            GameObject matchObject = new GameObject("M33_MatchFlow");
            GameObject adapterObject = new GameObject("M33_FieldingEvidenceAdapter");
            try
            {
                MatchFlowCoordinator match = matchObject.AddComponent<MatchFlowCoordinator>();
                FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
                SetPrivateField(adapter, "matchFlow", match);
                MatchFlowStateMachine flow = (MatchFlowStateMachine)GetPrivateField(match, "flow");
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(adapter.BeginDelivery("delivery-fielding-actions", "batter_01", "batter_02"));
                var actions = new System.Collections.Generic.List<FielderSceneActionEvidence>();
                adapter.FielderActionReported += actions.Add;

                Assert.IsFalse(adapter.ReportFielderCollection("fielder-1", Vector3.zero, false));
                Assert.IsTrue(adapter.ReportFielderCollection("fielder-1", Vector3.one, true));
                Assert.IsFalse(adapter.ReportFielderThrow("fielder-1", Vector3.one, false));
                Assert.IsTrue(adapter.ReportFielderThrow("fielder-1", Vector3.forward, true));
                Assert.AreEqual(2, actions.Count);
                Assert.AreEqual(2, adapter.FielderActionCount);
                Assert.AreEqual(FielderSceneActionKind.Collection, actions[0].action);
                Assert.AreEqual(FielderSceneActionKind.Throw, actions[1].action);
                Assert.AreEqual("delivery-fielding-actions", actions[1].deliveryId);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(adapterObject);
                UnityEngine.Object.DestroyImmediate(matchObject);
            }
        }
        [Test]
        public void BoundarySensorEvidencePreservesFourOrSixClassification()
        {
            GameObject matchObject = new GameObject("M33_MatchFlow");
            GameObject adapterObject = new GameObject("M33_FieldingEvidenceAdapter");
            try
            {
                MatchFlowCoordinator match = matchObject.AddComponent<MatchFlowCoordinator>();
                FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
                SetPrivateField(adapter, "matchFlow", match);
                MatchFlowStateMachine flow = (MatchFlowStateMachine)GetPrivateField(match, "flow");
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(adapter.BeginDelivery("delivery-boundary", "batter_01", "batter_02"));
                Assert.IsTrue(adapter.ReportBoundaryCrossing(new BoundaryCrossing(true)));
                Assert.AreEqual(BoundaryResult.Four, adapter.SceneBoundaryResult.Value);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(adapterObject);
                UnityEngine.Object.DestroyImmediate(matchObject);
            }
        }
        [Test]
        public void AdapterCanBeginCurrentDeliveryFromActiveMatchFlowState()
        {
            GameObject matchObject = new GameObject("M33_MatchFlow");
            GameObject adapterObject = new GameObject("M33_FieldingEvidenceAdapter");
            try
            {
                MatchFlowCoordinator match = matchObject.AddComponent<MatchFlowCoordinator>();
                FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
                SetPrivateField(adapter, "matchFlow", match);
                MatchFlowStateMachine flow = (MatchFlowStateMachine)GetPrivateField(match, "flow");
                Assert.IsTrue(flow.TryStartDelivery());
                // This unit test advances the state machine directly, bypassing the
                // coordinator's public launch path that normally assigns this identity.
                SetPrivateField(match, "activeDeliveryId", "delivery-auto-start");
                adapter.enabled = false;
                adapter.enabled = true;
                Assert.IsTrue(adapter.HasActiveDelivery);
                Assert.IsNotEmpty(adapter.ActiveDeliveryId);
                Assert.AreEqual("batter_01", adapter.RunningState.StrikerAtDeliveryStart);
                Assert.AreEqual("batter_02", adapter.RunningState.NonStrikerAtDeliveryStart);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(adapterObject);
                UnityEngine.Object.DestroyImmediate(matchObject);
            }
        }
        [Test]
        public void UnsafeCreaseEvidenceDoesNotCountAsACompletedRun()
        {
            GameObject matchObject = new GameObject("M33_MatchFlow");
            GameObject adapterObject = new GameObject("M33_FieldingEvidenceAdapter");
            try
            {
                MatchFlowCoordinator match = matchObject.AddComponent<MatchFlowCoordinator>();
                FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
                SetPrivateField(adapter, "matchFlow", match);
                MatchFlowStateMachine flow = (MatchFlowStateMachine)GetPrivateField(match, "flow");
                Assert.IsTrue(flow.TryStartDelivery());
                // Keep coordinator identity in sync with the state-machine-only test setup.
                SetPrivateField(match, "activeDeliveryId", "delivery-unsafe-crease");
                adapter.enabled = false;
                adapter.enabled = true;
                Assert.IsTrue(adapter.ReportRunStarted());

                Assert.IsTrue(adapter.ReportCreaseGrounding("batter_01", BattingEnd.NonStriker, false));
                Assert.IsTrue(adapter.ReportCreaseGrounding("batter_02", BattingEnd.Striker, true));
                Assert.AreEqual(0, adapter.RunningState.CompletedRuns,
                    "A short-of-crease transition is evidence for a possible run-out, not a completed run.");

                Assert.IsTrue(adapter.ReportCreaseGrounding("batter_01", BattingEnd.NonStriker, true));
                Assert.AreEqual(1, adapter.RunningState.CompletedRuns);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(adapterObject);
                UnityEngine.Object.DestroyImmediate(matchObject);
            }
        }

        private static object GetPrivateField(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Expected private field was not found: " + name);
            return field.GetValue(target);
        }

        private static void SetPrivateField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Expected private field was not found: " + name);
            field.SetValue(target, value);
        }
    }
}
