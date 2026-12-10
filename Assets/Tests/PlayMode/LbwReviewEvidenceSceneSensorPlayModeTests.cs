using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class LbwReviewEvidenceSceneSensorPlayModeTests
    {
        private GameObject host;
        private GameObject matchObject;
        private GameObject adapterObject;

        [TearDown]
        public void TearDown()
        {
            if (host != null) Object.DestroyImmediate(host);
            if (matchObject != null) Object.DestroyImmediate(matchObject);
            if (adapterObject != null) Object.DestroyImmediate(adapterObject);
        }

        [Test]
        public void RequiresAllSceneReferencesAndKnownActiveDeliveryToBuildEvidence()
        {
            host = new GameObject("LBW sensor test");
            var sensor = host.AddComponent<LbwReviewEvidenceSceneSensor>();
            Assert.IsFalse(sensor.TryBuildEvidence(out _, out string error));
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void RejectsMalformedAndDuplicateContactObservations()
        {
            host = new GameObject("LBW sensor test");
            var sensor = host.AddComponent<LbwReviewEvidenceSceneSensor>();
            Assert.IsFalse(sensor.ReportGroundContact("", Vector3.zero, 1d));
            Assert.IsFalse(sensor.ReportGroundContact("delivery-1",
                new Vector3(float.NaN, 0f, 0f), 1d));
            Assert.IsFalse(sensor.ReportGroundContact("delivery-1", Vector3.zero, double.NaN));
        }

        [Test]
        public void RejectsNonFiniteBatAndPadContactSamples()
        {
            host = new GameObject("LBW sensor test");
            var sensor = host.AddComponent<LbwReviewEvidenceSceneSensor>();
            Assert.IsFalse(sensor.ReportBatContact("delivery-1", double.PositiveInfinity));
            Assert.IsFalse(sensor.ReportPadImpact("delivery-1",
                Vector3.zero, Vector3.zero, 1d));
            Assert.IsFalse(sensor.ReportPadImpact("delivery-1",
                new Vector3(0f, 0f, float.PositiveInfinity), Vector3.forward, 1d));
        }

        [Test]
        public void RejectsInputForAnyDeliveryOtherThanTheActiveAdapter()
        {
            host = new GameObject("LBW sensor test");
            matchObject = new GameObject("Match flow");
            adapterObject = new GameObject("Evidence adapter");
            var adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
            var sensor = host.AddComponent<LbwReviewEvidenceSceneSensor>();
            Assert.IsFalse(sensor.ReportBatContact("delivery-1", 1d));
            Assert.IsFalse(sensor.ReportGroundContact("delivery-1", Vector3.zero, 1d));
            Assert.IsFalse(sensor.ReportPadImpact("delivery-1",
                Vector3.zero, Vector3.forward, 1d));
        }

        [Test]
        public void ProjectsAValidTrajectoryThroughTheWicketPlane()
        {
            host = new GameObject("Wicket plane");
            Assert.IsTrue(LbwReviewPathProjection.TryProject(host.transform,
                new Vector3(0f, 0.5f, -1f), Vector3.forward * 10f,
                0.12f, 0.72f, out bool hits));
            Assert.IsTrue(hits);
        }

        [Test]
        public void ProjectsAValidTrajectoryThatMissesLaterally()
        {
            host = new GameObject("Wicket plane");
            Assert.IsTrue(LbwReviewPathProjection.TryProject(host.transform,
                new Vector3(0.2f, 0.5f, -1f), Vector3.forward * 10f,
                0.12f, 0.72f, out bool hits));
            Assert.IsFalse(hits);
        }

        [Test]
        public void ProjectsAValidTrajectoryThatPassesAboveTheStumps()
        {
            host = new GameObject("Wicket plane");
            Assert.IsTrue(LbwReviewPathProjection.TryProject(host.transform,
                new Vector3(0f, 0.8f, -1f), Vector3.forward * 10f,
                0.12f, 0.72f, out bool hits));
            Assert.IsFalse(hits);
        }

        [Test]
        public void RejectsTrajectoryMovingParallelToTheWicketPlane()
        {
            host = new GameObject("Wicket plane");
            Assert.IsFalse(LbwReviewPathProjection.TryProject(host.transform,
                Vector3.zero, Vector3.right, 0.12f, 0.72f, out _));
        }

        [Test]
        public void RejectsInvalidCalibrationAndBackwardProjection()
        {
            host = new GameObject("Wicket plane");
            Assert.IsFalse(LbwReviewPathProjection.TryProject(host.transform,
                Vector3.zero, Vector3.forward, 0f, 0.72f, out _));
            Assert.IsFalse(LbwReviewPathProjection.TryProject(host.transform,
                new Vector3(0f, 0.5f, 1f), Vector3.forward,
                0.12f, 0.72f, out _));
            Assert.IsFalse(LbwReviewPathProjection.TryProject(null, Vector3.zero,
                Vector3.forward, 0.12f, 0.72f, out _));
        }
    }
}
