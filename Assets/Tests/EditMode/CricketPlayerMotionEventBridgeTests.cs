using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class CricketPlayerMotionEventBridgeTests
    {
        [Test]
        public void RoutesMotionOnlyToExactRegisteredRosterIdentity()
        {
            var host = new GameObject("M129_Bridge");
            var first = new GameObject("M129_First");
            var second = new GameObject("M129_Second");
            try
            {
                var firstVisual = new GameObject("__PlayerBlockoutVisual");
                firstVisual.transform.SetParent(first.transform, false);
                var secondVisual = new GameObject("__PlayerBlockoutVisual");
                secondVisual.transform.SetParent(second.transform, false);
                var firstMotion = first.AddComponent<CricketPlayerMotionController>();
                firstMotion.BindVisualRoot(firstVisual.transform);
                var secondMotion = second.AddComponent<CricketPlayerMotionController>();
                secondMotion.BindVisualRoot(secondVisual.transform);

                var bridge = host.AddComponent<CricketPlayerMotionEventBridge>();
                Assert.IsTrue(bridge.BindPlayer("player-17", firstMotion));
                Assert.IsTrue(bridge.BindPlayer("player-42", secondMotion));

                Assert.IsTrue(bridge.TrySetPlayerState("player-42", CricketPlayerMotionState.BattingSwing, true));
                Assert.AreEqual(CricketPlayerMotionState.Idle, firstMotion.CurrentState);
                Assert.AreEqual(CricketPlayerMotionState.BattingSwing, secondMotion.CurrentState);
                Assert.IsFalse(bridge.TrySetPlayerState("unknown-player", CricketPlayerMotionState.Run));
                Assert.IsFalse(bridge.BindPlayer(" ", firstMotion));
                Assert.IsFalse(bridge.BindPlayer("player-17", null));
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void UnbindResetsMotionAndRemovesOnlyRequestedIdentity()
        {
            var host = new GameObject("M129_Unbind");
            var player = new GameObject("M129_Player");
            try
            {
                var visual = new GameObject("__PlayerBlockoutVisual");
                visual.transform.SetParent(player.transform, false);
                var motion = player.AddComponent<CricketPlayerMotionController>();
                motion.BindVisualRoot(visual.transform);
                var bridge = host.AddComponent<CricketPlayerMotionEventBridge>();
                bridge.BindPlayer("roster-id", motion);
                motion.SetState(CricketPlayerMotionState.Run);

                Assert.IsTrue(bridge.UnbindPlayer("roster-id"));
                Assert.AreEqual(CricketPlayerMotionState.Idle, motion.CurrentState);
                Assert.IsFalse(bridge.TrySetPlayerState("roster-id", CricketPlayerMotionState.Run));
                Assert.IsFalse(bridge.UnbindPlayer("missing"));
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(player);
            }
        }
    }
}