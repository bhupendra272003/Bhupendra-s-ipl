using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class CricketPlayerMotionEventBridgePlayModeTests
    {
        [Test]
        public void DisablingBridgeRestoresRegisteredPlayersToNeutralPose()
        {
            var bridgeHost = new GameObject("M129_RuntimeBridge");
            var player = new GameObject("M129_RuntimePlayer");
            try
            {
                var visual = new GameObject("__PlayerBlockoutVisual");
                visual.transform.SetParent(player.transform, false);
                var motion = player.AddComponent<CricketPlayerMotionController>();
                motion.BindVisualRoot(visual.transform);
                var bridge = bridgeHost.AddComponent<CricketPlayerMotionEventBridge>();
                Assert.IsTrue(bridge.BindPlayer("runtime-player", motion));

                motion.SetState(CricketPlayerMotionState.Run);
                motion.Tick(0.08f);
                Assert.AreNotEqual(Vector3.zero, visual.transform.localPosition);

                bridge.enabled = false;
                Assert.AreEqual(CricketPlayerMotionState.Idle, motion.CurrentState);
                Assert.Less(visual.transform.localPosition.magnitude, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(bridgeHost);
                Object.DestroyImmediate(player);
            }
        }
    }
}