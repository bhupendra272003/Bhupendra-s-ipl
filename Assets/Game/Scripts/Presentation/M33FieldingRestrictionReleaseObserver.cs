using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Captures fielding positions from MatchFlowCoordinator's release notification.
    /// MatchFlowCoordinator raises this after its BallInFlight state notification, allowing
    /// FieldingEvidenceSceneAdapter to open the matching delivery before this observer runs.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M33FieldingRestrictionReleaseObserver : MonoBehaviour
    {
        [SerializeField] private MatchFlowCoordinator matchFlow;
        [SerializeField] private M33FieldingRestrictionSceneSensor fieldingSensor;
        [SerializeField] private M33FieldingPhaseRuleProvider phaseRules;

        public string LastAttemptedDeliveryId { get; private set; }
        public bool LastEvaluationAccepted { get; private set; }

        private void OnEnable()
        {
            if (matchFlow != null)
                matchFlow.DeliveryReleased += HandleDeliveryReleased;
        }

        private void OnDisable()
        {
            if (matchFlow != null)
                matchFlow.DeliveryReleased -= HandleDeliveryReleased;
        }

        private void HandleDeliveryReleased(string deliveryId)
        {
            LastAttemptedDeliveryId = deliveryId;
            LastEvaluationAccepted = false;
            if (fieldingSensor == null || phaseRules == null ||
                !phaseRules.TryGetActiveRule(out string phaseId, out int allowedOutside))
                return;

            LastEvaluationAccepted = fieldingSensor.EvaluateAtDeliveryRelease(
                deliveryId, phaseId, allowedOutside);
        }
    }
}
