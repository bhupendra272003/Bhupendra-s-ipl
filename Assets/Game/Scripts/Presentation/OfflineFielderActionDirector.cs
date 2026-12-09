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

        private FielderBallControlController pendingCarrier;
        private float nextDecisionTime;

        private void Update()
        {
            if (evidenceAdapter == null || !evidenceAdapter.HasActiveDelivery ||
                fielders == null)
            {
                ResetPendingDecision();
                return;
            }

            FielderBallControlController carrier = FindPossessingFielder();
            if (carrier == null)
            {
                ResetPendingDecision();
                return;
            }

            // A new possession starts a new reaction window. Do not let the first
            // observed possession bypass decisionDelay.
            if (carrier != pendingCarrier)
            {
                pendingCarrier = carrier;
                if (!OfflineFielderActionTimingPolicy.TryScheduleDecision(
                    Time.time, decisionDelay, out nextDecisionTime))
                {
                    ResetPendingDecision();
                    return;
                }
            }

            if (!OfflineFielderActionTimingPolicy.IsDecisionReady(Time.time, nextDecisionTime))
                return;

            Transform target = SelectThrowTarget(carrier.transform.position);
            if (target == null) return;

            if (carrier.TryThrowAt(target))
                ResetPendingDecision();
            else if (!OfflineFielderActionTimingPolicy.TryScheduleDecision(
                Time.time, retryDelay, out nextDecisionTime))
                ResetPendingDecision();
        }

        private FielderBallControlController FindPossessingFielder()
        {
            foreach (FielderBallControlController fielder in fielders)
                if (fielder != null && fielder.HasPossession)
                    return fielder;
            return null;
        }

        private void ResetPendingDecision()
        {
            pendingCarrier = null;
            nextDecisionTime = 0f;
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