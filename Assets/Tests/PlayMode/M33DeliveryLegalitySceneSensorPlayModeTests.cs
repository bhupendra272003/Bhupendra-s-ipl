using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using IPLLegends.Presentation;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class M33DeliveryLegalitySceneSensorPlayModeTests
    {
        private static void Set(object target, string field, object value)
        {
            FieldInfo info = target.GetType().GetField(field,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, "Missing serialized field: " + field);
            info.SetValue(target, value);
        }

        [UnityTest]
        public IEnumerator BallPlaneCrossingProducesDeliveryScopedWideAndHeightEvidence()
        {
            GameObject ball = new GameObject("TestBall");
            ball.AddComponent<SphereCollider>();
            ball.AddComponent<Rigidbody>();
            BallGroundContactTracker ground = ball.AddComponent<BallGroundContactTracker>();
            M33DeliveryLegalitySceneSensor sensor = ball.AddComponent<M33DeliveryLegalitySceneSensor>();

            GameObject planeObject = new GameObject("BatterPlane");
            planeObject.transform.position = Vector3.zero;
            planeObject.transform.rotation = Quaternion.identity;
            GameObject waist = new GameObject("Waist");
            waist.transform.position = new Vector3(0f, 1f, 0f);
            GameObject head = new GameObject("Head");
            head.transform.position = new Vector3(0f, 1.8f, 0f);

            ball.transform.position = new Vector3(1.2f, 1.2f, -1f);
            Set(sensor, "ball", ball.transform);
            Set(sensor, "batterPlane", planeObject.transform);
            Set(sensor, "batterWaistReference", waist.transform);
            Set(sensor, "batterHeadReference", head.transform);
            Set(sensor, "groundContact", ground);
            Set(sensor, "wideGuidelineHalfWidth", 0.9f);
            Set(sensor, "normalStrokeReachHalfWidth", 1.1f);

            Assert.IsTrue(sensor.IsConfigured);
            Assert.IsTrue(sensor.BeginDelivery("sensor-test-01"));
            Assert.IsTrue(sensor.ReportFrontFootObservation("sensor-test-01", true, false));
            Assert.IsTrue(sensor.ReportAdditionalRuleEvidence("sensor-test-01", false, false, false, true));

            ball.transform.position = new Vector3(1.2f, 1.2f, 1f);
            yield return new WaitForFixedUpdate();

            M33DeliveryLegalityEvidence evidence;
            Assert.IsTrue(sensor.TryBuildEvidence(out evidence));
            Assert.IsTrue(evidence.evidenceComplete);
            Assert.IsTrue(evidence.crossedWideGuidelineAtBatterPlane);
            Assert.IsFalse(evidence.batterCouldReachBallWithNormalStroke);

            // Recalibrate before a new delivery: a ball beyond the wide guideline can
            // still be within normal stroke reach. Calibration is sampled at plane crossing.
            sensor.EndDelivery("sensor-test-01");
            Assert.IsFalse(sensor.TryBuildEvidence(out evidence));

            ball.transform.position = new Vector3(1.2f, 1.2f, -1f);
            Set(sensor, "normalStrokeReachHalfWidth", 1.3f);
            Assert.IsTrue(sensor.BeginDelivery("sensor-test-01b"));
            Assert.IsTrue(sensor.ReportFrontFootObservation("sensor-test-01b", true, false));
            Assert.IsTrue(sensor.ReportAdditionalRuleEvidence("sensor-test-01b", false, false, false, true));
            ball.transform.position = new Vector3(1.2f, 1.2f, 1f);
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(sensor.TryBuildEvidence(out evidence));
            Assert.IsTrue(evidence.crossedWideGuidelineAtBatterPlane);
            Assert.IsTrue(evidence.batterCouldReachBallWithNormalStroke);
            Assert.IsTrue(evidence.waistHighFullTossConfirmed);
            sensor.EndDelivery("sensor-test-01b");

            Object.Destroy(ball);
            Object.Destroy(planeObject);
            Object.Destroy(waist);
            Object.Destroy(head);
        }

        [Test]
        public void UnconfirmedAdditionalRulesKeepEvidenceIncomplete()
        {
            GameObject ball = new GameObject("TestBall");
            ball.AddComponent<SphereCollider>();
            ball.AddComponent<Rigidbody>();
            M33DeliveryLegalitySceneSensor sensor = ball.AddComponent<M33DeliveryLegalitySceneSensor>();
            GameObject plane = new GameObject("Plane");
            GameObject waist = new GameObject("Waist");
            GameObject head = new GameObject("Head");
            BallGroundContactTracker ground = ball.AddComponent<BallGroundContactTracker>();
            Set(sensor, "ball", ball.transform);
            Set(sensor, "batterPlane", plane.transform);
            Set(sensor, "batterWaistReference", waist.transform);
            Set(sensor, "batterHeadReference", head.transform);
            Set(sensor, "groundContact", ground);
            Assert.IsTrue(sensor.BeginDelivery("sensor-test-03"));
            Assert.IsTrue(sensor.ReportFrontFootObservation("sensor-test-03", true, false));
            M33DeliveryLegalityEvidence evidence;
            Assert.IsTrue(sensor.TryBuildEvidence(out evidence));
            Assert.IsFalse(evidence.evidenceComplete);
            Assert.IsFalse(sensor.ReportFrontFootObservation("stale-delivery", true, true));
            Object.DestroyImmediate(ball);
            Object.DestroyImmediate(plane);
            Object.DestroyImmediate(waist);
            Object.DestroyImmediate(head);
        }

        [Test]
        public void AirborneFrontFootCannotProduceAFrontFootVerdict()
        {
            GameObject ball = new GameObject("TestBall");
            ball.AddComponent<SphereCollider>();
            ball.AddComponent<Rigidbody>();
            M33DeliveryLegalitySceneSensor sensor = ball.AddComponent<M33DeliveryLegalitySceneSensor>();
            GameObject plane = new GameObject("Plane");
            GameObject waist = new GameObject("Waist");
            GameObject head = new GameObject("Head");
            BallGroundContactTracker ground = ball.AddComponent<BallGroundContactTracker>();
            Set(sensor, "ball", ball.transform);
            Set(sensor, "batterPlane", plane.transform);
            Set(sensor, "batterWaistReference", waist.transform);
            Set(sensor, "batterHeadReference", head.transform);
            Set(sensor, "groundContact", ground);
            Assert.IsTrue(sensor.BeginDelivery("sensor-test-02"));
            Assert.IsFalse(sensor.ReportFrontFootObservation("sensor-test-02", false, true));
            Assert.IsFalse(sensor.HasFrontFootObservation);
            Object.DestroyImmediate(ball);
            Object.DestroyImmediate(plane);
            Object.DestroyImmediate(waist);
            Object.DestroyImmediate(head);
        }
    }
}
