using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Keeps the fielding phase provider synchronized with the live innings score.
    /// Configure it with the selected season profile; unsupported/custom formats remain unconfigured.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M33FieldingPhaseScheduleController : MonoBehaviour
    {
        [SerializeField] private MatchFlowCoordinator matchFlow;
        [SerializeField] private M33FieldingPhaseRuleProvider phaseRules;

        private IPLSeasonRuleProfile seasonProfile;

        public bool IsConfigured => seasonProfile != null &&
            matchFlow != null && phaseRules != null;

        public bool Configure(IPLSeasonRuleProfile profile)
        {
            if (profile == null || matchFlow == null || phaseRules == null ||
                profile.matchRules == null || profile.matchRules.inningsOvers != matchFlow.InningsOvers)
            {
                Clear();
                return false;
            }

            try { profile.Validate(); }
            catch { Clear(); return false; }

            seasonProfile = profile;
            return RefreshFromCurrentScore();
        }

        public bool RefreshFromCurrentScore()
        {
            if (!IsConfigured || matchFlow.Score.legalBalls < 0)
            {
                if (phaseRules != null) phaseRules.ClearActivePhase();
                return false;
            }

            if (!M33FieldingPhaseScheduleResolver.TryResolve(seasonProfile,
                matchFlow.InningsOvers, matchFlow.Score.legalBalls,
                out string phaseId, out int allowedOutside))
            {
                phaseRules.ClearActivePhase();
                return false;
            }

            return phaseRules.SetActivePhase(phaseId, allowedOutside);
        }

        public void Clear()
        {
            seasonProfile = null;
            if (phaseRules != null) phaseRules.ClearActivePhase();
        }

        private void OnEnable()
        {
            if (matchFlow != null)
                matchFlow.ScoreUpdated += HandleScoreUpdated;
            RefreshFromCurrentScore();
        }

        private void OnDisable()
        {
            if (matchFlow != null)
                matchFlow.ScoreUpdated -= HandleScoreUpdated;
            if (phaseRules != null)
                phaseRules.ClearActivePhase();
        }

        private void HandleScoreUpdated(InningsSnapshot snapshot)
        {
            RefreshFromCurrentScore();
        }
    }
}
