using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using IPLLegends.Rules;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class WicketBreakStateSensorPlayModeTests
    {
        [Test]
        public void BailDisplacementCreatesDeliveryScopedWicketBreakEvidence()
        {
            GameObject matchObject = new GameObject("M33_Wicket_MatchFlow");
            GameObject adapterObject = new GameObject("M33_Wicket_Adapter");
            GameObject sensorObject = new GameObject("M33_Wicket_Sensor");
            GameObject bailObject = new GameObject("M33_Wicket_Bail");
            try
            {
                WicketBreakStateSensor sensor = sensorObject.AddComponent<WicketBreakStateSensor>();
                sensor.enabled = false;
                SetPrivateField(sensor, "bailA", bailObject.transform);
                SetPrivateField(sensor, "attackedEnd", BattingEnd.NonStriker);
                sensor.enabled = true;
                sensor.ResetForNextDelivery();

                MatchFlowCoordinator match = matchObject.AddComponent<MatchFlowCoordinator>();
                FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
                adapter.enabled = false;
                SetPrivateField(adapter, "matchFlow", match);
                SetPrivateField(adapter, "wicketBreakSensors", new[] { sensor });
                adapter.enabled = true;

                MatchFlowStateMachine flow = (MatchFlowStateMachine)GetPrivateField(match, "flow");
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(adapter.BeginDelivery("physical-wicket-break-01", match.ActiveStrikerId, match.ActiveNonStrikerId));
                Assert.IsTrue(adapter.ReportFielderCollection("keeper-1", Vector3.zero, true));

                bailObject.transform.position += Vector3.right * 0.2f;
                InvokePrivate(sensor, "FixedUpdate");

                Assert.IsTrue(sensor.HasBroken);
                WicketBreakEvidence evidence = (WicketBreakEvidence)GetPrivateField(adapter, "wicketBreak");
                Assert.IsNotNull(evidence);
                Assert.AreEqual("physical-wicket-break-01", evidence.deliveryId);
                Assert.AreEqual("keeper-1", evidence.fielderId);
                Assert.AreEqual(BattingEnd.NonStriker, evidence.attackedEnd);
                Assert.IsTrue(evidence.wicketActuallyBroken);

                InvokePrivate(sensor, "FixedUpdate");
                Assert.IsTrue(sensor.HasBroken);
            }
            finally
            {
                Object.DestroyImmediate(bailObject);
                Object.DestroyImmediate(sensorObject);
                Object.DestroyImmediate(adapterObject);
                Object.DestroyImmediate(matchObject);
            }
        }

        [Test]
        public void WicketImpactWithoutKnownFielderDoesNotCreateBreakEvidence()
        {
            GameObject sensorObject = new GameObject("M33_Wicket_Sensor_NoFielder");
            GameObject bailObject = new GameObject("M33_Wicket_Bail_NoFielder");
            try
            {
                WicketBreakStateSensor sensor = sensorObject.AddComponent<WicketBreakStateSensor>();
                sensor.enabled = false;
                SetPrivateField(sensor, "bailA", bailObject.transform);
                sensor.enabled = true;
                sensor.ResetForNextDelivery();

                bailObject.transform.position += Vector3.right * 0.2f;
                InvokePrivate(sensor, "FixedUpdate");
                Assert.IsFalse(sensor.HasBroken);
            }
            finally
            {
                Object.DestroyImmediate(bailObject);
                Object.DestroyImmediate(sensorObject);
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

        private static void InvokePrivate(object target, string name)
        {
            MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "Expected private method was not found: " + name);
            method.Invoke(target, null);
        }
    }
}
