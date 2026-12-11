using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class CricketPlayerArticulatedMotionPlayModeTests
    {
        [Test]
        public void DisableRestoresAllJointRotationsToNeutral()
        {
            var player = new GameObject("M130_RuntimePlayer");
            try
            {
                var visual = new GameObject("__PlayerBlockoutVisual");
                visual.transform.SetParent(player.transform, false);
                string[] names = { "Left Upper Arm", "Left Forearm", "Right Upper Arm", "Right Forearm",
                    "Left Thigh", "Left Shin Pad", "Right Thigh", "Right Shin Pad" };
                for (int i = 0; i < names.Length; i++)
                {
                    var part = new GameObject(names[i]).transform;
                    part.SetParent(visual.transform, false);
                    part.localPosition = new Vector3((i % 2 == 0 ? -0.2f : 0.2f), 1f - i * 0.08f, 0f);
                }
                var motion = player.AddComponent<CricketPlayerMotionController>();
                motion.BindVisualRoot(visual.transform);
                var articulated = player.AddComponent<CricketPlayerArticulatedMotionController>();
                articulated.BindVisualRoot(visual.transform);
                Transform shoulder = visual.transform.Find("__ArticulatedJoints/__Joint_LeftUpperArm");
                Quaternion neutral = shoulder.localRotation;
                motion.SetState(CricketPlayerMotionState.BattingPreparation);
                articulated.Tick(0.05f);
                Assert.AreNotEqual(neutral, shoulder.localRotation);
                articulated.enabled = false;
                Assert.AreEqual(neutral, shoulder.localRotation);
            }
            finally { Object.DestroyImmediate(player); }
        }
    }
}