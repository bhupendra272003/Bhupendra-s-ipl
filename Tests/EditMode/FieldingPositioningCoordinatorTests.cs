using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FieldingPositioningCoordinatorTests
    {
        [Test]
        public void KeepsWicketkeeperBehindStrikerAndEngagesOnlyForNearbyLanding()
        {
            GameObject ballObject = new GameObject("TestBall");
            GameObject keeperObject = new GameObject("Keeper");
            GameObject fielderObject = new GameObject("Fielder");
            GameObject coordinatorObject = new GameObject("Coordinator");
            try
            {
                Rigidbody ball = ballObject.AddComponent<Rigidbody>();
                ball.useGravity = false;
                ball.position = new Vector3(0f, 3f, 0f);
                ball.velocity = new Vector3(0f, -1f, 0f);
                var keeper = keeperObject.AddComponent<FielderChaseController>();
                var fielder = fielderObject.AddComponent<FielderChaseController>();
                var coordinator = coordinatorObject.AddComponent<FieldingPositioningCoordinator>();
                coordinator.Configure(ball, new[] { keeper, fielder }, 0f);
                coordinator.ConfigureWicketkeeper(keeper, new Vector3(0f, 0f, -2f), 5f);
                coordinator.SendMessage("FixedUpdate");
                Assert.IsTrue(coordinator.HasPredictedIntercept);
                Assert.IsTrue(keeper.HasPositionTarget);
                Assert.IsTrue(coordinator.WicketkeeperEngaged);
                Assert.AreEqual(1, coordinator.PrimaryFielderIndex);
            }
            finally
            {
                Object.DestroyImmediate(coordinatorObject);
                Object.DestroyImmediate(fielderObject);
                Object.DestroyImmediate(keeperObject);
                Object.DestroyImmediate(ballObject);
            }
        }

        [Test]
        public void AssignsNearestFielderAsPrimaryInterceptor()
        {
            GameObject ballObject = new GameObject("TestBall");
            GameObject firstObject = new GameObject("NearFielder");
            GameObject secondObject = new GameObject("FarFielder");
            GameObject coordinatorObject = new GameObject("PositioningCoordinator");
            try
            {
                Rigidbody ball = ballObject.AddComponent<Rigidbody>();
                ball.useGravity = false;
                ball.position = new Vector3(0f, 10f, 0f);
                ball.velocity = new Vector3(0f, -1f, 0f);
                FielderChaseController first = firstObject.AddComponent<FielderChaseController>();
                FielderChaseController second = secondObject.AddComponent<FielderChaseController>();
                firstObject.transform.position = new Vector3(0f, 0f, 0f);
                secondObject.transform.position = new Vector3(20f, 0f, 0f);
                FieldingPositioningCoordinator coordinator =
                    coordinatorObject.AddComponent<FieldingPositioningCoordinator>();

                coordinator.Configure(ball, new[] { first, second }, 0f);
                coordinator.SendMessage("FixedUpdate");

                Assert.IsTrue(coordinator.HasPredictedIntercept);
                Assert.AreEqual(0, coordinator.PrimaryFielderIndex);
                Assert.IsTrue(first.enabled);
                Assert.IsTrue(second.enabled);
            }
            finally
            {
                Object.DestroyImmediate(coordinatorObject);
                Object.DestroyImmediate(secondObject);
                Object.DestroyImmediate(firstObject);
                Object.DestroyImmediate(ballObject);
            }
        }
    }
}