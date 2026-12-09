using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using IPLLegends.Rules;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class PhysicalMultiRunPlayModeTests
    {
        [UnityTest]
        public IEnumerator RigidbodyBatterMovesAcrossAndBackForTwoCompletedRuns()
        {
            GameObject matchObject = new GameObject("M85_MatchFlow");
            GameObject adapterObject = new GameObject("M85_FieldingEvidenceAdapter");
            GameObject batterObject = new GameObject("M85_BatterProxy");
            GameObject strikerZoneObject = new GameObject("M85_StrikerSafeZone");
            GameObject nonStrikerZoneObject = new GameObject("M85_NonStrikerSafeZone");

            try
            {
                MatchFlowCoordinator match = matchObject.AddComponent<MatchFlowCoordinator>();
                FieldingEvidenceSceneAdapter adapter =
                    adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
                SetPrivateField(adapter, "matchFlow", match);

                MatchFlowStateMachine flow =
                    (MatchFlowStateMachine)GetPrivateField(match, "flow");
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(adapter.BeginDelivery("m85-physical-delivery", "batter-a", "batter-b"));

                strikerZoneObject.transform.position = new Vector3(-5f, 0f, 0f);
                nonStrikerZoneObject.transform.position = new Vector3(5f, 0f, 0f);
                BoxCollider strikerZone = strikerZoneObject.AddComponent<BoxCollider>();
                BoxCollider nonStrikerZone = nonStrikerZoneObject.AddComponent<BoxCollider>();
                strikerZone.isTrigger = true;
                nonStrikerZone.isTrigger = true;

                batterObject.transform.position = strikerZone.bounds.center;
                batterObject.AddComponent<CapsuleCollider>();
                Rigidbody body = batterObject.AddComponent<Rigidbody>();
                BatterRunningMotionController controller =
                    batterObject.AddComponent<BatterRunningMotionController>();
                SetPrivateField(controller, "evidenceAdapter", adapter);
                SetPrivateField(controller, "strikerSafeZone", strikerZone);
                SetPrivateField(controller, "nonStrikerSafeZone", nonStrikerZone);

                Assert.IsTrue(adapter.ReportRunStarted());
                yield return WaitForPosition(body, nonStrikerZone.bounds.center, 0.25f, 300);

                Assert.IsTrue(adapter.ReportCreaseGrounding(
                    "batter-a", BattingEnd.NonStriker, true));
                Assert.IsTrue(adapter.ReportCreaseGrounding(
                    "batter-b", BattingEnd.Striker, true));
                Assert.AreEqual(1, adapter.RunningState.CompletedRuns);
                Assert.AreEqual(RunningAttemptState.Completed, adapter.RunningState.AttemptState);

                // Start immediately after the crossing evidence in the same resumed frame.
                // The motion controller has no intervening non-running FixedUpdate to observe.
                Assert.IsTrue(adapter.ReportRunStarted());
                yield return WaitForPosition(body, strikerZone.bounds.center, 0.25f, 300);

                Assert.IsTrue(adapter.ReportCreaseGrounding(
                    "batter-b", BattingEnd.NonStriker, true));
                Assert.IsTrue(adapter.ReportCreaseGrounding(
                    "batter-a", BattingEnd.Striker, true));
                Assert.AreEqual(2, adapter.RunningState.CompletedRuns);
                Assert.AreEqual(RunningAttemptState.Completed, adapter.RunningState.AttemptState);
                Assert.Greater(adapter.RunningState.AttemptSequence, 1);
                Assert.IsFalse(body.useGravity);
            }
            finally
            {
                Object.Destroy(matchObject);
                Object.Destroy(adapterObject);
                Object.Destroy(batterObject);
                Object.Destroy(strikerZoneObject);
                Object.Destroy(nonStrikerZoneObject);
            }

            yield return null;
        }

        private static IEnumerator WaitForPosition(Rigidbody body, Vector3 target,
            float tolerance, int maxFixedFrames)
        {
            float toleranceSquared = tolerance * tolerance;
            int remaining = maxFixedFrames;
            while (remaining-- > 0 &&
                (body.position - target).sqrMagnitude > toleranceSquared)
                yield return new WaitForFixedUpdate();

            Assert.LessOrEqual((body.position - target).sqrMagnitude, toleranceSquared,
                "The batter Rigidbody did not reach the expected crease within the physics-frame limit.");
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
