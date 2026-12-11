using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class CricketPlayerMotionControllerTests
    {
        [Test]
        public void MissingVisualRootFailsClosedAndCanBeBoundLater()
        {
            var host = new GameObject("M128_MissingRig");
            try
            {
                var motion = host.AddComponent<CricketPlayerMotionController>();
                Assert.IsFalse(motion.HasVisualRoot);
                Assert.DoesNotThrow(() => motion.SetState(CricketPlayerMotionState.Run));
                Assert.DoesNotThrow(() => motion.Tick(0.05f));

                var visual = new GameObject("__PlayerBlockoutVisual");
                visual.transform.SetParent(host.transform, false);
                motion.Tick(0f); // Resolve a rig that was generated after the controller's Awake.
                Assert.IsTrue(motion.HasVisualRoot);
                Assert.AreEqual(CricketPlayerMotionState.Run, motion.CurrentState,
                    "Late rig binding should preserve the requested presentation state.");
                motion.Tick(0.05f);
                Assert.AreNotEqual(Vector3.zero, visual.transform.localPosition);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void StateChangesAndResetNeverAccumulateTransformOffsets()
        {
            var host = new GameObject("M128_ResetPose");
            try
            {
                var visual = new GameObject("__PlayerBlockoutVisual");
                visual.transform.SetParent(host.transform, false);
                visual.transform.localPosition = new Vector3(1f, 2f, 3f);
                visual.transform.localRotation = Quaternion.Euler(0f, 15f, 0f);
                var motion = host.AddComponent<CricketPlayerMotionController>();
                motion.BindVisualRoot(visual.transform);

                Vector3 baselinePosition = visual.transform.localPosition;
                Quaternion baselineRotation = visual.transform.localRotation;
                motion.SetState(CricketPlayerMotionState.Run);
                motion.Tick(0.04f);
                motion.SetState(CricketPlayerMotionState.Fielding);
                motion.Tick(0.04f);
                motion.SetState(CricketPlayerMotionState.BattingPreparation);
                motion.SetState(CricketPlayerMotionState.BattingSwing);
                motion.Tick(0.1f);
                motion.ResetMotion();

                Assert.AreEqual(CricketPlayerMotionState.Idle, motion.CurrentState);
                Assert.Less(Vector3.Distance(baselinePosition, visual.transform.localPosition), 0.0001f);
                Assert.Less(Quaternion.Angle(baselineRotation, visual.transform.localRotation), 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void BattingSwingAndBowlingDeliveryAreInterruptibleOneShots()
        {
            var host = new GameObject("M128_OneShot");
            try
            {
                var visual = new GameObject("__PlayerBlockoutVisual");
                visual.transform.SetParent(host.transform, false);
                var motion = host.AddComponent<CricketPlayerMotionController>();
                motion.BindVisualRoot(visual.transform);

                motion.SetState(CricketPlayerMotionState.BattingSwing);
                motion.Tick(0.1f);
                motion.SetState(CricketPlayerMotionState.Run);
                Assert.AreEqual(CricketPlayerMotionState.Run, motion.CurrentState);

                motion.RestartState(CricketPlayerMotionState.BowlingDelivery);
                motion.Tick(0.1f);
                Assert.AreEqual(CricketPlayerMotionState.BowlingDelivery, motion.CurrentState);
                motion.Tick(0.1f);
                motion.Tick(0.1f);
                motion.Tick(0.1f);
                motion.Tick(0.1f);
                Assert.AreEqual(CricketPlayerMotionState.Idle, motion.CurrentState);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void PlayerSponsorRemainsParentedToAnimatedVisualRoot()
        {
            var host = new GameObject("M128_SponsorParent");
            try
            {
                var rig = host.AddComponent<CricketPlayerBlockoutRig>();
                rig.ConfigureAppearance("CSK", CricketPlayerRole.Batter);
                Transform visual = host.transform.Find("__PlayerBlockoutVisual");
                Assert.IsNotNull(visual.Find("BCR_GROUP_Jersey_Sponsor"));

                var motion = host.GetComponent<CricketPlayerMotionController>();
                Assert.IsNotNull(motion, "Building a player rig should attach its motion controller.");
                motion.SetState(CricketPlayerMotionState.BattingSwing);
                motion.Tick(0.08f);

                Assert.AreSame(visual, visual.Find("BCR_GROUP_Jersey_Sponsor").parent);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}