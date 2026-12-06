using UnityEngine;
using IPLLegends.Players;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Connects the Impact Player selection panel to the live match coordinator.
    /// Assign both references in the Inspector; subscribe to PlayerIdentityReplaced for fielding/rig updates.
    /// </summary>
    public sealed class ImpactPlayerMatchBridge : MonoBehaviour
    {
        [SerializeField] private ImpactPlayerSelectionPanel selectionPanel;
        [SerializeField] private MatchFlowCoordinator matchCoordinator;

        private void OnEnable()
        {
            if (selectionPanel != null)
            {
                selectionPanel.SubstitutionPreflight += CanApply;
                selectionPanel.SubstitutionApplied += Apply;
            }
        }

        private void OnDisable()
        {
            if (selectionPanel != null)
            {
                selectionPanel.SubstitutionPreflight -= CanApply;
                selectionPanel.SubstitutionApplied -= Apply;
            }
        }

        private bool CanApply(PlayerRecord incoming, string outgoingPlayerId, ImpactPlayerDecision decision)
        {
            return matchCoordinator != null &&
                   matchCoordinator.CanApplyImpactPlayerReplacement(incoming, outgoingPlayerId, decision);
        }

        private void Apply(PlayerRecord incoming, string outgoingPlayerId, ImpactPlayerDecision decision)
        {
            if (matchCoordinator == null ||
                !matchCoordinator.ApplyImpactPlayerReplacement(incoming, outgoingPlayerId, decision))
            {
                // The panel has already committed the domain substitution. This indicates a scene lifecycle
                // race or a missing/changed match state and must be visible during development.
                Debug.LogError("Impact Player state was committed but the live MatchFlowCoordinator rejected the lineup update.", this);
            }
        }
    }
}