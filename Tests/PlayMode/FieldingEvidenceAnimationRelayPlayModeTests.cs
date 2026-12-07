using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using IPLLegends.Rules;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class FieldingEvidenceAnimationRelayPlayModeTests
    {
        [Test]
        public void AnimationEventsForwardConfirmedEvidenceToActiveDeliveryAdapter()
        {
            GameObject matchObject = new GameObject("M33_Relay_MatchFlow");
            GameObject adapterObject = new GameObject("M33_Relay_Adapter");
            GameObject relayObject = new GameObject("M33_Animation_Relay");
            GameObject ballObject = new GameObject("M33_Relay_Ball");
            try
            {
                MatchFlowCoordinator match = matchObject.AddComponent<MatchFlowCoordinator>();
                FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
                adapter.enabled = false;
                SetPrivateField(adapter, "matchFlow", match);
                adapter.enabled = true;

                FieldingEvidenceAnimationRelay relay = relayObject.AddComponent<FieldingEvidenceAnimationRelay>();
                SetPrivateField(relay, "evidenceAdapter", adapter);
                SetPrivateField(relay, "ballTransform", ballObject.transform);
                SetPrivateField(relay, "fielderId", "fielder-7");
                SetPrivateField(relay, "batterId", "batter_01");
                SetPrivateField(relay, "attackedEnd", BattingEnd.Striker);
                SetPrivateField(relay, "creaseEnd", BattingEnd.Striker);

                MatchFlowStateMachine flow = (MatchFlowStateMachine)GetPrivateField(match, "flow");
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(adapter.BeginDelivery("relay-delivery-01", match.ActiveStrikerId, match.ActiveNonStrikerId));
                Assert.IsTrue(adapter.HasActiveDelivery);

                Assert.IsFalse(relay.LastRelayAccepted);
                relay.AnimationEvent_StartRun();
                Assert.IsTrue(relay.LastRelayAccepted);

                ballObject.transform.position = new Vector3(2f, 0f, 3f);
                relay.AnimationEvent_ConfirmCollection();
                Assert.IsTrue(relay.LastRelayAccepted);
                relay.AnimationEvent_ReleaseThrow();
                Assert.IsTrue(relay.LastRelayAccepted);
                Assert.AreEqual(2, adapter.FielderActionCount);

                relay.AnimationEvent_SecureCatch();
                Assert.IsTrue(relay.LastRelayAccepted);
                Assert.IsNotNull(GetPrivateField(adapter, "catchEvidence"));

                relay.AnimationEvent_ConfirmWicketBreak(false);
                Assert.IsFalse(relay.LastRelayAccepted);
                relay.AnimationEvent_ConfirmWicketBreak(true);
                Assert.IsTrue(relay.LastRelayAccepted);
                Assert.IsNotNull(GetPrivateField(adapter, "wicketBreak"));

                relay.AnimationEvent_ReportCreaseGrounding(false);
                Assert.IsTrue(relay.LastRelayAccepted);
                Assert.AreEqual(1, adapter.GroundingEvidenceCount);
            }
            finally
            {
                Object.DestroyImmediate(ballObject);
                Object.DestroyImmediate(relayObject);
                Object.DestroyImmediate(adapterObject);
                Object.DestroyImmediate(matchObject);
            }
        }

        [Test]
        public void AnimationRelayRejectsMissingAdapterOrBallReference()
        {
            GameObject relayObject = new GameObject("M33_Relay_Invalid");
            try
            {
                FieldingEvidenceAnimationRelay relay = relayObject.AddComponent<FieldingEvidenceAnimationRelay>();
                relay.AnimationEvent_ConfirmCollection();
                Assert.IsFalse(relay.LastRelayAccepted);
                relay.AnimationEvent_ReleaseThrow();
                Assert.IsFalse(relay.LastRelayAccepted);
                relay.AnimationEvent_SecureCatch();
                Assert.IsFalse(relay.LastRelayAccepted);
                relay.AnimationEvent_ConfirmWicketBreak(true);
                Assert.IsFalse(relay.LastRelayAccepted);
                relay.AnimationEvent_ReportCreaseGrounding(true);
                Assert.IsFalse(relay.LastRelayAccepted);
            }
            finally
            {
                Object.DestroyImmediate(relayObject);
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
