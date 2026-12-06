using System;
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
        [SerializeField] private ImpactPlayerLineupUnityEvent onLineupReplacementRequested =
            new ImpactPlayerLineupUnityEvent();

        public event Action<PlayerRecord, string, ImpactPlayerDecision> LineupReplacementRequested;

        private void OnEnable()
        {
            if (selectionPanel != null)
                selectionPanel.SubstitutionApplied += HandleSubstitutionApplied;
        }

        private void OnDisable()
        {
            if (selectionPanel != null)
                selectionPanel.SubstitutionApplied -= HandleSubstitutionApplied;
        }

        public void SetSelectionPanel(ImpactPlayerSelectionPanel panel)
        {
            if (selectionPanel == panel) return;
            if (isActiveAndEnabled && selectionPanel != null)
                selectionPanel.SubstitutionApplied -= HandleSubstitutionApplied;
            selectionPanel = panel;
            if (isActiveAndEnabled && selectionPanel != null)
                selectionPanel.SubstitutionApplied += HandleSubstitutionApplied;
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