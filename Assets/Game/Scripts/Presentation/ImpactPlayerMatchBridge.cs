using System;
using System.Collections.Generic;
using IPLLegends.Players;
using IPLLegends.Rules;
using UnityEngine;
using UnityEngine.Events;

namespace IPLLegends.Presentation
{
    [Serializable]
    public sealed class ImpactPlayerLineupUnityEvent : UnityEvent<string, string> { }

    /// <summary>
    /// Connects the selection panel's validated substitution to scene-level lineup systems.
    /// The UnityEvent arguments are incoming player ID and replaced player ID.
    /// The C# event also supplies the PlayerRecord and validated batting/bowling permissions.
    /// </summary>
    public sealed class ImpactPlayerMatchBridge : MonoBehaviour
    {
        [SerializeField] private ImpactPlayerSelectionPanel selectionPanel;
        [SerializeField] private MatchFlowCoordinator matchFlowCoordinator;
        [SerializeField] private ImpactPlayerLineupUnityEvent onLineupReplacementRequested =
            new ImpactPlayerLineupUnityEvent();

        public event Action<PlayerRecord, string, ImpactPlayerDecision> LineupReplacementRequested;

        private void OnEnable()
        {
            AttachSelectionPanel();
        }

        private void OnDisable()
        {
            DetachSelectionPanel();
        }

        public void SetSelectionPanel(ImpactPlayerSelectionPanel panel)
        {
            if (selectionPanel == panel) return;
            DetachSelectionPanel();
            selectionPanel = panel;
            if (isActiveAndEnabled) AttachSelectionPanel();
        }

        public void SetMatchFlowCoordinator(MatchFlowCoordinator coordinator)
        {
            if (matchFlowCoordinator == coordinator) return;
            matchFlowCoordinator = coordinator;
            if (isActiveAndEnabled) AttachSelectionPanel();
        }

        /// <summary>
        /// Supplies the current team's nominated substitutes and live match window to the
        /// scene-owned picker. Match bootstrap remains responsible for creating valid team state.
        /// </summary>
        public void ConfigureSelection(ImpactPlayerRuleset rules, ImpactPlayerTeamState teamState,
            IList<PlayerRecord> roster, ImpactSubstitutionWindow window, int inningsNumber,
            int currentOverNumber, int oversPerSide)
        {
            if (selectionPanel == null) return;

            ImpactPlayerTeamState managedState;
            if (matchFlowCoordinator == null || teamState == null ||
                !matchFlowCoordinator.TryGetImpactPlayerTeamState(teamState.teamId, out managedState) ||
                !ReferenceEquals(managedState, teamState))
            {
                selectionPanel.Configure(null, null, roster, window, inningsNumber,
                    currentOverNumber, oversPerSide);
                return;
            }

            selectionPanel.Configure(rules, managedState, roster, window, inningsNumber,
                currentOverNumber, oversPerSide);
        }

        public void SetSelectionContext(ImpactSubstitutionWindow window, int inningsNumber,
            int currentOverNumber, int oversPerSide)
        {
            if (selectionPanel == null) return;
            selectionPanel.SetMatchContext(window, inningsNumber, currentOverNumber, oversPerSide);
        }

        private void AttachSelectionPanel()
        {
            if (selectionPanel == null) return;
            selectionPanel.SubstitutionApplied -= HandleSubstitutionApplied;
            selectionPanel.SubstitutionApplied += HandleSubstitutionApplied;
            selectionPanel.MatchFlowCommitter = matchFlowCoordinator != null
                ? (ImpactPlayerSelectionPanel.MatchFlowSubstitutionCommitter)CommitToMatchFlow
                : null;
        }

        private void DetachSelectionPanel()
        {
            if (selectionPanel == null) return;
            selectionPanel.SubstitutionApplied -= HandleSubstitutionApplied;
            if (selectionPanel.MatchFlowCommitter == (ImpactPlayerSelectionPanel.MatchFlowSubstitutionCommitter)CommitToMatchFlow)
                selectionPanel.MatchFlowCommitter = null;
        }

        private bool CommitToMatchFlow(ImpactPlayerRuleset rules, ImpactPlayerTeamState state,
            ImpactPlayerRequest request, out ImpactPlayerDecision decision)
        {
            if (matchFlowCoordinator == null)
            {
                decision = new ImpactPlayerDecision { isAllowed = false, reason = "Match-flow coordinator is not assigned." };
                return false;
            }
            return matchFlowCoordinator.TryApplyImpactPlayerSubstitution(rules, state, request, out decision);
        }

        private void HandleSubstitutionApplied(PlayerRecord incoming, string replacedPlayerId,
            ImpactPlayerDecision decision)
        {
            if (incoming == null || string.IsNullOrWhiteSpace(replacedPlayerId) ||
                decision == null || !decision.isAllowed) return;

            // External lineup controller owns fielding positions and active player object replacement.
            onLineupReplacementRequested?.Invoke(incoming.playerId, replacedPlayerId);
            LineupReplacementRequested?.Invoke(incoming, replacedPlayerId, decision);
        }
    }
}