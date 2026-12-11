using System;
using System.Collections.Generic;
using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Routes confirmed match presentation events to player motion controllers by stable
    /// roster ID. It is deliberately non-authoritative: missing bindings never affect play.
    /// Populate bindings from the selected XI/spawn pipeline using BindPlayer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CricketPlayerMotionEventBridge : MonoBehaviour
    {
        [Serializable]
        private sealed class PlayerBinding
        {
            public string playerId;
            public CricketPlayerMotionController motion;
        }

        [SerializeField] private MatchFlowCoordinator matchFlow;
        [SerializeField] private BowlingDeliveryLaunchController bowlingLauncher;
        [SerializeField] private BattingContactController battingContact;
        [SerializeField] private MatchInputRouter inputRouter;
        [SerializeField] private List<PlayerBinding> bindings = new List<PlayerBinding>();

        private void Awake()
        {
            if (matchFlow == null) matchFlow = GetComponent<MatchFlowCoordinator>();
            if (bowlingLauncher == null) bowlingLauncher = GetComponent<BowlingDeliveryLaunchController>();
            if (battingContact == null) battingContact = GetComponent<BattingContactController>();
            if (inputRouter == null) inputRouter = GetComponent<MatchInputRouter>();
        }

        private void OnEnable()
        {
            if (matchFlow != null) matchFlow.StateChanged += HandleMatchStateChanged;
            if (bowlingLauncher != null) bowlingLauncher.DeliveryLaunched += HandleDeliveryLaunched;
            if (battingContact != null) battingContact.ShotContactResolved += HandleShotContact;
            if (inputRouter != null) inputRouter.RunIntentChanged += HandleRunIntent;
        }

        private void OnDisable()
        {
            if (matchFlow != null) matchFlow.StateChanged -= HandleMatchStateChanged;
            if (bowlingLauncher != null) bowlingLauncher.DeliveryLaunched -= HandleDeliveryLaunched;
            if (battingContact != null) battingContact.ShotContactResolved -= HandleShotContact;
            if (inputRouter != null) inputRouter.RunIntentChanged -= HandleRunIntent;
            ResetAll();
        }

        /// <summary>Register a player using the exact ID from the active match roster.</summary>
        public bool BindPlayer(string playerId, CricketPlayerMotionController motion)
        {
            if (string.IsNullOrWhiteSpace(playerId) || motion == null) return false;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (bindings[i] == null || !string.Equals(bindings[i].playerId, playerId, StringComparison.Ordinal))
                    continue;
                bindings[i].motion = motion;
                return true;
            }
            bindings.Add(new PlayerBinding { playerId = playerId, motion = motion });
            return true;
        }

        public bool UnbindPlayer(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId)) return false;
            for (int i = bindings.Count - 1; i >= 0; i--)
            {
                if (bindings[i] != null && string.Equals(bindings[i].playerId, playerId, StringComparison.Ordinal))
                {
                    if (bindings[i].motion != null) bindings[i].motion.ResetMotion();
                    bindings.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public bool TrySetPlayerState(string playerId, CricketPlayerMotionState state, bool restart = false)
        {
            CricketPlayerMotionController motion = FindMotion(playerId);
            if (motion == null) return false;
            if (restart) motion.RestartState(state);
            else motion.SetState(state);
            return true;
        }

        private void HandleDeliveryLaunched(BowlingDeliveryCommand ignored)
        {
            if (matchFlow == null) return;
            ResetBatters();
            TrySetPlayerState(matchFlow.ActiveBowlerId, CricketPlayerMotionState.BowlingDelivery, true);
        }

        private void HandleShotContact(ShotContactResult ignored)
        {
            if (matchFlow != null)
                TrySetPlayerState(matchFlow.ActiveStrikerId, CricketPlayerMotionState.BattingSwing, true);
        }

        private void HandleRunIntent(bool running)
        {
            if (matchFlow == null) return;
            CricketPlayerMotionState state = running ? CricketPlayerMotionState.Run : CricketPlayerMotionState.Idle;
            TrySetPlayerState(matchFlow.ActiveStrikerId, state, running);
            TrySetPlayerState(matchFlow.ActiveNonStrikerId, state, running);
        }

        private void HandleMatchStateChanged(MatchFlowState state)
        {
            // A completed ball or a dead-ball transition must not leave a player in a
            // looping presentation pose. Delivery and shot events restart their one-shots.
            if (state != MatchFlowState.BallInFlight) ResetAll();
        }

        private CricketPlayerMotionController FindMotion(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId)) return null;
            for (int i = 0; i < bindings.Count; i++)
            {
                PlayerBinding binding = bindings[i];
                if (binding != null && binding.motion != null &&
                    string.Equals(binding.playerId, playerId, StringComparison.Ordinal))
                    return binding.motion;
            }
            return null;
        }

        private void ResetBatters()
        {
            if (matchFlow == null) return;
            TrySetPlayerState(matchFlow.ActiveStrikerId, CricketPlayerMotionState.Idle);
            TrySetPlayerState(matchFlow.ActiveNonStrikerId, CricketPlayerMotionState.Idle);
        }

        private void ResetAll()
        {
            for (int i = 0; i < bindings.Count; i++)
                if (bindings[i] != null && bindings[i].motion != null)
                    bindings[i].motion.ResetMotion();
        }
    }
}