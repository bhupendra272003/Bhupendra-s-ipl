using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class CricketPlayerMotionControllerPlayModeTests
    {
        [Test]
        public void RuntimeMotionCanBeInterruptedAndDisabledWithoutLeavingPoseOffsets()
        {
            var host = new GameObject("M128_RuntimeMotion");
            try
            {
                var rig = host.AddComponent<CricketPlayerBlockoutRig>();
                rig.ConfigureAppearance("MI", CricketPlayerRole.Batter);
                Transform visual = host.transform.Find("__PlayerBlockoutVisual");
                Assert.IsNotNull(visual);
                Vector3 neutralPosition = visual.localPosition;
                Quaternion neutralRotation = visual.localRotation;

                var motion = host.GetComponent<CricketPlayerMotionController>();
                Assert.IsNotNull(motion, "Building a player rig should attach its motion controller.");
                motion.SetState(CricketPlayerMotionState.Run);
                motion.Tick(0.08f);
                motion.SetState(CricketPlayerMotionState.Fielding);
                motion.Tick(0.08f);
                motion.enabled = false;

                Assert.AreEqual(CricketPlayerMotionState.Fielding, motion.CurrentState);
                Assert.Less(Vector3.Distance(neutralPosition, visual.localPosition), 0.0001f);
                Assert.Less(Quaternion.Angle(neutralRotation, visual.localRotation), 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}