using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class CricketPlayerArticulatedMotionControllerTests
    {
        private static Transform AddSegment(Transform root, string name, Vector3 position, Vector3 direction)
        {
            var segment = new GameObject(name).transform;
            segment.SetParent(root, false);
            segment.localPosition = position;
            segment.localRotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
            segment.localScale = new Vector3(0.12f, direction.magnitude * 0.5f, 0.12f);
            return segment;
        }

        [Test]
        public void BuildsEightJointPivotsAndAnimatesLimbsFromExistingMotionState()
        {
            var player = new GameObject("M130_Player");
            try
            {
                var visual = new GameObject("__PlayerBlockoutVisual");
                visual.transform.SetParent(player.transform, false);
                AddSegment(visual.transform, "Left Upper Arm", new Vector3(-0.325f, 1.275f, 0.01f), new Vector3(-0.19f, -0.31f, 0.02f));
                AddSegment(visual.transform, "Left Forearm", new Vector3(-0.39f, 1f, 0.07f), new Vector3(0.06f, -0.24f, 0.1f));
                AddSegment(visual.transform, "Right Upper Arm", new Vector3(0.325f, 1.275f, 0.01f), new Vector3(0.19f, -0.31f, 0.02f));
                AddSegment(visual.transform, "Right Forearm", new Vector3(0.39f, 1f, 0.07f), new Vector3(-0.06f, -0.24f, 0.1f));
                AddSegment(visual.transform, "Left Thigh", new Vector3(-0.14f, 0.675f, 0f), new Vector3(-0.04f, -0.41f, 0f));
                AddSegment(visual.transform, "Left Shin Pad", new Vector3(-0.16f, 0.295f, 0.02f), new Vector3(0f, -0.35f, 0.04f));
                AddSegment(visual.transform, "Right Thigh", new Vector3(0.14f, 0.675f, 0f), new Vector3(0.04f, -0.41f, 0f));
                AddSegment(visual.transform, "Right Shin Pad", new Vector3(0.16f, 0.295f, 0.02f), new Vector3(0f, -0.35f, 0.04f));

                var leftGlove = new GameObject("Left Glove").transform;
                leftGlove.SetParent(visual.transform, false);
                leftGlove.localPosition = new Vector3(-0.36f, 0.86f, 0.13f);
                var rightGlove = new GameObject("Right Glove").transform;
                rightGlove.SetParent(visual.transform, false);
                rightGlove.localPosition = new Vector3(0.36f, 0.86f, 0.13f);
                var leftShoe = new GameObject("Left Shoe").transform;
                leftShoe.SetParent(visual.transform, false);
                leftShoe.localPosition = new Vector3(-0.16f, 0.055f, 0.11f);
                var rightShoe = new GameObject("Right Shoe").transform;
                rightShoe.SetParent(visual.transform, false);
                rightShoe.localPosition = new Vector3(0.16f, 0.055f, 0.11f);

                var motion = player.AddComponent<CricketPlayerMotionController>();
                motion.BindVisualRoot(visual.transform);
                var articulated = player.AddComponent<CricketPlayerArticulatedMotionController>();
                articulated.BindVisualRoot(visual.transform);
                Assert.IsTrue(articulated.IsConfigured);
                Assert.AreEqual("__Joint_LeftForearm", leftGlove.parent.name);
                Assert.AreEqual("__Joint_RightForearm", rightGlove.parent.name);
                Assert.AreEqual("__Joint_LeftShinPad", leftShoe.parent.name);
                Assert.AreEqual("__Joint_RightShinPad", rightShoe.parent.name);

                Transform shoulder = visual.transform.Find("__ArticulatedJoints/__Joint_LeftUpperArm");
                Assert.IsNotNull(shoulder);
                Quaternion neutral = shoulder.localRotation;
                motion.SetState(CricketPlayerMotionState.Run);
                articulated.Tick(0.05f);
                Assert.AreNotEqual(neutral, shoulder.localRotation);

                articulated.ResetPose();
                Assert.AreEqual(neutral, shoulder.localRotation);
            }
            finally { Object.DestroyImmediate(player); }
        }

        [Test]
        public void MissingLimbPartsFailClosedWithoutThrowing()
        {
            var player = new GameObject("M130_IncompletePlayer");
            try
            {
                var visual = new GameObject("__PlayerBlockoutVisual");
                visual.transform.SetParent(player.transform, false);
                var motion = player.AddComponent<CricketPlayerMotionController>();
                motion.BindVisualRoot(visual.transform);
                var articulated = player.AddComponent<CricketPlayerArticulatedMotionController>();
                Assert.DoesNotThrow(() => articulated.BindVisualRoot(visual.transform));
                Assert.IsFalse(articulated.IsConfigured);
            }
            finally { Object.DestroyImmediate(player); }
        }

        [Test]
        public void RestartingSameOneShotAdvancesMotionRevision()
        {
            var player = new GameObject("M130_RestartRevision");
            try
            {
                var motion = player.AddComponent<CricketPlayerMotionController>();
                motion.RestartState(CricketPlayerMotionState.BattingSwing);
                int firstRevision = motion.StateRevision;
                motion.RestartState(CricketPlayerMotionState.BattingSwing);
                Assert.Greater(motion.StateRevision, firstRevision);
            }
            finally { Object.DestroyImmediate(player); }
        }
    }
}