using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using IPLLegends.Rules;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class CreaseTriggerExitRunOutPlayModeTests
    {
        [UnityTest]
        public IEnumerator LeavingApproachTriggerAfterGroundingReportsUnsafeForRunOutDecision()
        {
            GameObject matchObject = new GameObject("M86_MatchFlow");
            GameObject adapterObject = new GameObject("M86_FieldingEvidenceAdapter");
            GameObject batterObject = new GameObject("M86_Batter");
            GameObject footObject = new GameObject("M86_BatterFoot");
            GameObject groundObject = new GameObject("M86_GroundContactSource");
            GameObject approachObject = new GameObject("M86_CreaseApproachTrigger");
            GameObject safeObject = new GameObject("M86_SafeCreaseZone");

            try
            {
                MatchFlowCoordinator match = matchObject.AddComponent<MatchFlowCoordinator>();
                FieldingEvidenceSceneAdapter adapter =
                    adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
                SetPrivateField(adapter, "matchFlow", match);

                MatchFlowStateMachine flow =
                    (MatchFlowStateMachine)GetPrivateField(match, "flow");
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(adapter.BeginDelivery("m86-runout-delivery", "runner-a", "runner-b"));
                Assert.IsTrue(adapter.ReportRunStarted());

                batterObject.transform.position = new Vector3(0f, 0.5f, 0f);
                Rigidbody body = batterObject.AddComponent<Rigidbody>();
                body.useGravity = false;
                body.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
                batterObject.AddComponent<CapsuleCollider>();

                BatterGroundContactSensor groundContact =
                    batterObject.AddComponent<BatterGroundContactSensor>();
                SetPrivateField(groundContact, "groundLayers", (LayerMask)(1 << 0));

                footObject.transform.SetParent(batterObject.transform, false);
                footObject.transform.localPosition = new Vector3(0f, -0.45f, 0f);
                BoxCollider footCollider = footObject.AddComponent<BoxCollider>();
                footCollider.size = new Vector3(0.2f, 0.2f, 0.2f);

                BatterGroundingIdentity identity =
                    batterObject.AddComponent<BatterGroundingIdentity>();
                SetPrivateField(identity, "batterId", "runner-a");
                SetPrivateField(identity, "groundContact", groundContact);
                SetPrivateField(identity, "groundingParts", new Collider[] { footCollider });

                groundObject.transform.position = new Vector3(-100f, -100f, 0f);
                BoxCollider groundCollider = groundObject.AddComponent<BoxCollider>();
                Assert.IsTrue(groundContact.RegisterGroundContact(groundCollider));
                Assert.IsTrue(identity.IsGrounded);

                approachObject.transform.position = Vector3.zero;
                BoxCollider approach = approachObject.AddComponent<BoxCollider>();
                approach.isTrigger = true;
                approach.size = new Vector3(2f, 2f, 2f);

                safeObject.transform.position = Vector3.zero;
                BoxCollider safeZone = safeObject.AddComponent<BoxCollider>();
                safeZone.isTrigger = true;
                safeZone.size = Vector3.one;

                BatterCreaseGroundingSensor sensor =
                    approachObject.AddComponent<BatterCreaseGroundingSensor>();
                SetPrivateField(sensor, "evidenceAdapter", adapter);
                SetPrivateField(sensor, "safeCreaseZone", safeZone);
                SetPrivateField(sensor, "end", BattingEnd.NonStriker);

                Physics.SyncTransforms();
                Assert.IsTrue(sensor.ReportCurrentGroundingState(identity));
                Assert.AreEqual(1, adapter.GroundingEvidenceCount);
                Assert.IsTrue(GetLastGrounding(adapter).groundedBehindCrease,
                    "Ground contact plus safe-zone overlap should report safe grounding.");

                yield return new WaitForFixedUpdate();

                // Move all batter colliders beyond the approach trigger. OnTriggerExit must
                // recompute the complete batter state, not blindly report unsafe on one part.
                batterObject.transform.position = new Vector3(2f, 0.5f, 0f);
                Physics.SyncTransforms();
                int fixedFrames = 0;
                while (adapter.GroundingEvidenceCount < 2 && fixedFrames++ < 8)
                    yield return new WaitForFixedUpdate();

                Assert.GreaterOrEqual(adapter.GroundingEvidenceCount, 2,
                    "Leaving the approach trigger should publish a grounding transition.");
                CreaseGroundingEvidence latest = GetLastGrounding(adapter);
                Assert.IsFalse(latest.groundedBehindCrease,
                    "After leaving the safe crease, the latest evidence must be unsafe.");
                Assert.AreEqual("runner-a", latest.batterId);
                Assert.AreEqual(BattingEnd.NonStriker, latest.end);

                // Keep the wicket-break timestamp strictly later than the crease report.
                yield return new WaitForFixedUpdate();
                Assert.IsTrue(adapter.ReportWicketActuallyBroken(
                    "fielder-01", BattingEnd.NonStriker, true));
                Assert.IsTrue(adapter.HasRunOutDecision,
                    "The latest unsafe grounding evidence should allow a run-out decision at the attacked end.");
                Assert.IsTrue(body != null);
            }
            finally
            {
                Object.Destroy(matchObject);
                Object.Destroy(adapterObject);
                Object.Destroy(batterObject);
                Object.Destroy(footObject);
                Object.Destroy(groundObject);
                Object.Destroy(approachObject);
                Object.Destroy(safeObject);
            }

            yield return null;
        }

        private static CreaseGroundingEvidence GetLastGrounding(FieldingEvidenceSceneAdapter adapter)
        {
            FieldInfo field = typeof(FieldingEvidenceSceneAdapter).GetField(
                "grounding", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            var evidence = field.GetValue(adapter) as List<CreaseGroundingEvidence>;
            Assert.IsNotNull(evidence);
            Assert.IsNotEmpty(evidence);
            return evidence[evidence.Count - 1];
        }

        private static object GetPrivateField(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Expected private field was not found: " + name);
            return field.GetValue(target);
        }

        private static void SetPrivateField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Expected private field was not found: " + name);
            field.SetValue(target, value);
        }
    }
}
