using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using IPLLegends.Rules;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class BatterRunningMultiRunPlayModeTests
    {
        [Test]
        public void SameFrameSecondRunRelatchesControllerTowardOppositeCrease()
        {
            GameObject matchObject = new GameObject("M84_MatchFlow");
            GameObject adapterObject = new GameObject("M84_FieldingEvidenceAdapter");
            GameObject batterObject = new GameObject("M84_BatterProxy");
            GameObject strikerZoneObject = new GameObject("M84_StrikerSafeZone");
            GameObject nonStrikerZoneObject = new GameObject("M84_NonStrikerSafeZone");

            try
            {
                MatchFlowCoordinator match = matchObject.AddComponent<MatchFlowCoordinator>();
                FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
                SetPrivateField(adapter, "matchFlow", match);

                MatchFlowStateMachine flow = (MatchFlowStateMachine)GetPrivateField(match, "flow");
                Assert.IsTrue(flow.TryStartDelivery());
                Assert.IsTrue(adapter.BeginDelivery("m84-delivery", "batter-a", "batter-b"));

                strikerZoneObject.transform.position = new Vector3(-5f, 0f, 0f);
                nonStrikerZoneObject.transform.position = new Vector3(5f, 0f, 0f);
                BoxCollider strikerZone = strikerZoneObject.AddComponent<BoxCollider>();
                BoxCollider nonStrikerZone = nonStrikerZoneObject.AddComponent<BoxCollider>();

                batterObject.transform.position = strikerZoneObject.transform.position;
                Rigidbody body = batterObject.AddComponent<Rigidbody>();
                BatterRunningMotionController controller =
                    batterObject.AddComponent<BatterRunningMotionController>();
                SetPrivateField(controller, "evidenceAdapter", adapter);
                SetPrivateField(controller, "strikerSafeZone", strikerZone);
                SetPrivateField(controller, "nonStrikerSafeZone", nonStrikerZone);

                BatterRunningState running = adapter.RunningState;
                Assert.IsTrue(running.StartRun(10.0));
                InvokeFixedUpdate(controller);
                Assert.AreSame(nonStrikerZone, GetPrivateField(controller, "activeTargetZone"),
                    "First run must target the opposite crease.");

                // Simulate both batter proxies arriving at their opposite ends, then start
                // the next run in the same timestamp/frame without an intervening FixedUpdate.
                batterObject.transform.position = nonStrikerZone.bounds.center;
                running.RecordGrounding("batter-a", BattingEnd.NonStriker, 10.1);
                running.RecordGrounding("batter-b", BattingEnd.Striker, 10.1);
                Assert.AreEqual(RunningAttemptState.Completed, running.AttemptState);

                int firstAttempt = running.AttemptSequence;
                Assert.IsTrue(running.BeginNextRun(10.0));
                Assert.AreEqual(10.0, running.AttemptStartedAt);
                Assert.Greater(running.AttemptSequence, firstAttempt);

                InvokeFixedUpdate(controller);
                Assert.AreSame(strikerZone, GetPrivateField(controller, "activeTargetZone"),
                    "Second run must relatch toward the opposite crease even when timestamps are equal.");
                Assert.IsFalse(body.useGravity);
            }
            finally
            {
                Object.DestroyImmediate(nonStrikerZoneObject);
                Object.DestroyImmediate(strikerZoneObject);
                Object.DestroyImmediate(batterObject);
                Object.DestroyImmediate(adapterObject);
                Object.DestroyImmediate(matchObject);
            }
        }

        private static void InvokeFixedUpdate(BatterRunningMotionController controller)
        {
            MethodInfo method = typeof(BatterRunningMotionController).GetMethod(
                "FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method);
            method.Invoke(controller, null);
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
