using UnityEngine;
using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Executes a fielder's next physical throw after controlled possession. During a live
    /// run it targets the nearer wicket; otherwise it returns the ball toward the bowler end.
    /// Wicket outcomes remain entirely evidence/adjudication driven.
    /// </summary>
    public sealed class OfflineFielderActionDirector : MonoBehaviour
    {
        [SerializeField] private FieldingEvidenceSceneAdapter evidenceAdapter;
        [SerializeField] private FielderBallControlController[] fielders;
        [SerializeField] private Transform strikerWicket;
        [SerializeField] private Transform nonStrikerWicket;
        [SerializeField] private Transform returnTarget;
        [SerializeField, Min(0f)] private float decisionDelay = 0.18f;
        [SerializeField, Min(0.1f)] private float retryDelay = 0.35f;

        private float nextDecisionTime;

        private void Update()
        {
            if (evidenceAdapter == null || !evidenceAdapter.HasActiveDelivery ||
                fielders == null || Time.time < nextDecisionTime)
                return;

            foreach (FielderBallControlController fielder in fielders)
            {
                if (fielder == null || !fielder.HasPossession) continue;
                Transform target = SelectThrowTarget(fielder.transform.position);
                if (target == null) return;
                if (fielder.TryThrowAt(target))
                    nextDecisionTime = Time.time + Mathf.Max(0.1f, decisionDelay + retryDelay);
                else
                    nextDecisionTime = Time.time + Mathf.Max(0.1f, retryDelay);
                return;
            }
        }

        private Transform SelectThrowTarget(Vector3 carrierPosition)
        {
            BatterRunningState running = evidenceAdapter.RunningState;
            if (running == null || running.AttemptState != RunningAttemptState.Running)
                return returnTarget;
            if (strikerWicket == null) return nonStrikerWicket;
            if (nonStrikerWicket == null) return strikerWicket;
            float strikerDistance = (carrierPosition - strikerWicket.position).sqrMagnitude;
            float nonStrikerDistance = (carrierPosition - nonStrikerWicket.position).sqrMagnitude;
            return strikerDistance <= nonStrikerDistance ? strikerWicket : nonStrikerWicket;
        }

        private void OnValidate()
        {
            decisionDelay = Mathf.Max(0f, decisionDelay);
            retryDelay = Mathf.Max(0.1f, retryDelay);
        }
    }
}
