using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class M33FieldingRestrictionSceneSensorTests
    {
        private static void Set(object target, string field, object value)
        {
            FieldInfo info = target.GetType().GetField(field,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, "Missing serialized field: " + field);
            info.SetValue(target, value);
        }

        [Test]
        public void CountsOnlyFieldersOutsideTheCalibratedCircle()
        {
            GameObject host = new GameObject("FieldingRestrictionSensor");
            GameObject center = new GameObject("CircleCenter");
            GameObject inside = new GameObject("InsideFielder");
            GameObject onLine = new GameObject("BoundaryFielder");
            GameObject outside = new GameObject("OutsideFielder");
            try
            {
                M33FieldingRestrictionSceneSensor sensor =
                    host.AddComponent<M33FieldingRestrictionSceneSensor>();
                center.transform.position = new Vector3(3f, 0f, -2f);
                inside.transform.position = center.transform.position + Vector3.right * 10f;
                onLine.transform.position = center.transform.position + Vector3.forward * 27.43f;
                outside.transform.position = center.transform.position + Vector3.right * 30f;
                Set(sensor, "circleCenter", center.transform);
                Set(sensor, "innerCircleRadius", 27.43f);
                Set(sensor, "requiredFielderCount", 3);
                Set(sensor, "fielderPositions", new[]
                {
                    inside.transform, onLine.transform, outside.transform
                });

                int outsideCount;
                Assert.IsTrue(sensor.TryCountFieldersOutsideCircle(out outsideCount));
                Assert.AreEqual(1, outsideCount,
                    "A fielder exactly on the circle line is treated as inside.");
            }
            finally
            {
                Object.DestroyImmediate(outside);
                Object.DestroyImmediate(onLine);
                Object.DestroyImmediate(inside);
                Object.DestroyImmediate(center);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void MissingOrDuplicateFielderTransformsKeepTheSampleIncomplete()
        {
            GameObject host = new GameObject("FieldingRestrictionSensor");
            GameObject center = new GameObject("CircleCenter");
            GameObject fielder = new GameObject("Fielder");
            try
            {
                M33FieldingRestrictionSceneSensor sensor =
                    host.AddComponent<M33FieldingRestrictionSceneSensor>();
                Set(sensor, "circleCenter", center.transform);
                Set(sensor, "requiredFielderCount", 2);
                Set(sensor, "fielderPositions", new[] { fielder.transform });
                int outsideCount;
                Assert.IsFalse(sensor.TryCountFieldersOutsideCircle(out outsideCount));

                Set(sensor, "fielderPositions", new[] { fielder.transform, fielder.transform });
                Assert.IsFalse(sensor.TryCountFieldersOutsideCircle(out outsideCount),
                    "The same transform cannot represent two different fielders.");

                Set(sensor, "fielderPositions", new Transform[] { fielder.transform, null });
                Assert.IsFalse(sensor.TryCountFieldersOutsideCircle(out outsideCount));
            }
            finally
            {
                Object.DestroyImmediate(fielder);
                Object.DestroyImmediate(center);
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void ObservationRelayRejectsStaleDeliveryIdentity()
        {
            GameObject host = new GameObject("RuleObservationRelay");
            try
            {
                FieldingEvidenceSceneAdapter adapter = host.AddComponent<FieldingEvidenceSceneAdapter>();
                M33CompetitionRuleObservationRelay relay =
                    host.AddComponent<M33CompetitionRuleObservationRelay>();
                Set(relay, "evidenceAdapter", adapter);
                Assert.IsFalse(relay.ReportFieldingRestriction("stale-delivery", false));
                Assert.IsFalse(relay.LastReportAccepted);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void CircleMeasurementUsesItsConfiguredPlane()
        {
            GameObject host = new GameObject("FieldingRestrictionSensor");
            GameObject center = new GameObject("CircleCenter");
            GameObject fielder = new GameObject("Fielder");
            try
            {
                M33FieldingRestrictionSceneSensor sensor =
                    host.AddComponent<M33FieldingRestrictionSceneSensor>();
                center.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                fielder.transform.position = center.transform.position + center.transform.up * 100f;
                Set(sensor, "circleCenter", center.transform);
                Set(sensor, "requiredFielderCount", 1);
                Set(sensor, "fielderPositions", new[] { fielder.transform });

                int outsideCount;
                Assert.IsTrue(sensor.TryCountFieldersOutsideCircle(out outsideCount));
                Assert.AreEqual(0, outsideCount,
                    "Vertical offset from the circle plane must not count as radial distance.");
            }
            finally
            {
                Object.DestroyImmediate(fielder);
                Object.DestroyImmediate(center);
                Object.DestroyImmediate(host);
            }
        }
    }
}
