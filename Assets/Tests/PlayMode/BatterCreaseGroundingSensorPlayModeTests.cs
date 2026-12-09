using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using IPLLegends.Rules;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class BatterCreaseGroundingSensorPlayModeTests
    {
        [Test]
        public void SensorReportsUnsafeThenSafeThenUnsafeGroundingTransitions()
        {
            GameObject matchObject = new GameObject("M33_Crease_MatchFlow");
            GameObject adapterObject = new GameObject("M33_Crease_Adapter");
            GameObject batterObject = new GameObject("M33_Crease_Batter");
            GameObject footObject = new GameObject("M33_Crease_Foot");
            GameObject groundObject = new GameObject("M33_Crease_Ground");
            GameObject sensorObject = new GameObject("M33_Crease_ApproachZone");
            GameObject safeObject = new GameObject("M33_Crease_SafeZone");
            try
            {
                MatchFlowCoordinator match = matchObject.AddComponent<MatchFlowCoordinator>();
                FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
                adapter.enabled = false;
                SetPrivateField(adapter, "matchFlow", match);
                adapter.enabled = true;
                MatchFlowStateMachine flow = (MatchFlowStateMachine)GetPrivateField(match, "flow");
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(adapter.BeginDelivery("crease-delivery-01", match.ActiveStrikerId, match.ActiveNonStrikerId));

                BatterGroundContactSensor contact = batterObject.AddComponent<BatterGroundContactSensor>();
                BoxCollider foot = footObject.AddComponent<BoxCollider>();
                BatterGroundingIdentity identity = batterObject.AddComponent<BatterGroundingIdentity>();
                SetPrivateField(identity, "batterId", match.ActiveStrikerId);
                SetPrivateField(identity, "groundContact", contact);
                SetPrivateField(identity, "groundingParts", new Collider[] { foot });

                BoxCollider ground = groundObject.AddComponent<BoxCollider>();
                // The contact sensor requires an explicit ground-layer mask; the test's
                // ground collider is on Unity's Default layer (or its configured layer).
                SetPrivateField(contact, "groundLayers", (LayerMask)(1 << ground.gameObject.layer));
                BoxCollider approach = sensorObject.AddComponent<BoxCollider>();
                approach.isTrigger = true;
                BoxCollider safe = safeObject.AddComponent<BoxCollider>();
                safe.isTrigger = true;
                BatterCreaseGroundingSensor sensor = sensorObject.AddComponent<BatterCreaseGroundingSensor>();
                SetPrivateField(sensor, "evidenceAdapter", adapter);
                SetPrivateField(sensor, "safeCreaseZone", safe);
                SetPrivateField(sensor, "end", BattingEnd.Striker);

                Assert.IsTrue(sensor.ReportCurrentGroundingState(identity));
                Assert.AreEqual(1, adapter.GroundingEvidenceCount);
                Assert.IsFalse(GetLastGrounding(adapter).groundedBehindCrease);

                Assert.IsTrue(contact.RegisterGroundContact(ground));
                Assert.IsTrue(sensor.ReportCurrentGroundingState(identity));
                Assert.AreEqual(2, adapter.GroundingEvidenceCount);
                Assert.IsTrue(GetLastGrounding(adapter).groundedBehindCrease);

                footObject.transform.position = new Vector3(5f, 0f, 0f);
                Physics.SyncTransforms();
                Assert.IsTrue(sensor.ReportCurrentGroundingState(identity));
                Assert.AreEqual(3, adapter.GroundingEvidenceCount);
                Assert.IsFalse(GetLastGrounding(adapter).groundedBehindCrease);

                Assert.IsTrue(sensor.ReportCurrentGroundingState(identity));
                Assert.AreEqual(3, adapter.GroundingEvidenceCount, "Unchanged physics frames must not duplicate evidence.");
            }
            finally
            {
                Object.DestroyImmediate(safeObject);
                Object.DestroyImmediate(sensorObject);
                Object.DestroyImmediate(groundObject);
                Object.DestroyImmediate(footObject);
                Object.DestroyImmediate(batterObject);
                Object.DestroyImmediate(adapterObject);
                Object.DestroyImmediate(matchObject);
            }
        }

        [Test]
        public void GroundContactRequiresConfiguredGroundLayerAndTracksMultipleContacts()
        {
            GameObject batter = new GameObject("M33_GroundContact_Batter");
            GameObject groundA = new GameObject("M33_GroundContact_A");
            GameObject groundB = new GameObject("M33_GroundContact_B");
            GameObject nonGround = new GameObject("M33_GroundContact_NonGround");
            try
            {
                BatterGroundContactSensor sensor = batter.AddComponent<BatterGroundContactSensor>();
                SetPrivateField(sensor, "groundLayers", (LayerMask)(1 << 0));
                BoxCollider a = groundA.AddComponent<BoxCollider>();
                BoxCollider b = groundB.AddComponent<BoxCollider>();
                BoxCollider wall = nonGround.AddComponent<BoxCollider>();
                nonGround.layer = 2;

                Assert.IsTrue(sensor.RegisterGroundContact(a));
                Assert.IsTrue(sensor.RegisterGroundContact(b));
                Assert.IsTrue(sensor.IsGrounded);
                Assert.IsFalse(sensor.RegisterGroundContact(wall));
                Assert.IsTrue(sensor.UnregisterGroundContact(a));
                Assert.IsTrue(sensor.IsGrounded, "One remaining grounded part must preserve grounded state.");
                Assert.IsTrue(sensor.UnregisterGroundContact(b));
                Assert.IsFalse(sensor.IsGrounded);
            }
            finally
            {
                Object.DestroyImmediate(nonGround);
                Object.DestroyImmediate(groundB);
                Object.DestroyImmediate(groundA);
                Object.DestroyImmediate(batter);
            }
        }

        [Test]
        public void CreaseSensorRejectsMissingAdapterAndIdentity()
        {
            GameObject sensorObject = new GameObject("M33_Crease_NoAdapter");
            GameObject batterObject = new GameObject("M33_Crease_NoAdapter_Batter");
            try
            {
                BoxCollider trigger = sensorObject.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                BatterCreaseGroundingSensor sensor = sensorObject.AddComponent<BatterCreaseGroundingSensor>();
                Assert.IsFalse(sensor.ReportCurrentGroundingState(null));
                BatterGroundingIdentity identity = batterObject.AddComponent<BatterGroundingIdentity>();
                Assert.IsFalse(sensor.ReportCurrentGroundingState(identity));
            }
            finally
            {
                Object.DestroyImmediate(batterObject);
                Object.DestroyImmediate(sensorObject);
            }
        }

        private static CreaseGroundingEvidence GetLastGrounding(FieldingEvidenceSceneAdapter adapter)
        {
            var field = typeof(FieldingEvidenceSceneAdapter).GetField("grounding", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            var list = (System.Collections.Generic.List<CreaseGroundingEvidence>)field.GetValue(adapter);
            return list[list.Count - 1];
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
