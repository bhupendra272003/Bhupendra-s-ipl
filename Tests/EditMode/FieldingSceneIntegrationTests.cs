using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using IPLLegends.Presentation;
using IPLLegends.Players;

namespace IPLLegends.Tests
{
    public sealed class FieldingSceneIntegrationTests
    {
        [Test]
        public void BuildsElevenConfiguredFielderRigsFromStadiumAnchors()
        {
            GameObject root = new GameObject("FieldingIntegrationTest");
            GameObject ballObject = new GameObject("MatchBall");
            GameObject adapterObject = new GameObject("EvidenceAdapter");
            try
            {
                ballObject.AddComponent<Rigidbody>();
                ballObject.AddComponent<SphereCollider>();
                CricketBallPhysics ball = ballObject.AddComponent<CricketBallPhysics>();
                FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();

                Transform anchors = new GameObject("FielderAnchors").transform;
                anchors.SetParent(root.transform, false);
                for (int i = 1; i <= 11; i++)
                {
                    GameObject anchor = new GameObject("Fielder Anchor " + i);
                    anchor.transform.SetParent(anchors, false);
                    anchor.transform.localPosition = new Vector3(i * 2f, 0f, 0f);
                }

                Transform strikerWicket = new GameObject("StrikerWicket").transform;
                strikerWicket.SetParent(root.transform, false);
                strikerWicket.position = Vector3.zero;
                Transform bowlerWicket = new GameObject("BowlerWicket").transform;
                bowlerWicket.SetParent(root.transform, false);
                bowlerWicket.position = Vector3.forward * 20f;

                FieldingSceneIntegration integration = root.AddComponent<FieldingSceneIntegration>();
                integration.Configure(ball, adapter, anchors, strikerWicket, bowlerWicket);

                Assert.IsTrue(integration.BuildFieldingRigs());
                Assert.AreEqual(11, integration.ActiveFielderCount);
                for (int i = 0; i < integration.ActiveFielders.Length; i++)
                {
                    FielderChaseController chase = integration.ActiveFielders[i];
                    Assert.IsNotNull(chase);
                    Assert.AreEqual("fielder-" + (i + 1).ToString("00"), chase.FielderPlayerId);
                    Assert.IsNotNull(chase.GetComponent<FielderBallControlController>());
                    Assert.IsNotNull(chase.GetComponent<FielderAnimationBridge>());
                    Assert.IsNotNull(chase.transform.Find("Ball Hand Anchor"));
                }
                Assert.AreSame(strikerWicket, integration.SelectNearestWicket(Vector3.zero));
                Assert.AreSame(bowlerWicket, integration.SelectNearestWicket(Vector3.forward * 20f));

                var xi = new List<PlayerRecord>();
                for (int i = 0; i < 11; i++)
                    xi.Add(PlayerRecord.Create("Player " + i, "IN", "India", 25, PlayerRole.Batter));
                xi[6].role = PlayerRole.WicketKeeperBatter;
                xi[6].attributes.accuracy = 91;
                xi[6].attributes.wicketKeeping = 95;
                Assert.AreEqual(11, integration.ConfigurePlayers(xi));
                Assert.AreEqual(xi[6].playerId, integration.ActiveFielders[6].FielderPlayerId);
                FielderBallControlController keeperControl = integration.ActiveFielders[6].GetComponent<FielderBallControlController>();
                Assert.IsTrue(keeperControl.IsWicketkeeper);
                Assert.AreEqual(91f, keeperControl.ThrowAccuracy, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(adapterObject);
                Object.DestroyImmediate(ballObject);
            }
        }

        [Test]
        public void AnimationBridgeSafelyNoOpsWithoutAnimatorOrController()
        {
            GameObject root = new GameObject("AnimationBridgeWithoutAnimator");
            try
            {
                FielderAnimationBridge bridge = root.AddComponent<FielderAnimationBridge>();
                Assert.IsFalse(bridge.HasAnimator);
                bridge.SetMovement(4f, true);
                bridge.SetPossession(true);
                bridge.PlaySprintBurst();
                bridge.PlayDive();
                bridge.PlayCollection();
                bridge.PlayThrow();
                Assert.IsFalse(bridge.HasAnimator);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RejectsBuildWhenRequiredSceneReferencesAreMissing()
        {
            GameObject root = new GameObject("FieldingIntegrationInvalid");
            try
            {
                FieldingSceneIntegration integration = root.AddComponent<FieldingSceneIntegration>();
                Assert.IsFalse(integration.BuildFieldingRigs());
                Assert.AreEqual(0, integration.ActiveFielderCount);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}