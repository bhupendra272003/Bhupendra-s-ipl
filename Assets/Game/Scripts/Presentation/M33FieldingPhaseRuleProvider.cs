using System;
using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Explicit phase-rule input supplied by the competition/innings controller.
    /// No phase limits are guessed by the scene sensor or graybox.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M33FieldingPhaseRuleProvider : MonoBehaviour
    {
        [SerializeField] private bool hasActiveRule;
        [SerializeField] private string activePhaseId;
        [SerializeField, Min(0)] private int maxOutsideCircle;

        public bool HasActiveRule => hasActiveRule && !string.IsNullOrWhiteSpace(activePhaseId) &&
            maxOutsideCircle >= 0;
        public string ActivePhaseId => HasActiveRule ? activePhaseId : null;
        public int MaxOutsideCircle => HasActiveRule ? maxOutsideCircle : -1;

        public bool TryGetActiveRule(out string phaseId, out int allowedOutside)
        {
            phaseId = ActivePhaseId;
            allowedOutside = MaxOutsideCircle;
            return HasActiveRule;
        }

        public bool SetActivePhase(string phaseId, int allowedOutside)
        {
            if (string.IsNullOrWhiteSpace(phaseId) || allowedOutside < 0)
                return false;
            activePhaseId = phaseId.Trim();
            maxOutsideCircle = allowedOutside;
            hasActiveRule = true;
            return true;
        }

        public void ClearActivePhase()
        {
            hasActiveRule = false;
            activePhaseId = null;
            maxOutsideCircle = 0;
        }
    }
}
